using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The leaves of one thing, in a room of its own in which everything lies within 1 of the middle: lobes, each on its own twig,
    /// grown together to one umbrella, and the place of every leaf on them, with the light that reaches it there. The first so many
    /// leaves always look like the whole, so a thing with fewer leaves in another year, or after a fall, only leaves some out. Made
    /// from the thing's number alone: the same each time. Any thread.
    /// </summary>
    internal sealed class ChainPad
    {
        /// <summary>The middle of each lobe and how far it reaches, and what part of all wood goes to it.</summary>
        public readonly Vector3[] Lobe;

        public readonly float[] Wide, Share;

        /// <summary>A lobe is broader than tall: as a part of <see cref="Wide"/>, how far it reaches to the sides and up.</summary>
        public const float Broad = 1.08f, Flat = 0.80f;

        /// <summary>Where each leaf is and which way it looks; the lobe it is on.</summary>
        public readonly Vector3[] At, Out;

        public readonly int[] On;

        /// <summary>
        /// Of all leaves, the part that lies lower than this one: what works on matter hangs lowest, on life above it, on knowledge at
        /// the top. And the part that lies nearer to the place where the wood comes in: there the gold is, all round it.
        /// </summary>
        public readonly float[] High, Near;

        /// <summary>So far from the middle, to the sides, that <see cref="Outer"/> of all leaves are further out: there new ones open.</summary>
        public readonly float Rim;

        /// <summary>The part of all leaves that counts as the rim of a crown (ChQuiet in WhyLeaf.hlsl).</summary>
        const float Outer = 0.625f;

        /// <summary>The way to the lamp, as in WhyChain.hlsl.</summary>
        static readonly Vector3 Lamp = new Vector3(-0.3211f, 0.8027f, -0.5017f);

        /// <summary>A lobe hides what lies this far within it, as a part of its breadth, squared.</summary>
        const float Within = 0.67f;

        /// <summary>The part of the leaves that close the gaps between the lobes, and how far from the middle they lie.</summary>
        const float Over = 0.08f, Dome = 0.86f;

        /// <summary>Where the wood comes in, a little to the side one sees.</summary>
        static readonly Vector3 Front = new Vector3(0, -0.36f, -0.25f);

        // of every leaf how high it hangs and how far from there it is, both in order
        readonly float[] heights, ways;

        public ChainPad(int seed, int leaves, bool root)
        {
            System.Random chance = new System.Random(500 + seed);
            float Between(double a, double b) => (float)(a + (b - a) * chance.NextDouble());

            // ---- lobes: more on top than below, but for a root; the largest in the middle
            int n = Mathf.Max(1, leaves), m = Mathf.Clamp(Mathf.RoundToInt(0.62f * Mathf.Pow(n, 0.42f)), 1, 30);
            Lobe = new Vector3[m];
            Wide = new float[m];
            Share = new float[m];
            float lobe = m > 1 ? 0.72f / Mathf.Pow(m, 0.30f) : 1, sum = 0;
            Vector3[] ball = new Vector3[2 * m];
            float[] first = new float[2 * m];
            for (int i = 0; i < ball.Length; i++)
            {
                float y = 1 - (2 * i + 1f) / ball.Length, turn = i * 2.39996323f, r = Mathf.Sqrt(1 - y * y);
                ball[i] = new Vector3(r * Mathf.Cos(turn), y, r * Mathf.Sin(turn));
                first[i] = (root ? 0 : -y) + Between(-0.35, 0.35);
            }

            Array.Sort(first, ball);
            float[] until = new float[m];
            for (int k = 0; k < m; k++)
            {
                float out01 = new Vector2(ball[k].x, ball[k].z).magnitude;
                Wide[k] = m > 1 ? lobe * Mathf.Lerp(1.24f, 0.86f, out01) * Between(0.82, 1.16) : 1;
                Lobe[k] = m > 1 ? ball[k] * Between(0.84, 1.08) * (1 - 0.88f * Wide[k]) : Vector3.zero;
                until[k] = sum += Wide[k] * Wide[k];
            }

            for (int k = 0; k < m; k++) Share[k] = Wide[k] / Mathf.Sqrt(sum);

            // ---- leaves: evenly over the outside of the lobes, few of them underneath; what would sit inside another lobe comes last
            At = new Vector3[n];
            Out = new Vector3[n];
            On = new int[n];
            int[] tried = new int[m], spare = new int[n];
            Vector2[] start = new Vector2[m];
            Vector3[] spareAt = new Vector3[n], spareOut = new Vector3[n];
            for (int k = 0; k < m; k++) start[k] = new Vector2(Between(0, 1), Between(0, 1));
            float from = Between(0, 1);
            Vector2 above = new Vector2(Between(0, 1), Between(0, 1));
            int count = 0, spares = 0, over = 0;
            for (int i = 0; count < n && i < 12 * n + 60; i++)
            {
                if (m > 3 && !root && over < Over * count)
                {
                    // over the gaps, on the umbrella that all lobes make together
                    float a = 2 * Mathf.PI * Mathf.Repeat(above.y + i * 0.5698403f, 1), far = 0.92f * Mathf.Sqrt(Mathf.Repeat(above.x + i * 0.7548777f, 1));
                    Vector3 p = new Vector3(far * Mathf.Cos(a), Mathf.Sqrt(1 - far * far), far * Mathf.Sin(a)) * Between(Dome - 0.05, Dome + 0.04);
                    int nearest = 0;
                    float least = float.MaxValue;
                    for (int o = 0; o < m; o++)
                    {
                        float d2 = Deep(p, o);
                        if (d2 < least) (nearest, least) = (o, d2);
                    }

                    over++;
                    if (least > 0.92f && least < 4) (At[count], Out[count], On[count++]) = (p, (p.normalized + 0.35f * new Vector3(Between(-1, 1), Between(-1, 1), Between(-1, 1))).normalized, nearest);
                    continue;
                }

                float want = Mathf.Repeat(from + i * 0.6180340f, 1) * sum;
                int k = 0;
                while (k < m - 1 && want > until[k]) k++;
                int s = tried[k]++;
                float u = Mathf.Repeat(start[k].x + s * 0.7548777f, 1), v = Mathf.Repeat(start[k].y + s * 0.5698403f, 1);
                float y = root ? 2 * u - 1 : Cap(u), r = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), turn = 2 * Mathf.PI * v;
                float loose = 0.8f * Mathf.Sqrt(sum / (n * Wide[k] * Wide[k]));
                Vector3 d = (new Vector3(r * Mathf.Cos(turn), y, r * Mathf.Sin(turn)) + loose * new Vector3(Between(-1, 1), Between(-1, 1), Between(-1, 1))).normalized;
                Vector3 q = Lobe[k] + Between(0.84, 1.06) * Wide[k] * Shape(d, m);
                d = m > 1 ? new Vector3(d.x / Broad, d.y / Flat, d.z / Broad).normalized : d;
                bool hidden = false;
                for (int o = 0; o < m && !hidden; o++) hidden = o != k && Deep(q, o) < Within;
                if (!hidden) (At[count], Out[count], On[count++]) = (q, d, k);
                else if (spares < n) (spareAt[spares], spareOut[spares], spare[spares++]) = (q, d, k);
            }

            for (int i = 0; count < n; i++) (At[count], Out[count], On[count++]) = (spareAt[i % spares], spareOut[i % spares], spare[i % spares]);

            float[] high = new float[n], near = new float[n], far01 = new float[n];
            heights = new float[n];
            ways = new float[n];
            for (int i = 0; i < n; i++)
            {
                heights[i] = At[i].y;
                high[i] = At[i].y + 0.08f * (Between(-1, 1) + Between(-1, 1) + Between(-1, 1));
                near[i] = ways[i] = Way(At[i]);
                far01[i] = new Vector2(At[i].x, At[i].z).magnitude;
            }

            High = Ranks(high);
            Near = Ranks(near);
            Array.Sort(heights);
            Array.Sort(ways);
            Array.Sort(far01);
            Rim = n > 4 ? far01[Mathf.Clamp((int)((1 - Outer) * n), 0, n - 1)] : -1;
        }

        /// <summary>A way from the middle of a lobe, as far as its shape goes there.</summary>
        static Vector3 Shape(Vector3 d, int lobes) => lobes > 1 ? new Vector3(Broad * d.x, Flat * d.y, Broad * d.z) : d;

        /// <summary>How far a place is from the middle of a lobe, as a part of its reach, squared: under 1 it lies within.</summary>
        float Deep(Vector3 p, int o)
        {
            Vector3 d = p - Lobe[o];
            if (Lobe.Length > 1) d = new Vector3(d.x / Broad, d.y / Flat, d.z / Broad);
            return d.sqrMagnitude / (Wide[o] * Wide[o]);
        }

        static float Way(Vector3 at)
        {
            at -= Front;
            at.z *= 0.8f;
            return at.sqrMagnitude;
        }

        /// <summary>Few leaves on the underside of a lobe, most on top.</summary>
        static float Cap(float u) => u < 0.08f ? -1 + 10 * u : u < 0.28f ? -0.2f + 2 * (u - 0.08f) : 0.2f + (u - 0.28f) / 0.9f;

        /// <summary>The part of all leaves that hangs lower than a place, and the part that is nearer to where the wood comes in.</summary>
        public Vector2 Ranks(Vector3 at) => new Vector2(Before(heights, at.y), Before(ways, Way(at)));

        static float Before(float[] all, float value)
        {
            int at = Array.BinarySearch(all, value);
            return (at < 0 ? ~at : at) / (float)all.Length;
        }

        /// <summary>
        /// The light at a place on a lobe that looks along <paramref name="way"/>: how much of the sky it sees past the other lobes (x), and
        /// how much of the lamp (y), 0 to 1. Between the lobes it is dusk, not night: they are one crown.
        /// </summary>
        public Vector2 Light(Vector3 at, Vector3 way, int on)
        {
            Vector3 open = (way + 0.8f * Vector3.up).normalized;
            float shut = 0, lamp = 1;
            for (int o = 0; o < Lobe.Length; o++)
            {
                if (o == on) continue;
                Vector3 to = Lobe[o] - at;
                float far = Mathf.Max(1e-3f, to.magnitude), part = Mathf.Min(1, Wide[o] / far);
                shut += part * part * Mathf.Clamp01(Vector3.Dot(to, open) / far + 0.5f * part);
                float along = Vector3.Dot(to, Lamp);
                if (along <= 0) continue;
                float off = (to - along * Lamp).magnitude / Wide[o];
                lamp *= Mathf.Lerp(0.58f, 1, Mathf.SmoothStep(0, 1, (off - 0.45f) / 0.65f));
            }

            return new Vector2(Mathf.Exp(-0.55f * shut), Mathf.Max(0.22f, lamp));
        }

        /// <summary>For each value the part of all that are smaller.</summary>
        static float[] Ranks(float[] of)
        {
            int[] at = new int[of.Length];
            for (int i = 0; i < at.Length; i++) at[i] = i;
            Array.Sort(of, at);
            float[] rank = new float[at.Length];
            for (int i = 0; i < at.Length; i++) rank[at[i]] = (i + 0.5f) / at.Length;
            return rank;
        }
    }
}
