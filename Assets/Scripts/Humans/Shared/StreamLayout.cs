using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Humans
{
    /// <summary>
    /// Where each stream is drawn across the human layer, west to east (the causality graph; the economy keeps the
    /// Histomap's own positions). The Histomap packs its streams edge to edge, so on screen a dozen of them read as one
    /// mass: here neighbors keep a calm gap. At any moment every stream is drawn at one scale, so their widths compare as
    /// their shares of power do, and west to east keeps its order.
    /// <para>All civilizations of the first slice split out of the one stream of humanity as the gaps between them open.
    /// Later a stream slides out of its parent where the two are neighbors (<see cref="Leaves"/>), and opens at its own
    /// place where others run between them, so no stream is drawn across another; the lineage links show that cause.</para>
    /// Worker thread; read-only once built. Positions are in Histomap units (0 west .. <see cref="HumanWorld.TotalUnits"/>
    /// east) and become rho as every position of the layer does (<see cref="HumanWorld.RhoPerUnit"/>).
    /// </summary>
    public sealed class StreamLayout
    {
        /// <summary>Smallest gap between neighbors (Histomap units: 2.6% of the layer).</summary>
        const float MinGap = 44f;

        /// <summary>Years over which the one stream of humanity opens into the first civilizations.</summary>
        const double OpenYears = 240;

        /// <summary>
        /// Grid step (years), and the half width in cells of the two passes that round off the 50-year slices. The further
        /// back, the wider they are (twice as wide after <see cref="SmoothDoublesYears"/>), as time runs closer together there.
        /// </summary>
        const double Step = 2;

        const int SmoothCells = 14;
        const double SmoothDoublesYears = 2600;

        readonly double start;
        readonly int count;

        /// <summary>Center and half width by <see cref="Civ.Index"/> and grid cell (null for a stream without samples).</summary>
        readonly float[][] center, half;

        readonly Civ[] leaves;

        /// <summary>The neighboring parent a stream slides out of, or null when it opens at its own place.</summary>
        public Civ Leaves(Civ c) => c != null && c.Index < leaves.Length ? leaves[c.Index] : null;

        public StreamLayout(HumanWorld world)
        {
            int civs = world.Civs.Count;
            start = world.HistomapStartYear;
            count = Math.Max(2, (int)Math.Ceiling((world.NowYear - start) / Step) + 2);
            center = new float[civs][];
            half = new float[civs][];
            leaves = new Civ[civs];
            float[][] lo = new float[civs][], width = new float[civs][], presence = new float[civs][];
            foreach (Civ c in world.Civs)
            {
                if (c == world.Humanity || c.Samples.Count == 0) continue;
                lo[c.Index] = Sample(c, true);
                width[c.Index] = Sample(c, false);
                presence[c.Index] = Presence(world, c);
                center[c.Index] = new float[count];
                half[c.Index] = new float[count];
            }

            Spread(lo, width, presence);
            foreach (Civ c in world.Civs)
            {
                if (center[c.Index] == null) continue;
                Smooth(center[c.Index], presence[c.Index]);
                Smooth(half[c.Index], presence[c.Index]);
            }

            // branches last, from the finished places of the parents
            foreach (Civ c in world.Civs)
            {
                if (center[c.Index] != null) leaves[c.Index] = Neighbor(world, c, presence);
            }

            foreach (Civ c in world.Civs)
            {
                if (center[c.Index] == null) continue;
                if (leaves[c.Index] != null) Branch(c, center[leaves[c.Index].Index]);
                for (int k = 0; k < count; k++) half[c.Index][k] *= presence[c.Index][k];
            }
        }

        /// <summary>Center and half width of a stream at a calendar year (Histomap units after the layout).</summary>
        public void At(Civ c, double year, out float mid, out float halfWidth)
        {
            float[] m = center[c.Index], h = half[c.Index];
            double x = Math.Min(Math.Max((year - start) / Step, 0), count - 1.001);
            int k = (int)x;
            float f = (float)(x - k);
            mid = Mathf.Lerp(m[k], m[k + 1], f);
            halfWidth = Mathf.Lerp(h[k], h[k + 1], f);
        }

        double Year(int k) => start + k * Step;

        /// <summary>Position or width through the slices as a monotone curve (no overshoot), held before the first and after the last.</summary>
        float[] Sample(Civ c, bool position)
        {
            List<Civ.Sample> s = c.Samples;
            int n = s.Count;
            float V(int i) => position ? s[i].Lo : s[i].Width;
            double[] slope = new double[n];
            for (int i = 1; i < n - 1; i++)
            {
                double h0 = s[i].Year - s[i - 1].Year, h1 = s[i + 1].Year - s[i].Year;
                double d0 = (V(i) - V(i - 1)) / h0, d1 = (V(i + 1) - V(i)) / h1;
                if (d0 * d1 <= 0) continue; // a turning point stays where the slice has it
                double w0 = 2 * h1 + h0, w1 = h1 + 2 * h0;
                slope[i] = (w0 + w1) / (w0 / d0 + w1 / d1);
            }

            float[] result = new float[count];
            int at = 0;
            for (int k = 0; k < count; k++)
            {
                double year = Year(k);
                while (at < n - 2 && s[at + 1].Year < year) at++;
                if (n == 1 || year <= s[0].Year) result[k] = V(0);
                else if (year >= s[n - 1].Year) result[k] = V(n - 1);
                else
                {
                    double h = s[at + 1].Year - s[at].Year, t = (year - s[at].Year) / h, t2 = t * t, t3 = t2 * t;
                    result[k] = (float)((2 * t3 - 3 * t2 + 1) * V(at) + (t3 - 2 * t2 + t) * h * slope[at] +
                                        (3 * t2 - 2 * t3) * V(at + 1) + (t3 - t2) * h * slope[at + 1]);
                }
            }

            return result;
        }

        /// <summary>How open a stream is: 0 before it emerges, 1 while its slices run, back to 0 as it dissolves.</summary>
        float[] Presence(HumanWorld world, Civ c)
        {
            double first = c.Samples[0].Year, last = c.Samples[c.Samples.Count - 1].Year;
            float[] p = new float[count];
            for (int k = 0; k < count; k++)
            {
                double year = Year(k);
                float open = first <= start ? 1f : SmoothStep((year - first + HumanWorld.EmergeYears) / HumanWorld.EmergeYears);
                float close = c.Extant ? 1f : SmoothStep(1 - (year - last) / HumanWorld.DissolveYears);
                p[k] = Mathf.Min(open, close);
            }

            return p;
        }

        /// <summary>
        /// Opens the gaps: between neighbors that stand closer than <see cref="MinGap"/> the rest is added, and all streams
        /// are scaled alike to make the room.
        /// </summary>
        void Spread(float[][] lo, float[][] width, float[][] presence)
        {
            List<int> live = new List<int>();
            for (int k = 0; k < count; k++)
            {
                live.Clear();
                for (int i = 0; i < lo.Length; i++)
                {
                    if (lo[i] == null) continue;

                    // a place for the times it is not there, so the smoothing has something to hold
                    center[i][k] = lo[i][k] + 0.5f * width[i][k];
                    half[i][k] = 0.5f * width[i][k];
                    if (presence[i][k] <= 0) continue;
                    int at = live.Count;
                    while (at > 0 && center[live[at - 1]][k] > center[i][k]) at--;
                    live.Insert(at, i);
                }

                float opening = SmoothStep((Year(k) - start) / OpenYears), total = 0;
                float Extra(int j)
                {
                    int a = live[j - 1], b = live[j];
                    float natural = center[b][k] - half[b][k] * presence[b][k] - center[a][k] - half[a][k] * presence[a][k];
                    float wanted = MinGap * opening * Mathf.Min(presence[a][k], presence[b][k]);
                    return Mathf.Max(0, wanted - Mathf.Max(0, natural));
                }

                for (int j = 1; j < live.Count; j++) total += Extra(j);
                float scale = (HumanWorld.TotalUnits - total) / HumanWorld.TotalUnits;

                // from the east end down, so each gap is still read from the places before the move
                float shift = total;
                for (int j = live.Count - 1; j >= 0; j--)
                {
                    float extra = j > 0 ? Extra(j) : 0;
                    center[live[j]][k] = center[live[j]][k] * scale + shift;
                    half[live[j]][k] *= scale;
                    shift -= extra;
                }
            }
        }

        /// <summary>Two passes of a moving average over a stream's life, its first and last values held outside it.</summary>
        void Smooth(float[] v, float[] presence)
        {
            int first = 0, last = count - 1;
            while (first < last && presence[first] <= 0) first++;
            while (last > first && presence[last] <= 0) last--;
            for (int k = 0; k < first; k++) v[k] = v[first];
            for (int k = last + 1; k < count; k++) v[k] = v[last];
            double[] sum = new double[count + 1];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 0; k < count; k++) sum[k + 1] = sum[k] + v[k];
                double left = v[0], right = v[count - 1];
                for (int k = 0; k < count; k++)
                {
                    int half = Mathf.RoundToInt((float)(SmoothCells * (1 + (count - k) * Step / SmoothDoublesYears)));
                    int a = Mathf.Max(k - half, 0), z = Mathf.Min(k + half, count - 1);
                    v[k] = (float)((sum[z + 1] - sum[a] + (a - k + half) * left + (k + half - z) * right) / (2 * half + 1));
                }
            }
        }

        /// <summary>The first parent alive when the stream emerges, if no other stream runs between the two then.</summary>
        Civ Neighbor(HumanWorld world, Civ c, float[][] presence)
        {
            double first = c.Samples[0].Year;
            if (first <= start) return null;
            foreach (string id in c.Parents)
            {
                if (id == null || !world.ById.TryGetValue(id, out Civ p) || p == c || center[p.Index] == null) continue;
                double lastOfParent = p.Extant ? double.PositiveInfinity : p.Samples[p.Samples.Count - 1].Year;
                if (p.Samples[0].Year > first - HumanWorld.EmergeYears * 0.5 || lastOfParent < first - HumanWorld.EmergeYears) continue;
                int k = Mathf.Clamp((int)((first - HumanWorld.EmergeYears * 0.5 - start) / Step), 0, count - 1);
                float a = Mathf.Min(center[c.Index][k], center[p.Index][k]), b = Mathf.Max(center[c.Index][k], center[p.Index][k]);
                foreach (Civ o in world.Civs)
                {
                    if (o != c && o != p && center[o.Index] != null && presence[o.Index][k] > 0.3f &&
                        center[o.Index][k] > a && center[o.Index][k] < b)
                    {
                        return null;
                    }
                }

                return p;
            }

            return null;
        }

        void Branch(Civ c, float[] from)
        {
            double first = c.Samples[0].Year;
            float[] m = center[c.Index];
            for (int k = 0; k < count && Year(k) < first; k++)
            {
                m[k] = Mathf.Lerp(from[k], m[k], SmoothStep((Year(k) - first + HumanWorld.EmergeYears) / HumanWorld.EmergeYears));
            }
        }

        static float SmoothStep(double x)
        {
            float t = Mathf.Clamp01((float)x);
            return t * t * (3f - 2f * t);
        }
    }
}
