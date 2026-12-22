using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Domination
{
    /// <summary>One kind inside a stratum (cattle, cropland, metal ores), with the highlight id its points carry.</summary>
    public sealed class StratumKind
    {
        public string Id, Name;
        public Series Values;
        public int HighlightId;
    }

    /// <summary>
    /// One stratum of the human footprint as a body that grows along the path of time. The area of its cross-section follows its
    /// quantity, on a scale of its own that ends at the same size today, so the bodies compare how each grew. Its kinds share the
    /// cross-section as sectors. Pure managed code (worker thread).
    /// </summary>
    public sealed class Stratum
    {
        /// <summary>Graph context keys of the strata.</summary>
        public const string FarmKey = "domination.farm", MineralsKey = "domination.minerals", WildKey = "domination.wild";

        /// <summary>Radius today in units of height (the strata lie 0.23 apart), and how far beside the clock's inner track all run.</summary>
        public const float RadiusNow = 0.104f, Rho = 0.25f;

        public string Name;
        public float Y;

        /// <summary>The first year of the body.</summary>
        public double Start;

        public readonly List<StratumKind> Kinds = new List<StratumKind>();

        /// <summary>The quantity in a year, and the one whose radius is <see cref="RadiusNow"/>.</summary>
        public Func<double, double> Quantity;

        public double Reference;

        /// <summary>The share of the cross-section a kind has in a year (all kinds: 1).</summary>
        public Func<int, double, double> Share;

        public float Radius(double year) => RadiusNow * (float)Math.Sqrt(Math.Max(Quantity(year), 0) / Math.Max(Reference, 1e-12));

        /// <summary>The middle of the body in a year (data space).</summary>
        public Vector3 Center(double year, double now) => new Vector3(DeepTime.Arc(Math.Max(now - year, 1e-6)), Y, Rho);

        /// <summary>A quantity in words, two digits of it: "8.2 billion", "45 million".</summary>
        public static string InWords(double quantity)
        {
            System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            string Digits(double x) => x >= 9.95 ? Math.Round(x).ToString("0", c) : x.ToString("0.#", c);
            if (quantity >= 1e9) return Digits(quantity / 1e9) + " billion";
            if (quantity >= 1e6) return Digits(quantity / 1e6) + " million";
            return Math.Round(quantity).ToString("#,0", c);
        }
    }
}
