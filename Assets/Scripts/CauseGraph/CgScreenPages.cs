using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using UnityEngine;
using Why.Laws;

namespace Why.CauseGraph
{
    /// <summary>What the frame itself writes on the card of each kind of body: the name, one sentence, then what matters for that kind.</summary>
    internal static class CgScreenPages
    {
        static readonly CultureInfo Us = CultureInfo.InvariantCulture;

        public static void Write(CgNode n, CgPage p)
        {
            switch (n.Kind)
            {
                case CgKind.Law: Law(n, p); break;
                case CgKind.Rule: Rule(n, p); break;
                case CgKind.Open: Open(n, p); break;
                case CgKind.Player: Player(n, p); break;
                case CgKind.Drive: Drive(n, p); break;
                case CgKind.Outcome: Outcome(n, p); break;
                case CgKind.Cause: Cause(n, p); break;
                case CgKind.Named: Named(n, p); break;
                case CgKind.Good: Good(n, p); break;
                default: Plain(n, p); break;
            }
        }

        static void Plain(CgNode n, CgPage p)
        {
            p.Title(n.name);
            p.Text(n.says);
        }

        static string Count(int n, string one, string many = null) => n.ToString("N0", Us) + " " + (n == 1 ? one : many ?? one + "s");

        /// <summary>"3 laws", "68 causes" and so on; what is none is left out.</summary>
        static List<string> Borne(CgNode n)
        {
            var some = new List<string>();
            if (n.laws > 0) some.Add(Count(n.laws, "law"));
            if (n.people > 0) some.Add(Count(n.people, "cause"));
            return some;
        }

        static string All(List<string> some) =>
            some.Count < 2 ? string.Concat(some) : string.Join(", ", some.Take(some.Count - 1)) + " and " + some[some.Count - 1];

        public static string Carries(CgNode n)
        {
            var some = Borne(n);
            return some.Count == 0 ? "Nothing rests on it yet." : "Carries " + All(some);
        }

        /// <summary>What goes dark when it is taken away: the laws, the causes, and by name the players, who show first.</summary>
        public static string Falls(CgNode n, CgBook book)
        {
            var some = Borne(n);
            int[] far = book.RestsOn(n.Index);
            var players = book.nodes.Where(o => o.Kind == CgKind.Player && far[o.Index] > 0).Select(o => Lower(o.name)).ToList();
            bool one = some.Count + players.Count == 1 && (players.Count == 1 || n.laws + n.people == 1);
            if (players.Count == 4) some.Add("all 4 kinds of players");
            else some.AddRange(players);
            return some.Count == 0 ? "Nothing rests on it yet." : "Without it, " + All(some) + (one ? " has" : " have") + " nothing to stand on.";
        }

        static string Stop(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.TrimEnd();
            return ".!?\u2026".IndexOf(s[s.Length - 1]) >= 0 ? s : s + ".";
        }

        static string Upper(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>A sentence's end: names stand in the middle of one without their first capital.</summary>
        static string Lower(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        // ------------------------------------------------------------------ laws

        static void Law(CgNode n, CgPage p)
        {
            Law l = LawDesk.Book?.Of(n.id);
            p.Title(n.name);
            if (l == null)
            {
                p.Text(n.says);
                Stands(n, p);
                return;
            }

            p.Who(l.who);
            p.Formula(l);
            p.Text(l.says);
            p.Text("<b>" + Carries(n) + "</b>");
            p.Small(Upper(l.GradeWords));
            Stands(n, p);
            p.Head("The book of laws");
            p.Row("Read the law", "What it said, what was measured, where it breaks", () => LawDesk.Show(l));
        }

        static void Rule(CgNode n, CgPage p)
        {
            p.Title(n.name);
            p.Who(n.who);
            if (!string.IsNullOrEmpty(n.line)) p.Text("<align=center><size=20>" + WebUtility.HtmlDecode(n.line) + "</size></align>");
            p.Text(n.says);
            p.Text("<b>" + Carries(n) + "</b>");
            if (!string.IsNullOrEmpty(n.breaks)) p.Small("Breaks: " + n.breaks);
            Stands(n, p);
            if (!string.IsNullOrEmpty(n.url))
            {
                p.Head("Source");
                p.Link(n.source, n.url);
            }
        }

        static void Open(CgNode n, CgPage p)
        {
            p.Title(n.name);
            p.Text(n.says);
            p.Text("<b>" + Carries(n) + "</b>");
            Stands(n, p);
        }

        static void Stands(CgNode n, CgPage p)
        {
            if (n.Below.Length == 0) return;
            p.Head("Stands on");
            foreach (int k in n.Below)
            {
                CgLink l = p.Book.links[k];
                p.Row(p.Book.nodes[l.A], l.why);
            }
        }

        // ------------------------------------------------------------------ the players and what they want and fear

        static CgNode PlayerOf(CgNode n, CgBook b) => b.Of(n.level);

        static void Player(CgNode n, CgPage p)
        {
            p.Title(n.name);
            p.Text(n.says);
            var drives = n.Below.Select(k => p.Book.links[k]).Where(l => l.Kind == CgLinkKind.Moves).ToArray();
            float most = drives.Length > 0 ? drives.Max(l => l.part) : 1;
            var fears = drives.Where(l => l.sign < 0).OrderByDescending(l => l.part).ToArray();
            var wants = drives.Where(l => l.sign >= 0).OrderByDescending(l => l.part).ToArray();
            // the two ends of its line, where they say more than the heading and the first row do; a column without one keeps its place
            bool person = n.id == "person";
            string End(string words, CgLink[] rows) =>
                person || rows.Length > 0 && string.Equals(words, p.Book.nodes[rows[0].A].name, StringComparison.OrdinalIgnoreCase) ? null : words;
            string left = End(n.left, fears), right = End(n.right, wants);
            if (left != null || right != null) (left, right) = (left ?? "\u00A0", right ?? "\u00A0");
            p.Columns(c => Drives(c, person ? "Fears" : "It fears", left, fears, most, true), c => Drives(c, person ? "Wants" : "It wants", right, wants, most, false));
            if (drives.Length > 0) p.Small("Each number: its share of the pull, in 100.");
            if (n.coming.Length > 0)
            {
                p.Head("Likely next");
                foreach (CgComing c in n.coming)
                {
                    string then = string.Join("\n", c.then.Select(t => t.at + ": " + t.middle + (string.IsNullOrEmpty(t.low) ? "" : " (" + t.low + " to " + t.high + ")")));
                    p.Row(c.name, "Now: " + c.now + (then.Length > 0 ? "\n" + then : ""));
                }
            }

            p.Gaps(4);
            p.Small(n.weights_how);
        }

        static void Drives(CgPage c, string head, string end, CgLink[] ties, float most, bool fear)
        {
            c.Head(head);
            if (end != null) c.Small(end);
            foreach (CgLink l in ties)
            {
                CgNode d = c.Book.nodes[l.A];
                c.Bars(d.name, l.part / most, Mathf.RoundToInt(l.part * 100).ToString(Us), () => CgPage.Go(d.Index), fear);
            }
        }

        static void Drive(CgNode n, CgPage p)
        {
            CgNode player = PlayerOf(n, p.Book);
            p.Title(n.name);
            p.Who((player != null ? player.name : "A player") + "\u2019s " + (n.side < 0 ? "fear" : "want"));
            p.Text(n.says);
            p.Bars("Its share of what moves", n.share, Mathf.RoundToInt(n.share * 100) + " in 100", null, n.side < 0);
            CgNode faces = p.Book.Of(n.faces);
            if (faces != null)
            {
                p.Head("What it faces");
                p.Row(faces, faces.says);
            }

            Ties(p, "What feeds it", n, CgLinkKind.Feeds);
            Ties(p, "What quiets it", n, CgLinkKind.Quiets);
        }

        static void Ties(CgPage p, string head, CgNode to, CgLinkKind kind)
        {
            var from = to.Beside.Select(k => p.Book.links[k]).Where(l => l.Kind == kind && l.B == to.Index).OrderByDescending(l => l.part).ToArray();
            if (from.Length == 0) return;
            p.Head(head);
            foreach (CgLink l in from) p.Row(p.Book.nodes[l.A], p.Book.nodes[l.A].says);
        }

        // ------------------------------------------------------------------ outcomes and causes

        /// <summary>weak, middling, strong.</summary>
        static string Strength(int s) => (s >= 3 ? "Strong" : s == 2 ? "Middling" : "Weak") + " effect";

        static string Grade(string g) => g == "well" ? "well shown" : g == "partly" ? "partly shown" : "thin evidence";

        static int Sure(string g) => g == "well" ? 2 : g == "partly" ? 1 : 0;

        static void Outcome(CgNode n, CgPage p)
        {
            CgNode player = PlayerOf(n, p.Book);
            p.Title(n.name);
            p.Who(player != null ? player.name + "\u2019s outcome" : null);
            p.Text(n.says);
            var causes = p.Book.nodes.Where(c => c.Kind == CgKind.Cause && c.outcome == n.id)
                .OrderByDescending(c => c.strength).ThenByDescending(c => Sure(c.grade)).ToArray();
            foreach ((int side, string head) in new[] { (1, "Lifts it, strongest first"), (-1, "Lowers it, strongest first") })
            {
                var some = causes.Where(c => (c.side >= 0 ? 1 : -1) == side).Take(6).ToArray();
                if (some.Length == 0) continue;
                p.Head(head);
                foreach (CgNode c in some) p.Row(c, Strength(c.strength) + ", " + Grade(c.grade));
            }
        }

        static void Cause(CgNode n, CgPage p)
        {
            CgNode outcome = p.Book.Of(n.outcome);
            p.Title(n.name);
            if (outcome != null) p.Who((n.side >= 0 ? "Lifts " : "Lowers ") + Lower(outcome.name));
            p.Text(n.says);
            p.Text("<b>" + Strength(n.strength) + "</b>, " + Grade(n.grade));
            p.Small(Stop(n.found));
            if (!string.IsNullOrEmpty(n.how))
            {
                p.Head("How");
                p.Text(Stop(n.how));
            }

            if (!string.IsNullOrEmpty(n.against))
            {
                p.Head("Against it");
                p.Text(Stop(n.against));
            }

            var through = n.Below.Select(k => p.Book.links[k]).Where(l => l.Kind == CgLinkKind.Through).OrderByDescending(l => l.part).ToArray();
            if (through.Length > 0)
            {
                p.Head("Works through");
                foreach (CgLink l in through)
                {
                    CgNode d = p.Book.nodes[l.A];
                    p.Row(d.name, d.side < 0 ? "a fear" : "a want", () => CgPage.Go(d.Index));
                }
            }

            var laws = n.Below.Select(k => p.Book.links[k]).Where(l => l.Kind == CgLinkKind.Works).ToArray();
            if (laws.Length > 0)
            {
                p.Head("The law at work");
                foreach (CgLink l in laws) p.Row(p.Book.nodes[l.A], l.why);
            }

            if (n.acts) p.Text("<b>One can do this oneself.</b>");
            if (!string.IsNullOrEmpty(n.url))
            {
                p.Head("Source");
                p.Link(n.source, n.url);
            }
        }

        /// <summary>What it pushes: the links between outcomes, with their sign, and what testing them showed.</summary>
        public static void Pushes(CgNode n, CgPage p)
        {
            CgNode from = n.Kind == CgKind.Cause ? p.Book.Of(n.outcome) : n;
            if (from == null) return;
            var ties = from.Beside.Select(k => p.Book.links[k]).Where(l => l.Kind == CgLinkKind.Push && l.A == from.Index).OrderByDescending(l => l.part).ToArray();
            p.Head("What " + Lower(from.name) + " pushes");
            if (ties.Length == 0) p.Small("Nothing that is written down.");
            foreach (CgLink l in ties)
            {
                CgNode to = p.Book.nodes[l.B];
                CgNode whose = PlayerOf(to, p.Book);
                p.Row((l.sign < 0 ? "Lowers " : "Lifts ") + Lower(to.name) + (whose != null && to.level != from.level ? ", " + Lower(whose.name) : ""), l.why, () => CgPage.Go(to.Index));
            }

            p.Small(p.Book.tested.says);
        }

        // ------------------------------------------------------------------ by name, goods

        static void Named(CgNode n, CgPage p)
        {
            int k = Mathf.Clamp(CgState.When, 0, n.when.Length - 1);
            CgWhen w = n.when.Length > 0 ? n.when[k] : null;
            p.Title(n.name);
            bool state = n.level == "state";
            p.Who(state ? "A state" : "A firm");
            if (w == null) return;
            // (billions of dollars a year: what a firm sells, what a state makes by what money buys there)
            string money = w.sold >= 1000 ? (w.sold / 1000).ToString("0.0", Us) + " trillion" : w.sold.ToString("0", Us) + " billion";
            string growth = (w.growth * 100).ToString("0.#", Us).Replace('-', '\u2212') + " in 100 a year";
            string about = k > 0 ? "\u2248 " : "", when = k > 0 ? " in " + w.at : "";
            p.Text((state ? "Makes " : "Sells ") + about + money + (state ? " dollars worth a year" : " dollars a year") + when + ".");
            if (k == 0) p.Text("<b>Growth: " + growth + "</b>, over the last " + (state ? "five years." : "year."));
            else
            {
                p.Text("<b>Growth \u2248 " + growth + "</b>");
                // the forecast's own sentence without the number that stands above: its span, then the range
                int colon = w.says.IndexOf(": ", StringComparison.Ordinal), range = w.says.IndexOf("eight times", StringComparison.Ordinal);
                p.Small(colon > 0 && range > colon ? w.says.Substring(0, colon) + ", " + w.says.Substring(range) : w.says);
            }

            p.Gaps(4);
            p.Small(state ? "Output in today\u2019s prices, by what money buys there. The years ahead are forecasts locked in December 2026."
                : "Sales from the firm\u2019s own reports. The years ahead are forecasts locked in December 2026.");
        }

        static void Good(CgNode n, CgPage p)
        {
            p.Title(n.name);
            p.Text(n.says);
            p.Bars("Few can supply it", n.few, "\u2248 " + Mathf.RoundToInt(n.few * 100));
            p.Bars("The need is open", n.open, "\u2248 " + Mathf.RoundToInt(n.open * 100));
            p.Bars("A giant may give it away", n.giant, "\u2248 " + Mathf.RoundToInt(n.giant * 100));
            p.Bars("Room left", n.room, "\u2248 " + Mathf.RoundToInt(n.room * 100));
        }
    }
}
