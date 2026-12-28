using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What has stopped, how many months ago, and how much of everything still runs. A stop takes hold of everything softly, and
    /// when it lets go the sap comes back from below. Whoever draws a thing or a limb reads <see cref="Made"/>, <see cref="Paid"/>
    /// and <see cref="Cut"/> and needs to know no more. The same month always gives the same numbers.
    /// </summary>
    public static partial class ChainState
    {
        /// <summary>
        /// How bright a thing is while something has stopped: what is told of, what only carries that down to the ground, and all else as long
        /// as it stands. That keeps its light and loses it only with its leaves, down to so much when none is left.
        /// </summary>
        const float Full = 1, Carries = 0.8f, Still = 0.86f, Bare = 0.5f;

        /// <summary>How many of the limbs that stand, the largest, keep their sap; and how many steps further than what is told of they seem to be.</summary>
        const int Live = 40, Behind = 4;

        /// <summary>
        /// Seconds until a stop takes hold, for the tree must first have gathered round it; in which it takes hold; and in which
        /// everything comes back, each thing in its own part of that time, the lowest first.
        /// </summary>
        const float Gathers = 1.3f, Takes = 0.8f, Returns = 2.6f, Each = 0.45f;

        /// <summary>Where a state's hand does it one first sees the ring stand open, so many seconds, and then shut in so many: only then is the limb cut.</summary>
        const float Stood = 0.7f, Shutting = 0.7f;

        /// <summary>For so many seconds one looks at what has stopped before the months begin to run.</summary>
        const float Rest = 1.1f;

        /// <summary>The shock that runs, or null, and the month it has reached.</summary>
        public static ChainShock Shock { get; private set; }

        /// <summary>What is told of it: who is named, what grows round it, and one sentence for each rest. Null: nothing has stopped.</summary>
        internal static ChainStory Story { get; private set; }

        /// <summary>
        /// How far it is told, 0 to <see cref="ChainShock.Months"/>: this runs evenly while it plays, and whoever draws asks the shock by it.
        /// The calendar does not (<see cref="ChainShock.Tell"/>): days in which much falls take as long as years in which nothing does.
        /// </summary>
        public static float Month { get; set; }

        /// <summary>The months of the calendar that have gone by since it stopped.</summary>
        public static float Months
        {
            get => Shock == null ? 0 : Shock.Since(Month);
            set => Month = Shock == null ? 0 : Shock.Told(value);
        }

        /// <summary>The month runs on by itself.</summary>
        public static bool Running { get; set; }

        /// <summary>It runs again, and the sap is on its way back.</summary>
        public static bool Returning { get; private set; }

        /// <summary>Raised when something stops, and when everything has come back.</summary>
        public static event Action ShockChanged;

        /// <summary>A stop and how far it holds, 0 to 1. There are two, so that one can let go while the next takes hold.</summary>
        sealed class Hold
        {
            public ChainShock Of;
            public float On, Month, Waits;
            public bool Going;
        }

        static Hold now, before;
        static Action again;
        static float resting;

        // how high each thing stands, 0 to 1
        static float[] high = Array.Empty<float>();

        static void ResetStop()
        {
            Shock = null;
            Story = null;
            ShockChanged = null;
            again = null;
            Month = resting = 0;
            Running = Returning = false;
            now = Net != null ? new Hold { Of = new ChainShock(Net), Going = true } : null;
            before = Net != null ? new Hold { Of = new ChainShock(Net), Going = true } : null;
            high = new float[Net?.Nodes.Count ?? 0];
        }

        /// <summary>What if these stop, as far as they were there in the year shown? Follows it from month 0.</summary>
        public static void Stop(string title, IEnumerable<ChainNet.Node> nodes, float lasts = ChainShock.Months, float part = 1, bool land = false)
        {
            List<ChainNet.Node> there = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in nodes)
            {
                if (n.Here) there.Add(n);
            }

            if (there.Count == 0) return;
            again = () => Stop(title, there, lasts, part, land);
            float top = Mathf.Max(1.5f, Net.TopNow);
            for (int i = 0; i < high.Length; i++) high[i] = Mathf.Clamp01((Net.Nodes[i].level - 1) / (top - 1));
            now.Month = Month;
            now.Going = true;
            (now, before) = (before, now);
            now.On = 0;
            now.Waits = Gathers;
            now.Going = false;
            now.Of.Run(title, there, lasts, part, land);
            Shock = now.Of;
            Month = 0;
            Running = true;
            Returning = false;
            Story = new ChainStory(Net, Shock, ChainForm.Now.Stair, ChainRoot.Upright);
            if (Net.Today && (Story.Through != null || Story.Middle.Exists(n => ChainHands.Now != null && ChainHands.Now.Closes(Shock, n)))) now.Waits += Stood + Shutting;
            resting = now.Waits + Takes + Rest;
            LightStop();
            ShockChanged?.Invoke();
        }

        public static void Stop(ChainNet.Node node) => Stop(node.Said, new[] { node });

        /// <summary>All that is made in one land stops. It is told of by the name a land has in a sentence, not by that of the map: "America".</summary>
        public static void Stop(int zone, string name)
        {
            List<ChainNet.Node> of = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in Net.Nodes)
            {
                if (Made(n, zone)) of.Add(n);
            }

            Stop(ChainWords.Country(zone), of, ChainShock.Months, 1, true);
        }

        /// <summary>It is there and at home in that land, and work of a kind that can stop.</summary>
        static bool Made(ChainNet.Node n, int zone) => n.Here && n.Zone == zone && n.kind != "state" && n.kind != "person" && n.kind != "class";

        /// <summary>The tree shows something of that land, so that one may ask what stops with it.</summary>
        public static bool Shows(int zone)
        {
            for (int i = 0; zone >= 0 && i < Net.Nodes.Count; i++)
            {
                if (Made(Net.Nodes[i], zone)) return true;
            }

            return false;
        }

        /// <summary>
        /// What the tree grows round: what has stopped, as much of it as is told of, or what passes a way that is closed; or else what is
        /// picked. It stands in the middle, all that is lit with it over and under it.
        /// </summary>
        internal static IReadOnlyList<ChainNet.Node> Middle
        {
            get
            {
                middle.Clear();
                if (Story != null) middle.AddRange(Story.Middle);
                else if (Main != null) middle.Add(Main);
                return middle;
            }
        }

        static readonly List<ChainNet.Node> middle = new List<ChainNet.Node>();

        /// <summary>
        /// Lights the part of the tree on which the stop is told: what has stopped, who falls with it and by which limbs the harm came.
        /// Again after something else was picked and let go.
        /// </summary>
        internal static void LightStop()
        {
            if (Story == null) return;
            Dark();
            Main = Story.Main;
            foreach (ChainNet.Node n in Story.Middle) Cause[n.Index] = Effect[n.Index] = Full;
            foreach ((ChainNet.Node n, int away) in Story.Round)
            {
                (away < 0 ? Cause : Effect)[n.Index] = away < 0 && !Story.Named.Contains(n) ? Carries : Full;
                Away[n.Index] = Math.Abs(away);
            }

            foreach (ChainNet.Link l in Story.Ways)
            {
                chain.Add(l);
                LinkLit[l.Index] = Cause[l.from] == Carries ? Carries : Full;
            }

            // around it the sap runs on in what stands, as softly as if it were some steps away
            standing.Clear();
            foreach (ChainNet.Link l in Net.Links)
            {
                if (l.Moment == Net.Now && LinkLit[l.Index] <= 0 && ChainTree.Whole != null && ChainTree.Whole.Shows[l.Index]) standing.Add(l);
            }

            standing.Sort((a, b) => a.Size != b.Size ? b.Size.CompareTo(a.Size) : a.Index.CompareTo(b.Index));
            for (int i = 0; i < standing.Count && i < Live; i++)
            {
                ChainNet.Link l = standing[i];
                LinkLit[l.Index] = Still;
                if (Cause[l.from] <= 0 && Effect[l.from] <= 0) Away[l.from] = Behind;
                if (Cause[l.to] <= 0 && Effect[l.to] <= 0) Away[l.to] = Behind;
            }
        }

        static readonly List<ChainNet.Link> standing = new List<ChainNet.Link>();

        /// <summary>From the start again, also while everything is still on its way back, or on from where it was held, and that at once.</summary>
        internal static void PlayStop()
        {
            if (Shock == null) return;
            if (Returning)
            {
                again?.Invoke();
                return;
            }

            bool over = Months >= Story.Ends - 0.01f;
            if (over) Month = 0;
            resting = over ? Rest : now.On < 1 ? Mathf.Max(0, now.Waits) + Takes : 0;
            Running = true;
        }

        /// <summary>It runs again: the sap comes back from below, then everything takes its old place (<see cref="EndShock"/>).</summary>
        public static void LetGo()
        {
            if (Shock == null || Returning) return;
            Running = false;
            Returning = now.Going = true;
        }

        /// <summary>The end of it, at once.</summary>
        public static void EndShock()
        {
            if (Shock == null) return;
            now.Month = Month;
            now.Going = true;
            Shock = null;
            Story = null;
            Running = Returning = false;
            Month = 0;
            if (Main != Picked)
            {
                ChainNet.Node picked = Picked;
                int land = Land;
                Dark();
                Picked = null;
                Land = -1;
                if (picked != null) Pick(picked);
                else if (land >= 0) PickLand(land);
            }

            ShockChanged?.Invoke();
        }

        /// <summary>How much of its work a node still does (1 while nothing stops), and of its income.</summary>
        public static float Made(int node) => Mathf.Min(Held(now, node, true), Held(before, node, true));

        public static float Paid(int node) => Mathf.Min(Held(now, node, false), Held(before, node, false));

        /// <summary>The smaller of the two: how much of it still runs, and how many of its leaves still hang.</summary>
        public static float Left(int node) => Mathf.Min(Made(node), Paid(node));

        /// <summary>How far a node is cut out of the tree, 0 to 1: it has stopped, and the limbs that led to it end before it. A way is closed and not cut.</summary>
        public static float Cut(int node) => Passage(Net.Nodes[node]) ? 0 : Shut(node);

        /// <summary>A way that things pass, no thing itself: a strait, a canal. The land under a farm, a place too in the file of past years, is none.</summary>
        internal static bool Passage(ChainNet.Node n) => n.kind == "place" && n.id != "farmland";

        /// <summary>How far it has stopped, 0 to 1.</summary>
        static float Shut(int node) => Mathf.Max(CutBy(now, node), CutBy(before, node));

        /// <summary>How far whoever closed it has shut the ring round its neck: that comes first, and with it everything opens again.</summary>
        internal static float Rings(int node) => now != null && !now.Going && now.Of.Stops(node) ? Mathf.SmoothStep(0, 1, 1 - now.Waits / Shutting) : Shut(node);

        /// <summary>How far a limb has run dry, from the end that no longer delivers (0) up to who lives on its stock (1).</summary>
        public static float Dry(ChainNet.Link link) => Mathf.Max(DryBy(now, link), DryBy(before, link));

        /// <summary>
        /// How much still runs in a limb at a place of its way, 0 at who pays, 1 at who is paid: as much as who pays still has; and where
        /// who delivers has stopped it runs dry from there upward, as the stock is used up. The same as ChainRuns in WhyChain.hlsl.
        /// </summary>
        public static float Runs(ChainNet.Link link, float t) =>
            Left(link.to) * Mathf.Lerp(1, Made(link.from), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.07f, Dry(link) * 1.07f - (1 - t))));

        static float DryBy(Hold h, ChainNet.Link l) => h == null || h.On <= 0 || l.Moment != Net.Now ? 0 : h.Of.Dry(l.Index, Shock == h.Of ? Month : h.Month) * Grips(h, l.from);

        static float CutBy(Hold h, int node) => h == null || h.On <= 0 || !h.Of.Stops(node) ? 0 : Grips(h, node);

        static float Held(Hold h, int node, bool made)
        {
            if (h == null || h.On <= 0) return 1;
            float month = Shock == h.Of ? Month : h.Month, left = made ? h.Of.Made(node, month) : h.Of.Paid(node, month);
            return left >= 1 ? 1 : Mathf.Lerp(1, left, Grips(h, node));
        }

        /// <summary>How far a stop holds one thing: it takes hold of all at once, and lets go of the lowest first.</summary>
        static float Grips(Hold h, int node) => Mathf.SmoothStep(0, 1, h.Going ? 1 - Mathf.Clamp01((1 - h.On - (1 - Each) * high[node]) / Each) : h.On);

        /// <summary>How far a stop holds everything, 0 to 1: it comes and goes softly.</summary>
        internal static float Grip => now == null ? 0 : Mathf.SmoothStep(0, 1, Mathf.Max(now.On, before.On));

        /// <summary>The leaves that are down in the month shown, and what part of all that hung there is.</summary>
        internal static double Fallen
        {
            get
            {
                double sum = 0;
                for (int i = 0; now != null && i < high.Length; i++) sum += Net.Nodes[i].Here ? ChainTreeLaw.Leaves(Net.Nodes[i]) * (1 - Left(i)) : 0;
                return sum;
            }
        }

        /// <summary>
        /// How bright a thing is while something has stopped; <paramref name="lit"/>: how much it belongs to what is told. What it loses one
        /// sees in its leaves: those that still hang keep their light.
        /// </summary>
        static float Struck(int node, float lit) => lit > 0 ? lit : Mathf.Lerp(Bare, Still, Left(node));

        /// <summary>The same for a limb: what still runs in it.</summary>
        static float Stands(ChainNet.Link l) => Still * Mathf.Min(Left(l.to), Made(l.from));

        static void TickStop(float dt)
        {
            if (now == null) return;
            ChainOffer.Weigh();
            if (now.Waits > 0) now.Waits -= dt;
            else now.On = Mathf.MoveTowards(now.On, now.Going ? 0 : 1, dt / (now.Going ? Returns : Takes));
            before.On = Mathf.MoveTowards(before.On, 0, dt / Returns);
            if (Shock == null) return;
            if (Returning)
            {
                if (now.On <= 0) EndShock();
                return;
            }

            if (!Running) return;
            if (resting > 0)
            {
                resting -= dt;
                return;
            }

            Month = Mathf.Min(Month + dt * ChainShock.Months / Mathf.Max(1, Shock.Lasting), ChainShock.Months);
            if (Months >= Story.Ends - 0.001f) Running = false;
        }
    }

    /// <summary>
    /// What one may try under "What if it stops?": by rule from the numbers, the one whose stop costs most of each kind that could
    /// really stop: a land that another can cut off, a strait, what nobody can keep a stock of, a maker nobody can go round, and a thing the whole
    /// world makes. For the years before today stocks and gates are not known: then the three that cost most, and the maker.
    /// </summary>
    internal sealed class ChainOffer
    {
        /// <summary>As much of what a trade makes must be used the moment it is made for nobody to have a stock of it.</summary>
        const float AtOnce = 0.6f;

        public string Name;
        public List<ChainNet.Node> Nodes;
        public int Zone = -1;

        /// <summary>What shines while one points at it: itself, or of a way, which has no crown, what passes there.</summary>
        List<ChainNet.Node> shines;

        /// <summary>The one the pointer is on: its crowns light up.</summary>
        public static ChainOffer Pointed;

        static readonly List<ChainOffer> all = new List<ChainOffer>();
        static ChainNet of;
        static int moment = -1;

        // what the stop of a thing costs, by the rule as it is now; those of each kind that could cost most are weighed, one in a frame
        static readonly Dictionary<int, float> costs = new Dictionary<int, float>();
        static readonly List<ChainNet.Node> asked = new List<ChainNet.Node>();
        static ChainNet weighed;
        static int weighedFor = -1;
        static ChainShock scale;

        /// <summary>The most that is lost in any month when it stops, as a part of all that hangs on the tree.</summary>
        internal static float Loss(ChainNet.Node n) => costs.TryGetValue(n.Index, out float cost) ? cost : n.loss;

        /// <summary>Weighs one more of those that may be offered. The file's own number is older than the rule and counts steel in a hall as fuel.</summary>
        internal static void Weigh()
        {
            const int Each = 7;
            ChainNet net = ChainState.Net;
            if (net == null) return;
            if (weighed != net || weighedFor != net.Now)
            {
                if (weighed != net) scale = new ChainShock(net, true);
                (weighed, weighedFor) = (net, net.Now);
                costs.Clear();
                asked.Clear();
                Dictionary<string, List<ChainNet.Node>> kinds = new Dictionary<string, List<ChainNet.Node>>(StringComparer.Ordinal);
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (!n.Here || n.loss <= 0 || n.kind == "state" || n.kind == "person" || n.kind == "class") continue;
                    string kind = ChainState.Passage(n) || n.kind == "company" ? n.kind : NoStock(n) ? "network" : "thing";
                    if (!kinds.TryGetValue(kind, out List<ChainNet.Node> some)) kinds.Add(kind, some = new List<ChainNet.Node>());
                    some.Add(n);
                }

                foreach (List<ChainNet.Node> some in kinds.Values)
                {
                    some.Sort((a, b) => b.loss.CompareTo(a.loss));
                    asked.AddRange(some.GetRange(0, Mathf.Min(Each, some.Count)));
                }
            }

            if (asked.Count == 0) return;
            ChainNet.Node one = asked[^1];
            asked.RemoveAt(asked.Count - 1);
            scale.Run(one.name, new[] { one });
            double most = 0;
            for (float m = 0; m <= ChainShock.Months; m = m < 3 ? m + 1 : m + 3) most = Math.Max(most, scale.LostAfter(m));
            costs[one.Index] = (float)(most / Math.Max(1, scale.All()));
            if (asked.Count == 0) moment = -1;
        }

        /// <summary>The offers of the year shown.</summary>
        public static IReadOnlyList<ChainOffer> All
        {
            get
            {
                ChainNet net = ChainState.Net;
                if (net == null || of == net && moment == net.Now) return all;
                of = net;
                moment = net.Now;
                Pointed = null;
                all.Clear();
                Make(net);
                return all;
            }
        }

        public bool Lights(ChainNet.Node n) => (shines ?? Nodes).Contains(n);

        /// <summary>What has its name on the tree while one points at it, what matters most first.</summary>
        public IEnumerable<ChainNet.Node> Names()
        {
            foreach (ChainNet.Node n in Nodes) yield return n;
            for (int i = 0; shines != null && i < shines.Count; i++) yield return shines[i];
        }

        public void Run()
        {
            Pointed = null;
            if (Zone >= 0) ChainState.Stop(Zone, Name);
            else ChainState.Stop(Nodes[0]);
        }

        static void Make(ChainNet net)
        {
            ChainNet.Node strait = null, network = null, maker = null, thing = null;
            List<ChainNet.Node> most = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here || n.loss <= 0 || n.kind == "state" || n.kind == "person" || n.kind == "class") continue;
                if (ChainState.Passage(n) && net.Today) strait = More(strait, n);
                else if (n.kind == "company") maker = maker == null || Alone(n) > Alone(maker) ? n : maker;
                else if (net.Today && NoStock(n)) network = More(network, n);
                else thing = thing == null || Weighs(n) > Weighs(thing) ? n : thing;
                if (n.kind != "company") most.Add(n);
            }

            if (net.Today)
            {
                Land(net);
                Add(strait);
                Add(network);
                Add(maker);
                Add(thing);
                return;
            }

            most.Sort((a, b) => Loss(b).CompareTo(Loss(a)));
            for (int i = 0; i < 3 && i < most.Count; i++) Add(most[i]);
            Add(maker);
        }

        static ChainNet.Node More(ChainNet.Node a, ChainNet.Node b) => a == null || Loss(b) > Loss(a) ? b : a;

        /// <summary>Of the makers the one that costs most and that those who buy from it can least go round.</summary>
        static float Alone(ChainNet.Node n) => n.gate * Loss(n);

        /// <summary>Of two things that cost nearly the same the one that somebody can stop, for his hand lies on it.</summary>
        static float Weighs(ChainNet.Node n) => (ChainHands.Now?.Of(n.Index) != null ? 1.1f : 1) * Loss(n);

        /// <summary>A land another can close off: a gate says so. Of several, the one whose work the others would miss most.</summary>
        static void Land(ChainNet net)
        {
            FrontierLand land = FrontierRoot.Land;
            int best = -1;
            float cost = 0;
            foreach (ChainNet.Gate g in net.Gates)
            {
                int zone = g.kind == "strait" && land != null && g.to != "all" ? land.ZoneOf(g.to) : -1;
                if (zone < 0 || zone == best) continue;
                float sum = 0;
                foreach (ChainNet.Node n in net.Nodes) sum += n.Here && n.Zone == zone ? Loss(n) : 0;
                if (sum <= cost) continue;
                cost = sum;
                best = zone;
            }

            if (best < 0) return;
            ChainOffer o = new ChainOffer { Name = land.Zones[best].name, Zone = best, Nodes = new List<ChainNet.Node>() };
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && n.Zone == best && n.usd > 0) o.Nodes.Add(n);
            }

            o.Nodes.Sort((a, b) => b.usd.CompareTo(a.usd));
            all.Add(o);
        }

        static void Add(ChainNet.Node n)
        {
            if (n == null) return;
            ChainOffer o = new ChainOffer { Name = ChainWords.Titled(ChainWords.Call(n)), Nodes = new List<ChainNet.Node> { n } };
            all.Add(o);
            if (!ChainState.Passage(n)) return;
            o.shines = new List<ChainNet.Node>();
            foreach (ChainNet.Link l in n.Feeds)
            {
                if (l.Moment == ChainState.Net.Now && l.To.Here && !o.shines.Contains(l.To)) o.shines.Add(l.To);
            }

            o.shines.Sort((a, b) => b.usd.CompareTo(a.usd));
        }

        static bool NoStock(ChainNet.Node n)
        {
            float need = 0, now = 0;
            foreach (ChainNet.Link l in n.Feeds)
            {
                need += l.need;
                if (l.stock < 0.1f) now += l.need;
            }

            return need > 0 && now > AtOnce * need;
        }
    }
}
