using System;
using System.Collections.Generic;
using System.Globalization;

namespace Why.CauseGraph
{
    /// <summary>One row of the list of proposals.</summary>
    public struct CgListed
    {
        public int Node, Rank;
        public string Name, Stream;

        /// <summary>The share of 100 such tries that earn anything after a year, or -1 where no tries are counted.</summary>
        public float Share;
    }

    /// <summary>
    /// The list of all proposals: while the streams stand open and nothing is chosen it holds the card's place, on an upright screen once its line
    /// was pressed. Words of an own file are shown as they are written, never read as markup. (Order S45.)
    /// </summary>
    public static class CgScreenList
    {
        public static int Count(CgBook book)
        {
            int many = 0;
            if (book != null)
                foreach (CgNode n in book.nodes)
                    if (n.Kind == CgKind.Proposal) many++;
            return many;
        }

        /// <summary>The line to press on an upright screen.</summary>
        public static string Line(int many) => many.ToString(CultureInfo.InvariantCulture) + (many == 1 ? " proposal \u203A" : " proposals \u203A");

        /// <summary>Whether the list is what is asked for now.</summary>
        public static bool Shows(CgBook book, bool portrait)
        {
            int group = CgState.ListGroup;
            if (group < 0 || !CgState.Asked[group] || CgState.Chosen >= 0 || CgState.Want <= 0.75f || Count(book) == 0) return false;
            return portrait ? CgState.List == true : CgState.List != false;
        }

        /// <summary>A row is lit while its ring is pointed at, by the row or in the picture.</summary>
        public static bool Lit(int node) => CgState.Hot == node;

        public static List<CgListed> Rows(CgBook book)
        {
            var rows = new List<CgListed>();
            foreach (CgNode n in book.nodes)
            {
                CgProposal q = CgProposals.Of(n);
                if (q == null) continue;
                CgNode good = book.Of("good:" + q.stream);
                string streamLabel = good != null ? CgStreamCards.Plain(good.name) : "";
                if (!string.IsNullOrEmpty(q.author)) streamLabel = streamLabel.Length > 0 ? streamLabel + "  \u00B7  " + CgStreamCards.Plain(q.author) : CgStreamCards.Plain(q.author);
                rows.Add(new CgListed
                {
                    Node = n.Index, Rank = q.rank, Name = CgStreamCards.Plain(q.name), Stream = streamLabel,
                    Share = q.tries != null && q.tries.Good ? (100 - q.tries.year[0]) / 100f : -1
                });
            }

            rows.Sort((a, b) => a.Rank != b.Rank ? a.Rank.CompareTo(b.Rank) : a.Node.CompareTo(b.Node));
            return rows;
        }

        /// <summary>The grey line under the title.</summary>
        public static string Under(int many, bool example) =>
            example ? "Examples, made up" : many.ToString(CultureInfo.InvariantCulture) + " in this landscape";

        internal static void Fill(CgPage p, List<(int node, Action<bool> light)> lights)
        {
            List<CgListed> rows = Rows(p.Book);
            p.Title("Proposals");
            p.Who(Under(rows.Count, CgProposals.IsExample));
            p.Who("The bar: of 100 such tries, how many earn anything after a year.");
            // (room for the first row's ground, which is lit while its ring is pointed at)
            p.Gaps(4);
            foreach (CgListed row in rows)
            {
                int at = row.Node;
                string value = row.Share < 0 ? null : "\u2248 " + Math.Round(row.Share * 100).ToString(CultureInfo.InvariantCulture) + " of 100";
                lights.Add((at, p.Ranked(row.Rank, row.Name, value, row.Share, row.Stream, () => CgPage.Go(at),
                    on =>
                    {
                        if (on) CgState.PointRow(at);
                        else if (CgState.Listed == at) CgState.PointRow(-1);
                    })));
            }
        }
    }
}
