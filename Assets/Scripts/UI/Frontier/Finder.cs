using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Why.Laws;

namespace Why.UI
{
    /// <summary>
    /// The finding behind the search box, with no screen: it takes entries and a typed word and gives them in order. How well a word
    /// fits comes first: the whole name, a whole word of the name, the beginning of one, a whole search word, the beginning of one, a
    /// part. Hyphens count as blanks, accents and capitals do not count, and a plural finds its singular. Among equals: people and
    /// trades, lands and firms, laws and moments, then the rest; laws by how well they are proven.
    /// </summary>
    public sealed class Finder
    {
        /// <summary>The kinds of thing, in the order they come among those that fit as well.</summary>
        public enum Kind { Person, Firm, Law, Other, Last }

        public sealed class Entry
        {
            public string Name, Note;
            public Kind Kind;

            /// <summary>How well a law is proven (more is better); how large a thing is, in steps of ten.</summary>
            public float Proof, Size;

            /// <summary>What the caller keeps with it.</summary>
            public object Tag;

            internal string name, nameOne, bare, more, moreOne;
            internal int order;
        }

        readonly List<Entry> entries = new List<Entry>();

        public int Count => entries.Count;

        public void Clear() => entries.Clear();

        /// <summary>Takes an entry: its name as it is shown, and further words it is found by (a title, an author, search words).</summary>
        public Entry Add(string name, string note, Kind kind, IEnumerable<string> words = null, object tag = null)
        {
            Entry e = new Entry { Name = name, Note = note, Kind = kind, Tag = tag, order = entries.Count };
            string folded = Fold(name);
            e.name = " " + folded + " ";
            e.nameOne = " " + Singular(folded) + " ";
            // "A nurse" is the whole name for who types "nurse"
            int article = folded.StartsWith("a ", StringComparison.Ordinal) ? 2 : folded.StartsWith("an ", StringComparison.Ordinal) ? 3 : folded.StartsWith("the ", StringComparison.Ordinal) ? 4 : 0;
            e.bare = article > 0 ? Singular(folded.Substring(article)) : null;
            StringBuilder raw = new StringBuilder(" "), one = new StringBuilder(" ");
            if (words != null)
            {
                foreach (string w in words)
                {
                    string f = Fold(w);
                    if (f.Length == 0) continue;
                    // the bar keeps a phrase from running on into the next
                    raw.Append(f).Append(" | ");
                    one.Append(Singular(f)).Append(" | ");
                }
            }

            e.more = raw.ToString();
            e.moreOne = one.ToString();
            entries.Add(e);
            return e;
        }

        /// <summary>Every law of the book, by name, title, author and search words.</summary>
        public void AddLaws(LawBook book, Func<Law, object> tag = null)
        {
            if (book == null) return;
            foreach (Law l in book.laws)
            {
                List<string> words = new List<string> { LawUi.Plain(l.title), l.who };
                words.AddRange(l.words.Split('\u00B7'));
                Add(LawUi.Plain(l.name), "law", Kind.Law, words, tag != null ? tag(l) : l).Proof = 10 - (int)l.Grade;
            }
        }

        /// <summary>The best entries for what is typed, the best first; none for less than two letters.</summary>
        public List<Entry> Find(string typed, int most)
        {
            List<Entry> found = new List<Entry>();
            string q = Fold(typed);
            if (q.Length < 2) return found;
            string one = Singular(q);
            List<(float fit, bool starts, Entry e)> hits = new List<(float, bool, Entry)>();
            bool whole = false;
            foreach (Entry e in entries)
            {
                float fit = Fit(e, q, one);
                if (fit <= 0) continue;
                whole |= fit == 6 || fit == 5 || fit == 3;
                hits.Add((fit, e.name.StartsWith(" " + q, StringComparison.Ordinal), e));
            }

            // two letters are a word of their own ("pH") where anything has that word
            if (q.Length == 2 && whole) hits.RemoveAll(h => h.fit != 6 && h.fit != 5 && h.fit != 3);
            hits.Sort((a, b) => a.fit != b.fit ? b.fit.CompareTo(a.fit)
                : a.e.Kind != b.e.Kind ? a.e.Kind.CompareTo(b.e.Kind)
                : a.e.Proof != b.e.Proof ? b.e.Proof.CompareTo(a.e.Proof)
                : a.starts != b.starts ? b.starts.CompareTo(a.starts)
                : a.e.Size != b.e.Size ? b.e.Size.CompareTo(a.e.Size)
                : a.e.order.CompareTo(b.e.order));
            for (int i = 0; i < hits.Count && i < most; i++) found.Add(hits[i].e);
            return found;
        }

        static float Fit(Entry e, string q, string one)
        {
            if (e.name.Length == q.Length + 2 && e.name.Contains(q) || e.nameOne.Length == one.Length + 2 && e.nameOne.Contains(one) || e.bare == one) return 6;
            string word = " " + one + " ", begun = " " + q, begunOne = " " + one;
            if (e.nameOne.Contains(word)) return 5;
            // a short word that only begins a longer one ("war", "warm") comes after the things that have it whole
            if (e.name.Contains(begun) || e.nameOne.Contains(begunOne)) return q.Length <= 3 ? 2.5f : 4;
            if (e.moreOne.Contains(word)) return 3;
            if (e.more.Contains(begun) || e.moreOne.Contains(begunOne)) return 2;
            return q.Length >= 3 && (e.name.Contains(q) || e.more.Contains(q)) ? 1 : 0;
        }

        /// <summary>Lower case without accents; everything that is neither letter nor figure is one blank.</summary>
        public static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder(s.Length);
            bool gap = false;
            foreach (char c in s.Normalize(NormalizationForm.FormKD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c))
                {
                    if (gap && b.Length > 0) b.Append(' ');
                    gap = false;
                    b.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    gap = true;
                }
            }

            return b.ToString();
        }

        /// <summary>Each word as if there were one of it: enough for a plural to meet its singular, on both sides alike.</summary>
        static string Singular(string folded)
        {
            string[] words = folded.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                int n = w.Length;
                if (n < 4 || w[n - 1] != 's') continue;
                if (n > 4 && w.EndsWith("ies", StringComparison.Ordinal)) words[i] = w.Substring(0, n - 3) + "y";
                else if (w.EndsWith("sses", StringComparison.Ordinal) || w.EndsWith("ches", StringComparison.Ordinal) || w.EndsWith("shes", StringComparison.Ordinal) || w.EndsWith("xes", StringComparison.Ordinal))
                    words[i] = w.Substring(0, n - 2);
                else if (!w.EndsWith("ss", StringComparison.Ordinal) && !w.EndsWith("us", StringComparison.Ordinal) && !w.EndsWith("is", StringComparison.Ordinal)) words[i] = w.Substring(0, n - 1);
            }

            return string.Join(" ", words);
        }
    }
}
