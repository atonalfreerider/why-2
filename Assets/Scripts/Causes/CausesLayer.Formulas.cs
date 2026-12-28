using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Laws;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The law at work on an arc of the chain, as its formula: where an arc at rest is long and deep enough and the book knows
    /// what carries it (<see cref="LawBook.Between"/>), the formula hangs at its lowest point, about as high as two lines of
    /// small text, in the colour of the law's tier, on a dark ground of its own shape. Where there is no room under or over a wide,
    /// flat arc, it sits on it like the height on a contour line, and the arc runs behind it; beside an arc that stands aslant, as round
    /// the clock's bend, it keeps to its outer side. Never over a date, a name or a sentence, and rather smaller than not at all;
    /// three in a view at most, the clearest arcs first. It comes and goes with its arc; the pointer on it says the law's name,
    /// a click opens its card.
    /// </summary>
    public sealed partial class CausesLayer
    {
        const int MaxFormulas = 3;

        /// <summary>A letter of a formula on screen, at least and at most, and how high a whole one aims to be (px at 1080p).</summary>
        const float LeastEm = 14f, MostEm = 20f, FormulaHeight = 40f, WidestFormula = 380f;

        /// <summary>The dark ground round the letters (px at 1080p).</summary>
        const float GroundReach = 7f;

        /// <summary>
        /// How far a name or a date stays from a formula, so that it is never read as its caption (px at 1080p: about a line), and how
        /// far a formula may hang from the point of the arc it speaks of.
        /// </summary>
        const float NameRoom = 18f, FarthestFromArc = 26f;

        /// <summary>
        /// The same for one that sits on its arc, which says well enough whose it is; how far the arc may rise or fall behind it, as a
        /// share of its height; and how far it stays from the end of the key's line (canvas units).
        /// </summary>
        const float NameRoomOn = 8f, FlatOn = 0.3f, KeyRoomOn = 60f;

        /// <summary>Where along its arc a formula is tried: at the middle, where it is lowest, first.</summary>
        static readonly float[] Along = { 0.5f, 0.4f, 0.6f, 0.3f, 0.7f };

        sealed class Formula
        {
            public Law Law;
            public Arc Arc;
            public float Fade;
            public bool Want;

            /// <summary>The law last pointed at through it.</summary>
            public Law Shows;
            public Mesh Mesh;
            public MeshRenderer View;
            public Material Material;

            /// <summary>Half its size on screen, and where its middle stands from the arc's lowest point (px).</summary>
            public Vector2 Half, Off;

            /// <summary>It sits on its arc.</summary>
            public bool On;

            /// <summary>What its mesh was last made of: it is uploaded again only when that changes.</summary>
            public (Vector3 low, Vector2 half, Vector2 off, Color ink) Drawn;

            public Rect Rect(Vector2 low) => new Rect(low + Off - Half, 2 * Half);
        }

        readonly Formula[] formulas = new Formula[MaxFormulas];
        readonly Vector3[] quad = new Vector3[4];
        readonly Vector2[] quadUv = new Vector2[4], quadOff = new Vector2[4];
        readonly Color[] quadColor = new Color[4];
        float nextSeek;
        Formula pointedFormula, pressedFormula;
        RectTransform nameTag;
        TextMeshProUGUI nameWords;
        float nameWide;

        static readonly int CutId = Shader.PropertyToID("_Cut");
        static readonly int GroundId = Shader.PropertyToID("_Ground");

        /// <summary>The law that carries a link of the arc: the arc's own two ends, or the last step with one where it stands for several.</summary>
        Law LawOf(Arc arc)
        {
            if (arc.Sought) return arc.Law;
            LawBook book = LawDesk.Book;
            if (book == null) return null;
            arc.Sought = true;
            arc.Law = book.Between(arc.From.Id, arc.To.Id);
            if (arc.Law == null && arc.From.Step >= 0 && arc.To.Step > arc.From.Step + 1)
            {
                for (int k = arc.To.Step; k > arc.From.Step && arc.Law == null; k--) arc.Law = book.Between(Web.Chain[k - 1].Id, Web.Chain[k].Id);
            }

            return arc.Law;
        }

        /// <summary>The link of a chosen turning point on which a law is at work; null if none, or no law.</summary>
        static CauseLink Carrier(TurningPoint p, Law law)
        {
            LawBook book = LawDesk.Book;
            if (law == null || book == null) return null;
            foreach (CauseLink l in p.Causes)
            {
                if (book.Between(l.From.Id, l.To.Id) == law) return l;
            }

            foreach (CauseLink l in p.Effects)
            {
                if (book.Between(l.From.Id, l.To.Id) == law) return l;
            }

            return null;
        }

        /// <summary>Whether a law works anywhere along an arc: the pointer on its name elsewhere lights it.</summary>
        bool Carries(Arc arc, Law law)
        {
            LawBook book = LawDesk.Book;
            if (book == null) return false;
            if (book.Between(arc.From.Id, arc.To.Id) == law) return true;
            if (arc.From.Step < 0 || arc.To.Step <= arc.From.Step + 1) return false;
            for (int k = arc.To.Step; k > arc.From.Step; k--)
            {
                if (book.Between(Web.Chain[k - 1].Id, Web.Chain[k].Id) == law) return true;
            }

            return false;
        }

        void LawPointedChanged(Law law) => dirty = true;

        void MakeFormulas()
        {
            Shader shader = Shader.Find("Why/LwFormula");
            for (int i = 0; i < formulas.Length && shader != null; i++)
            {
                Formula f = new Formula { Mesh = new Mesh { name = "Law formula" }, Material = new Material(shader) };
                f.Mesh.MarkDynamic();
                f.View = AddMesh("Law formula " + i, f.Mesh, f.Material);
                f.View.enabled = false;
                formulas[i] = f;
            }

            LawDesk.PointedChanged += LawPointedChanged;
            LawDesk.ShownChanged += LawPointedChanged;
        }

        void DropFormulas()
        {
            LawDesk.PointedChanged -= LawPointedChanged;
            LawDesk.ShownChanged -= LawPointedChanged;
            foreach (Formula f in formulas)
            {
                if (f == null) continue;
                Destroy(f.Mesh);
                Destroy(f.Material);
            }
        }

        /// <summary>Which formulas hang where, and how bright; nothing while something is touched, or a tour or a film runs.</summary>
        void TickFormulas(CameraRig rig, float dt)
        {
            if (formulas[0] == null) return;
            // only where the arcs are at rest: in a flight every name is away, and a formula would ride along alone
            if (rig.Flying)
            {
                foreach (Formula f in formulas)
                {
                    f.Law = null;
                    f.Arc = null;
                    f.View.enabled = false;
                }

                // names and dates come back one after another after it: looked for once they stand
                nextSeek = GraphTime.Now + 0.9f;
            }

            bool quiet = Shown <= 0 || Touched != null || LawUi.Quiet || rig.Flying;
            if (quiet)
            {
                foreach (Formula f in formulas) f.Want = false;
            }
            else if (GraphTime.Now >= nextSeek)
            {
                nextSeek = GraphTime.Now + 0.3f;
                Seek(rig.Cam);
            }

            foreach (Formula f in formulas)
            {
                if (f.Law == null) continue;
                // its arc went: so does it
                bool there = f.Arc.Alpha > 0.05f && LawOf(f.Arc) == f.Law;
                float fade = Mathf.MoveTowards(f.Fade, f.Want && there ? 1 : 0, dt * (f.Want && there ? 2.2f : 5f));
                f.Fade = fade;
                if (fade <= 0 && !(f.Want && there))
                {
                    f.Law = null;
                    f.Arc = null;
                    f.View.enabled = false;
                    continue;
                }

                if (there) Draw(f);
                else f.View.enabled = false;
            }

            PointFormulas(rig.Cam);
        }

        /// <summary>Gives the formulas their arcs: those that stand keep theirs while there is room.</summary>
        void Seek(Camera cam)
        {
            float scale = ScreenLayout.LabelScale;
            bool phone = SystemInfo.deviceType == DeviceType.Handheld;
            string view = root.CurrentPreset?.Id;
            int most = phone || view == "overview" ? 2 : MaxFormulas;

            for (int i = 0; i < formulas.Length; i++)
            {
                Formula f = formulas[i];
                f.Want = false;
                if (f.Law == null || i >= most) continue;
                // where it stands if that is still free, else another place on its arc; a little give, so that it does not come and
                // go at the edge of the rules
                if (!Fits(f.Arc, 0.9f)) continue;
                f.Want = Free(cam, Padded(f.Rect(f.Arc.LowAt)), f, f.On ? f.Arc : null);
                // (one that finds none fades where it stands)
                if (f.Want || !Place(cam, f.Arc, f.Law, f, out Vector2 newHalf, out Vector2 newOff, out bool newOn)) continue;
                f.Half = newHalf;
                f.Off = newOff;
                f.On = newOn;
                f.Want = true;
            }

            int standing = 0;
            foreach (Formula f in formulas) standing += f.Want ? 1 : 0;
            for (int n = 0; n < formulas.Length && standing < most; n++)
            {
                Formula free = null;
                foreach (Formula f in formulas)
                {
                    if (f.Law == null) free = f;
                }

                if (free == null) return;
                Arc best = null;
                Vector2 bestHalf = default, bestOff = default;
                bool bestOn = false;
                float score = 0;
                foreach (Arc arc in route)
                {
                    float s = arc.Length * arc.Drop;
                    if (s <= score || arc.Want <= 0 || arc.Alpha < 0.3f || !Fits(arc, 1)) continue;
                    Law law = LawOf(arc);
                    if (law == null || Hung(law) || !Place(cam, arc, law, null, out Vector2 half, out Vector2 off, out bool on)) continue;
                    best = arc;
                    bestHalf = half;
                    bestOff = off;
                    bestOn = on;
                    score = s;
                }

                if (best == null) return;
                free.Arc = best;
                free.Law = LawOf(best);
                free.Half = bestHalf;
                free.Off = bestOff;
                free.On = bestOn;
                free.Want = true;
                free.Fade = 0;
                free.Drawn = default;
                Texture2D picture = LawDesk.Picture(free.Law.formula);
                if (picture == null)
                {
                    free.Law = null;
                    return;
                }

                free.Material.mainTexture = picture;
                standing++;
            }
        }

        static bool Fits(Arc arc, float give) =>
            arc.Length >= LeastSentenceArc * ScreenLayout.LabelScale * give && arc.Drop >= LeastSentenceDrop * ScreenLayout.LabelScale * give;

        bool Hung(Law law)
        {
            foreach (Formula f in formulas)
            {
                if (f.Law == law) return true;
            }

            return false;
        }

        static Rect Padded(Rect r)
        {
            float pad = GroundReach * ScreenLayout.LabelScale;
            return Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad);
        }

        /// <summary>
        /// The size of a law's formula and a free place for it by its arc: hung under it, at the lowest point if that is free, else
        /// further along; else over it; else on it, where the arc runs flat behind it; else beside it, where the arc stands aslant. The
        /// same once more with the least letters. False where nowhere is free: then it is left out.
        /// </summary>
        bool Place(Camera cam, Arc arc, Law law, Formula self, out Vector2 half, out Vector2 off, out bool onIt)
        {
            LawFormula f = law.formula;
            const float least = LeastEm / LawFormula.Letter;
            float s = Mathf.Clamp(FormulaHeight / Mathf.Max(f.h, 1), least, MostEm / LawFormula.Letter);
            if (f.w * s > WidestFormula) s = Mathf.Max(least, WidestFormula / f.w);
            return Place(cam, arc, f, s, self, out half, out off, out onIt) || s > 1.1f * least && Place(cam, arc, f, least, self, out half, out off, out onIt);
        }

        bool Place(Camera cam, Arc arc, LawFormula f, float s, Formula self, out Vector2 half, out Vector2 off, out bool onIt)
        {
            onIt = false;
            float px = ScreenLayout.LabelScale;
            half = new Vector2(f.w * s, f.h * s) * (0.5f * px);
            off = default;
            List<Vector2> way = arc.Way;
            if (way.Count < 3 || 2 * half.x > WidestFormula * px * 1.02f) return false;
            float pad = GroundReach * px;
            Vector2 all = half + new Vector2(pad, pad);
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float t in Along)
                {
                    Vector2 on = way[Mathf.RoundToInt(t * (way.Count - 1))];
                    // clear of the arc over the whole width of the formula
                    float edge = on.y;
                    for (int i = 0; i < way.Count; i++)
                    {
                        if (Mathf.Abs(way[i].x - on.x) <= all.x) edge = side < 0 ? Mathf.Min(edge, way[i].y) : Mathf.Max(edge, way[i].y);
                    }

                    if (Mathf.Abs(edge - on.y) > FarthestFromArc * px) continue;
                    Vector2 middle = new Vector2(on.x, edge + side * (all.y + 3 * px));
                    off = middle - arc.LowAt;
                    if (Free(cam, new Rect(middle - all, 2 * all), self)) return true;
                }
            }

            foreach (float t in Along)
            {
                Vector2 on = way[Mathf.RoundToInt(t * (way.Count - 1))];
                bool flat = true;
                for (int i = 0; i < way.Count && flat; i++) flat = Mathf.Abs(way[i].x - on.x) > all.x || Mathf.Abs(way[i].y - on.y) <= FlatOn * 2 * half.y;
                if (!flat || !Free(cam, new Rect(on - all, 2 * all), self, arc)) continue;
                off = on - arc.LowAt;
                onIt = true;
                return true;
            }

            // beside it: as far out as the ground of its letters reaches that way, first on the side to which the arc bends
            Vector2 bend = arc.LowAt - 0.5f * (way[0] + way[way.Count - 1]);
            for (int side = 1; side >= -1; side -= 2)
            {
                foreach (float t in Along)
                {
                    int i = Mathf.RoundToInt(t * (way.Count - 1));
                    Vector2 along = way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)], out_ = new Vector2(-along.y, along.x).normalized;
                    if (Vector2.Dot(out_, bend) * side < 0) out_ = -out_;
                    Vector2 middle = way[i] + out_ * (Mathf.Abs(out_.x) * all.x + Mathf.Abs(out_.y) * all.y + 3 * px);
                    off = middle - arc.LowAt;
                    if (Free(cam, new Rect(middle - all, 2 * all), self)) return true;
                }
            }

            return false;
        }

        /// <summary>Nothing that says something stands there, and no arc runs through but the one it sits on, if it does.</summary>
        bool Free(Camera cam, Rect r, Formula self, Arc behind = null)
        {
            float ui = ScreenLayout.UiScale, w = cam.pixelWidth, h = cam.pixelHeight, canvas = UiFactory.CanvasScale;
            if (r.xMin < 8 * ui || r.xMax > w - 8 * ui || r.yMax > h - 8 * ui) return false;
            // over the bar of views, and over the whole line of the key: what stands in it reads as part of it
            // (one that sits on its arc is read with the arc: it only keeps away from the end of that line)
            float foot = Mathf.Min(LensFoot, 98f);
            if (behind == null || r.xMin < (Director.PanelPlacement.LegendRight + KeyRoomOn) * canvas) foot = Mathf.Max(foot, Director.PanelPlacement.LegendTop + 6);
            if (r.yMin < foot * canvas) return false;
            // the title at the top left, and the buttons at the top right
            if (r.yMax > h - 110 * canvas && (r.xMin < 640 * canvas || r.xMax > w - 390 * canvas)) return false;
            float room = (behind == null ? NameRoom : NameRoomOn) * ScreenLayout.LabelScale;
            Rect wide = Rect.MinMaxRect(r.xMin - room, r.yMin - room, r.xMax + room, r.yMax + room);
            if (root.Labels.Meets(wide)) return false;
            if (CausePanel.Current != null && CausePanel.Current.Covers(r)) return false;
            if (LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)) return false;
            if (LawColumn.Current != null && LawColumn.Current.Covers(r)) return false;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i].InView && dots[i].Want > 0.3f && wide.Contains(dots[i].Screen)) return false;
            }

            foreach (Arc arc in arcs)
            {
                if (arc == behind || arc.Want <= 0 && arc.Alpha <= 0.05f) continue;
                for (int i = 1; i < arc.Way.Count; i++)
                {
                    if (Crosses(r, arc.Way[i - 1], arc.Way[i])) return false;
                }
            }

            foreach (Formula f in formulas)
            {
                if (f != self && f.Law != null && f.Want && f.Rect(f.Arc.LowAt).Overlaps(r)) return false;
            }

            return true;
        }

        /// <summary>Whether a piece of a line passes through a rect.</summary>
        static bool Crosses(Rect r, Vector2 a, Vector2 b)
        {
            float from = 0, to = 1;
            Vector2 d = b - a;
            return Clip(-d.x, a.x - r.xMin, ref from, ref to) && Clip(d.x, r.xMax - a.x, ref from, ref to)
                && Clip(-d.y, a.y - r.yMin, ref from, ref to) && Clip(d.y, r.yMax - a.y, ref from, ref to);

            static bool Clip(float p, float q, ref float from, ref float to)
            {
                if (Mathf.Approximately(p, 0)) return q >= 0;
                float t = q / p;
                if (p < 0) from = Mathf.Max(from, t);
                else to = Mathf.Min(to, t);
                return from <= to;
            }
        }

        /// <summary>One quad about the arc's lowest point, a little wider than the letters for their ground.</summary>
        void Draw(Formula f)
        {
            float alpha = f.Fade * Shown * Mathf.Clamp01(f.Arc.Alpha / RestAlpha);
            // a little brighter than its arc; the one under the pointer brightest
            Color ink = Color.Lerp(LawUi.Ink(f.Law.Level), Color.white, f == pointedFormula ? 0.55f : 0.12f).linear;
            ink.a = alpha;
            f.View.enabled = alpha > 0.004f;
            (Vector3, Vector2, Vector2, Color) now = (f.Arc.Low, f.Half, f.Off, ink);
            if (now.Equals(f.Drawn)) return;
            f.Drawn = now;

            LawFormula at = f.Law.formula;
            Rect cut = at.Place;
            float pad = GroundReach * ScreenLayout.LabelScale, perPx = at.h / (2 * f.Half.y) / LawFormula.Size;
            Vector2 grow = new Vector2(pad, pad), uvGrow = grow * perPx;
            for (int i = 0; i < 4; i++)
            {
                float x = i == 1 || i == 2 ? 1 : -1, y = i >= 2 ? 1 : -1;
                quad[i] = f.Arc.Low;
                quadOff[i] = f.Off + Vector2.Scale(f.Half + grow, new Vector2(x, y));
                quadUv[i] = new Vector2(x < 0 ? cut.xMin - uvGrow.x : cut.xMax + uvGrow.x, y < 0 ? cut.yMin - uvGrow.y : cut.yMax + uvGrow.y);
                quadColor[i] = ink;
            }

            f.Mesh.SetVertices(quad);
            f.Mesh.SetUVs(0, quadUv);
            f.Mesh.SetUVs(1, quadOff);
            f.Mesh.SetColors(quadColor);
            if (f.Mesh.GetIndexCount(0) == 0) f.Mesh.SetTriangles(Triangles, 0, false);
            f.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
            f.Material.SetVector(CutId, new Vector4(cut.xMin, cut.yMin, cut.xMax, cut.yMax));
            f.Material.SetVector(GroundId, new Vector4(uvGrow.x * 0.85f, uvGrow.y * 0.85f, 0.94f, 0));
        }

        static readonly int[] Triangles = { 0, 2, 1, 0, 3, 2 };

        /// <summary>The pointer on a formula: the law's name under it; a click opens its card.</summary>
        void PointFormulas(Camera cam)
        {
            Formula under = null;
            if (PointerInput.Available && Hovered == null && !HudKit.PointerOverUi())
            {
                foreach (Formula f in formulas)
                {
                    if (f.Law != null && f.Fade > 0.5f && f.Rect(f.Arc.LowAt).Contains(PointerInput.Position)) under = f;
                }
            }

            if (under != pointedFormula)
            {
                Law was = pointedFormula?.Shows;
                pointedFormula = under;
                if (was != null) LawDesk.Unpoint(was);
                if (under != null)
                {
                    under.Shows = under.Law;
                    LawDesk.Point(under.Law);
                }
            }

            Name(under, cam);
            if (!PointerInput.Available) return;
            if (PointerInput.PressedThisFrame)
            {
                pressedFormula = under;
                pressedAt = PointerInput.Position;
            }

            if (!PointerInput.ReleasedThisFrame || pressedFormula == null) return;
            float slop = 6f * ScreenLayout.UiScale;
            if (under == pressedFormula && under.Law != null && (PointerInput.Position - pressedAt).sqrMagnitude <= slop * slop) LawDesk.Show(under.Law);
            pressedFormula = null;
        }

        void Name(Formula f, Camera cam)
        {
            if (f == null)
            {
                if (nameTag != null && nameTag.gameObject.activeSelf) nameTag.gameObject.SetActive(false);
                return;
            }

            if (nameTag == null)
            {
                Canvas canvas = UiFactory.CreateCanvas("Law names", 39, transform);
                nameTag = HudKit.FramedPanel(canvas.transform, "Name", 0.97f);
                nameWords = HudKit.Line(nameTag, "Words", "", 16, Color.white);
                nameWords.alignment = TextAlignmentOptions.Center;
                nameWords.rectTransform.Fill();
                nameTag.gameObject.SetActive(false);
            }

            float k = UiFactory.CanvasScale;
            nameTag.gameObject.SetActive(true); // before its words are measured
            Vector2 size = UiFactory.CanvasSize, low = f.Arc.LowAt;
            string words = LawUi.Rich(f.Law.name);
            if (nameWords.text != words)
            {
                nameWords.text = words;
                nameWide = HudKit.Measure(nameWords, words).x + 22;
            }

            float wide = nameWide;
            Rect r = f.Rect(low);
            float x = Mathf.Clamp(r.center.x / k - wide * 0.5f, 8, size.x - wide - 8), y = size.y - r.yMin / k + 8;
            if (y + 30 > size.y - FootLandscape) y = size.y - r.yMax / k - 38;
            HudKit.PlaceTopLeft(nameTag, x, y, new Vector2(wide, 30));
        }
    }
}
