using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What the frontier is asked to show. One question at a time: a lens changes the light, never the places.</summary>
    public enum Lens
    {
        /// <summary>Where does everyone stand? The land and its people.</summary>
        People,

        /// <summary>How does money move? The two rivers, wages and ownership.</summary>
        Money,

        /// <summary>Who holds power over whom? States, armies, trade and their exchanges.</summary>
        Power,

        /// <summary>Who is watched? The cloud of the famous and the attention that holds it up.</summary>
        Attention,

        /// <summary>What can happen next? The field of possible futures.</summary>
        Future
    }

    /// <summary>Something on the frontier the viewer picked: a land, a person, a company, a name.</summary>
    public sealed class Pick
    {
        /// <summary>"zone", "person", "company", "owner", "famous", "city", "you".</summary>
        public string Kind;

        public string Name;

        /// <summary>The zone it belongs to (index), -1 when none.</summary>
        public int Zone = -1;

        /// <summary>Where it is: a tile, a place in it (u, v at the 2025 size) and a height in steps (NaN: on the ground).</summary>
        public int Tile = -1;

        public float U, V, Steps = float.NaN;

        /// <summary>What the layer that made it knows about it.</summary>
        public object Data;

        public Vector3 World => Tile < 0 ? Vector3.zero
            : float.IsNaN(Steps) ? FrontierRoot.WorldGround(Tile, U, V) : FrontierRoot.WorldAt(Tile, U, V, Steps);
    }

    /// <summary>
    /// The frontier's one shared state: the lens, what is picked, and the year asked for. Layers read it each frame or listen
    /// to its events; only the HUD and clicks write it. Main thread.
    /// </summary>
    public static class FrontierState
    {
        static Lens lens = Lens.People;
        static Pick picked;

        /// <summary>The question asked.</summary>
        public static Lens Lens
        {
            get => lens;
            set
            {
                if (lens == value) return;
                lens = value;
                LensChanged?.Invoke(value);
            }
        }

        public static event Action<Lens> LensChanged;

        /// <summary>What the viewer picked, or null.</summary>
        public static Pick Picked
        {
            get => picked;
            set
            {
                if (ReferenceEquals(picked, value)) return;
                picked = value;
                PickedChanged?.Invoke(value);
                // picked from the clock, by a land or its name: that opens the present, where what is picked is told
                GraphRoot root = GraphRoot.Instance;
                if (value != null && !FrontierRoot.Here && root != null && !root.TourActive) root.Focus(FrontierRoot.View);
            }
        }

        public static event Action<Pick> PickedChanged;

        /// <summary>The year asked for (the land glides there).</summary>
        public static float Year
        {
            get => FrontierRoot.WantYear;
            set
            {
                float y = Mathf.Clamp(value, 1980, 2050);
                if (Mathf.Abs(FrontierRoot.WantYear - y) < 1e-3f) return;
                FrontierRoot.WantYear = y;
                YearChanged?.Invoke(y);
            }
        }

        public static event Action<float> YearChanged;

        static bool placing;

        /// <summary>The viewer is placing themselves: the panel for it is open and stands where the cards stand.</summary>
        public static bool Placing
        {
            get => placing;
            set
            {
                if (placing == value) return;
                placing = value;
                PlacingChanged?.Invoke(value);
            }
        }

        public static event Action<bool> PlacingChanged;

        /// <summary>The viewer's own place once they gave it (Kind "you", Data a <see cref="FrontierPerson"/>), or null.</summary>
        public static Pick You { get; set; }

        static float sea;

        /// <summary>
        /// Where the sea stands, in steps of money: everyone still on dry land owns more. 0 is where it rests; the water
        /// glides there (<see cref="FrontierRoot.Sea"/> is where it is now).
        /// </summary>
        public static float Sea
        {
            get => sea;
            set
            {
                float s = Mathf.Clamp(value, 0, FrontierLaw.Top);
                if (Mathf.Abs(sea - s) < 1e-4f) return;
                sea = s;
                SeaChanged?.Invoke(s);
            }
        }

        public static event Action<float> SeaChanged;

        static float goal;

        /// <summary>Where the viewer wants to stand, in steps of money: a second shore up on the land. 0: no goal.</summary>
        public static float Goal
        {
            get => goal;
            set
            {
                float s = Mathf.Clamp(value, 0, FrontierLaw.Top);
                if (Mathf.Abs(goal - s) < 1e-4f) return;
                goal = s;
                GoalChanged?.Invoke(s);
            }
        }

        public static event Action<float> GoalChanged;

        /// <summary>
        /// Who reaches the goal, in one line ("≈9 of 100 like you, by 2036"), or null: written by the part that runs the
        /// lives, printed by the ruler beside its ring.
        /// </summary>
        public static string GoalLine { get; set; }

        /// <summary>Heights as they are, every dollar as high as the next, instead of ten times more a step (<see cref="FrontierLaw.Shown"/>).</summary>
        public static bool TrueHeight { get; set; }

        /// <summary>The last year that is measured; later years are projections and say so.</summary>
        public const float Today = 2026f;

        /// <summary>
        /// How much a layer that belongs to a lens shows: 1 under its own lens, <paramref name="other"/> under the others,
        /// eased. Call once a frame with the layer's own variable.
        /// </summary>
        public static float Ease(ref float shown, bool on, float other = 0, float perSecond = 2.5f)
        {
            shown = Mathf.MoveTowards(shown, on ? 1 : other, perSecond * GraphTime.Delta);
            return shown;
        }

        /// <summary>Back to the start: called when the scene loads.</summary>
        public static void Reset()
        {
            lens = Lens.People;
            picked = null;
            sea = 0;
            goal = 0;
            GoalLine = null;
            TrueHeight = false;
            GoalChanged = null;
            placing = false;
            You = null;
            SeaChanged = null;
            PlacingChanged = null;
            LensChanged = null;
            PickedChanged = null;
            YearChanged = null;
        }

        /// <summary>Flies the camera to a place at a distance, keeping the view's direction unless one is given.</summary>
        public static void FlyTo(Vector3 world, float distance, float seconds = 1.8f, float pitch = float.NaN, float yaw = float.NaN)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null) return;
            CameraPose p = root.Rig.Pose;
            p.Target = world;
            p.Distance = distance;
            if (!float.IsNaN(pitch)) p.Pitch = pitch;
            if (!float.IsNaN(yaw)) p.Yaw = yaw;
            root.Rig.FlyTo(p, seconds);
        }
    }
}
