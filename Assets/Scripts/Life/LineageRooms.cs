using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// Which lineages of the tree are the great ones. Lineages are taken one after another, each time the one that stands farthest
    /// from all taken before it; the distance it had then, in radial units, is its room. Showing only the lineages with more room than
    /// a few pixels gives an even tree at any size, with a few strands from afar and more as the eye comes closer.
    /// </summary>
    public static class LineageRooms
    {
        /// <summary>The times the distances are measured at, million years ago.</summary>
        static readonly double[] TimesMya =
        {
            3200, 2400, 1800, 1400, 1100, 850, 700, 580, 500, 455, 400, 340, 290, 256, 225, 190, 160, 130, 105, 85, 68, 50, 38, 28, 20, 14, 9, 6
        };

        /// <summary>A lineage's room is what it keeps over this many of the times, not a moment's.</summary>
        const int Lasting = 4;

        const float Ours = 9f;

        struct Gap
        {
            public int Inner, Outer, Best;
            public float Room;
        }

        /// <summary>The room of every lineage, and the lineages from the greatest to the least (ours first).</summary>
        /// <param name="inside">Summed weight inside a lineage at an arc.</param>
        /// <param name="total">Summed weight of the whole tree at an arc.</param>
        public static float[] Measure(int lineages, float[] birthU, Func<int, float, float> inside, Func<float, float> total,
            Func<float, float> radius, out int[] greatestFirst)
        {
            int times = TimesMya.Length;
            float[] at = new float[times], edge = new float[times], rho = new float[times * lineages];
            for (int s = 0; s < times; s++)
            {
                at[s] = DeepTime.Arc(TimesMya[s] * 1e6);
                edge[s] = radius(total(at[s]));
                for (int l = 0; l < lineages; l++) rho[s * lineages + l] = birthU[l] > at[s] + 0.0015f ? radius(inside(l, at[s])) : -1f;
            }

            float[] room = new float[lineages];
            List<int> order = new List<int>(lineages) { 0 };
            List<Gap> gaps = new List<Gap>(lineages);
            float[] clear = new float[times];
            float least = Ours;
            room[0] = Ours;
            Open(0, lineages);
            while (gaps.Count > 0)
            {
                int k = 0;
                for (int i = 1; i < gaps.Count; i++)
                {
                    if (gaps[i].Room > gaps[k].Room) k = i;
                }

                Gap gap = gaps[k];
                gaps[k] = gaps[gaps.Count - 1];
                gaps.RemoveAt(gaps.Count - 1);
                least = Mathf.Min(least, gap.Room);
                room[gap.Best] = least;
                order.Add(gap.Best);
                Open(gap.Inner, gap.Best);
                Open(gap.Best, gap.Outer);
            }

            greatestFirst = order.ToArray();
            return room;

            // finds the lineage with the most room between two that are taken (outer = lineages: the tree's edge)
            void Open(int inner, int outer)
            {
                Gap best = new Gap { Inner = inner, Outer = outer, Best = -1, Room = -1 };
                for (int l = inner + 1; l < outer; l++)
                {
                    for (int s = 0; s < times; s++)
                    {
                        int row = s * lineages;
                        float here = rho[row + l], beyond = outer < lineages ? rho[row + outer] : edge[s];
                        clear[s] = here < 0 ? 0f : Mathf.Min(here - Mathf.Max(rho[row + inner], 0f), beyond < 0 ? Ours : beyond - here);
                    }

                    Array.Sort(clear);
                    float mean = 0;
                    for (int s = times - Lasting; s < times; s++) mean += clear[s] / Lasting;
                    if (mean > best.Room)
                    {
                        best.Room = mean;
                        best.Best = l;
                    }
                }

                if (best.Best >= 0) gaps.Add(best);
            }
        }
    }
}
