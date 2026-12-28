using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What is said of a moat, for whoever speaks of one: how deep it is, what it is made of, what wears it, who tried, and what the
    /// data shows of those at the top. The years are judged, so they never stand without their sign. Main thread.
    /// </summary>
    public static class ChainMoatWords
    {
        /// <summary>What keeps rivals out: how it is said, which colour its rows have (WhyMoat.hlsl, MoInk), and the same colour as type.</summary>
        static readonly Dictionary<string, (string says, int ink)> Known = new Dictionary<string, (string, int)>(StringComparer.Ordinal)
        {
            ["know-how"] = ("others do not know how", 1), ["learning"] = ("it learns from its users", 1), ["scale"] = ("the biggest is the cheapest", 2),
            ["place"] = ("the only place", 2), ["leaving"] = ("too costly to leave", 3), ["crowd"] = ("everyone is there already", 3),
            ["licence"] = ("the law keeps others out", 4), ["name"] = ("a trusted name", 5), ["money"] = ("nobody else can spend as much", 6)
        };

        static readonly Color[] Types =
        {
            new Color(0.77f, 0.69f, 0.67f), new Color(0.59f, 0.72f, 1f), new Color(1f, 0.56f, 0.49f), new Color(0.53f, 0.89f, 0.59f), new Color(0.68f, 0.75f, 0.85f),
            new Color(0.93f, 0.94f, 0.97f), new Color(1f, 0.79f, 0.44f)
        };

        public const string Anyone = "anyone can do it";

        /// <summary>"too costly to leave"; of no kind: "anyone can do it". Whose it is matters for people, who have no users.</summary>
        public static string Kind(string kind, string of = null) => kind == "learning" && of == "doctors-nurses" ? "they learn from every patient"
            : kind != null && Known.TryGetValue(kind, out (string says, int ink) k) ? k.says : Anyone;

        /// <summary>The colour of a kind, light enough to read as type.</summary>
        public static Color Ink(string kind) => Types[kind != null && Known.TryGetValue(kind, out (string says, int ink) k) ? k.ink : 0];

        /// <summary>The kinds as the shaders take them: three digits to the base of 16, the strongest last; where two of one colour lie on each other the lower is darker.</summary>
        public static int Code(string[] kinds)
        {
            int code = 0, at = 0, last = 0;
            for (int i = 0; kinds != null && i < kinds.Length && at < 3; i++)
            {
                if (!Known.TryGetValue(kinds[i], out (string says, int ink) k)) continue;
                int own = k.ink == (last & 7) && last < 8 ? k.ink + 8 : k.ink;
                code |= own << (4 * at++);
                last = own;
            }

            return at == 0 ? 7 : code;
        }

        /// <summary>
        /// The years as they are said, and as many rows are drawn: whole ones from two on, below that a half, one or one and a half.
        /// </summary>
        public static float Rows(ChainField.Moat m)
        {
            if (m == null || !m.Any) return 0;
            return m.years < 0.9f ? 0.5f : m.years < 1.35f ? 1 : m.years < 1.75f ? 1.5f : Mathf.Round(m.years);
        }

        /// <summary>"≈ 11 years", "≈ 1½ years", "≈ a year", "months".</summary>
        public static string Years(ChainField.Moat m)
        {
            float y = Rows(m);
            return y < 1 ? "months" : y == 1 ? "\u2248 a year" : y < 2 ? "\u2248 1\u00BD years" : $"\u2248 {y:0} years";
        }

        /// <summary>"≈ deep moat, ≈ 11 years"; "≈ no moat".</summary>
        public static string Depth(ChainField.Moat m) => m == null ? null : m.Any ? m.Name + ", " + Years(m) : m.Name;

        /// <summary>The whole of it in one line, or null where nobody looked it up: "≈ deep moat, ≈ 11 years: the only ones printing the finest chips in great numbers".</summary>
        public static string Line(ChainNet.Node n) => Line(ChainField.Now?.Of(n));

        static string Line(ChainField.Moat m) => m == null ? null : Depth(m) + (string.IsNullOrEmpty(m.says) ? "" : ": " + m.says);

        /// <summary>The moat of a firm of the map, by its id and its name there; null where nobody looked it up, and in any year but today.</summary>
        public static ChainField.Moat Of(string id, string name)
        {
            if (ChainField.Now == null || Mathf.Abs(FrontierState.Year - FrontierState.Today) >= 1) return null;
            ChainField.Moat m = ChainField.Now.OfFirm(id);
            ChainNet net = ChainState.Net;
            for (int i = 0; m == null && net != null && i < net.Nodes.Count; i++) m = net.Nodes[i].name == name ? ChainField.Now.OfFirm(net.Nodes[i].id) : null;
            return m;
        }

        /// <summary>The whole of it as a sentence: "≈ Deep moat, ≈ 11 years: the only ones printing the finest chips in great numbers."; empty where nothing is known.</summary>
        public static string Sentence(ChainField.Moat m) => Line(m) is string s ? Capital(s) + "." : "";

        /// <summary>A capital for the first letter, which stands behind the sign for judged.</summary>
        internal static string Capital(string s)
        {
            int i = s[0] == '\u2248' ? 2 : 0;
            return s.Substring(0, i) + char.ToUpperInvariant(s[i]) + s.Substring(i + 1);
        }

        /// <summary>What it is made of, the strongest first: "too costly to leave, others do not know how"; null where nothing is known.</summary>
        public static string Kinds(ChainNet.Node n)
        {
            ChainField.Moat m = ChainField.Now?.Of(n);
            if (m == null) return null;
            if (!m.Any || m.kinds.Length == 0) return Anyone;
            string said = Kind(m.kinds[0], m.id);
            for (int i = 1; i < m.kinds.Length && i < 3; i++) said += ", " + Kind(m.kinds[i], m.id);
            return said;
        }

        /// <summary>What wears it, after what holds it: "but America, China and Europe pay to have chips made at home". Null: nothing does.</summary>
        public static string Wears(ChainField.Moat m) => m == null || string.IsNullOrEmpty(m.wears) || m.by == "nothing" ? null : m.Any ? "but " + m.wears : m.wears;

        // ---------------------------------------------------------------- whom one is told of at the first glance

        /// <summary>How many shallow ones at the very top have their word at the first glance, and how many deep ones under them.</summary>
        const int Thin = 2, Fat = 3;

        /// <summary>A link that holds something up: so much is needed at least.</summary>
        const double Holds = 0.3;

        /// <summary>Of a crown so much deeper than the rest one row more says nothing.</summary>
        internal const float Most = 15;

        static ChainNet of;
        static int moment = -1;
        static readonly List<ChainNet.Node> told = new List<ChainNet.Node>();
        static string first;

        /// <summary>
        /// Those whose moat is named at the first glance. Shallow: at the very top, those of whom their owners pay most for each year of
        /// it. Deep: in what holds up the top, those who are hardest to push out: many years, hard to go round, much that stays.
        /// </summary>
        public static IReadOnlyList<ChainNet.Node> Told
        {
            get
            {
                Look();
                return told;
            }
        }

        /// <summary>What the moats show today, worked out: "Of the nine at the top, three have a deep moat. Of the 17 that feed them, 15."</summary>
        public static string Now
        {
            get
            {
                Look();
                return first;
            }
        }

        internal static void Forget()
        {
            of = null;
            moment = -1;
        }

        /// <summary>The firms on the highest step, whether anything keeps them there or not.</summary>
        internal static List<ChainNet.Node> Top(ChainNet net)
        {
            float top = 0;
            foreach (ChainNet.Node n in net.Nodes) top = n.Here && n.kind == "company" ? Mathf.Max(top, n.level) : top;
            List<ChainNet.Node> all = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && n.kind == "company" && n.level >= top - 0.3f && ChainField.Now.Of(n) != null) all.Add(n);
            }

            return all;
        }

        static void Look()
        {
            ChainNet net = ChainState.Net;
            if (net == null || ChainField.Now == null || net == of && moment == net.Now) return;
            of = net;
            moment = net.Now;
            told.Clear();
            first = null;
            if (!net.Today) return;
            List<ChainNet.Node> top = Top(net);
            float Paid(ChainNet.Node n) => (float)n.value / Mathf.Max(ChainField.Now.Of(n).years, 0.5f);
            List<ChainNet.Node> thin = top.FindAll(n => ChainField.Now.Of(n).word == "shallow");
            thin.Sort((a, b) => Paid(b).CompareTo(Paid(a)));
            for (int i = 0; i < thin.Count && i < Thin; i++) told.Add(thin[i]);

            // everything that holds up the top
            HashSet<ChainNet.Node> under = new HashSet<ChainNet.Node>();
            Stack<ChainNet.Node> next = new Stack<ChainNet.Node>(top);
            while (next.Count > 0)
            {
                ChainNet.Node n = next.Pop();
                foreach (ChainNet.Link l in n.Needs)
                {
                    if (l.Moment == net.Now && l.need >= Holds && l.From.level < n.level && under.Add(l.From)) next.Push(l.From);
                }
            }

            int chain = top.Count > 0 ? top[0].chain : -1;
            float Hard(ChainNet.Node n) => Mathf.Min(ChainField.Now.Of(n).years, Most) * n.gate * Mathf.Sqrt((float)ChainTreeLaw.Leaves(n));
            List<ChainNet.Node> fat = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in under)
            {
                if (n.kind == "company" && n.chain == chain && ChainField.Now.Of(n) is ChainField.Moat m && m.IsDeep) fat.Add(n);
            }

            fat.Sort((a, b) => Hard(b).CompareTo(Hard(a)));
            for (int i = 0; i < fat.Count && i < Fat; i++) told.Add(fat[i]);

            int deep = top.FindAll(n => ChainField.Now.Of(n).IsDeep).Count, feed = 0, hold = 0;
            foreach (ChainNet.Node n in under)
            {
                if (n.kind != "company" || ChainField.Now.Of(n) is not ChainField.Moat m) continue;
                feed++;
                if (m.IsDeep) hold++;
            }

            if (top.Count < 2) return;
            // a count of judged depths is judged too
            string all = Number(top.Count);
            bool some = deep > 0 && deep < top.Count;
            first = some ? $"Of the {all} at the top, \u2248\u00A0{Number(deep)} {(deep == 1 ? "has" : "have")} a deep moat." : deep == 0 ? $"\u2248\u00A0None of the {all} at the top has a deep moat." : $"\u2248\u00A0All {all} at the top have a deep moat.";
            if (feed > 1) first += $" Of the {Number(feed)} that feed them, \u2248\u00A0{(hold == feed ? "all" : Number(hold))}{(some ? "." : " do.")}";
        }

        static readonly string[] Numbers = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };

        static string Number(int n) => n < Numbers.Length ? Numbers[n] : n.ToString();
    }
}
