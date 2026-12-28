using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The present by cause: who needs what from whom, what it costs, who else could make it, who holds the gates, who owns and
    /// who steers (Tools/frontier/build_chain.py, every number with its source). Goods go from a link's <see cref="Link.From"/> to
    /// its <see cref="Link.To"/>; the money for them goes the other way. Read once on a worker thread.
    ///
    /// It knows several years (<see cref="Moments"/>): today for the whole world, and before it six years of the United States by the
    /// same rule. A trade that lives through them is one <see cref="Node"/>: <see cref="Turn"/> gives every node the facts of a year,
    /// and those that were not there then are not <see cref="Node.Here"/>. Main thread after loading.
    /// </summary>
    public sealed class ChainNet
    {
        public const string SharedKey = "frontier.chain", Path = "Data/frontier/chain", PastPath = "Data/frontier/chain-past";

        /// <summary>A company, an industry, a good, a state, a fund, a person, a class of owners.</summary>
        public sealed class Node
        {
            public string id, name, kind, does, why, period, basis, source, inside;

            /// <summary>The land it is at home in; "world": the research says that it is made in many; "": nobody noted a land.</summary>
            public string zone;

            /// <summary>Its chain and its step in it (indexes into <see cref="Chains"/> and <see cref="Steps"/>), -1: none.</summary>
            public int chain = -1, step = -1;

            /// <summary>
            /// How high it stands: how many steps of work lie beneath it, one on the other, each of which the next cannot do without.
            /// What comes out of the earth is at 1. All who do the same kind of work stand level.
            /// </summary>
            public float level;

            /// <summary>The way down from it, step by step: at each the one it could least do without (indexes into <see cref="Nodes"/>).</summary>
            public int[] under = Array.Empty<int>();

            /// <summary>What it works on, adding up to 1: matter, living things, knowledge.</summary>
            public float[] works = { 0, 0, 1 };

            /// <summary>Billions of dollars a year: through it, kept as profit, and kept beyond what an ordinary business keeps; and what it is worth.</summary>
            public double usd, kept, gold, value;

            /// <summary>Of <see cref="usd"/> what stays with it, as pay, profit and the wear of its machines, instead of going on to suppliers (-1: not known).</summary>
            public double stays = -1;

            /// <summary>Of what stays with it, the part that is counted at the things inside it, which have places of their own (grain on the farms).</summary>
            public double apart;

            /// <summary>Where <see cref="stays"/> comes from: "measured", "derived", "estimate", "judged" or "assumed"; null where nobody looked it up.</summary>
            public string staysBasis;

            /// <summary>How many people work in it, and what one is paid in the middle, dollars a year (0: not known).</summary>
            public double people, pay;

            public float growth;

            /// <summary>How hard it is to go round, 0 to 1: the need others have of it, and how long it would take to find another.</summary>
            public float gate;

            /// <summary>Its rank by money within its step, 0 first.</summary>
            public int rank;

            /// <summary>If it stops: the part of everything all others make that is missing in the worst month of the next three years (the rule of <see cref="ChainShock"/>).</summary>
            public float loss;

            /// <summary>Billions a year that come straight from people, states and firms outside the chain, not from another node.</summary>
            public double fromAll;

            /// <summary>What it is one of several of ("memory", "clouds"): who makes the same kind can step in for each other. Its own id where it stands alone.</summary>
            public string kindOf;

            [JsonIgnore] public int Index;
            [JsonIgnore] public int Zone = -1;
            [JsonIgnore] public int Inside = -1;

            /// <summary>It exists in the year shown. All above is of that year; of one that is not here, of the nearest year it was in.</summary>
            [JsonIgnore] public bool Here;

            /// <summary>
            /// What its size is drawn from: <see cref="usd"/> as a part of all that was made in that year, in billions of today. So a
            /// railway of 1900 that took in one dollar in twelve is as large as one that would do so today.
            /// </summary>
            [JsonIgnore] public double Size;

            /// <summary>Links that bring what it needs (it is their <see cref="Link.To"/>), most needed first.</summary>
            [JsonIgnore] public List<Link> Needs { get; internal set; } = new List<Link>();

            /// <summary>What it needs as nearly every trade does: power, water, a phone line, a bank (<see cref="Link.Daily"/>).</summary>
            [JsonIgnore] public List<Link> Daily { get; internal set; } = new List<Link>();

            /// <summary>Links that carry what it makes (it is their <see cref="Link.From"/>), the largest first.</summary>
            [JsonIgnore] public List<Link> Feeds { get; internal set; } = new List<Link>();

            /// <summary>The nodes that are part of it, when it stands for a whole industry.</summary>
            [JsonIgnore] public readonly List<Node> Parts = new List<Node>();

            /// <summary>Its colour as one light: the tier most of its work is in. A body may show all three, as grains: <see cref="works"/>.</summary>
            [JsonIgnore] public Color Tint;

            /// <summary>
            /// Its name as people say it: a firm by the name everyone uses ("Alphabet (Google)" is Google), a trade without its aside.
            /// </summary>
            public string Said
            {
                get
                {
                    if (said == null) Say();
                    return said;
                }
            }

            /// <summary>The same at a glance: the rest of a trade goes by the name of the trade, a long list by its first word.</summary>
            public string Brief
            {
                get
                {
                    if (said == null) Say();
                    return brief;
                }
            }

            /// <summary>"Builders need", but "TSMC needs".</summary>
            public bool Many => kind != "company" && Brief.EndsWith("s", StringComparison.Ordinal) && !Brief.EndsWith("ss", StringComparison.Ordinal) && !Brief.EndsWith("gas", StringComparison.Ordinal);

            string said, brief;

            /// <summary>The trees of several years ask at the same time, each on its own thread: all is worked out aside, and shows at once.</summary>
            void Say()
            {
                string whole = name ?? id;
                int open = whole.IndexOf(" (", StringComparison.Ordinal);
                if (open > 0 && whole.EndsWith(")", StringComparison.Ordinal))
                {
                    string aside = whole.Substring(open + 2, whole.Length - open - 3);
                    whole = kind == "company" && aside.Length > 0 && aside.IndexOf(' ') < 0 && char.IsUpper(aside[0]) ? aside : whole.Substring(0, open);
                }

                string part = whole;
                if (kind == "company" && part.EndsWith(" Electronics", StringComparison.Ordinal)) part = part.Substring(0, part.Length - 12);
                if (part.StartsWith("Other ", StringComparison.Ordinal) && part.Length > 7) part = char.ToUpperInvariant(part[6]) + part.Substring(7);
                if (part.Length > 14)
                {
                    int cut = part.IndexOf(','), and = part.IndexOf(" and ", StringComparison.Ordinal);
                    if (cut < 0 || and >= 0 && and < cut) cut = and;
                    // "Food and drink makers" are food makers, but "Seeds and crop sprays" are seeds, and "Steel and other metals" steel
                    int last = part.LastIndexOf(' ');
                    bool shared = cut > 0 && cut == and && part.IndexOf(' ') == cut && last > and + 4 && part[cut - 1] != 's' && string.CompareOrdinal(part, and + 5, "other ", 0, 6) != 0;
                    if (cut > 0) part = shared ? part.Substring(0, cut) + part.Substring(last) : part.Substring(0, cut);
                }

                brief = part;
                System.Threading.Volatile.Write(ref said, whole);
            }

            /// <summary>Takes over what is known of it in one year.</summary>
            internal void Take(Node of)
            {
                (name, kind, does, why, zone, period, basis, source, inside, kindOf) = (of.name, of.kind, of.does, of.why, of.zone, of.period, of.basis, of.source, of.inside, of.kindOf);
                (chain, step, level, under, works, usd, kept, gold, value, stays) = (of.chain, of.step, of.level, of.under, of.works, of.usd, of.kept, of.gold, of.value, of.stays);
                (apart, staysBasis) = (of.apart, of.staysBasis);
                (people, pay, growth, gate, rank, loss, fromAll) = (of.people, of.pay, of.growth, of.gate, of.rank, of.loss, of.fromAll);
                (Zone, Inside, Size, Tint, Needs, Feeds, Daily) = (of.Zone, of.Inside, of.Size, of.Tint, of.Needs, of.Feeds, of.Daily);
                said = null;
            }
        }

        /// <summary>Something one needs from another, and what is paid for it.</summary>
        public sealed class Link
        {
            /// <summary>Goods go from here to there, money comes back: indexes into <see cref="Nodes"/>.</summary>
            public int from, to;

            /// <summary>What it is, and why it matters: one plain sentence of cause and effect.</summary>
            public string what, why, others, basis, source;

            /// <summary>Billions of dollars a year (0: not known).</summary>
            public double usd;

            /// <summary>Of the buyer's work, how much stops when this stops and nothing takes its place, 0 to 1.</summary>
            public float need;

            /// <summary>Months until half of it could come from someone else, and months the buyer can go on with what it has.</summary>
            public float months, stock;

            /// <summary>Its part of all the seller earns, and of all the buyer spends (0: not known).</summary>
            public float ofSeller, ofBuyer;

            /// <summary>Things of one kind for one buyer, whoever makes them, share a number: their gaps add up.</summary>
            public int group;

            /// <summary>Links found as one ("power for all food shops") share a number: far off they may be drawn as one stream.</summary>
            public int bundle;

            [JsonIgnore] public int Index;
            [JsonIgnore] public Node From, To;

            /// <summary>
            /// What nearly every trade needs and nobody wrote down: power, water, a phone line, a bank. Judged, and no limb of the tree, for
            /// all of them would lead to the same few things; but who lives on it stands still without it. It is in <see cref="Node.Daily"/>,
            /// not among <see cref="Node.Needs"/>.
            /// </summary>
            [JsonIgnore] public bool Daily;

            /// <summary>The year it belongs to (index into <see cref="Moments"/>), and what its breadth is drawn from (see <see cref="Node.Size"/>).</summary>
            [JsonIgnore] public int Moment;

            [JsonIgnore] public double Size;

            /// <summary>How narrow this place is, 0 to 1: needed, and slow to replace.</summary>
            [JsonIgnore] public float Gate => need * Mathf.Clamp01(months / 36f);
        }

        /// <summary>What a state (or a strait, a court, a central bank) can open and close.</summary>
        public sealed class Gate
        {
            public string by, name, what, why, kind, since, source;

            /// <summary>What it lies on: a link, or else a node with all it sells; -1: neither.</summary>
            public int link = -1, node = -1;

            /// <summary>Whom it is closed to (a zone's id, or "all").</summary>
            public string to;

            /// <summary>How much of what passes it can stop, 0 to 1 (judged).</summary>
            public float strength;

            [JsonIgnore] public int Zone = -1;
        }

        /// <summary>Someone in the halo: who steers, or who owns.</summary>
        public sealed class Holder
        {
            public string id, name, kind, role, why, source;

            /// <summary>What they hold, billions of dollars, and what it lets them decide, 0 to 1.</summary>
            public double usd;

            public float say;
            public Held[] holds = Array.Empty<Held>();

            /// <summary>What they decide, in words. Some steer without owning a share: a central bank, a board, who writes an index.</summary>
            public Steer[] steers = Array.Empty<Steer>();

            [JsonIgnore] public int Index;

            /// <summary>They held something in the year shown.</summary>
            [JsonIgnore] public bool Here;

            internal void Take(Holder of) => (name, kind, role, why, source, usd, say, holds, steers) = (of.name, of.kind, of.role, of.why, of.source, of.usd, of.say, of.holds, of.steers);
        }

        /// <summary>One holding: a part of a node, by money and by votes.</summary>
        public sealed class Held
        {
            public int node;
            public float owns, votes;
            public double usd;
            public string how;
        }

        /// <summary>One thing someone decides, over whom, and what stands against them.</summary>
        public sealed class Steer
        {
            /// <summary>Who does it, where that is not the holder itself ("Masayoshi Son" for SoftBank); else empty.</summary>
            public string by;

            /// <summary>Over whom: indexes into <see cref="Nodes"/>.</summary>
            public int[] on = Array.Empty<int>();

            public string decides, limits, source;

            /// <summary>How much of it they can do without anyone else, 0 to 1 (judged).</summary>
            public float alone;
        }

        /// <summary>Where a hundred dollars that someone pays for AI computing end up: what stays at a node as profit, as pay, and what goes on down.</summary>
        public sealed class Dollar
        {
            public int node;
            public float keeps, pays, passes;
            public string how;
        }

        /// <summary>
        /// Money that pays for no goods. In <see cref="Rain"/> it falls on a node to make it grow (who gives, <see cref="to"/> whom); in
        /// <see cref="Rise"/> it leaves a node upward (<see cref="from"/> whom, to its owners or a state).
        /// </summary>
        public sealed class Flow
        {
            public int from = -1, to = -1;

            /// <summary>What it is called there; an end that is no node (households, a state) is only this name, and its index -1.</summary>
            public string giver, taker;

            /// <summary>The other end: its id and name, and its node where it is one (-1: none).</summary>
            public string by, name;
            public int node = -1;

            /// <summary>payout, tax or interest, where it leaves; empty where it falls.</summary>
            public string kind;
            public string what, why, period, basis, source;

            /// <summary>It is for (or from) all who do this kind of work, not for this node alone.</summary>
            public bool whole;

            /// <summary>Billions of dollars, in <see cref="period"/>.</summary>
            public double usd;
        }

        /// <summary>People by what they own.</summary>
        public sealed class Class
        {
            public string name, who, zone, source;

            /// <summary>Which count it is a part of: only the classes of one count and one zone add up to everyone.</summary>
            public string set;

            public double people, owns;

            /// <summary>Its part of all people, of all wealth, and of all company shares.</summary>
            public float ofPeople, ofWealth, ofShares;
        }

        /// <summary>One thing people live by: machines that think, food, health, shelter.</summary>
        public sealed class Chain
        {
            public string id, name;

            /// <summary>What the world spends on it in a year, billions of dollars, and how many people it employs.</summary>
            public double usd, people;

            [JsonIgnore] public int Index;
            [JsonIgnore] public readonly List<Step> Steps = new List<Step>();
        }

        /// <summary>A rung of a chain: everyone who does the same work.</summary>
        public sealed class Step
        {
            public string id, name;
            public int chain;
            public float level;
            public double usd, kept, people, pay;
            [JsonIgnore] public int Index;
            [JsonIgnore] public readonly List<Node> Nodes = new List<Node>();
        }

        /// <summary>One year the chain is known for.</summary>
        public sealed class Moment
        {
            public int year;

            /// <summary>"USA", or "world" for today; and what stood at the top then, in a few words.</summary>
            public string land = "world", peak;

            /// <summary>What it was like, and what had to exist first: one sentence each.</summary>
            public string line, why;

            /// <summary>All that was made in that year there, billions of dollars of that year.</summary>
            public double gdp;

            /// <summary>What stood at the top (indexes into <see cref="Nodes"/>).</summary>
            public int[] peaks = Array.Empty<int>();

            /// <summary>How many steps the highest had beneath it, itself counted.</summary>
            [JsonIgnore] public float Top;

            [JsonProperty] internal List<Node> nodes;
            [JsonProperty] internal List<Link> links, everyday;
            [JsonProperty] internal List<Holder> holders;
            [JsonProperty] internal List<Class> classes;

            /// <summary>What is known of every node in this year; null: it was not there.</summary>
            internal Node[] Facts;

            internal Holder[] Held;
        }

        sealed class PastFile
        {
            public List<Moment> moments;
        }

        sealed class File
        {
            public string asOf;
            public double gdp;
            public List<Chain> chains;
            public List<Step> steps;
            public List<Node> nodes;
            public List<Link> links, everyday;
            public List<Gate> gates;
            public List<Holder> holders;
            public List<Class> classes;
            public List<Dollar> dollar;
            public List<Flow> rain, rise;
        }

        readonly Dictionary<string, Node> byId = new Dictionary<string, Node>(StringComparer.Ordinal);

        public string AsOf { get; private set; }
        public IReadOnlyList<Chain> Chains { get; private set; }
        public IReadOnlyList<Step> Steps { get; private set; }
        public IReadOnlyList<Node> Nodes { get; private set; }
        public IReadOnlyList<Link> Links { get; private set; }

        /// <summary>The years it is known for, today last; and which of them it shows.</summary>
        public IReadOnlyList<Moment> Moments { get; private set; }

        public int Now { get; private set; }

        /// <summary>It shows today, the whole world; else a year of the United States.</summary>
        public bool Today => Now == Moments.Count - 1;

        /// <summary>What a state can close: known for today only.</summary>
        public IReadOnlyList<Gate> Gates { get; private set; }

        public IReadOnlyList<Holder> Holders { get; private set; }
        public IReadOnlyList<Class> Classes { get; private set; }

        /// <summary>The way of a hundred dollars, from the peak down (may be empty).</summary>
        public IReadOnlyList<Dollar> Hundred { get; private set; }

        /// <summary>What is put into nodes to make them grow, and what they pay out to owners and states, the largest first.</summary>
        public IReadOnlyList<Flow> Rain { get; private set; }

        public IReadOnlyList<Flow> Rise { get; private set; }

        /// <summary>How many different kinds of need there are (<see cref="Link.group"/>).</summary>
        public int Groups { get; private set; }

        /// <summary>The highest level of any node in any year: heights are measured against it, so the chain is seen to grow.</summary>
        public float Top { get; private set; }

        /// <summary>The highest level in the year shown.</summary>
        public float TopNow => Moments[Now].Top;

        // what is known for today only, and the empty lists of the years before
        List<Gate> gates;
        List<Dollar> hundred;
        List<Flow> rain, rise;

        public Node Of(string id) => id != null && byId.TryGetValue(id, out Node n) ? n : null;

        /// <summary>The three tiers of the clock, never mixed into a fourth colour: the one most of the work is in; when it is a near thing, the higher one.</summary>
        public static Color Tier(float matter, float life, float mind)
        {
            float most = Mathf.Max(matter, Mathf.Max(life, mind)) - 0.1f;
            return mind >= most ? GraphStyle.Humans : life >= most ? GraphStyle.Life : GraphStyle.Matter;
        }

        /// <param name="past">The years before today, or null.</param>
        public static ChainNet Load(string json, string past, FrontierLand land)
        {
            File f = JsonConvert.DeserializeObject<File>(json);
            List<Moment> moments = string.IsNullOrEmpty(past) ? new List<Moment>() : JsonConvert.DeserializeObject<PastFile>(past).moments;
            moments.Sort((a, b) => a.year.CompareTo(b.year));
            moments.Add(new Moment { year = (int)FrontierState.Today, gdp = f.gdp, nodes = f.nodes, links = f.links, everyday = f.everyday, holders = f.holders ?? new List<Holder>(), classes = f.classes ?? new List<Class>() });
            ChainNet net = new ChainNet
            {
                AsOf = f.asOf, Chains = f.chains, Steps = f.steps, Moments = moments, gates = f.gates ?? new List<Gate>(), hundred = f.dollar ?? new List<Dollar>(),
                rain = f.rain ?? new List<Flow>(), rise = f.rise ?? new List<Flow>()
            };
            for (int i = 0; i < f.chains.Count; i++) f.chains[i].Index = i;
            for (int i = 0; i < f.steps.Count; i++)
            {
                f.steps[i].Index = i;
                f.chains[f.steps[i].chain].Steps.Add(f.steps[i]);
            }

            // one node for each trade, whatever year it was in: today's first, in today's order
            List<Node> nodes = new List<Node>();
            List<Holder> holders = new List<Holder>();
            Dictionary<string, Holder> held = new Dictionary<string, Holder>(StringComparer.Ordinal);
            for (int m = moments.Count - 1; m >= 0; m--)
            {
                foreach (Node n in moments[m].nodes)
                {
                    if (net.byId.ContainsKey(n.id)) continue;
                    Node one = new Node { id = n.id, Index = nodes.Count };
                    net.byId[n.id] = one;
                    nodes.Add(one);
                }

                foreach (Holder h in moments[m].holders)
                {
                    if (held.ContainsKey(h.id)) continue;
                    Holder one = new Holder { id = h.id, Index = holders.Count };
                    held[h.id] = one;
                    holders.Add(one);
                }
            }

            net.Nodes = nodes;
            net.Holders = holders;
            List<Link> links = new List<Link>();
            int bundles = 0;
            for (int m = 0; m < moments.Count; m++) bundles = net.Know(moments[m], m, f.gdp, land, links, held, holders.Count, bundles);
            net.Links = links;
            foreach (Node n in nodes)
            {
                // of one that is not there today, what is known of its last year
                for (int m = 0; m < moments.Count; m++)
                {
                    if (moments[m].Facts[n.Index] != null) n.Take(moments[m].Facts[n.Index]);
                }

                if (n.step >= 0) f.steps[n.step].Nodes.Add(n);
            }

            foreach (Node n in nodes)
            {
                Node whole = net.Of(n.inside);
                if (whole != null && whole != n) whole.Parts.Add(n);
            }

            foreach (Step s in f.steps) s.Nodes.Sort((a, b) => b.usd.CompareTo(a.usd));
            foreach (Gate g in net.gates) g.Zone = land != null ? land.ZoneOf(g.by) : -1;
            net.Turn(moments.Count - 1);
            return net;
        }

        /// <summary>Reads one year: its own indexes become those of all years, and each node gets its needs and feeds of that year.</summary>
        int Know(Moment m, int index, double today, FrontierLand land, List<Link> links, Dictionary<string, Holder> held, int holders, int bundles)
        {
            double scale = m.gdp > 0 && today > 0 ? today / m.gdp : 1;
            int[] one = new int[m.nodes.Count];
            m.Facts = new Node[Nodes.Count];
            for (int i = 0; i < one.Length; i++)
            {
                Node n = m.nodes[i];
                one[i] = byId[n.id].Index;
                m.Facts[one[i]] = n;
                n.Zone = land != null ? land.ZoneOf(n.zone) : -1;
                n.Tint = Tier(n.works[0], n.works[1], n.works[2]);
                n.Size = n.usd * scale;
                m.Top = Mathf.Max(m.Top, n.level);
            }

            Top = Mathf.Max(Top, m.Top);
            foreach (Node n in m.nodes)
            {
                n.under = Array.ConvertAll(n.under, i => one[i]);
                n.Inside = Of(n.inside)?.Index ?? -1;
            }

            m.peaks = Array.ConvertAll(m.peaks, i => one[i]);
            int next = bundles;
            int known = m.links.Count;
            if (m.everyday != null) m.links.AddRange(m.everyday);
            for (int i = 0; i < m.links.Count; i++)
            {
                Link l = m.links[i];
                l.Daily = i >= known;
                Node from = m.nodes[l.from], to = m.nodes[l.to];
                l.Index = links.Count;
                l.Moment = index;
                l.Size = l.usd * scale;
                l.from = one[l.from];
                l.to = one[l.to];
                l.From = Nodes[l.from];
                l.To = Nodes[l.to];
                l.bundle += bundles;
                next = Math.Max(next, l.bundle + 1);
                links.Add(l);
                if (l.Daily) to.Daily.Add(l);
                else
                {
                    to.Needs.Add(l);
                    from.Feeds.Add(l);
                }

                Groups = Mathf.Max(Groups, l.group + 1);
            }

            foreach (Node n in m.nodes)
            {
                n.Needs.Sort((a, b) => a.need != b.need ? b.need.CompareTo(a.need) : b.usd.CompareTo(a.usd));
                n.Feeds.Sort((a, b) => b.usd.CompareTo(a.usd));
            }

            m.Held = new Holder[holders];
            foreach (Holder h in m.holders)
            {
                m.Held[held[h.id].Index] = h;
                foreach (Held part in h.holds) part.node = one[part.node];
                foreach (Steer s in h.steers) s.on = Array.ConvertAll(s.on, i => one[i]);
            }

            return next;
        }

        static readonly List<Link> none = new List<Link>();

        /// <summary>Shows a year: every node, holder and list says what is known of it then.</summary>
        internal void Turn(int moment)
        {
            Now = Mathf.Clamp(moment, 0, Moments.Count - 1);
            Moment m = Moments[Now];
            foreach (Node n in Nodes)
            {
                Node of = m.Facts[n.Index];
                n.Here = of != null;
                if (n.Here) n.Take(of);
                else n.Needs = n.Feeds = n.Daily = none;
            }

            foreach (Holder h in Holders)
            {
                Holder of = m.Held[h.Index];
                h.Here = of != null;
                if (h.Here) h.Take(of);
                else
                {
                    h.holds = Array.Empty<Held>();
                    h.steers = Array.Empty<Steer>();
                    if (h.name == null && LastOf(h) is Holder last) h.Take(last);
                }
            }

            Classes = m.classes;
            Gates = Today ? gates : new List<Gate>();
            Hundred = Today ? hundred : new List<Dollar>();
            Rain = RainIn(Now);
            Rise = Today ? rise : new List<Flow>();
        }

        /// <summary>What is known to have been put into nodes in a year: today's only. Any thread.</summary>
        internal IReadOnlyList<Flow> RainIn(int moment) => moment == Moments.Count - 1 ? rain : (IReadOnlyList<Flow>)Array.Empty<Flow>();

        Holder LastOf(Holder h)
        {
            for (int m = Moments.Count - 1; m >= 0; m--)
            {
                if (Moments[m].Held[h.Index] != null) return Moments[m].Held[h.Index];
            }

            return null;
        }

        /// <summary>The year it knows that is nearest to one asked for (index into <see cref="Moments"/>).</summary>
        public int Nearest(float year)
        {
            int best = Moments.Count - 1;
            for (int m = 0; m < Moments.Count; m++)
            {
                if (Mathf.Abs(Moments[m].year - year) < Mathf.Abs(Moments[best].year - year)) best = m;
            }

            return best;
        }
    }
}
