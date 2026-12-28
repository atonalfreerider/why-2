using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// While the camera flies fast from one view of the clock to another there are no names at all: from the air they would lie on one another.
    /// </summary>
    public static class FastFlight
    {
        /// <summary>A flight that moves so much a second (shares of its distance, e-folds of it, eighths of a turn) is fast, and its names
        /// come back when this share of its time is up: it has all but arrived.</summary>
        const float FastSpeed = 0.15f, Arrived = 0.86f;

        /// <summary>The camera flies fast: no names.</summary>
        public static bool Now { get; private set; }

        static CameraPose goal;
        static string view;
        static bool flying, fast;

        static readonly System.Func<LabelSpec, bool> Silent = _ => Now;

        public static void Reset()
        {
            Now = flying = fast = false;
            view = null;
            LabelSystem.Silenced = null;
        }

        /// <summary>Once a frame: whether the camera is on a fast flight between places of the clock.</summary>
        public static void Tick(GraphContext ctx, CameraRig rig)
        {
            GraphRoot root = GraphRoot.Instance;
            string now = root != null && root.CurrentPreset != null ? root.CurrentPreset.Id : null;
            if (rig.Flying)
            {
                CameraPose to = rig.Goal;
                if (!flying || to.Distance != goal.Distance || to.Target != goal.Target || to.Yaw != goal.Yaw)
                {
                    CameraPose from = rig.Pose;
                    float far = (to.Target - from.Target).magnitude / Mathf.Max(Mathf.Max(to.Distance, from.Distance), 1e-3f) +
                                Mathf.Abs(Mathf.Log(Mathf.Max(to.Distance, 1e-3f) / Mathf.Max(from.Distance, 1e-3f))) + Mathf.Abs(to.Yaw - from.Yaw) / 45;
                    // the way to the present and back is the Tree's own affair, and the tour keeps its words
                    bool clock = now != GraphRoot.Frontier && view != GraphRoot.Frontier && !root.TourActive;
                    fast = clock && (now != view && view != null || far / Mathf.Max(rig.FlightSeconds, 0.1f) > FastSpeed);
                    goal = to;
                }
            }

            flying = rig.Flying;
            view = now;
            bool hurried = flying && fast && rig.FlightShare < Arrived;
            // a part that silenced for itself, and let go on the way, leaves the rest of the flight to this one
            if (Now && hurried && LabelSystem.Silenced == null) LabelSystem.Silenced = Silent;
            if (hurried == Now) return;
            Now = hurried;
            // written only while there is something to silence: a part that silences for itself is not overruled in every frame
            if (Now) LabelSystem.Silenced = Silent;
            else if (LabelSystem.Silenced == Silent) LabelSystem.Silenced = null;
            ctx.Labels.MarkDirty();
        }
    }
}
