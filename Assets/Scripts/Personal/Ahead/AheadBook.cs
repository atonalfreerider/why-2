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

        /// <summary>The first year, what a month of a life of one's own costs, how many lives were lived for the shares.</summary>
        public int start, own, of;

        /// <summary>"Today", "Mid 2027", "End of 2027", ... The money and the lives have one entry for each.</summary>
        public string[] dates = Array.Empty<string>();

        public Height[] heights = Array.Empty<Height>();
        public Way[] ways = Array.Empty<Way>();
        public Place[] narrow = Array.Empty<Place>();

        /// <summary>The chosen way's place in <see cref="ways"/>.</summary>
        [JsonIgnore]
        public int Chosen { get; private set; }

        public static AheadBook Parse(string json)
        {
            AheadBook b = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<AheadBook>(json);
            if (b == null || b.ways.Length == 0 || b.dates.Length < 2) return null;
            b.Chosen = Mathf.Max(0, Array.FindIndex(b.ways, w => w.id == b.chosen));
            foreach (Way w in b.ways)
            {
                if (w.feet.Length != b.dates.Length || w.money.Length != b.dates.Length) throw new InvalidDataException("a way has not one entry for each date");
            }

            return b;
        }

        /// <summary>Where an own book may lie; none while pictures are taken. Main thread.</summary>
        public static string[] Paths() => PersonalProfile.LocalCandidatePaths("ahead.json", "-personalahead");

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
