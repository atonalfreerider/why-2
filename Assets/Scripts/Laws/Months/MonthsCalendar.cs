using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// Where the dates of "Six months" stand: a plate for each over its week, the earliest of a week at the foot, and the names of those that are
    /// named at rest where no two lie on one another. Only numbers, so that it can be tried without a picture.
    /// </summary>
    public static class MonthsCalendar
    {
        /// <summary>One column for each week from today to the last day.</summary>
        public const int Weeks = 27;

        /// <summary>A wide screen's names: so wide, so far from the edges, rows of this height; upright the list's rows.</summary>
        public const float Wide = 236, Edge = 26, RowHigh = 58, NameSize = 15, ListRow = 56;

        /// <summary>Where a name stands: its box (from the top left) and the hairline to its plate, from the foot of the box down and in.</summary>
        public sealed class Name
        {
            public Rect Box;
            public Vector2[] Lead = Array.Empty<Vector2>();
        }

        public sealed class Layout
        {
            public float Left, Right, Top, Ground, Column, Pitch;

            /// <summary>The blades of today and of the last day: half a column clear of the first and the last pile.</summary>
            public float Today, Last;

            /// <summary>So many rows of names a wide screen has: a squarer one needs one more.</summary>
            public int Rows;

            /// <summary>The middle and the size of each plate, by the place of its date in the book.</summary>
            public Vector2[] At;

            public Vector2 Size;

            /// <summary>By the place of its date in the book; null where it has no name at rest.</summary>
            public Name[] Names;
        }

        public static int Week(DateTime first, DateTime at) => Mathf.Clamp((at - first).Days / 7, 0, Weeks - 1);

        /// <summary>The day of the file's today, on which the first column begins.</summary>
        public static DateTime First(MonthsBook book) => MonthsNumbers.Date(book.today);

        /// <summary>Upright: how high the list of the named is.</summary>
        static float List(MonthsBook book)
        {
            int many = 0;
            foreach (MonthsBook.Date d in book.dates) many += d.named ? 1 : 0;
            return ((many + 1) / 2) * ListRow + 8;
        }

        /// <param name="room">Upright: how much of its room the list takes, 0 to 1; it gives it to the card bit by bit.</param>
        /// <param name="top">From where the names (upright: the plates) may stand, and to where the list and the months under the plates may reach.</param>
        public static Layout Of(MonthsBook book, Vector2 canvas, bool tall, float top, float foot, bool names = true, float room = 1)
        {
            MonthsBook.Date[] dates = book.dates;
            DateTime first = First(book);
            Layout l = new Layout { Left = tall ? 22 : 96, Right = canvas.x - (tall ? 22 : 96), At = new Vector2[dates.Length], Names = new Name[dates.Length], Rows = canvas.x < 1860 ? 4 : 3 };
            (l.Today, l.Last) = (l.Left - (tall ? 6 : 24), l.Right + (tall ? 6 : 24));
            l.Column = (l.Right - l.Left) / Weeks;
            List<int>[] stacks = new List<int>[Weeks];
            for (int i = 0; i < Weeks; i++) stacks[i] = new List<int>();
            // the book has them in the order of their days: the earliest is laid first, at the foot
            for (int i = 0; i < dates.Length; i++) stacks[Week(first, dates[i].At)].Add(i);
            int most = 1;
            foreach (List<int> s in stacks) most = Mathf.Max(most, s.Count);

            // upright the list stands under the picture, on a wide screen the names over it
            float list = tall ? List(book) * Mathf.Clamp01(room) : 0;
            l.Top = top;
            l.Ground = foot - list - (tall ? 22 : 34);
            // (under the names one more row for that of a date without one, clear of the highest pile: MonthsLayer.TipFoot)
            float under = tall ? top : top + l.Rows * RowHigh + 24;
            // never nought or less, whatever stands over it
            l.Pitch = Mathf.Clamp((l.Ground - under - 10) / (most + 0.3f), 6, tall ? 20 : 40);
            l.Size = new Vector2(l.Column * (tall ? 0.84f : 0.80f), l.Pitch * (tall ? 0.84f : 0.78f));
            for (int w = 0; w < Weeks; w++)
            {
                for (int k = 0; k < stacks[w].Count; k++)
                    l.At[stacks[w][k]] = new Vector2(l.Left + (w + 0.5f) * l.Column, l.Ground - (tall ? 5 : 8) - (k + 0.5f) * l.Pitch);
            }

            if (!names) return l;
            if (tall)
            {
                // a row is one target, from day to day, over half the screen
                float wide = 0.5f * (canvas.x - 28), y = l.Ground + 28;
                int many = 0, n = 0;
                foreach (MonthsBook.Date d in dates) many += d.named ? 1 : 0;
                int rows = (many + 1) / 2;
                for (int i = 0; i < dates.Length; i++)
                {
                    if (!dates[i].named) continue;
                    l.Names[i] = new Name { Box = new Rect(14 + (n / rows) * wide, y + (n % rows) * ListRow, wide - 0.5f, ListRow - 0.5f) };
                    n++;
                }
            }
            else Place(book, l, canvas, stacks);

            return l;
        }

        /// <summary>How high a name is, about: the day and the name run on in so wide a room.</summary>
        public static float High(MonthsBook.Date d)
        {
            float letters = d.name.Length + MonthsNumbers.When(d).Length + 2;
            return Mathf.Clamp(Mathf.Ceil(letters * 0.53f * NameSize / Wide), 1, 3) * 18.5f;
        }

        static (MonthsBook, float, float, float, float) placedFor;
        static Name[] placedThen;

        /// <summary>
        /// The names over the piles, in up to three rows (four on a squarer screen): each over its plate or near it, no two on one another, no hairline through a name.
        /// A hairline goes straight down to the top plate of a week, else down the gap beside the column and in from the side. Where there is no
        /// room for all, those stay away that find no place beside the others.
        /// </summary>
        static void Place(MonthsBook book, Layout l, Vector2 canvas, List<int>[] stacks)
        {
            // looked for once: the picture is drawn anew in every frame in which a card comes or goes
            var now = (book, canvas.x, l.Top, l.Ground, l.Pitch);
            if (placedThen != null && now.Equals(placedFor))
            {
                Array.Copy(placedThen, l.Names, l.Names.Length);
                return;
            }

            DateTime first = First(book);
            List<int> order = new List<int>();
            for (int i = 0; i < book.dates.Length; i++)
            {
                if (book.dates[i].named) order.Add(i);
            }

            // a squarer screen is tightest at its right edge: there the search begins, or it would come back to its first names again and again
            if (l.Rows > 3) order.Reverse();
            Name[] placed = new Name[order.Count];
            int tries = 0, best = -1;
            Name[] kept = null;

            bool Try(int k)
            {
                if (k > best)
                {
                    best = k;
                    kept = (Name[])placed.Clone();
                }

                if (k == order.Count) return true;
                foreach (Name name in Places(order[k]))
                {
                    // every trial counts, or a window with little room would search for a second in one frame
                    if (++tries > 60000) return false;
                    if (!Fits(name.Box, name.Lead, placed, k)) continue;
                    placed[k] = name;
                    if (Try(k + 1)) return true;
                    placed[k] = null;
                }

                return false;
            }

            IEnumerable<Name> Places(int i)
            {
                int week = Week(first, book.dates[i].At);
                Vector2 at = l.At[i];
                bool highest = stacks[week][stacks[week].Count - 1] == i;
                float high = High(book.dates[i]);
                float[] leads = highest ? new[] { at.x } : new[] { at.x - 0.5f * l.Column, at.x + 0.5f * l.Column };
                for (int row = l.Rows - 1; row >= 0; row--)
                {
                    float y = l.Top + row * RowHigh;
                    foreach (float x in leads)
                    {
                        // the box as nearly centred over its hairline as the edges allow, else to one side
                        foreach (float share in new[] { 0.5f, 0.3f, 0.7f, 0.1f, 0.9f, 0.04f, 0.96f })
                        {
                            float left = Mathf.Clamp(x - share * Wide, Edge, canvas.x - Edge - Wide);
                            if (x < left + 4 || x > left + Wide - 4) continue;
                            Rect box = new Rect(left, y, Wide, high);
                            Vector2[] lead = highest
                                ? new[] { new Vector2(x, box.yMax + 4), new Vector2(x, at.y - 0.5f * l.Size.y - 2) }
                                : new[] { new Vector2(x, box.yMax + 4), new Vector2(x, at.y), new Vector2(at.x + Mathf.Sign(x - at.x) * (0.5f * l.Size.x + 2), at.y) };
                            yield return new Name { Box = box, Lead = lead };
                        }
                    }
                }
            }

            if (Try(0)) kept = placed;
            for (int k = 0; k < order.Count; k++)
            {
                if (kept[k] != null) continue;
                foreach (Name name in Places(order[k]))
                {
                    if (!Fits(name.Box, name.Lead, kept, kept.Length)) continue;
                    kept[k] = name;
                    break;
                }
            }

            for (int k = 0; k < order.Count; k++) l.Names[order[k]] = kept[k];
            (placedFor, placedThen) = (now, (Name[])l.Names.Clone());
        }

        static bool Fits(Rect box, Vector2[] lead, Name[] placed, int many)
        {
            Rect wider = new Rect(box.x - 7, box.y - 5, box.width + 14, box.height + 10);
            for (int j = 0; j < many; j++)
            {
                Name other = placed[j];
                if (other == null) continue;
                if (wider.Overlaps(other.Box) || Crosses(lead, other.Box) || Crosses(other.Lead, box)) return false;
            }

            return true;
        }

        /// <summary>Whether the upright part of a hairline runs through a box.</summary>
        public static bool Crosses(Vector2[] lead, Rect box) =>
            lead.Length > 1 && lead[0].x > box.xMin - 5 && lead[0].x < box.xMax + 5 && lead[1].y > box.yMin && lead[0].y < box.yMax;
    }
}
