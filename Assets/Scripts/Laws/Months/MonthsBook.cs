using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// What "Six months" shows (Data/frontier/months.json, written by Tools/laws/now/export.py): the lines that are counted today, each
    /// with its past, where it stands and what may come by the last day, and the questions that are answered with yes or no by then.
    /// Every number and every word of a forecast comes from the file; how a number is written is <see cref="MonthsNumbers"/>'s.
    /// </summary>
    public sealed class MonthsBook
    {
        public const string Path = "Data/frontier/months";

        public sealed class Line
        {
            public string id = "", name = "", full = "", unit = "", group = "", made = "", scale = "log", say = "", law = "", of = "", source = "", url = "";

            /// <summary>Its place among those of the first glance, 0 where it is none of them.</summary>
            public int glance;

            /// <summary>Where it stands today, and the middle of what may come; half of it lies in the first pair, eight of ten in the second.</summary>
            public float now, middle;

            public float[] half = Array.Empty<float>(), eighty = Array.Empty<float>();

            /// <summary>What was counted: the year with its fraction, and the value.</summary>
            public float[][] points = Array.Empty<float[]>();

            /// <summary>Where the same law pointed at the clocks before: the clock, the day it spoke of, what it said, what came.</summary>
            public float[][] past = Array.Empty<float[]>();

            /// <summary>Where its law alone points, when that is a step larger than the range around it: then half of the step is said.</summary>
            public float? whole;

            /// <summary>Where half the step leads, when the whole one is nearly as large as that.</summary>
            public float? halved;

            /// <summary>What others say of it, in one or two sentences; empty where nobody whose record is counted spoke.</summary>
            public string beside = "";

            /// <summary>The questions that hang on it.</summary>
            public string[] asks = Array.Empty<string>();

            /// <summary>The best so far: it stands until it is broken, and does not climb from count to count.</summary>
            public bool record;

            /// <summary>Only counted: it has its counts and where it stands, and nothing of what may come.</summary>
            public bool counted;

            /// <summary>A share of something whole: it cannot climb past its ceiling.</summary>
            [JsonIgnore] public bool Ceiling => scale == "share";

            /// <summary>On a scale of tens; else on a plain one.</summary>
            [JsonIgnore] public bool Tens => scale == "log";
        }

        public sealed class Voice
        {
            public string who = "", said = "", url = "";
            public float p;
        }

        public sealed class Ask
        {
            public string id = "", group = "", text = "", by = "", settles = "", odd = "", made = "";

            /// <summary>The chance that it comes true: all voices together, ours, the market's, those with a counted record, the machine that read everything.</summary>
            public float said;

            public float? ours, market, others, reader;

            /// <summary>The chance with the whole step of the line it hangs on, where half of it is counted in; and with half of it, where the whole is.</summary>
            public float? whole, halved;
            public Voice[] who = Array.Empty<Voice>();

            /// <summary>The line it hangs on, by its id; null where there is none.</summary>
            public string from;

            /// <summary>Its place among those that matter most, 0 where it is none of them.</summary>
            public int matters;
        }

        /// <summary>A day of the half year that is set for something: an election, a report, a plant that is to be finished.</summary>
        public sealed class Date
        {
            public string id = "", day = "", sure = "", name = "", made = "", say = "", hangs = "", source = "", url = "";

            /// <summary>The words for the time where nobody has named the day ("January", "about 24 February", "by 31 March"); empty where the day itself is meant.</summary>
            public string when = "";

            /// <summary>One of those whose names stand in the picture at rest.</summary>
            public bool named;

            /// <summary>The day, read from <see cref="day"/>.</summary>
            [JsonIgnore] public DateTime At;
        }

        /// <summary>The forecasts are invented, to build and to look at the picture.</summary>
        [JsonProperty("try")] public bool trial;

        /// <summary>The day the forecasts speak of ("2027-06-30"); today and that day as a year with its fraction.</summary>
        [JsonProperty("for")] public string until = "";

        public float today, end;
        public string[] groups = Array.Empty<string>();
        public Dictionary<string, string> laws = new Dictionary<string, string>();
        public Line[] lines = Array.Empty<Line>();
        public Ask[] asks = Array.Empty<Ask>();

        /// <summary>What each page says at its top, white and grey under it, by the page's word; and the dates, the earliest first, with the words for how sure each is.</summary>
        public Dictionary<string, string[]> titles = new Dictionary<string, string[]>();
        public Dictionary<string, string> sure = new Dictionary<string, string>();
        public Date[] dates = Array.Empty<Date>();

        /// <summary>Reads the file. Null where there is none, or none that can be drawn; a line or a question that lacks what its picture needs is left out and named in the log.</summary>
        public static MonthsBook Load(string text)
        {
            MonthsBook b = string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<MonthsBook>(text);
            if (b == null) return null;
            if (!DateTime.TryParseExact(b.until, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) || b.today <= 0 || b.end <= b.today || b.groups == null || b.laws == null || b.lines == null || b.asks == null)
            {
                Debug.LogError("[Why] " + Path + ": no day the forecasts are for, or no lines; the picture is left out");
                return null;
            }

            b.lines = Array.FindAll(b.lines, l => Whole(l?.id, b.Lacks(l)));
            b.asks = Array.FindAll(b.asks, a => Whole(a?.id, Lacks(a)));
            b.titles ??= new Dictionary<string, string[]>();
            b.sure ??= new Dictionary<string, string>();
            b.dates = Array.FindAll(b.dates ?? Array.Empty<Date>(), d => Whole(d?.id, Lacks(d)));
            Array.Sort(b.dates, (x, y) => x.At != y.At ? x.At.CompareTo(y.At) : string.CompareOrdinal(x.id, y.id));
            return b;
        }

        static bool Whole(string id, string lacks)
        {
            if (lacks != null) Debug.LogError($"[Why] {Path}: '{id}' is left out, {lacks}");
            return lacks == null;
        }

        /// <summary>What a line lacks that its picture needs, or null; what may be missing is made empty, and what was counted after today is not shown.</summary>
        string Lacks(Line l)
        {
            if (string.IsNullOrEmpty(l?.id) || string.IsNullOrEmpty(l.name)) return "it has no name";
            l.unit ??= "";
            l.say ??= "";
            l.law ??= "";
            l.source ??= "";
            l.url ??= "";
            l.beside ??= "";
            l.asks ??= Array.Empty<string>();
            bool Holds(float v) => !float.IsNaN(v) && !float.IsInfinity(v) && (!l.Tens || v > 0);
            if (l.counted)
            {
                // nothing is foretold of it, whatever a file says
                (l.half, l.eighty, l.past, l.middle) = (Array.Empty<float>(), Array.Empty<float>(), Array.Empty<float[]>(), 0);
                l.whole = l.halved = null;
                if (!Holds(l.now)) return "a number of it cannot stand on its scale";
            }
            if (!l.counted)
            {
                l.past = Array.FindAll(l.past ?? Array.Empty<float[]>(), p => p != null && p.Length > 3 && Holds(p[2]) && Holds(p[3]));
                if (l.half?.Length != 2 || l.eighty?.Length != 2) return "it has no range";
                if (!Holds(l.now) || !Holds(l.middle) || !Array.TrueForAll(l.half, Holds) || !Array.TrueForAll(l.eighty, Holds)) return "a number of it cannot stand on its scale";
            }
            if (l.points == null || !Array.TrueForAll(l.points, p => p != null && p.Length > 1 && Holds(p[1]))) return "a count of it cannot stand on its scale";
            l.points = Array.FindAll(l.points, p => p[0] <= today + 0.001f);
            return l.points.Length == 0 ? "nothing was counted" : null;
        }

        static string Lacks(Date d)
        {
            if (string.IsNullOrEmpty(d?.id) || string.IsNullOrEmpty(d.name)) return "it has no name";
            d.say ??= "";
            d.hangs ??= "";
            d.source ??= "";
            d.url ??= "";
            d.made ??= "";
            d.sure ??= "";
            return DateTime.TryParseExact(d.day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d.At) ? null : "it has no day";
        }

        static string Lacks(Ask a)
        {
            if (string.IsNullOrEmpty(a?.id) || string.IsNullOrEmpty(a.text)) return "it asks nothing";
            a.by ??= "";
            a.settles ??= "";
            a.odd ??= "";
            a.who = Array.FindAll(a.who ?? Array.Empty<Voice>(), v => v?.who != null);
            foreach (Voice v in a.who) v.said ??= "";
            return a.said >= 0 && a.said <= 1 ? null : "its chance is none";
        }

        public Line Of(string id) => Array.Find(lines, l => l.id == id);

        public Ask Asked(string id) => Array.Find(asks, a => a.id == id);

        /// <summary>
        /// What is set for this line or question from today on, the next first, at most so many. The day that answers a question is always among
        /// them, and a line is met on the days of its questions too.
        /// </summary>
        public List<Date> SetFor(string id, int most)
        {
            List<Date> found = new List<Date>();
            Ask ask = Asked(id);
            foreach (Date d in dates)
            {
                if (d.hangs == id || ask == null && d.hangs.Length > 0 && Asked(d.hangs)?.from == id) found.Add(d);
            }

            if (found.Count <= most) return found;
            Date answers = ask == null ? null : found.Find(d => d.day == ask.by);
            if (answers != null && found.IndexOf(answers) >= most) found[most - 1] = answers;
            found.RemoveRange(most, found.Count - most);
            return found;
        }

        /// <summary>The colour of what a thing is made of, as the facets know it: matter, life, mind; money is grey.</summary>
        public static int Tier(string made) => made == "matter" ? ClockMesh.Matter : made == "life" ? ClockMesh.Life : made == "money" ? ClockMesh.White : ClockMesh.Mind;

        /// <summary>The value of a line in a year of its past: straight from count to count on its own scale, today's after the last; NaN before the first.</summary>
        public static float At(Line l, float year)
        {
            float[][] p = l.points;
            if (p.Length == 0 || year < p[0][0]) return float.NaN;
            for (int i = 1; i < p.Length; i++)
            {
                if (year > p[i][0]) continue;
                float t = p[i][0] > p[i - 1][0] ? (year - p[i - 1][0]) / (p[i][0] - p[i - 1][0]) : 1;
                return l.Tens && p[i - 1][1] > 0 && p[i][1] > 0
                    ? (float)Math.Exp(Math.Log(p[i - 1][1]) + t * (Math.Log(p[i][1]) - Math.Log(p[i - 1][1])))
                    : p[i - 1][1] + t * (p[i][1] - p[i - 1][1]);
            }

            return p[p.Length - 1][1];
        }
    }
}
