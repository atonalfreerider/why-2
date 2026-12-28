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
        public const int Plate = 0, Limb = 1, Join = 2, Ground = 3, Dusk = 4;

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
                Rest(row[m], tree, sum[m], each);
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
                // a root is crowded at half the size of the others (ChainTreeLaw.Size): here all are crowded alike, so that the larger has more
                if (row.Root[i])
                {
                    ChainTreeLaw.Pad(row.Leaf, row.Own[i], row.Space.Largest, row.Space.Flat, out float free, out float _);
                    ChainTreeLaw.Pad(row.Leaf, row.Own[i], row.Space.Largest * 0.5f, row.Space.Flat, out float held, out float _);
                    room *= free / held;
                }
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

                Neck(net, m, i, alone, row, was, middle, room);
            }
        }

        /// <summary>
        /// From where the limbs meet up into the crown they hold: the thickest of them runs on, a little wider towards the plates.
        /// Nothing where the crown sits on the meeting itself, as a root's does.
        /// </summary>
        void Neck(ChainNet net, int m, int i, ChainTreeLaw alone, ChainTreeLaw row, Vector3 was, Vector3 middle, Vector3 room)
        {
            Vector3 under = ChainPad.Dish(Vector2.zero) - new Vector3(0, 0.04f, 0);
            Vector3 foot = row.Foot[i], head = middle + Vector3.Scale(room, under), lone = alone.Foot[i], up = alone.At[i] + Vector3.Scale(was, under);
            if (head.y - foot.y < 0.03f) return;
            float thin = 0, wide = 0.05f;
            ChainNet.Link most = null;
            foreach (ChainNet.Link l in net.Links)
            {
                if (l.Moment != m || l.to != i || Thick(row, l) <= 0) continue;
                thin = Mathf.Max(thin, Thick(alone, l));
                if (most != null && Thick(row, l) <= Thick(row, most)) continue;
                most = l;
                wide = Mathf.Max(wide, 2f * Thick(row, l));
            }

            float flare = Mathf.Max(1, Mathf.Min(1.35f, 0.3f * room.x / wide));
            ChainNet.Node a = net.Moments[m].Facts[i];
            Vector3 works = most != null ? row.Made[most.Index] : new Vector3(a.works[0], a.works[1], a.works[2]);
            for (int f = 0; f < 3; f++)
            {
                // face by face in the colours of the limb that runs on
                int tier = Tier(works, Chance(most != null ? most.Index : i, f, 7));
                Face(m, i, tier, Chance(i, f, 13), Limb, f, lone, up, thin, thin * flare, foot, head, wide, wide * flare);
            }
        }

        /// <summary>One side of a limb of three flat faces, from a to b in the row and from c to d in the tree seen alone.</summary>
        void Face(int m, int node, int tier, float chance, int kind, int f, Vector3 c, Vector3 d, float thinLow, float thinHigh, Vector3 a, Vector3 b, float low, float high)
        {
            Vector3 p = Ring(b - a, low, f), q = Ring(b - a, low, f + 1), r = Ring(b - a, high, f), t = Ring(b - a, high, f + 1);
            Vector3 pw = c + Ring(d - c, thinLow, f), qw = c + Ring(d - c, thinLow, f + 1), rw = d + Ring(d - c, thinHigh, f), tw = d + Ring(d - c, thinHigh, f + 1);
            Add(pw, a, p, m, node, tier, chance, 0, kind);
            Add(rw, b, r, m, node, tier, chance, 1, kind);
            Add(qw, a, q, m, node, tier, chance, 2, kind);
            Add(qw, a, q, m, node, tier, chance, 0, kind);
            Add(rw, b, r, m, node, tier, chance, 1, kind);
            Add(tw, b, t, m, node, tier, chance, 2, kind);
        }

        /// <summary>A corner of the three of a limb that runs along <paramref name="along"/>.</summary>
        static Vector3 Ring(Vector3 along, float radius, int k)
        {
            Vector3 side = Vector3.Cross(along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up, Vector3.forward);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            side.Normalize();
            float angle = 2 * Mathf.PI * k / 3;
            return radius * (Mathf.Cos(angle) * side + Mathf.Sin(angle) * Vector3.forward);
        }

        /// <summary>
        /// The work that is not drawn, as the dark wood of the Tree shows it: behind each tree a stem and dark crowns that together have
        /// what is missing of its year's work, plate for plate as large as those before them. So every year shows as much work.
        /// </summary>
        void Rest(ChainTreeLaw row, Tree tree, double drawn, float each)
        {
            if (tree.Drawn <= 0 || tree.Drawn >= 99.5f || tree.Crowns.Count == 0) return;
            int m = Array.IndexOf(Trees, tree);
            double missing = drawn * (100 - tree.Drawn) / tree.Drawn;
            // the breadth of one crown by the law of the Tree, uncrowded: so many leaves fill it
            float q = Mathf.Sqrt(1.25f + row.Space.Flat), broad = Mathf.Clamp(0.72f * tree.Half, 0.6f, 2.4f);
            float leaves = Mathf.Pow(broad / (Larger * row.Leaf * q), 2);
            int many = Mathf.Max(1, Mathf.CeilToInt((float)missing / leaves));
            float share = (float)missing / many;
            float r = row.Leaf * Mathf.Sqrt(share);
            Vector3 room = Larger * new Vector3(r * q, r / q, r * q);
            float high = tree.Top - Floor, from = Floor + 0.16f * high, to = tree.Top - 0.12f * high;
            const float Behind = 0.9f;
            float top = from;
            float weights = 0;
            for (int c = 0; c < many; c++) weights += 0.7f + 0.6f * Chance(m, c, 3);
            for (int c = 0; c < many; c++)
            {
                // no two alike, and none quite where the next rule would put it: a wood, not a shelf
                float at = many == 1 ? 0.6f : (c + 0.6f * (Chance(m, c, 5) - 0.5f)) / (many - 1f);
                float own = (float)missing * (0.7f + 0.6f * Chance(m, c, 3)) / weights;
                Vector3 size = room * Mathf.Sqrt(own / share);
                float side = (c % 2 == 0 ? -1 : 1) * (0.10f + 0.34f * Chance(m, c, 9));
                Vector3 middle = new Vector3(side * tree.Half, Mathf.Lerp(from, to, at), Behind + 0.02f * c);
                top = Mathf.Max(top, middle.y);
                int plates = Mathf.Max(3, Mathf.RoundToInt(own / each));
                ChainPad pad = new ChainPad(1000 + 97 * m + c, plates, false);
                float reach = ChainPad.Reach * Mathf.Sqrt(plates);
                for (int j = 0; j < plates; j++)
                {
                    float up = Mathf.Repeat(pad.Cell[j].y / 0.8660254f + 0.1f, 1) < 0.25f ? 1 : -1, chance = Chance(m, c, j);
                    for (int k = 0; k < 3; k++)
                    {
                        float angle = 0.5f * Mathf.PI + 2 * Mathf.PI * k / 3;
                        // the plates close into one dark form: with gaps between them it would read as a net
                        Vector3 on = ChainPad.Dish((pad.Cell[j] + 0.57735f * 1.04f * up * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))) / reach);
                        Add(middle, middle, Vector3.Scale(size, on), m, -1, 0, chance, k, Dusk);
                    }
                }

                Vector3 fork = new Vector3(0, middle.y - 0.14f * high, Behind), into = middle + new Vector3(0, -0.2f * size.y, 0);
                for (int f = 0; f < 3; f++) Face(m, -1, 0, Chance(m, f, c), Dusk, f, fork, into, 0.05f, 0.04f, fork, into, 0.07f, 0.04f);
            }

            float thick = 0.05f + 0.16f * (100 - tree.Drawn) / 100;
            Vector3 ground = new Vector3(0, Floor, Behind), crest = new Vector3(0, top - 0.1f * high, Behind);
            for (int f = 0; f < 3; f++) Face(m, -1, 0, Chance(m, f, 99), Dusk, f, ground, crest, thick, 0.05f, ground, crest, thick, 0.05f);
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
                    for (int f = 0; f < 3; f++) Face(m, l.to, Tier(made, Chance(l.Index, f, 7)), Chance(l.Index, f, s), Limb, f, c, d, thin, thin, a, b, wide, wide);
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
