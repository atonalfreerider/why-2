using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Who owns and who steers, as the ring over the tree shows it. Everyone alive has the same length of the ring, the richest in
    /// the middle of its far side and the others to both sides of them, and its body holds what they own: a flame there, a thread
    /// where the poorer half is. Inside it sit those who steer, each as large as what they hold, the largest next to the flame.
    /// Measures and words of one year, all made from the file: of today for the whole world, of a year before it for the United
    /// States. Any thread.
    /// </summary>
    public sealed class ChainOwners
    {
        /// <summary>
        /// Half the breadth of the ring where someone owns an equal share. It grows with the root of what is owned, so that the volume
        /// of the ring is all wealth; and the richest so many of mankind stand over it as a flame.
        /// </summary>
        public const float Equal = 0.030f, Piled = 1e-4f;

        /// <summary>
        /// Those who steer sit so far inside the ring (parts of its radius) and leave the flame so much room to each side; half the
        /// breadth of one who holds a thousand billion dollars, and of the smallest.
        /// </summary>
        const float Inside = 0.185f, Shy = 0.52f, Thousand = 0.080f, Least = 0.034f;

        /// <summary>Of a year before today only a few are known: they sit further apart, so that each has room for a name; and as large as this where nobody found what they held.</summary>
        const float ShyThen = 0.78f, ApartThen = 1.10f, Unfound = 0.044f;

        const int States = 5, Others = 14;

        /// <summary>So many of them are named with what they do; beside those is so much more room than beside the others.</summary>
        internal const int Spoken = 5;
        const float Roomier = 2.3f;

        /// <summary>The most who can sit in the ring.</summary>
        public const int Crowd = States + Others;

        /// <summary>Where a class of owners ends, as a part of mankind.</summary>
        static readonly float[] Cuts = { 0.01f, 0.1f, 0.5f, 1f };

        /// <summary>A stretch of the ring: some part of mankind, and what it owns.</summary>
        public sealed class Part
        {
            public int Index;

            /// <summary>From which part of mankind to which, the richest first.</summary>
            public float From, To;

            /// <summary>Its part of all wealth.</summary>
            public float Owns;

            /// <summary>The same of a hundred dollars, in whole ones: those of all classes together are a hundred.</summary>
            public string Dollars;

            /// <summary>"The next 9 in 100", "own $40 of every $100", the same written out, and what that is beside the others.</summary>
            public string Name, Brief, Whole, Beside;

            /// <summary>What there is to say beside how much it owns: "\u2248 $1,900 each."</summary>
            public string More;

            /// <summary>What it is, said from afar beside what one sees: "1 in 100\nown this flame"; null: it has nothing of its own to see.</summary>
            public string Afar;

            /// <summary>The same for a narrow screen: that of the flame in one line, broken where the flame stands; that of the thread in three short ones.</summary>
            public string[] Narrow;

            /// <summary>Its name stands beside it (as long as there are words at the ring at all: <see cref="ChainRing.Worded"/>).</summary>
            public bool Named;
        }

        /// <summary>One who steers: beside which place of the ring (below 0: on its left side), how far inside it, and half its breadth.</summary>
        public sealed class Bead
        {
            public int Index;
            public ChainNet.Holder Holder;
            public float Place, In, Size;

            /// <summary>Its name stands beside it (as long as there are words at the ring at all: <see cref="ChainRing.Worded"/>).</summary>
            public bool Named;

            public bool State => Holder.kind == "state";

            /// <summary>How bright it is by itself: the more it can decide, the brighter.</summary>
            public float Light => (0.65f + 0.5f * Holder.say) * (State ? 0.85f : 1);
        }

        const int Places = 1400;
        const float Lowest = -7;

        readonly float[] place = new float[Places], owned = new float[Places];
        readonly float[] shares, ends;

        public readonly float Radius;

        /// <summary>The year, and whether it is today: then it speaks of all mankind, else of the grown Americans of that year.</summary>
        public readonly int Year;

        public readonly bool Today;

        /// <summary>The classes, the richest first; none: nobody looked up who owned what.</summary>
        public readonly Part[] Parts = Array.Empty<Part>();

        /// <summary>Those who steer, the largest first.</summary>
        public readonly Bead[] Beads = Array.Empty<Bead>();

        public bool Known => Parts.Length > 0;

        /// <summary>The part of all wealth that the flame holds.</summary>
        public float Burning { get; }

        /// <param name="moment">The year (index into <see cref="ChainNet.Moments"/>).</param>
        /// <param name="radius">The radius of the ring: those who steer keep their distances on it.</param>
        public ChainOwners(ChainNet net, int moment, float radius)
        {
            Radius = radius;
            Year = net.Moments[moment].year;
            Today = moment == net.Moments.Count - 1;
            List<ChainNet.Class> all = SideBySide(net.Moments[moment]);
            if (all.Count < 2) return;
            double people = 0, wealth = 0, stock = 0;
            foreach (ChainNet.Class c in all)
            {
                people += c.ofPeople;
                wealth += Math.Max(0, c.ofWealth);
                stock += Math.Max(0, c.ofShares);
            }

            ends = new float[all.Count + 1];
            shares = new float[all.Count];
            double[] owns = new double[all.Count + 1];
            for (int i = 0; i < all.Count; i++)
            {
                ends[i + 1] = i == all.Count - 1 ? 1 : (float)(ends[i] + all[i].ofPeople / people);
                owns[i + 1] = owns[i] + Math.Max(0, all[i].ofWealth) / wealth;
                shares[i] = (float)(stock > 0 ? Math.Max(0, all[i].ofShares) / stock : Math.Max(0, all[i].ofWealth) / wealth);
            }

            Smooth(owns);
            Burning = Owned(Piled);
            Parts = Classes(all, owns);
            Beads = Steer(net, moment);
        }

        // ---- who owns

        /// <summary>
        /// The classes of a year side by side, the richest first: together they are everyone. Where the file counts from the top
        /// (the richest 1 in 100 are also among the richest 10) a class is what lies between two of those, and what is left lies
        /// above the poorest, who are counted from below.
        /// </summary>
        static List<ChainNet.Class> SideBySide(ChainNet.Moment m)
        {
            List<ChainNet.Class> all = new List<ChainNet.Class>();
            double people = 0;
            foreach (ChainNet.Class c in m.classes ?? all)
            {
                if (c.ofPeople <= 0 || !string.IsNullOrEmpty(c.zone) && c.zone != m.land || all.Count > 0 && c.set != all[0].set) continue;
                all.Add(c);
                people += c.ofPeople;
            }

            if (people > 0.99)
            {
                all.Sort((a, b) => (b.ofWealth / b.ofPeople).CompareTo(a.ofWealth / a.ofPeople));
                return all;
            }

            all.Sort((a, b) => a.ofPeople.CompareTo(b.ofPeople));
            List<ChainNet.Class> apart = new List<ChainNet.Class>();
            ChainNet.Class before = new ChainNet.Class(), poorest = null;
            foreach (ChainNet.Class c in all)
            {
                if (c.ofWealth < c.ofPeople) poorest = c;
                else
                {
                    apart.Add(Between(before, c));
                    before = c;
                }
            }

            if (apart.Count == 0 || poorest == null || before.ofPeople + poorest.ofPeople >= 1) return new List<ChainNet.Class>();
            double each = before.people / before.ofPeople;
            apart.Add(Between(before, new ChainNet.Class { ofPeople = 1 - poorest.ofPeople, ofWealth = 1 - Mathf.Max(0, poorest.ofWealth), people = each * (1 - poorest.ofPeople) }));
            apart.Add(poorest);
            return apart;
        }

        static ChainNet.Class Between(ChainNet.Class few, ChainNet.Class many) => new ChainNet.Class
        {
            people = many.people - few.people, owns = Math.Max(0, many.owns - few.owns), ofPeople = many.ofPeople - few.ofPeople,
            ofWealth = many.ofWealth - few.ofWealth, ofShares = Mathf.Max(0, many.ofShares - few.ofShares)
        };

        /// <summary>A smooth curve through what is measured: how much the richest so and so many own together.</summary>
        void Smooth(double[] owns)
        {
            int n = owns.Length - 1;
            double[] x = new double[n + 1], slope = new double[n], at = new double[n + 1];
            for (int i = 0; i <= n; i++) x[i] = Math.Log10(Math.Max(ends[i], 1e-7));
            for (int i = 0; i < n; i++) slope[i] = (owns[i + 1] - owns[i]) / (x[i + 1] - x[i]);
            at[0] = 0.6 * slope[0];
            for (int i = 1; i < n; i++) at[i] = 2 * slope[i - 1] * slope[i] / (slope[i - 1] + slope[i]);
            double least = 0;
            for (int k = 0, i = 0; k < Places; k++)
            {
                double g = Lowest - Lowest * k / (Places - 1.0);
                while (i < n - 1 && g > x[i + 1]) i++;
                double h = x[i + 1] - x[i], u = (g - x[i]) / h, u2 = u * u, u3 = u2 * u;
                double v = (2 * u3 - 3 * u2 + 1) * owns[i] + (u3 - 2 * u2 + u) * h * at[i] + (3 * u2 - 2 * u3) * owns[i + 1] + (u3 - u2) * h * at[i + 1];
                least = Math.Max(least, v);
                place[k] = (float)Math.Pow(10, g);
                owned[k] = (float)least;
            }
        }

        static float Between(float[] x, float[] y, float at)
        {
            int k = Array.BinarySearch(x, at);
            if (k >= 0) return y[k];
            k = ~k;
            if (k == 0) return y[0];
            if (k >= x.Length) return y[x.Length - 1];
            return Mathf.Lerp(y[k - 1], y[k], (at - x[k - 1]) / Mathf.Max(1e-12f, x[k] - x[k - 1]));
        }

        /// <summary>What the richest part of mankind own together, 0 to 1.</summary>
        public float Owned(float part) => Between(place, owned, part);

        /// <summary>How many times an equal share those around a place own.</summary>
        public float Times(float part)
        {
            float lo = Mathf.Max(part, Piled) * 0.94f, hi = Mathf.Min(1, lo * 1.13f);
            return Mathf.Max(0, Owned(hi) - Owned(lo)) / (hi - lo);
        }

        /// <summary>Half the breadth of the ring at a place.</summary>
        public float Thick(float part) => Equal * Mathf.Sqrt(Times(Mathf.Abs(part)));

        /// <summary>Whose is a dollar, when all are laid side by side, the richest first: a place on the ring.</summary>
        public float Whose(float dollar)
        {
            int lo = 0, hi = Places - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (owned[mid] < dollar) lo = mid;
                else hi = mid;
            }

            return Mathf.Lerp(place[lo], place[hi], (dollar - owned[lo]) / Mathf.Max(1e-9f, owned[hi] - owned[lo]));
        }

        /// <summary>Whose is a dollar of profit, 0 to 1: it arrives with those who own the shares of firms; where nobody counted those, as all wealth does.</summary>
        public float Lands(float dollar)
        {
            int k = 0;
            while (k < shares.Length - 1 && dollar > shares[k]) dollar -= shares[k++];
            float lo = Mathf.Max(ends[k], 2e-5f);
            return lo * Mathf.Pow(ends[k + 1] / lo, Mathf.Clamp01(dollar / Mathf.Max(1e-6f, shares[k])));
        }

        Part[] Classes(List<ChainNet.Class> all, double[] owns)
        {
            List<Part> parts = new List<Part>();
            List<(double people, double dollars)> each = new List<(double, double)>();
            double sum = 0, of = 0, people = 0, dollars = 0;
            foreach (ChainNet.Class c in all) of += c.ofPeople;
            float from = 0;
            for (int i = 0, k = 0; i < all.Count; i++)
            {
                sum += all[i].ofPeople / of;
                people += all[i].people;
                dollars += all[i].owns;
                bool ends = i == all.Count - 1 || k < Cuts.Length && sum >= Cuts[k] - 1e-4;
                if (!ends) continue;
                k++;
                float to = i == all.Count - 1 ? 1 : (float)sum;
                float before = 0;
                foreach (Part p in parts) before += p.Owns;
                parts.Add(new Part { Index = parts.Count, From = from, To = to, Owns = Mathf.Max(0, (float)owns[i + 1] - before) });
                each.Add((people, dollars));
                from = to;
                people = dollars = 0;
            }

            Share(parts);
            for (int i = 0; i < parts.Count; i++) Word(parts[i], each[i].people, each[i].dollars, all[0]);

            // each beside the poorest, and those beside the few at the very top
            Part last = parts[parts.Count - 1];
            string poorer = last.To - last.From > 0.49f ? "the poorer half" : "those at the end", own = Today ? "own" : "owned";
            foreach (Part p in parts)
                p.Beside = p == last ? "" : Nothing(last) ? $"{p.Dollars} of every $100." : $"{Often(p.Owns / Mathf.Max(1e-6f, last.Owns))} what {poorer} {own}{(Today ? "s" : "")}.";
            if (all[0].people > 0 && all[0].ofWealth > last.Owns)
                last.Beside = $"{Count(all[0].people)} others {own} " + (Nothing(last) ? $"{Dollars(all[0].ofWealth)} of every $100." : $"{Often(all[0].ofWealth / Mathf.Max(1e-6f, last.Owns))} as much.");
            return parts.ToArray();
        }

        /// <summary>A hundred dollars shared out in whole ones, as each class owns: what is left over goes where most of a dollar is missing.</summary>
        static void Share(List<Part> parts)
        {
            int[] whole = new int[parts.Count];
            float all = 0;
            int left = 100;
            foreach (Part p in parts) all += p.Owns;
            for (int i = 0; i < whole.Length; i++) left -= whole[i] = Mathf.FloorToInt(100 * parts[i].Owns / all);
            for (; left > 0; left--)
            {
                int most = 0;
                for (int i = 1; i < whole.Length; i++)
                {
                    if (100 * parts[i].Owns / all - whole[i] > 100 * parts[most].Owns / all - whole[most]) most = i;
                }

                whole[most]++;
            }

            for (int i = 0; i < whole.Length; i++) parts[i].Dollars = Nothing(parts[i]) ? "$0" : whole[i] == 0 ? "less than $1" : "$" + whole[i];
        }

        /// <summary>All of them together have no more than they owe.</summary>
        internal static bool Nothing(Part p) => p.Owns < 0.0005f;

        /// <summary>"44 times".</summary>
        static string Often(double times) => (times >= 9.5 ? Math.Round(times) : Math.Round(times, 1)).ToString("0.#", CultureInfo.InvariantCulture) + " times";

        /// <summary>Of a hundred dollars: "$44", "less than $1", "$0".</summary>
        internal static string Dollars(float part) => part < 0.0005f ? "$0" : part < 0.005f ? "less than $1" : "$" + Mathf.RoundToInt(100 * part);

        void Word(Part p, double people, double dollars, ChainNet.Class top)
        {
            int many = Mathf.RoundToInt(100 * (p.To - p.From));
            bool first = p.Index == 0, last = p.To >= 1;
            string own = Today ? "own" : "owned";
            p.Name = first ? $"The richest {many} in 100" : !last ? $"The next {many} in 100" : many == 50 ? Today ? "Half of all adults" : "Half of all grown Americans" : $"The other {many} in 100";
            p.Brief = Nothing(p) ? $"{own} nothing, all taken together" : $"{own} {(last ? "this thread: " : "")}{p.Dollars} of every $100";
            string more = ".";
            if (first && top.people > 0 && top.ofWealth > 0) more = $".\n{Dollars(top.ofWealth)} of it {(Today ? "belongs" : "belonged")} to {Count(top.people)} people.";
            else if (!first && people > 0 && dollars > 0) more = $",\n\u2248 {Each(1e9 * dollars / people)} each.";
            p.Whole = p.Brief + more;
            p.More = more.TrimStart('.', ',', '\n');
            p.Afar = first ? $"{many} in 100\n{own} this flame" : last ? $"{p.Name}\n{own} this thread" : null;
            p.Narrow = first ? p.Afar.Split('\n') : last ? new[] { ChainLetters.InThree(p.Afar.Replace('\n', ' ')) } : null;
        }

        // ---- who steers

        /// <summary>
        /// Who sits in the ring: of those that have the say over firms and are no firm of the tree themselves, the states and the
        /// others who hold most; where the last two hold as much, neither. The largest sit next to the flame, the others further and
        /// further from it, to its left and right in turn.
        /// </summary>
        Bead[] Steer(ChainNet net, int moment)
        {
            // the facts of that year, whatever year is shown while this is worked out; in dollars that are as large a part of all as today's
            ChainNet.Moment of = net.Moments[moment];
            double scale = Today || of.gdp <= 0 ? 1 : net.Moments[net.Moments.Count - 1].gdp / of.gdp;
            HashSet<string> firms = new HashSet<string>(StringComparer.Ordinal);
            foreach (ChainNet.Node n in of.Facts)
            {
                if (n != null) firms.Add(n.name);
            }

            List<ChainNet.Holder> held = new List<ChainNet.Holder>();
            foreach (ChainNet.Holder h in of.Held)
            {
                if (h != null && h.kind != "class" && (!string.IsNullOrEmpty(h.role) || h.steers.Length > 0) && !firms.Contains(h.name) && net.Of(h.id) == null) held.Add(h);
            }

            // where nobody found what they held, those with most say come first, and people before trades
            float Weighs(ChainNet.Holder h) => h.say * (h.kind == "person" ? 2 : 1);
            held.Sort((a, b) => b.usd != a.usd ? b.usd.CompareTo(a.usd) : Weighs(b) != Weighs(a) ? Weighs(b).CompareTo(Weighs(a)) : string.CompareOrdinal(a.id, b.id));
            Seat(held, h => h.kind == "state", States);
            Seat(held, h => h.kind != "state", Others);
            Bead[] beads = new Bead[held.Count];
            float round = Radius * (1 - Inside), shy = Today ? Shy : ShyThen;
            for (int side = 0; side < 2; side++)
            {
                float wide = 0, rooms = 1.2f - 0.5f * side;
                float Room(int i) => Today && i < Spoken ? Roomier : 1;
                for (int i = side; i < beads.Length; i += 2)
                {
                    float size = held[i].usd > 0 ? Mathf.Max(Least, Thousand * Mathf.Sqrt((float)(scale * held[i].usd) / 1000)) : Unfound;
                    beads[i] = new Bead { Index = i, Holder = held[i], In = Inside, Size = size };
                    wide += 2 * size;
                    if (i + 2 < beads.Length) rooms += Room(i);
                }

                // evenly from the flame round to the front, where the last of both sides keep apart as well
                float gap = Mathf.Max(0.02f, (Mathf.PI * round - shy - wide) / rooms), at = shy;
                if (!Today) gap = Mathf.Min(gap, ApartThen);
                for (int i = side; i < beads.Length; i += 2)
                {
                    beads[i].Place = (side == 0 ? -1 : 1) * (at + beads[i].Size) / (Mathf.PI * round);
                    at += 2 * beads[i].Size + gap * Room(i);
                }
            }

            return beads;
        }

        /// <summary>Of a kind only the first so many keep a seat. Two who hold as much and of whom only one would: neither.</summary>
        static void Seat(List<ChainNet.Holder> held, Predicate<ChainNet.Holder> kind, int most)
        {
            List<ChainNet.Holder> of = held.FindAll(kind);
            if (of.Count <= most) return;
            double least = of[most - 1].usd;
            bool tie = least > 0 && of[most].usd == least;
            held.RemoveAll(h => kind(h) && (tie ? h.usd <= least : of.IndexOf(h) >= most));
        }

        /// <summary>What people call them, where the file has only letters.</summary>
        internal static string Called(ChainNet.Holder h) => h.id == "pif" && h.name == "PIF" ? "Saudi wealth fund (PIF)" : h.name;

        public Bead BeadOf(string id)
        {
            foreach (Bead b in Beads)
            {
                if (b.Holder.id == id) return b;
            }

            return null;
        }

        // ---- words

        /// <summary>Money as a child can read it: "$1.2 trillion" for 1,164 billions of dollars.</summary>
        public static string Nice(double billions)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return billions >= 955 ? $"${(billions / 1000).ToString("0.#", c)} trillion"
                : billions >= 9.5 ? $"${billions.ToString("0", c)} billion"
                : billions >= 0.95 ? $"${billions.ToString("0.#", c)} billion" : $"${Round(1000 * billions).ToString("0", c)} million";
        }

        /// <summary>"2.8 billion", "556,000", "4,200".</summary>
        public static string Count(double people)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return people >= 1e9 ? (people / 1e9).ToString("0.#", c) + " billion" : people >= 9.5e6 ? (people / 1e6).ToString("0", c) + " million"
                : people >= 1e6 ? (people / 1e6).ToString("0.#", c) + " million" : people >= 2e4 ? (Math.Round(people / 1000) * 1000).ToString("N0", c) : Round(people).ToString("N0", c);
        }

        static string Each(double dollars) => "$" + Round(dollars).ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>With two figures that count.</summary>
        static double Round(double v)
        {
            double step = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(Math.Max(1, v))) - 1));
            return Math.Round(v / step) * step;
        }

        static readonly HashSet<string> Guessed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "he", "him", "his", "himself", "she", "her", "hers", "herself" };

        /// <summary>
        /// A text of the file as far as it calls nobody "he" or "she": a sentence that does is left out, or else the part of it that
        /// does, for nobody asked them. Null when nothing is left.
        /// </summary>
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text) || !Calls(text)) return string.IsNullOrEmpty(text) ? null : text;
            string kept = "";
            foreach (string sentence in text.Split(new[] { ". " }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!Calls(sentence)) kept += (kept.Length > 0 ? " " : "") + sentence.TrimEnd('.') + ".";
            }

            if (kept.Length > 0) return kept;
            foreach (char stop in new[] { ';', ',' })
            {
                string[] clauses = text.Split(stop);
                int n = 0;
                while (n < clauses.Length && !Calls(clauses[n])) n++;
                if (n > 0) return string.Join(stop.ToString(), clauses, 0, n).TrimEnd(' ', ',', ';', ':') + (text.EndsWith(".", StringComparison.Ordinal) ? "." : "");
            }

            return null;
        }

        static bool Calls(string clause)
        {
            foreach (string word in clause.Split(' ', ':', '.', '(', ')', '\''))
            {
                if (Guessed.Contains(word)) return true;
            }

            return false;
        }
    }

    /// <summary>
    /// The ring as it is this moment: where it stands, how far it is closed, what of it is looked at and how bright each part of it is.
    /// <see cref="ChainRingLayer"/> writes it each frame; the rising gold, the white, the words and the first visit read it. Main thread.
    /// </summary>
    public static class ChainRing
    {
        /// <summary>Who owned and who steered in each of the years the tree is known for (<see cref="ChainNet.Moments"/>), today last.</summary>
        internal static ChainOwners[] Years = Array.Empty<ChainOwners>();

        /// <summary>The same of the year shown; null: nothing is known.</summary>
        public static ChainOwners Owners => ChainState.Net != null && ChainState.Net.Now < Years.Length ? Years[ChainState.Net.Now] : null;

        /// <summary>Its middle and its radius, in chain space.</summary>
        public static Vector3 Middle { get; internal set; }

        public static float Radius { get; internal set; } = 2.35f;

        /// <summary>How large its body is drawn beside its radius of the first view, and how high the flame stands.</summary>
        public static float Large { get; internal set; } = 1;

        public static float High { get; internal set; } = 0.62f;

        /// <summary>How many times as thick as from near its body is drawn: from afar one would see only a thread.</summary>
        public static float Full { get; internal set; } = 1;

        /// <summary>How high and how bright the flame is beside that of today: the volume of both is what the few at the very top own.</summary>
        public static float Tall { get; internal set; } = 1;

        public static float Bright { get; internal set; } = 1;

        /// <summary>Where its rich end lies, radians round the upright axis from straight away: the far side, seen from wherever one looks.</summary>
        public static float Turn { get; internal set; }

        /// <summary>
        /// How far it leans toward whoever looks, height by depth: over a small tree it hangs as high as their eye, and level they would see
        /// it from its edge.
        /// </summary>
        public static float Lean { get; internal set; }

        /// <summary>0: open, 1: closed from the thread round to the rich end, 2: the flame stands.</summary>
        public static float Closed { get; internal set; }

        /// <summary>The year shown is one whose owners are known.</summary>
        public static bool Known => Owners != null && Owners.Known;

        /// <summary>The year shown is before today: what is said of it is said in the past.</summary>
        internal static bool Then => ChainState.Net != null && !ChainState.Net.Today;

        /// <summary>One looks at the ring itself: all of it (<see cref="Part"/> is -1) or one class of owners.</summary>
        public static bool Near { get; internal set; }

        public static int Part { get; internal set; } = -1;

        /// <summary>One who steers is picked, or null.</summary>
        public static ChainOwners.Bead Bead { get; internal set; }

        /// <summary>The words of its own view stand beside it.</summary>
        public static bool Worded { get; internal set; }

        /// <summary>Of whom the word speaks that the pointer is on: a class of owners, one who steers, or null.</summary>
        public static object Pointed { get; internal set; }

        /// <summary>How bright the ring, those who steer, the gold that rises and the money that rains back are, 0 to 1 and a little over.</summary>
        public static float Light, Hands, Rising, Raining;

        /// <summary>How all of it is lit while something else tells the story (the first visit); null: as what is looked at asks for.</summary>
        public static RingStage? Staged;

        /// <summary>
        /// A place on the ring, moved outward and up from it: the part of mankind that is richer, 0 to 1 on its right side, 0 to -1 on
        /// its left.
        /// </summary>
        public static Vector3 At(float part, float outward = 0, float up = 0)
        {
            float a = Mathf.PI * part, r = Radius + outward;
            return Middle + new Vector3(r * Mathf.Sin(a + Turn), up - r * Mathf.Cos(a) * Lean, r * Mathf.Cos(a + Turn));
        }

        /// <summary>
        /// The lowest point of the ring with those who sit on it, px from the foot of the screen, as <paramref name="on"/> sees a place (x, y
        /// and how many px a unit is there). On a tall screen the ring takes all the width there is: a name of a firm stands below this.
        /// </summary>
        internal static float Rim(Func<Vector3, Vector3> on)
        {
            float low = float.MaxValue;
            for (int k = -24; k <= 24; k++)
            {
                Vector3 s = on(At(k / 24f));
                if (s.z > 0) low = Mathf.Min(low, s.y - 0.08f * s.z);
            }

            return low;
        }

        /// <summary>Where one who steers sits.</summary>
        public static Vector3 Seat(ChainOwners.Bead b, float outward = 0, float up = 0) => At(b.Place, outward - b.In * Radius, up);

        /// <summary>The gold that rises in the year shown: billions of dollars, and how much of it from whom: "a third of it from NVIDIA, Samsung and SK hynix".</summary>
        public static (double usd, string from) Risen()
        {
            double sum = 0;
            string from = "";
            List<ChainNet.Node> first = ChainPlumesLayer.Risen;
            for (int i = 0; i < first.Count; i++)
            {
                sum += first[i].gold;
                from += (i == 0 ? "" : i == first.Count - 1 ? " and " : ", ") + (i == 0 && first[i].kind == "company" ? first[i].Said : ChainWords.Call(first[i]));
            }

            return (ChainPlumesLayer.Gold, first.Count == 0 ? "" : $"{Fraction(sum / ChainPlumesLayer.Gold)} of it from {from}");
        }

        /// <summary>What rained back on the two highest steps in the year of today: billions of dollars, and how much of it for whom: "more than half for clouds, the rest for AI models".</summary>
        public static (double usd, string whom) Given()
        {
            ChainNet net = ChainState.Net;
            Dictionary<string, double> sums = new Dictionary<string, double>();
            Dictionary<string, string> called = new Dictionary<string, string>();
            double all = 0;
            string most = "", other = null;
            foreach (ChainNet.Flow f in ChainPlumesLayer.Came(net, true))
            {
                string kind = net.Nodes[f.to].kindOf ?? "";
                sums.TryGetValue(kind, out double sum);
                sums[kind] = sum + f.usd;
                all += f.usd;
                if (f.whole) called[kind] = char.IsUpper(f.taker, 1) ? f.taker : char.ToLowerInvariant(f.taker[0]) + f.taker.Substring(1);
            }

            foreach (KeyValuePair<string, double> s in sums)
            {
                if (!called.ContainsKey(s.Key)) return (all, "");
                if (most == "" || s.Value > sums[most]) most = s.Key;
            }

            foreach (string kind in sums.Keys) other = kind != most ? kind : other;
            double part = sums.Count == 0 ? 0 : sums[most] / all;
            return (all, sums.Count != 2 || part < 0.52 ? "" : $"{(part < 0.75 ? "more than half" : "most")} for {called[most]}, the rest for {called[other]}");
        }

        static readonly (double part, string says)[] Fractions =
        {
            (0.2, "a fifth"), (0.25, "a quarter"), (0.333, "a third"), (0.4, "two fifths"), (0.5, "half"), (0.6, "three fifths"), (0.667, "two thirds"), (0.75, "three quarters"), (0.8, "four fifths"), (0.9, "nine tenths"), (1, "all")
        };

        /// <summary>A part as one says it: "a third".</summary>
        static string Fraction(double part)
        {
            (double part, string says) best = Fractions[0];
            foreach ((double part, string says) f in Fractions)
            {
                if (Math.Abs(f.part - part) < Math.Abs(best.part - part)) best = f;
            }

            return best.says;
        }

        internal static void Reset()
        {
            Years = Array.Empty<ChainOwners>();
            Tall = Bright = Full = 1;
            Closed = Light = Hands = Rising = Raining = Turn = Lean = 0;
            Near = Worded = false;
            Part = -1;
            Bead = null;
            Pointed = null;
            Staged = null;
            ChainLentNames.Reset();
        }
    }

    /// <summary>How far the ring is closed (<see cref="ChainRing.Closed"/>) and how bright it is, who steers, what rises and what rains back; and whether its two words stand beside it.</summary>
    public struct RingStage
    {
        public float Closed, Ring, Hands, Rising, Raining;
        public bool Words;
    }

    /// <summary>What is said about those who own and those who steer: the sentence of the ring's own views, and the card of one who steers. Main thread.</summary>
    static class ChainOwnerWords
    {
        /// <summary>The most firms a card names.</summary>
        internal static int Firms => ChainRoot.Upright ? 3 : 4;

        const string All = "<size=21>Every adult on Earth has the same length of ring.\nIt is as thick as what they own.\nThe lights inside it steer.",
            AllUpright = "Every adult on Earth has the same\nlength of ring. It is as thick\nas what they own.";

        static object of;
        static string said;

        /// <summary>The sentence while one looks at the ring; null: another part speaks. The same string as long as it says the same.</summary>
        public static string Sentence()
        {
            if (!ChainRing.Near || !ChainRing.Known) return null;
            object now = ChainRing.Bead != null ? ChainRing.Bead.Holder : ChainRing.Part >= 0 ? ChainRing.Owners.Parts[ChainRing.Part] : (object)ChainRing.Owners;
            if (ReferenceEquals(now, of) && said != null && ChainRoot.Upright == tall) return said;
            of = now;
            tall = ChainRoot.Upright;
            string own = ChainRing.Then ? "owned" : "own";
            return said = now switch
            {
                ChainNet.Holder h => Held(h),
                ChainOwners.Part p when p.To < 1 => $"{Loud(p.Name)}\n{own} {p.Beside}",
                ChainOwners.Part p => $"{Loud(p.Name)}\n{own} {(ChainOwners.Nothing(p) ? "nothing, all taken together." : "this thread.")}\n{p.Beside}",
                _ => ChainRing.Then ? Before(ChainRing.Owners) : tall ? AllUpright : All
            };
        }

        static bool tall;

        static string Loud(string words) => $"<b><cspace=-0.04em><color=#FFFFFF>{words}</color></cspace></b>";

        /// <summary>Of a year before today, and how high the flame was beside that of the year before it that is known.</summary>
        static string Before(ChainOwners o)
        {
            ChainOwners last = null;
            foreach (ChainOwners y in ChainRing.Years)
            {
                if (y.Known && y.Year < o.Year) last = y;
            }

            float times = last == null ? 1 : o.Burning / last.Burning;
            string flame = last == null ? "The lights inside it steered." : $"The flame is {(times < 0.75f ? "lower than" : times > 1.33f ? "higher than" : "about as high as")} in {last.Year}.";
            return $"{(tall ? "" : "<size=21>")}Every grown American had the same length of ring.\nIt is as thick as what they owned in {o.Year}.\n{flame}";
        }

        /// <summary>What the threads show: one firm with how much of it, or how many.</summary>
        static string Held(ChainNet.Holder h)
        {
            ChainNet.Held most = null;
            int firms = 0, owned = 0;
            string over = null;
            foreach (ChainNet.Held x in h.holds)
            {
                if (!ChainState.Net.Nodes[x.node].Here) continue;
                over = over == null ? ChainWords.Call(ChainState.Net.Nodes[x.node]) : over + " and " + ChainWords.Call(ChainState.Net.Nodes[x.node]);
                if (x.owns < 0.005f && x.votes < 0.005f) continue;
                firms++;
                if (x.owns >= 0.005f) owned++;
                if (most == null || Weight(x) > Weight(most)) most = x;
            }

            string name = Loud(ChainOwners.Called(h)), verb = ChainRing.Then ? "held" : Many(h) ? "hold" : "holds";
            if (most == null || owned == 0 && firms == 2) return $"{name}\n{(ChainRing.Then ? "had" : Many(h) ? "have" : "has")} a say {(over == null || h.holds.Length > 2 ? "here" : "over " + over)}.";
            if (firms > 1) return $"{name}\n{verb} a part of {firms} {(ChainRing.Then ? "firms." : "firms here.")}";
            ChainNet.Node firm = ChainState.Net.Nodes[most.node];
            bool say = More(most), shares = firm.kind == "company", all = !say && most.owns >= 0.995f;
            return $"{name}\n{(say && !shares ? Steers(h) : verb)} {Of(most, say)} {(shares ? say ? "votes at" : "shares of" : "parts of")} {ChainWords.Call(firm)}{(!say && None(most) ? ", without votes" : "")}.";
        }

        static string Steers(ChainNet.Holder h) => ChainRing.Then ? "steered" : Many(h) ? "steer" : "steers";

        /// <summary>How much a holding counts beside another: by its worth, or where nobody found that, by its part of the firm.</summary>
        internal static float Weight(ChainNet.Held h) => h.usd > 0 ? 1 + (float)h.usd : Mathf.Max(h.owns, h.votes);

        /// <summary>Whether "they hold" or "it holds" is right.</summary>
        static bool Many(ChainNet.Holder h) => h.name.StartsWith("Founders", StringComparison.Ordinal) || h.name.Contains(" and ");

        internal static void Forget() => (of, said) = (null, null);

        /// <summary>"9 of 100 shares", or votes where those are what counts; "parts" of what is no firm: the line under what is held.</summary>
        public static string Part(ChainNet.Held h)
        {
            if (h.owns < 0.005f && h.votes < 0.005f) return null;
            bool votes = More(h);
            return ChainLentNames.Plain + (Firm(h) ? Of(h, votes) + (votes ? " votes" : " shares") : votes && h.owns < 0.005f ? (ChainRing.Then ? "steered " : "steers ") + Of(h, true) : Of(h, votes) + " parts");
        }

        static bool Firm(ChainNet.Held h) => ChainState.Net.Nodes[h.node].kind == "company";

        /// <summary>The say is what counts: they have more of the votes than of the shares, by about a third.</summary>
        static bool More(ChainNet.Held h) => h.votes > 1.3f * h.owns && h.votes > 0.02f;

        /// <summary>The votes are another part than the shares, more or fewer: then both are told.</summary>
        static bool Votes(ChainNet.Held h) => More(h) || h.votes < 0.7f * h.owns && h.owns > 0.02f;

        /// <summary>Shares without a say.</summary>
        static bool None(ChainNet.Held h) => h.votes <= 0 && h.owns > 0.02f;

        /// <summary>Nobody counted it: what the file says of how it is held tells that somebody judged it.</summary>
        static bool Judged(ChainNet.Held h) => h.how != null && Array.Exists(Guesses, g => h.how.IndexOf(g, StringComparison.OrdinalIgnoreCase) >= 0);

        static readonly string[] Guesses = { "judged", "is assumed", "were not fou", "about one third" };

        static string Of(ChainNet.Held h, bool votes) => (Judged(h) ? "\u2248 " : "") + Of(votes ? h.votes : h.owns);

        static string Of(float part) => part >= 0.995f ? "all" : part < 0.01f ? "less than 1 of 100" : part > 0.5f && part < 0.515f ? "more than half of all" : $"{Mathf.RoundToInt(100 * part)} of 100";

        public static Card Card(ChainOwners.Bead b)
        {
            ChainNet.Holder h = b.Holder;
            bool then = ChainRing.Then;
            Color colour = b.State ? FrontierLaw.State : FrontierLaw.Capital;
            (string text, string from) = then ? (How(h), null) : Decides(h);
            Card c = new Card { Title = ChainOwners.Called(h), Subtitle = then ? Role(h) : Upper(h.role), Accent = colour, Source = Sources(from, h.source, then), Text = text };
            if (h.usd > 0) c.Row(then ? "Shares held then" : "Shares held here", ChainOwners.Nice(h.usd));
            List<ChainNet.Held> held = new List<ChainNet.Held>(h.holds);
            held.RemoveAll(x => x.owns < 0.005f && x.votes < 0.005f);
            held.Sort((x, y) => Weight(y).CompareTo(Weight(x)));
            for (int i = 0; i < held.Count && i < Firms; i++)
            {
                ChainNet.Held x = held[i];
                string of = ChainState.Net.Nodes[x.node].Said;
                bool firm = Firm(x), owns = x.owns >= 0.005f;
                if (owns) c.Row(of, Of(x, false) + (firm ? " shares" : " parts"), Mathf.Clamp01(x.owns), colour);
                if (!Votes(x)) continue;
                c.Row(owns ? "" : of, x.votes <= 0 ? "no votes" : firm ? Of(x, true) + " votes" : (then ? "steered " : "steers ") + Of(x, true), Mathf.Clamp01(x.votes), colour);
                if (Among(h, x) is ChainNet.Holder all) c.Row("part of", ChainOwners.Called(all));
            }

            if (held.Count > Firms) c.Row($"and {held.Count - Firms} more", "");
            return c;
        }

        /// <summary>Those who steer the same together with others, as whom they were counted there; null: they were counted by themselves.</summary>
        static ChainNet.Holder Among(ChainNet.Holder h, ChainNet.Held held)
        {
            foreach (ChainOwners.Bead b in ChainRing.Owners.Beads)
            {
                if (b.Holder != h && Array.Exists(b.Holder.holds, x => x.node == held.node && x.owns < 0.005f && x.votes > held.votes)) return b.Holder;
            }

            return null;
        }

        /// <summary>Where the sentence comes from, and where what is held does.</summary>
        static string Sources(string text, string held, bool then)
        {
            // the file speaks of itself
            const string Itself = "This file, ";
            if (text != null && text.StartsWith(Itself, StringComparison.Ordinal)) text = Upper(text.Substring(Itself.Length));
            if (!then) (text, held) = (ChainOwners.Plain(text), ChainOwners.Plain(held));
            return string.IsNullOrEmpty(text) || text == held ? held : string.IsNullOrEmpty(held) ? text : text + "; " + held;
        }

        /// <summary>What someone does who steers, short enough to stand under the name: the first the file says of them.</summary>
        internal static string Line(ChainNet.Holder h)
        {
            string role = ChainRing.Then ? Past(h) : h.role;
            if (string.IsNullOrEmpty(role)) return "";
            foreach (string stop in new[] { "; ", ", ", " and " })
            {
                int at = role.IndexOf(stop, StringComparison.Ordinal);
                if (role.Length > Short && at >= 12) role = role.Substring(0, at);
            }

            return char.ToLowerInvariant(role[0]) + role.Substring(1);
        }

        const int Short = 42;

        /// <summary>What the roles of the file say in the present, as it was then.</summary>
        static readonly Dictionary<string, string> Did = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["hold"] = "held", ["holds"] = "held", ["lend"] = "lent", ["invest"] = "invested", ["gives"] = "gave", ["keep"] = "kept", ["keeps"] = "kept", ["own"] = "owned", ["owns"] = "owned",
            ["agrees"] = "agreed", ["bargains"] = "bargained", ["takes"] = "took", ["chairs"] = "chaired", ["runs"] = "ran", ["puts"] = "put", ["buys"] = "bought", ["manages"] = "managed"
        };

        /// <summary>Who that was then; null where the file has only the words by which they held something, which stand below.</summary>
        static string Role(ChainNet.Holder h) => Upper(Past(h));

        static string Past(ChainNet.Holder h)
        {
            if (string.IsNullOrEmpty(h.role)) return null;
            foreach (ChainNet.Held x in h.holds)
            {
                if (x.how != null && string.CompareOrdinal(x.how, 0, h.role, 0, Math.Min(24, h.role.Length)) == 0) return null;
            }

            string[] words = h.role.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if ((i == 0 || words[i - 1] == "and") && Did.TryGetValue(words[i], out string did)) words[i] = did;
            }

            return string.Join(" ", words);
        }

        /// <summary>Longer texts of the file are cut off: what is no whole sentence any more, or no whole part of one, is left out.</summary>
        static string Ended(string s)
        {
            if (s.Length < Cut || s.EndsWith(".", StringComparison.Ordinal)) return s;
            foreach (string stop in new[] { ". ", "; ", ", " })
            {
                int at = s.LastIndexOf(stop, StringComparison.Ordinal);
                if (at > 0) return s.Substring(0, at) + ".";
            }

            return s;
        }

        const int Cut = 140;

        /// <summary>By what they held it then: their largest holding first, the next where nothing can be said of that.</summary>
        static string How(ChainNet.Holder h)
        {
            List<ChainNet.Held> held = new List<ChainNet.Held>(h.holds);
            held.Sort((x, y) => Weight(y).CompareTo(Weight(x)));
            foreach (ChainNet.Held x in held)
            {
                if (string.IsNullOrEmpty(x.how)) continue;
                string how = Ended(x.how);
                // of the long dead history says "he"; of one who may read this nobody was asked: "Owned 32 in 100 of the shares."
                if (ChainRing.Owners.Year > Alive)
                {
                    int first = how.IndexOf(' ');
                    if (first > 0 && (how.StartsWith("He ", StringComparison.Ordinal) || how.StartsWith("She ", StringComparison.Ordinal))) how = Upper(how.Substring(first + 1));
                    how = ChainOwners.Plain(how);
                }

                if (how != null) return how;
            }

            return null;
        }

        /// <summary>Whoever held something after this year may be alive.</summary>
        const int Alive = 1960;

        /// <summary>What a decision is about begins with one of these: "Decides who sits on the board".</summary>
        static readonly string[] Asks = { "Who ", "What ", "How ", "Which ", "Whether ", "Every ", "Everything ", "Together " };

        /// <summary>For whom a fund holds; else what they decide, and what stands against it; else by what they hold. And where that comes from (null: from where the holding does).</summary>
        static (string text, string from) Decides(ChainNet.Holder h)
        {
            if (h.kind == "fund" && h.steers.Length > 0 && !Array.Exists(Asks, a => h.steers[0].decides.StartsWith(a, StringComparison.Ordinal)))
                return ("It runs the savings of others: the shares belong to them, the votes are cast here.", h.steers[0].source);
            foreach (ChainNet.Steer s in h.steers)
            {
                string what = ChainOwners.Plain(s.decides), limits = ChainOwners.Plain(s.limits);
                if (what == null || !Array.Exists(Asks, a => what.StartsWith(a, StringComparison.Ordinal))) continue;
                string who = string.IsNullOrEmpty(s.by) ? "Decides" : s.by + (s.by.Contains(" and ") || s.by.Contains("founders") ? " decide" : " decides");
                return ($"{who} {char.ToLowerInvariant(what[0])}{what.Substring(1)}" + (limits != null ? "\nLimits: " + Low(limits) : ""), s.source);
            }

            string how = How(h);
            return (string.IsNullOrEmpty(how) ? null : Upper(how.TrimEnd('.') + "."), null);
        }

        /// <summary>The first words that are no name: only those are written small after a colon.</summary>
        static readonly HashSet<string> Common = new HashSet<string>(StringComparer.Ordinal) { "It", "Its", "They", "The", "Only", "Neither", "Nobody", "One", "Private", "Banks", "Courts", "States", "Other", "Others", "No", "A" };

        static string Low(string s) => Common.Contains(s.Split(' ')[0]) ? char.ToLowerInvariant(s[0]) + s.Substring(1) : s;

        static string Upper(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>
    /// How large a name in the picture is and to which side of its place it runs. On a screen held upright labels are drawn half as
    /// large again; to be read on a phone they have to be larger still.
    /// </summary>
    static class ChainLetters
    {
        /// <summary>The least on a phone (label units): 31 pixels where the screen is 1080 wide.</summary>
        const float Least = 21f;

        public static float Px(float wide) => ChainRoot.Upright ? Mathf.Max(wide, Least) : wide;

        static readonly Dictionary<string, string> inTwo = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>A name of so many letters or more in two lines, as even as its words allow; the same string again for the same name.</summary>
        public static string InTwo(string name, int least = 17)
        {
            if (name.Length < least) return name;
            if (inTwo.TryGetValue(name, out string two)) return two;
            int best = -1;
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1))
            {
                if (best < 0 || Mathf.Abs(2 * i - name.Length) < Mathf.Abs(2 * best - name.Length)) best = i;
            }

            return inTwo[name] = best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }

        /// <summary>A name in three lines, so that the longest of them is as short as its words allow (null: it is too short for that).</summary>
        public static string InThree(string name)
        {
            if (name.Length < 22) return null;
            (int least, int a, int b) = (int.MaxValue, 0, 0);
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1))
            {
                for (int j = name.IndexOf(' ', i + 1); j > 0; j = name.IndexOf(' ', j + 1))
                {
                    int longest = Mathf.Max(i, Mathf.Max(j - i - 1, name.Length - j - 1));
                    if (longest < least) (least, a, b) = (longest, i, j);
                }
            }

            return b == 0 ? null : name.Substring(0, a) + "\n" + name.Substring(a + 1, b - a - 1) + "\n" + name.Substring(b + 1);
        }

        /// <summary>A label that is shown takes both up with its words only, so they are given again.</summary>
        public static void Set(GraphContext ctx, LabelSpec l, TextAlignmentOptions side, float wide)
        {
            float px = Px(wide);
            if (l.Align == side && l.SizePx == px) return;
            l.Align = side;
            l.SizePx = px;
            string says = l.Text;
            ctx.Labels.SetText(l, "");
            ctx.Labels.SetText(l, says);
        }
    }

    /// <summary>
    /// The names in the tree, lent to one part at a time: for as long as it holds them only those it asks for stand there, each
    /// with a line of its own. Whoever asks next gets them; given back, all is as it was. Main thread.
    /// </summary>
    static class ChainLentNames
    {
        /// <summary>Before a line under a name, for one as large as the name.</summary>
        public const string Plain = "<size=100%>";

        static readonly Dictionary<int, (float rank, string line)> before = new Dictionary<int, (float, string)>(), lent = new Dictionary<int, (float, string)>();
        static object to;

        internal static void Reset()
        {
            to = null;
            before.Clear();
            lent.Clear();
        }

        public static bool Has(object who) => ReferenceEquals(to, who);

        /// <param name="wanted">The nodes that keep their names, the most important first, and what stands under each (null: nothing).</param>
        public static void Take(object who, List<(int node, string line)> wanted)
        {
            Back();
            to = who;
            for (int i = 0; i < ChainNames.Ranks.Length; i++) before[i] = (ChainNames.Ranks[i], ChainNames.Lines[i]);
            for (int i = 0; i < ChainNames.Ranks.Length; i++) ChainNames.Rank(i, 0);
            for (int k = 0; k < wanted.Count; k++)
            {
                ChainNames.Rank(wanted[k].node, ChainNames.Always + 40 - k);
                ChainNames.Under(wanted[k].node, wanted[k].line);
            }

            for (int i = 0; i < ChainNames.Ranks.Length; i++) lent[i] = (ChainNames.Ranks[i], ChainNames.Lines[i]);
        }

        public static void GiveBack(object who)
        {
            if (Has(who)) Back();
        }

        static void Back()
        {
            to = null;
            foreach (KeyValuePair<int, (float rank, string line)> l in lent)
            {
                // what another part has asked for meanwhile stays
                if (ChainNames.Ranks[l.Key].Equals(l.Value.rank)) ChainNames.Rank(l.Key, before[l.Key].rank);
                if (ChainNames.Lines[l.Key] == l.Value.line) ChainNames.Under(l.Key, before[l.Key].line);
            }

            before.Clear();
            lent.Clear();
        }
    }
}
