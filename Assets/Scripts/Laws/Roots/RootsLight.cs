using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Axis;
using Why.Frontier;

namespace Why.Laws
{
    /// <summary>
    /// The light of the roots. From time to time one rises from a figure through its limb into the Big Bang and runs along our line to the present.
    /// While a law is shown, its light does that from its plate, leaves a trace, runs only as far as the moment the law began to rule, and shines
    /// there. "Go there" flies to that moment.
    /// </summary>
    public sealed partial class RootsLayer
    {
        /// <summary>Lights: a comet of so many, the trace of so many pieces and the glow at its end.</summary>
        const int Tail = 11, TraceMost = 240, Quads = Tail + TraceMost + 2, PathPoints = 72;

        /// <summary>A matter law from this short after the Big Bang holds from the beginning: going to it is going to its root.</summary>
        const double Beginning = 1e6;

        Mesh light;
        MeshRenderer lightR;
        readonly Vector3[] at = new Vector3[Quads * 4], next = new Vector3[Quads * 4];
        readonly Vector4[] corner = new Vector4[Quads * 4];
        readonly Color[] hue = new Color[Quads * 4];

        readonly Vector3[] route = new Vector3[TraceMost + 1];
        readonly float[] routeAt = new float[TraceMost + 1], routeSeen = new float[TraceMost + 1];
        int routeLength, onLimbs;
        float routeAll;
        float sinceShown;

        static readonly Color[] Lights = { new Color(1, 0.34f, 0.26f), new Color(0.45f, 1, 0.5f), new Color(0.5f, 0.68f, 1) };

        /// <summary>Where the shown law's light shines, in the world; false while nothing shines.</summary>
        internal bool Shines { get; private set; }

        internal Vector3 ShineAt { get; private set; }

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

        void OnShown(Law law)
        {
            sinceShown = 0;
            GraphRoot root = GraphRoot.Instance;
            if (root != null) root.Labels.MarkDirty();
        }

        /// <summary>How much of a root is drawn at a place of the fan (LwShown in LwRoot.hlsl): where it has faded out no light runs on nothing.</summary>
        float Seen(Vector3 c) => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lay.FadeFrom, lay.FadeTo, new Vector2(c.x * lay.Side, Mathf.Max(-c.y, 0)).magnitude));

        /// <summary>The way of a light in the world: from a figure or plate down its limbs to the Big Bang, then along our line to so long ago.</summary>
        void Route(int f, Vector3 from, bool limbsToo, double yearsAgo)
        {
            int n = 0;
            onLimbs = 0;
            if (limbsToo)
            {
                // (only where it is drawn: the small fan of "Cosmos" shows no figures and lets its limbs fade out)
                if (lay.Figures >= 0.05f)
                {
                    routeSeen[n] = Seen(data.forms[f].At);
                    route[n++] = World(from);
                }

                int side = build.SideLimb[f], main = build.MainLimb[data.forms[f].question];
                for (int l = 0; l < 2; l++)
                {
                    int limb = l == 0 ? side : main;
                    // from the tip back to where it began (the main limb from its fork, not from the point past it)
                    for (int i = build.Lines[limb].Length - 2; i >= 0 && n < TraceMost - PathPoints - 2; i--)
                    {
                        if (!Drawn(limb, i)) continue;
                        Vector3 q = LimbPoint(limb, i);
                        // a little before the limb, so that it is seen on it
                        q.z -= 0.16f;
                        routeSeen[n] = Seen(build.Lines[limb][i]);
                        route[n++] = World(q);
                    }
                }

                onLimbs = n;
            }

            routeSeen[n] = 1;
            route[n++] = World(Vector3.zero);
            float first = DeepTime.Arc(DeepTime.AgeU), last = yearsAgo >= DeepTime.AgeU * 0.99999 ? first : DeepTime.Arc(Math.Max(yearsAgo, 1));
            if (first - last > 1e-6f)
            {
                for (int i = 0; i <= PathPoints && n < TraceMost; i++)
                {
                    float u = Mathf.Lerp(first, last, i / (float)PathPoints);
                    routeSeen[n] = 1;
                    route[n++] = GraphWarp.ToWorld(u, TimeAxisLayer.AxisY, TimeAxisLayer.RingRho);
                }
            }

            routeLength = n;
            routeAll = 0;
            routeAt[0] = 0;
            for (int i = 1; i < n; i++)
            {
                routeAll += (route[i] - route[i - 1]).magnitude;
                routeAt[i] = routeAll;
            }
        }

        Vector3 AlongRoute(float gone, out int piece, out float seen)
        {
            piece = 0;
            seen = 1;
            if (routeLength < 2) return routeLength == 1 ? route[0] : Vector3.zero;
            gone = Mathf.Clamp(gone, 0, routeAll);
            int i = 1;
            while (i < routeLength - 1 && routeAt[i] < gone) i++;
            piece = i;
            float step = routeAt[i] - routeAt[i - 1], part = step > 1e-6f ? (gone - routeAt[i - 1]) / step : 0;
            seen = Mathf.Lerp(routeSeen[i - 1], routeSeen[i], part);
            return Vector3.Lerp(route[i - 1], route[i], part);
        }

        void Quad(ref int q, Vector3 a, Vector3 b, float size_, Color c, bool trace)
        {
            if (q >= Quads) return;
            int v = q++ * 4;
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1 : 1, y = i < 2 ? -1 : 1;
                at[v + i] = trace && i >= 2 ? b : a;
                // a trace looks from each end along itself
                next[v + i] = trace ? (i >= 2 ? b + (b - a) : b) : a;
                corner[v + i] = new Vector4(x, trace ? 0 : y, size_, trace ? 1 : 0);
                hue[v + i] = c;
            }
        }

        /// <summary>So many pixels at 1080p, in the world, this far from the eye.</summary>
        static float Pixels(Camera cam, Vector3 p, float px)
        {
            float deep = Mathf.Max(0.1f, Vector3.Dot(p - cam.transform.position, cam.transform.forward));
            return px * LabelSystem.UiScale * deep * 2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / cam.pixelHeight;
        }

        void TickLight(CameraRig rig, bool away)
        {
            Law open = LawDesk.Shown;
            float glint = 0;
            Vector3 glintAt = Vector3.zero;
            for (int i = 0; i < LimbMost; i++) limbs[i] = new Vector4(0, 1, 0, 0);
            for (int f = 0; f < data.forms.Length; f++)
            {
                // in a near look the limbs of the other questions go; what the pointer is over lights up, its whole root
                float lift = hot == Whole || hot == data.forms[f].question ? 0.34f : 0;
                Vector4 state = new Vector4(lift, 1 + lift, 1 - near[f], 0);
                limbs[build.SideLimb[f]] = state;
                limbs[build.MainLimb[data.forms[f].question]] = state;
            }

            int q = 0;
            Shines = false;
            bool here = !away && !FrontierRoot.Here;
            float t = (float)(FlowClock.Seconds % 100000);
            if (open != null && here)
            {
                sinceShown += GraphTime.Delta;
                RootPart plate = lay.Alpha > 0.3f ? PlateOf(open) : null;
                int f = plate != null ? plate.Figure : -1;
                // what fell never ruled: its piece stands out, and no light runs from it
                bool ruled = open.Grade != LawGrade.Fell;
                if (f >= 0 && ruled)
                {
                    limbs[build.SideLimb[f]] = new Vector4(1.1f, 1.3f, 0, 0);
                    limbs[build.MainLimb[data.forms[f].question]] = new Vector4(0.55f, 1.15f, 0, 0);
                }

                if (ruled) Route(f < 0 ? 0 : f, plate != null ? Standing(plate) : Vector3.zero, plate != null, open.YearsAgo);
                else routeLength = 0;
                if (!ruled) routeAll = 0;
                Color c = Lights[Mathf.Clamp((int)open.Level - 1, 0, 2)];
                float grown = Smooth(sinceShown / 1.8f) * routeAll;
                // the trace, as far as the light has come
                float from = 0;
                for (int i = 1; i < routeLength && from < grown; i++)
                {
                    float to = Mathf.Min(routeAt[i], grown);
                    Vector3 a = route[i - 1], b = AlongRoute(to, out int _, out float seen);
                    seen = 0.5f * (seen + routeSeen[i - 1]);
                    if (to - from > 1e-4f && seen > 0.01f) Quad(ref q, a, b, Pixels(rig.Cam, a, 4.5f), new Color(c.r, c.g, c.b, 0.55f * seen), true);
                    from = routeAt[i];
                }

                float run = Frac(t / 3.4f) * 1.25f;
                if (ruled && sinceShown > 1.8f && run <= 1) Comet(ref q, rig.Cam, run, c, 1, ref glint, ref glintAt);
                if (ruled && sinceShown >= 1.7f)
                {
                    Vector3 end = routeLength > 0 ? route[routeLength - 1] : stage.position;
                    float beat = 1 + 0.2f * Mathf.Sin(t * 3.2f);
                    Quad(ref q, end, end, Pixels(rig.Cam, end, 26 * beat), new Color(c.r, c.g, c.b, 1), false);
                    Quad(ref q, end, end, Pixels(rig.Cam, end, 10), new Color(1, 1, 1, 0.55f), false);
                    Shines = true;
                    ShineAt = end;
                }
            }
            else if (here && lay.Alpha > 0.5f && look < 0 && stand != Stand.None)
            {
                // one figure after another, in an order that jumps about
                const float Every = 8, Takes = 5.5f;
                int round = (int)(t / Every);
                float run = (t - round * Every) / Takes;
                if (run < 1)
                {
                    int f = round * 7 % data.forms.Length;
                    Route(f, FigureAt(f) + new Vector3(0, 0, -0.2f), true, stand == Stand.Rules ? DeepTime.AgeU * 0.2 : 0);
                    Color c = Lights[Mathf.Clamp(Most(data.forms[f].share), 0, 2)];
                    float show = lay.Alpha * Mathf.Clamp01(run * 10) * Mathf.Clamp01((1 - run) * 6);
                    Comet(ref q, rig.Cam, Smooth(run), c, show * (stand == Stand.Rules ? 0.9f : 0.7f), ref glint, ref glintAt);
                    float up = Bump(run * 1.6f);
                    limbs[build.SideLimb[f]].x = 0.5f * up;
                }
            }

            limbM.SetVectorArray(LimbId, limbs);
            limbM.SetVector(GlintId, new Vector4(glintAt.x, glintAt.y, glintAt.z, glint));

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

        static int Most(int[] share) => share[0] >= share[1] && share[0] >= share[2] ? 0 : share[1] >= share[2] ? 1 : 2;

        /// <summary>The light on its way: a cut stone of light and smaller ones behind it.</summary>
        void Comet(ref int q, Camera cam, float run, Color c, float show, ref float glint, ref Vector3 glintAt)
        {
            float gone = run * routeAll;
            // (so many pixels apart wherever it is: the stones of the light overlap and make a tail)
            float step = Pixels(cam, AlongRoute(gone, out int _, out float _), 12);
            for (int k = 0; k < Tail; k++)
            {
                float back = gone - k * step;
                if (back < 0) break;
                Vector3 p = AlongRoute(back, out int piece, out float seen);
                if (seen <= 0.01f) continue;
                Quad(ref q, p, p, Pixels(cam, p, 21 - 1.5f * k), new Color(c.r, c.g, c.b, show * seen * (1 - k / (float)Tail)), false);
                if (k != 0 || piece >= onLimbs) continue;
                glintAt = stage.InverseTransformPoint(p);
                glint = 0.42f * seen;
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
            if (to.Id == RootsFrame.View) Look(question, 2.2f);
            else root.Focus(to);
        }

        /// <summary>Where "Go there" leads: for a law that holds from the beginning to its root ("The rules", near that question), else to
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
