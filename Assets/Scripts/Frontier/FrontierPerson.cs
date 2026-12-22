using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What someone does all day, as far as the ground tells.</summary>
    public enum Work
    {
        AtHome, School, Farming, Making, Serving, Knowing, Retired
    }

    /// <summary>
    /// One of the people on the ground: whoever stands on this patch. Where they stand is given (the land's own wealth curve),
    /// the rest is drawn from the zone's measured shares with chances fixed by the place, so the same patch is the same person
    /// every time. Nobody real: shown as "a woman of 34 in India", with "≈" on every number but the place's own.
    /// </summary>
    public sealed class FrontierPerson
    {
        public static readonly string[] TraitNames = { "Open", "Conscientious", "Outgoing", "Agreeable", "Anxious" };

        /// <summary>The patch: a tile and a cell of its lattice (<see cref="FrontierLand.PersonSide"/> wide).</summary>
        public int Tile, X, Y;

        public int Zone;

        /// <summary>Place in the tile at the 2025 size.</summary>
        public float U, V;

        /// <summary>-log10 of the share of the zone's people who own more, and what this one owns (2025 dollars, in the year shown).</summary>
        public float Rank;

        public double Wealth;

        /// <summary>Share of the zone's people who own less.</summary>
        public float Above => 1 - Mathf.Pow(10, -Rank);

        public int Age;
        public bool Woman;
        public Work Work;

        /// <summary>What their household lives from: the colour of their light (<see cref="FrontierTiers"/>). One kind of it: "factory work".</summary>
        public Calling Calling;

        public string LivesFrom;

        public Tier Tier => FrontierTiers.Of(Calling);

        /// <summary>Dollars a year (2021 international dollars, as the zone's income per person), simulated.</summary>
        public double Income;

        /// <summary>The viewer's own split of a dollar: what stays, and the share of the rest that answers a fear. NaN for everybody else.</summary>
        public float Keeps = float.NaN, Fears = float.NaN;

        /// <summary>People who follow them somewhere, simulated.</summary>
        public double Followers;

        /// <summary>The five traits (<see cref="TraitNames"/>) in standard deviations from the middle, simulated.</summary>
        public readonly float[] Traits = new float[5];

        public bool Child => Age < 18;

        /// <summary>The same three settings companies and states have.</summary>
        public Temper Temper => new Temper(Share(Traits[1]), 0.5f * (Share(Traits[0]) + Share(Traits[2])), Share(Traits[4]));

        static float Share(float z) => 1f / (1f + Mathf.Exp(-1.6f * z));

        /// <summary>"a woman of 34", "a boy of 7".</summary>
        public string Who => (Woman ? Age < 18 ? "a girl of " : "a woman of " : Age < 18 ? "a boy of " : "a man of ") + Age;

        /// <summary>The person on a patch, in the year shown.</summary>
        public static FrontierPerson At(FrontierLand land, int tile, int x, int y)
        {
            Vector2 m = Place(land, tile, x, y);
            FrontierLand.Tile t = land.Tiles[tile];
            float g = land.Grow(tile);
            FrontierPerson p = new FrontierPerson { Tile = tile, X = x, Y = y, Zone = t.Zone, U = m.x / g, V = m.y / g };
            p.Rank = land.Rank(tile, m).x;
            p.Wealth = land.Wealth(t.Zone, p.Rank);
            FrontierLand.ZoneFacts z = land.Zones[t.Zone];
            float Chance(uint k) => FrontierLand.Hash(x, y, 1000u + k);

            p.Woman = Chance(1) < 0.497f;
            p.Age = AgeAt(z.ages, Older(z.ages, Chance(2), p.Above), Chance(3));
            for (int i = 0; i < 5; i++) p.Traits[i] = Mathf.Clamp(Normal(Chance(10u + (uint)i)), -2.6f, 2.6f);

            double gdp = z.gdpPerPerson * land.Income(t.Zone, land.Year);
            float pull = 0.55f * Normal(Mathf.Clamp(p.Above, 0.01f, 0.99f)) + 0.6f * Normal(Chance(4));
            bool works = p.Age >= 18 && p.Age < 65 && Chance(5) < 0.72f;
            // the first years of work pay some two thirds
            float grown = Mathf.Lerp(0.62f, 1, Mathf.InverseLerp(19, 30, p.Age));
            p.Income = works ? 0.62 * grown * gdp * Math.Exp(0.72 * pull) : p.Age >= 65 ? 0.30 * gdp * Math.Exp(0.5 * pull) : 0;

            FrontierTiers tiers = FrontierTiers.Now;
            p.Calling = tiers.CallingOf(land, tile, m, p.Rank, x, y);
            p.LivesFrom = tiers.LivesFrom(t.Zone, p.Calling, Chance(6), land.Year);
            p.Work = p.Age < 6 ? Work.AtHome : p.Age < 18 ? Work.School : p.Age >= 65 ? Work.Retired : !works ? Work.AtHome
                : p.Calling == Calling.Farming ? Work.Farming : p.Calling == Calling.Making ? Work.Making : p.Calling == Calling.Caring ? Work.Serving : Work.Knowing;

            // most people are watched by a few hundred, one in thirty by more than a thousand
            float f = Mathf.Clamp(Chance(7) + 0.03f * p.Traits[2], 0.0001f, 0.999999f);
            p.Followers = p.Age < 12 || f < 0.42f ? 0 : Math.Pow(10, 1.2 + 1.15 * Math.Pow(-Math.Log10(1 - f), 0.92));
            return p;
        }

        /// <summary>Where the light of a patch stands, from the tile's centre in the year shown (FrPeople.shader, without its slow stroll).</summary>
        public static Vector2 Place(FrontierLand land, int tile, int x, int y)
        {
            float jx = FrontierLand.Hash(x, y, 7u), jy = FrontierLand.Hash(x, y, 8u);
            return new Vector2(x + 0.5f + (jx - 0.5f) * 0.86f, y + 0.5f + (jy - 0.5f) * 0.86f) * land.Side(tile);
        }

        /// <summary>The patch under a place of a tile (from its centre, in the year shown).</summary>
        public static void Cell(FrontierLand land, int tile, Vector2 m, out int x, out int y)
        {
            x = Mathf.FloorToInt(m.x / land.Side(tile));
            y = Mathf.FloorToInt(m.y / land.Side(tile));
        }

        /// <summary>
        /// The place in a land's order of ages, from pure chance and from how many own less. It took years to save: the middle American family
        /// under 35 owns $33,000, the one of 55 to 64 $412,000 (Survey of Consumer Finances 2025), which makes age and wealth go together by some
        /// 0.38 among the grown. Children live in families of every wealth. The ages of a land stay as they are.
        /// </summary>
        static float Older(float[] shares, float chance, float above)
        {
            const float Together = 0.38f;
            float minors = shares == null || shares.Length < 2 ? 0.2f : shares[0] + 0.3f * shares[1];
            if (chance < minors) return chance;
            float z = Together * Normal(Mathf.Clamp(above, 0.02f, 0.975f)) + Mathf.Sqrt(1 - Together * Together) * Normal((chance - minors) / (1 - minors));
            return minors + (1 - minors) * Mathf.Clamp(Below(z), 0, 0.99999f);
        }

        /// <summary>The share of a normal spread below a point of it (to seven digits).</summary>
        static float Below(float z)
        {
            float t = 1 / (1 + 0.2316419f * Mathf.Abs(z));
            float tail = 0.3989423f * Mathf.Exp(-0.5f * z * z) * t * (0.31938153f + t * (-0.356563782f + t * (1.781477937f + t * (-1.821255978f + t * 1.330274429f))));
            return z > 0 ? 1 - tail : tail;
        }

        static readonly int[] AgeFrom = { 0, 15, 25, 40, 65, 95 };

        static int AgeAt(float[] shares, float q, float within)
        {
            if (shares == null || shares.Length < 5) return Mathf.RoundToInt(80 * q);
            float sum = 0;
            for (int i = 0; i < 5; i++)
            {
                if (q < sum + shares[i] || i == 4)
                {
                    float k = Mathf.Clamp01((q - sum) / Mathf.Max(shares[i], 1e-4f));
                    // the old thin out toward the end
                    if (i == 4) k = k * k * 0.9f;
                    return Mathf.Clamp(Mathf.FloorToInt(Mathf.Lerp(AgeFrom[i], AgeFrom[i + 1], Mathf.Lerp(k, within, 0.25f))), 0, 99);
                }

                sum += shares[i];
            }

            return 40;
        }

        /// <summary>The normal quantile of a share (Acklam's approximation, good to a thousandth).</summary>
        public static float Normal(float p)
        {
            p = Mathf.Clamp(p, 1e-5f, 1 - 1e-5f);
            if (p < 0.02425f || p > 1 - 0.02425f)
            {
                double q = Math.Sqrt(-2 * Math.Log(p < 0.5f ? p : 1 - p));
                double r = (((((-7.784894002430293e-3 * q - 0.3223964580411365) * q - 2.400758277161838) * q - 2.549732539343734) * q + 4.374664141464968) * q + 2.938163982698783) /
                           ((((7.784695709041462e-3 * q + 0.3224671290700398) * q + 2.445134137142996) * q + 3.754408661907416) * q + 1);
                return (float)(p < 0.5f ? r : -r);
            }

            double d = p - 0.5, s = d * d;
            return (float)((((((-39.69683028665376 * s + 220.9460984245205) * s - 275.9285104469687) * s + 138.3577518672690) * s - 30.66479806614716) * s + 2.506628277459239) * d /
                           (((((-54.47609879822406 * s + 161.5858368580409) * s - 155.6989798598866) * s + 66.80131188771972) * s - 13.28068155288572) * s + 1));
        }
    }
}
