using System;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The one law of the frontier, valid at every zoom and for everything that stands or floats there:
    ///
    ///   ground area = people (everyone has the same patch), height = what they own, one step up = ten times more.
    ///
    /// The same ruler reads money on the ground and attention in the air: the third step is a million dollars or a
    /// thousand followers, the sixth a billion dollars or a million followers. Sea level is nothing owned and nobody
    /// watching; below it lies debt. Three steps make a tier: the working ground (people live on what they earn), the
    /// high ground (people live on what they own), and the air (their name moves other people), where no land reaches.
    /// </summary>
    public static class FrontierLaw
    {
        /// <summary>World units of one step (ten times more).</summary>
        public const float StepHeight = 0.16f;

        /// <summary>Dollars at which the scale turns from counting to multiplying: the first step ends at ten of these.</summary>
        public const double Unit = 1000;

        /// <summary>A million dollars: about where what people own earns more than what they spend.</summary>
        public const float HighGround = 3f;

        /// <summary>A billion dollars or a million followers.</summary>
        public const float Air = 6f;

        /// <summary>Where the ruler ends: ten trillion dollars, ten billion followers.</summary>
        public const float Top = 10f;

        /// <summary>
        /// The rank where the ground gives out. Those who own still more own companies, not land, and float above the peaks at
        /// the height of what they have. From afar it ends at about one in 1,000, so no land runs out in a horn; among people
        /// at one in 20,000, so that nearly everyone has ground under their feet.
        /// </summary>
        public static float GroundEnd { get; internal set; } = 3.6f;

        public const float GroundEase = 1.1f;

        /// <summary>
        /// The share of the depth of debt that is drawn. Close up the ground of those who owe falls as deep under the shore as they owe;
        /// from afar it is a shelf round the land, or every coast would hang into the sea.
        /// </summary>
        public static float DebtDepth { get; internal set; } = 1f;

        /// <summary>The rank the ground itself reaches where the people on it rank this high: the same, easing toward its end.</summary>
        public static float GroundRank(float rank)
        {
            float over = rank - (GroundEnd - GroundEase);
            return over <= 0 ? rank : GroundEnd - GroundEase * Mathf.Exp(-over / GroundEase);
        }

        /// <summary>Steps up for an amount owned (negative: owed).</summary>
        public static float Money(double dollars) =>
            (float)(Math.Sign(dollars) * Math.Log10(1 + Math.Abs(dollars) / Unit));

        /// <summary>Steps up for a number of followers.</summary>
        public static float Followers(double followers) => (float)Math.Log10(1 + Math.Max(0, followers));

        /// <summary>The amount owned at a height in steps.</summary>
        public static double Dollars(double steps) => Math.Sign(steps) * (Math.Pow(10, Math.Abs(steps)) - 1) * Unit;

        /// <summary>
        /// A height in steps as it is drawn. Steps of ten flatter the top; at true height (<see cref="FrontierState.TrueHeight"/>)
        /// every dollar is as high as the next and five trillion of them reach the tenth step, so the lands lie flat and only a few
        /// owners and companies stand out. Mirrors FrShown in WhyFrontier.hlsl.
        /// </summary>
        public static float Shown(float steps)
        {
            float t = FrontierRoot.True;
            if (steps < 0) steps *= DebtDepth;
            return t <= 0 ? steps : Mathf.Lerp(steps, (float)(Dollars(steps) / 5e12 * Top), t);
        }

        /// <summary>"$940", "$1.2M", "-$17k", "$839B".</summary>
        public static string Money(double dollars, int digits)
        {
            string s = Short(Math.Abs(dollars), digits);
            return (dollars < -0.5 ? "-$" : "$") + s;
        }

        /// <summary>"940", "12k", "1.2M", "839B": at most <paramref name="digits"/> significant digits.</summary>
        public static string Short(double v, int digits = 2)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            string[] unit = { "", "k", "M", "B", "T" };
            int k = 0;
            // round first, so 999,600 reads 1M and not 1000k
            if (v > 0)
            {
                double p = Math.Pow(10, Math.Floor(Math.Log10(v)) + 1 - digits);
                v = Math.Round(v / p) * p;
            }

            while (v >= 1000 && k < unit.Length - 1)
            {
                v /= 1000;
                k++;
            }

            int whole = v >= 100 ? 3 : v >= 10 ? 2 : 1;
            string f = whole >= digits ? "0" : "0." + new string('#', digits - whole);
            return v.ToString(f, c) + unit[k];
        }

        // ---------------------------------------------------------------- colours: a role each, never reused

        /// <summary>People and their work.</summary>
        public static readonly Color People = new Color(0.30f, 0.50f, 1f);

        /// <summary>Owners and capital.</summary>
        public static readonly Color Capital = new Color(1f, 0.68f, 0.22f);

        /// <summary>What someone moves toward.</summary>
        public static readonly Color Desire = new Color(1f, 0.32f, 0.50f);

        /// <summary>What someone moves away from.</summary>
        public static readonly Color Fear = new Color(0.45f, 0.92f, 1f);

        /// <summary>The state: rules, taxes, force.</summary>
        public static readonly Color State = new Color(0.58f, 0.64f, 0.72f);

        /// <summary>Attention.</summary>
        public static readonly Color Attention = new Color(0.95f, 0.96f, 1f);
    }
}
