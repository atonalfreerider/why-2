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
            bool move = version != FrontierRoot.Version;
            version = FrontierRoot.Version;
            bool changed = false;
            foreach (List<Pin> pins in groups.Values)
            {
                foreach (Pin p in pins)
                {
                    bool show = here && d >= p.From && d < p.To && (p.When == null || p.When());
                    if (p.Spec.Hidden == show)
                    {
                        p.Spec.Hidden = !show;
                        changed = true;
                    }

                    if (!show && !move) continue;
                    Vector2 m = FrontierRoot.Land.Scaled(p.Tile, p.U, p.V);
                    float steps = float.IsNaN(p.Steps)
                        ? FrontierRoot.Land.Height(p.Tile, m) / (FrontierLaw.StepHeight * FrontierRoot.Land.Lift) : p.Steps;
                    Vector3 at = FrontierRoot.ToWorld(FrontierRoot.Land.PointAt(p.Tile, m, Mathf.Max(0, steps) + p.Above));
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
