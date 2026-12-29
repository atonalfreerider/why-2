using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>Why a push is on: it goes by like weather, someone holds it, it is one of those that turned one year into the next, someone points at it.</summary>
    public enum Pushing { None, Weather, Held, Step, Pointed }

    /// <summary>
    /// What shifts the field. Technology pushes from above, the environment from below, rules from a state's hand; whom a push lifts
    /// rises, shines and puts out leaves, whom it sinks sags, goes dull and drops some. One push is on at a time and those before it
    /// fade. This says which one, since when, whom it reaches and when it comes there; ChainShiftYears.cs has what turned one year of
    /// the tree into the next, <see cref="ChainShiftLayer"/> draws it, and <see cref="ChainShiftPanel"/> lets the viewer have a hand
    /// in it. Main thread.
    /// </summary>
    public static partial class ChainShift
    {
        /// <summary>
        /// Pushes there can be at once: between two years three, whose work stays until the tree goes on, and what came of them; else one that
        /// is on and those that fade. Whom one reaches at most, and through how much wood it runs (ChShift.shader).
        /// </summary>
        public const int Slots = 4, Things = 16, Limbs = 32;

        /// <summary>Units a second that light falls and that a shock runs through wood, as in ChShift.shader.</summary>
        const float Falls = 3.1f, Runs = 2.6f;

        /// <summary>What is still to come that is shown at once, at most (ChShift.shader).</summary>
        internal const int MostBuds = 24;

        /// <summary>Seconds a push goes by like weather, and after its end until its last leaf is back on its twig.</summary>
        public const float Passes = 10, Clears = 26;

        /// <summary>How fast what came with a push goes out, a second: where another waits or somebody has touched the tree, and where somebody went on to the next.</summary>
        const float AtOnce = 7, Onward = 3.5f;

        /// <summary>One push on its way through the tree.</summary>
        internal sealed class Blow
        {
            public ChainField.Push Push;
            public Pushing Why;

            /// <summary>
            /// Seconds since it began (below 0: there is none), since what comes with it went out (below 0: it is on), and since what it did to the
            /// tree began to go back (below 0: it stays). How strong it is, 0 to 1, how strong beside others told with it, and how fast it goes.
            /// </summary>
            public float Time = -1, Over = -1, Ended = -1, Force, Share = 1, Pace = 1;

            /// <summary>How much of what it did to the leaves is left: 1, or on its way to 0 when they belong to a year that is gone.</summary>
            public float Lasts = 1;

            /// <summary>Where the ground breaks; and from which side a state's hand comes, -1 from the left, 1 from the right, how high, and from how far out.</summary>
            public float Breaks, Side, High, Out;

            /// <summary>Whom it reaches; where those stand that are still to come; the wood it runs through: as the shader reads them.</summary>
            public readonly Vector4[] Reached = new Vector4[Things], Places = new Vector4[Things], Through = new Vector4[Limbs];

            /// <summary>By node: how strongly it lifts (above 0) or sinks it, when it comes there; what part of its leaves opens or falls; how many times as broad it is then.</summary>
            public float[] Strong, Comes, Leaves, Wide;

            /// <summary>By link: how brightly the wood it runs through stays.</summary>
            public float[] Lit;

            /// <summary>Its leaves must go before the next one comes: they shrink away.</summary>
            public bool Quick;

            /// <summary>Nobody in the tree of this year is lifted or sunk by it: it comes from its side and passes.</summary>
            public bool Misses;

            /// <summary>The tree has gone on into the year this push led to: what it did turns into what is there now, as each thing glides to its new place.</summary>
            public bool Passed;

            /// <summary>How many times faster than of itself what came with it goes out once it is over.</summary>
            public float Swift = 1;

            /// <summary>What it reaches has been written anew: the tables of the shaders are due.</summary>
            public bool Fresh;

            /// <summary>The larger, the later it came.</summary>
            public int Nth;

            /// <summary>0 from above, 1 from below, 2 by a state's hand, 3 none of them: a whole year, or what came of a step.</summary>
            public int Kind => Push == null || Push.FromAbove ? 0 : Push.FromBelow ? 1 : Push == Year || Push == Outcome ? 3 : 2;

            public bool On => Time >= 0 && Over < 0;
        }

        /// <summary>A thing that the pushes between two years bring forth: its leaves gather where it will stand once the tree has gone on.</summary>
        internal sealed class Bud
        {
            public ChainNet.Node Node;

            /// <summary>Where it will stand and how far it will reach; matter, life and knowledge, and half its height, below 0 if it will stand in the ground.</summary>
            public Vector4 Place, Of;

            /// <summary>Seconds since a push called it, below 0 as long as that has not come there; the kind of the push and its side.</summary>
            public float Time;

            public int Kind;
            public float Side;
        }

        /// <summary>One whom a push reaches: how strongly, how many of its leaves it won or lost by it, which part of them opens or falls, how many times as broad it grows.</summary>
        struct Met
        {
            public ChainNet.Node Node;
            public float Strong, Won, Part, Wide;
        }

        internal static readonly Blow[] Blows = { new Blow(), new Blow(), new Blow(), new Blow() };
        internal static readonly List<Bud> Buds = new List<Bud>();

        /// <summary>How much of the buds is left: they go as the things themselves grow.</summary>
        internal static float BudsLeft { get; private set; }

        static ChainNet net;
        static Blow now;
        static int nth;

        /// <summary>The push that is on, and why; null and None while the field only breathes.</summary>
        public static ChainField.Push Now => now?.Push;

        public static Pushing Why { get; private set; }

        /// <summary>Seconds since it began.</summary>
        public static float Since => now?.Time ?? 0;

        /// <summary>How large it is beside the largest that is told with it, 0 to 1.</summary>
        public static float Large => now?.Share ?? 1;

        /// <summary>Raised when another push is on, or none.</summary>
        public static event Action Changed;

        /// <summary>For the shot list: the second at which a push stands still; below 0 it goes on.</summary>
        internal static float Frozen = -1;

        /// <summary>For the shot list, where the tree has no weather: here it has, and soon.</summary>
        internal static bool Soon;

        /// <summary>The twelve that push now: technology, environment and rules in turn, of each kind first the one that lifts most.</summary>
        public static IReadOnlyList<ChainField.Push> UnderWay => underWay;

        static readonly List<ChainField.Push> underWay = new List<ChainField.Push>();

        /// <summary>
        /// What a year moves in all, whatever pushed it: who grows faster than the whole wins leaves, who grows more slowly loses some,
        /// even while growing. It lifts and sinks everybody at once, those who won and lost most first.
        /// </summary>
        public static readonly ChainField.Push Year = new ChainField.Push { id = "year", name = "One year, all together", kind = "all" };

        /// <summary>How many leaves changed their place in the last year, of how many.</summary>
        internal static (float moved, float all) Moves { get; private set; }

        internal static void Reset(ChainNet of)
        {
            net = of;
            now = null;
            waits = null;
            Why = Pushing.None;
            Changed = null;
            Frozen = -1;
            Moves = default;
            Buds.Clear();
            BudsLeft = 0;
            Forget();
            int n = of?.Nodes.Count ?? 0, l = of?.Links.Count ?? 0;
            foreach (Blow b in Blows)
            {
                b.Push = null;
                b.Time = b.Over = b.Ended = -1;
                b.Force = 0;
                b.Strong = new float[n];
                b.Comes = new float[n];
                b.Leaves = new float[n];
                b.Wide = new float[n];
                b.Lit = new float[l];
            }

            Restart();
            underWay.Clear();
            if (of == null || ChainField.Now == null) return;
            Breathe();
            Count();
            Alternate();
            ChainState.Turned += Turned;
            ChainState.BodyLight.Add(Body);
            ChainState.StreamLight.Add(Stream);
        }

        static void Alternate()
        {
            string[] kinds = { "technology", "environment", "rules" };
            List<ChainField.Push>[] of = new List<ChainField.Push>[kinds.Length];
            for (int k = 0; k < kinds.Length; k++)
            {
                of[k] = new List<ChainField.Push>();
                foreach (ChainField.Push p in ChainField.Now.UnderWay)
                {
                    if (p.kind == kinds[k]) of[k].Add(p);
                }

                of[k].Sort((a, b) => Won(b).CompareTo(Won(a)));
            }

            for (int i = 0; underWay.Count < ChainField.Now.UnderWay.Count && i < 100; i++)
            {
                foreach (List<ChainField.Push> all in of)
                {
                    if (i < all.Count) underWay.Add(all[i]);
                }
            }
        }

        /// <summary>How many leaves all those have won in the last year whom a push lifts.</summary>
        static float Won(ChainField.Push push)
        {
            float all = 0;
            foreach (ChainNet.Node n in push.Up) all += Mathf.Max(0, Gained(n));
            return all;
        }

        // ---- the pace at which the field moves always

        static readonly int FieldId = Shader.PropertyToID("_ChField");

        /// <summary>How many days of the last year pass in a second; none in the past.</summary>
        internal static float Days => net != null && net.Today ? 1 : 0;

        /// <summary>By how much all of the tree together grew in the last year, added up from what each thing in it grew.</summary>
        static float grew;

        /// <summary>
        /// Who grows faster than the whole wins ground, who grows more slowly loses it, even while growing: a year ago each had the same share
        /// of a smaller tree, and what it has beyond that now, or lacks, are leaves that changed their place. So as many are won as lost.
        /// ChLeaf.shader lets them open and fall, a day in each second. Of the past no pace is known.
        /// </summary>
        static void Breathe()
        {
            if (ChainGpu.Now == null) return;
            (double now, double before) = (0, 0);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!Knows(n, out float pace)) continue;
                now += ChainForm.Now.Leaves(n).x;
                before += ChainForm.Now.Leaves(n).x / (1 + pace);
            }

            grew = before > 0 ? (float)(now / before - 1) : 0;
            foreach (ChainNet.Node n in net.Nodes) ChainGpu.Now.More[n.Index].w = Knows(n, out float pace) ? 1 - (1 + grew) / (1 + pace) : 0;
            Shader.SetGlobalVector(FieldId, new Vector4(Days, 0, 0, 0));
        }

        /// <summary>Whether anybody knows how much it grew in the last year, and how much that was.</summary>
        static bool Knows(ChainNet.Node n, out float pace)
        {
            pace = 0;
            if (!net.Today || !Stands(n)) return false;
            (float now, float _, string basis) = ChainField.Now.Growth(n);
            pace = Mathf.Max(-0.95f, now);
            return basis != null;
        }

        /// <summary>By how much more than the whole it grew in the last year, where that was counted; 0 where it is only judged, or not known.</summary>
        static float Outgrew(ChainNet.Node n)
        {
            string basis = Knows(n, out float pace) ? ChainField.Now.Growth(n).basis : null;
            return basis == "measured" || basis == "derived" ? pace - grew : 0;
        }

        /// <summary>How many leaves it has won in the last year beside a field that grew as a whole; below 0 it lost some; 0 also where nobody knows.</summary>
        static float Gained(ChainNet.Node n) => Knows(n, out float pace) ? ChainForm.Now.Leaves(n).x * (1 - (1 + grew) / (1 + pace)) : 0;

        /// <summary>Adds up what the last year won and lost.</summary>
        static void Count()
        {
            if (!net.Today || Moves.all > 0) return;
            List<(ChainNet.Node node, float won)> all = new List<(ChainNet.Node, float)>();
            (float moved, float leaves) = (0, 0);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!Stands(n)) continue;
                float won = Gained(n);
                leaves += ChainForm.Now.Leaves(n).x;
                moved += 0.5f * Mathf.Abs(won);
                if (won != 0) all.Add((n, won));
            }

            Moves = (moved, leaves);
            all.Sort((a, b) => b.won.CompareTo(a.won));
            Year.Up = all.FindAll(a => a.won > 0).ConvertAll(a => a.node).ToArray();
            all.Reverse();
            Year.Down = all.FindAll(a => a.won < 0).ConvertAll(a => a.node).ToArray();
        }

        static void Turned()
        {
            Breathe();
            Count();
            // what lies on the ground belongs to the year that is gone
            foreach (Blow b in Blows)
            {
                if (b.Time >= 0 && b.Push != Outcome) End(b, true);
            }

            if (Arrived()) return;
            now = null;
            if (Why != Pushing.None) Because(Pushing.None);
            Forget();
            ChainScene.End(Scene.Push);
        }

        // ---- a push begins and ends

        static void Because(Pushing why)
        {
            Why = why;
            Changed?.Invoke();
        }

        /// <summary>What was picked, and which way of seeing was on, when somebody came to hold a push: they get it back when they leave it.</summary>
        static (Pick picked, Lens lens)? kept;

        /// <summary>Somebody wants to see this one: the tree is its alone until another is wanted, or none.</summary>
        public static void Hold(ChainField.Push push)
        {
            // whoever comes from another year meets the tree still turning, and a turn ends every push, as the end of a step does that is still told: it
            // waits until the tree is there
            bool early = net != null && (!net.Today || stage != Stage.None) && FrontierState.Year == FrontierState.Today && (push == Year || OfNow(push));
            waits = early ? push : null;
            if (early) return;
            if (Why != Pushing.Held) kept = (FrontierState.Picked, FrontierState.Lens);
            FrontierState.Picked = null;
            FrontierState.Lens = Lens.People;
            ChainScene.Begin(Scene.Push);
            Show(push, Pushing.Held);
        }

        /// <summary>One of today's that was asked for while the tree still stood in another year; null: none.</summary>
        static ChainField.Push waits;

        /// <summary>Nobody waits for one any more.</summary>
        internal static void Drop() => waits = null;

        /// <summary>The one that waits comes when the tree of today stands, unless somebody is somewhere else by then.</summary>
        static void Wait()
        {
            if (waits == null) return;
            if (FrontierMode.Now != Mode.Why || FrontierState.Year != FrontierState.Today || FrontierState.Lens != Lens.People || FrontierState.Picked != null
                || ChainScene.Now != Scene.None && ChainScene.Now != Scene.Push) waits = null;
            else if (net.Today && stage == Stage.None && ChainState.Settled01 >= 1) Hold(waits);
        }

        /// <summary>Whoever held a push is somewhere else by now: nothing is given back.</summary>
        internal static void Forget() => kept = null;

        /// <summary>Back to where one was before one held the first of them.</summary>
        internal static void GiveBack()
        {
            (Pick picked, Lens lens)? was = kept;
            kept = null;
            if (was == null || FrontierState.Picked != null) return;
            if (FrontierState.Lens == Lens.People) FrontierState.Lens = was.Value.lens;
            if (was.Value.picked != null) FrontierState.Picked = was.Value.picked;
        }

        /// <summary>
        /// A push goes through the tree from now on; the one before it fades, but between two years what it did stays. The same one again only
        /// changes why it is on.
        /// </summary>
        public static void Show(ChainField.Push push, Pushing why, float share = 1)
        {
            if (net == null || push == null) return;
            if (now != null && now.On && now.Push == push)
            {
                now.Why = why;
                if (Why != why) Because(why);
                return;
            }

            Blow free = null;
            foreach (Blow b in Blows)
            {
                if (b.Time < 0) free ??= b;
                // the leaves of the one before the last make room
                else if (b.Ended >= 0 && b != now) b.Quick = true;
            }

            if (now != null)
            {
                if (why == Pushing.Step && Why == Pushing.Step) Fade(now);
                else End(now, false, Onward);
            }

            foreach (Blow b in Blows)
            {
                if (free == null || free.Time >= 0 && b.Ended > free.Ended) free = b;
            }

            now = free;
            now.Push = push;
            now.Why = why;
            now.Nth = ++nth;
            now.Time = 0;
            now.Over = now.Ended = -1;
            now.Lasts = 1;
            now.Share = share;
            now.Force = Goal(now);
            now.Pace = why == Pushing.Step ? now.Kind == 2 ? 2.2f : 1.75f : why == Pushing.Pointed ? 1.4f : why == Pushing.Weather ? 0.85f : 1;
            Reach(now);
            Because(why);
        }

        /// <summary>The push that is on ends; what it has shaken loose lies for a while.</summary>
        public static void Hush()
        {
            foreach (Blow b in Blows)
            {
                if (b.Time >= 0 && b.Ended < 0) End(b, false);
            }

            now = null;
            if (Why != Pushing.None) Because(Pushing.None);
        }

        /// <summary>What comes with it goes out; what it did stays.</summary>
        static void Fade(Blow b)
        {
            if (b.Over < 0) (b.Over, b.Swift) = (0, AtOnce / b.Pace);
        }

        static void End(Blow b, bool quick, float haste = 0)
        {
            if (b.Over < 0)
            {
                if (b.Why == Pushing.Step || b.Why == Pushing.Weather && b.Time < Passes) haste = AtOnce;
                (b.Over, b.Swift) = (0, haste > 0 ? haste / b.Pace : 1);
            }

            if (b.Ended < 0) b.Ended = 0;
            if (quick) b.Quick = true;
        }

        static float Goal(Blow b) => b.Why == Pushing.Weather ? 0.62f : b.Why == Pushing.Pointed ? 0.85f : b.Why == Pushing.Step ? Mathf.Lerp(0.62f, 1, b.Share) : 1;

        // ---- whom it reaches

        /// <summary>It is one of the twelve of today: what the last year won and lost says something of it.</summary>
        static bool OfNow(ChainField.Push push) => push.since > 0;

        /// <summary>
        /// Whom a push lifts, or sinks, of those who stand in the tree of the year shown, in the order of the file, which has first those whom it
        /// moved most. Today whom it lifts comes in the order of the leaves won in the last year; and who, by count, has grown clearly faster
        /// than the whole is not said to sink.
        /// </summary>
        public static void Whom(ChainField.Push push, bool lifts, List<ChainNet.Node> into)
        {
            into.Clear();
            // what moved another land moves nothing in a tree of the past, which is America's
            if (!net.Today && ChainShiftWords.Abroad(push)) return;
            foreach (ChainNet.Node n in lifts ? push.Up : push.Down)
            {
                if (!Stands(n) || into.Contains(n)) continue;
                int at = into.Count;
                while (lifts && OfNow(push) && at > 0 && Moved(into[at - 1]) < Moved(n)) at--;
                into.Insert(at, n);
            }

            if (lifts || !OfNow(push) || HoldsBack(push)) return;
            for (int i = into.Count - 1; i >= 0; i--)
            {
                if (into.Count > 1 && Outgrew(into[i]) > 0.06f) into.RemoveAt(i);
            }
        }

        /// <summary>
        /// It sinks nobody: most of those it weighs on grew faster than the whole in the last year, or, in the past, by the year it led to; without
        /// it they would have grown more.
        /// </summary>
        public static bool HoldsBack(ChainField.Push push)
        {
            if (push == Year || push == Outcome || net.Today && !OfNow(push)) return false;
            (int all, int faster) = (0, 0);
            foreach (ChainNet.Node n in push.Down)
            {
                if (!Stands(n) || Itself(push, n)) continue;
                all++;
                if (net.Today ? Outgrew(n) > 0.01f : WonBy(push, n) > 0) faster++;
            }

            return faster > 0 && 2 * faster >= all;
        }

        /// <summary>So many leaves as count in the order of the names: less than half a one is none.</summary>
        static float Moved(ChainNet.Node n) => Gained(n) is float won && won >= 0.5f ? won : 0;

        /// <summary>The same without the place that the push itself is about: whoever says "the Strait of Hormuz is half shut" has said so.</summary>
        public static void Named(ChainField.Push push, bool lifts, List<ChainNet.Node> into)
        {
            if (Why == Pushing.Step && Told(push, lifts, into)) return;
            Whom(push, lifts, into);
            into.RemoveAll(n => Itself(push, n));
        }

        /// <summary>What it is called beside others: by its short name, unless one of them has the same.</summary>
        internal static string NameOf(ChainNet.Node n, IReadOnlyList<ChainNet.Node> beside)
        {
            ChainNet.Node own = Known(n);
            foreach (ChainNet.Node o in beside)
            {
                if (o != n && Known(o).Brief == own.Brief) return own.Said;
            }

            return own.Brief;
        }

        internal static bool Itself(ChainField.Push push, ChainNet.Node n) => n.kind == "place" && push.name.IndexOf(n.Said, StringComparison.OrdinalIgnoreCase) >= 0;

        internal static bool Stands(ChainNet.Node n) => n.Here && (ChainTree.Whole == null || ChainTree.Whole.Grows[n.Index]);

        /// <summary>The middle of a thing, how far it reaches and half its height; of one that is still to come, where it will be.</summary>
        internal static (Vector3 at, float reach, float tall) Place(ChainNet.Node n)
        {
            int i = n.Index;
            // while it still grows out of its wood it is called where it will stand
            bool young = coming != null && coming.Grows[i] && ChainGpu.Now.Reach[i] < 0.5f * coming.Broad[i];
            return young ? (coming.At[i], coming.Broad[i], coming.Tall[i]) : (ChainGpu.Now.At[i], ChainGpu.Now.Reach[i], ChainGpu.Now.Tall[i]);
        }

        static readonly List<ChainNet.Node> some = new List<ChainNet.Node>();
        static readonly List<Met> met = new List<Met>();

        /// <summary>The wood a shock runs through: how far from where the ground broke, how strongly, and whether something living breaks there.</summary>
        static readonly Dictionary<int, (float far, float strong)> wood = new Dictionary<int, (float, float)>();

        static void Reach(Blow b)
        {
            Array.Clear(b.Strong, 0, b.Strong.Length);
            Array.Clear(b.Leaves, 0, b.Leaves.Length);
            Array.Clear(b.Wide, 0, b.Wide.Length);
            Array.Clear(b.Lit, 0, b.Lit.Length);
            Array.Fill(b.Comes, 1000f);
            Array.Fill(b.Reached, new Vector4(-1, 0, 0, 0));
            Array.Fill(b.Through, new Vector4(-1, 0, 0, 0));
            Array.Clear(b.Places, 0, b.Places.Length);
            b.Fresh = true;
            b.Quick = b.Misses = b.Passed = false;
            if (b.Kind == 3)
            {
                if (b.Push == Year) Everybody(b);
                else Outcomes(b);
                return;
            }

            met.Clear();
            if (b.Why != Pushing.Step || !Meet(b.Push, met)) Meet(b.Push);
            foreach (Met m in met)
            {
                if (ToCome(m.Node)) continue;
                b.Strong[m.Node.Index] = m.Strong;
                b.Leaves[m.Node.Index] = m.Part;
                b.Wide[m.Node.Index] = m.Wide;
            }

            b.Breaks = 0;
            b.Side = ChainShiftWords.HandOf(b.Push) == "China" ? 1 : -1;
            b.Misses = met.Count == 0;
            b.Out = ChainShiftLayer.Edge(b.Side);
            if (b.Misses)
            {
                Pass(b);
                return;
            }

            if (b.Kind == 1) Ground(b);
            // a hand comes in as high as those it reaches stand, so that it lies level
            b.High = 0;
            foreach (Met m in met) b.High += Place(m.Node).at.y / met.Count;
            float all = 0;
            for (int k = 0; k < met.Count; k++)
            {
                (ChainNet.Node n, float strong) = (met[k].Node, met[k].Strong);
                (Vector3 at, float reach, float tall) = Place(n);
                // light falls, a hand takes the longer the farther off it is; the shock has its time from the wood it runs through
                if (b.Kind == 0) b.Comes[n.Index] = strong > 0 ? 0.35f + (ChainShiftLayer.Top - at.y) / Falls : 1.1f + 0.10f * k;
                else if (b.Kind == 2) b.Comes[n.Index] = Arrives(Mathf.Abs((strong < 0 ? ChainGpu.Now.Foot[n.Index].x : at.x) - b.Side * b.Out));
                all += Weight(b, met[k]);
                if (ToCome(n))
                {
                    b.Places[k] = new Vector4(at.x, at.y, at.z, reach);
                    Budding(b, n, at, reach, tall);
                    continue;
                }

                foreach (ChainNet.Link l in n.Needs)
                {
                    if (l.Moment == net.Now && ChainForm.Now.Thick(l) > 0) b.Lit[l.Index] = Mathf.Max(b.Lit[l.Index], strong > 0 ? 0.95f : 0.35f);
                }
            }

            // few leaves won are few streaks of light, a small crown takes little steel: the rest of the grains stay dark
            if (b.Kind != 1) all = Mathf.Max(all, b.Kind == 0 ? Dense : 0.6f * Dense);
            float before = 0;
            for (int k = 0; k < met.Count; k++)
            {
                before += Weight(b, met[k]) / Mathf.Max(1e-4f, all);
                b.Reached[k] = new Vector4(met[k].Node.Index, before, met[k].Strong, b.Comes[met[k].Node.Index]);
            }

            if (net.Today && b.Why != Pushing.Step) Trade(b);
        }

        /// <summary>Those it lifts and sinks in the tree as it stands: the first of them the most.</summary>
        static void Meet(ChainField.Push push)
        {
            for (int side = 0; side < 2; side++)
            {
                Whom(push, side == 0, some);
                for (int k = 0; k < some.Count && met.Count < Things; k++)
                {
                    float strong = Mathf.Max(0.55f, 1 - 0.09f * k);
                    ChainNet.Node n = some[k];
                    if (!met.Exists(m => m.Node == n)) met.Add(new Met { Node = n, Strong = side == 0 ? strong : -strong, Won = Won(push, n), Part = Part(push, n, side == 0) * strong });
                }
            }
        }

        /// <summary>
        /// What one wins another loses: while those it lifts put out what they won in the last year, as many leaves fall all over the tree,
        /// from everyone who lost some, in the measure of the loss.
        /// </summary>
        static void Trade(Blow b)
        {
            const float From = 1.5f;
            (float won, float lost) = (0, 0);
            foreach (ChainNet.Node n in net.Nodes)
            {
                won += b.Leaves[n.Index] * ChainForm.Now.Leaves(n).x;
                if (b.Strong[n.Index] == 0) lost -= Mathf.Min(0, Gained(n));
            }

            float part = lost > 0 ? Mathf.Clamp01(won / lost) : 0;
            foreach (ChainNet.Node n in net.Nodes)
            {
                float own = ChainForm.Now.Leaves(n).x;
                if (b.Strong[n.Index] != 0 || own < 0.5f || Gained(n) >= 0) continue;
                b.Leaves[n.Index] = part * Gained(n) / own;
                b.Comes[n.Index] = From;
            }
        }

        /// <summary>The leaves a year won open, those it lost fall, from the ground up.</summary>
        static void Everybody(Blow b)
        {
            Array.Fill(b.Lit, 0.75f);
            foreach (ChainNet.Node n in net.Nodes)
            {
                float own = Stands(n) ? ChainForm.Now.Leaves(n).x : 0, part = own > 0.5f ? Gained(n) / own : 0;
                if (part == 0) continue;
                b.Leaves[n.Index] = Mathf.Clamp(part, -0.6f, 0.7f);
                b.Strong[n.Index] = Mathf.Clamp(5 * part, -1, 1);
                b.Comes[n.Index] = 0.3f + 0.30f * Mathf.Max(0, ChainGpu.Now.At[n.Index].y);
            }
        }

        /// <summary>
        /// Those whom it moved do not stand in this tree. Light falls beside them to the ground, the ground breaks where nobody stands, a
        /// hand reaches through behind them all.
        /// </summary>
        static void Pass(Blow b)
        {
            const int Shafts = 5;
            float ground = ChainForm.Now.Ground, wide = ChainShiftLayer.Broad;
            if (b.Kind == 1) b.Breaks = -0.38f * wide;
            for (int k = 0; b.Kind == 0 && k < Shafts; k++)
            {
                b.Places[k] = new Vector4(wide * (0.34f * (k - 2) + 0.07f * (k % 2)), ground - 0.05f, 0.5f, 0.10f + 0.05f * (k * 2 % 3));
                b.Reached[k] = new Vector4(0, 0.7f * (k + 1) / Shafts, 0.6f, 2.4f);
            }

            if (b.Kind != 2) return;
            b.High = Mathf.Lerp(ground, ChainShiftLayer.Top, 0.55f);
            b.Places[0] = new Vector4(-b.Side * (b.Out + 1), b.High + 0.6f, 1, 0.8f);
            b.Reached[0] = new Vector4(0, 0.6f, -0.6f, 1000);
        }

        /// <summary>Seconds until the steel closes round a neck so far from the wrist (ChShift.shader, Steel).</summary>
        static float Arrives(float far) => 0.6f + 0.115f * far;

        static void Budding(Blow b, ChainNet.Node n, Vector3 at, float reach, float tall)
        {
            foreach (Bud had in Buds)
            {
                if (had.Node == n) return;
            }

            if (Buds.Count >= MostBuds) return;
            BudsLeft = 1;
            bool root = coming.Root[n.Index];
            ChainNet.Node will = Known(n);
            Buds.Add(new Bud
            {
                Node = n, Place = new Vector4(at.x, at.y, at.z, reach), Of = new Vector4(will.works[0], will.works[1], will.works[2], root ? -tall : tall),
                Time = -(b.Kind == 1 ? 0.5f : b.Comes[n.Index]) / b.Pace, Kind = b.Kind, Side = b.Side
            });
        }

        /// <summary>So many streaks of light, or filings, are as many as there are grains.</summary>
        const float Dense = 3400;

        /// <summary>How many of the grains are its own: of light the more, the more leaves it won; of steel as its crown is wide.</summary>
        static float Weight(Blow b, in Met m)
        {
            if (b.Kind == 2) return 260 + 640 * Mathf.Sqrt(Place(m.Node).reach);
            if (b.Kind == 1 || m.Strong <= 0) return b.Kind == 1 ? 1 : 0;
            if (ToCome(m.Node)) return m.Strong * m.Strong * (110 + 420 * Place(m.Node).reach);
            return m.Strong * m.Strong * (30 + 36 * Mathf.Sqrt(Mathf.Clamp(m.Won, 4, 150)));
        }

        /// <summary>So many leaves somebody won, or lost, by a push: today in the last year, in the past by the year it led to. Counted, not guessed; 0 where nobody knows.</summary>
        static float Won(ChainField.Push push, ChainNet.Node n) => net.Today ? OfNow(push) ? Gained(n) : 0 : WonBy(push, n);

        /// <summary>
        /// Which part of its leaves opens, or falls: as many as it won or lost. What is pressed down need not have shrunk, and then drops none; and
        /// what it had lost by a year of the past is no longer there to fall.
        /// </summary>
        static float Part(ChainField.Push push, ChainNet.Node n, bool lifts)
        {
            float own = ChainForm.Now.Leaves(n).x, won = Won(push, n);
            if (own < 0.5f || won > 0 != lifts || !lifts && !net.Today) return 0;
            return lifts ? Mathf.Min(0.70f, won / own) : -Mathf.Min(0.30f, -won / own);
        }

        /// <summary>
        /// The ground breaks where the first of those it hits stands in it, or under the wood that leads down from them; from there the
        /// shock runs up through the wood to each of them, and on into what stands on those it sinks.
        /// </summary>
        static void Ground(Blow b)
        {
            ChainNet.Node first = null;
            for (int pass = 0; pass < 2 && first == null; pass++)
            {
                foreach (Met m in met)
                {
                    if (m.Strong < 0 == (pass == 0) && InGround(m.Node)) first ??= m.Node;
                }
            }

            wood.Clear();
            // none of them stands in it: then under the one it sinks most
            foreach (Met m in met)
            {
                if (m.Strong < 0) first ??= Foot(m.Node);
            }

            if (first == null && met.Count > 0) first = Foot(met[0].Node);
            b.Breaks = first != null ? Mathf.Clamp(Place(first).at.x, -0.72f * ChainShiftLayer.Broad, 0.72f * ChainShiftLayer.Broad) : 0;
            foreach (Met m in met)
            {
                // the blow goes to those it hits; to those it lifts only a tremor
                float hard = m.Strong < 0 ? m.Strong : 0.5f * m.Strong, far = Climb(m.Node, hard, b.Breaks, 0);
                b.Comes[m.Node.Index] = 0.2f + far / Runs;
                if (m.Strong > 0) continue;
                // and on into those who could least do without it
                int more = 0;
                foreach (ChainNet.Link l in m.Node.Feeds)
                {
                    if (more >= 3 || l.Moment != net.Now || l.need < 0.25f || ChainForm.Now.Thick(l) <= 0) continue;
                    more++;
                    Through(l, far, 0.6f * m.Strong * Mathf.Min(1, 0.4f + l.need));
                }
            }

            float all = 0;
            foreach (KeyValuePair<int, (float far, float strong)> w in wood) all += Grains(w.Key, w.Value.strong);
            float before = 0;
            int at = 0;
            foreach (KeyValuePair<int, (float far, float strong)> w in wood)
            {
                if (at >= Limbs) break;
                before += Grains(w.Key, w.Value.strong) / Mathf.Max(1e-4f, all);
                b.Through[at++] = new Vector4(w.Key, before, w.Value.strong, w.Value.far);
                b.Lit[w.Key] = Mathf.Max(b.Lit[w.Key], 0.85f * Mathf.Abs(w.Value.strong));
            }
        }

        static float Grains(int link, float strong) => (0.15f + ChainTree.Whole.Length[link]) * (0.35f + Mathf.Abs(strong));

        static bool InGround(ChainNet.Node n) => ToCome(n) ? coming.Root[n.Index] : ChainTree.Whole != null && ChainTree.Whole.Root[n.Index];

        /// <summary>The limb that carries it: the thickest of those that are drawn and come from below.</summary>
        static ChainNet.Link Under(ChainNet.Node n)
        {
            ChainNet.Link best = null;
            foreach (ChainNet.Link l in n.Needs)
            {
                if (l.Moment != net.Now || l.From.level >= n.level || ChainForm.Now.Thick(l) <= 0) continue;
                if (best == null || ChainForm.Now.Thick(l) > ChainForm.Now.Thick(best)) best = l;
            }

            return best;
        }

        static ChainNet.Node Foot(ChainNet.Node n)
        {
            for (int k = 0; k < 14 && Under(n) is ChainNet.Link l; k++) n = l.From;
            return n;
        }

        /// <summary>Marks the wood from the ground up to a thing; returns how far that is from where the ground broke.</summary>
        static float Climb(ChainNet.Node n, float strong, float from, int depth)
        {
            ChainNet.Link l = depth < 14 ? Under(n) : null;
            if (l == null) return 0.35f * Mathf.Abs(Place(n).at.x - from);
            float far = Climb(l.From, strong, from, depth + 1);
            Through(l, far, strong);
            return far + ChainTree.Whole.Length[l.Index];
        }

        static void Through(ChainNet.Link l, float far, float strong)
        {
            // through the same wood runs what is stronger
            if (wood.TryGetValue(l.Index, out (float far, float strong) had)) wood[l.Index] = (Mathf.Min(far, had.far), Mathf.Abs(strong) > Mathf.Abs(had.strong) ? strong : had.strong);
            else if (wood.Count < Limbs) wood[l.Index] = (far, strong);
        }

        // ---- what everyone in the tree feels of it

        /// <summary>How bright all stay whom the push that is on passes by.</summary>
        static float Others => now.Misses ? 0.85f : now.Kind == 3 ? 0.70f : Why == Pushing.Weather ? 0.62f : Why == Pushing.Pointed ? 0.50f : 0.42f;

        static float? Body(ChainNet.Node n)
        {
            if (now == null) return null;
            if (now.Push == Year) return now.Time < now.Comes[n.Index] ? 0.72f : Mathf.Lerp(0.72f, now.Strong[n.Index] > 0 ? 1 : 0.34f, Mathf.Abs(now.Strong[n.Index]));
            // between two years the work of one push stays while the next is told: the last word counts
            Blow last = null;
            foreach (Blow b in Blows)
            {
                if (b.Time >= 0 && b.Ended < 0 && b.Strong[n.Index] != 0 && b.Time >= b.Comes[n.Index] && (last == null || b.Nth > last.Nth)) last = b;
            }

            return last == null ? Others : last.Strong[n.Index] > 0 ? 1 : 0.42f * Others;
        }

        static float? Stream(ChainNet.Link l)
        {
            if (now == null) return null;
            float light = 0.85f * Others;
            foreach (Blow b in Blows)
            {
                if (b.Time >= 0 && b.Ended < 0) light = Mathf.Max(light, b.Lit[l.Index]);
            }

            return light;
        }

        /// <summary>A thing is lifted, or sags, once the push has come to it: written over where it stands and how far it reaches.</summary>
        internal static void Move(int node, ref Vector3 at, ref float reach, ref float tall)
        {
            for (int s = 0; s < Slots; s++)
            {
                Blow b = Blows[s];
                if (b.Time < 0 || b.Strong[node] == 0 || b.Push == Outcome) continue;
                float t = b.Time - b.Comes[node];
                if (t <= 0) continue;
                float come = 1 - Mathf.Exp(-3.6f * t) * Mathf.Cos(5.5f * t);
                // it goes back; or, where the tree goes on, it turns into what the thing is from then on
                float go = b.Passed ? 1 - ChainGpu.Now.Glided[node] : b.Ended < 0 ? 1 : b.Lasts * (1 - Mathf.SmoothStep(0, 1, b.Ended / 1.6f)), f = b.Strong[node] * b.Force * come * go;
                at.y += (f > 0 ? 0.085f : 0.075f) * f;
                float wide = b.Wide[node] > 0 ? Mathf.LerpUnclamped(1, b.Wide[node], come * go) : 1 + (f > 0 ? 0.13f : 0.07f) * f;
                reach *= wide;
                tall *= wide;
                // a hand presses it aside; what stands on the ground that breaks shakes
                if (b.Kind == 2 && f < 0) at.x += 0.07f * b.Side * f;
                if (b.Kind == 1) at.x += 0.016f * b.Force * b.Lasts * Mathf.Abs(b.Strong[node]) * Mathf.Sin(23 * t + node) * Mathf.Exp(-1.1f * t);
            }
        }

        internal static void Tick(float dt)
        {
            Wait();
            foreach (Blow b in Blows)
            {
                if (b.Time < 0) continue;
                float d = dt * b.Pace;
                if (Frozen >= 0 && b == now) b.Time = Frozen;
                else b.Time += d;
                if (b.Over >= 0) b.Over += d;
                else b.Force = Mathf.MoveTowards(b.Force, Goal(b), 0.8f * dt);
                if (b.Ended < 0) continue;
                b.Ended += d;
                if (b.Quick) b.Lasts = Mathf.MoveTowards(b.Lasts, 0, (b.Passed ? 1 : 2.5f) * dt);
                if (b.Ended > Clears || b.Quick && b.Lasts <= 0 && b.Ended > 2.6f && (!b.Passed || ChainState.Settled01 >= 1)) (b.Time, b.Over, b.Ended, b.Push) = (-1, -1, -1, null);
            }

            Steps(dt);
            Grow(dt);
            if (upright == ChainRoot.Upright) return;
            // on a screen of another shape the tree stands otherwise
            upright = ChainRoot.Upright;
            foreach (Blow b in Blows)
            {
                if (b.Time >= 0) (b.Quick, b.Over, b.Ended) = (true, Mathf.Max(b.Over, 2.6f), Mathf.Max(b.Ended, 2.6f));
            }

            Buds.Clear();
            // whoever holds one goes on holding it, and years that still wait on their pushes go on being told: the one that is there goes through
            // the tree anew
            (Blow was, Pushing why) = (now, Why);
            if (was != null && why != Pushing.Held && !(why == Pushing.Step && stage != Stage.None)) was = null;
            Hush();
            if (was != null) Show(was.Push, why, was.Share);
        }

        static bool upright;
    }
}
