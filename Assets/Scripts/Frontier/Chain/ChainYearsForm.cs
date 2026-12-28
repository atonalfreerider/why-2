using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the row of all years is cut from (<see cref="ChainYearsLayer"/>): for every year a few plates for each crown and a limb for
    /// each link that shows, in the colours of the Tree and with its gold, and strands from a thing to itself in the next year. Every
    /// vertex says where it stands in the Tree as it is seen alone and where in the row, so that one can turn into the other
    /// (Why/ChYears). In the row a vertex is the middle it belongs to, whose height the shader draws out to fill the screen, and how far it
    /// lies from that middle, which keeps its shape. Plain arithmetic on trees already grown: any thread.
    /// </summary>
    internal sealed class ChainYearsForm
    {
        /// <summary>So many plates the trees of the year with most of them share among their crowns; no crown has more than the second, or fewer than the third.</summary>
        const int Plates = 1500, Most = 120, Least = 3;

        /// <summary>In the row the crowns are so much larger than in the Tree, all by the same: seen from this far they would be specks.</summary>
        public const float Larger = 1.7f;

        /// <summary>A strand of less than this share of the work drawn is left out.</summary>
        const float Seen = 0.02f;

        /// <summary>A link is cut into so many straight pieces; a strand into so many.</summary>
        const int Pieces = 7, Strand = 12;

        /// <summary>What a vertex belongs to.</summary>
        public const int Plate = 0, Limb = 1, Join = 2, Ground = 3;

        /// <summary>A crown in the row: whose it is, where its middle lies in the law's space, half its breadth and height, and what it has and keeps.</summary>
        public struct Crown
        {
            public int Node;
            public Vector3 At;
            public float Broad, Tall;
        }

        public sealed class Tree
        {
            /// <summary>Half the breadth it takes in the row, how high its highest leaves and how low its lowest are.</summary>
            public float Half, Top, Low;

            public readonly List<Crown> Crowns = new List<Crown>();

            /// <summary>What the trades drawn in that year keep of all that was made then, of 100.</summary>
            public float Drawn;
        }

        public readonly Tree[] Trees;

        /// <summary>The height of the ground, the same in every tree.</summary>
        public float Floor { get; private set; }

        public readonly List<Vector3> At = new List<Vector3>(), To = new List<Vector3>(), Off = new List<Vector3>();
        public readonly List<Vector4> Of = new List<Vector4>(), More = new List<Vector4>();

        public readonly List<Vector3> StrandAt = new List<Vector3>(), StrandTo = new List<Vector3>();
        public readonly List<Vector4> StrandOf = new List<Vector4>(), StrandMore = new List<Vector4>();

        /// <param name="alone">Each year's tree as it is seen alone, on the screen there is now.</param>
        /// <param name="row">Each year's tree as it stands in the row: the narrow one.</param>
        public ChainYearsForm(ChainNet net, ChainTreeLaw[] alone, ChainTreeLaw[] row)
        {
            Trees = new Tree[net.Moments.Count];
            double[] sum = new double[Trees.Length];
            double most = 1;
            for (int m = 0; m < Trees.Length; m++)
            {
                for (int i = 0; i < row[m].Own.Length; i++) sum[m] += row[m].Own[i];
                most = Math.Max(most, sum[m]);
            }

            Floor = row[0].Space.Ground;
            float each = (float)(most / Plates);
            for (int m = 0; m < Trees.Length; m++)
            {
                Tree tree = Trees[m] = new Tree { Low = Floor, Drawn = Drawn(net, m) };
                Crowns(net, m, alone[m], row[m], tree, each);
                Limbs(net, m, alone[m], row[m]);
            }

            Strands(net, row, sum);
        }

        static float Drawn(ChainNet net, int moment)
        {
            double today = net.Moments[net.Moments.Count - 1].gdp, sum = 0;
            foreach (ChainNet.Node a in net.Moments[moment].Facts)
            {
                if (a != null) sum += ChainTreeLaw.Leaves(a);
            }

            return (float)(100 * sum / today);
        }

        static int Tier(Vector3 works, float chance) => chance < works.x ? 0 : chance < works.x + works.y ? 1 : 2;

        static float Chance(int a, int b, int c)
        {
            float x = Mathf.Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.547f;
            return x - Mathf.Floor(x);
        }

        void Add(Vector3 at, Vector3 to, Vector3 off, int tree, int node, int tier, float chance, int corner, int kind)
        {
            At.Add(at);
            To.Add(to);
            Off.Add(off);
            Of.Add(new Vector4(tree, node, tier, chance));
            More.Add(new Vector4(corner == 0 ? 1 : 0, corner == 1 ? 1 : 0, corner == 2 ? 1 : 0, kind));
        }

        void Crowns(ChainNet net, int m, ChainTreeLaw alone, ChainTreeLaw row, Tree tree, float each)
        {
            ChainNet.Node[] facts = net.Moments[m].Facts;
            for (int i = 0; i < facts.Length; i++)
            {
                if (facts[i] == null || !row.Grows[i] || row.Own[i] <= 0 || !alone.Grows[i]) continue;
                int many = Mathf.Clamp(Mathf.RoundToInt((float)row.Own[i] / each), Least, Most);
                ChainPad pad = new ChainPad(i, many, row.Root[i]);
                Vector3 room = new Vector3(row.Broad[i], row.Tall[i], row.Broad[i]), was = new Vector3(alone.Broad[i], alone.Tall[i], alone.Broad[i]);
                Vector3 middle = row.At[i];
                room *= Larger;
                tree.Crowns.Add(new Crown { Node = i, At = middle, Broad = room.x, Tall = room.y });
                tree.Half = Mathf.Max(tree.Half, Mathf.Abs(middle.x) + room.x);
                tree.Top = Mathf.Max(tree.Top, middle.y);
                tree.Low = Mathf.Min(tree.Low, middle.y);

                double usd = facts[i].usd;
                float gold = usd > 0 ? (float)(Math.Min(row.Own[i], Math.Max(0, facts[i].gold) * facts[i].Size / usd) / row.Own[i]) : 0;
                Vector3 works = new Vector3(facts[i].works[0], facts[i].works[1], facts[i].works[2]);
                float reach = ChainPad.Reach * Mathf.Sqrt(many);
                for (int j = 0; j < many; j++)
                {
                    float rank = (j + 0.5f) / many, chance = Chance(i, j, m);
                    int tier = rank < gold ? 3 : Tier(works, Mathf.Min(Mathf.Clamp01((1 - rank) / Mathf.Max(1 - gold, 1e-3f)), 0.9999f));
                    float up = Mathf.Repeat(pad.Cell[j].y / 0.8660254f + 0.1f, 1) < 0.25f ? 1 : -1;
                    for (int k = 0; k < 3; k++)
                    {
                        float angle = 0.5f * Mathf.PI + 2 * Mathf.PI * k / 3;
                        Vector2 p = (pad.Cell[j] + 0.57735f * 0.92f * up * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))) / reach;
                        Vector3 on = ChainPad.Dish(p);
                        Add(alone.At[i] + Vector3.Scale(was, on), middle, Vector3.Scale(room, on), m, i, tier, chance, k, Plate);
                    }
                }
            }
        }

        static float Thick(ChainTreeLaw law, ChainNet.Link l) => law.Shows[l.Index] && law.Way[l.Index] != null ? law.Thick[l.Index] : 0;

        static Vector3 Along(Vector3[] way, float t)
        {
            float s = t * (way.Length - 1);
            int i = Mathf.Min((int)s, way.Length - 2);
            return Vector3.Lerp(way[i], way[i + 1], s - i);
        }

        /// <summary>A limb of three flat faces along the way of each link that shows.</summary>
        void Limbs(ChainNet net, int m, ChainTreeLaw alone, ChainTreeLaw row)
        {
            foreach (ChainNet.Link l in net.Links)
            {
                if (l.Moment != m) continue;
                float thin = Thick(alone, l), wide = Thick(row, l);
                if (wide <= 0) continue;
                Vector3[] way = row.Way[l.Index], was = thin > 0 ? alone.Way[l.Index] : null;
                // in the row the limbs are a little stouter, or they would be finer than a pixel
                wide = Mathf.Max(2f * wide, 0.05f);
                Vector3 made = row.Made[l.Index];
                Vector3 Rowed(int s) => Along(way, s / (float)Pieces);
                Vector3 Lone(int s) => was != null ? Along(was, s / (float)Pieces) : alone.At[l.to];

                for (int s = 0; s < Pieces; s++)
                {
                    Vector3 a = Rowed(s), b = Rowed(s + 1), c = Lone(s), d = Lone(s + 1);
                    for (int f = 0; f < 3; f++)
                    {
                        int tier = Tier(made, Chance(l.Index, f, 7));
                        float chance = Chance(l.Index, f, s);
                        Vector3 Ring(Vector3 along, float radius, int k)
                        {
                            Vector3 side = Vector3.Cross(along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up, Vector3.forward);
                            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
                            side.Normalize();
                            float angle = 2 * Mathf.PI * k / 3;
                            return radius * (Mathf.Cos(angle) * side + Mathf.Sin(angle) * Vector3.forward);
                        }

                        Vector3 p = Ring(b - a, wide, f), q = Ring(b - a, wide, f + 1), r = Ring(b - a, wide, f), t = Ring(b - a, wide, f + 1);
                        Vector3 pw = c + Ring(d - c, thin, f), qw = c + Ring(d - c, thin, f + 1), rw = d + Ring(d - c, thin, f), tw = d + Ring(d - c, thin, f + 1);
                        Add(pw, a, p, m, l.to, tier, chance, 0, Limb);
                        Add(rw, b, r, m, l.to, tier, chance, 1, Limb);
                        Add(qw, a, q, m, l.to, tier, chance, 2, Limb);
                        Add(qw, a, q, m, l.to, tier, chance, 0, Limb);
                        Add(rw, b, r, m, l.to, tier, chance, 1, Limb);
                        Add(tw, b, t, m, l.to, tier, chance, 2, Limb);
                    }
                }
            }
        }

        /// <summary>
        /// From a crown to the crown of the same thing in the next year, as broad as its share of the work drawn there; the smallest are
        /// left out. Nothing where a thing ends or begins. The vertex says where the strand starts and ends; Why/ChYears bends it.
        /// </summary>
        void Strands(ChainNet net, ChainTreeLaw[] row, double[] sum)
        {
            for (int m = 0; m + 1 < Trees.Length; m++)
            {
                foreach (Crown a in Trees[m].Crowns)
                {
                    int i = a.Node;
                    int next = Trees[m + 1].Crowns.FindIndex(c => c.Node == i);
                    if (next < 0) continue;
                    Crown b = Trees[m + 1].Crowns[next];
                    float share = (float)(0.5 * (row[m].Own[i] / Math.Max(1, sum[m]) + row[m + 1].Own[i] / Math.Max(1, sum[m + 1])));
                    if (share < Seen) continue;
                    float wide = 4.5f * share;
                    Vector3 from = a.At + new Vector3(0.6f * a.Broad, 0, 0), to = b.At - new Vector3(0.6f * b.Broad, 0, 0);
                    ChainNet.Node facts = net.Moments[m + 1].Facts[i];
                    int tier = facts.works[0] >= facts.works[1] && facts.works[0] >= facts.works[2] ? 0 : facts.works[1] >= facts.works[2] ? 1 : 2;
                    for (int s = 0; s < Strand; s++)
                    {
                        void Corner(int at, int side)
                        {
                            StrandAt.Add(from);
                            StrandTo.Add(to);
                            StrandOf.Add(new Vector4(m, i, tier, at / (float)Strand));
                            StrandMore.Add(new Vector4(side, wide, share, Join));
                        }

                        Corner(s, -1);
                        Corner(s + 1, -1);
                        Corner(s, 1);
                        Corner(s, 1);
                        Corner(s + 1, -1);
                        Corner(s + 1, 1);
                    }
                }
            }
        }
    }
}
