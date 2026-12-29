using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What turned one year of the tree into the next. When somebody goes on to a later year, the pushes that moved the tree most come
    /// first, three of them, and what each did to those it moved stays on them until the tree goes on: cause, then effect. How much one
    /// moved is counted in leaves, from the two trees it lies between, and nobody is named of whom the next tree shows the opposite.
    /// Then what came of it all is said: who won most, who lost most.
    /// </summary>
    public static partial class ChainShift
    {
        /// <summary>How many are told between two years.</summary>
        const int Most = 3;

        /// <summary>Seconds a push has the word, and what the largest has beyond that; in the last of them before the next begins its light goes out.</summary>
        const float Least = 1.6f, More = 0.9f, Dusk = 0.22f;

        /// <summary>Seconds after the last push began at which the tree goes on under it.</summary>
        const float Reacts = 1.4f;

        /// <summary>Seconds what came of it can still be read once the tree has arrived; the same while the years run by themselves.</summary>
        const float Reads = 2.4f, ReadsRunning = 1.6f;

        /// <summary>Seconds a tree stands between two steps while the years run by themselves.</summary>
        const float Stays = 4.5f;

        /// <summary>Seconds it is said that the tree is another one from here on: of the whole world, no longer of America alone.</summary>
        const float Widens = 3.6f;

        /// <summary>What came of a step: whom it left with more leaves, and whom with fewer.</summary>
        public static readonly ChainField.Push Outcome = new ChainField.Push { id = "outcome", name = "", kind = "all" };

        /// <summary>Of what had many leaves before the step, and is not counted in the year it led to.</summary>
        internal static readonly List<ChainNet.Node> Uncounted = new List<ChainNet.Node>();

        /// <summary>What a push did to one trade: how many leaves that won or lost in the step of the push, and by whom the two trees that are shown bear it out.</summary>
        sealed class Change
        {
            public ChainNet.Node Of;
            public bool Lifts;
            public float Leaves;
            public readonly List<(ChainNet.Node node, float leaves, bool born)> Who = new List<(ChainNet.Node, float, bool)>();
        }

        // ---- leaves, counted

        /// <summary>By year and thing its leaves there, below 0 where it does not stand.</summary>
        static float[][] own;

        /// <summary>Who does the work of a trade in a year: the trade itself and the firms of its kind.</summary>
        static readonly Dictionary<(int moment, int trade), int[]> doing = new Dictionary<(int, int), int[]>();

        static float Own(int moment, int node)
        {
            if (own[moment] == null)
            {
                ChainTreeLaw tree = ChainTree.In(moment);
                own[moment] = new float[net.Nodes.Count];
                for (int i = 0; i < own[moment].Length; i++) own[moment][i] = tree != null && tree.Grows[i] ? (float)tree.Own[i] : -1;
            }

            return own[moment][node];
        }

        static int[] Doing(int moment, int trade)
        {
            if (doing.TryGetValue((moment, trade), out int[] who)) return who;
            List<int> found = new List<int>();
            ChainNet.Node[] facts = net.Moments[moment].Facts;
            ChainNet.Node of = net.Nodes[trade];
            for (int i = 0; i < facts.Length; i++)
            {
                if (facts[i] != null && (i == trade || of.kind != "company" && facts[i].kind == "company" && facts[i].kindOf == of.id)) found.Add(i);
            }

            return doing[(moment, trade)] = found.ToArray();
        }

        /// <summary>
        /// All leaves of a trade in a year, below 0 where nobody of it stands. Its firms are counted in: one that is named in one year and only a
        /// part of its trade in the next has not lost what it has there.
        /// </summary>
        static float All(int moment, int trade)
        {
            float all = -1;
            foreach (int i in Doing(moment, trade))
            {
                float one = Own(moment, i);
                if (one >= 0) all = Mathf.Max(0, all) + one;
            }

            return all;
        }

        static int At(int year)
        {
            for (int m = 0; m < net.Moments.Count; m++)
            {
                if (net.Moments[m].year == year) return m;
            }

            return -1;
        }

        static int Last => net.Moments.Count - 1;

        /// <summary>
        /// Whom a push moved the way it is said to between the two years it lies between, those with the most leaves first. Between the last two
        /// nothing can be counted: the tree of 2015 is America's, that of today the world's.
        /// </summary>
        static List<Change> Changes(ChainField.Push push)
        {
            List<Change> found = new List<Change>();
            int from = At(push.from), to = At(push.to);
            if (from < 0 || to < 0 || to == Last || ChainShiftWords.Abroad(push)) return found;
            for (int side = 0; side < 2; side++)
            {
                foreach (ChainNet.Node n in side == 0 ? push.Up : push.Down)
                {
                    float was = All(from, n.Index), then = All(to, n.Index), won = was >= 0 && then >= 0 || side == 0 && then >= 0 ? then - Mathf.Max(0, was) : 0;
                    if ((side == 0 ? won : -won) >= 0.5f) found.Add(new Change { Of = n, Lifts = side == 0, Leaves = Mathf.Abs(won) });
                }
            }

            found.Sort((a, b) => b.Leaves.CompareTo(a.Leaves));
            return found;
        }

        /// <summary>Whether two trees bear out what is said of a trade, and who of it: those that stand in both before those that only the later one has.</summary>
        static bool Shows(Change c, int a, int b)
        {
            c.Who.Clear();
            float was = All(a, c.Of.Index), then = All(b, c.Of.Index);
            if (c.Lifts ? then < 0 || was >= 0 && then <= was : was < 0 || then >= was) return false;
            HashSet<int> all = new HashSet<int>(Doing(a, c.Of.Index));
            all.UnionWith(Doing(b, c.Of.Index));
            foreach (int i in all)
            {
                float had = Own(a, i), has = Own(b, i);
                if (had >= 0 && (has >= 0 || !c.Lifts))
                {
                    float won = Mathf.Max(0, has) - had;
                    if ((c.Lifts ? won : -won) >= 0.5f) c.Who.Add((net.Nodes[i], won, false));
                }
                else if (had < 0 && has > 0.5f && c.Lifts) c.Who.Add((net.Nodes[i], has, true));
            }

            if (c.Who.Exists(w => !w.born)) c.Who.RemoveAll(w => w.born);
            c.Who.Sort((x, y) => Mathf.Abs(y.leaves).CompareTo(Mathf.Abs(x.leaves)));
            return c.Who.Count > 0;
        }

        /// <summary>So many leaves a thing won, or lost, by the year a push of the past led to; 0 where its whole trade went the other way.</summary>
        static float WonBy(ChainField.Push push, ChainNet.Node n)
        {
            int from = At(push.from), to = At(push.to);
            if (from < 0 || to < 0 || to == Last) return 0;
            float all = Mathf.Max(0, All(to, n.Index)) - Mathf.Max(0, All(from, n.Index)), one = Mathf.Max(0, Own(to, n.Index)) - Mathf.Max(0, Own(from, n.Index));
            return Own(to, n.Index) < 0 || all > 0 != one > 0 ? 0 : one;
        }

        /// <summary>
        /// How large a push was, in leaves: those it won or lost for others in its own step, and as many as the money that is known of it would
        /// be on the tree of today, where that is known as a part of what America or the world made.
        /// </summary>
        internal static float Weighs(ChainField.Push push)
        {
            float all = 0;
            foreach (Change c in Changes(push)) all += c.Leaves;
            return all + Money(push);
        }

        static float Money(ChainField.Push push)
        {
            if (push.size <= 0 || push.sizeOf == null || push.sizeOf.IndexOf("US output", StringComparison.Ordinal) < 0 && push.sizeOf.IndexOf("world output", StringComparison.Ordinal) < 0) return 0;
            if (today <= 0)
            {
                for (int i = 0; i < net.Nodes.Count; i++) today += Mathf.Max(0, Own(Last, i));
            }

            return push.size * today;
        }

        /// <summary>All leaves of the tree of today.</summary>
        static float today;

        // ---- which are told

        /// <summary>Those that wait to be told, with how large each is beside the largest, 0 to 1.</summary>
        static readonly List<(ChainField.Push push, float share)> queue = new List<(ChainField.Push, float)>();

        /// <summary>What is told of each; a push that is not in it is told by the file.</summary>
        static readonly Dictionary<ChainField.Push, List<Change>> tell = new Dictionary<ChainField.Push, List<Change>>();

        static readonly List<ChainField.Push> told = new List<ChainField.Push>(), listed = new List<ChainField.Push>();

        /// <summary>Those that are told on the way from one year to the other; and, where years were skipped, all that are worth a line in the list.</summary>
        public static IReadOnlyList<ChainField.Push> Telling => told;

        public static IReadOnlyList<ChainField.Push> Listing => listed;

        /// <summary>
        /// Out of all pushes between two years: the strongest from above and the strongest from below, from two different steps where several were
        /// skipped; and a third, a rule rather than another of the same. Each is told of whom none before it was. In the order in which they came.
        /// </summary>
        static void Choose(int a, int b)
        {
            queue.Clear();
            tell.Clear();
            told.Clear();
            listed.Clear();
            (int from, int to) = (net.Moments[a].year, net.Moments[b].year);
            Dictionary<ChainField.Push, List<Change>> of = new Dictionary<ChainField.Push, List<Change>>();
            foreach (ChainField.Push p in ChainField.Now.Pushes)
            {
                if (p.from < from || p.to > to || ChainShiftWords.Abroad(p)) continue;
                List<Change> all = Changes(p);
                if (b != Last) all.RemoveAll(c => !Shows(c, a, b));
                of[p] = all;
            }

            HashSet<ChainNet.Node> taken = new HashSet<ChainNet.Node>();
            HashSet<int> steps = new HashSet<int>();
            bool more = false;
            float Worth(ChainField.Push p, bool alone = false)
            {
                float all = 0;
                foreach (Change c in of[p]) all += alone || !taken.Contains(c.Of) ? c.Leaves : 0;
                return p.to != net.Moments[Last].year && all <= 0 ? 0 : all + Money(p);
            }

            bool Take(int group, int other = -1)
            {
                ChainField.Push best = null;
                float most = 0;
                bool anew = false;
                foreach (ChainField.Push p in of.Keys)
                {
                    int g = Group(p);
                    if (g != group && g != other && group >= 0 || told.Contains(p) || listed.Contains(p)) continue;
                    float worth = Worth(p) * (g == 2 ? 1.25f : 1);
                    bool step = !steps.Contains(p.from);
                    if (worth <= 0 || best != null && (step == anew ? worth <= most : anew)) continue;
                    (best, most, anew) = (p, worth, step);
                }

                if (best == null) return false;
                (told.Count < Most && !more ? told : listed).Add(best);
                steps.Add(best.from);
                tell[best] = of[best].FindAll(c => !taken.Contains(c.Of));
                foreach (Change c in of[best]) taken.Add(c.Of);
                return true;
            }

            (float above, float below) = (0, 0);
            foreach (ChainField.Push p in of.Keys)
            {
                if (Group(p) == 0) above = Mathf.Max(above, Worth(p));
                else if (Group(p) == 1) below = Mathf.Max(below, Worth(p));
            }

            Take(above >= below ? 0 : 1);
            Take(above >= below ? 1 : 0);
            Take(2, 0);
            while (told.Count < Most && Take(-1)) { }
            if (told.Count == 0) return;
            if (b - a > 1)
            {
                // who skips several steps gets the list a little longer than the telling
                more = true;
                int Many(int group) => told.FindAll(p => Group(p) == group).Count + listed.FindAll(p => Group(p) == group).Count;
                for (int group = 0; group < 3; group++)
                {
                    while (Many(group) < (group < 2 ? 2 : 1) && Take(group)) { }
                }

                listed.AddRange(told);
                listed.Sort((x, y) => When(x) != When(y) ? When(x).CompareTo(When(y)) : string.CompareOrdinal(x.name, y.name));
            }

            told.Sort((x, y) => When(x) != When(y) ? When(x).CompareTo(When(y)) : string.CompareOrdinal(x.name, y.name));
            float largest = 0;
            foreach (ChainField.Push p in told) largest = Mathf.Max(largest, Worth(p, true));
            foreach (ChainField.Push p in told) queue.Add((p, largest > 0 ? Mathf.Sqrt(Worth(p, true) / largest) : 1));
            // over the tree of today they are told by the file
            if (b == Last) tell.Clear();
        }

        /// <summary>The year a push came.</summary>
        internal static int When(ChainField.Push p) => p.when != null && p.when.Length > 0 ? p.when[0] : p.since > 0 ? p.since : p.from;

        /// <summary>From above, from below, by a state's hand, or all of a year.</summary>
        internal static int Group(ChainField.Push p) => p.FromAbove ? 0 : p.FromBelow ? 1 : p == Year || p == Outcome ? 3 : 2;

        /// <summary>Who won and who lost most between two years, of those that stand in both; and what there is no count of in the later one.</summary>
        static void Tally(int a, int b)
        {
            List<(int trade, float won)> all = new List<(int, float)>(), gone = new List<(int, float)>();
            float leaves = 0;
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                leaves += Mathf.Max(0, Own(a, i));
                if ((net.Moments[b].Facts[i] ?? net.Moments[a].Facts[i])?.kind is not string kind || kind == "company") continue;
                float was = All(a, i), then = All(b, i);
                if (was >= 0 && then >= 0) all.Add((i, then - was));
                else if (was >= 0) gone.Add((i, was));
            }

            all.Sort((x, y) => y.won.CompareTo(x.won));
            gone.Sort((x, y) => y.won.CompareTo(x.won));
            Outcome.Up = Two(all, b, 1);
            all.Reverse();
            Outcome.Down = Two(all, b, -1);
            Uncounted.Clear();
            foreach ((int trade, float had) in gone)
            {
                if (Uncounted.Count < 3 && had > 0.05f * leaves) Uncounted.Add(net.Moments[a].Facts[trade] ?? net.Nodes[trade]);
            }
        }

        static ChainNet.Node[] Two(List<(int trade, float won)> of, int moment, int way)
        {
            List<ChainNet.Node> two = new List<ChainNet.Node>();
            foreach ((int trade, float won) in of)
            {
                if (two.Count < 2 && way * won > 10) two.Add(net.Nodes[trade]);
            }

            return two.ToArray();
        }

        /// <summary>The thing one points to when one names a trade: itself, or, where the year it leads to has leaves of it only in its firms, the largest of them.</summary>
        static ChainNet.Node Stem(ChainNet.Node trade)
        {
            int best = trade.Index;
            if (Own(goal, best) >= 0) return trade;
            foreach (int i in Doing(goal, trade.Index))
            {
                if (Own(goal, i) > Own(goal, best)) best = i;
            }

            return net.Nodes[best];
        }

        static void Outcomes(Blow b)
        {
            Array.Fill(b.Lit, 0.75f);
            foreach (ChainNet.Node n in Outcome.Up) (b.Strong[Stem(n).Index], b.Comes[Stem(n).Index]) = (1, 0);
            foreach (ChainNet.Node n in Outcome.Down) (b.Strong[Stem(n).Index], b.Comes[Stem(n).Index]) = (-1, 0);
        }

        // ---- who is moved, and what they are called

        /// <summary>Whom a push of the step moves, as counted; false: nothing was counted of it.</summary>
        static bool Meet(ChainField.Push push, List<Met> into)
        {
            if (!tell.TryGetValue(push, out List<Change> changes) || changes.Count == 0) return false;
            foreach (Change c in changes)
            {
                float strong = Mathf.Clamp(Mathf.Sqrt(c.Leaves / changes[0].Leaves), 0.6f, 1);
                foreach ((ChainNet.Node n, float leaves, bool _) in c.Who)
                {
                    if (into.Count >= Things || into.Exists(m => m.Node == n)) continue;
                    float had = Mathf.Max(1, Own(net.Now, n.Index)), has = Mathf.Max(0, had + leaves);
                    into.Add(new Met
                    {
                        Node = n, Strong = c.Lifts ? strong : -strong, Won = Mathf.Abs(leaves), Part = Mathf.Clamp(leaves / had, -0.6f, 0.7f),
                        // the better part of the way to what it will be: the rest is the tree's to go
                        Wide = Mathf.Clamp(Mathf.Lerp(1, Mathf.Sqrt(has / had), 0.6f), 0.62f, 1.5f)
                    });
                }
            }

            return into.Count > 0;
        }

        /// <summary>Whom a push of the step is said to lift, or sink: of each trade the one that won or lost most in it; false: nothing was counted of it.</summary>
        static bool Told(ChainField.Push push, bool lifts, List<ChainNet.Node> into)
        {
            if (push == Outcome)
            {
                into.Clear();
                foreach (ChainNet.Node n in lifts ? Outcome.Up : Outcome.Down) into.Add(Stem(n));
                return true;
            }

            if (!tell.TryGetValue(push, out List<Change> changes)) return false;
            into.Clear();
            foreach (Change c in changes)
            {
                if (c.Lifts == lifts && into.Count < 2 && c.Who.Count > 0 && !into.Contains(c.Who[0].node)) into.Add(c.Who[0].node);
            }

            return true;
        }

        /// <summary>While pushes lead to a later year, the tree there will be then; else null.</summary>
        static ChainTreeLaw coming;

        /// <summary>It is not there yet, and will be in the year to which the pushes lead that are told just now.</summary>
        internal static bool ToCome(ChainNet.Node n) => coming != null && coming.Grows[n.Index] && !Stands(n);

        /// <summary>What is known of a thing; while a step is told, in the year that leads to: there it may have another name.</summary>
        internal static ChainNet.Node Known(ChainNet.Node n) => (stage != Stage.None ? net.Moments[goal].Facts[n.Index] : null) ?? n;

        // ---- the course of a step

        /// <summary>Pushes are told while the tree waits; the tree goes on, under the last of them; it stands, and what came of it can be read.</summary>
        enum Stage { None, Told, Goes, Stands }

        static Stage stage;

        /// <summary>The year that is wanted; the one that comes without pushes; the one the years, running by themselves, ask for too early.</summary>
        static int goal, went = -1, wish = -1;

        /// <summary>The years run by themselves; the step leads to today, where the tree turns first; what came of it is said; the tree has turned; somebody had enough of it.</summary>
        static bool running, widens, summed, turned, hurried;

        /// <summary>The year one came from; seconds the push that is on still has, and has had, the word; seconds the tree has stood.</summary>
        static int since;

        static float left, had, stood, loose;

        /// <summary>The two years between which something is told this moment; 0: none.</summary>
        public static (int from, int to) Between => stage != Stage.None ? (since, net.Moments[goal].year) : (0, 0);

        /// <summary>It is told that the tree is another one from here on.</summary>
        public static bool Widening => stage == Stage.Goes && widens;

        /// <summary>For the shot list: there years come from a line, not from a hand, and go without pushes unless this asks for them.</summary>
        internal static bool Asked;

        /// <summary>Set by the panel: somebody else tells something, and years go without pushes; the key W is the panel's.</summary>
        internal static bool Barred, TakesKey;

        /// <summary>Seconds since the step began.</summary>
        internal static float Waits { get; private set; }

        static readonly bool test = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-frshots" || a.StartsWith("-smoke", StringComparison.Ordinal));

        static void Restart()
        {
            stage = Stage.None;
            went = wish = -1;
            (stood, loose, today) = (0, 0, 0);
            coming = null;
            queue.Clear();
            tell.Clear();
            told.Clear();
            listed.Clear();
            doing.Clear();
            Uncounted.Clear();
            Asked = false;
            own = new float[net?.Moments.Count ?? 0][];
        }

        /// <summary>Years come with pushes only forward, on the tree as one meets it, with nothing picked, and not where a law or a push is waiting for today's tree.</summary>
        static bool May(int want) => want > net.Now && !Barred && waits == null && !ChainLaws.Waits && FrontierState.Lens == Lens.People && FrontierState.Picked == null && ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null
                                     && !FrontierState.Placing && (ChainScene.Now == Scene.None || ChainScene.Now == Scene.Push) && ChainTree.Whole != null;

        static void Set(int moment)
        {
            float year = moment == Last ? FrontierState.Today : net.Moments[moment].year;
            if (FrontierState.Year != year) FrontierState.Year = year;
        }

        /// <summary>
        /// Before the tree goes on into a later year, what pushed it there: true as long as it must wait, and until then the year asked for is the
        /// one that is shown. Backward, or while someone drags along the row, it goes at once.
        /// </summary>
        internal static bool Holds(int want)
        {
            if (stage != Stage.None && want == goal)
            {
                if (stage != Stage.Told) return false;
                Set(net.Now);
                return true;
            }

            if (went == want) return false;
            bool drags = ChainShiftHand.Dragged && ChainShiftHand.SinceUp < 0.5f, clicked = Asked || ChainShiftHand.SinceUp < 0.5f;
            // whoever presses on the row may be about to drag along it
            if (ChainShiftHand.Held && !drags && !Asked && May(want)) return true;
            if (drags || test && !clicked && !Soon)
            {
                Release(false);
                went = want;
                return false;
            }

            if (!clicked && May(want) && (stage != Stage.None || stood < Stays))
            {
                // the years run by themselves, and faster than they can be told
                wish = want;
                Set(stage == Stage.None || stage == Stage.Told ? net.Now : goal);
                return true;
            }

            Release(false);
            if (May(want))
            {
                running = !clicked;
                Asked = false;
                if (Begin(want)) return true;
            }

            if (stage == Stage.None) went = want;
            return false;
        }

        /// <summary>The tree waits for its pushes: true. Into today it goes first: there it is another tree, and only there stand those whom the pushes move.</summary>
        static bool Begin(int want)
        {
            Choose(net.Now, want);
            if (queue.Count == 0) return false;
            Forget();
            (since, goal, wish) = (net.Moments[net.Now].year, want, -1);
            widens = want == Last;
            summed = turned = hurried = false;
            Waits = left = had = 0;
            Buds.Clear();
            ChainScene.Begin(Scene.Push);
            if (widens)
            {
                Hush();
                stage = Stage.Goes;
                Set(want);
                Because(Pushing.Step);
                return false;
            }

            stage = Stage.Told;
            coming = ChainTree.In(want);
            Tally(net.Now, want);
            Set(net.Now);
            Next();
            return true;
        }

        static void Next()
        {
            (ChainField.Push push, float share) = queue[0];
            queue.RemoveAt(0);
            Show(push, Pushing.Step, share);
            (left, had) = (Least + More * share, 0);
        }

        static void Steps(float dt)
        {
            stood = stage == Stage.None && ChainState.Settled01 >= 1 ? stood + dt : 0;
            if (stage == Stage.None)
            {
                if (wish < 0) return;
                // a hand on the tree: the years ask again, or they were stopped
                if (ChainShiftHand.Down || !May(wish)) wish = -1;
                else if (stood >= Stays)
                {
                    int want = wish;
                    (wish, running) = (-1, true);
                    if (Begin(want) || stage != Stage.None) return;
                    went = want;
                    Set(want);
                }

                return;
            }

            // someone wants to be out of it: then the tree goes on at once
            if (ChainScene.Now != Scene.Push)
            {
                Release();
                return;
            }

            Waits += dt;
            left -= dt;
            had += dt;
            bool there = net.Now == goal && ChainState.Settled01 >= 1;
            switch (stage)
            {
                case Stage.Told:
                    if (left < Dusk && queue.Count > 0) Fade(now);
                    if (queue.Count == 0 && !widens && had >= Reacts)
                    {
                        stage = Stage.Goes;
                        Set(goal);
                    }
                    else if (left <= 0 && queue.Count > 0) Next();
                    else if (left <= 0) Release();
                    return;
                case Stage.Goes:
                    if (widens)
                    {
                        if (!there || had < Widens) return;
                        stage = Stage.Told;
                        Next();
                        return;
                    }

                    if (left <= 0 && !summed)
                    {
                        summed = true;
                        Show(Outcome, Pushing.Step);
                    }

                    if (!there || !summed) return;
                    stage = Stage.Stands;
                    left = hurried ? 0 : running ? ReadsRunning : Reads;
                    return;
                default:
                    if (left <= 0) Release();
                    return;
            }
        }

        /// <summary>Enough of the pushes: the tree goes. And once it has gone, enough of what came of them.</summary>
        internal static void Skip()
        {
            // who has just asked for yet another year gets that one
            int want = net.Nearest(FrontierState.Year);
            if (want != net.Now && want != goal) return;
            if (stage != Stage.Told || widens)
            {
                Release();
                return;
            }

            queue.Clear();
            stage = Stage.Goes;
            left = 0;
            hurried = true;
            Set(goal);
        }

        /// <summary>The tree has turned: true if that is what the step has waited for. What its pushes did becomes what is there now.</summary>
        static bool Arrived()
        {
            went = -1;
            turned = true;
            if (stage == Stage.Goes && net.Now == goal)
            {
                foreach (Blow b in Blows) b.Passed |= b.Time >= 0 && b.Ended == 0 && b.Why == Pushing.Step;
                return true;
            }

            stage = Stage.None;
            wish = -1;
            coming = null;
            queue.Clear();
            return false;
        }

        /// <summary>Nothing more is told of these years; unless another one is wanted, the tree goes where it was to go.</summary>
        static void Release(bool on = true)
        {
            if (stage == Stage.None) return;
            stage = Stage.None;
            queue.Clear();
            coming = null;
            // (who has asked for yet another year in this same moment gets that one)
            int want = net.Nearest(FrontierState.Year);
            if (on && net.Now != goal && (want == net.Now || want == goal))
            {
                went = goal;
                Set(goal);
            }

            Hush();
            ChainScene.End(Scene.Push);
        }

        /// <summary>Buds shine until the tree has gone on and what they stand for grows in their place.</summary>
        static void Grow(float dt)
        {
            if (Buds.Count == 0) return;
            foreach (Bud b in Buds) b.Time += dt;
            loose = stage != Stage.None ? 0 : loose + dt;
            if (turned ? ChainState.Settled01 > 0.45f : loose > 1.5f) BudsLeft = Mathf.MoveTowards(BudsLeft, 0, dt / 0.9f);
            if (BudsLeft <= 0) Buds.Clear();
        }
    }
}
