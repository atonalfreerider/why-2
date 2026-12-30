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

        public static string Carries(CgNode n) => "Carries " + Count(n.laws, "law") + " and " + Count(n.people, "cause");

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
            p.Who("Nobody has shown this step yet.");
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
            p.Columns(c => Drives(c, n.left, drives.Where(l => l.sign < 0), most, true), c => Drives(c, n.right, drives.Where(l => l.sign >= 0), most, false));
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

        static void Drives(CgPage c, string head, IEnumerable<CgLink> ties, float most, bool fear)
        {
            c.Head(head);
            foreach (CgLink l in ties.OrderByDescending(l => l.part))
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
        static string Strength(int s) => s >= 3 ? "Strong" : s == 2 ? "Middling" : "Weak";

        static string Grade(string g) => g == "well" ? "well shown" : g == "partly" ? "partly shown" : "thin";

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
            p.Small(n.found);
            if (!string.IsNullOrEmpty(n.how))
            {
                p.Head("How");
                p.Text(n.how);
            }

            if (!string.IsNullOrEmpty(n.against))
            {
                p.Head("Against it");
                p.Text(n.against);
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
            p.Who(n.level == "state" ? "A state" : "A firm");
            if (w == null) return;
            p.Head(w.at == "Now" ? "Now" : "By " + w.at);
            p.Text(w.says);
            p.Text("<b>Growth: " + (w.growth * 100).ToString("0.#", Us) + " in 100 a year</b>" + (k > 0 ? " \u2248" : ""));
            p.Gaps(4);
            p.Small(n.level == "state" ? "Output in steady prices. The years ahead are forecasts locked in December 2026."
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
