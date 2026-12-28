using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// The coming five years of one person as the engine worked them out (<c>node Tools/personal/ahead.mjs FILE ahead.json</c>): each way with
    /// a hundred single lives at eleven dates, and the narrow places round one mind. Looked for like the profile, first the file of
    /// <c>-personalahead</c>, then <c>~/.why-personal/ahead.json</c>; while pictures are taken only the made-up person's is ever read
    /// (<see cref="PersonalProfile.Pictured"/>). Read once, never changed.
    /// </summary>
    public sealed class AheadBook
    {
        public const string SamplePath = "Data/personal/sample-ahead";

        /// <summary>A height of the scale: this much money, and what it is in words.</summary>
        public sealed class Height
        {
            public double money;
            public string text = "";
        }

        /// <summary>
        /// One of the hundred: its money at each date, and a sign for each, 1 where it stands on its own feet (f) and where it owns a million, what
        /// it made included (g).
        /// </summary>
        public sealed class Life
        {
            public float[] m = Array.Empty<float>();
            public string f = "", g = "";

            public bool Feet(int date) => date < f.Length && f[date] == '1';

            public bool Rich(int date) => date < g.Length ? g[date] == '1' : date < m.Length && m[date] >= 1e6f;
        }

        public sealed class Way
        {
            public string id = "", name = "", @short = "", what = "";

            /// <summary>The share of all lives that stands on its own feet, at each date.</summary>
            public float[] feet = Array.Empty<float>();

            /// <summary>The same as whole numbers of a hundred, rounded once: what every word and the card say.</summary>
            public int[] said = Array.Empty<int>();

            public int Said(int date) => date < said.Length ? said[date] : Mathf.RoundToInt(100 * feet[date]);

            /// <summary>At each date the money of the worst tenth, the lower quarter, the middle, the upper quarter, the best tenth.</summary>
            public float[][] money = Array.Empty<float[]>();

            /// <summary>The share that owns a million at the end, what it made included.</summary>
            public float million;

            public Life[] lives = Array.Empty<Life>();

            /// <summary>Whole sentences for the card.</summary>
            public string[] lines = Array.Empty<string>();
        }

        public sealed class Row
        {
            public string k = "";
            public string[] v = Array.Empty<string>();
        }

        public sealed class Test
        {
            public string what = "", cost = "", stop = "";
        }

        public sealed class Place
        {
            public string name = "", word = "", who = "", how = "", text = "", worth = "";

            /// <summary>One person can stand there without capital.</summary>
            public bool reach;

            /// <summary>How wide it stands in each year from <see cref="start"/> on: 0.12 narrow, 1 open to all.</summary>
            public float[] open = Array.Empty<float>();

            /// <summary>How close one is to those who lead there, 0 to 1.</summary>
            public float tie;

            public Row[] rows = Array.Empty<Row>();
            public Test test;
        }

        public string who = "", written = "", chosen = "";
        public bool sample;

        /// <summary>The first year, and how many lives were lived for the shares.</summary>
        public int start, of;

        /// <summary>What a month of a life of one's own costs.</summary>
        public double own;

        /// <summary>"Today", "Mid 2027", "End of 2027", ... The money and the lives have one entry for each.</summary>
        public string[] dates = Array.Empty<string>();

        public Height[] heights = Array.Empty<Height>();
        public Way[] ways = Array.Empty<Way>();
        public Place[] narrow = Array.Empty<Place>();

        /// <summary>The chosen way's place in <see cref="ways"/>.</summary>
        [JsonIgnore]
        public int Chosen { get; private set; }

        /// <summary>What is not told keeps its empty word or list.</summary>
        static readonly JsonSerializerSettings Told = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };

        /// <summary>The book, null where there is none; one that the pictures would stumble over in every frame is refused here.</summary>
        public static AheadBook Parse(string json)
        {
            AheadBook b = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<AheadBook>(json, Told);
            if (b == null || b.ways.Length == 0 || b.dates.Length < 2) return null;
            Whole(b.dates, "date");
            foreach (string date in b.dates)
            {
                if (string.IsNullOrWhiteSpace(date)) throw new InvalidDataException("a date has no name");
            }

            Whole(b.heights, "height");
            Whole(b.ways, "way");
            Whole(b.narrow, "narrow place");
            foreach (Height h in b.heights) Counted(h.money);
            foreach (Way w in b.ways)
            {
                int n = b.dates.Length;
                if (w.feet.Length != n || w.money.Length != n || w.said.Length != 0 && w.said.Length != n) throw new InvalidDataException("a way has not one entry for each date");
                foreach (float share in w.feet) Counted(share);
                foreach (float[] row in w.money)
                {
                    if (row == null || row.Length != 5) throw new InvalidDataException("the money of a date is not five numbers");
                    foreach (float sum in row) Counted(sum);
                }

                Whole(w.lives, "life");
                Whole(w.lines, "line");
                foreach (Life life in w.lives)
                {
                    if (life.m.Length != n) throw new InvalidDataException("a life has not one sum for each date");
                    foreach (float sum in life.m) Counted(sum);
                }
            }

            foreach (Place p in b.narrow)
            {
                foreach (float wide in p.open) Counted(wide);
                Whole(p.rows, "row");
                foreach (Row row in p.rows) Whole(row.v, "word");
            }

            b.Chosen = Mathf.Max(0, Array.FindIndex(b.ways, w => w.id == b.chosen));
            return b;
        }

        static void Whole(object[] list, string what)
        {
            if (Array.IndexOf(list, null) >= 0) throw new InvalidDataException("a " + what + " is empty");
        }

        static void Counted(double number)
        {
            if (double.IsNaN(number) || double.IsInfinity(number)) throw new InvalidDataException("a number is none");
        }

        /// <summary>Where an own book may lie; none while pictures are taken. Main thread.</summary>
        public static string[] Paths() => PersonalProfile.LocalCandidatePaths("ahead.json", "-personalahead");

        /// <summary>
        /// Where the book of a life may lie that is opened while the scene runs: beside it, where a folder holds one life (profile.json and
        /// ahead.json); for the life the app finds by itself also where it looks for the book by itself. One typed in has none. Any thread.
        /// </summary>
        /// <param name="lives">Where the app looks for a life by itself, and <paramref name="books"/> for its book.</param>
        public static string[] PathsFor(PersonalProfile life, string[] lives, string[] books)
        {
            if (life.IsSample || life.Typed || string.IsNullOrEmpty(life.SourcePath)) return Array.Empty<string>();
            string at = Path.GetFullPath(life.SourcePath);
            string[] own = Array.Exists(lives, path => Path.GetFullPath(path) == at) ? books : Array.Empty<string>();
            if (Path.GetFileName(at) != "profile.json") return own;
            var all = new string[own.Length + 1];
            all[0] = Path.Combine(Path.GetDirectoryName(at) ?? "", "ahead.json");
            own.CopyTo(all, 1);
            return all;
        }

        /// <summary>
        /// The person's own book beside an own profile, the made-up one beside the made-up profile, for a made-up life never stands beside a
        /// real one; null for an own profile without a book. Where a file lies says whose it is, not what it says of itself. Any thread.
        /// </summary>
        /// <param name="sample">The text of the made-up person's file.</param>
        /// <param name="unreadable">An own book was there and could not be read.</param>
        public static AheadBook Load(string[] paths, bool madeUpPast, string sample, out bool unreadable)
        {
            unreadable = false;
            foreach (string path in paths)
            {
                if (PersonalProfile.Pictured || madeUpPast || !File.Exists(path)) continue;
                try
                {
                    AheadBook own = Parse(File.ReadAllText(path));
                    if (own != null)
                    {
                        own.sample = false;
                        return own;
                    }

                    unreadable = true;
                }
                catch (Exception e)
                {
                    // neither the path nor what stands in the file goes into a log
                    Debug.LogWarning("[Why] an own ahead.json could not be read: " + e.GetType().Name);
                    unreadable = true;
                }
            }

            return madeUpPast ? Parse(sample) : null;
        }
    }
}
