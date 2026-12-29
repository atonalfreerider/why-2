using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The nine laws of competition and survival: which of them plays now, and which moment of it. One opens them by the word at the
    /// foot of the screen, by the stone that hangs where a law can be seen at work, or from a picked thing; then one goes from law to
    /// law, and each plays until one goes on. Main thread.
    /// </summary>
    public static class ChainLaws
    {
        /// <summary>The laws in the order in which one is shown them; empty while there are none.</summary>
        public static IReadOnlyList<ChainField.Law> All => ChainField.Now?.Laws ?? Array.Empty<ChainField.Law>();

        /// <summary>The number of the law that plays, or -1.</summary>
        public static int Now { get; private set; } = -1;

        public static ChainField.Law Law => Now >= 0 && Now < All.Count ? All[Now] : null;

        /// <summary>The law that played last: whoever comes back finds it again.</summary>
        public static int Last { get; private set; }

        /// <summary>How far the play is, 0 to 1; it begins again by itself.</summary>
        public static float Moment { get; internal set; }

        /// <summary>From 0 on: it stands still at this moment, for pictures; <see cref="Best"/>: at the one that says most.</summary>
        public static float Held { get; private set; } = -1;

        internal const float Best = 2;
        static bool played;

        /// <summary>Another law plays, or none.</summary>
        public static event Action Changed;

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].id == id) return i;
            }

            return -1;
        }

        /// <summary>A law that is at work in a thing today, and why there: the one that played last, if it is, else the one that is seen best in it; null: none was found.</summary>
        public static (ChainField.Law law, string why)? In(ChainNet.Node node)
        {
            if (node == null || ChainState.Net == null || !ChainState.Net.Today) return null;
            (ChainField.Law, string)? best = null;
            int rank = 99;
            for (int i = 0; i < All.Count; i++)
            {
                ChainField.Law l = All[i];
                for (int k = 0; k < l.seen.Length && k < rank; k++)
                {
                    if (l.seen[k].id == node.id) (best, rank) = ((l, l.seen[k].why), i == Last && played ? -1 : k);
                }
            }

            return best;
        }

        /// <summary>Plays a law (by its number; round and round), and takes the stage for it.</summary>
        public static void Open(int number)
        {
            if (All.Count == 0 || FrontierMode.Now != Mode.Why || !ChainRoot.Ready) return;
            number = (number % All.Count + All.Count) % All.Count;
            // whoever comes from the map meets the tree in the year they left it in: it turns to today first, and the law waits for it
            (asked, lens) = (ChainState.Net.Today || FrontierState.Year != FrontierState.Today ? -1 : number, FrontierState.Lens);
            if (!ChainState.Net.Today) return;
            if (Now == number && ChainScene.Now == Scene.Law) return;
            bool first = ChainScene.Now != Scene.Law;
            Now = Last = number;
            played = true;
            Moment = 0;
            if (first)
            {
                // the thing one came from is let go: a law is told of the whole tree
                FrontierState.Picked = null;
                ChainScene.Begin(Scene.Law);
            }

            Changed?.Invoke();
        }

        public static void Open(string id)
        {
            int i = IndexOf(id);
            if (i >= 0) Open(i);
        }

        public static void Go(int by)
        {
            if (Now >= 0) Open(Now + by);
        }

        public static void Close()
        {
            asked = -1;
            ChainScene.End(Scene.Law);
        }

        /// <summary>The law that was asked for while the tree still stood in another year; -1: none.</summary>
        static int asked = -1;

        /// <summary>The question that was on then: who asks another one has let the law go.</summary>
        static Lens lens;

        /// <summary>One waits for the tree of today: nothing is told of the years on the way there.</summary>
        internal static bool Waits => asked >= 0;

        internal static void Tick()
        {
            if (asked < 0) return;
            if (FrontierMode.Now != Mode.Why || FrontierState.Year != FrontierState.Today || FrontierState.Lens != lens || ChainScene.Now != Scene.None) asked = -1;
            else if (ChainState.Net.Today && ChainState.Settled01 >= 1) Open(asked);
        }

        /// <summary>The play from its beginning.</summary>
        internal static void Again()
        {
            if (Held < 0) Moment = 0;
        }

        /// <summary>After everything was set up anew.</summary>
        internal static void Reset()
        {
            Now = asked = -1;
            Last = 0;
            played = false;
            Held = -1;
            Changed = null;
            ChainScene.Changed += (was, now) =>
            {
                if (was != Scene.Law) return;
                Now = -1;
                Changed?.Invoke();
            };
            FrontierShots.Setting("law", v =>
            {
                if (v == "none")
                {
                    Held = -1;
                    Close();
                }
                else if (IndexOf(v) < 0) Debug.LogError($"[Why] frontier shots: nobody knows the law '{v}'");
                else Open(v);
            });
            FrontierShots.Setting("lawtime", v => Held = v == "best" ? Best : float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture));
        }
    }
}
