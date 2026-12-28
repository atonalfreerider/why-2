using System;
using System.Collections.Generic;
using Newtonsoft.Json;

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

            /// <summary>The questions that hang on it.</summary>
            public string[] asks = Array.Empty<string>();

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
            public Voice[] who = Array.Empty<Voice>();

            /// <summary>The line it hangs on, by its id; null where there is none.</summary>
            public string from;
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

        public static MonthsBook Load(string text) => string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<MonthsBook>(text);

        public Line Of(string id) => Array.Find(lines, l => l.id == id);

        public Ask Asked(string id) => Array.Find(asks, a => a.id == id);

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
