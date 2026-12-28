using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>The ways to see the present. The same actors, picks, lens and year in each.</summary>
    public enum Mode
    {
        /// <summary>Who stands where, how high, how many: the lands.</summary>
        Where,

        /// <summary>What stands on what, who pays whom, who holds the gates: the chain of causes.</summary>
        Why,

        /// <summary>What comes next, tried on the past first: turn the year back, predict, look what happened.</summary>
        Next
    }

    /// <summary>
    /// What a way of seeing writes on the screen in place of the map's own words. Its part fills it in as it uploads; what is
    /// left out is not shown. Asked every frame: hand back the same strings as long as they say the same.
    /// </summary>
    public sealed class ModeWords
    {
        /// <summary>One sentence, two lines at most: what one is looking at.</summary>
        public Func<string> Sentence;

        /// <summary>The questions of the five words at the foot of the screen; null: they step aside for the part's own row.</summary>
        public string[] Questions;

        /// <summary>What one grain stands for.</summary>
        public Func<string> Light;

        /// <summary>The few colours that matter: a word, its colour, and whether it is loose grain (not happened).</summary>
        public Func<(string word, Color color, bool loose)[]> Key;

        /// <summary>The years one can turn to; first after last: the year line steps aside. Null: those of the lands.</summary>
        public Func<(int first, int last)> Years;

        /// <summary>Years a second while the year line runs; null or 0: the line's own pace.</summary>
        public Func<float> Pace;

        /// <summary>The only years there are, in order, when it knows no others: the year line becomes a row of them. Null: every year.</summary>
        public int[] Stops;

        /// <summary>The year line makes room for a row of the part's own at the foot, for as long as this says so.</summary>
        public Func<bool> Aside;

        /// <summary>What stands under the year when it is not today: where that was. Null: that it is a projection, when it lies ahead.</summary>
        public Func<string> YearNote;

        /// <summary>Which part of the world the year shown speaks of, written under the year as large as it, today too. Null: nothing.</summary>
        public Func<string> YearPlace;

        /// <summary>Where the picked thing stands in this mode and how near to come, or null when it has no place there.</summary>
        public Func<Pick, (Vector3 at, float distance)?> Find;
    }

    /// <summary>
    /// Which way the present is seen, and how far one has given way to the other. Each mode keeps the camera's place it was
    /// left in. Written by the switch on screen, read by the parts of each mode each frame. Main thread.
    /// </summary>
    public static class FrontierMode
    {
        const float Seconds = 2.6f;

        static Mode now;
        static readonly float[] shown = { 1, 0, 0 }, turned = { 1, 0, 0 };
        static readonly CameraPose?[] left = new CameraPose?[3];
        static readonly Pick[] with = new Pick[3];

        // how far the present has the stage to itself, and the last place the camera rested in while it had, and in which mode
        static float entered, stage;
        static CameraPose seen;
        static Mode seenIn;
        static bool rested;

        // seconds until the camera rises, after the wheel has taken one out of a mode; since when no hand has moved the camera; whether the
        // present had the screen a frame ago
        const float Rest = 0.25f;
        static float gone, still = 9;
        static bool was;

        /// <summary>The mode asked for. Setting it flies the camera to where that mode was left, or to its first view.</summary>
        public static Mode Now
        {
            get => now;
            set => Set(value, Seconds);
        }

        /// <summary>
        /// How much of a mode is there, 0 to 1: while one goes the other comes. Beside the clock they all give way to the lands, small at the
        /// end of its line: the tree and the river are larger than the clock and would stand across it.
        /// </summary>
        public static float Shown(Mode mode) => mode == Mode.Where ? 1 - stage * (1 - shown[0]) : stage * shown[(int)mode];

        /// <summary>Somebody, or something they asked for, has chosen a way to see: from then on it stays as they leave it.</summary>
        public static bool Chosen { get; private set; }

        public static event Action<Mode> Changed;

        /// <summary>The first view of a mode, asked when it was never open: written by its part.</summary>
        public static readonly Func<CameraPose>[] Opening = new Func<CameraPose>[3];

        /// <summary>What each mode writes on the screen; null for the map, whose words are the interface's own.</summary>
        public static readonly ModeWords[] Words = new ModeWords[3];

        /// <summary>The years one can turn to in the mode one is in.</summary>
        public static (int first, int last) Span => Stops is int[] s ? (s[0], s[s.Length - 1]) : Words[(int)now]?.Years?.Invoke() ?? (FrontierState.First, FrontierState.Last);

        /// <summary>The only years there are in the mode one is in, or null.</summary>
        public static int[] Stops => Words[(int)now]?.Stops;

        /// <summary>The year nearest to one asked for that the mode one is in knows.</summary>
        internal static float Within(float year)
        {
            if (Stops is int[] stops)
            {
                int best = stops[0];
                foreach (int s in stops)
                {
                    if (Mathf.Abs(s - year) < Mathf.Abs(best - year)) best = s;
                }

                return best;
            }

            (int first, int last) = Span;
            return first <= last ? Mathf.Clamp(year, first, last) : year;
        }

        /// <summary>A part draws this mode: only then can it be chosen.</summary>
        public static bool Has(Mode mode) => mode == Mode.Where || Opening[(int)mode] != null;

        /// <summary>The first view of the mode one is in.</summary>
        public static void Open()
        {
            GraphRoot root = GraphRoot.Instance;
            left[(int)now] = null;
            // on the map a flight like any other: a card's step aside is not taken back after it. "What next" has a move of its own for the
            // first time one comes there, which a hand on the view would end
            if (root != null && now == Mode.Where) Why.UI.FrontierPlaces.Take();
            // the lands open in the view's own pose
            if (root != null && now == Mode.Where) root.Focus(FrontierRoot.View, 1.8f);
            else if (root != null && Opening[(int)now]?.Invoke() is CameraPose pose) root.Rig.FlyTo(pose, 1.6f);
        }

        public static void Set(Mode mode, float seconds)
        {
            Chosen = true;
            if (mode == now) return;
            GraphRoot root = GraphRoot.Instance;
            bool here = root != null && FrontierRoot.Ready && FrontierRoot.Here;
            // what was told before the tree is over when one comes back: then the whole of it stands there
            if (here && !root.Rig.Flying) left[(int)now] = now == Mode.Why && ChainScene.Before ? (CameraPose?)null : root.Rig.Pose;
            now = mode;
            Why.UI.FrontierPlaces.Drop();
            if (seconds <= 0)
            {
                for (int i = 0; i < 3; i++) shown[i] = turned[i] = i == (int)mode ? 1 : 0;
            }

            // the picked thing stays picked, where this mode has it
            Pick picked = FrontierState.Picked;
            if (FrontierPicks.Twin(picked, mode) is Pick twin) FrontierState.Picked = twin;
            else if (picked?.Stand != null) FrontierState.Picked = null;
            FrontierState.Year = FrontierState.Year; // within the years this mode knows
            Changed?.Invoke(mode);
            if (!here) return;
            CameraPose? to = left[(int)mode] ?? Opening[(int)mode]?.Invoke();
            if (to.HasValue && mode == Mode.Where) FrontierRoot.Return(root.Rig, to.Value, seconds);
            else if (to.HasValue) root.Rig.FlyTo(to.Value, seconds);
            else if (mode == Mode.Where) root.Focus(FrontierRoot.View, seconds);
        }

        /// <summary>The change that was asked for is over at once: a cut, for whoever has switched motion off (<see cref="Passage"/>).</summary>
        internal static void Snap()
        {
            for (int i = 0; i < 3; i++) shown[i] = turned[i] = i == (int)now ? 1 : 0;
        }

        /// <summary>Lets go of the place a mode was left in: it opens in its first view again.</summary>
        public static void Forget(Mode mode) => left[(int)mode] = null;

        /// <summary>
        /// Another view takes the screen: this mode keeps the place it is left in, for as long as the same thing is picked; or it opens in
        /// its first view again, if that was the place of something told before the tree. Left while the camera was still on its way here,
        /// it has no place of its own yet: what was seen last then belongs to the mode one came from.
        /// </summary>
        internal static void Leave(bool keep)
        {
            bool own = rested && seenIn == now;
            rested = false;
            if (!own || now == Mode.Where) return;
            left[(int)now] = keep ? seen : (CameraPose?)null;
            with[(int)now] = FrontierState.Picked;
        }

        /// <summary>
        /// The present is opened. From the clock: the camera goes where this mode was left, or, left from far off or before a thing that has
        /// been let go since, to its first view. Opened while one is in it: from the start. (The lands open in the view's own pose.)
        /// </summary>
        internal static void Come(float seconds)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null || now == Mode.Where || !Has(now)) return;
            if (FrontierRoot.Here)
            {
                FrontierState.Picked = null;
                left[(int)now] = null;
            }

            CameraPose? first = Opening[(int)now]?.Invoke(), to = left[(int)now];
            if (to.HasValue && (with[(int)now] != FrontierState.Picked || first.HasValue && to.Value.Distance > 1.3f * first.Value.Distance)) to = null;
            to ??= first;
            if (to.HasValue) root.Rig.FlyTo(to.Value, seconds);
        }

        internal static void Tick()
        {
            float step = GraphTime.Delta / Seconds;
            entered = Mathf.MoveTowards(entered, FrontierRoot.Here ? 1 : 0, GraphTime.Delta / 1.4f);
            stage = Mathf.SmoothStep(0, 1, entered);
            GraphRoot root = GraphRoot.Instance;
            if (FrontierRoot.Here && root != null && !root.Rig.Flying) (seen, seenIn, rested) = (root.Rig.Pose, now, true);
            Out(root);
            for (int i = 0; i < 3; i++)
            {
                turned[i] = Mathf.MoveTowards(turned[i], i == (int)now ? 1 : 0, step);
                shown[i] = Mathf.SmoothStep(0, 1, turned[i]);
            }
        }

        /// <summary>
        /// Whoever wheels out of the tree or the river has left them. Both are seen along the ground, and from so low the clock would be a
        /// line: once the wheel rests the camera rises to where one sees all of it.
        /// </summary>
        static void Out(GraphRoot root)
        {
            bool inside = FrontierRoot.Here, hand = root != null && root.Rig.UserActive;
            // a notch of the wheel moves the camera in a single frame, and that one is outside is known a frame later
            still = hand ? 0 : still + GraphTime.Delta;
            if (root == null || inside || now == Mode.Where || root.TourActive) gone = 0;
            else if (was && still < 0.5f && !root.Rig.Flying) gone = Rest;
            else if (gone > 0 && !root.Rig.Flying)
            {
                gone = hand ? Rest : gone - GraphTime.Delta;
                if (gone <= 0) root.Focus("overview", 2.4f);
            }

            was = inside;
        }

        internal static void Reset()
        {
            gone = 0;
            still = 9;
            was = false;
            now = Mode.Where;
            Chosen = rested = false;
            entered = stage = 0;
            Changed = null;
            for (int i = 0; i < 3; i++)
            {
                shown[i] = turned[i] = i == 0 ? 1 : 0;
                left[i] = null;
                Opening[i] = null;
                Words[i] = null;
            }
        }
    }
}
