using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the chain says, made by rule from the file: one line for the first glance, for each of the five questions and for each
    /// year of the past; and of what is picked who it is (its name, what it does, what comes in and what is kept) and why it is here:
    /// three to five reasons, each a link with its because. Of a past year it speaks in the past. Main thread.
    /// </summary>
    public static partial class ChainWords
    {
        /// <summary>The five words, asked of a chain.</summary>
        internal static readonly string[] Questions = { "Who does the work?", "Who pays whom?", "Who is hard to push out?", "Who is seen?", "What may come?" };

        /// <summary>The clock's three tiers, and the one place gold is allowed.</summary>
        static readonly (string word, Color color, bool loose)[] Tiers =
        {
            ("Matter", GraphStyle.Matter, false), ("Life", GraphStyle.Life, false), ("Mind", GraphStyle.Humans, false), ("Wealth", FrontierLaw.Capital, false)
        };

        internal static (string word, Color color, bool loose)[] Key() => Tiers;

        /// <summary>One line for each question; the white half is the one to keep, or to act on.</summary>
        static readonly string[] Lines =
        {
            Say("Somebody does every piece of this work.", "Where would you stand?"),
            Say("Money runs down from buyer to seller.", "What stays beyond\nthe usual is gold."),
            Say("The more rings, the longer rivals need to get in.", "At the top there are few."),
            Say("White rises from whatever people watch.", "Most of what carries it nobody sees."),
            Say("The surer a plate, the more solid it is.", "Click one: what may become of it?")
        };

        static readonly string First = Say("Everything stands on what it needs.", "At the top: machines that think."), Touch = Say("The surer a plate, the more solid it is.", "Touch one: what may become of it?");

        static string Say(string plain, string bright) => $"{plain}\n<b><cspace=-0.04em><color=#FFFFFF>{bright}</color></cspace></b>";

        /// <summary>
        /// Another part's line in place of the usual one: the first that says something counts, null leaves it to the others. Asked
        /// every frame; hand back the same string as long as it says the same.
        /// </summary>
        public static readonly List<Func<string>> Before = new List<Func<string>>();

        /// <summary>
        /// Of what is picked the panel of the reasons writes name and line itself. The words' own place stays empty for it, and so
        /// high that the interface leaves out its path under them, which would name the thing a second time.
        /// </summary>
        const string Room = "<size=150><alpha=#00>.", RoomTall = "<size=46><alpha=#00>.";

        /// <summary>The place at the top left is the panel's: something is picked, nothing stops, and no other part speaks.</summary>
        internal static bool Aside { get; private set; }

        static int pastOf = -1;
        static string past;

        /// <summary>The one sentence of this moment. A new string only when it says something new.</summary>
        internal static string Sentence()
        {
            Aside = false;
            for (int i = 0; i < Before.Count; i++)
            {
                if (Before[i]() is string said) return said;
            }

            if (ChainState.Shock != null) return Stopped();
            if (ChainState.Picked != null || ChainState.Land >= 0)
            {
                Aside = true;
                return ChainRoot.Upright ? RoomTall : Room;
            }

            // from one land to the world, or back, its first line says so for a moment
            return ChainCrossing.Heading(OfTheYear());
        }

        static string OfTheYear()
        {
            if (!ChainState.Net.Today)
            {
                if (pastOf != ChainState.Net.Now) past = Past(ChainState.Net.Moments[pastOf = ChainState.Net.Now]);
                return past;
            }

            // the line of the people goes with their lights: without them one sees the Tree as one came to it
            if (FrontierState.Lens == Lens.People && !ChainFolkLayer.Asked) return First;
            return FrontierState.Lens == Lens.Future && ChainRoot.Upright ? Touch : Lines[(int)FrontierState.Lens];
        }

        /// <summary>What the firms that stood highest in a year made: a year is told by its things.</summary>
        static readonly Dictionary<string, string> Things = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gm"] = "cars", ["ford"] = "cars", ["dell"] = "PCs", ["nokia"] = "phones", ["apple"] = "phones", ["internet"] = "the internet"
        };

        /// <summary>A year of the past: what stood highest then, first of all what the year is remembered for, and what had to be there first.</summary>
        static string Past(ChainNet.Moment m)
        {
            ChainNet.Node top = Highest(m);
            return top == null ? "" : Say($"In {m.year} the top was {Named(top)}.", "What had to be there first?");
        }

        static string Named(ChainNet.Node n) => Things.TryGetValue(n.id, out string thing) ? thing : Call(n);

        /// <summary>The name at the top of a year's Tree as it stands over it in the row of all years: the one its own heading says.</summary>
        internal static string TopOf(ChainNet.Moment m)
        {
            // today's own first sentence names no firm
            if (m == ChainState.Net.Moments[ChainState.Net.Moments.Count - 1]) return "Machines that think";

            ChainNet.Node top = Highest(m);
            if (top == null) return "";
            string name = Named(top);
            return name.StartsWith("the ", StringComparison.Ordinal) ? "The " + name.Substring(4) : char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        static ChainNet.Node Highest(ChainNet.Moment m)
        {
            ChainNet.Node top = null;
            int place = int.MaxValue;
            // that year's own facts: what the net's nodes say is of the year shown
            for (int i = 0; i < m.Facts.Length; i++)
            {
                ChainNet.Node n = m.Facts[i];
                if (n == null || n.level < m.Top - 0.5f) continue;
                int at = Array.IndexOf(m.peaks, i);
                if (at < 0) at = m.peaks.Length;
                if (top != null && (at > place || at == place && n.usd <= top.usd)) continue;
                top = n;
                place = at;
            }

            return top;
        }

        /// <summary>Where the past is known for.</summary>
        internal static string Place(ChainNet net) => net.Moments[net.Now].land == "USA" ? "United States" : "the world";

        internal static void Forget()
        {
            Aside = false;
            pastOf = -1;
            Before.Clear();
        }

        // ---------------------------------------------------------------- names

        /// <summary>
        /// How a trade is called in the middle of a sentence where the file's name, made for a list, would not do; and whether one
        /// says "need" of it.
        /// </summary>
        static readonly Dictionary<string, (string call, bool many)> Calls = new Dictionary<string, (string, bool)>(StringComparer.Ordinal)
        {
            ["fuel"] = ("fuel", false), ["grid"] = ("the power grid", false), ["telecoms"] = ("phone networks", true), ["sun-and-wind"] = ("sun and wind power", false),
            ["food-makers"] = ("food makers", true), ["cooling-and-power-gear"] = ("cooling gear", false), ["search"] = ("search engines", true), ["social-media"] = ("social media", false),
            ["meat-dairy"] = ("meat and milk", true), ["locomotive-makers"] = ("engine works", true), ["fabs"] = ("chip factories for hire", true), ["sea-cables"] = ("cables under the sea", true),
            ["doctors-nurses"] = ("doctors and nurses", true), ["electrical-machines"] = ("electrical machines", true), ["uaw"] = ("the United Auto Workers", true), ["google"] = ("Google", false), ["samsung"] = ("Samsung", false), ["farmland"] = ("farmland", false)
        };

        /// <summary>A name as it stands in the middle of a sentence: "TSMC", "the power grid", "farmers", "the Strait of Hormuz".</summary>
        internal static string Call(ChainNet.Node n)
        {
            if (Calls.TryGetValue(n.id, out (string call, bool many) own)) return own.call;
            if (n.kind == "place") return "the " + n.Said;
            if (n.kind != "company") return Lower(n.Brief);
            int aside = n.Said.IndexOf(',');
            return aside > 0 ? n.Said.Substring(0, aside) : n.Said;
        }

        /// <summary>"Farmers need", but "TSMC needs".</summary>
        internal static bool Many(ChainNet.Node n) => Calls.TryGetValue(n.id, out (string call, bool many) own) ? own.many : n.Many;

        /// <summary>A name at the head of its own page.</summary>
        internal static string Title(ChainNet.Node n) => n.id == "google" ? "Google" : n.id == "search" ? "Other search engines" : n.Said;

        /// <summary>How a land is called in a sentence, where its name on the map is that of a state or of a list.</summary>
        static readonly Dictionary<string, string> Countries = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["USA"] = "America", ["EU27"] = "Europe", ["GBR"] = "Britain", ["MEA"] = "the Middle East", ["OCE"] = "Australia", ["REU"] = "Turkey and Central Asia"
        };

        /// <summary>Of a thing that has no one land: that it is made in many, today and where the research says so; the trees of past years are America's. Else nothing.</summary>
        internal static string Lands(ChainNet.Node n) =>
            n.zone != "world" || !ChainState.Net.Today ? "" : n.kind == "good" && n.id != "farmland" && n.id != "water" ? "made in many lands" : n.kind == "good" || n.kind == "industry" ? "in many lands" : "";

        internal static string Country(int zone) => Countries.TryGetValue(FrontierRoot.Land.Zones[zone].id, out string name) ? name : FrontierRoot.Land.Zones[zone].name;

        // a name that begins with capitals stays as it is, and one like xAI too
        static string Lower(string s) => string.IsNullOrEmpty(s) || s.Length > 1 && char.IsUpper(s[1]) ? s : char.ToLower(s[0], CultureInfo.InvariantCulture) + s.Substring(1);

        static string Upper(string s) => string.IsNullOrEmpty(s) || s.Length > 1 && char.IsUpper(s[1]) ? s : char.ToUpper(s[0], CultureInfo.InvariantCulture) + s.Substring(1);

        static bool Gone => !ChainState.Net.Today;

        // ---------------------------------------------------------------- who it is

        /// <summary>What it does, as a sentence; of a past year in the past.</summary>
        internal static string WhatItDoes(ChainNet.Node n) => string.IsNullOrEmpty(n.does) ? "" : Upper(Gone ? Was(n.does) : Many(n) ? Both(n.does) : n.does) + ".";

        /// <summary>
        /// How one says that people work for a trade or on a thing: "in" banks, "for" railways, "on" steel, which is what is said of
        /// all others; nothing where they are the thing itself, and a whole sentence where nobody was paid for it.
        /// </summary>
        static readonly Dictionary<string, string> Hands = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["shops"] = "in", ["banks"] = "in", ["schools"] = "in", ["restaurants"] = "in", ["universities"] = "in", ["data-centres"] = "in", ["shipping"] = "in", ["chip-packing"] = "in",
            ["refineries"] = "in", ["television"] = "in", ["coal"] = "in", ["telecoms"] = "for", ["cards"] = "for", ["drug-distributors"] = "for", ["grain-traders"] = "for", ["railways"] = "for", ["internet"] = "for",
            ["farmers"] = "", ["builders"] = "", ["writing-and-pictures"] = "made it", ["code"] = "wrote it"
        };

        /// <summary>How many live from it, or null: "91,000 people work for it".</summary>
        internal static string People(ChainNet.Node n)
        {
            if (n.people <= 0) return null;
            string how = n.kind == "company" ? "for" : n.kind == "class" || n.kind == "person" ? "" : Hands.TryGetValue(n.id, out string own) ? own : "on";
            string many = Count(n.people) + " people";
            return how.Length == 0 ? many : how.IndexOf(' ') > 0 ? $"{many} {how}" : $"{many} {(Gone ? "worked" : "work")} {how} {(Many(n) ? "them" : "it")}";
        }

        /// <summary>What comes in, or null: "$156 billion comes in a year".</summary>
        internal static string Income(ChainNet.Node n) => n.usd > 0 ? !Gone && Laws.ComingUnder.Firm(n.id) != null ? Dated(n) : Income(n.usd) : null;

        /// <summary>
        /// A firm whose forecast starts from its last four quarters: a figure here that is a yearly pace, or of another year, says which,
        /// or the two would read as a fall.
        /// </summary>
        static string Dated(ChainNet.Node n)
        {
            string of = n.period ?? "";
            if (of.StartsWith("yearly pace", StringComparison.Ordinal)) return Dollars(n.usd) + " a year, by its pace" + of.Substring("yearly pace".Length);
            bool business = of.StartsWith("fiscal ", StringComparison.Ordinal);
            string digits = business ? of.Substring("fiscal ".Length) : of.Length >= 4 ? of.Substring(0, 4) : "";
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int year) || of.StartsWith("20", StringComparison.Ordinal) && of.Length > 4 && of[4] != ',') return Income(n.usd);
            if (business) return $"In its business year {year} {Dollars(n.usd)} came in";
            return year < (int)FrontierState.Today ? $"In {year} {Dollars(n.usd)} came in" : $"{Dollars(n.usd)} comes in a year, reckoned for {year}";
        }

        static string Income(double usd) => Gone ? $"In {ChainState.Net.Moments[ChainState.Net.Now].year} {Dollars(usd)} came in" : Dollars(usd) + " comes in a year";

        /// <summary>The one button: what is picked stops.</summary>
        internal static string Ask(ChainNet.Node n) => n != null && n.kind == "place" ? Gone ? "What if it had closed?" : "What if it closes?" : $"What if {(n != null && Many(n) ? "they" : "it")} {(Gone ? "had stopped" : n != null && Many(n) ? "stop" : "stops")}?";

        /// <summary>Said where nobody wrote down what a thing of the past stood on.</summary>
        internal static string Unknown(ChainNet.Node n) => Gone ? $"What {(Many(n) ? "they" : "it")} stood on in {ChainState.Net.Moments[ChainState.Net.Now].year} nobody wrote down." : "";

        /// <summary>What an ordinary business keeps: only what is beyond it is gold.</summary>
        internal const float Usual = 0.10f;

        /// <summary>
        /// Who gets the money: what is kept of each $100, or what more is spent; where nobody wrote that down what its people are paid.
        /// Null where neither is known. <paramref name="share"/>: how much of a bar that is.
        /// </summary>
        internal static string Kept(ChainNet.Node n, out float share)
        {
            share = 0;
            if (n.usd <= 0) return null;
            if (Math.Abs(n.kept) > 1e-9) return Kept(n.kept / n.usd, Many(n), out share);
            double wages = n.people * n.pay / 1e9 / n.usd;
            if (wages <= 0.005 || wages >= 1) return null;
            share = (float)wages;
            return $"${Whole(100 * wages)} of each $100 {(Gone ? "went" : "goes")} to its people";
        }

        static string Kept(double part, bool many, out float share)
        {
            share = Mathf.Clamp01((float)part);
            if (part < 0) return $"{(Gone ? "Spent" : many ? "Spend" : "Spends")} ${Whole(100 - 100 * part)} for each $100 that {(Gone ? "came" : "comes")} in";
            return $"{(Gone ? "Kept" : many ? "Keep" : "Keeps")} ${Whole(100 * part)} of each $100";
        }

        /// <summary>A land: some of what is made in it by name, and how much more there is.</summary>
        internal static string Here(int zone)
        {
            List<ChainNet.Node> all = In(zone);
            if (all.Count == 0) return Gone ? "Nobody wrote down what was made there then." : "Nothing in this picture is made here alone. Its people work in the trades you see.";
            StringBuilder s = new StringBuilder("Here: ");
            int named = Spoken(all.Count);
            for (int i = 0; i < named; i++) s.Append(i == 0 ? "" : i == all.Count - 1 ? " and " : ", ").Append(Call(all[i]));
            if (named < all.Count) s.Append(" and ").Append(all.Count - named).Append(" more");
            return s.Append('.').ToString();
        }

        /// <summary>Of so many things of a land so many are called by their names.</summary>
        static int Spoken(int things) => things <= 4 ? things : 3;

        /// <summary>The things of a land that are called by their names.</summary>
        internal static void Spoken(int zone, List<ChainNet.Node> into)
        {
            into.AddRange(In(zone));
            int named = Spoken(into.Count);
            into.RemoveRange(named, into.Count - named);
        }

        /// <summary>What is kept of each $100 by those made in a land of whom it is known, and what comes in to all of them.</summary>
        internal static string Kept(int zone, out string income, out float share, out bool gold)
        {
            double made = 0, of = 0, kept = 0, rich = 0;
            foreach (ChainNet.Node n in In(zone))
            {
                made += Math.Max(0, n.usd);
                if (n.usd <= 0 || Math.Abs(n.kept) < 1e-9) continue;
                of += n.usd;
                kept += n.kept;
                rich += n.gold;
            }

            income = made > 0 ? Income(made) : null;
            share = 0;
            gold = rich > 0 && kept > Usual * of;
            // said of a land only if it is known of most of what comes in there
            return of > 0.6 * made ? "Its firms " + Lower(Kept(kept / of, true, out share)) : null;
        }

        /// <summary>All that is made in a land in the year shown, the largest first.</summary>
        static List<ChainNet.Node> In(int zone)
        {
            List<ChainNet.Node> all = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (n.Here && n.Zone == zone) all.Add(n);
            }

            all.Sort((a, b) => a.Size != b.Size ? b.Size.CompareTo(a.Size) : a.Index.CompareTo(b.Index));
            return all;
        }

        // ---------------------------------------------------------------- why it is here

        /// <summary>What stands over the picked one, said over the line at its height; and what stands under it.</summary>
        internal static string Over(ChainNet.Node n) => $"All this {(Gone ? "stood" : "stands")} on {Call(n)}";

        internal static string Under(ChainNet.Node n) => $"{Upper(Call(n))} {(Gone ? "stood" : Many(n) ? "stand" : "stands")} on all this";

        /// <summary>The most reasons anyone reads, and how many there are if there can be.</summary>
        internal const int Most = 5;

        const int Few = 3;

        static readonly List<ChainNet.Link> down = new List<ChainNet.Link>(), up = new List<ChainNet.Link>(), rest = new List<ChainNet.Link>();

        /// <summary>
        /// The three to five links that explain what is picked, the highest first. Of one thing the best way down and the best way up
        /// and what is next to it; of a land what it takes from others, and what others take from it.
        /// </summary>
        internal static void Reasons(List<ChainNet.Link> into)
        {
            into.Clear();
            if (ChainState.Picked != null) Around(ChainState.Picked, into);
            else if (ChainState.Land >= 0) Across(ChainState.Land, into);
            into.Sort((a, b) => a.To.level != b.To.level ? b.To.level.CompareTo(a.To.level) : a.From.level != b.From.level ? b.From.level.CompareTo(a.From.level) : a.Index.CompareTo(b.Index));
        }

        static void Around(ChainNet.Node of, List<ChainNet.Link> into)
        {
            bool Below(ChainNet.Node n) => n != of && ChainState.Cause[n.Index] > 0;
            bool Above(ChainNet.Node n) => n != of && ChainState.Effect[n.Index] > 0;
            down.Clear();
            up.Clear();
            foreach (ChainNet.Link l in ChainState.Chain)
            {
                if (Below(l.From) && (l.To == of || Below(l.To))) down.Add(l);
                if (Above(l.To) && (l.From == of || Above(l.From))) up.Add(l);
            }

            List<ChainNet.Link> under = On(of, true, down, 1).way, over = On(of, false, up, 1).way;
            for (int i = 0; i < over.Count && i < (under.Count > 0 ? 2 : 3); i++) into.Add(over[i]);
            for (int i = 0; i < under.Count && i < 3; i++) into.Add(under[i]);

            // then what is next to it, then what is further off; what would only say again what is said already where there is nothing else
            rest.Clear();
            foreach (ChainNet.Link l in down) if (l.To == of) rest.Add(l);
            foreach (ChainNet.Link l in up) if (l.From == of) rest.Add(l);
            int near = rest.Count;
            rest.AddRange(down);
            rest.AddRange(up);
            for (int far = 0; far < 18; far++)
            {
                bool other = far < 9;
                for (int i = 0; i < rest.Count && into.Count < (other ? Most : Few); i++)
                {
                    if ((far % 9 == 0 ? i < near : Math.Max(ChainState.Away[rest[i].from], ChainState.Away[rest[i].to]) == far % 9) && !into.Contains(rest[i]) && !(other && Told(rest[i], into))) into.Add(rest[i]);
                }
            }
        }

        /// <summary>One of them gives the same because.</summary>
        static bool Told(ChainNet.Link l, List<ChainNet.Link> among)
        {
            for (int i = 0; i < among.Count; i++)
            {
                if (!string.IsNullOrEmpty(l.why) && among[i].why == l.why) return true;
            }

            return false;
        }

        /// <summary>The way on along lit links that tells most: how hard each is to go round, the first most.</summary>
        static (float worth, List<ChainNet.Link> way) On(ChainNet.Node from, bool falls, List<ChainNet.Link> among, float counts)
        {
            float best = 0;
            List<ChainNet.Link> way = new List<ChainNet.Link>();
            if (counts < 0.004f) return (0, way);
            for (int i = 0; i < among.Count; i++)
            {
                ChainNet.Link l = among[i];
                if (l == null || (falls ? l.To : l.From) != from) continue;
                among[i] = null; // no link twice on one way
                (float worth, List<ChainNet.Link> then) = On(falls ? l.From : l.To, falls, among, 0.5f * counts);
                among[i] = l;
                worth += counts * (l.Gate + 0.02f);
                if (worth <= best + 1e-6f) continue;
                best = worth;
                way = then;
                way.Insert(0, l);
            }

            return (best, way);
        }

        static void Across(int zone, List<ChainNet.Link> into)
        {
            down.Clear();
            up.Clear();
            foreach (ChainNet.Link l in ChainState.Chain) (l.To.Zone == zone && l.From.Zone != zone ? down : up).Add(l);
            // three of each side, first those that tell of another thing each time; the same because twice only where there is nothing else
            int takes = 0, gives = 0;
            for (int pass = 0; pass < 4; pass++)
            {
                int most = pass < 2 ? 3 : Most, kept = pass < 2 ? Math.Min(2, up.Count) : 0, all = pass < 3 ? Most : Few;
                foreach (ChainNet.Link l in down) takes += Tell(l, takes < most && into.Count < all - Math.Max(0, kept - gives), pass, into);
                foreach (ChainNet.Link l in up) gives += Tell(l, gives < most && into.Count < all, pass, into);
            }
        }

        static int Tell(ChainNet.Link l, bool room, int pass, List<ChainNet.Link> into)
        {
            if (!room || into.Contains(l) || pass < 3 && Told(l, into)) return 0;
            for (int i = 0; pass == 0 && i < into.Count; i++)
            {
                if (into[i].From == l.From || into[i].To == l.To) return 0;
            }

            into.Add(l);
            return 1;
        }

        /// <summary>"NVIDIA needs TSMC"; seen from a land "NVIDIA needs Taiwan's TSMC", "Taiwan needs Europe's ASML".</summary>
        internal static string Head(ChainNet.Link l, int land = -1)
        {
            string from = Call(l.From);
            if (land >= 0 && l.From.Zone >= 0 && !from.StartsWith("the ", StringComparison.Ordinal)) from = $"{Country(l.From.Zone)}'s {from}";
            bool own = land >= 0 && l.To.Zone == land;
            return $"{Upper(own ? Country(land) : Call(l.To))} {(Gone ? "needed" : !own && Many(l.To) ? "need" : "needs")} {from}";
        }

        /// <summary>
        /// Why: the link's own sentence, or null. One that was reckoned from a whole trade and names a third firm speaks of that firm,
        /// not of these two.
        /// </summary>
        internal static string Because(ChainNet.Link l)
        {
            if (string.IsNullOrEmpty(l.why)) return null;
            if (l.basis != "derived") return l.why;
            string from = Call(l.From), to = Call(l.To);
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (n.kind == "company" && n.Here && n != l.From && n != l.To && Names(l.why, Call(n)) && !Names(from, Call(n)) && !Names(to, Call(n))) return null;
            }

            return l.why;
        }

        /// <summary>A text holds a name as a word of its own.</summary>
        static bool Names(string text, string name)
        {
            for (int at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
            {
                int end = at + name.Length;
                if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end == text.Length || !char.IsLetterOrDigit(text[end]))) return true;
            }

            return false;
        }

        /// <summary>How long it would take to go round it, in words.</summary>
        public static string Wait(float months) =>
            months < 1.5f ? "replaced within weeks" : months < 21 ? $"\u2248 {Mathf.RoundToInt(months)} months to replace half" : $"\u2248 {Mathf.RoundToInt(months / 12)} years to replace half";

        // ---------------------------------------------------------------- what else is known

        /// <summary>Who opens and closes a gate and is no land of the map.</summary>
        static readonly Dictionary<string, string> Keepers = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["fed"] = "The Federal Reserve", ["pboc"] = "China's central bank", ["ecb"] = "Europe's central bank", ["boe"] = "The Bank of England", ["boj"] = "Japan's central bank",
            ["netherlands"] = "The Netherlands"
        };

        /// <summary>What a hold on a thing is: not every one of them closes it.</summary>
        static readonly Dictionary<string, string> Holds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["export control"] = "Who can close it", ["strait"] = "Who can close it", ["sanction"] = "Who can cut it off", ["licence"] = "Who has a say in it", ["golden share"] = "Who has a say in it",
            ["tariff"] = "Who taxes it", ["subsidy"] = "Who pays for it besides", ["antitrust"] = "Who holds it back", ["patent"] = "Who shields it", ["interest rate"] = "Who sets its price"
        };

        /// <summary>How much of it someone must be able to do alone to be said to decide.</summary>
        const float Alone = 0.5f;

        /// <summary>
        /// What there is beyond the reasons: who decides, who has a hold on it, what could stand in for it, between whom no sum is
        /// known, and where the numbers come from; each only if there is something to say.
        /// </summary>
        internal static void More(ChainNet.Node n, List<(string head, string text)> into)
        {
            into.Clear();
            ChainNet net = ChainState.Net;
            if (net.Today && Decides(net, n) is string who) into.Add(("Who decides", who));
            ChainNet.Gate held = null;
            foreach (ChainNet.Gate g in net.Today ? net.Gates : Array.Empty<ChainNet.Gate>())
            {
                if (g.node == n.Index && !string.IsNullOrEmpty(g.what) && (held == null || g.strength > held.strength)) held = g;
            }

            if (held != null) into.Add((Holds.TryGetValue(held.kind ?? "", out string hold) ? hold : "Who has a say in it", $"{(held.Zone >= 0 ? Upper(Country(held.Zone)) : Keepers.TryGetValue(held.by, out string by) ? by : Upper(held.by))}: {held.what}."));
            ChainNet.Link hard = null;
            foreach (ChainNet.Link l in n.Feeds)
            {
                if (!string.IsNullOrEmpty(l.others) && ChainState.Sure(l) && (hard == null || l.Gate > hard.Gate)) hard = l;
            }

            if (hard != null) into.Add(("Who or what could stand in", Upper(hard.others) + "."));
            if (Plain(n) is string plain) into.Add(("What nobody writes down", plain));
            if (Thin() is string thin) into.Add(("Where no sum is known", thin));
            if (!string.IsNullOrEmpty(n.source)) into.Add(("Where this comes from", n.source + ". Whatever carries \u2248 is judged."));
        }

        /// <summary>What it needs as nearly everyone does has no limb of its own (<see cref="ChainNet.Node.Daily"/>): "Shops need electricity, phone networks and banks too."</summary>
        static string Plain(ChainNet.Node n)
        {
            if (n.Daily.Count == 0) return null;
            List<ChainNet.Link> most = new List<ChainNet.Link>(n.Daily);
            most.Sort((a, b) => b.need.CompareTo(a.need));
            StringBuilder s = new StringBuilder(Head(most[0]));
            int all = Mathf.Min(most.Count, 4);
            for (int i = 1; i < all; i++) s.Append(i == all - 1 ? " and " : ", ").Append(Call(most[i].From));
            return s.Append(" too.").ToString();
        }

        /// <summary>
        /// A stream is as thick as the money in it. Those that light up and of which nobody wrote down a sum run as thin as a stream can
        /// be, and here it says which; of people, water and a strait nobody expects one.
        /// </summary>
        static string Thin()
        {
            StringBuilder s = null;
            int all = 0;
            foreach (ChainNet.Link l in ChainState.Chain)
            {
                if (l.Size > 0 || l.From.kind != "company" && l.From.Size <= 0 && l.From.kind != "good" || l.From.id == "water" || l.From.id == "farmland") continue;
                if (++all > 3) continue;
                s ??= new StringBuilder();
                string pair = $"{Call(l.From)} for {Call(l.To)}";
                s.Append(all == 1 ? Upper(pair) : ", " + pair);
            }

            return s == null ? null : s.Append(all > 3 ? $" and {all - 3} more" : "").Append(all > 1 ? ". Their streams are drawn thinnest." : ". That stream is drawn thinnest.").ToString();
        }

        /// <summary>Whoever can decide most of it alone, and what.</summary>
        static string Decides(ChainNet net, ChainNet.Node n)
        {
            ChainNet.Holder who = null;
            ChainNet.Steer what = null;
            foreach (ChainNet.Holder h in net.Holders)
            {
                foreach (ChainNet.Steer s in h.steers ?? Array.Empty<ChainNet.Steer>())
                {
                    if (s.alone < Alone || string.IsNullOrEmpty(s.decides) || Array.IndexOf(s.on, n.Index) < 0 || what != null && s.alone <= what.alone) continue;
                    who = h;
                    what = s;
                }
            }

            if (what == null) return null;
            // "The board of NVIDIA: who leads NVIDIA. It took ..."
            string says = what.decides;
            int colon = says.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0) says = says.Substring(0, colon) + ". " + Upper(says.Substring(colon + 2));
            return $"{(string.IsNullOrEmpty(what.by) ? who.name : what.by)}: {Lower(says)}";
        }

        // ---------------------------------------------------------------- numbers

        /// <summary>"$57.7B" for billions of dollars.</summary>
        public static string Billions(double bn) => FrontierLaw.Money(bn * 1e9, 3);

        /// <summary>Billions of dollars in words: "$156 billion", "$1.2 trillion", "$46 million".</summary>
        internal static string Dollars(double bn)
        {
            bn = Math.Abs(bn);
            return bn >= 999.5 ? "$" + Figures(bn / 1000, 2) + " trillion" : bn >= 0.9995 ? "$" + Figures(bn, bn >= 100 ? 3 : 2) + " billion" : "$" + Figures(bn * 1000, 2) + " million";
        }

        /// <summary>"91,000", "1.4 million", "3 billion".</summary>
        internal static string Count(double n) => n >= 9.95e8 ? Figures(n / 1e9, 2) + " billion" : n >= 9.95e5 ? Figures(n / 1e6, 2) + " million" : Figures(n, 2);

        /// <summary>A number with so many figures that count.</summary>
        static string Figures(double v, int figures)
        {
            if (v <= 0) return "0";
            double unit = Math.Pow(10, Math.Floor(Math.Log10(v)) - figures + 1);
            v = Math.Round(v / unit) * unit;
            return v.ToString(unit >= 0.999 ? "#,0" : "0.##", CultureInfo.InvariantCulture);
        }

        static string Whole(double v) => Math.Round(v).ToString("0", CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- the past

        /// <summary>What does not only take an ending.</summary>
        static readonly Dictionary<string, string> Bent = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["feed"] = "fed", ["run"] = "ran", ["build"] = "built", ["give"] = "gave", ["send"] = "sent", ["make"] = "made", ["grow"] = "grew", ["drive"] = "drove", ["sell"] = "sold",
            ["come"] = "came", ["bring"] = "brought", ["lose"] = "lost", ["hold"] = "held", ["do"] = "did", ["does"] = "did", ["put"] = "put", ["draw"] = "drew", ["keep"] = "kept", ["is"] = "was",
            ["are"] = "were", ["split"] = "split", ["have"] = "had", ["has"] = "had", ["light"] = "lit", ["buy"] = "bought", ["take"] = "took", ["write"] = "wrote", ["teach"] = "taught",
            ["free"] = "freed", ["signal"] = "signalled", ["ship"] = "shipped", ["spin"] = "spun", ["lend"] = "lent", ["pay"] = "paid", ["get"] = "got", ["go"] = "went", ["let"] = "let", ["cut"] = "cut"
        };

        /// <summary>Those that also stand further on ("pumps, refines and sells"): there a word may as well be a thing, so only these turn.</summary>
        static readonly HashSet<string> Also = new HashSet<string>(StringComparer.Ordinal)
        {
            "refines", "sells", "sell", "grows", "sends", "owns", "heats", "feeds", "loses", "serves", "leases", "load", "mend", "signal", "runs", "run", "do", "does", "need", "needs", "steer", "steers", "talks", "talk",
            "build", "builds", "print", "have", "makes", "keeps", "buys", "pumps", "carries", "holds", "is"
        };

        /// <summary>Verbs further on in what a trade does.</summary>
        static readonly HashSet<string> Further = new HashSet<string>(StringComparer.Ordinal) { "wires", "runs", "answers", "draws", "codes", "trains", "tests" };

        /// <summary>What many do, where the file says it of one: "Run phones", and not "Runs".</summary>
        static string Both(string does)
        {
            string[] words = does.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i].TrimEnd(',');
                if (i > 0 && !Further.Contains(word) || !word.EndsWith("s", StringComparison.Ordinal) || word.EndsWith("ss", StringComparison.Ordinal)) continue;
                string many = word == "is" ? "are" : word == "has" ? "have" : word == "does" ? "do" : word.EndsWith("ies", StringComparison.Ordinal) ? word.Substring(0, word.Length - 3) + "y" : word.Substring(0, word.Length - 1);
                words[i] = many + words[i].Substring(word.Length);
            }

            return string.Join(" ", words);
        }

        /// <summary>What a thing did: the first word turns, and what follows after "and", a comma, "that" or "which" where it is surely a verb.</summary>
        internal static string Was(string does)
        {
            string[] words = does.Split(' ');
            bool next = true;
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i].TrimEnd(','), stop = words[i].Substring(word.Length);
                bool turn = i == 0 || next && Also.Contains(word);
                next = stop.Length > 0 || word == "and" || word == "that" || word == "which" || i > 0 && word == "others" && words[i - 1] == "that";
                if (turn) words[i] = Turned(word) + stop;
            }

            return string.Join(" ", words);
        }

        static string Turned(string verb)
        {
            if (Bent.TryGetValue(verb, out string own)) return own;
            string root = verb.EndsWith("ies", StringComparison.Ordinal) ? verb.Substring(0, verb.Length - 3) + "y" : verb.EndsWith("s", StringComparison.Ordinal) && !verb.EndsWith("ss", StringComparison.Ordinal) ? verb.Substring(0, verb.Length - 1) : verb;
            if (Bent.TryGetValue(root, out own)) return own;
            if (root.EndsWith("e", StringComparison.Ordinal)) return root + "d";
            return root.Length > 1 && root[root.Length - 1] == 'y' && "aeiou".IndexOf(root[root.Length - 2]) < 0 ? root.Substring(0, root.Length - 1) + "ied" : root + "ed";
        }
    }
}
