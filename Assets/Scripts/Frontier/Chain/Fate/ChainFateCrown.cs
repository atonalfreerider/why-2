using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What a crown seen from near is made of, for one who looks ahead: its plates (a "leaf" in the names here), the grains they crumble into,
    /// the ones it may still get, today's edge, the ones that are lost and its stem; and where its cup stands. All of it is measured from the
    /// middle of the crown. Any thread.
    /// </summary>
    internal sealed class ChainFateCrown
    {
        /// <summary>A corner of any of its parts: four times four numbers, as the shaders ChFate* read them.</summary>
        public struct Corner
        {
            public Vector4 At, Way, Of, Rank;
        }

        static readonly VertexAttributeDescriptor[] CornerIs =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4)
        };

        enum Part { Leaf, Grain, Rim, Fallen }

        /// <summary>
        /// Grains that all leaves crumble into, the least and the most for one of them; grains for each leaf that may still come; and the most of
        /// them, of leaves that may still come, and of leaves that fall.
        /// </summary>
        const int Grains = 5200, LeastGrains = 13, MostGrains = 44, More = 70, MostMore = 7000, MostNew = 1800, MostFallen = 150;

        /// <summary>What is less sure than this has no leaf that could be there in a single future (ChainFateStory.Largest).</summary>
        const float Leafy = 0.04f;

        public Corner[] Crown, Wood;
        public int[] WoodIndex;

        /// <summary>How many leaves fall in ten years; how many grains there are for each leaf of today, and for each that may still come.</summary>
        public int Fallen, PerLeaf;

        public float PerNew;

        public readonly int Leaves;
        public readonly float Broad, Tall, Leaf;

        /// <summary>Its cup: a row of scales for each year of its moat. It has none where there are no rows.</summary>
        public readonly MoatForm Cup;

        /// <summary>Where the stem ends under the crown, and half its breadth there; where the ground is; how thick the stem is.</summary>
        public readonly float Foot, Neck, Ground, Stem;

        /// <summary>Somebody holds it up; it has no stem.</summary>
        public readonly bool Held;

        readonly int seed;
        readonly System.Random chance;

        /// <param name="radius">How large a round crown with as many leaves would be.</param>
        /// <param name="ground">How far the ground is below its middle.</param>
        /// <param name="cup">How many rows its cup has, one a year, what they are made of and where they are worn; its place and breadth are worked out here.</param>
        /// <param name="row">How high a row is.</param>
        public ChainFateCrown(int seed, int leaves, float radius, float ground, MoatForm cup, float row, bool held)
        {
            this.seed = seed;
            Held = held;
            chance = new System.Random(9000 + seed);
            Leaves = leaves;
            Broad = 1.16f * radius;
            Tall = 0.86f * radius;
            Leaf = radius / Mathf.Sqrt(leaves);
            Ground = -ground;
            Stem = Mathf.Max((held ? 0.08f : 0.19f) * radius, held ? 0.004f : 0.0085f);
            Cup = cup;
            if (cup.Rows > 0)
            {
                // the lowest leaves hang over its rim
                Foot = -0.18f * Tall - cup.Rows * row;
                Cup.Foot = new Vector3(0, Foot, 0);
                Cup.Row = row;
                Cup.Wide = MoatForm.Broad(0.92f * Broad, cup.Rows, row);
                Cup.Neck = Neck = Mathf.Max(0.24f * Cup.Wide, 1.12f * Stem);
            }
            else
            {
                // it divides into its twigs
                Neck = Stem;
                Foot = -0.50f * Tall;
            }
        }

        float Next() => (float)chance.NextDouble();
        float Between(float a, float b) => a + (b - a) * Next();

        // ---------------------------------------------------------------- the crown

        /// <param name="most">How sure a leaf ever is: its place among its own kind (more than 1: it may still come), and whether it is a gold one.</param>
        /// <param name="gold">Which part of its leaves is gold; <paramref name="gone"/>: how often it is gone or bought at the end.</param>
        public void Grow(Func<float, bool, float> most, float gold, float gone, int fewer)
        {
            ChainPad pad = new ChainPad(700 + seed, Leaves, false);
            List<Corner> to = new List<Corner>(60000);
            float[] own = new float[Leaves];
            for (int j = 0; j < Leaves; j++) own[j] = Next();
            int grains = PerLeaf = Mathf.Max(3, Mathf.Clamp(Grains / Leaves, LeastGrains, MostGrains) / fewer);
            ChainFateLobes lobes = new ChainFateLobes(pad);
            for (int j = 0; j < Leaves; j++)
            {
                Vector3 at = pad.At[j], way = pad.Out[j];
                Vector2 light = ChainPad.Light(way);
                Corner c = Leafed(Part.Leaf, at, pad.Near[j], way, light.x, pad.High[j], pad.Near[j], own[j], light.y);
                // where it lies in the mosaic of the shell
                (c.Of.y, c.Of.z) = (pad.Cell[j].x, pad.Cell[j].y);
                Add(to, c);
                for (int g = 0; g < grains; g++)
                {
                    float u = Between(-0.8f, 0.8f), w = 0.5f * (1 - Mathf.Pow(Mathf.Abs(u), 1.7f));
                    Corner k = c;
                    k.Of = new Vector4(4 * (int)Part.Grain, u, Between(-w, w), Next());
                    k.Rank.w = (g + Next()) / grains;
                    Add(to, k);
                }
            }

            // ---- what may still come: the leaves after the last, and the light they thin out to
            float end = 1;
            while (end < 14 && most(end, false) > Leafy) end += 0.05f;
            for (int j = 0, n = Mathf.RoundToInt(Mathf.Min((end - 1) * Leaves, MostNew) / (fewer > 1 ? 2 : 1)); j < n; j++)
            {
                float x = 1 + (end - 1) * (j + Next()) / n;
                Vector3 at = Beyond(x, out Vector2 cell);
                Corner k = Leafed(Part.Leaf, at, x, Up, 0.9f, 0, Next(), Next(), Between(0.45f, 0.95f));
                (k.Of.y, k.Of.z) = (cell.x, cell.y);
                Add(to, k);
            }

            float far = 1, all = 0;
            while (far < 14 && most(far, false) > 0.012f)
            {
                all += 0.05f * most(far, false);
                far += 0.05f;
            }

            int tries = Mathf.CeilToInt((far - 1) * Mathf.Min(More * Leaves, MostMore / Mathf.Max(0.02f, all)) / fewer);
            PerNew = far > 1 ? tries / ((far - 1) * Leaves) : 0;
            for (int j = 0; j < tries; j++)
            {
                float x = 1 + (far - 1) * (j + Next()) / tries, needs = Next(), kind = Next();
                if (needs >= most(x, kind < gold)) continue;
                Vector3 at = Beyond(x, out _);
                Corner k = Leafed(Part.Grain, at, x, Up, 0.8f, 0, kind, Next(), needs);
                k.Of.w = Next();
                Add(to, k);
            }

            // ---- today's edge
            int points = 260 / (fewer > 1 ? 2 : 1);
            List<Vector4> rim = lobes.Rim(Tall / Broad, points);
            for (int j = 0; j < rim.Count; j++)
            {
                Corner k = Leafed(Part.Rim, 1.015f * (Vector3)rim[j], 1, Vector3.up, 1, pad.Ranks(rim[j]).x, 0, Next(), 1);
                (k.Of.y, k.Of.z) = (j, rim[j].w);
                Add(to, k);
            }

            // ---- those that are lost
            Fallen = Mathf.Min(MostFallen / (fewer > 1 ? 2 : 1), Mathf.RoundToInt(Leaves * gone));
            for (int j = 0; j < Fallen; j++)
            {
                int of = chance.Next(Leaves);
                Corner k = Leafed(Part.Fallen, pad.At[of], pad.Near[of], pad.Out[of], 0.9f, pad.High[of], Next(), Next(), 0.9f);
                (k.Of.y, k.Of.z) = (pad.Cell[of].x, pad.Cell[of].y);
                k.Of.w = (j + 0.5f) / Fallen;
                Add(to, k);
            }

            Crown = to.ToArray();
        }

        /// <summary>The way the plates that may still come look.</summary>
        static readonly Vector3 Up = new Vector3(0, 0.8f, -0.6f);

        /// <summary>
        /// The place of a plate that comes after the last of today: round the shell, on the same slope, the later the further out. cell: where
        /// that is in the mosaic.
        /// </summary>
        Vector3 Beyond(float x, out Vector2 cell)
        {
            float turn = 2 * Mathf.PI * Next(), far = Mathf.Sqrt(x) * Between(0.99f, 1.07f);
            Vector2 disc = far * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            cell = disc * (ChainPad.Reach * Mathf.Sqrt(Leaves));
            return ChainPad.Dish(disc);
        }

        static Corner Leafed(Part part, Vector3 at, float number, Vector3 way, float sky, float high, float gold, float own, float lamp) => new Corner
        {
            At = new Vector4(at.x, at.y, at.z, number), Way = new Vector4(way.x, way.y, way.z, sky), Of = new Vector4(4 * (int)part, 0, 0, own), Rank = new Vector4(high, gold, own, lamp)
        };

        static void Add(List<Corner> to, Corner c)
        {
            for (int k = 0; k < 3; k++)
            {
                to.Add(c);
                c.Of.x += 1;
            }
        }

        // ---------------------------------------------------------------- the stem

        /// <summary>The stem from the ground up to the cup, spread where it goes into the ground, and what goes on within the cup to the lobes of the crown.</summary>
        public void Stand(int fewer)
        {
            List<Corner> to = new List<Corner>();
            List<int> index = new List<int>();
            float high = Foot - Ground, bend = Between(-0.20f, 0.20f) * Stem, phase = 6.28f * Next(), low = 0.55f * Stem + 0.012f, neck = Cup.Rows > 0 ? 0.94f * Neck : 0.10f * Stem;
            bool bare = Cup.Rows <= 0 && !Held;
            int toes = 5 + chance.Next(3);
            if (!Held) Tube(t => new Vector3(bend * Mathf.Sin(Mathf.PI * t), Ground - 0.012f + t * (high + 0.012f), 0.10f * Stem), (t, turn) =>
            {
                float up = t * high, spread = Mathf.Exp(-up / low), top = bare ? Mathf.Pow(Mathf.Clamp01((up - high + 1.3f * Stem) / (1.3f * Stem)), 1.6f) : Mathf.SmoothStep(0, 1, (up - high + 2.2f * Stem) / (2.2f * Stem));
                float toe = 0.5f + 0.5f * Mathf.Cos(toes * 2 * Mathf.PI * turn + phase + 1.3f * Mathf.Sin(2 * Mathf.PI * turn));
                return Mathf.Lerp(Stem * (0.94f + 0.06f * Mathf.Cos(5 * t + phase)), neck, top) * (1 + spread * (0.30f + 1.05f * toe * toe * toe) + 0.05f * Mathf.Cos(2 * Mathf.PI * 3 * turn + 3 * t));
            }, fewer > 1 ? 7 : 10, 8, Stem, false, 1, to, index);

            // from the bottom of the cup up to the shell; without one the stem itself divides, and the limbs begin within it, as thick together as it is
            ChainPad pad = new ChainPad(700 + seed, Leaves, false);
            Vector3 room = new Vector3(Broad, Tall, Broad);
            for (int k = 0; k < pad.Limbs.Length; k++)
            {
                ChainPad.Limb limb = pad.Limbs[k];
                bool second = limb.On.w > 0.5f, parts = limb.On.w < -0.5f;
                Vector3 end = Vector3.Scale(limb.To, room), from = new Vector3(0.45f * Neck * Mathf.Cos(k * 2.4f), Foot, 0.35f * Neck * Mathf.Sin(k * 2.4f));
                float thick = 0.62f * Mathf.Max(0.19f * Broad / 1.16f, 0.0085f) * limb.Share + 0.0012f, root = 1.25f * thick;
                if (bare)
                {
                    // at first wholly within the stem
                    Vector2 side = new Vector2(end.x, end.z).normalized * (0.36f * Stem);
                    from = new Vector3(side.x, Foot - 2.2f * Stem, side.y);
                    root = Mathf.Lerp(0.40f, 0.52f, Mathf.Clamp01(1.6f * limb.Share)) * Stem;
                }

                // one that others grow out of ends on its way to the shell, where they begin
                Vector3 begin = from;
                if (parts) end = Vector3.Lerp(begin, end, 0.68f);
                if (second)
                {
                    from = Vector3.Lerp(begin, Vector3.Scale(limb.On, room), 0.68f);
                    root = thick;
                }

                // low and then up: a straight limb would come through the hollow of the shell
                Vector3 over = new Vector3(Mathf.Lerp(from.x, end.x, 0.55f), Mathf.Lerp(from.y, end.y, 0.12f), Mathf.Lerp(from.z, end.z, 0.55f));
                Tube(t => Vector3.Lerp(Vector3.Lerp(from, over, t), Vector3.Lerp(over, end, t), t), (t, turn) => Mathf.Lerp(root, (parts ? 0.8f : 0.45f) * thick, t), 4, 8, thick, true, bare ? 1 : 0.75f, to, index, bare);
            }

            Wood = to.ToArray();
            WoodIndex = index.ToArray();
        }

        /// <summary>A cut body along a way that runs upward, eight flat faces; breadth by how far along and at which turn.</summary>
        void Tube(Func<float, Vector3> at, Func<float, float, float> wide, int rings, int around, float thick, bool twig, float light, List<Corner> to, List<int> index, bool limb = false)
        {
            float length = 0, key = 10 + 80 * Next();
            Vector3 last = at(0);
            for (int r = 0; r <= rings; r++)
            {
                // closer together near the ground, where it spreads
                float t = twig ? r / (float)rings : Mathf.Pow(r / (float)rings, 1.6f);
                Vector3 p = at(t), d = (at(Mathf.Min(1, t + 0.02f)) - at(Mathf.Max(0, t - 0.02f))).normalized, side = Vector3.Cross(d, new Vector3(0.2f, 0, 0.98f)).normalized, back = Vector3.Cross(side, d);
                length += (p - last).magnitude;
                last = p;
                for (int a = 0; a <= around; a++)
                {
                    // each joint a little turned against the last, as the limbs of the tree are
                    float turn = a / (float)around, angle = 2 * Mathf.PI * turn + 0.07f * r + key, w = wide(t, turn);
                    Vector3 n = side * Mathf.Cos(angle) + back * Mathf.Sin(angle), on = p + n * w;
                    to.Add(new Corner
                    {
                        At = new Vector4(on.x, on.y, on.z, w), Way = new Vector4(n.x, n.y, n.z, turn), Of = new Vector4(r, 0, 0, length),
                        Rank = new Vector4(key, thick, limb ? 1.5f : twig ? 2 : t, limb ? light * Mathf.Lerp(1, 0.45f, t) : twig ? light * (0.45f + 0.55f * t) : light)
                    });
                }

                if (r == 0) continue;
                int n1 = to.Count - (around + 1), n0 = n1 - (around + 1);
                for (int a = 0; a < around; a++) index.AddRange(new[] { n0 + a, n1 + a, n0 + a + 1, n0 + a + 1, n1 + a, n1 + a + 1 });
            }
        }

        // ---------------------------------------------------------------- meshes

        /// <summary>Main thread. Without an index every three corners are a face.</summary>
        public static Mesh MeshOf(string name, Corner[] corners, int[] index)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(corners.Length, CornerIs);
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length);
            if (index == null)
            {
                index = new int[corners.Length];
                for (int i = 0; i < index.Length; i++) index[i] = i;
            }

            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
