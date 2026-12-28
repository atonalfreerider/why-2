using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Why.Laws
{
    /// <summary>
    /// The old clocks as Tools/laws/clock/export.py writes them (Data/laws/clocks.json): 39 cases, every word and number of them ready to be
    /// shown, every place in a picture a number from 0 to 1. The head of that script says what each field means. Nothing is worked out here.
    /// </summary>
    public sealed class ClockBook
    {
        public const string Path = "Data/laws/clocks";

        /// <summary>What it means that a law "beats" the simple guess.</summary>
        public string beat = "";

        public Dictionary<string, ClockTier> tiers = new Dictionary<string, ClockTier>();
        public ClockCase[] cases = Array.Empty<ClockCase>();

        /// <summary>In the order of the overview: matter, life, people, and within a tier from the law that got nearest to the one that was
        /// farthest out. Left and right lead through them in this order.</summary>
        [JsonIgnore] public readonly List<ClockCase> Sorted = new List<ClockCase>();

        public static ClockBook Load(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            ClockBook book = JsonConvert.DeserializeObject<ClockBook>(json);
            if (book?.cases == null || book.cases.Length == 0) return null;
            foreach (ClockCase c in book.cases)
            {
                c.Tier = c.tier == "matter" ? 0 : c.tier == "life" ? 1 : 2;
                book.Sorted.Add(c);
            }

            book.Sorted.Sort((a, b) => a.Tier != b.Tier ? a.Tier - b.Tier : a.ratio != b.ratio ? a.ratio.CompareTo(b.ratio) : string.CompareOrdinal(a.id, b.id));
            return book;
        }

        public ClockCase Of(string id) => Sorted.Find(c => c.id == id);
    }

    /// <summary>How many of a tier's cases the best law won, drew and lost against the best simple guess.</summary>
    public sealed class ClockTier
    {
        public int better, draw, worse, of;
    }

    public sealed class ClockName
    {
        public string id = "", name = "";
    }

    /// <summary>A law that spoke: its miss in words, its miss for the best simple guess's 1, and which law of the book it is (none: empty).</summary>
    public sealed class ClockSpoke
    {
        public string id = "", name = "", miss = "", book = "";
        public float? ratio;
        public bool given;
    }

    public sealed class ClockSource
    {
        public string what = "", source = "", url = "";
    }

    /// <summary>The line of an axis: the texts at its two ends.</summary>
    public sealed class ClockAxis
    {
        public string[] t = Array.Empty<string>(), v = Array.Empty<string>();
    }

    /// <summary>What one law said at one clock: where it stood at the clock and at every distance asked, and how far off it was at the last.</summary>
    public sealed class ClockPath
    {
        public string law = "", name = "", miss = "";
        public float[][] at = Array.Empty<float[]>();
        public string[] said = Array.Empty<string>();

        /// <summary>Which points lie outside the window and were put on its edge: there the path leaves the picture.</summary>
        public int[] off;
    }

    /// <summary>One setting of the clock.</summary>
    public sealed class ClockRun
    {
        public string clock = "", line = "", nearest = "", near = "", among = "";

        /// <summary>The head over the misses, the moment at the chart's right edge (and, of the weather, [place, moment] at its left one), what is
        /// said in place of "The clock stands at", and, where the height is stretched and this run has its own axis, its marks.</summary>
        public string ended = "", end = "", stands = "", scale_note = "";

        public object[] begin;
        public object[][] scale;
        public float t;
        public bool first;
        public float[][] known = Array.Empty<float[]>(), came = Array.Empty<float[]>();
        public ClockPath[] paths = Array.Empty<ClockPath>();
        public ClockAxis axis;
    }

    /// <summary>A row: of "pairs" one thing (what was measured, what the law and the simple guess said), of "miss" one law.</summary>
    public sealed class ClockRow
    {
        public string name = "", measured = "", said = "", guess = "", law = "";
        public float? m, s, g;

        /// <summary>Of "pairs": where nought lies on the rail, and what stands over the rows that share a measure.</summary>
        public float? z;

        public string head = "";

        /// <summary>Of "miss": for each distance its words, the miss in words and the miss on 0..1.</summary>
        public object[][] at;
    }

    /// <summary>A hundred of one group: so many were said to stay (to lose votes), so many did.</summary>
    public sealed class ClockGroup
    {
        public string name = "";
        public int n, said, came;
    }

    public sealed class ClockPoints
    {
        public string said = "", came = "";
    }

    /// <summary>One old clock.</summary>
    public sealed class ClockCase
    {
        public string id = "", tier = "", name = "", title = "", title_for = "", moment = "", why = "", more = "", turned = "", verdict = "", kind = "", note = "";
        public string unit = "", said_name = "", guess_name = "", after = "", counted = "", scale_note = "";
        public object[][] scale;
        public float ratio;
        public int sure, forecasts, of;
        public ClockName won, best_law, best_simple, expected;
        public ClockSpoke[] laws = Array.Empty<ClockSpoke>();
        public ClockSource[] sources = Array.Empty<ClockSource>();
        public bool own, steps;
        public ClockAxis axis;
        public ClockRun[] runs;
        public object[][] ticks;
        public ClockRow[] rows;
        public ClockGroup[] groups;
        public ClockPoints points;

        /// <summary>0 matter, 1 life, 2 people.</summary>
        [JsonIgnore] public int Tier;

        public int FirstRun
        {
            get
            {
                if (runs != null)
                {
                    for (int i = 0; i < runs.Length; i++)
                    {
                        if (runs[i].first) return i;
                    }
                }

                return 0;
            }
        }
    }
}
