using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The crown of one thing, in a room of its own in which everything lies within 1 of the middle: flat triangles laid edge to edge into one
    /// thin shell, a little hollow and tipped toward who looks, like a hand that holds. The plates are laid from the middle outwards, so the
    /// first so many always look like the whole, and a thing with fewer plates in another year, or after a fall, only loses its rim. Under
    /// the shell the limb parts into cut limbs that reach it. Why/ChLeaf and WhyLeaf.hlsl (ChDish) lay the plates out the same way.
    /// Made from the thing's number alone: the same each time. Any thread.
    /// </summary>
    internal sealed class ChainPad
    {
        // ---- the shell, as ChDish in WhyLeaf.hlsl has it

        /// <summary>
        /// Where the shell lies and how it is tipped, in the room of the crown, by how far to the side and back a place of the flat mosaic is
        /// (1: the rim): its middle so far up, its back so far up and the front so far down, its rim so much higher than its middle, and so
        /// far to the back.
        /// </summary>
        public const float Middle = -0.16f, Tip = 0.50f, Hollow = 0.30f, Deep = 0.95f;

        /// <summary>A crown in the room of the tree is about this much broader than tall, squared: for the way its plates look.</summary>
        const float Squat = 1.6f;

        /// <summary>How far the plates reach from the middle, in sides of a plate, for the root of their number: their area made a circle.</summary>
        public const float Reach = 0.3713f;

        /// <summary>Beyond this part of all plates one is at the rim of a crown: there new ones open and lost ones loosen.</summary>
        public const float Rim = 0.7f;

        /// <summary>The way to the lamp, as in WhyChain.hlsl.</summary>
        static readonly Vector3 Lamp = new Vector3(-0.3211f, 0.8027f, -0.5017f);

        /// <summary>Balls that together hold what one sees of the shell from before, broad and flat: for names and outlines.</summary>
        public readonly Vector3[] Lobe = { new Vector3(-0.46f, 0.04f, 0), new Vector3(0, 0.04f, 0), new Vector3(0.46f, 0.04f, 0) };

        public readonly float[] Wide = { 0.54f, 0.60f, 0.54f };

        /// <summary>The middle of each plate and the way its face looks.</summary>
        public readonly Vector3[] At, Out;

        /// <summary>The middle of each plate in the flat mosaic, in sides of a plate: all that lays it out.</summary>
        public readonly Vector2[] Cell;

        /// <summary>The part of all plates that lie further out than this one, and the part that lie nearer to the middle: gold is innermost.</summary>
        public readonly float[] High, Near;

        /// <summary>
        /// One cut limb under the shell. To: where it ends, in the room. On: w is -1 where others grow out of it, on its way there; w is 1 for
        /// one of those, and xyz is where that limb heads; else it begins where the wood of the thing meets and ends at the shell. Share: how
        /// thick it is, as a part of what the whole crown needs.
        /// </summary>
        public readonly struct Limb
        {
            public readonly Vector3 To;
            public readonly Vector4 On;
            public readonly float Share;

            public Limb(Vector3 to, Vector4 on, float share)
            {
                To = to;
                On = on;
                Share = share;
            }
        }

        public readonly Limb[] Limbs;

        /// <summary>A place of the flat mosaic (1: the rim) on the shell, in the room.</summary>
        public static Vector3 Dish(Vector2 p) => new Vector3(p.x, Middle + Tip * p.y + Hollow * p.sqrMagnitude + Fold(p), Deep * p.y);

        /// <summary>
        /// The shell is folded into large flat faces, on a lattice of triangles half as wide as it, so that from far away it reads as one
        /// cut form and not as a smooth saucer. How high the fold stands at a place; the same as ChFold in WhyLeaf.hlsl.
        /// </summary>
        static float Fold(Vector2 p)
        {
            float b = p.y / (0.8660254f * Face), a = p.x / Face - 0.5f * b;
            int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b);
            a -= i;
            b -= j;
            return a + b > 1
                ? Ridge(i + 1, j + 1) + (1 - a) * (Ridge(i, j + 1) - Ridge(i + 1, j + 1)) + (1 - b) * (Ridge(i + 1, j) - Ridge(i + 1, j + 1))
                : Ridge(i, j) + a * (Ridge(i + 1, j) - Ridge(i, j)) + b * (Ridge(i, j + 1) - Ridge(i, j));
        }

        static float Ridge(int i, int j)
        {
            float x = Face * (i + 0.5f * j), y = Face * 0.8660254f * j;
            return (Mathf.Repeat(i * 0.7548777f + j * 0.5698403f + 0.5f, 1) - 0.5f) * (0.12f + 0.20f * Mathf.Min(1, x * x + y * y));
        }

        const float Face = 0.5f;

        /// <summary>The way the face of the shell looks there.</summary>
        static Vector3 Faces(Vector2 p) => new Vector3(-2 * Hollow * p.x * Deep / Squat, Deep, -(Tip + 2 * Hollow * p.y) / Squat).normalized;

        /// <summary>The middle of plate j, in the room, when the crown has so many plates.</summary>
        public Vector3 Unit(int j, float many) => Dish(Cell[j] / (Reach * Mathf.Sqrt(Mathf.Max(1, many))));

        public ChainPad(int seed, int plates, bool root)
        {
            System.Random chance = new System.Random(500 + seed);
            float Between(double a, double b) => (float)(a + (b - a) * chance.NextDouble());

            // ---- the plates: a mosaic of triangles round the middle of one, the nearest first
            int n = Mathf.Max(1, plates);
            float side = Mathf.Sqrt(3) / 2;
            int reach = Mathf.CeilToInt(Reach * Mathf.Sqrt(n) * 1.3f) + 3;
            List<Vector2> all = new List<Vector2>();
            List<float> far = new List<float>();
            for (int row = -2 * reach; row <= 2 * reach; row++)
            {
                for (int k = -2 * reach; k <= 2 * reach; k++)
                {
                    Vector2 up = new Vector2(k + 0.5f * row, row * side);
                    for (int two = 0; two < 2; two++)
                    {
                        Vector2 p = two == 0 ? up : up + new Vector2(0.5f, side / 3);
                        float d = p.magnitude;
                        if (d > reach) continue;
                        all.Add(p);
                        // of those nearly as far out any may be first: else a crown that grows would grow on one side
                        far.Add(d + 0.02f * Mathf.Repeat((Mathf.Atan2(p.y, p.x) + seed) * 2.7f, 1));
                    }
                }
            }

            Vector2[] places = all.ToArray();
            float[] ways = far.ToArray();
            Array.Sort(ways, places);

            At = new Vector3[n];
            Out = new Vector3[n];
            Cell = new Vector2[n];
            High = new float[n];
            Near = new float[n];
            for (int j = 0; j < n; j++)
            {
                Cell[j] = places[j];
                At[j] = Unit(j, n);
                Out[j] = Faces(Cell[j] / (Reach * Mathf.Sqrt(n)));
                Near[j] = (j + 0.5f) / n;
                High[j] = 1 - Near[j];
            }

            // ---- the limbs: three to nine under the shell, and each of these parts once more where the crown is large
            int main = Mathf.Clamp(Mathf.RoundToInt(2 + 0.4f * Mathf.Sqrt(n)), 3, 9), each = n < 60 ? 1 : n < 220 ? 2 : 3;
            Limbs = new Limb[main * (each > 1 ? 1 + each : 1)];
            float from = Between(0, 1), share = 1 / Mathf.Sqrt(main);
            // where a crown has only a few plates its limbs end close to the middle, under them
            float reaches = Mathf.Lerp(0.30f, 1, Mathf.Clamp01((n - 2) / 14f));
            Vector3 Under(float turn, float out01) => Dish(out01 * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn))) - new Vector3(0, 0.04f, 0);
            int at = 0;
            for (int m = 0; m < main; m++)
            {
                float turn = 2 * Mathf.PI * (m + from + Between(-0.15, 0.15)) / main;
                if (each == 1)
                {
                    Limbs[at++] = new Limb(Under(turn, reaches * Between(0.58, 0.72)), Vector4.zero, share);
                    continue;
                }

                Vector3 fork = Under(turn, Between(0.36, 0.46));
                Limbs[at++] = new Limb(fork, new Vector4(0, 0, 0, -1), share);
                for (int c = 0; c < each; c++)
                {
                    float aside = turn + (c - 0.5f * (each - 1)) * (2 * Mathf.PI / main) * 0.75f;
                    Limbs[at++] = new Limb(Under(aside, Between(0.66, 0.82)), new Vector4(fork.x, fork.y, fork.z, 1), share / Mathf.Sqrt(each));
                }
            }
        }

        /// <summary>The part of all plates that lie further out than a place, and the part that lie nearer to the middle.</summary>
        public Vector2 Ranks(Vector3 at)
        {
            float near = Mathf.Clamp01(new Vector2(at.x, at.z / Deep).sqrMagnitude);
            return new Vector2(1 - near, near);
        }

        /// <summary>The light at a place that looks along <paramref name="way"/>: how much of the sky it sees (x) and of the lamp (y), 0 to 1.</summary>
        public static Vector2 Light(Vector3 way) => new Vector2(Mathf.Clamp01(0.6f + 0.4f * way.y), Mathf.Clamp01(0.55f + 0.45f * Vector3.Dot(way, Lamp)));
    }
}
