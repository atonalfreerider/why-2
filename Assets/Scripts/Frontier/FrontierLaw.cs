using System;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The one law of the frontier, valid at every zoom and for everything that stands or floats there:
    ///
    ///   ground area = the power of the land, everyone in it has the same patch of it; height = what they own, one step up = ten times more.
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

        // ---------------------------------------------------------------- colours
        //
        // On the map a light is coloured by what its height says: gold for the richest and the most seen, fading through pale grey to dark grey.
        // Steel is the state. The hues of the clock's three tiers (red matter, green life, blue mind: GraphStyle, FrontierTiers) say what a thing
        // is made of: goods on their way, what lies open, a head.

        /// <summary>People as such and everything plain.</summary>
        public static readonly Color People = new Color(0.72f, 0.73f, 0.75f);

        /// <summary>Wealth beyond the ordinary: more than a million dollars, or what a company keeps beyond a tenth of what it sells.</summary>
        public static readonly Color Capital = new Color(1f, 0.72f, 0.26f);

        /// <summary>The same in type: a step paler.</summary>
        public static readonly Color Gilt = Color.Lerp(Capital, Color.white, 0.3f);

        /// <summary>Money on its way that is not gold, as light (raw numbers for a shader, as <see cref="Color.linear"/> gives them).</summary>
        public static readonly Color Rest = new Color(0.34f, 0.35f, 0.38f);

        // by what is owned, in steps of money: below $1,000, $10,000, $100,000, about $600,000, $1 million
        static readonly float[] knots = { 0.30f, 1.04f, 2.00f, 2.78f, 3.00f };

        static readonly Color[] ramp = { new Color(0.28f, 0.29f, 0.32f), new Color(0.46f, 0.48f, 0.51f), new Color(0.72f, 0.73f, 0.75f), new Color(0.95f, 0.85f, 0.60f), Capital };

        /// <summary>
        /// The colour of who owns this much (in steps, <see cref="Money(double)"/>), smoothly from dark grey to gold. As written here for the
        /// interface; meshes and shaders take <see cref="Color.linear"/> (FrWealth in WhyFrontier.hlsl).
        /// </summary>
        public static Color Wealth(float steps)
        {
            int i = 0;
            while (i < knots.Length - 2 && steps > knots[i + 1]) i++;
            return Color.Lerp(ramp[i], ramp[i + 1], Mathf.InverseLerp(knots[i], knots[i + 1], steps));
        }

        /// <summary>
        /// The colour of who is watched by this many: gold from 150 million, pale grey at 30, dark grey below 3 (FrSeen). In small type no
        /// darker than pale grey.
        /// </summary>
        public static Color Watched(double followers, bool type = false)
        {
            float steps = 3f - (8.18f - (float)Math.Log10(Math.Max(1, followers))) * 1.7f;
            return Wealth(type ? Mathf.Max(2, steps) : steps);
        }

        /// <summary>The state: rules, taxes, force.</summary>
        public static readonly Color State = new Color(0.58f, 0.64f, 0.72f);

        /// <summary>For bars that only stand beside another to compare it with.</summary>
        public static readonly Color Quiet = new Color(0.44f, 0.47f, 0.54f);

        /// <summary>The viewer, and attention as such.</summary>
        public static readonly Color Attention = new Color(0.95f, 0.96f, 1f);

        /// <summary>Words in a color of their own, inside a longer text or in a card's row.</summary>
        public static string In(Color color, string words) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + words + "</color>";
    }
}
