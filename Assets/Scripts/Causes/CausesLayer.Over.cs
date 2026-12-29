using System.Collections.Generic;
using UnityEngine;
using Why.Humans;
using Why.Laws;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The laws over the ages of people (the book's <see cref="LawBook.Over"/>): in the dark above the streams the formula of each with its name, and from its foot
    /// a thin grey plumb line straight down to the mark of its moment on our own line, drawn behind what lies between. They are the formulas of the chain
    /// (CausesLayer.Formulas.cs) with another place: as high as there is room, the first of the list first. Only where time lies across the screen.
    /// </summary>
    public sealed partial class CausesLayer
    {
        /// <summary>So many at most on a wide screen, and on an upright one.</summary>
        const int MostOver = 4, MostOverTall = 2;

        /// <summary>So many letters are never broken into two lines.</summary>
        const int OneLine = 99;

        /// <summary>A plumb line at least so long is one (px at 1080p), and so far inside its formula it leaves its foot.</summary>
        const float LeastPlumb = 60f, PlumbInside = 14f;

        /// <summary>Before life and people in the order of drawing, so that they hide it.</summary>
        const int PlumbQueue = GraphMaterials.QueueLife - 1;

        static readonly Color PlumbInk = new Color(0.3f, 0.32f, 0.37f);

        /// <summary>The moments of the view that is open, in view, with their laws, the foremost first; empty where it has none.</summary>
        readonly List<(TurningPoint at, Law law)> moments = new List<(TurningPoint, Law)>();

        ViewPreset momentsOf;
        Material plumb;

        /// <summary>The upper edge of the streams on screen.</summary>
        readonly List<Vector2> streamsTop = new List<Vector2>(128);

        /// <summary>Whether the open view has laws over it.</summary>
        bool OverHere => moments.Count > 0 && !upright && GraphWarp.Current.Unroll > 0.5f;

        void Moments()
        {
            ViewPreset view = root.CurrentPreset;
            LawBook book = LawDesk.Book;
            if (view == momentsOf || book == null) return; // (a book not read yet is asked again)
            momentsOf = view;
            moments.Clear();
            if (view == null) return;
            foreach ((string id, Law law) in book.Over(view.Id))
            {
                TurningPoint p = Web.Points.Find(x => x.Id == id);
                if (p != null) moments.Add((p, law));
            }
        }

        /// <summary>The moments that have a law are marked and named at rest.</summary>
        void LightMoments()
        {
            if (!OverHere || Touched != null) return;
            foreach ((TurningPoint p, Law _) in moments)
            {
                if (!dots[p.Index].InView) continue;
                LightDot(p, 1, ChainBead);
                if (pointedFormula != null && pointedFormula.At == p) LightDot(p, 1, TouchedBead);
            }
        }

        void SeeStreams(Camera cam)
        {
            streamsTop.Clear();
            HumanWorld world = root.Context.Shared<HumanWorld>(HumanWorld.SharedKey);
            if (world == null || root.CurrentPreset.Id == "permian_triassic") return;
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            double oldest = root.CurrentPreset.YaOld;
            const int steps = 120;
            for (int i = 0; i <= steps; i++)
            {
                double ago = oldest * (steps - i) / steps;
                Vector3 edge = GraphWarp.ToWorld(DeepTime.Arc(ago), GraphStyle.HumansY, HumanWorld.HumanRho0 + world.LayerWidth(world.NowYear - ago));
                if (Screen(m, edge, cam.pixelWidth, cam.pixelHeight, out Vector2 at)) streamsTop.Add(at);
            }
        }

        /// <summary>The formulas over the streams: each keeps its place while that is free, and a free one is looked for from the top down.</summary>
        void SeekOver(Camera cam)
        {
            int most = ScreenLayout.IsPortrait ? MostOverTall : MostOver, standing = 0;
            SeeStreams(cam);
            SeeCurve(cam);
            shownNames.Clear();
            root.Labels.Shown(shownNames);
            amongStrands = false;
            lanes.Clear();
            foreach (Formula f in formulas)
            {
                if (f.Law == null) continue;
                Vector2 bead = dots[f.At.Index].Screen;
                f.Want = standing < most && moments.Contains((f.At, f.Law)) && dots[f.At.Index].InView && Clear(cam, f.Spot, bead, f);
                standing += f.Want ? 1 : 0;
            }

            // where some found no place, they are not looked for again before something has changed
            (int, int, int, int) seen = (root.Rig.Version, GraphWarp.Version, root.Labels.Layouts, standing);
            if (standing >= most || seen.Equals(searched) && GraphTime.Now < searchedAt + SearchAgain) return;
            foreach ((TurningPoint p, Law law) in moments)
            {
                if (standing >= most) break;
                if (Hung(law) || !dots[p.Index].InView) continue;
                Formula free = null;
                foreach (Formula f in formulas)
                {
                    if (f.Law == null) free = f;
                }

                if (free == null || !PlaceOver(cam, p, law, out Spot spot)) continue;
                Texture2D picture = LawDesk.Picture(law.formula);
                if (picture == null) continue;
                free.At = p;
                free.Law = law;
                free.Spot = spot;
                free.Want = true;
                free.Fade = 0;
                free.Drawn = default;
                free.Material.mainTexture = picture;
                Write(free);
                standing++;
            }

            searched = (root.Rig.Version, GraphWarp.Version, root.Labels.Layouts, standing);
            searchedAt = GraphTime.Now;
        }

        /// <summary>As high as there is room, straight over the moment, else a little aside as long as the line still leaves its foot.</summary>
        bool PlaceOver(Camera cam, TurningPoint p, Law law, out Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            LawFormula f = law.formula;
            float s = Mathf.Clamp(FormulaHeight / Mathf.Max(f.h, 1), LeastEm / LawFormula.Letter, MostEm / LawFormula.Letter);
            if (f.w * s > WidestFormula) s = WidestFormula / f.w;
            spot = new Spot { Half = new Vector2(f.w * s, f.h * s) * (0.5f * px), Words = SizeOf(WordsOf(p, law)), Say = Say.Under };
            if (Highest(cam, p, ref spot)) return true;
            // where the streams leave little dark over them: the least letters, and the name in one line
            s = Mathf.Min(s, LeastEm / LawFormula.Letter);
            spot = new Spot { Half = new Vector2(f.w * s, f.h * s) * (0.5f * px), Words = SizeOf(WordsOf(p, law, OneLine)), Say = Say.Under };
            return Highest(cam, p, ref spot);
        }

        bool Highest(Camera cam, TurningPoint p, ref Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            Vector2 bead = dots[p.Index].Screen;
            float wide = Mathf.Max(spot.Half.x, 0.5f * spot.Words.x), aside = wide - PlumbInside * px;
            // (under the title and the buttons)
            float top = cam.pixelHeight - 96 * UiFactory.CanvasScale;
            for (float y = top; y - 2 * spot.Half.y - spot.Words.y > bead.y + LeastPlumb * px; y -= 14 * px)
            {
                foreach (float k in Asides)
                {
                    spot.Off = new Vector2(k * aside, y - spot.Half.y - bead.y);
                    Plumb(ref spot);
                    if (Clear(cam, spot, bead, null)) return true;
                }
            }

            return false;
        }

        static readonly float[] Asides = { 0, -0.5f, 0.5f, -1, 1 };

        static void Plumb(ref Spot spot)
        {
            float px = ScreenLayout.LabelScale;
            spot.Near = new Vector2(0, 9 * px);
            spot.Far = new Vector2(0, spot.Off.y - spot.Half.y - spot.Words.y - 4 * px);
        }

        /// <summary>Free as every formula must be, wholly above the streams, and its line through no other formula.</summary>
        bool Clear(Camera cam, in Spot spot, Vector2 bead, Formula self)
        {
            if (!Free(cam, spot, bead, self)) return false;
            float px = ScreenLayout.LabelScale;
            Rect r = spot.Rect(bead);
            for (int i = 1; i < streamsTop.Count; i++)
            {
                Vector2 a = streamsTop[i - 1], b = streamsTop[i];
                float lo = Mathf.Min(a.x, b.x), hi = Mathf.Max(a.x, b.x);
                if (hi < r.xMin - 8 * px || lo > r.xMax + 8 * px) continue;
                if (Mathf.Max(a.y, b.y) > r.yMin - 10 * px) return false;
            }

            Rect line = new Rect(bead.x - 6 * px, bead.y, 12 * px, r.yMin - bead.y);
            foreach (Formula f in formulas)
            {
                if (f == self || f.Law == null || !f.Want) continue;
                Vector2 other = dots[f.At.Index].Screen;
                Rect o = f.Spot.Rect(other);
                if (line.Overlaps(o) || r.Overlaps(new Rect(other.x - 6 * px, other.y, 12 * px, o.yMin - other.y))) return false;
            }

            return true;
        }
    }
}
