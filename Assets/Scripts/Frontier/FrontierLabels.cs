using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Names on the frontier: a label pinned to a place of a tile, on the ground or at a height in steps, that rides with the
    /// land through the years and zooms, shows only within a range of camera distances, and hides with the frontier.
    /// </summary>
    public static class FrontierLabels
    {
        sealed class Pin
        {
            public LabelSpec Spec;
            public int Tile;
            public float U, V, Steps, Above, From, To;
            public System.Func<bool> When;
        }

        static readonly Dictionary<object, List<Pin>> groups = new Dictionary<object, List<Pin>>();
        static int version = -1;
        static float distance;

        /// <summary>Back to none: called when the scene loads.</summary>
        internal static void Reset()
        {
            groups.Clear();
            version = -1;
        }

        /// <summary>
        /// Pins a label. <paramref name="steps"/> NaN stands on the ground, <paramref name="above"/> steps over it.
        /// It shows while the camera's distance is between <paramref name="from"/> and <paramref name="to"/> and
        /// <paramref name="when"/> (if given) holds. All labels of an owner go together (<see cref="Clear"/>).
        /// </summary>
        public static LabelSpec Add(object owner, LabelSpec spec, int tile, float u, float v, float steps = float.NaN, float above = 0,
            float from = 0, float to = float.PositiveInfinity, System.Func<bool> when = null)
        {
            spec.Fixed = true;
            spec.Hidden = true;
            spec.OnTop = true;   // a name half behind a mountain cannot be read
            if (!groups.TryGetValue(owner, out List<Pin> pins)) groups[owner] = pins = new List<Pin>();
            pins.Add(new Pin { Spec = spec, Tile = tile, U = u, V = v, Steps = steps, Above = above, From = from, To = to, When = when });
            version = -1;
            return spec;
        }

        /// <summary>Pins a label that stands already to another place.</summary>
        public static void Move(object owner, LabelSpec spec, int tile, float u, float v, float steps = float.NaN)
        {
            if (!groups.TryGetValue(owner, out List<Pin> pins)) return;
            foreach (Pin p in pins)
            {
                if (p.Spec != spec) continue;
                p.Tile = tile;
                p.U = u;
                p.V = v;
                p.Steps = steps;
                version = -1;
                return;
            }
        }

        /// <summary>Hands an owner's labels to the label system (after adding them; main thread).</summary>
        public static void Publish(object owner)
        {
            LabelSystem labels = GraphRoot.Instance != null ? GraphRoot.Instance.Labels : null;
            if (labels == null || !groups.TryGetValue(owner, out List<Pin> pins)) return;
            List<LabelSpec> specs = new List<LabelSpec>(pins.Count);
            foreach (Pin p in pins) specs.Add(p.Spec);
            labels.Replace(owner, specs);
            version = -1;
        }

        public static void Clear(object owner)
        {
            groups.Remove(owner);
            if (GraphRoot.Instance != null) GraphRoot.Instance.Labels.Clear(owner);
        }

        /// <summary>One frame, after the land has settled: places and shows the labels.</summary>
        internal static void Tick(LabelSystem labels, bool here)
        {
            float d = FrontierRoot.Distance;
            float g = FrontierGlobe.Globe;
            bool move = version != FrontierRoot.Version || g > 0.0005f;
            version = FrontierRoot.Version;
            bool changed = false;
            Vector3 camFrontier = g > 0.0005f && GraphRoot.Instance != null ? FrontierRoot.ToFrontier(GraphRoot.Instance.Rig.Cam.transform.position) : default;
            Vector3 globeCenter = new Vector3(FrontierGlobe.CentreX, FrontierGlobe.DefaultRadius * 0.92f, FrontierGlobe.CentreZ - 0.15f);
            foreach (List<Pin> pins in groups.Values)
            {
                foreach (Pin p in pins)
                {
                    bool show = here && d >= p.From && d < p.To && (p.When == null || p.When());
                    // While wrapped as a globe, hide floating billionaire/city clutter so the continents read cleanly
                    if (show && g > 0.15f && p.Spec.Role == LabelRole.Value) show = false;
                    Vector2 m = FrontierRoot.Land.Scaled(p.Tile, p.U, p.V);
                    Vector3 at = float.IsNaN(p.Steps) ? FrontierRoot.Land.Point(p.Tile, m) : FrontierRoot.Land.PointAt(p.Tile, m, p.Steps);
                    at.y = Mathf.Max(0, at.y) + p.Above * FrontierLaw.StepHeight * FrontierRoot.Land.Lift;
                    if (g > 0.0005f)
                    {
                        at = FrontierGlobe.Wrap(at, g, FrontierGlobe.Spin);
                        if (show && g > 0.35f && Vector3.Dot((at - globeCenter).normalized, (camFrontier - at).normalized) < 0.08f) show = false;
                    }
                    if (p.Spec.Hidden == show)
                    {
                        p.Spec.Hidden = !show;
                        changed = true;
                    }

                    if (!show && !move) continue;
                    at = FrontierRoot.ToWorld(at);
                    if ((at - p.Spec.Data).sqrMagnitude < 1e-12f) continue;
                    p.Spec.Data = at;
                    changed = true;
                }
            }

            if (changed || Mathf.Abs(d - distance) > 1e-6f) labels.MarkDirty();
            distance = d;
        }
    }
}
