using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why
{
    /// <summary>A named point of the graph in data space, used by labels, the director and the camera.</summary>
    public sealed class Anchor
    {
        public string Key;          // "kind:id"
        public string Label;        // display name
        public string Blurb;        // one or two sentences, may be null
        public GraphLevel Level;
        public double YearsAgo;     // start (or the moment) of the thing
        public double EndYearsAgo;  // end of the thing (0 = extant); equal to YearsAgo for moments
        public double BeganYearsAgo; // the true start, where YearsAgo is only the place to fly to (0: YearsAgo is the start)
        public double Step;         // the source knows the years only in steps this long: a card says "about" and a round year (0: exact)
        public float Y;
        public float Rho;
        public IdRange Ids = IdRange.Empty;
        public int Tier = 2;        // 1 = always labeled, 2 = mid zoom, 3 = close

        /// <summary>
        /// A point of something drawn in plain world space beside the timeline (a diagram of the economy scene):
        /// the anchor is there under every warp, and <see cref="YearsAgo"/>, <see cref="Y"/> and <see cref="Rho"/>
        /// only describe the moment it is about.
        /// </summary>
        public Vector3? Fixed;

        /// <summary>What a date begins with that its source knows only roughly.</summary>
        public const string About = "about ";

        /// <summary>A date of this thing in words, no finer than its source knows it.</summary>
        public string When(double yearsAgo)
        {
            double now = DeepTime.NowYear;
            return Step > 0 && yearsAgo > Step
                ? About + DeepTime.FormatYearsAgo(now - DeepTime.RoundYear(now - yearsAgo, Step), now)
                : DeepTime.FormatYearsAgo(yearsAgo, now);
        }

        /// <summary>Arc of the anchor point (the start of the thing).</summary>
        public float U => DeepTime.Arc(YearsAgo);

        public Vector3 Data => new Vector3(U, Y, Rho);

        public Vector3 World => Fixed ?? GraphWarp.ToWorld(U, Y, Rho);

        /// <summary>Where the anchor is in the world under a warp (e.g. the one a view preset is heading to).</summary>
        public Vector3 WorldUnder(WarpState warp) => Fixed ?? GraphWarp.ToWorld(U, Y, Rho, warp);
    }

    /// <summary>
    /// Thread-safe registry of anchors keyed "kind:id" (see Docs/ARCHITECTURE.md). Layers register while
    /// preparing; "time:&lt;yearsAgo&gt;" and "now" resolve dynamically.
    /// </summary>
    public static class Anchors
    {
        static readonly Dictionary<string, Anchor> map = new Dictionary<string, Anchor>(StringComparer.Ordinal);
        static readonly object gate = new object();

        public static void Clear()
        {
            lock (gate) map.Clear();
        }

        public static void Register(Anchor anchor)
        {
            if (anchor == null || string.IsNullOrEmpty(anchor.Key)) return;
            lock (gate) map[anchor.Key] = anchor;
        }

        public static IReadOnlyList<Anchor> All()
        {
            lock (gate) return new List<Anchor>(map.Values);
        }

        public static bool TryGet(string key, out Anchor anchor)
        {
            anchor = null;
            if (string.IsNullOrEmpty(key)) return false;
            key = key.Trim();

            if (key == "now")
            {
                // (where the whole clock is seen, from above, the end of the path is its foot: the height of the people lies over an earlier year)
                anchor = new Anchor
                {
                    Key = key, Label = "Now", Level = GraphLevel.Matter, YearsAgo = 0, EndYearsAgo = 0,
                    Y = GraphWarp.Target.Unroll < 0.5f ? GraphStyle.MatterY : GraphStyle.HumansY, Rho = 0, Tier = 1
                };
                return true;
            }

            if (key.StartsWith("time:", StringComparison.Ordinal))
            {
                if (!double.TryParse(key.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture,
                        out double ya)) return false;
                anchor = new Anchor
                {
                    Key = key, Label = DeepTime.FormatYearsAgo(ya, DeepTime.NowYear), Level = GraphLevel.Matter,
                    YearsAgo = ya, EndYearsAgo = ya, Y = GraphStyle.MatterY, Rho = -0.05f, Tier = 1
                };
                return true;
            }

            lock (gate) return map.TryGetValue(key, out anchor);
        }
    }
}
