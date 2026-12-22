using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The shape of one cup of scales: a row for each year a rival with enough money would need to get in, every row as high as every
    /// other; only the breadth follows what stands in it. The same shape as in WhyMoat.hlsl. Any space in which y is up.
    /// </summary>
    public struct MoatForm
    {
        /// <summary>The middle of its lowest edge, and which way it opens.</summary>
        public Vector3 Foot, Up;

        /// <summary>How many rows, and how high one is; half its breadth at the rim and at the foot.</summary>
        public float Rows, Row, Wide, Neck;

        /// <summary>What it is made of (<see cref="ChainMoatWords.Code"/>).</summary>
        public int Kinds;

        /// <summary>How many rows are gone where it is worn; at which turn that is (radians, 0 to the right, -pi/2 toward the viewer); a number of its own.</summary>
        public float Worn, Side, Seed;

        /// <summary>
        /// The cup of a thing for whoever draws one somewhere else (<see cref="MoatCup"/>): where the middle of its foot stands, how high a
        /// row is, half its breadth; its rows, its kinds and its worn side are what is known of it.
        /// </summary>
        public static MoatForm Of(ChainField.Moat m, Vector3 foot, float row, float wide)
        {
            MoatForm f = Of(m?.kinds, ChainMoatWords.Rows(m), foot, row, wide);
            f.Worn = Bite(m);
            return f;
        }

        /// <summary>The same of given kinds and rows, upright, with nothing worn.</summary>
        public static MoatForm Of(string[] kinds, float rows, Vector3 foot, float row, float wide) => new MoatForm
        {
            Foot = foot, Up = Vector3.up, Rows = rows, Row = row, Wide = wide, Neck = 0.24f * wide, Kinds = ChainMoatWords.Code(kinds), Side = -0.65f, Seed = 1.3f
        };

        public float Deep => Rows * Row;

        /// <summary>The middle of its rim.</summary>
        public Vector3 Rim => Foot + Up * Deep;

        /// <summary>To the right and away from the viewer, square to the way it opens.</summary>
        public Vector3 Right => Vector3.Cross(Up, Vector3.forward).normalized;

        public Vector3 Away => Vector3.Cross(Right, Up);

        /// <summary>Half its breadth at a part of its height, 0 at the foot, 1 at the rim.</summary>
        public float Wall(float part) => Neck + (Wide - Neck) * Mathf.Pow(Mathf.Max(1e-5f, 1 - Mathf.Pow(Mathf.Max(0, 1 - part), 2.2f)), 0.62f);

        /// <summary>A place on its wall, so many rows up from the foot, at a turn round it, so far out from it.</summary>
        public Vector3 Place(float row, float turn, float off = 0)
        {
            float part = Mathf.Clamp01(row / Mathf.Max(1e-3f, Rows)), r = Wall(part) * (1 + 0.030f * Mathf.Sin(2 * turn + Seed) + 0.020f * Mathf.Sin(3 * turn + 2.1f * Seed) + 0.010f * Mathf.Sin(5 * turn + 0.7f * Seed));
            return Foot + (Right * Mathf.Cos(turn) + Away * Mathf.Sin(turn)) * (r + off) + Up * (row * Row);
        }

        /// <summary>Between which rows, counted from the foot, a kind stands: 0 is the strongest and the rim.</summary>
        public static (float from, float to) Band(int kind, int kinds, float rows)
        {
            float a = kinds < 2 ? kind : kinds == 2 ? kind == 0 ? 0 : 0.6f : kind == 0 ? 0 : kind == 1 ? 0.5f : 0.8f, b = kinds < 2 ? 1 : kinds == 2 ? kind == 0 ? 0.6f : 1 : kind == 0 ? 0.5f : kind == 1 ? 0.8f : 1;
            int all = Mathf.Max(1, Mathf.CeilToInt(rows - 1e-3f)), from = -1, to = -1;
            for (int j = 0; j < all; j++)
            {
                float x = (all - j - 0.5f) / all - 1e-4f;
                if (x < a || x >= b) continue;
                if (from < 0) from = j;
                to = j + 1;
            }

            return from < 0 ? (0, 0) : (from, Mathf.Min(to, rows));
        }

        /// <summary>
        /// How broad a cup is at its rim: as broad as what stands in it, but never so narrow that it is a tube or so broad that it is a
        /// plate; one of a row or two is a flat dish.
        /// </summary>
        /// <param name="holds">Half the breadth of what stands in it, at the height of the rim.</param>
        public static float Broad(float holds, float rows, float row)
        {
            float deep = rows * row, thin = Mathf.Clamp01((rows - 2) / 6);
            return Mathf.Max(2.2f * row, Mathf.Clamp(holds, deep * Mathf.Lerp(1.35f, 0.45f, thin), deep * Mathf.Lerp(2.4f, 1.1f, thin)));
        }

        /// <summary>How many of its rows are gone on the side where it is worn: the faster it wears the more, of a shallow one never more than two thirds.</summary>
        public static float Bite(ChainField.Moat m)
        {
            if (m == null || !m.Any || m.by == null || m.by == "nothing" || string.IsNullOrEmpty(m.wears)) return 0;
            return Mathf.Min(0.30f + 0.45f * m.wear, 0.62f * ChainMoatWords.Rows(m));
        }
    }
}
