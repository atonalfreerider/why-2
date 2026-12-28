using System;

namespace Why.Frontier
{
    /// <summary>What has the stage of the tree to itself for a while: someone has stopped, a moat seen from near, a law at work, a push that shifts the field, a look ahead, all years side by side.</summary>
    public enum Scene { None, Stop, Moat, Law, Push, Fate, Years }

    /// <summary>
    /// One thing is told at a time. Whoever wants the stage begins its scene; the one that had it hears so and clears it at once. While
    /// a scene is on, everything else steps back to how it looks at rest, or further. Main thread.
    /// </summary>
    public static class ChainScene
    {
        public static Scene Now { get; private set; }

        /// <summary>Seconds since it began.</summary>
        public static float Since { get; private set; }

        /// <summary>
        /// Something stands before the tree: a moat from near by, a law on its stage, a look ahead, a person. The tree is only the ground
        /// behind it then, and its names wait.
        /// </summary>
        public static bool Before => Now == Scene.Moat || Now == Scene.Law || Now == Scene.Fate || Now == Scene.Years || ChainRoot.Aside || ChainRoot.Back > 0;

        /// <summary>Raised with the scene that was on and the one that is on now.</summary>
        public static event Action<Scene, Scene> Changed;

        /// <summary>The tree as one meets it: today, nothing picked, nothing told.</summary>
        public static bool Resting => Now == Scene.None && ChainState.Net != null && ChainState.Net.Today && ChainState.Main == null && ChainState.Land < 0 && FrontierMode.Now == Mode.Why;

        public static void Begin(Scene scene)
        {
            if (scene == Now) return;
            Scene was = Now;
            Now = scene;
            Since = 0;
            if (was == Scene.Stop) ChainState.EndShock();
            Changed?.Invoke(was, scene);
        }

        /// <summary>Ends a scene if it is the one that is on.</summary>
        public static void End(Scene scene)
        {
            if (Now == scene) Begin(Scene.None);
        }

        /// <summary>One wants to be out of it (Escape, a click on nothing): true if there was something to be out of.</summary>
        public static bool Leave()
        {
            if (Now == Scene.None || Now == Scene.Stop) return false;
            Begin(Scene.None);
            return true;
        }

        /// <summary>After <see cref="ChainState"/> was set up anew.</summary>
        internal static void Reset()
        {
            Now = Scene.None;
            Since = 0;
            Changed = null;
            ChainState.ShockChanged += () =>
            {
                if (ChainState.Shock != null) Begin(Scene.Stop);
                else End(Scene.Stop);
            };
            // what is known of moats, laws and futures is known for today; and none of it is told on the map
            ChainState.Turned += () =>
            {
                if (Now != Scene.Push && Now != Scene.Stop) Begin(Scene.None);
            };
            FrontierMode.Changed += mode =>
            {
                if (mode != Mode.Why && Now != Scene.Stop) Begin(Scene.None);
            };
        }

        internal static void Tick() => Since += GraphTime.Delta;
    }
}
