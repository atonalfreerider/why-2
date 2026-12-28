using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Why.Frontier
{
    /// <summary>What is said of the pushes, made by rule from the file: which way one comes, whom it lifts and sinks, how fast it goes, what a moat is worth against it. Main thread.</summary>
    internal static class ChainShiftWords
    {
        /// <summary>How one speaks of a push in the middle of a line: "pushed up by: AI at work".</summary>
        static readonly Dictionary<string, string> Calls = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["ai-work"] = "AI at work", ["ai-money"] = "AI's money", ["chips-cut"] = "chips kept from China", ["tariffs"] = "tariffs", ["weapons"] = "money for weapons",
            ["older"] = "more old people", ["births"] = "fewer births", ["slimming"] = "slimming drugs", ["sun"] = "sun and batteries", ["electric-cars"] = "electric cars",
            ["heat"] = "water and heat", ["hormuz"] = "the war at Hormuz"
        };

        /// <summary>Pieces of the file that do not read well on a large line, and what is said for them.</summary>
        static readonly (string from, string says)[] Rewordings =
        {
            ("A weekly prick ", "A weekly shot "), ("halls full of chips for AI", "data centres for AI"), ("halls full of computers", "data centres"), ("halls for AI", "data centres for AI"),
            ("The narrow road of a fifth of the world's oil is a war zone.", "A fifth of the world's oil passes this strait, and it is a war zone.")
        };

        /// <summary>
        /// The file tells the pace of each push in two or three numbers; one is enough. Each line stands beside the piece of the file it
        /// was taken from: when that is no longer there, the file has newer numbers and speaks itself.
        /// </summary>
        static readonly Dictionary<string, (string from, string says)> Paces = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
        {
            ["ai-work"] = ("$33bn in 2025, $177bn in 2026", "Firms spend five times as much on AI as a year ago."),
            ["ai-money"] = ("$957bn in 2026, up 106%", "$957 billion in 2026, twice as much as the year before."),
            ["chips-cut"] = ("sold five times as much in the year to September 2026 as in 2025", "China's memory maker CXMT sells five times as much as in 2025."),
            ["tariffs"] = ("2.5% in January 2025, 27% in April 2025, 11% in December 2026", "America's average tariff is 11%, four times that of January 2025."),
            ["weapons"] = ("2.9% more after rising prices", "2.9% more in 2025, after rising prices."),
            ["older"] = ("10.4% in 2025", "One person in ten is over 65, and the share grows each year."),
            ["births"] = ("2.28 children a woman in 2020, 2.19 in 2024", "2.19 children a woman in 2024, and falling."),
            ["slimming"] = ("12.4% of American adults took them to lose weight in 2025, 5.8% in early 2024", "Twice as many Americans take them as in early 2024."),
            ["sun"] = ("30% more sun power in 2025", "30% more power from the sun in 2025."),
            ["electric-cars"] = ("sales grew only 7.6% in the third quarter of 2026", "It goes more slowly now: 7.6% more in the third quarter of 2026."),
            ["heat"] = ("all eleven warmest years since 1850 fall between 2015 and 2025", "The eleven warmest years since 1850 all came after 2014."),
            ["hormuz"] = ("21.6m barrels a day before the war, 5.1m in spring, 11.8m in November", "Little more than half as much oil passes as before the war.")
        };

        /// <summary>
        /// The same for the pushes of the past: one change, inside the years of the push, and whose it is where that is not America. Each
        /// line beside the number of the file it was taken from.
        /// </summary>
        static readonly (string from, string says)[] Numbers =
        {
            ("12 to 68 of 100 homes in 19 years", "From 12 to 68 of 100 homes"), ("farm income up over 230%", "Farm income more than tripled"), ("6% of output lost in a typical country", "America lost 1.5% of its output"),
            ("imports down by two thirds in four years", "Imports fell by two thirds, mostly from the slump"), ("over 40% of US output in 1944", "Over 40% of all America made, in 1944"), ("one million tons left", "One million tons left"),
            ("$5.86 to $0.16 a ton", "Loading a ton: from $5.86 to 16 cents"), ("$25bn planned, $114bn spent", "$114 billion spent on roads"), ("a top not passed until 2018", "9.6 million barrels a day, not passed until 2018"),
            ("$3 a barrel in 1973, $39.50 in 1980", "From $3 to $39.50 a barrel"), ("eight years shut", "Eight years shut"), ("8 to 51 of 100 homes", "From 8 to 51 of 100 homes"), ("0.8 to 43 of 100 people", "From under 1 to 43 of 100 people"),
            ("10% to 21% of a fast growing output", "China's sales abroad: from 10% to 21% of its output"), ("one firm of over 1,000,000 people became eight", "One firm became eight"), ("over $35 to below $10 a barrel", "From over $35 to under $10 a barrel"),
            ("$20bn of damage", "$20 billion of damage"), ("sales abroad rose from 21% to 33% of its output", "China's sales abroad: from 21% to 33% of its output"), ("0 to 1.31 billion a year", "1.3 billion sold in 2015"),
            ("4% to 24% of US gas", "From 4% to 24% of America's gas"), ("$0 to $7.9bn a year by 2015", "Amazon alone: from $0 to $7.9 billion a year"), ("a third to almost nothing", "From a third of Japan's electricity to almost none"),
            ("7% to 38% of the corn, 2001 to 2018", "38% of the corn by 2018, three years later"), ("64% of the land in drought, $30bn lost", "$30 billion lost"), ("$957bn in one year", "$957 billion spent in one year"),
            ("$3.24 to $40.34 for the same heat", "From $3 to $40 for the same gas"), ("2.5% to 27% to 11%", "America's average tariff: from 2.5% to 11%"), ("21.6m to 5.1m barrels a day", "From 21.6 to 5.1 million barrels a day"),
            ("$0.74 to $0.12 a watt", "From 74 to 12 cents a watt")
        };

        /// <summary>Those of whose name one says "they".</summary>
        static readonly HashSet<string> Several = new HashSet<string>(StringComparer.Ordinal) { "tariffs", "weapons", "older", "births", "slimming", "sun", "electric-cars", "heat" };

        /// <summary>So many letters go on two lines of a phone. Right under them stands the ring: a longer sentence is set smaller.</summary>
        const int TwoLines = 86;

        static string Say(string plain, string bright)
        {
            string size = ScreenLayout.IsPortrait && bright.Length > TwoLines ? $"<size={100 * TwoLines / bright.Length}%>" : "";
            return $"{plain}\n<b><cspace=-0.04em><color=#FFFFFF>{size}{bright}</color></cspace></b>";
        }

        static string Reworded(string s)
        {
            foreach ((string from, string says) in Rewordings) s = s.Replace(from, says);
            return s;
        }

        static string Upper(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>"America" or "China": whose rule it is. The chain of the past is America's.</summary>
        internal static string HandOf(ChainField.Push p) => p.name.StartsWith("China", StringComparison.Ordinal) ? "China" : "America";

        /// <summary>It moved another land, and nothing in the tree of the past, which is America's.</summary>
        internal static bool Abroad(ChainField.Push p) => p.to < Last && p.name.EndsWith("in Japan", StringComparison.Ordinal);

        internal static string Call(ChainField.Push p) => p.id != null && Calls.TryGetValue(p.id, out string own) ? own : p.name;

        /// <summary>"Technology, from above, since 2022".</summary>
        internal static string Side(ChainField.Push p)
        {
            if (p == ChainShift.Year) return "";
            string from = p.FromAbove ? "Technology, from above" : p.FromBelow ? "The environment, from below" : $"A rule, by {HandOf(p)}'s hand";
            if (p.since > 0) return $"{from}, since {p.since}";
            if (p.when != null && p.when.Length > 1 && p.when[1] >= Last && p.when[0] < Last) return $"{from}, since {p.when[0]}";
            return p.when == null || p.when.Length == 0 ? from : p.when.Length > 1 && p.when[1] != p.when[0] ? $"{from}, {p.when[0]} to {p.when[1]}" : $"{from}, {p.when[0]}";
        }

        /// <summary>The year the last of the trees stands for: today.</summary>
        static int Last => ChainState.Net.Moments[ChainState.Net.Moments.Count - 1].year;

        /// <summary>How fast it goes; of the past the number that shows it, unless the line over it has that already.</summary>
        internal static string Pace(ChainField.Push p)
        {
            if (p == ChainShift.Year) return "Whoever grows more slowly than the whole loses ground, even while growing.";
            if (string.IsNullOrEmpty(p.speed)) return Says(p.did, Number(p)) ? "" : Number(p);
            if (p.id != null && Paces.TryGetValue(p.id, out (string from, string says) own) && p.speed.IndexOf(own.from, StringComparison.Ordinal) >= 0) return own.says;
            int end = p.speed.IndexOf(';');
            return Upper(end > 0 ? p.speed.Substring(0, end) : p.speed) + ".";
        }

        /// <summary>Whether a line already names one of the numbers of another.</summary>
        static bool Says(string line, string number)
        {
            foreach (string word in number.Split(' '))
            {
                string one = word.Trim('.', ',', ':');
                bool counts = one.Length > 0 && (char.IsDigit(one[one.Length - 1]) || one.EndsWith("%", StringComparison.Ordinal)) || one == "eight" || one == "Eight" || one == "third";
                if (counts && line.IndexOf(one, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }

            return false;
        }

        /// <summary>The one number of a push of the past.</summary>
        internal static string Number(ChainField.Push p)
        {
            if (string.IsNullOrEmpty(p.number)) return "";
            foreach ((string from, string says) in Numbers)
            {
                if (p.number.IndexOf(from, StringComparison.Ordinal) >= 0) return says;
            }

            int end = p.number.IndexOf(';');
            return Upper(end > 0 ? p.number.Substring(0, end) : p.number);
        }

        /// <summary>The two lines at the top left while someone holds a push: its name, and what happens.</summary>
        internal static string Head(ChainField.Push p) => p == ChainShift.Year ? Say(p.name, $"\u2248 {Round(ChainShift.Moves.moved, 100)} of {Round(ChainShift.Moves.all, 1000)} plates changed their place.") : Say(p.name, Reworded(string.IsNullOrEmpty(p.says) ? p.did : p.says));

        static string Round(float x, int to) => (to * Math.Round(x / to)).ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>The two lines while one goes by.</summary>
        internal static string Weather(ChainField.Push p)
        {
            StringBuilder s = new StringBuilder();
            // two firms nobody has heard of: what they are says more
            string up = p.id == "chips-cut" ? "China's own chip makers" : Some(p, true, 2), down = Some(p, false, 2);
            bool many = p.id != null && Several.Contains(p.id), holds = ChainShift.HoldsBack(p);
            string they = many ? "they" : "it", sink = holds ? many ? "hold back" : "holds back" : many ? "sink" : "sinks";
            if (up != null) s.Append(Upper(they)).Append(many ? " lift " : " lifts ").Append(up);
            if (down != null) s.Append(up != null ? ", " + they : Upper(they)).Append(' ').Append(sink).Append(' ').Append(down);
            return Say(p.name + ".", s.Append('.').ToString());
        }

        /// <summary>"What moved it, 1955 to 1980"; the last of the years is today.</summary>
        internal static string Title(int from, int to) => $"What moved it, {from} to {(to == Last ? "today" : to.ToString())}";

        /// <summary>"1973  Oil cut off, twice", the year less bright than the name.</summary>
        internal static string Dated(ChainField.Push p) => $"<color=#{UiFactory.Hex(UI.FrontierUi.Quiet)}>{ChainShift.When(p)}</color>  {p.name}";

        /// <summary>The tree of today is not the tree of the year before it grown on: said while it comes.</summary>
        internal static string Widens(int from) => $"Until {from} this was America alone.\nFrom here on it is the whole world.";

        /// <summary>What came of a step: "Oil and phone networks won most, food makers and farmers lost most."</summary>
        internal static string Outcome()
        {
            string up = And(ChainShift.Outcome.Up), down = And(ChainShift.Outcome.Down);
            return up == null && down == null ? "" : up == null ? Upper(down) + " lost most." : down == null ? Upper(up) + " won most." : $"{Upper(up)} won most,\n{down} lost most.";
        }

        /// <summary>What had many leaves before, and is not in the tree of the later year because nobody has counted it there.</summary>
        internal static string Uncounted(int year)
        {
            // each word once, and not the word the sentence over it has just named (two things may go by one)
            HashSet<string> named = new HashSet<string>(StringComparer.Ordinal);
            foreach (ChainNet.Node[] of in new[] { ChainShift.Outcome.Up, ChainShift.Outcome.Down })
            {
                foreach (ChainNet.Node n in of) named.Add(ChainWords.Call(ChainShift.Known(n)));
            }

            List<ChainNet.Node> left = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in ChainShift.Uncounted)
            {
                if (named.Add(ChainWords.Call(ChainShift.Known(n)))) left.Add(n);
            }

            string all = And(left);
            return all == null ? "" : $"Not counted in {year}: {all}.";
        }

        /// <summary>Of a push that reaches nobody in the tree that is shown: whom it did move.</summary>
        internal static string Nobody(ChainField.Push p)
        {
            List<string> names = new List<string>();
            foreach (ChainNet.Node[] of in new[] { p.Up, p.Down })
            {
                foreach (ChainNet.Node n in of) names.Add(ChainWords.Call(n));
            }

            foreach (string[] of in new[] { p.upNames, p.downNames })
            {
                foreach (string n in of) names.Add(n);
            }

            if (names.Count > 3) names.RemoveRange(3, names.Count - 3);
            if (names.Count == 0) return "";
            // a past tree may have a coal and a gas of its own: it must be said whose these were
            if (!ChainState.Net.Today && Abroad(p)) return $"It moved Japan's {And(names)}.\nThis tree is America's.";
            return $"Those it moved do not stand in this tree: {string.Join(", ", names)}.";
        }

        static readonly List<ChainNet.Node> whom = new List<ChainNet.Node>();

        /// <summary>"oil and gold", or null.</summary>
        static string Some(ChainField.Push p, bool lifts, int most)
        {
            ChainShift.Named(p, lifts, whom);
            return And(whom.GetRange(0, Math.Min(most, whom.Count)));
        }

        static string And(IReadOnlyList<ChainNet.Node> of)
        {
            if (of.Count == 0) return null;
            List<string> names = new List<string>();
            foreach (ChainNet.Node n in of) names.Add(ChainWords.Call(ChainShift.Known(n)));
            return And(names);
        }

        static string And(List<string> names)
        {
            // "games, phones and PCs"
            int pair = names.FindIndex(n => n.Contains(" and "));
            if (pair < 0) return names.Count > 1 ? string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1] : names[0];
            names.Add(names[pair]);
            names.RemoveAt(pair);
            return string.Join(", ", names);
        }

        /// <summary>
        /// No moat holds off a push of the ground: said of one from below that sinks somebody behind a deep moat; else null. How deep one is
        /// is judged, and known for today only.
        /// </summary>
        internal static string Moat(ChainField.Push p)
        {
            if (!p.FromBelow || ChainField.Now == null || !ChainState.Net.Today || p.since <= 0) return null;
            ChainNet.Node best = null;
            float years = 0;
            foreach (ChainNet.Node n in p.Down)
            {
                ChainField.Moat m = n.Here ? ChainField.Now.Of(n) : null;
                if (m == null || !m.IsDeep || m.years <= years || n.kind == "place") continue;
                (best, years) = (n, m.years);
            }

            if (best == null) return null;
            return $"{Upper(ChainWords.Call(best))} {(ChainWords.Many(best) ? "have" : "has")} a deep moat, \u2248 {Math.Round(years)} years.{(ScreenLayout.IsPortrait ? " " : "\n")}No moat holds this off.";
        }
    }
}
