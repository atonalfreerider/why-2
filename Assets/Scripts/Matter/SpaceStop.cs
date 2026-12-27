using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Two moments at which the picture says less. At a stop on the way down the sizes (the camera has come to one wedge) it is about
    /// size alone: the heading says so, the line of time and all its words step back, and only the two blades of that wedge are lit.
    /// And while the camera flies fast from one view of the clock to another there are no names at all: from the air they would lie
    /// on one another. MatterBodiesLayer says each frame which wedge the camera is at; the others read it here.
    /// </summary>
    public static class SpaceStop
    {
        /// <summary>The share of its light the line of time keeps at a stop.</summary>
        const float LineLight = 1f / 40;

        /// <summary>A blade that is not one of the two keeps this share of its light, and the two only this, so that what stands
        /// before them reads.</summary>
        const float Others = 0.07f, Theirs = 0.55f;

        /// <summary>A flight that moves so much a second (shares of its distance, e-folds of it, eighths of a turn) is fast, and its names
        /// come back when this share of its time is up: it has all but arrived.</summary>
        const float FastSpeed = 0.15f, Arrived = 0.86f;

        const float Comes = 2.2f, Passes = 1.4f;

        static readonly int HushId = Shader.PropertyToID("_WhyHush");

        /// <summary>The wedge the camera is at (the rank of its smaller blade), or -1.</summary>
        public static int Rank { get; private set; } = -1;

        /// <summary>How much the picture is about size alone, 0 to 1.</summary>
        public static float Shown { get; private set; }

        /// <summary>The wedge the light is on: it goes over from the last stop's blades to this one's.</summary>
        public static float At { get; private set; }

        /// <summary>The camera is at a stop.</summary>
        public static bool Here => Rank >= 0;

        /// <summary>Seconds since the camera arrived at the stop; less than 0 on the way to it.</summary>
        public static float Since { get; private set; } = -1;

        /// <summary>The camera flies fast: no names.</summary>
        public static bool Fast { get; private set; }

        /// <summary>The names that stand at a stop: those of the two bodies and the tens of the ribs.</summary>
        static readonly HashSet<LabelSpec> kept = new HashSet<LabelSpec>(), wanted = new HashSet<LabelSpec>();

        static CameraPose goal;
        static string view;
        static bool flying, fast;

        static readonly System.Func<LabelSpec, bool> Silent = spec => Fast || Rank >= 0 && !kept.Contains(spec);

        public static void Reset()
        {
            Rank = -1;
            Shown = At = 0;
            Since = -1;
            Fast = flying = fast = false;
            view = null;
            kept.Clear();
            Shader.SetGlobalFloat(HushId, 0);
            LabelSystem.Silenced = null;
        }

        /// <summary>The share of its light the blade of a rank has at the stop: all for the two of the wedge, and on the way from one stop
        /// to the next it passes from blade to blade.</summary>
        public static float BladeLight(int rank) => Mathf.Lerp(Others, Theirs, Mathf.Clamp01(1.5f - Mathf.Abs(rank - (At + 0.5f))));

        /// <summary>How near the light a wedge is, 1 on it.</summary>
        public static float WedgeLight(int rank) => Mathf.Clamp01(1 - Mathf.Abs(rank - At));

        /// <summary>A name that may stand at the stop of this frame.</summary>
        public static void Keep(LabelSpec spec)
        {
            if (spec != null) wanted.Add(spec);
        }

        /// <summary>Once a frame: the wedge the camera is at (-1: none).</summary>
        public static void Tick(GraphContext ctx, CameraRig rig, int rank)
        {
            float dt = GraphTime.Delta;
            bool changed = Fly(rig);
            if (rank != Rank)
            {
                if (Shown <= 0 && rank >= 0) At = rank;
                Rank = rank;
                Since = -1;
                changed = true;
            }

            if (Rank >= 0)
            {
                At = Mathf.MoveTowards(At, Rank, dt * Mathf.Max(Passes, Passes * Mathf.Abs(Rank - At)));
                Since = rig.Flying && rig.FlightShare < Arrived ? -1 : Mathf.Max(Since, 0) + (Since < 0 ? 0 : dt);
            }

            Shown = Mathf.MoveTowards(Shown, Rank >= 0 ? 1 : 0, dt * Comes);
            Shader.SetGlobalFloat(HushId, Shown * (1 - LineLight));

            if (!kept.SetEquals(wanted))
            {
                kept.Clear();
                kept.UnionWith(wanted);
                changed = true;
            }

            wanted.Clear();
            // written only while there is something to silence: a part that silences for itself is not overruled in every frame
            if (Fast || Rank >= 0) LabelSystem.Silenced = Silent;
            else if (LabelSystem.Silenced == Silent) LabelSystem.Silenced = null;
            if (changed) ctx.Labels.MarkDirty();
        }

        /// <summary>Whether the camera is on a fast flight between places of the clock. True where that has just changed.</summary>
        static bool Fly(CameraRig rig)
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
            if (hurried == Fast) return false;
            Fast = hurried;
            return true;
        }
    }
}
