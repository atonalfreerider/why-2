using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Laws;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The law at work at a moment of the chain, as its formula: white, beside its bead on the inner side of the curve (under the
    /// axis where a view unrolls time) and joined to it by a short grey line. Only at a bead that says its name in the view, never
    /// over a name, a date, a panel, a bead or the curve, and rather smaller than not at all; three in a view at most. It comes and
    /// goes with its bead; the pointer on it says the law's name, a click opens its card.
    /// </summary>
    public sealed partial class CausesLayer
    {
        const int MaxFormulas = 3;

        /// <summary>A letter of a formula on screen, at least and at most, and how high a whole one aims to be (px at 1080p).</summary>
        const float LeastEm = 14f, MostEm = 20f, FormulaHeight = 40f, WidestFormula = 380f;

        /// <summary>The dark ground round the letters (px at 1080p).</summary>
        const float GroundReach = 7f;

        /// <summary>
        /// How far a name or a date stays from a formula, so that it is never read as its caption (px at 1080p: about a line), how far
        /// its line may run through the name of its own bead, how short that line may be seen, and its width.
        /// </summary>
        const float NameRoom = 16f, LeastStem = 10f, StemWide = 1.6f;

        /// <summary>
        /// The ways from the bead a formula is tried: near ones first, and of these the inner side before the turned (degrees); how far
        /// from the bead its near edge stands (px at 1080p).
        /// </summary>
        static readonly float[] Turns = { 0, 30, -30, 55, -55, 78, -78 }, Away = { 40, 58, 78, 100, 126 };

        /// <summary>The names on screen, asked once a search: a line may end at the name of its own bead.</summary>
        readonly List<(LabelSpec spec, Rect letters, float em)> shownNames = new List<(LabelSpec, Rect, float)>(128);

        /// <summary>The curve on screen, to keep off it (pixels from the bottom left).</summary>
        readonly Vector2[] curveWay = new Vector2[401];

        sealed class Formula
        {
            public Law Law;
            public TurningPoint At;
            public float Fade;
            public bool Want;

            /// <summary>The law last pointed at through it.</summary>
            public Law Shows;
            public Mesh Mesh, Stem;
            public MeshRenderer View, StemView;
            public Material Material;

            /// <summary>Half its size on screen, where its middle stands from the bead, and the ends of its line from there (px).</summary>
            public Vector2 Half, Off, Near, Far;

            /// <summary>What its meshes were last made of: they are uploaded again only when that changes.</summary>
            public (Vector3 at, Vector2 half, Vector2 off, Vector2 near, Color ink) Drawn;

            public Rect Rect(Vector2 bead) => new Rect(bead + Off - Half, 2 * Half);
        }

        readonly Formula[] formulas = new Formula[MaxFormulas];
        readonly Vector3[] quad = new Vector3[4];
        readonly Vector2[] quadUv = new Vector2[4], quadOff = new Vector2[4];
        readonly Color[] quadColor = new Color[4];
        readonly Vector4[] stemA = new Vector4[4], stemB = new Vector4[4];
        float nextSeek;
        ViewPreset formulaView;
        Formula pointedFormula, pressedFormula;
        RectTransform nameTag;
        TextMeshProUGUI nameWords;
        float nameWide;

        static readonly int CutId = Shader.PropertyToID("_Cut");
        static readonly int GroundId = Shader.PropertyToID("_Ground");

        /// <summary>
        /// The law that brought a moment about: on the chain the step into it, or the latest step with a law where the beads before
        /// stand for several; beside the chain one of its causes'.
        /// </summary>
        Law LawInto(TurningPoint p)
        {
            LawBook book = LawDesk.Book;
            if (book == null) return null;
            if (p.Step > 0)
            {
                int before = 0;
                foreach (TurningPoint q in kept)
                {
                    if (q.Step < p.Step && q.Step > before) before = q.Step;
                }

                for (int k = p.Step; k > before && k > 0; k--)
                {
                    Law law = book.Between(Web.Chain[k - 1].Id, Web.Chain[k].Id);
                    if (law != null) return law;
                }
            }

            foreach (CauseLink l in p.Causes)
            {
                Law law = book.Between(l.From.Id, l.To.Id);
                if (law != null) return law;
            }

            return null;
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

        /// <summary>Whether a law works anywhere along a stretch of the chain: the pointer on its name elsewhere lights it.</summary>
        bool Carries(Stretch s, Law law)
        {
            LawBook book = LawDesk.Book;
            if (book == null) return false;
            if (book.Between(s.From.Id, s.To.Id) == law) return true;
            if (s.From.Step < 0 || s.To.Step <= s.From.Step + 1) return false;
            for (int k = s.To.Step; k > s.From.Step; k--)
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
                f.Stem = new Mesh { name = "Law formula line" };
                f.Stem.MarkDynamic();
                f.StemView = AddMesh("Law formula line " + i, f.Stem, material);
                f.StemView.enabled = false;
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
                Destroy(f.Stem);
                Destroy(f.Material);
            }
        }

        /// <summary>Which formulas stand where, and how bright; nothing while something is touched, or a tour or a film runs.</summary>
        void TickFormulas(CameraRig rig, float dt)
        {
            if (formulas[0] == null) return;
            // only where the picture is at rest: in a flight every name is away, and a formula would ride along alone; a place found
            // in one view is none in another
            if (rig.Flying || root.CurrentPreset != formulaView)
            {
                formulaView = root.CurrentPreset;
                foreach (Formula f in formulas)
                {
                    f.Law = null;
                    f.At = null;
                    Hide(f);
                }

                // names and dates come back one after another after it: looked for once they stand
                nextSeek = GraphTime.Now + 0.9f;
            }

            // (in "Everything" the equations stand round the drawing of the rules, under the Big Bang)
            bool quiet = Shown <= 0 || Touched != null || LawUi.Quiet || rig.Flying || root.CurrentPreset?.Id == "overview";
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
                // its bead went: so does it
                bool there = dots[f.At.Index].InView && dots[f.At.Index].Alpha > 0.05f;
                float fade = Mathf.MoveTowards(f.Fade, f.Want && there ? 1 : 0, dt * (f.Want && there ? 2.2f : 5f));
                f.Fade = fade;
                if (fade <= 0 && !(f.Want && there))
                {
                    f.Law = null;
                    f.At = null;
                    Hide(f);
                    continue;
                }

                if (there) Draw(f);
                else Hide(f);
            }

            PointFormulas(rig.Cam);
        }

        static void Hide(Formula f)
        {
            f.View.enabled = false;
            f.StemView.enabled = false;
        }

        /// <summary>Gives the formulas their beads: those that stand keep theirs while there is room.</summary>
        void Seek(Camera cam)
        {
            int most = SystemInfo.deviceType == DeviceType.Handheld ? 2 : MaxFormulas;
            SeeCurve(cam);
            shownNames.Clear();
            root.Labels.Shown(shownNames);

            for (int i = 0; i < formulas.Length; i++)
            {
                Formula f = formulas[i];
                f.Want = false;
                if (f.Law == null || i >= most) continue;
                // where it stands if that is still free, else another place by its bead
                f.Want = (kept.Contains(f.At) || beside.Contains(f.At)) && LawInto(f.At) == f.Law && dots[f.At.Index].InView
                    && !Covered(dots[f.At.Index].Screen) && Vector2.Dot(f.Off.normalized, InsideOnScreen(f.At)) > 0.15f && Free(cam, Padded(f.Rect(dots[f.At.Index].Screen)), f) && Stem(f.At, f.Off, f.Half, f, out f.Near, out f.Far);
                // (one that finds none fades where it stands)
                if (f.Want || f.Fade > 0 || !Place(cam, f.At, f.Law, f, out Vector2 half, out Vector2 off, out Vector2 near, out Vector2 far)) continue;
                f.Half = half;
                f.Off = off;
                f.Near = near;
                f.Far = far;
                f.Want = true;
            }

            int standing = 0;
            foreach (Formula f in formulas) standing += f.Want ? 1 : 0;
            while (standing < most)
            {
                Formula free = null;
                foreach (Formula f in formulas)
                {
                    if (f.Law == null) free = f;
                }

                if (free == null) return;
                TurningPoint best = null;
                Law bestLaw = null;
                Vector2 bestHalf = default, bestOff = default, bestNear = default, bestFar = default;
                float score = float.MinValue;
                for (int k = 0; k < kept.Count + beside.Count; k++)
                {
                    TurningPoint p = k < kept.Count ? kept[k] : beside[k - kept.Count];
                    if (!dots[p.Index].InView || dots[p.Index].Alpha < 0.5f || Covered(dots[p.Index].Screen)) continue;
                    // apart from those that stand, and of the turns everyone can name first
                    float apart = 900 * ScreenLayout.UiScale;
                    foreach (Formula f in formulas)
                    {
                        if (f.Law != null && f.Want) apart = Mathf.Min(apart, (dots[f.At.Index].Screen - dots[p.Index].Screen).magnitude);
                    }

                    float s = apart - 6f * p.Rank * ScreenLayout.UiScale;
                    if (s <= score) continue;
                    Law law = LawInto(p);
                    if (law == null || Hung(law) || !Place(cam, p, law, null, out Vector2 half, out Vector2 off, out Vector2 near, out Vector2 far)) continue;
                    best = p;
                    bestLaw = law;
                    bestHalf = half;
                    bestOff = off;
                    bestNear = near;
                    bestFar = far;
                    score = s;
                }

                if (best == null) return;
                Texture2D picture = LawDesk.Picture(bestLaw.formula);
                if (picture == null) return;
                free.At = best;
                free.Law = bestLaw;
                free.Half = bestHalf;
                free.Off = bestOff;
                free.Near = bestNear;
                free.Far = bestFar;
                free.Want = true;
                free.Fade = 0;
                free.Drawn = default;
                free.Material.mainTexture = picture;
                standing++;
            }
        }

        /// <summary>The curve as the view shows it, in as many points as keep them close.</summary>
        void SeeCurve(Camera cam)
        {
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            WarpState w = GraphWarp.Current;
            float from = 1, to = DeepTime.NowArc;
            if (w.Unroll > 0.5f)
            {
                from = Mathf.Min(from, ArcAt(-w.FadeHalfLength * 1.15, w));
                to = Mathf.Max(to, ArcAt(w.FadeHalfLength * 1.15, w));
            }

            for (int i = 0; i < curveWay.Length; i++)
                Screen(m, GraphWarp.ToWorld(Mathf.Lerp(from, to, i / (curveWay.Length - 1f)), 0, 0), cam.pixelWidth, cam.pixelHeight, out curveWay[i]);
        }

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
        /// The size of a law's formula and a free place for it by its bead, with the line that joins them: on the inner side of the
        /// curve first, then turned from there; the same once more with the least letters. False where nowhere is free.
        /// </summary>
        bool Place(Camera cam, TurningPoint p, Law law, Formula self, out Vector2 half, out Vector2 off, out Vector2 near, out Vector2 far)
        {
            LawFormula f = law.formula;
            const float least = LeastEm / LawFormula.Letter;
            float s = Mathf.Clamp(FormulaHeight / Mathf.Max(f.h, 1), least, MostEm / LawFormula.Letter);
            if (f.w * s > WidestFormula) s = Mathf.Max(least, WidestFormula / f.w);
            return Place(cam, p, f, s, self, out half, out off, out near, out far)
                || s > 1.1f * least && Place(cam, p, f, least, self, out half, out off, out near, out far);
        }

        bool Place(Camera cam, TurningPoint p, LawFormula f, float s, Formula self, out Vector2 half, out Vector2 off, out Vector2 near, out Vector2 far)
        {
            float px = ScreenLayout.LabelScale;
            half = new Vector2(f.w * s, f.h * s) * (0.5f * px);
            off = near = far = default;
            if (2 * half.x > WidestFormula * px * 1.02f) return false;
            float pad = GroundReach * px;
            Vector2 all = half + new Vector2(pad, pad), bead = dots[p.Index].Screen, inside = InsideOnScreen(p);
            foreach (float away in Away)
            {
                foreach (float turn in Turns)
                {
                    Vector2 way = Quaternion.Euler(0, 0, turn) * inside;
                    off = way * (away * px + Mathf.Abs(way.x) * all.x + Mathf.Abs(way.y) * all.y);
                    if (Free(cam, new Rect(bead + off - all, 2 * all), self) && Stem(p, off, half, self, out near, out far)) return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The short line from a formula to its bead: from just off its letters to the bead, or to the bead's own name where that
        /// stands between them. It passes no other name and no formula.
        /// </summary>
        bool Stem(TurningPoint p, Vector2 off, Vector2 half, Formula self, out Vector2 near, out Vector2 far)
        {
            float px = ScreenLayout.LabelScale;
            Vector2 bead = dots[p.Index].Screen, back = -off;
            float out_ = Mathf.Min((half.x + 5 * px) / Mathf.Max(Mathf.Abs(back.x), 1e-3f), (half.y + 4 * px) / Mathf.Max(Mathf.Abs(back.y), 1e-3f));
            far = off + back * Mathf.Min(out_, 1);
            near = back.normalized * -9f * px;
            float length = (far - near).magnitude;
            if (length < LeastStem * px) return false;
            Vector2 step = (near - far) / length;
            Rect own = OwnName(p);
            for (float t = 0; t <= length; t += 2 * px)
            {
                Vector2 at = bead + far + step * t;
                if (own.Contains(at))
                {
                    near = far + step * Mathf.Max(t - 3 * px, 0);
                    return t - 3 * px >= LeastStem * px;
                }

                Rect dot = new Rect(at.x - px, at.y - px, 2 * px, 2 * px);
                foreach (Formula f in formulas)
                {
                    if (f != self && f.Law != null && f.Want && f.Rect(dots[f.At.Index].Screen).Overlaps(dot)) return false;
                }

                foreach ((LabelSpec spec, Rect letters, float _) in shownNames)
                {
                    if (spec.Color.a > 0 && spec.Soft != 0 && letters.Overlaps(dot)) return false;
                }
            }

            return true;
        }

        /// <summary>Where the name of a bead stands on screen, a little wider than its letters; nothing where it says none.</summary>
        Rect OwnName(TurningPoint p)
        {
            Rect all = default;
            float room = 6 * ScreenLayout.LabelScale;
            for (int i = 0; i < labels.Count; i++)
            {
                if (labelPoints[i] != p) continue;
                foreach ((LabelSpec spec, Rect letters, float _) in shownNames)
                {
                    if (spec != labels[i]) continue;
                    Rect r = Rect.MinMaxRect(letters.xMin - room, letters.yMin - room, letters.xMax + room, letters.yMax + room);
                    all = all.width > 0 ? Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax)) : r;
                }
            }

            return all;
        }

        /// <summary>A bead behind a card or the column: nothing can be joined to it.</summary>
        static bool Covered(Vector2 at)
        {
            Rect r = new Rect(at.x - 2, at.y - 2, 4, 4);
            return CausePanel.Current != null && CausePanel.Current.Covers(r) || LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)
                || LawColumn.Current != null && LawColumn.Current.Covers(r);
        }

        /// <summary>Nothing that says something stands there, and neither a bead nor the curve.</summary>
        bool Free(Camera cam, Rect r, Formula self)
        {
            float ui = ScreenLayout.UiScale, w = cam.pixelWidth, h = cam.pixelHeight, canvas = UiFactory.CanvasScale;
            if (r.xMin < 8 * ui || r.xMax > w - 8 * ui || r.yMax > h - 8 * ui) return false;
            // over the bar of views, and over the whole line of the key: what stands in it reads as part of it
            if (r.yMin < Mathf.Max(98f, Director.PanelPlacement.LegendTop + 6) * canvas) return false;
            // the title at the top left, and the buttons at the top right
            if (r.yMax > h - 110 * canvas && (r.xMin < 640 * canvas || r.xMax > w - 390 * canvas)) return false;
            float room = NameRoom * ScreenLayout.LabelScale;
            Rect wide = Rect.MinMaxRect(r.xMin - room, r.yMin - room, r.xMax + room, r.yMax + room);
            if (root.Labels.Meets(wide)) return false;
            // what names keep out from under, it does too: the mark where a law began to rule among it
            if (root.Labels.UnderHud(r)) return false;
            if (CausePanel.Current != null && CausePanel.Current.Covers(r)) return false;
            if (LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)) return false;
            if (LawColumn.Current != null && LawColumn.Current.Covers(r)) return false;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i].InView && dots[i].Want > 0.3f && wide.Contains(dots[i].Screen)) return false;
            }

            for (int i = 1; i < curveWay.Length; i++)
            {
                if (Crosses(wide, curveWay[i - 1], curveWay[i])) return false;
            }

            foreach (Formula f in formulas)
            {
                if (f != self && f.Law != null && f.Want && f.Rect(dots[f.At.Index].Screen).Overlaps(wide)) return false;
            }

            return true;
        }

        /// <summary>Whether a formula stands there: the note of the light that passes keeps off it.</summary>
        public bool Written(Rect r)
        {
            foreach (Formula f in formulas)
            {
                if (f != null && f.Law != null && f.Want && Padded(f.Rect(dots[f.At.Index].Screen)).Overlaps(r)) return true;
            }

            return false;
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

        static readonly Color FormulaInk = new Color(0.93f, 0.94f, 0.96f), StemInk = new Color(0.55f, 0.57f, 0.62f);

        /// <summary>One quad about the bead, a little wider than the letters for their ground, and the line to it.</summary>
        void Draw(Formula f)
        {
            float alpha = f.Fade * Shown * dots[f.At.Index].Fade;
            Color ink = (f == pointedFormula ? Color.white : FormulaInk).linear;
            ink.a = alpha;
            f.View.enabled = f.StemView.enabled = alpha > 0.004f;
            Vector3 world = dots[f.At.Index].World;
            (Vector3, Vector2, Vector2, Vector2, Color) now = (world, f.Half, f.Off, f.Near, ink);
            if (now.Equals(f.Drawn)) return;
            f.Drawn = now;

            LawFormula at = f.Law.formula;
            Rect cut = at.Place;
            float pad = GroundReach * ScreenLayout.LabelScale, perPx = at.h / (2 * f.Half.y) / LawFormula.Size;
            Vector2 grow = new Vector2(pad, pad), uvGrow = grow * perPx;
            for (int i = 0; i < 4; i++)
            {
                float x = i == 1 || i == 2 ? 1 : -1, y = i >= 2 ? 1 : -1;
                quad[i] = world;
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

            // the line: a narrow quad in pixels about the bead's point
            float half = StemWide * 0.5f * ScreenLayout.UiScale + 1;
            Vector2 along = (f.Far - f.Near).normalized, across = new Vector2(-along.y, along.x) * half;
            Color grey = StemInk.linear;
            grey.a = alpha;
            for (int i = 0; i < 4; i++)
            {
                float side = i == 0 || i == 3 ? -1 : 1;
                Vector2 offset = (i < 2 ? f.Near : f.Far) + across * side;
                stemA[i] = new Vector4(side, StemWide * ScreenLayout.UiScale, 2, 0);
                stemB[i] = new Vector4(offset.x, offset.y, -1, 0);
                quadColor[i] = grey;
            }

            f.Stem.SetVertices(quad);
            f.Stem.SetUVs(0, quad);
            f.Stem.SetUVs(1, quad);
            f.Stem.SetUVs(2, stemA);
            f.Stem.SetUVs(3, stemB);
            f.Stem.SetColors(quadColor);
            if (f.Stem.GetIndexCount(0) == 0) f.Stem.SetTriangles(Triangles, 0, false);
            f.Stem.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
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
                    if (f.Law != null && f.Fade > 0.5f && f.Rect(dots[f.At.Index].Screen).Contains(PointerInput.Position)) under = f;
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
            Vector2 size = UiFactory.CanvasSize;
            string words = LawUi.Rich(f.Law.name);
            if (nameWords.text != words)
            {
                nameWords.text = words;
                nameWide = HudKit.Measure(nameWords, words).x + 22;
            }

            float wide = nameWide;
            Rect r = f.Rect(dots[f.At.Index].Screen);
            float x = Mathf.Clamp(r.center.x / k - wide * 0.5f, 8, size.x - wide - 8), y = size.y - r.yMin / k + 8;
            // over the formula where the name would reach into the bar of views or the key
            if (y + 30 > size.y - Mathf.Max(132, Director.PanelPlacement.LegendTop + 6)) y = size.y - r.yMax / k - 38;
            HudKit.PlaceTopLeft(nameTag, x, y, new Vector2(wide, 30));
        }
    }
}
