using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Axis;
using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// The light of the rules. From time to time one runs from the middle of E8 out along a branch to one equation, which shines and fades. While a
    /// law is shown, its light runs the other way: from its equation back through E8 into the Big Bang and along our line to the moment it began to
    /// rule, leaves a trace, and shines there. "Go there" flies to that moment.
    /// </summary>
    public sealed partial class RootsLayer
    {
        /// <summary>Lights: a comet of so many, the trace of so many pieces and the glow at its end.</summary>
        const int Tail = 18, TraceMost = 300, Quads = Tail + TraceMost + 2, PathPoints = 72;

        /// <summary>A matter law from this short after the Big Bang holds from the beginning: going to it is going to its root.</summary>
        const double Beginning = 1e6;

        Mesh light;
        MeshRenderer lightR;
        readonly Vector3[] at = new Vector3[Quads * 4], next = new Vector3[Quads * 4];
        readonly Vector4[] corner = new Vector4[Quads * 4];
        readonly Color[] hue = new Color[Quads * 4];

        readonly Vector3[] route = new Vector3[TraceMost + 1];
        readonly float[] routeAt = new float[TraceMost + 1];

        /// <summary>The piece of the way that ends at a point lies under an equation: no light is seen there.</summary>
        readonly bool[] under = new bool[TraceMost + 1];

        int routeLength;
        float routeAll;
        float sinceShown;

        /// <summary>Where the shown law's light shines, in the world; false while nothing shines.</summary>
        internal bool Shines { get; private set; }

        internal Vector3 ShineAt { get; private set; }

        /// <summary>From there the way to the inside of the ring.</summary>
        internal Vector3 ShineIn { get; private set; }

        void BuildLight(Material material)
        {
            light = new Mesh { name = "RootLights" };
            light.MarkDynamic();
            int[] tris = new int[Quads * 6];
            for (int q = 0; q < Quads; q++)
            {
                int v = q * 4, t = q * 6;
                (tris[t], tris[t + 1], tris[t + 2], tris[t + 3], tris[t + 4], tris[t + 5]) = (v, v + 1, v + 2, v + 2, v + 1, v + 3);
            }

            light.SetVertices(at);
            light.SetTriangles(tris, 0);
            light.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
            lightR = AddMesh("RootLights", light, material);
            lightR.enabled = false;
        }

        void DropLight()
        {
            if (lightR == null) return;
            Destroy(lightR.sharedMaterial);
            Destroy(light);
        }

        void OnShown(Law law)
        {
            sinceShown = 0;
            GraphRoot root = GraphRoot.Instance;
            if (root != null) root.Labels.MarkDirty();
        }

        readonly int[] steps = new int[16];

        void Step(Vector3 world, bool hidden = false)
        {
            if (routeLength >= TraceMost || routeLength > 0 && (route[routeLength - 1] - world).sqrMagnitude <= 1e-10f) return;
            under[routeLength] = hidden;
            route[routeLength++] = world;
        }

        /// <summary>A piece of a branch from one place of the sheet to the next: where an equation stands across it, the branch is broken off.</summary>
        void Piece(RootsSheet s, Vector2 a, Vector2 b)
        {
            for (float t = 0; t < 1;)
            {
                float first = 1, last = 1;
                foreach (RootItem i in s.Items)
                {
                    if (i.Twig != null || !i.Written) continue;
                    Rect box = i.Box;
                    if (i.Name.width > 0) box.yMin = Mathf.Min(box.yMin, i.Name.yMin);
                    if (!Across(box, a, b, out float from, out float to) || to <= t + 1e-4f || from >= first) continue;
                    (first, last) = (Mathf.Max(from, t), to);
                }

                if (first > t) Step(World(s, Vector2.Lerp(a, b, first)));
                if (first >= 1) return;
                Step(World(s, Vector2.Lerp(a, b, last)), true);
                t = last;
            }
        }

        /// <summary>Between which shares of its way a straight line runs through a box.</summary>
        static bool Across(Rect box, Vector2 a, Vector2 b, out float from, out float to)
        {
            (from, to) = (0, 1);
            for (int k = 0; k < 2; k++)
            {
                float way = b[k] - a[k], lo = box.min[k] - a[k], hi = box.max[k] - a[k];
                if (Mathf.Abs(way) < 1e-5f)
                {
                    if (lo > 0 || hi < 0) return false;
                    continue;
                }

                (lo, hi) = way > 0 ? (lo / way, hi / way) : (hi / way, lo / way);
                (from, to) = (Mathf.Max(from, lo), Mathf.Min(to, hi));
            }

            return from < to;
        }

        /// <summary>From an equation back to E8: along its twig, up its stem and along its branch. Returns the point of E8 the branch leaves.</summary>
        int Back(RootsSheet s, RootItem i)
        {
            if (i.Twig != null)
            {
                for (int k = i.Twig.Length - 1; k >= 0; k--) Step(World(s, i.Twig[k]));
            }

            float[] way = s.Layout.ways.Length > i.Way && i.Way >= 0 ? s.Layout.ways[i.Way] : null;
            if (way == null)
            {
                // round the small E8 every kind has a line of its own: the one that ends nearest to it
                Vector2[] line = null;
                float best = float.MaxValue;
                foreach ((Vector2[] p, int _) in s.Limbs)
                {
                    float d = Away(i.Box, p[p.Length - 1]);
                    if (d >= best) continue;
                    best = d;
                    line = p;
                }

                if (line == null) return -1;
                for (int k = line.Length - 1; k >= 0; k--) Step(World(s, line[k]));
                return data.Outer(line[0] - s.Layout.Centre);
            }

            int n = way.Length / 2;
            Vector2 last = i.Twig != null ? i.Twig[0] : new Vector2(way[2 * n - 2], i.Box.yMax);
            if (i.Twig == null) Step(World(s, last));
            for (int k = n - 1; k >= 0; k--)
            {
                Vector2 to = new Vector2(way[2 * k], way[2 * k + 1]);
                Piece(s, last, to);
                last = to;
            }

            return data.Outer(new Vector2(way[0], way[1]) - s.Layout.Centre);
        }

        int stepFrom = -1, stepTo = -1, stepCount;

        void InStar(int from, int to)
        {
            if (from != stepFrom || to != stepTo) (stepFrom, stepTo, stepCount) = (from, to, data.Through(from, to, steps));
            for (int k = 0; k < stepCount; k++) Step(stage.TransformPoint(place.At + data.Points[steps[k]] * place.Radius));
        }

        /// <summary>The way of a shown law's light in the world: from its equation (none: from the Big Bang) through E8 into the Big Bang, then along
        /// our line to so long ago.</summary>
        void Route(RootsSheet s, RootItem i, double yearsAgo)
        {
            routeLength = 0;
            if (i != null)
            {
                int leaves = Back(s, i);
                bool small = stand != Stand.Rules && strand != null;
                if (leaves >= 0) InStar(leaves, data.Outer(small ? strand[0] : Vector2.up));
                if (small)
                {
                    foreach (Vector2 p in strand) Step(World(s, p));
                }
            }

            Step(stage.position);
            float first = DeepTime.Arc(DeepTime.AgeU), last = yearsAgo >= DeepTime.AgeU * 0.99999 ? first : DeepTime.Arc(Math.Max(yearsAgo, 1));
            if (first - last > 1e-6f)
            {
                for (int k = 0; k <= PathPoints; k++) Step(GraphWarp.ToWorld(Mathf.Lerp(first, last, k / (float)PathPoints), TimeAxisLayer.AxisY, TimeAxisLayer.RingRho));
            }

            Measure();
        }

        /// <summary>The way of the light that comes from time to time: from the innermost ring out to an equation.</summary>
        void RouteOut(RootsSheet s, RootItem i)
        {
            routeLength = 0;
            int leaves = Back(s, i);
            if (leaves >= 0) InStar(leaves, -1);
            Step(stage.TransformPoint(place.At));
            Array.Reverse(route, 0, routeLength);
            if (routeLength > 1) Array.Reverse(under, 1, routeLength - 1);
            Measure();
        }

        void Measure()
        {
            routeAll = 0;
            routeAt[0] = 0;
            for (int k = 1; k < routeLength; k++)
            {
                routeAll += (route[k] - route[k - 1]).magnitude;
                routeAt[k] = routeAll;
            }
        }

        Vector3 AlongRoute(float gone) => AlongRoute(gone, out _);

        Vector3 AlongRoute(float gone, out bool hidden)
        {
            hidden = false;
            if (routeLength < 2) return routeLength == 1 ? route[0] : Vector3.zero;
            gone = Mathf.Clamp(gone, 0, routeAll);
            int i = 1;
            while (i < routeLength - 1 && routeAt[i] < gone) i++;
            hidden = under[i];
            float step = routeAt[i] - routeAt[i - 1];
            return Vector3.Lerp(route[i - 1], route[i], step > 1e-6f ? (gone - routeAt[i - 1]) / step : 0);
        }

        /// <summary>A light at a place, a trace from one place to the next, or a glow between two.</summary>
        void Quad(ref int q, Vector3 a, Vector3 b, float size_, Color c, bool trace, bool glow = false)
        {
            if (q >= Quads) return;
            int v = q++ * 4;
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1 : 1, y = i < 2 ? -1 : 1;
                at[v + i] = trace && i >= 2 ? b : a;
                // a trace looks from each end along itself
                next[v + i] = trace ? (i >= 2 ? b + (b - a) : b) : a;
                corner[v + i] = new Vector4(x, trace && !glow ? 0 : y, size_, glow ? 2 : trace ? 1 : 0);
                hue[v + i] = c;
            }
        }

        /// <summary>So many pixels at 1080p, in the world, this far from the eye.</summary>
        static float Pixels(Camera cam, Vector3 p, float px)
        {
            float deep = Mathf.Max(0.1f, Vector3.Dot(p - cam.transform.position, cam.transform.forward));
            return px * LabelSystem.UiScale * deep * 2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / cam.pixelHeight;
        }

        /// <summary>The equation the light of the moment runs to; how long it has been on its way or, below zero, waits; how brightly the
        /// equation shines after it came.</summary>
        RootItem goal;

        RootsSheet goalOn;
        float running = -2.5f, arrived;
        int rounds;

        void TickLight(CameraRig rig, bool away, float dt)
        {
            Law open = LawDesk.Shown;
            RootsSheet s = Standing();
            int q = 0;
            Shines = false;
            bool here = !away && !FrontierRoot.Here;
            float t = (float)(FlowClock.Seconds % 100000);
            RootItem shown = null;
            if (open != null && here)
            {
                goal = null;
                arrived = 0;
                running = -3;
                sinceShown += dt;
                shown = s?.Of(open.id);
                // round the small E8 stand the kinds: the light comes from the kind the law is of
                if (s != null && shown == null && stand != Stand.Rules && open.forms.Length > 0) shown = s.Of(RootsData.KindKey + open.forms[0]);
                // what fell never ruled: its equation stands out, and no light runs from it
                if (open.Grade != LawGrade.Fell)
                {
                    Route(s, shown, open.YearsAgo);
                    float grown = Smooth(sinceShown / 1.8f) * routeAll, from_ = 0;
                    // the trace, as far as the light has come
                    for (int i = 1; i < routeLength && from_ < grown; i++)
                    {
                        float to = Mathf.Min(routeAt[i], grown);
                        Vector3 a = route[i - 1];
                        if (!under[i] && to - from_ > 1e-5f) Quad(ref q, a, AlongRoute(to), Pixels(rig.Cam, a, 2.8f), new Color(1, 1, 1, 0.45f), true);
                        from_ = routeAt[i];
                    }

                    float run = Frac(t / 3.4f) * 1.25f;
                    if (sinceShown > 1.8f && run <= 1) Comet(ref q, rig.Cam, run, 1);
                    if (sinceShown >= 1.7f && routeLength > 0)
                    {
                        Vector3 end = route[routeLength - 1];
                        float beat = 1 + 0.2f * Mathf.Sin(t * 3.2f);
                        Quad(ref q, end, end, Pixels(rig.Cam, end, 26 * beat), Color.white, false);
                        Shines = true;
                        ShineAt = end;
                        ShineIn = -GraphWarp.NormalAt(DeepTime.Arc(Math.Clamp(open.YearsAgo, 1, DeepTime.AgeU)), GraphWarp.Current);
                    }
                }
            }
            else if (s != null && here)
            {
                running += dt;
                if (goal == null || goalOn != s)
                {
                    arrived = 0;
                    // one equation after another, in an order that jumps about
                    if (running >= 0 && turned <= 0 && Next(s)) goalOn = s;
                }
                else
                {
                    const float Takes = 3.6f;
                    if (running < Takes)
                    {
                        RouteOut(s, goal);
                        float run = running / Takes;
                        Comet(ref q, rig.Cam, Smooth(run), Mathf.Clamp01(run * 8) * Mathf.Clamp01((1 - run) * 12));
                        arrived = Mathf.Clamp01((run - 0.93f) * 16);
                    }
                    else
                    {
                        arrived = Mathf.Clamp01(1 - (running - Takes - 0.8f) / 1.6f);
                        if (arrived <= 0)
                        {
                            goal = null;
                            running = -4.5f;
                            // between two lights E8 turns by one step
                            turned = 1e-4f;
                        }
                    }
                }
            }
            else
            {
                goal = null;
                running = Mathf.Min(running, -1);
            }

            if (turned > 0)
            {
                turned += dt / 3.2f;
                if (turned >= 1) turned = 0;
            }

            // what shines: the equation under the pointer or that of the shown law, and the one a light has come to
            if (s != null)
            {
                RootItem first = shown ?? over;
                bool light_ = goal != null && goalOn == s;
                s.Lit = new Vector4(first?.Number ?? 0, first != null ? 1 : 0, light_ ? goal.Number : over != null ? over.Number : 0, light_ ? arrived : over != null ? 1 : 0);
                if (light_ && arrived > 0) Glow(ref q, rig.Cam, s, goal, arrived);
                if (over != null && over.Written) Glow(ref q, rig.Cam, s, over, 1);
                if (shown != null && shown != over && shown.Written) Glow(ref q, rig.Cam, s, shown, 1);
            }

            if (q == 0)
            {
                if (lightR.enabled) lightR.enabled = false;
                return;
            }

            Array.Clear(corner, q * 4, (Quads - q) * 4);
            light.SetVertices(at);
            light.SetNormals(next);
            light.SetUVs(0, corner);
            light.SetColors(hue);
            if (!lightR.enabled) lightR.enabled = true;
        }

        /// <summary>A soft light behind an equation, as broad as it is.</summary>
        void Glow(ref int q, Camera cam, RootsSheet s, RootItem i, float k)
        {
            float wide = i.Box.width * 0.5f + i.Box.height * 0.6f;
            Vector3 a = World(s, i.Box.center - new Vector2(wide, 0)), b = World(s, i.Box.center + new Vector2(wide, 0));
            // (the larger it is on the screen, the fainter: a breath of light, never a plate)
            float high = i.Box.height * place.Radius / s.Layout.star[2], faint = Mathf.Clamp(30 * LabelSystem.UiScale / Mathf.Max(1, high * pixels), 0.35f, 1);
            Quad(ref q, a, b, high * 1.1f, new Color(1, 1, 1, 0.075f * faint * k), true, true);
        }

        bool Next(RootsSheet s)
        {
            int n = s.Items.Count;
            for (int k = 0; k < n; k++)
            {
                RootItem i = s.Items[(rounds++ * 37 + 11) % n];
                if (!i.Written) continue;
                goal = i;
                running = 0;
                return true;
            }

            return false;
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>The light on its way: a cut stone of light and smaller ones behind it.</summary>
        void Comet(ref int q, Camera cam, float run, float show)
        {
            float gone = run * routeAll;
            // (so many pixels apart wherever it is: the stones of the light overlap and make a tail;
            // beside the small E8 it is smaller too)
            float big = Mathf.Clamp(place.Radius * pixels / Mathf.Max(0.5f, LabelSystem.UiScale) / 190, 0.45f, 1), step = Pixels(cam, AlongRoute(gone), 6.5f * big);
            for (int k = 0; k < Tail; k++)
            {
                float back = gone - k * step;
                if (back < 0) break;
                Vector3 p = AlongRoute(back, out bool hidden);
                if (hidden) continue;
                Quad(ref q, p, p, Pixels(cam, p, (17 - 0.7f * k) * big), new Color(1, 1, 1, show * (k == 0 ? 1 : 0.6f * (1 - k / (float)Tail))), false);
            }
        }

        // ------------------------------------------------------------------ Go there

        bool CanGo(Law law)
        {
            GraphRoot root = GraphRoot.Instance;
            if (law == null || !built || root == null || root.TourActive) return false;
            ViewPreset to = GoesTo(law, out int question), open = root.CurrentPreset;
            // no button where it would lead to what is open already
            return open == null || open.Id != to.Id || to.Id == RootsFrame.View && question != look;
        }

        /// <summary>A flight to the moment a law began to rule.</summary>
        void Go(Law law)
        {
            GraphRoot root = GraphRoot.Instance;
            if (law == null || root == null) return;
            ViewPreset to = GoesTo(law, out int question);
            if (to.Id == RootsFrame.View) Look(question, 2.2f, law.Forms.Count > 0 ? law.Forms[0].id : null);
            else root.Focus(to);
        }

        /// <summary>Where "Go there" leads: for a law that holds from the beginning to its equation ("The rules", near that question), else to
        /// the view of time that holds its first moment closest.</summary>
        ViewPreset GoesTo(Law law, out int question)
        {
            question = -1;
            if (law.from.HasValue && law.from.Value < Beginning)
            {
                // (plain loops here and below: an open card asks this in every frame, and nothing is taken for it)
                for (int i = 0; law.Forms.Count > 0 && question < 0 && i < data.questions.Length; i++)
                {
                    if (data.questions[i].id == law.Forms[0].question) question = i;
                }

                return ViewPresets.Get(RootsFrame.View);
            }

            double ago = law.YearsAgo;
            ViewPreset best = null;
            double span = double.MaxValue;
            IReadOnlyList<ViewPreset> views = ViewPresets.All;
            for (int i = 0; i < views.Count; i++)
            {
                ViewPreset p = views[i];
                // (no margin reaches back past the beginning of time: a view that starts there holds the first moments)
                if (p.Polar || p.Id == RootsFrame.View || p.YaOld < Math.Min(ago * 1.02, DeepTime.AgeU) || p.YaNew > ago * 0.98) continue;
                double width = Math.Log((p.YaOld + p.LogOffset) / (p.YaNew + p.LogOffset));
                // the fewer years it spreads over, the closer it holds the moment
                double wide = (p.YaOld - p.YaNew) * Math.Max(width, 0.1);
                if (wide >= span) continue;
                span = wide;
                best = p;
            }

            // from about one to four billion years ago no unrolled view holds the moment: "Life", which is rolled up, does
            if (best == null && ago > 9e8 && ago < 4.3e9) best = ViewPresets.Get("life");
            return best ?? ViewPresets.Initial;
        }
    }
}
