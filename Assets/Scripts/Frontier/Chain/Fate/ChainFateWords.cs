using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What is said of one thing, or of two side by side, while one looks ahead; made anew only when it says something new. Main thread.</summary>
    internal static class ChainFateWords
    {
        /// <summary>The words that stand by one thing.</summary>
        internal sealed class Of
        {
            /// <summary>Its name; how deep its moat is; what stands under both of its crowns.</summary>
            public string Name = "", Moat = "", Today = "", Then = "";

            /// <summary>
            /// Over the field how large one in ten of them got, or what the single future is that plays (a bar where the line may break); under it
            /// how many were gone, or of trades smaller; what wears its moat.
            /// </summary>
            public string High = "", Gone = "", Wears = "";

            // the same while no single future plays
            internal string ThenAll = "", HighAll = "", GoneAll = "";
        }

        internal static readonly Of First = new Of(), Second = new Of();

        /// <summary>The sentence at the top left; who is like it, and where that was counted; what one leaf is.</summary>
        internal static string Sentence { get; private set; }

        internal static string Source { get; private set; } = "";

        /// <summary>The same where there is little room.</summary>
        internal static string Brief { get; private set; } = "";

        /// <summary>Only where it was counted, where there is room for nothing else.</summary>
        internal static string From { get; private set; } = "";

        internal static string Leaf { get; private set; }

        /// <summary>Raised to a new number when any of it changed.</summary>
        internal static int Version { get; private set; }

        static ChainFateStage.Thing a, b;
        static int years = -1, played = -1;

        internal const string Rule = "The surer a plate, the more solid it is.", Ahead = Rule + " Dotted: today's edge.";

        /// <summary>In a year of the past.</summary>
        internal static readonly string Past = Say("The odds were counted from today on.", "Come back to today to look ahead.");

        /// <summary>The same for all while one has not yet looked ahead.</summary>
        internal static readonly string Today = Say("Today every plate is there.", "How sure is it in ten years?");

        internal static string Say(string plain, string bright) => $"{plain}\n<b><cspace=-0.04em><color=#FFFFFF>{bright}</color></cspace></b>";

        /// <summary>Looks whether there is anything new to say.</summary>
        internal static void Tick()
        {
            int now = ChainFate.Nearest(ChainFate.Years);
            if (now == 0 && ChainFate.Years > 0.05f) now = 1;
            if (a != ChainFateStage.First || b != ChainFateStage.Second || years != now)
            {
                (a, b, years) = (ChainFateStage.First, ChainFateStage.Second, now);
                Tell();
                Version++;
            }

            // a single future: its words change with every tenth it grows or shrinks, and with every year
            ChainFatePlay play = ChainFateStage.Play;
            int now1 = !play.Speaks ? -1 : 1000 * Mathf.FloorToInt(play.Year + 0.001f) + (play.Gone ? 999 : Mathf.RoundToInt(10 * play.Size));
            if (now1 == played) return;
            played = now1;
            Story();
            Version++;
        }

        static void Tell()
        {
            if (a == null) return;
            Tell(First, a);
            if (b != null) Tell(Second, b);
            Leaf = b == null ? a.Usd <= 0 ? "Nobody has counted its money: the crown stands for today." : $"One plate is {Worth(a.Each)}{(a.Other == null ? ChainFate.Sells(a.Fate) ? " of sales a year" : " that stays there in a year" : a.Person ? " of pay a year" : " a year, by what it buys there")}" :
                a.Usd <= 0 || b.Usd <= 0 ? "Not all of their money was counted: the crowns stand for today." :
                a.Each == b.Each ? $"One plate is {Worth(a.Each)} a year" : $"One plate is {Worth(a.Each)} a year at the left, {Worth(b.Each)} at the right";
            From = "Counted from " + Counted(a, false) + (b == null || Kin(a) == Kin(b) ? "" : " and " + Counted(b, false)) + ".";
            Brief = (b == null ? Like(a).Replace(" a year, ", " a year,\n") : "") + From;
            Source = b == null ? Like(a) + "Counted from " + Counted(a, true) + "." : (Moats ? "Of firms of every size \u2248 15 of 100 behind a deep moat are gone or bought in ten years, \u2248 29 without one.\n" : "") + Brief;
            Sentence = years == 0 ? Today : b == null ? One(a) + Laws.ComingUnder.Line(a.Node, Name(a), years) : Say(Rule, "Whose plates are surer?");
            played = -1;
            Story();
        }

        /// <summary>One of the two has a deep moat and the other none. What such a moat did was counted over firms of all sizes, not over those like these two (build_field.py).</summary>
        static bool Moats => years == ChainFate.Last && a.Fate.like != null && b.Fate.like != null && a.Fate.like.deep != b.Fate.like.deep;

        /// <summary>Things whose futures were counted from the same others: firms, trades, lands, people, and trades that make goods.</summary>
        static int Kin(ChainFateStage.Thing t) => t.Other != null ? t.Person ? 3 : 2 : t.Node.kind == "company" ? 0 : t.Node.kind == "good" ? 4 : 1;

        /// <summary>Where that was counted; alone there is room for who wrote it down.</summary>
        static string Counted(ChainFateStage.Thing t, bool alone) => Kin(t) switch
        {
            0 => "what became of 5,900 American firms, 2010 to 2025" + (alone ? " (their reports to the US SEC)" : ""),
            1 => "how 25 American trades changed since 1947, after rising prices" + (alone ? " (US Bureau of Economic Analysis)" : ""),
            4 => "how the 6 American trades that make goods changed since 1947, after rising prices" + (alone ? " (US Bureau of Economic Analysis)" : ""),
            2 => ChainFateOthers.Worlds + " worlds this app works out" + (alone ? " from how incomes have swung since 1950 (Maddison Project, World Bank)" : ""),
            _ => ChainFateOthers.Lives.ToString("#,0", CultureInfo.InvariantCulture) + " American lives this app works out" + (alone ? " from measured pay, layoffs and illness (BLS, US Treasury)" : "")
        };

        static void Tell(Of w, ChainFateStage.Thing t)
        {
            w.Name = Name(t);
            w.Moat = t.Moat == null ? "" : t.Other != null && !t.Person ? $"{Before(t.Other.Ahead)} ahead of {ChainWords.Country(t.Other.Next)}" : ChainMoatWords.Depth(t.Moat);
            bool sells = ChainFate.Sells(t.Fate);
            string what = sells ? "sales" : t.Person ? "pay" : null;
            w.Today = what != null ? "today's " + what : "today";
            w.ThenAll = years == 0 ? w.Today : (what != null ? what + " " + ChainFate.In(years) : ChainFate.In(years)) + " (dotted: today)";
            if (years == 0) w.HighAll = w.GoneAll = "";
            else
            {
                float high = ChainFate.Times(t.Fate, 90, years), less = t.Other != null && !t.Person ? t.Other.Less[Array.IndexOf(ChainFate.Stops, years) - 1] : 1 - ChainFate.Chance(t.Fate, 1, years);
                w.HighAll = "\u2248 1 in 10:|" + Against(t, high);
                w.GoneAll = t.Person ? "" : t.Node.kind == "company" ? $"\u2248 {ChainFate.OneIn(ChainFate.Gone(t.Fate, years))}: gone or bought" : less <= 0 ? "in no world smaller than today" : $"\u2248 {ChainFate.OneIn(less)}: smaller than today";
            }

            w.Wears = t.Person ? "Counted for all Americans of 35. For nurses alone nobody has." :
                t.Other != null ? "" :
                t.Moat == null || string.IsNullOrEmpty(t.Moat.wears) || t.Moat.by == "nothing" ? "" : (t.Moat.Any ? "What wears its moat: " : "What presses on it: ") + t.Moat.wears + ".";
        }

        internal static string Name(ChainFateStage.Thing t) => t.Other == null ? ChainWords.Title(t.Node) : Name(t.Node);

        /// <summary>How a thing, a land or a person is called where its name stands alone.</summary>
        internal static string Name(ChainNet.Node n)
        {
            ChainFateOther o = ChainFateOthers.Of(n);
            return o == null ? Upper(ChainWords.Call(n)) : o.Person ? n.name : Upper(ChainWords.Country(o.Zone));
        }

        static string Upper(string s) => s.Length == 0 || s.Length > 1 && char.IsUpper(s[1]) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>How long the next in line would need; nobody can say it closer than that for so far ahead.</summary>
        static string Before(float years) => years > 30 ? "more than 30 years" : Years(years);

        /// <summary>
        /// Of a hundred like it, how many are larger than today; where so many of them are gone that this is what one has to know, how many
        /// that is. A trade stands for all trades, since these were counted together.
        /// </summary>
        static string One(ChainFateStage.Thing t)
        {
            string when = ChainFate.In(years);
            if (t.Other != null && !t.Person) return Say($"Of 100 worlds this app played, {when}", $"{Upper(ChainWords.Country(t.Other.Zone))} makes more in {Of100(1 - t.Other.Less[Array.IndexOf(ChainFate.Stops, years) - 1])}.");
            bool sells = ChainFate.Sells(t.Fate), firm = t.Node.kind == "company";
            float gone = firm ? ChainFate.Gone(t.Fate, years) : 0;
            string who = t.Person ? "Americans of 35" : firm ? "firms like " + ChainWords.Call(t.Node) : t.Node.kind == "good" ? "American trades that make goods" : "American trades", more = Of100(ChainFate.Chance(t.Fate, 1, years));
            return Say($"Of 100 {who}, {when}", gone > 0.3f ? $"{Of100(gone)} are gone or bought." :
                more + (t.Person ? " earn more than today." : sells ? " sell more than today." : " are larger than today."));
        }

        /// <summary>So many of a hundred, no closer than it was counted: "half", "20", "95".</summary>
        static string Of100(float part) => part > 0.45f && part < 0.55f ? "\u2248 half" : "\u2248 " + (part > 0.975f ? Mathf.RoundToInt(100 * part) : 5 * Mathf.RoundToInt(20 * part)).ToString(CultureInfo.InvariantCulture);

        /// <summary>How large it is against today.</summary>
        static string Against(ChainFateStage.Thing t, float times)
        {
            string size = ChainFate.Number(times), does = ChainFate.Sells(t.Fate) ? "sells" : t.Person ? "earns" : null;
            if (size == "1") return does != null ? does + " as much as today" : "as large as today";
            return does != null ? $"{does} {size} times as much" : size + " times today";
        }

        /// <summary>"Like it: firms that sold over $50bn a year, grew very fast and had a deep moat."</summary>
        static string Like(ChainFateStage.Thing t)
        {
            ChainField.Like like = t.Fate.like;
            if (like == null) return t.Other != null ? "" : $"Counted for {(t.Node.kind == "good" ? "all trades that make goods" : "all trades")}, not for {ChainWords.Call(t.Node)} alone.\n";
            StringBuilder s = new StringBuilder("Like it: firms that sold ");
            int aside = like.size.IndexOf(" a year", StringComparison.Ordinal);
            s.Append(aside > 0 ? like.size.Substring(0, aside) : like.size).Append(" a year, ");
            string pace = like.pace ?? "";
            s.Append(pace.StartsWith("very fast", StringComparison.Ordinal) ? "grew very fast" : pace.StartsWith("fast", StringComparison.Ordinal) ? "grew fast" : pace.StartsWith("growing", StringComparison.Ordinal) ? "kept growing" : pace.StartsWith("flat", StringComparison.Ordinal) ? "hardly grew" : "shrank");
            if (like.losses > 0) s.Append(like.losses >= 3 ? ", lost money for years" : ", lost money lately");
            return s.Append(like.deep ? " and had a moat that was \u2248\u00A0deep.\n" : " and had a moat that was \u2248\u00A0not deep, or none.\n").ToString();
        }

        /// <summary>Years that were judged: whole ones from two on.</summary>
        static string Years(float y) => y >= 1.75f ? $"\u2248 {Mathf.RoundToInt(y)} years" : y >= 1.25f ? "\u2248 1\u00BD years" : y >= 0.85f ? "\u2248 a year" : "months";

        static string Worth(double bn) => bn >= 1 ? $"${bn.ToString("#,0", CultureInfo.InvariantCulture)} billion" : bn >= 1e-3 ? $"${(bn * 1e3).ToString("0", CultureInfo.InvariantCulture)} million" : "$" + (bn * 1e9).ToString("#,0", CultureInfo.InvariantCulture);

        /// <summary>While a single future plays, the words at that field are its own: whose it is, how large it is in the year it has come to, and no odds.</summary>
        static void Story()
        {
            ChainFatePlay play = ChainFateStage.Play;
            for (int k = 0; k < 2; k++)
            {
                (Of w, ChainFateStage.Thing t) = k == 0 ? (First, a) : (Second, b);
                if (t == null) continue;
                (w.Then, w.High, w.Gone) = (w.ThenAll, w.HighAll, w.GoneAll);
                if (!play.Speaks || play.Of != t) continue;
                int year = Mathf.FloorToInt(play.Year + 0.001f);
                string all = t.Person ? $"One of {ChainFateOthers.Lives.ToString("#,0", CultureInfo.InvariantCulture)} lives" : t.Other != null ? $"One of {ChainFateOthers.Worlds} worlds" : Kin(t) == 0 ? "One of these 100 firms" : "One of these 100 trades";
                w.High = all + "|<b>" + (play.Gone ? $"gone or bought in year {play.GoneIn}" : year == 0 ? "today" : Against(t, play.Size)) + "</b>";
                w.Then = "one single future, " + (year == 0 ? "today" : "year " + (play.Gone ? play.GoneIn : year));
                w.Gone = "";
            }
        }

        internal static void Reset()
        {
            a = b = null;
            years = played = -1;
            Sentence = Leaf = null;
        }
    }
}
