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
    /// small text, in the colour of the law's tier, on a dark ground of its own shape. Never over a date, a name or a sentence;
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

            public Rect Rect(Vector2 low) => new Rect(low + Off - Half, 2 * Half);
        }

        readonly Formula[] formulas = new Formula[MaxFormulas];
        readonly Vector3[] quad = new Vector3[4];
        readonly Vector2[] quadUv = new Vector2[4], quadOff = new Vector2[4];
        readonly Color[] quadColor = new Color[4];
        float nextSeek;
        Formula pointedFormula, pressedFormula;
        RectTransform tag;
        TextMeshProUGUI tagWords;
        float tagWide;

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
        }

        void DropFormulas()
        {
            LawDesk.PointedChanged -= LawPointedChanged;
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
            bool quiet = Shown <= 0 || Touched != null || LawUi.Quiet;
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
                // where its arc stands now; a little give, so that it does not come and go at the edge of the rules
                f.Want = Fits(f.Arc, 0.9f) && Place(cam, f.Arc, f.Law, f, out f.Half, out f.Off);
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
                float score = 0;
                foreach (Arc arc in route)
                {
                    float s = arc.Length * arc.Drop;
                    if (s <= score || arc.Want <= 0 || arc.Alpha < 0.3f || !Fits(arc, 1)) continue;
                    Law law = LawOf(arc);
                    if (law == null || Hung(law) || !Place(cam, arc, law, null, out Vector2 half, out Vector2 off)) continue;
                    best = arc;
                    bestHalf = half;
                    bestOff = off;
                    score = s;
                }

                if (best == null) return;
                free.Arc = best;
                free.Law = LawOf(best);
                free.Half = bestHalf;
                free.Off = bestOff;
                free.Want = true;
                free.Fade = 0;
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

        /// <summary>The size of a law's formula and a free place for it at the arc's lowest point: under it, else on it.</summary>
        bool Place(Camera cam, Arc arc, Law law, Formula self, out Vector2 half, out Vector2 off)
        {
            float px = ScreenLayout.LabelScale;
            LawFormula f = law.formula;
            float s = Mathf.Clamp(FormulaHeight / Mathf.Max(f.h, 1), LeastEm / LawFormula.Letter, MostEm / LawFormula.Letter);
            if (f.w * s > WidestFormula) s = Mathf.Max(LeastEm / LawFormula.Letter, WidestFormula / f.w);
            half = new Vector2(f.w * s, f.h * s) * (0.5f * px);
            off = default;
            if (2 * half.x > WidestFormula * px * 1.02f) return false;
            float pad = GroundReach * px;
            for (int at = 0; at < 3; at++)
            {
                off = new Vector2(0, at == 0 ? -half.y - pad - 3 * px : at == 1 ? half.y + pad + 3 * px : 0);
                Rect r = new Rect(arc.LowAt + off - half - new Vector2(pad, pad), 2 * (half + new Vector2(pad, pad)));
                if (Free(cam, r, self)) return true;
            }

            return false;
        }

        /// <summary>Nothing that says something stands there.</summary>
        bool Free(Camera cam, Rect r, Formula self)
        {
            float ui = ScreenLayout.UiScale, w = cam.pixelWidth, h = cam.pixelHeight, canvas = UiFactory.CanvasScale;
            // over the bar of views, and over the key at its left
            float foot = Mathf.Min(LensFoot, ScreenLayout.IsPortrait ? LensFoot : 98f);
            if (r.xMin < 8 * ui || r.xMax > w - 8 * ui || r.yMin < foot * canvas || r.yMax > h - 8 * ui) return false;
            if (!ScreenLayout.IsPortrait && r.yMin < FootLandscape * canvas && r.xMin < 900 * canvas) return false;
            // the title at the top left, and the buttons at the top right
            if (r.yMax > h - 110 * canvas && (r.xMin < 640 * canvas || r.xMax > w - 390 * canvas)) return false;
            if (root.Labels.Meets(r)) return false;
            if (CausePanel.Current != null && CausePanel.Current.Covers(r)) return false;
            if (LawCard.Current != null && LawCard.Current.Open && LawCard.Current.OnScreen.Overlaps(r)) return false;
            if (LawColumn.Current != null && LawColumn.Current.Covers(r)) return false;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i].InView && dots[i].Want > 0.3f && r.Contains(dots[i].Screen)) return false;
            }

            foreach (Formula f in formulas)
            {
                if (f != self && f.Law != null && f.Want && f.Rect(f.Arc.LowAt).Overlaps(r)) return false;
            }

            return true;
        }

        /// <summary>One quad about the arc's lowest point, a little wider than the letters for their ground.</summary>
        void Draw(Formula f)
        {
            LawFormula at = f.Law.formula;
            Rect cut = at.Place;
            float pad = GroundReach * ScreenLayout.LabelScale, perPx = at.h / (2 * f.Half.y) / LawFormula.Size;
            Vector2 grow = new Vector2(pad, pad), uvGrow = grow * perPx;
            float alpha = f.Fade * Shown * Mathf.Clamp01(f.Arc.Alpha / RestAlpha);
            // a little brighter than its arc; the one under the pointer brightest
            Color ink = Color.Lerp(LawUi.Ink(f.Law.Level), Color.white, f == pointedFormula ? 0.55f : 0.12f).linear;
            ink.a = alpha;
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
            f.View.enabled = alpha > 0.004f;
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
                if (tag != null && tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
                return;
            }

            if (tag == null)
            {
                Canvas canvas = UiFactory.CreateCanvas("Law names", 39, transform);
                tag = HudKit.FramedPanel(canvas.transform, "Name", 0.97f);
                tagWords = HudKit.Line(tag, "Words", "", 16, Color.white);
                tagWords.alignment = TextAlignmentOptions.Center;
                tagWords.rectTransform.Fill();
                tag.gameObject.SetActive(false);
            }

            float k = UiFactory.CanvasScale;
            tag.gameObject.SetActive(true); // before its words are measured
            Vector2 size = UiFactory.CanvasSize, low = f.Arc.LowAt;
            if (tagWords.text != f.Law.name)
            {
                tagWords.text = f.Law.name;
                tagWide = HudKit.Measure(tagWords, f.Law.name).x + 22;
            }

            float wide = tagWide;
            Rect r = f.Rect(low);
            float x = Mathf.Clamp(r.center.x / k - wide * 0.5f, 8, size.x - wide - 8), y = size.y - r.yMin / k + 8;
            if (y + 30 > size.y - FootLandscape) y = size.y - r.yMax / k - 38;
            HudKit.PlaceTopLeft(tag, x, y, new Vector2(wide, 30));
        }
    }
}
