using System;
using System.Globalization;
using UnityEngine;
using Why.Laws;

namespace Why.CauseGraph
{
    /// <summary>
    /// What stands on the card of a good and of a proposal. (Order S43, part C.) Every word of a proposal may come from an own file: it is shown as
    /// it is written, never read as markup.
    /// </summary>
    public static class CgStreamCards
    {
        static readonly CultureInfo En = CultureInfo.InvariantCulture;

        /// <summary>What 100 tries came to, from nothing to a living: hollow, grey, pale gold, gold.</summary>
        static readonly Color[] Came =
        {
            new Color(0.24f, 0.26f, 0.31f), new Color(0.60f, 0.63f, 0.70f), new Color(0.80f, 0.68f, 0.42f), CgPage.Gold
        };

        static readonly string[] CameTo = { "nothing", "a little", "some", "a living" };

        internal static string Plain(string s) => string.IsNullOrEmpty(s) ? s : s.Replace('<', '\u2039');

        static string Judged(float share) => share > 0 && share < 0.005f ? "\u2248 under 1 of 100" : "\u2248 " + Mathf.RoundToInt(share * 100).ToString(En) + " of 100";

        static string Money(double d) => "$" + Math.Round(d).ToString("N0", En);

        public static void Good(CgNode n, CgPage p)
        {
            CgBook book = p.Book;
            p.Title(n.name);
            p.Who("What swarms buy");
            p.Text(n.says);
            p.Bars("Few can supply it", n.few, Judged(n.few));
            p.Bars("The need is open", n.open, Judged(n.open));
            p.Bars("A giant may give it away", n.giant, Judged(n.giant), null, true);
            p.Bars("Room left", n.room, Judged(n.room), null, false, true);

            bool headed = false;
            foreach (CgNode other in book.nodes)
            {
                CgProposal q = CgProposals.Of(other);
                if (q == null || "good:" + q.stream != n.id) continue;
                if (!headed) p.Head(CgProposals.IsExample ? "Proposals at this throat (examples)" : "Proposals at this throat");
                headed = true;
                int at = other.Index;
                p.Row(Plain(q.name), Plain(q.line), () => CgPage.Go(at), true);
            }

            // the fears and wants of the swarm that press this way
            headed = false;
            foreach (int k in n.Beside)
            {
                CgLink l = book.links[k];
                if (l.Kind != CgLinkKind.Stream || l.B != n.Index || book.nodes[l.A].Kind != CgKind.Drive) continue;
                if (!headed) p.Head("What presses here");
                headed = true;
                CgNode d = book.nodes[l.A];
                p.Bars(d.name, l.part, Judged(l.part), () => CgPage.Go(d.Index), d.side < 0);
            }

            p.Head("What small sellers take here");
            Taken(n.taken, p);

            p.Head("What is paid");
            p.Text(n.pay);
            p.Small(n.number);
            if (n.url.Length > 0) p.Link(n.source, n.url);

            if (n.sellers.Length > 0) p.Head("Who stands here today");
            foreach (CgSeller s in n.sellers)
                p.Row(s.name, Two(s.price, s.income), s.url.Length > 0 ? () => Application.OpenURL(s.url) : (Action)null);

            if (n.past.Length > 0) p.Head("Who stood in such a place before");
            foreach (CgPast s in n.past)
                p.Row(s.since > 0 ? s.name + ", since " + s.since.ToString(En) : s.name, s.broke.Length > 0 ? "Broken by: " + s.broke : "Still standing",
                    s.url.Length > 0 ? () => Application.OpenURL(s.url) : (Action)null);

            // the rules of the book that work in this throat: the bright lines that reach it from below
            headed = false;
            foreach (int k in n.Below)
            {
                CgLink l = book.links[k];
                if (l.Kind != CgLinkKind.Works) continue;
                if (!headed) p.Head("The law at work");
                headed = true;
                p.Row(book.nodes[l.A], l.why);
            }
        }

        /// <summary>What is measured, in two places: the incomes of single sellers, and the largest shop of small tools.</summary>
        static void Taken(CgTaken t, CgPage p)
        {
            bool shop = t != null && t.makers >= 10;
            if (t != null && t.read > 0)
            {
                string who = t.read == 1 ? "One seller with a measured income: " + (t.earn == 1 ? Money(t.most) : "nothing") + " in 30 days."
                    : t.read.ToString(En) + " sellers with a measured income" + (t.earn < t.read ? ", " + t.earn.ToString(En) + " of them earn: " : ": ")
                      + "the one in the middle took " + Money(t.middle) + " in 30 days, the largest " + Money(t.most) + ".";
                p.Text(who);
                p.Link(t.source, t.url);
            }

            if (shop)
            {
                p.Text("In the largest shop of small tools " + t.makers.ToString("N0", En) + " makers have a tool here that ten people used. The one in the middle had " + t.users.ToString(En) + " users in 30 days.");
                p.Link(t.shop, t.shopUrl);
            }

            if (!shop && (t == null || t.read == 0)) p.Text("Nobody found who is seen to earn here. A narrow place may be dry.");
        }

        static string Two(string a, string b) => a.Length > 0 && b.Length > 0 ? a + "\n" + b : a + b;

        public static void Proposal(CgNode n, CgPage p)
        {
            CgProposal q = CgProposals.Of(n);
            if (q == null) return;
            CgBook book = p.Book;
            p.Title(Plain(q.name));
            string who = CgProposals.IsExample ? "An example, made up" : "Proposal " + q.rank.ToString(En);
            if (!string.IsNullOrEmpty(q.author)) who += "  \u00B7  " + Plain(q.author);
            if (!string.IsNullOrEmpty(q.mode)) who += "  \u00B7  " + Plain(q.mode);
            p.Who(who);
            p.Text(Plain(q.line));

            CgNode good = book.Of("good:" + q.stream);
            if (good != null)
            {
                p.Head("The stream it stands in");
                p.Row(good, good.says);
            }

            if (q.throat.Length > 0) p.Text(Plain(q.throat));
            if (q.cannot_make.Length > 0)
            {
                p.Gaps(2);
                p.Small("What no swarm can make for itself");
                p.Text(Plain(q.cannot_make));
            }

            foreach (CgShare s in q.pushed_by)
            {
                CgNode drive = book.Of(s.drive);
                if (drive != null) p.Bars(drive.name, s.share / 100, Judged(s.share / 100), () => CgPage.Go(drive.Index), drive.side < 0);
            }

            if (q.sells.Length + q.buyer.Length + q.price.Length > 0) p.Head("The trade");
            p.Pair("Sells", Plain(q.sells));
            p.Pair("Buyer", Plain(q.buyer));
            p.Pair("Price", Plain(q.price));
            p.Pair("Found by", Plain(q.found_by));

            Part("What it is worth to them", q.worth);
            Face(q.face, p);

            CgIncome m = q.income;
            if (m != null && m.high > 0)
            {
                p.Head("A month, a year after the start");
                p.Range(null, (float)m.low, (float)m.middle, (float)m.high, (float)m.high,
                    "\u2248 " + Money(m.middle) + ", between " + Money(m.low) + " and " + Money(m.high), true);
                if (q.tries != null && q.tries.Good) p.Small("One try in ten brings more.");
                p.Small(Plain(m.why));
            }

            if (q.tries != null && q.tries.Good)
            {
                p.Head("Of 100 such tries");
                p.Columns(c => Hundred(c, "After a year", q.tries.year), c => Hundred(c, "After three years", q.tries.three));
                p.Gaps(4);
                p.Small("A month: a little is under $1,000, some up to $5,000, a living more. From what small sellers earned before.");
            }

            Part("Agentic leverage", q.leverage);
            Part("What holds it", q.holds);
            Part("What kills it", q.killed_by);
            Part("The best word against it", q.doubt);
            Part("Skeptical audit & comparison", q.critique);
            Part("When swarms carry a purse", q.later);
            Part("A cheap test first", q.cheap_test);
            if (q.first_30_days.Length > 0)
            {
                p.Head("First 30 days");
                for (int i = 0; i < q.first_30_days.Length; i++) p.Pair((i + 1).ToString(En), Plain(q.first_30_days[i]), 20);
            }

            if (q.run_by_swarm.Length + q.start_cost.Length + q.law.Length > 0) p.Head("To run it");
            p.Pair("Swarm does", Plain(q.run_by_swarm));
            p.Pair("To start", Plain(q.start_cost));
            p.Pair("Law", Plain(q.law));

            if (q.marks.Length > 0) p.Head("Marks");
            foreach (CgMark k in q.marks) p.Bars(Plain(k.name), k.of100 / 100, Judged(Mathf.Clamp01(k.of100 / 100)));

            if (q.sources.Length > 0) p.Head("Sources");
            foreach (CgSource s in q.sources)
            {
                bool leads = !string.IsNullOrEmpty(s.url) && s.url.StartsWith("http", StringComparison.OrdinalIgnoreCase);
                p.Link(Plain(string.IsNullOrEmpty(s.name) ? "Source" : s.name), leads ? s.url : null);
            }

            p.Button("All proposals", () => CgState.Choose(-1));

            void Part(string head, string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                p.Head(head);
                p.Text(Plain(text));
            }
        }

        /// <summary>Where two swarms meet: the call as it stands in a directory, and one question with its answer.</summary>
        static void Face(CgFace f, CgPage p)
        {
            if (f == null || string.IsNullOrEmpty(f.tool)) return;
            p.Head("What another swarm sees");
            p.Text("<b>" + Plain(f.tool) + "</b>");
            p.Small(Plain(f.says));
            Fields("Asks", f.asks);
            Fields("Hears", f.answers);
            if (!string.IsNullOrEmpty(f.unit)) p.Pair("A call", Plain(f.unit));

            void Fields(string head, string json)
            {
                var all = CgFace.Fields(json);
                if (all.Count == 0) return;
                p.Gaps(2);
                p.Small(head);
                foreach ((string name, string value) in all) p.Pair(Plain(name.Replace('_', ' ')), Plain(value));
            }
        }

        static void Hundred(CgPage c, string head, int[] came)
        {
            c.Small(head);
            c.Hundred(came, Came);
            for (int i = 0; i < came.Length && i < CameTo.Length; i++) c.Dotted(Came[i], came[i].ToString(En) + " " + CameTo[i]);
        }
    }
}
