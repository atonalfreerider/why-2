using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Why.Laws;

namespace Why.UI
{
    /// <summary>
    /// The finding behind the search box, with no screen: it takes entries and a typed word and gives them in order. How well a word
    /// fits comes first: the whole name, a whole word of the name, one of the name or the author a law is known by, the beginning of a
    /// word of the name, a whole search word, the beginning of one, and only where nothing has it so, a part of a word. Hyphens count as blanks, accents and capitals do not count, and a plural finds its
    /// singular. Among those that fit as well it is the kind of thing that counts, in one order for the present and another for the clock,
    /// where who is famous today, goods, what may come and mere guesses stand behind all that was; among laws how well they are proven.
    /// </summary>
    public sealed class Finder
    {
        /// <summary>
        /// The kinds of thing, in the order they come in the present: people and trades, what is made, who is famous, lives of the past,
        /// lands and firms, moments, laws, views, the rest; then a law that is only a guess, and what is always last.
        /// </summary>
        public enum Kind { Person, Goods, Famous, Life, Firm, Moment, Law, View, Other, Guess, Last }

        /// <summary>The same on the clock: what was, before who and what is there today.</summary>
        static readonly Kind[] Past = { Kind.View, Kind.Moment, Kind.Life, Kind.Law, Kind.Person, Kind.Firm, Kind.Famous, Kind.Goods, Kind.Other, Kind.Guess, Kind.Last };

        public sealed class Entry
        {
            public string Name, Note;
            public Kind Kind;

            /// <summary>How well a law is proven (more is better); how large a thing is, in steps of ten.</summary>
            public float Proof, Size;

            /// <summary>What the caller keeps with it. Two entries with the same one are two names of one thing: only the better is found.</summary>
            public object Tag;

            /// <summary>The further word it was found by last, where its name does not have what was typed; else null.</summary>
            public string By;

            internal string name, nameOne, bare, known, more, moreOne;
            internal string[] words;
            internal int order;
        }

        readonly List<Entry> entries = new List<Entry>();

        public int Count => entries.Count;

        /// <summary>One stands on the clock, not in the present.</summary>
        public bool Clock { get; set; }

        /// <summary>Forgets all but the first so many.</summary>
        public void Keep(int first) => entries.RemoveRange(first, entries.Count - first);

        /// <summary>
        /// Takes an entry: its name as it is shown, and further words it is found by; the last of them, so many, are names too (the title a law
        /// is known by, its authors): "nash" asks for Nash's law before Nashville.
        /// </summary>
        public Entry Add(string name, string note, Kind kind, string[] words = null, object tag = null, int names = 0)
        {
            Entry e = new Entry { Name = name, Note = note, Kind = kind, Tag = tag, words = words ?? Array.Empty<string>(), order = entries.Count };
            string folded = Fold(name);
            e.name = " " + folded + " ";
            e.nameOne = " " + Singular(folded) + " ";
            // "A nurse" is the whole name for who types "nurse"
            int article = folded.StartsWith("a ", StringComparison.Ordinal) ? 2 : folded.StartsWith("an ", StringComparison.Ordinal) ? 3 : folded.StartsWith("the ", StringComparison.Ordinal) ? 4 : 0;
            e.bare = article > 0 ? Singular(folded.Substring(article)) : null;
            StringBuilder raw = new StringBuilder(" "), one = new StringBuilder(" ");
            e.known = "";
            for (int i = 0; i < e.words.Length; i++)
            {
                string f = Fold(e.words[i]);
                if (f.Length == 0) continue;
                // the bar keeps a phrase from running on into the next
                raw.Append(f).Append(" | ");
                string single = Singular(f);
                one.Append(single).Append(" | ");
                if (i >= e.words.Length - names) e.known += " " + single + " |";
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
                List<string> words = new List<string>(l.words.Split('\u00B7'));
                int given = words.Count;
                words.Add(LawUi.Plain(l.title));
                words.AddRange(l.who.Split(';'));
                Kind kind = l.Grade == LawGrade.Conjecture ? Kind.Guess : Kind.Law;
                Add(LawUi.Plain(l.name), "law", kind, words.ToArray(), tag != null ? tag(l) : l, words.Count - given).Proof = 10 - (int)l.Grade;
            }
        }

        /// <summary>How well a word fits: from the whole name down to a part of a word.</summary>
        const float Whole = 6, Word = 5, KnownFirst = 4.6f, Known = 4.5f, Begun = 4, FurtherFirst = 3.1f, Further = 3, ShortBegun = 2.5f, FurtherBegun = 2, Part = 1;

        /// <summary>From so many letters on a part of a word counts: fewer stand in the middle of too many ("rome" in "Andromeda").</summary>
        const int LeastPart = 5;

        /// <summary>The best entries for what is typed, the best first, each thing once; none for less than two letters.</summary>
        public List<Entry> Find(string typed, int most)
        {
            List<Entry> found = new List<Entry>();
            string q = Fold(typed);
            if (q.Length < 2) return found;
            string one = Singular(q), begins = Begins(q, one);
            List<(bool late, float fit, bool starts, Entry e)> hits = new List<(bool, float, bool, Entry)>();
            bool whole = false, begun = false;
            foreach (Entry e in entries)
            {
                float fit = Fit(e, q, one, begins);
                if (fit <= 0) continue;
                whole |= Has(fit);
                begun |= fit > Part;
                bool late = Clock && fit < Whole && (e.Kind == Kind.Famous || e.Kind == Kind.Goods || e.Kind >= Kind.Other);
                hits.Add((late, fit, e.name.StartsWith(" " + q, StringComparison.Ordinal), e));
            }

            // two letters are a word of their own ("pH") where anything has that word
            if (q.Length == 2 && whole) hits.RemoveAll(h => !Has(h.fit));
            if (begun) hits.RemoveAll(h => h.fit <= Part);
            hits.Sort((a, b) => a.late != b.late ? a.late.CompareTo(b.late)
                : a.fit != b.fit ? b.fit.CompareTo(a.fit)
                : a.e.Kind != b.e.Kind ? Rank(a.e.Kind).CompareTo(Rank(b.e.Kind))
                : a.e.Proof != b.e.Proof ? b.e.Proof.CompareTo(a.e.Proof)
                : a.starts != b.starts ? b.starts.CompareTo(a.starts)
                : a.e.Size != b.e.Size ? b.e.Size.CompareTo(a.e.Size)
                : a.e.order.CompareTo(b.e.order));
            for (int i = 0; i < hits.Count && found.Count < most; i++)
            {
                Entry e = hits[i].e;
                if (e.Tag != null && found.Exists(f => f.Tag == e.Tag)) continue;
                e.By = By(e, q, one, begins);
                found.Add(e);
            }

            return found;
        }

        int Rank(Kind kind) => Clock ? Array.IndexOf(Past, kind) : (int)kind;

        /// <summary>It has the word whole.</summary>
        static bool Has(float fit) => fit == Whole || fit == Word || fit == KnownFirst || fit == Known || fit == FurtherFirst || fit == Further;

        static float Fit(Entry e, string q, string one, string begins)
        {
            if (e.name.Length == q.Length + 2 && e.name.Contains(q) || e.nameOne.Length == one.Length + 2 && e.nameOne.Contains(one) || e.bare == one) return Whole;
            string word = " " + one + " ";
            if (e.nameOne.Contains(word)) return Word;
            // "Nash: each side's choice ..." before a law that only builds on it
            if (q.Length > 3 && e.known.Contains(word)) return e.known.StartsWith(word, StringComparison.Ordinal) ? KnownFirst : Known;
            // a short word that only begins a longer one ("war", "warm") comes after the things that have it whole
            if (Starts(e.name, e.nameOne, q, begins)) return q.Length <= 3 ? ShortBegun : Begun;
            // of two laws with "Nash equilibrium" among their words the one that is called after Nash
            if (e.moreOne.Contains(word)) return one.IndexOf(' ') > 3 && e.known.StartsWith(" " + one.Substring(0, one.IndexOf(' ') + 1), StringComparison.Ordinal) ? FurtherFirst : Further;
            if (Starts(e.more, e.moreOne, q, begins)) return FurtherBegun;
            return q.Length >= LeastPart && (e.name.Contains(q) || e.more.Contains(q)) ? Part : 0;
        }

        /// <summary>
        /// The words typed as singulars, for what only begins with them; null where the last of them was cut: "nurs" is not on the way to "nur",
        /// nor "bees" to "Beethoven".
        /// </summary>
        static string Begins(string q, string one) => Last(q) == Last(one) ? " " + one : null;

        static string Last(string words) => words.Substring(words.LastIndexOf(' ') + 1);

        static bool Starts(string text, string textOne, string q, string begins) => text.Contains(" " + q) || begins != null && textOne.Contains(begins);

        /// <summary>Which of its further words has what was typed; null where its name has it.</summary>
        static string By(Entry e, string q, string one, string begins)
        {
            string word = " " + one + " ", begun = null;
            if (e.nameOne.Contains(word) || Starts(e.name, e.nameOne, q, begins)) return null;
            foreach (string w in e.words)
            {
                string f = Fold(w), raw = " " + f + " ", single = " " + Singular(f) + " ";
                if (single.Contains(word)) return w.Trim();
                if (begun == null && (Starts(raw, single, q, begins) || raw.Contains(q))) begun = w.Trim();
            }

            return begun;
        }

        /// <summary>Lower case without accents; everything that is neither letter nor figure is one blank, but for the sign for "and".</summary>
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
                    if (c == '&') b.Append(b.Length > 0 ? " and" : "and");
                    gap = true;
                }
            }

            return b.ToString();
        }

        /// <summary>What the rule for plurals gets wrong: words whose one ends in an s, too.</summary>
        static readonly Dictionary<string, string> Odd = new Dictionary<string, string>
        {
            { "viruses", "virus" }, { "crises", "crisis" }, { "gases", "gas" }, { "lenses", "lens" }, { "lens", "lens" }, { "hypotheses", "hypothesis" }
        };

        /// <summary>Each word as if there were one of it: enough for a plural to meet its singular, on both sides alike.</summary>
        static string Singular(string folded)
        {
            string[] words = folded.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                int n = w.Length;
                if (n < 4 || w[n - 1] != 's') continue;
                if (Odd.TryGetValue(w, out string odd)) words[i] = odd;
                else if (n > 4 && w.EndsWith("ies", StringComparison.Ordinal)) words[i] = w.Substring(0, n - 3) + "y";
                else if (w.EndsWith("sses", StringComparison.Ordinal) || w.EndsWith("ches", StringComparison.Ordinal) || w.EndsWith("shes", StringComparison.Ordinal) || w.EndsWith("xes", StringComparison.Ordinal))
                    words[i] = w.Substring(0, n - 2);
                else if (!w.EndsWith("ss", StringComparison.Ordinal) && !w.EndsWith("us", StringComparison.Ordinal) && !w.EndsWith("is", StringComparison.Ordinal)) words[i] = w.Substring(0, n - 1);
            }

            return string.Join(" ", words);
        }
    }
}
