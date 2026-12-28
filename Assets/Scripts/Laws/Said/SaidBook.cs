using System;
using Newtonsoft.Json;

namespace Why.Laws
{
    /// <summary>
    /// What "What we said" shows (Data/frontier/said.json, written by Tools/frontier/predict/register/export.py from the two
    /// locked files of forecasts and from what has come since). All words and numbers come ready made: nothing is reckoned here.
    /// </summary>
    public sealed class SaidBook
    {
        public const string Path = "Data/frontier/said";

        /// <summary>Where the marks of one forecast stand on its rail, 0 at its left end to 1 at its right; null: no such mark.</summary>
        public sealed class Rail
        {
            public string left = "", right = "";

            /// <summary>Our range, its middle half and its middle; the simple guess; what came.</summary>
            public float? lo, hi, q1, q3, mid, simple, came;
        }

        public sealed class Plate
        {
            public string id = "", group = "", read = "", locked = "", name = "", ask = "", ours = "", judged = "", simple = "", model = "", closes = "", who = "", note = "";

            /// <summary>0 the register of 22 December, 1 the forecasts of 27 December.</summary>
            public int edition;

            /// <summary>Its colour: 0 matter, 1 life, 2 mind, 3 the steel of states.</summary>
            public int tier;

            /// <summary>The month in which it can be read, counted from January 2027.</summary>
            public int month;

            /// <summary>What came, in words; null while nothing has.</summary>
            public string came;

            /// <summary>Whether we were nearer than the simple guess; null while nothing has come, and where neither was nearer.</summary>
            public bool? nearer;

            public Rail rail = new Rail();
        }

        public sealed class Group
        {
            public string id = "", word = "";

            /// <summary>The two lines over the wall while this group is shown: how many forecasts, and how they stand.</summary>
            public string count = "", state = "";
        }

        public string about = "";

        /// <summary>The year the months are counted from.</summary>
        public int first;

        /// <summary>The last month before today, counted from January 2027: the curtain stands after it.</summary>
        public int asof;

        public Group[] groups = Array.Empty<Group>();
        public Plate[] plates = Array.Empty<Plate>();

        public static SaidBook Load(string text) => string.IsNullOrEmpty(text) ? null : JsonConvert.DeserializeObject<SaidBook>(text);
    }
}
