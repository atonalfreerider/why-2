using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The laws one person's place in the river is drawn by: how broad the river is, how its hundred strands lie, how many
    /// of them stay, how large the light of what stays is, and what stays when more runs past or fewer could do the work. Metres of
    /// the person: x to their right, y up from the water, z upstream, where they look. Plain functions, any thread.
    /// </summary>
    public static class PersonLaw
    {
        // ---------------------------------------------------------------- the measures of the stage

        /// <summary>The stage's zero stands a belt's height over the ground; someone grown is this tall; half the breadth of a place in the river.</summary>
        public const float Belt = 0.93f, Tall = 1.72f, Half = 0.19f;

        public const int Strands = 100;

        /// <summary>How broad a river is: one notch of .42 m for each step of ten in dollars a year, nothing at $100.</summary>
        public static float Breadth(double flows) => 0.42f * Mathf.Max(0.4f, (float)Math.Log10(Math.Max(1, flows)) - 2);

        /// <summary>How thick one strand is (one sigma of its light): a hundredth of the river, 1.75 times as thick for ten times as much money.</summary>
        public static float Thick(double flows) =>
            Mathf.Clamp(0.0021f * Mathf.Pow(1.75f, (float)Math.Log10(Math.Max(1, flows)) - 5.955f), 0.0011f, Mathf.Max(0.0011f, 0.42f * Breadth(flows) / Strands));

        /// <summary>The bed a river runs in: a brook is narrower than its bed, so it still finds a way round someone.</summary>
        public static float Bed(float breadth) => Mathf.Max(breadth, 6 * Half);

        /// <summary>One of the hundred: where it runs when nobody stands in it (a part of the breadth, -.5 to .5), what it is made of, and its chance.</summary>
        public struct Strand
        {
            public float Rest, Chance;
            public int Tier;
        }

        /// <summary>A hundred strands in the colours of the work: things along the banks, care, and knowledge in the middle.</summary>
        public static Strand[] Hundred(float[] works)
        {
            Strand[] all = new Strand[Strands];
            float[] key = new float[Strands];
            int[] order = new int[Strands], parts = Parts(works);
            for (int i = 0; i < Strands; i++)
            {
                all[i].Rest = (i + 0.5f) / Strands - 0.5f + (Chance(i, 3) - 0.5f) * 0.6f / Strands;
                all[i].Chance = Chance(i, 5);
                key[i] = -Mathf.Abs(all[i].Rest) - 0.028f * Bell(Chance(i, 4));
                order[i] = i;
            }

            Array.Sort(key, order);
            for (int k = 0; k < Strands; k++) all[order[k]].Tier = k < parts[0] ? 0 : k < parts[0] + parts[1] ? 1 : 2;
            return all;
        }

        /// <summary>Whole numbers that add up to a hundred.</summary>
        public static int[] Parts(float[] of)
        {
            float sum = Mathf.Max(1e-6f, of[0] + of[1] + of[2]);
            int[] n = new int[3];
            float[] left = new float[3];
            int all = 0;
            for (int i = 0; i < 3; i++)
            {
                float x = of[i] / sum * 100;
                all += n[i] = Mathf.FloorToInt(x);
                left[i] = x - n[i];
            }

            while (all < 100)
            {
                int most = left[0] >= left[1] && left[0] >= left[2] ? 0 : left[1] >= left[2] ? 1 : 2;
                n[most]++;
                left[most] = -1;
                all++;
            }

            return n;
        }

        /// <summary>
        /// The way of slow water round a body in a channel, exactly: the place (x across, y upstream) of the strand that rests at s, phi along it.
        /// Mirrors PnRound in WhyPerson.hlsl.
        /// </summary>
        public static Vector2 Round(float s, float phi, float bed)
        {
            float al = Mathf.PI * Half / bed, k = Mathf.PI / bed, most = 9 / k, far = Mathf.Max(0, phi - most);
            float a = Mathf.Min(phi, most) * k, b = s * k;
            float shr = (float)Math.Sinh(a) * Mathf.Cos(b), shi = (float)Math.Cosh(a) * Mathf.Sin(b), ca = Mathf.Cos(al), sa = Mathf.Sin(al);
            Vector2 z = Root(ca * ca * (shr * shr - shi * shi) - sa * sa, ca * ca * 2 * shr * shi);
            if (z.y * s < 0) z = -z;
            Vector2 w = z + Root(z.x * z.x - z.y * z.y + 1, 2 * z.x * z.y);
            return new Vector2(Mathf.Atan2(w.y, w.x) * bed / Mathf.PI, Mathf.Log(w.magnitude) * bed / Mathf.PI + far);
        }

        static Vector2 Root(float re, float im)
        {
            float m = Mathf.Sqrt(re * re + im * im);
            return new Vector2(Mathf.Sqrt(Mathf.Max(0, 0.5f * (m + re))), Mathf.Sqrt(Mathf.Max(0, 0.5f * (m - re))) * (im < 0 ? -1 : 1));
        }

        /// <summary>How far to the side the strand that rests at s runs, u metres upstream of the body (below 0: behind it, where the water closes again).</summary>
        public static float Across(float s, float u, float bed)
        {
            if (Mathf.Abs(s) < 1e-4f) s = 1e-4f;
            if (u <= 0)
            {
                float x0 = Round(s, 1e-4f, bed).x;
                return x0 + (s - x0) * (1 - Mathf.Exp(-Mathf.Pow(-u / 0.57f, 1.6f)));
            }

            float lo = 0, hi = u + 1;
            for (int i = 0; i < 26; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (Round(s, mid, bed).y < u) lo = mid;
                else hi = mid;
            }

            return Round(s, 0.5f * (lo + hi), bed).x;
        }

        // ---------------------------------------------------------------- what stays

        /// <summary>The largest share of its river that anyone in the data keeps.</summary>
        public const double MostKept = 0.85;

        /// <summary>
        /// The pattern in 42 kinds of work: ten times the river, 2.31 times as much stays; one step harder to replace, 3.23 times. With the land one
        /// works in the two explain 86 of 100 of the differences; one person can be four times off.
        /// </summary>
        public const double TenTimesRiver = 2.31, OneStepRarer = 3.23;

        /// <summary>What is kept when 10^river times as much runs past and the work is so many steps rarer.</summary>
        public static double Keeps(double own, double flows, float river, float rarer)
        {
            double most = Math.Max(MostKept, own / Math.Max(1, flows)) * flows * Math.Pow(10, river);
            return Math.Min(most, own * Math.Pow(TenTimesRiver, river) * Math.Pow(OneStepRarer, rarer));
        }

        /// <summary>How many of the hundred stay.</summary>
        public static int Stay(double share) => Mathf.Clamp((int)Math.Round(100 * share), 0, Strands);

        /// <summary>The radius of the round light of so many dollars a year: its area is the money, in every picture.</summary>
        public static float Pool(double usd) => 0.098f * Mathf.Sqrt((float)(Math.Max(0, usd) / 100000));

        /// <summary>More than this a year no body holds: it rises over the head and is counted, one golden point for what a cashier keeps.</summary>
        public const double BodyHolds = 376000, Point = 34220, MostPoints = 183841;

        /// <summary>How large the light in the chest is, and the gold in its middle.</summary>
        public static Vector2 Heart(double usd, double goldFrom) => new Vector2(Pool(Math.Min(usd, BodyHolds)), Pool(Math.Max(0, Math.Min(usd, BodyHolds) - goldFrom)));

        /// <summary>How many golden points rise over a head.</summary>
        public static int Points(double usd) => (int)Math.Round(Math.Max(0, usd - BodyHolds) / Point);

        // ---------------------------------------------------------------- the moat

        /// <summary>
        /// Over the 42 kinds of work a newcomer needs 3.65 times as many years with every step of rarity (the two go together closely, r = .90):
        /// so the years that were judged for one of them move when what protects them is made more or less.
        /// </summary>
        public const float OneStepYears = 3.65f;

        public static float Years(float years, float rarer) => years * Mathf.Pow(OneStepYears, rarer);

        /// <summary>The word for so many years, by the rule of the whole app; under a year there is no moat.</summary>
        public static string Word(float years) => years >= ChainField.Deep ? "deep" : years >= 1 ? "shallow" : "none";

        /// <summary>
        /// The odds, a year, that what wears down a moat takes the work away for good, on top of what happens to everyone who works (1.5 of 100 a
        /// year): assumed, from how much of the work a machine could do, how long a newcomer needs, and how many such jobs go in ten years.
        /// </summary>
        public static double Wears(PersonNet.Work w, float rarer)
        {
            if (w == null) return 0;
            const double everyone = 0.015;
            double open = 1 / (1 + 0.5 * Years(w.Moat.years, rarer)), of = 0;
            switch (w.Moat.by)
            {
                case "technology": of = 2 * Math.Max(0.3, w.machine) * (0.4 + 0.6 * open); break;
                case "rivals": of = open; break;
                case "rules":
                case "environment": of = 0.6 * (0.5 + 0.5 * open); break;
            }

            return everyone * of + Math.Max(0, -(w.growth ?? 0)) / 10;
        }

        // ---------------------------------------------------------------- the years ahead

        /// <summary>Metres from the chest at which a year of the future lies: the next ones far apart, later ones closer.</summary>
        public static float Ahead(float years) => 1.9f * (0.24f + 0.76f * Mathf.Log(1 + 1.4f * Mathf.Max(0, years)) / 2.70805f);

        /// <summary>The year at a distance from the chest.</summary>
        public static float YearAt(float ahead) => (Mathf.Exp((ahead / 1.9f - 0.24f) / 0.76f * 2.70805f) - 1) / 1.4f;

        /// <summary>The last year that is drawn.</summary>
        public const int LastYear = 20;

        /// <summary>
        /// Where each kind of output has its light: degrees away from straight ahead, and round from the top to the right. So that none covers
        /// another, seen from the front and from the side.
        /// </summary>
        public static Vector2 Direction(string output)
        {
            switch (output)
            {
                case "good-name": return new Vector2(60, -75);
                case "content": return new Vector2(57, -38);
                case "made-once": return new Vector2(59, -22);
                case "teaching": return new Vector2(45, -7);
                case "own-learning": return new Vector2(55, 6);
                case "founder-share": return new Vector2(42, 22);
                case "capital": return new Vector2(36, 33);
                case "money-lent": return new Vector2(50, 58);
                case "rented-home": return new Vector2(38, 62);
                case "business": return new Vector2(45, 74);
                case "hours": return new Vector2(15, 22);
                case "craft": return new Vector2(20, -63);
                case "kin-care": return new Vector2(33, 113);
                default: return new Vector2(36, -92);
            }
        }

        /// <summary>Its name stands to the left of the light: those on the left side, but for the good name, that has the vapour there.</summary>
        public static bool Left(string output) => Direction(output).y < -15 && output != "good-name";

        /// <summary>How much a place that grows draws, from its growth a year (a part of one).</summary>
        public static float Pull(float growth) => Mathf.Clamp(0.45f + 1.2f * growth, 0.06f, 1);

        // ---------------------------------------------------------------- being seen

        /// <summary>How high over the water so many followers, or views, stand: ten times as many, .94 m higher.</summary>
        public static float Height(double followers) => 0.65f + 0.94f * ((float)Math.Log10(Math.Max(1, followers)) - 2);

        // ---------------------------------------------------------------- chance

        /// <summary>A number from 0 to 1 that is always the same for the same two.</summary>
        public static float Chance(int i, int k)
        {
            unchecked
            {
                uint h = (uint)i * 0x9E3779B1u ^ (uint)k * 0x85EBCA77u ^ 0x5bd1e995u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h >> 8) * (1f / 16777216f);
            }
        }

        /// <summary>The place on a bell curve below which this share lies.</summary>
        public static float Bell(float share) => FrontierPerson.Normal(share);
    }
}
