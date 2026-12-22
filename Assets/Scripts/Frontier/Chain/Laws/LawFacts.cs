using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The counted series the plays of the laws are drawn from (Data/frontier/laws-play.json, every one with its source), besides what
    /// the laws themselves bring (<see cref="ChainField.Law"/>). Read once on a worker thread.
    /// </summary>
    sealed class LawFacts
    {
        public const string Path = "Data/frontier/laws-play";

        /// <summary>One way of doing something that took the place of another: the part of the new one, year by year.</summary>
        public sealed class Swap
        {
            public string id, old, @new, where, basis, source, url;

            /// <summary>What the stream of its play stands for; and what was counted.</summary>
            public string stream, counted;

            public float[] worksOld, worksNew;
            public float years;
            public float[][] points;
        }

        /// <summary>What a thing cost, year by year, and how many had ever been made by the end of each.</summary>
        public sealed class Learning
        {
            public string what, basis, source, url;
            public float[][] price, made;
        }

        /// <summary>What is left of small firms and of giants, by years.</summary>
        public sealed class Sizes
        {
            public string what, basis, source, url;
            public float[][] small, giant;
        }

        /// <summary>What is left of firms that lose money year after year, and of those that earn, by years.</summary>
        public sealed class Cash
        {
            public string what, basis, source, url;
            public float[][] lose, earn;
        }

        /// <summary>Blow for blow between two lands: the day, and how high the tariff was from then on.</summary>
        public sealed class Blows
        {
            public string what, basis, source, url;
            public JArray america, china;

            public int Of(bool china_, int k) => (int)((JArray)(china_ ? china : america)[k])[1];
            public string Day(bool china_, int k) => (string)((JArray)(china_ ? china : america)[k])[0];
        }

        /// <summary>The ten most valuable firms of some years, the largest first; what each of them was worth then, as far as it is known; and what in the chain does work like theirs.</summary>
        public sealed class Top
        {
            public string what, basis, source, url;
            public int[] years;
            public string[][] lists;
            public Dictionary<string, float[]> worth;
            public Dictionary<string, string> like;
        }

        public string asOf, what;
        public Swap[] swaps = Array.Empty<Swap>();

        /// <summary>One short line for each law, or for each of its cases, with the number that proves it.</summary>
        public Dictionary<string, string[]> proof = new Dictionary<string, string[]>();

        /// <summary>By law and thing: words for why it is at work there that say it more exactly than the law's own.</summary>
        public JObject why;

        /// <summary>By law: what else speaks against it, or against its play. {deep}: how much of a lead is left after ten years behind a deep moat, of a hundred.</summary>
        public Dictionary<string, string> against = new Dictionary<string, string>();

        public Cash cash;
        public Learning learn;
        public Sizes big;
        public Blows blows;
        public Top top;

        [JsonIgnore] public ChainNet Net;
        [JsonIgnore] public ChainField Field;

        public static LawFacts Load(string text) => string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<LawFacts>(text);

        /// <summary>
        /// The number that proves a law, in one line. The short line counts only while every number in it still stands in the law itself
        /// (or is what is left of a hundred by it), in figures or in words; else the law's own words do.
        /// </summary>
        public string ProofOf(ChainField.Law law, int round)
        {
            if (law == null) return "";
            if (proof.TryGetValue(law.id, out string[] lines) && lines.Length > 0)
            {
                string line = lines[round % lines.Length];
                HashSet<string> known = new HashSet<string>(Numbers(law.number + " " + law.what + " " + law.more));
                bool holds = true;
                foreach (string n in Numbers(line)) holds &= known.Contains(n) || float.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out float x) && known.Contains((100 - x).ToString(CultureInfo.InvariantCulture));
                if (holds) return line;
            }

            return string.IsNullOrEmpty(law.number) ? "" : char.ToUpperInvariant(law.number[0]) + law.number.Substring(1) + ".";
        }

        static readonly Regex Number = new Regex(@"\d+(\.\d+)?|[a-z]+", RegexOptions.IgnoreCase);

        static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            { "one", null }, { "two", "2" }, { "three", "3" }, { "four", "4" }, { "five", "5" }, { "six", "6" }, { "seven", "7" }, { "eight", "8" }, { "nine", "9" }, { "ten", "10" }, { "twelve", "12" }, { "twenty", "20" },
            { "half", "1/2" }, { "halves", "1/2" }, { "third", "1/3" }, { "quarter", "1/4" }, { "fifth", "1/5" }, { "fifths", "1/5" }, { "tenth", "1/10" }, { "twice", "2" }, { "double", "2" }
        };

        static IEnumerable<string> Numbers(string text)
        {
            foreach (Match m in Number.Matches(text ?? ""))
            {
                if (char.IsDigit(m.Value[0])) yield return m.Value;
                else if (Words.TryGetValue(m.Value.ToLowerInvariant(), out string n) && n != null) yield return n;
            }
        }

        /// <summary>Why a law is at work in a thing: the exact words where there are some, with what stays of a dollar there from the one place that counts it.</summary>
        public string WhyOf(ChainField.Law law, ChainField.Seen seen)
        {
            string says = (string)why?[law.id]?[seen.id];
            if (says == null) return seen.why;
            if (says.IndexOf('{') < 0) return says;
            ChainField.Moat moat = Field?.Of(Of(seen.id));
            if (moat == null) return seen.why;
            // the last year that is whole
            int whole = int.Parse(asOf.Substring(0, 4), CultureInfo.InvariantCulture) - 1;
            for (int i = moat.margin.Length - 1; i >= 0; i--)
            {
                if (moat.margin[i][0] > whole || moat.margin[i][1] <= 0) continue;
                return says.Replace("{cents}", Mathf.RoundToInt(100 * moat.margin[i][1]).ToString(CultureInfo.InvariantCulture)).Replace("{year}", ((int)moat.margin[i][0]).ToString(CultureInfo.InvariantCulture));
            }

            return seen.why;
        }

        /// <summary>What speaks against a law: its own words, and what its play leaves out.</summary>
        public string AgainstOf(ChainField.Law law) =>
            !against.TryGetValue(law.id, out string more) ? law.against : law.against + " " + more.Replace("{deep}", Mathf.RoundToInt(100 * Field.LeadLeft(true, 10)).ToString(CultureInfo.InvariantCulture));

        public ChainNet.Node Of(string id) => id == null ? null : Net?.Of(id);

        /// <summary>What the name of the list works on: the mix of the thing of the chain that is like it.</summary>
        public Vector3 WorksLike(string name)
        {
            ChainNet.Node n = top != null && top.like.TryGetValue(name, out string id) ? Of(id) : null;
            return n?.works == null ? new Vector3(1, 0, 0) : new Vector3((float)n.works[0], (float)n.works[1], (float)n.works[2]);
        }

        /// <summary>What the firms and trades of a land that stand in the chain work on, each as much as goes through it.</summary>
        public Vector3 WorksOf(string zone)
        {
            Vector3 sum = Vector3.zero;
            if (Net != null)
            {
                foreach (ChainNet.Node n in Net.Nodes)
                {
                    if (n.zone == zone && n.works != null) sum += (float)n.usd * new Vector3(n.works[0], n.works[1], n.works[2]);
                }
            }

            float all = sum.x + sum.y + sum.z;
            return all > 0 ? sum / all : new Vector3(1, 0, 0);
        }
    }
}
