using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What happens when something stops: the harm runs up the tree (what needs it cannot be made) and down it (who sold to those is
    /// not paid), day by day and then month by month. Of one kind of thing the gaps add up; between kinds the scarcest decides how
    /// much can still be made, the rule Liebig found in a field of wheat. A buyer lives on its stock first; then it feels the gap,
    /// times how much it needs the thing; and others step in, half of what they can carry within the link's months. What nobody
    /// measured is judged, so every result carries "≈": need and months in the file, and here how much others can carry
    /// (<see cref="Carried"/>), what is built in and no stock at all (<see cref="Lasts"/>), and how soon the unpaid sell to others.
    /// </summary>
    public sealed class ChainShock
    {
        /// <summary>How far a shock is followed, months.</summary>
        public const int Months = 36;

        /// <summary>With less than this left of what it does, one sees that it has been hit.</summary>
        public const float Shows = 0.93f;

        /// <summary>
        /// The first month goes in half days, for power, food and money are gone in days, the others in tenths. What lacks something
        /// stands still within a week, and work comes back by a tenth a month at most: people and machines must be put to it again.
        /// </summary>
        readonly int days, perMonth;

        internal readonly int Steps;

        const float Falls = 4, Rises = 0.1f;

        /// <summary>A gap below this is lived with.</summary>
        const float Feels = 0.03f;

        /// <summary>
        /// Not all have the same stock: from the month the usual one is used up it takes this part of it until all of them lack the thing.
        /// </summary>
        const float Spread = 0.5f;

        /// <summary>
        /// Months for which what is built stands without anything new, and in which the last of the computers one has is worn out: they
        /// were bought over years, so some of them go every month.
        /// </summary>
        const float Built = 120, Worn = 60;

        /// <summary>
        /// Who is no longer paid finds other buyers: half of those it can find within so many months, and never more than this part.
        /// </summary>
        const float Seeks = 24, Finds = 0.5f;

        /// <summary>What one builds with, and what stands once it is built.</summary>
        static readonly HashSet<string> Builds = new HashSet<string>(StringComparer.Ordinal)
        {
            "steel", "cement", "copper", "aluminium", "glass", "timber", "transformers", "gas-turbines", "cooling-and-power-gear"
        };

        static readonly HashSet<string> Stands = new HashSet<string>(StringComparer.Ordinal)
        {
            "data-centres", "grid", "electricity", "telecoms", "water", "ports", "roads", "railways", "sun-and-wind"
        };

        /// <summary>What computers are made of. Who answers questions with them (<see cref="Halls"/> and above) has them for years.</summary>
        static readonly HashSet<string> Computers = new HashSet<string>(StringComparer.Ordinal)
        {
            "nvidia", "amd", "broadcom", "huawei", "intel", "tsmc", "samsung", "sk-hynix", "micron", "cxmt", "memory", "servers", "dell", "foxconn"
        };

        const float Halls = 10;

        /// <summary>
        /// How much of a trade the file counts for the whole world stands in the one land it is most of: when that land stops, the rest
        /// of the world goes on. Rare earths and coating in the file's own words, the others after the US Geological Survey, rounded.
        /// </summary>
        static readonly Dictionary<string, float> Shares = new Dictionary<string, float>(StringComparer.Ordinal)
        {
            ["rare-earths"] = 0.84f, ["gallium"] = 0.98f, ["aluminium"] = 0.6f, ["silicon-metal"] = 0.8f, ["tungsten"] = 0.8f, ["germanium"] = 0.6f, ["sun-and-wind"] = 0.4f, ["photoresist"] = 0.9f,
            ["high-purity-quartz"] = 0.9f, ["tantalum"] = 0.5f
        };

        readonly ChainNet net;
        readonly float[] make, pay, need, most, used, lasts, since, empty, short_, part, fell, told;
        readonly bool[] wears;
        readonly ChainNet.Link[] first;

        /// <summary>What stopped.</summary>
        public readonly List<ChainNet.Node> Stopped = new List<ChainNet.Node>();

        public string Title { get; private set; }

        /// <summary>They stand still because their land does.</summary>
        public bool Land { get; private set; }

        /// <summary>The month from which a node does less than <see cref="Shows"/> of its work (NaN: never).</summary>
        public float[] Hit { get; }

        /// <summary>The input that holds a node back the most, at its worst (null: none).</summary>
        public ChainNet.Link[] Because { get; }

        /// <summary>The least of its work a node keeps, and the least of its income.</summary>
        public float[] LeastMade { get; }

        public float[] LeastPaid { get; }

        /// <summary><paramref name="rough"/>: only to weigh what a stop costs, in fewer steps.</summary>
        public ChainShock(ChainNet net, bool rough = false)
        {
            this.net = net;
            (days, perMonth) = rough ? (12, 2) : (60, 10);
            Steps = days + (Months - 1) * perMonth + 1;
            int n = net.Nodes.Count, l = net.Links.Count;
            make = new float[n * Steps];
            pay = new float[n * Steps];
            part = new float[n];
            fell = new float[n];
            need = new float[l];
            most = new float[l];
            used = new float[l];
            lasts = new float[l];
            wears = new bool[l];
            since = new float[l];
            empty = new float[l];
            short_ = new float[net.Groups];
            first = new ChainNet.Link[net.Groups];
            told = new float[Steps];
            Hit = new float[n];
            Because = new ChainNet.Link[n];
            LeastMade = new float[n];
            LeastPaid = new float[n];
        }

        /// <summary>The month of a step.</summary>
        internal float When(int step) => step <= days ? step / (float)days : 1 + (step - days) / (float)perMonth;

        /// <summary>
        /// Follows what happens when these stop at month 0, for as long as <paramref name="lasts"/> months, by <paramref name="part"/>;
        /// <paramref name="land"/>: they stop because their land does, and of a trade of the whole world only what stands there.
        /// </summary>
        public void Run(string title, IEnumerable<ChainNet.Node> stopped, float lasts = Months, float part = 1, bool land = false)
        {
            Land = land;
            Title = title;
            Stopped.Clear();
            Stopped.AddRange(stopped);
            int n = net.Nodes.Count;
            Array.Clear(this.part, 0, n);
            foreach (ChainNet.Node s in Stopped) this.part[s.Index] = land && Shares.TryGetValue(s.id, out float share) ? part * share : part;
            for (int i = 0; i < n; i++)
            {
                Hit[i] = fell[i] = float.NaN;
                Because[i] = null;
                LeastMade[i] = LeastPaid[i] = 1;
            }

            for (int l = 0; l < used.Length; l++)
            {
                used[l] = 0;
                since[l] = empty[l] = float.NaN;
                ChainNet.Link link = net.Links[l];
                (this.lasts[l], wears[l]) = Lasts(link);
                need[l] = Rivals(link) || Apart(link) && !Stops(link.from) ? 0 : link.need;
                most[l] = Carried(link.From);
            }

            for (int s = 0; s < Steps; s++)
            {
                float t = When(s), dt = t - When(Mathf.Max(0, s - 1));
                int now = s * n, before = Mathf.Max(0, s - 1) * n;
                for (int i = 0; i < n; i++)
                {
                    float can = Can(net.Nodes[i], s, t, dt, before, out ChainNet.Link worst);
                    if (t <= lasts) can = Mathf.Min(can, 1 - this.part[i]);
                    if (s > 0) can = can < make[before + i] ? Mathf.Max(can, make[before + i] - Falls * dt) : Mathf.Min(can, make[before + i] + Rises * dt);
                    make[now + i] = can;
                    if (can < Shows)
                    {
                        if (float.IsNaN(Hit[i])) Hit[i] = t;
                        if (float.IsNaN(fell[i])) fell[i] = t;
                    }

                    if (can >= LeastMade[i]) continue;
                    LeastMade[i] = can;
                    Because[i] = worst;
                }

                for (int i = 0; i < n; i++)
                {
                    pay[now + i] = Pays(net.Nodes[i], t, now);
                    LeastPaid[i] = Mathf.Min(LeastPaid[i], pay[now + i]);
                }
            }

            Tell(null);
        }

        /// <summary>How much a node can still make: as much as the scarcest of what it needs allows.</summary>
        float Can(ChainNet.Node of, int step, float t, float dt, int before, out ChainNet.Link worst)
        {
            float can = 1;
            worst = null;
            for (int more = 0; more < 2; more++)
            {
                foreach (ChainNet.Link l in more > 0 ? of.Daily : of.Needs)
                {
                    short_[l.group] = 0;
                    first[l.group] = null;
                }
            }

            int known = of.Needs.Count, all = known + of.Daily.Count;
            for (int k = 0; k < all; k++)
            {
                ChainNet.Link l = k < known ? of.Needs[k] : of.Daily[k - known];
                // at the first step nobody has fallen yet but what stopped
                float gap = step > 0 ? 1 - make[before + l.from] : part[l.from];
                int i = l.Index;
                if (gap < Feels || need[i] <= 0) continue;
                if (float.IsNaN(since[i])) since[i] = t;
                used[i] += gap * dt;
                float whole = lasts[i], felt = whole <= 0 ? 1 : wears[i] ? used[i] / whole : (used[i] / whole - 1) / Spread;
                if (used[i] >= whole && float.IsNaN(empty[i])) empty[i] = t;
                if (felt <= 0) continue;
                float carried = most[i] * (1 - Mathf.Pow(0.5f, (t - since[i]) / Mathf.Max(0.5f, l.months)));
                float missing = need[i] * gap * Mathf.Min(1, felt) * (1 - carried);
                short_[l.group] += missing;
                if (first[l.group] == null || missing > 0.5f * short_[l.group]) first[l.group] = l;
                if (1 - short_[l.group] >= can) continue;
                can = Mathf.Max(0, 1 - short_[l.group]);
                worst = first[l.group];
            }

            return can;
        }

        /// <summary>What a node earns: as much as it can still make, and as much as those who buy it can still use, until it finds others.</summary>
        float Pays(ChainNet.Node of, float t, int now)
        {
            float lost = 0, known = 0;
            foreach (ChainNet.Link l in of.Feeds)
            {
                float share = l.ofSeller > 0 ? l.ofSeller : 0, gone = 1 - make[now + l.to];
                known += share;
                if (gone <= 0) continue;
                lost += share * gone * (float.IsNaN(fell[l.to]) ? 1 : 1 - Finds * (1 - Mathf.Pow(0.5f, (t - fell[l.to]) / Seeks)));
            }

            return Mathf.Min(make[now + of.Index], 1 - (known > 1 ? lost / known : lost));
        }

        /// <summary>
        /// How long a buyer can go on with what it has, months, and whether that wears out bit by bit. Steel in a hall is no stock that
        /// is used up: what is built stands for decades, and computers run for years.
        /// </summary>
        internal static (float months, bool wears) Lasts(ChainNet.Link l)
        {
            if (Computers.Contains(l.From.id) && l.To.level >= Halls) return (Worn, true);
            return (Builds.Contains(l.From.id) && Stands.Contains(l.To.id) ? Mathf.Max(Built, l.stock) : Mathf.Max(0, l.stock), false);
        }

        /// <summary>
        /// How much of what is missing others can ever make up for in these years: nearly all where a new plant or a rival is enough, a
        /// fifth where the whole world would have to be built anew, as with electricity: by the billions a year that go through it.
        /// </summary>
        internal static float Carried(ChainNet.Node of) =>
            of.kind == "company" || ChainState.Passage(of) ? 1 : Mathf.Lerp(0.9f, 0.2f, Mathf.Log10(Mathf.Max(1, of.usd > 0 ? (float)of.usd : 1000)) / 3.5f);

        /// <summary>
        /// Who sells one thing to these and builds another for the rest: Foxconn puts Apple's phones together on lines of their own, and
        /// chips that are missing in its servers are not missing there. What both need stands at both in the file.
        /// </summary>
        static bool Apart(ChainNet.Link l) => l.From.id == "foxconn" && l.To.id == "apple";

        /// <summary>Both rent out computers in halls of their own: they compete, and neither stands on the other.</summary>
        static bool Rivals(ChainNet.Link l) => l.From.level >= Halls && Hall(l.From) && Hall(l.To);

        static bool Hall(ChainNet.Node n)
        {
            foreach (ChainNet.Link l in n.Needs)
            {
                if (l.From.id == "data-centres" && l.need >= 0.9f) return true;
            }

            return false;
        }

        public bool Stops(int node) => part[node] > 0;

        /// <summary>The month in which a buyer has used up what it had of this (NaN: never).</summary>
        internal float Empty(ChainNet.Link l) => empty[l.Index];

        /// <summary>Which part of it has stopped, 0 to 1.</summary>
        public float Part(int node) => part[node];

        /// <summary>The least that is left of it in any month: of what it can make and of what it is paid.</summary>
        public float Least(int node) => Mathf.Min(LeastMade[node], LeastPaid[node]);

        // ---- two clocks: the calendar, and that by which it is told

        /// <summary>
        /// The months are told slowly where much is lost and fast where nothing happens: a week without power takes as long to
        /// see as a year without a new machine. <paramref name="seconds"/>: how long each step of the calendar takes.
        /// Whoever draws asks by the months told (<see cref="Made"/>), and leaves fall evenly; words ask by the calendar (<see cref="MadeAfter"/>).
        /// </summary>
        internal void Tell(float[] seconds)
        {
            float sum = 0;
            told[0] = 0;
            for (int s = 1; s < Steps; s++) told[s] = sum += Mathf.Max(1e-5f, seconds != null ? seconds[s] : When(s) - When(s - 1));
            for (int s = 1; s < Steps; s++) told[s] *= Months / sum;
            Lasting = sum;
        }

        /// <summary>Seconds in which it is told, without the first look at it.</summary>
        internal float Lasting { get; private set; }

        /// <summary>The months of the calendar that have gone by when so many of <see cref="Months"/> are told.</summary>
        public float Since(float month)
        {
            month = Mathf.Clamp(month, 0, Months);
            int a = 0, b = Steps - 1;
            while (b - a > 1)
            {
                int mid = (a + b) / 2;
                if (told[mid] <= month) a = mid;
                else b = mid;
            }

            return Mathf.Lerp(When(a), When(b), Mathf.InverseLerp(told[a], told[b], month));
        }

        /// <summary>How far it is told when so many months of the calendar have gone by.</summary>
        public float Told(float since)
        {
            (int a, int b, float t) = Step(since);
            return Mathf.Lerp(told[a], told[b], t);
        }

        (int a, int b, float t) Step(float since)
        {
            since = Mathf.Clamp(since, 0, Months);
            float s = since <= 1 ? since * days : days + (since - 1) * perMonth;
            int a = Mathf.Min((int)s, Steps - 1);
            return (a, Mathf.Min(a + 1, Steps - 1), s - a);
        }

        float After(float[] of, int node, float since)
        {
            (int a, int b, float t) = Step(since);
            int n = net.Nodes.Count;
            return Mathf.Lerp(of[a * n + node], of[b * n + node], t);
        }

        /// <summary>How much of its work a node can still do so many months of the calendar after the shock, 0 to 1.</summary>
        public float MadeAfter(int node, float since) => After(make, node, since);

        /// <summary>How much of a node is left then, of its work or of its income, whichever is less.</summary>
        public float LeftAfter(int node, float since) => Mathf.Min(After(make, node, since), After(pay, node, since));

        /// <summary>The leaves of the whole tree that are down then: of what stays with everyone in a year, the billions that no longer come.</summary>
        public double LostAfter(float since)
        {
            double sum = 0;
            foreach (ChainNet.Node n in net.Nodes) sum += n.Here ? ChainTreeLaw.Leaves(n) * (1 - LeftAfter(n.Index, since)) : 0;
            return sum;
        }

        // ---- by the months told

        /// <summary>How much of its work a node can still do in a month of the telling, 0 to 1.</summary>
        public float Made(int node, float month) => After(make, node, Since(month));

        /// <summary>How much of its income still comes, 0 to 1.</summary>
        public float Paid(int node, float month) => After(pay, node, Since(month));

        /// <summary>How much of a node is left, the smaller of the two: so many of its leaves still hang.</summary>
        public float Left(int node, float month) => LeftAfter(node, Since(month));

        /// <summary>
        /// How far a limb has run dry, from the thing that no longer delivers (0) up to the one that lives on its stock (1: the stock is
        /// gone).
        /// </summary>
        public float Dry(int link, float month)
        {
            float from = since[link];
            month = Since(month);
            if (float.IsNaN(from) || month < from) return 0;
            if (lasts[link] <= 0 || month >= empty[link]) return 1;
            return float.IsNaN(empty[link]) ? used[link] / lasts[link] * (month - from) / Mathf.Max(0.5f, Months - from) : (month - from) / (empty[link] - from);
        }

        /// <summary>All leaves of the tree in the year shown.</summary>
        public double All()
        {
            double sum = 0;
            foreach (ChainNet.Node n in net.Nodes) sum += n.Here ? ChainTreeLaw.Leaves(n) : 0;
            return sum;
        }
    }
}
