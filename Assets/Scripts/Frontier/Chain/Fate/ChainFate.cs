using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The look ahead: how many years one looks, how sure every leaf of a thing is then, and what is said of it. Nothing here is a forecast of
    /// one thing: it is counted from what became of others like it (<see cref="ChainField.Fate"/>). Main thread.
    /// </summary>
    public static class ChainFate
    {
        /// <summary>The years one can look ahead; the first is today.</summary>
        public static readonly int[] Stops = { 0, 1, 3, 5, 10 };

        public const int Last = 10;

        /// <summary>
        /// A curve of chances: the chance to be at least so many times as large as today, read by the root of that number, since that is how far
        /// out a leaf hangs. So many texels stand for 1, and there are so many of them.
        /// </summary>
        internal const int PerOne = 16, Samples = 65;

        /// <summary>A row of a table of chances: the curve, after it the part of its gold that is left, and the part of all its leaves that stays.</summary>
        internal const int Row = Samples + 2;

        /// <summary>Stands for the part of its gold that is left where nobody has counted what may become of a thing (WhyFate.hlsl).</summary>
        internal const float NotCounted = -1;

        /// <summary>How long one sees today before the years move on by themselves, how fast they glide, and how long each is looked at on the walk through them.</summary>
        const float Pause = 2f, Glide = 3.4f, Reads = 4.2f;

        static readonly Dictionary<ChainField.Fate, float[]> curves = new Dictionary<ChainField.Fate, float[]>();

        /// <summary>How many years ahead one looks at this moment, and how many were asked for.</summary>
        public static float Years { get; private set; }

        public static float Want { get; private set; }

        /// <summary>The question is asked of the whole tree, or of one thing.</summary>
        public static bool Asked { get; private set; }

        /// <summary>The years have come to rest at those that were asked for.</summary>
        public static bool Settled => Mathf.Abs(Years - Want) < 0.01f;

        static float resting, then;
        static bool goes, pulled, held;

        /// <summary>The walk through the years: which of <see cref="Stops"/> one stands at; -1: there is none.</summary>
        static int walk = -1;

        internal static void Reset()
        {
            curves.Clear();
            Years = Want = 0;
            Asked = goes = held = false;
            walk = -1;
        }

        /// <summary>Asks for a year ahead. By hand: from now on nothing moves on by itself.</summary>
        public static void Look(float years, bool byHand = true)
        {
            Want = Mathf.Clamp(years, 0, Last);
            if (!byHand) return;
            goes = false;
            walk = -1;
        }

        /// <summary>A hand pulls it there: it follows at once.</summary>
        internal static void Pull(float years)
        {
            Look(years);
            pulled = true;
        }

        /// <summary>The hand lets go: only of the years that were counted something can be said, so it comes to rest at the nearest of them.</summary>
        internal static void Rest() => Look(Nearest(Want));

        /// <summary>There at once, and it stays there until nobody asks any more: for the shot list and the walk.</summary>
        internal static void Jump(float years)
        {
            Look(years);
            Years = Want;
            held = true;
        }

        /// <summary>Starts anew from today and moves on to <paramref name="to"/> after a while.</summary>
        internal static void Start(float to, float pause = Pause)
        {
            if (held) return;
            Years = Want = 0;
            then = to;
            resting = pause;
            goes = true;
            walk = -1;
        }

        /// <summary>
        /// Shows somebody how it goes: from today through each of the years that were counted, each for as long as it takes to read what is said
        /// of it. False if nobody looks ahead.
        /// </summary>
        public static bool Walk()
        {
            if (!Asked) return false;
            Look(0);
            held = false;
            resting = Reads;
            walk = 0;
            return true;
        }

        internal static void Tick(bool asked, float dt)
        {
            if (asked && !Asked) Start(Last);
            Asked = asked;
            held &= asked;
            if (!asked) return;
            if (goes && (resting -= dt) <= 0)
            {
                Want = then;
                goes = false;
            }

            if (walk >= 0 && Settled && (resting -= dt) <= 0)
            {
                walk = walk + 1 < Stops.Length ? walk + 1 : -1;
                if (walk > 0) Want = Stops[walk];
                resting = Reads;
            }

            float left = Mathf.Abs(Want - Years);
            pulled &= left > 1e-3f;
            Years = pulled ? Mathf.Lerp(Want, Years, Mathf.Exp(-14 * dt)) : Mathf.MoveTowards(Years, Want, Mathf.Min(Glide, 0.5f + 2.2f * left) * dt);
        }

        // ---------------------------------------------------------------- chances

        /// <summary>The curves of a thing, one after the other for today and for each of the years that were counted.</summary>
        static float[] Curves(ChainField.Fate f)
        {
            if (curves.TryGetValue(f, out float[] all)) return all;
            all = new float[Stops.Length * Samples];
            for (int y = 0; y < Stops.Length; y++)
            {
                for (int k = 0; k < Samples; k++)
                {
                    float r = k / (float)PerOne;
                    all[y * Samples + k] = Chance(f, r * r, Stops[y]);
                }
            }

            return curves[f] = all;
        }

        /// <summary>The chance that a thing is at least so many times as large as today after so many years; today that is sure up to 1.</summary>
        internal static float Chance(ChainField.Fate f, float times, float years) => years <= 0 ? times < 1.0001f ? 1 : 0 : ChainField.Now.AtLeast(f, times, years);

        /// <summary>
        /// How much of what a thing keeps beyond the ordinary (its gold) is left: more behind a deep moat. That was counted for firms; the gold of
        /// a trade is as sure as its other leaves. Any thread.
        /// </summary>
        internal static float Kept(ChainNet.Node n, float years) => n.kind == "company" && ChainField.Now.FateOf(n)?.like is ChainField.Like l ? ChainField.Now.LeadLeft(l.deep, years) : 1;

        /// <summary>Writes the row of a thing for any number of years.</summary>
        internal static void Fill(ChainField.Fate f, float kept, float years, float[] into, int at)
        {
            float[] all = Curves(f);
            int y = 0;
            while (y < Stops.Length - 2 && years > Stops[y + 1]) y++;
            float t = Mathf.InverseLerp(Stops[y], Stops[y + 1], years);
            for (int k = 0, a = y * Samples, b = a + Samples; k < Samples; k++) into[at + k] = Mathf.Lerp(all[a + k], all[b + k], t);
            into[at + Samples] = kept;
            into[at + Samples + 1] = Stays(into, at);
        }

        /// <summary>The row of what is as it is today.</summary>
        internal static void Fill(float[] into, int at, float kept = 1)
        {
            for (int k = 0; k < Samples; k++) into[at + k] = k <= PerOne ? 1 : 0;
            into[at + Samples] = kept;
            into[at + Samples + 1] = 1;
        }

        /// <summary>The part of today's leaves that is there in the middle of all futures.</summary>
        static float Stays(float[] row, int at)
        {
            float sum = 0;
            for (int k = 1; k <= PerOne; k++) sum += 0.5f * (row[at + k - 1] + row[at + k]) * (2 * k - 1);
            return sum / (PerOne * PerOne);
        }

        /// <summary>The chance that it is gone or bought after so many years.</summary>
        internal static float Gone(ChainField.Fate f, float years)
        {
            for (int y = 1; y < Stops.Length; y++)
            {
                if (years <= Stops[y]) return Mathf.Lerp(y > 1 ? f.gone[y - 2] : 0, f.gone[y - 1], Mathf.InverseLerp(Stops[y - 1], Stops[y], years));
            }

            return f.gone[f.gone.Length - 1];
        }

        /// <summary>The number of times today that so many of a hundred do not reach.</summary>
        internal static float Times(ChainField.Fate f, float share, float years)
        {
            if (years <= 0) return 1;
            for (int y = 1; y < Stops.Length; y++)
            {
                if (years <= Stops[y]) return Mathf.Lerp(y > 1 ? ChainField.Now.Times(f, share, y - 2) : 1, ChainField.Now.Times(f, share, y - 1), Mathf.InverseLerp(Stops[y - 1], Stops[y], years));
            }

            return ChainField.Now.Times(f, share, Stops.Length - 2);
        }

        /// <summary>The year on the row nearest to where one looks now.</summary>
        internal static int Nearest(float years)
        {
            int best = 0;
            foreach (int s in Stops)
            {
                if (Mathf.Abs(s - years) < Mathf.Abs(best - years)) best = s;
            }

            return best;
        }

        // ---------------------------------------------------------------- words

        /// <summary>One can ask of it what may become of it: others like it were counted, and the year shown is today.</summary>
        public static bool Known(ChainNet.Node n) => n != null && ChainField.Now?.FateOf(n) != null && ChainState.Net.Today && ChainState.Shock == null;

        /// <summary>It stands on the tree of today, but nobody has counted what became of others like it.</summary>
        internal static bool Uncounted(ChainNet.Node n) => n != null && ChainField.Now?.Chances != null && ChainState.Net.Today && ChainState.Shock == null && ChainField.Now.FateOf(n) == null;

        /// <summary>What is said of such a thing, as a second line, while one looks ahead; else nothing.</summary>
        public static string Unsaid(ChainNet.Node n) => Asked && Uncounted(n) ? $"\nNobody has counted what becomes of {(ChainWords.Many(n) ? "them" : "it")}." : "";

        /// <summary>What it stands for in this field: what comes in, where it has no profit to count.</summary>
        internal static bool Sells(ChainField.Fate f) => f.of == "sales";

        /// <summary>A chance as one says it: "1 in 4", "2 in 5", "half".</summary>
        internal static string OneIn(float p)
        {
            if (p <= 0) return "none";
            if (p >= 0.36f && p < 0.45f) return "2 in 5";
            if (p >= 0.45f && p < 0.55f) return "half";
            float n = 1 / p;
            n = n < 20.5f ? Mathf.Round(n) : n < 60 ? 5 * Mathf.Round(n / 5) : n < 250 ? 10 * Mathf.Round(n / 10) : 100 * Mathf.Round(n / 100);
            return "1 in " + n.ToString("0", CultureInfo.InvariantCulture);
        }

        internal static string Number(float x) => x.ToString(x >= 9.95f ? "0" : "0.#", CultureInfo.InvariantCulture);

        /// <summary>"in ten years"; for today nothing.</summary>
        internal static string In(int years) => years switch { 1 => "in a year", 3 => "in three years", 5 => "in five years", 10 => "in ten years", _ => "today" };
    }
}
