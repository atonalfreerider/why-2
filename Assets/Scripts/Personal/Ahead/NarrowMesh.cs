using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Personal
{
    /// <summary>
    /// The four meshes of "Narrow places": the blades (moved when the throats open), the flood and the jets (moved
    /// by their shaders) and the roots. Every facet has points of its own, so that each takes one tone.
    /// </summary>
    static class NarrowMesh
    {
        const int Along = 8, Up = 3;
        static readonly float[] heights = { 0, 0.55f, 0.80f, 1 };

        /// <summary>Points of one blade: two faces.</summary>
        const int PerBlade = Along * Up * 2 * 3 * 2;

        static readonly Vector3 a3 = new Vector3(1, 0, 0), b3 = new Vector3(0, 1, 0), c3 = new Vector3(0, 0, 1);

        /// <summary>All blades. Their points are moved when the throats open (<see cref="Move"/>).</summary>
        public sealed class Blades
        {
            public Mesh Mesh;
            Vector3[] points;
            float[] chances;

            public Blades(NarrowShape shape, float[] open)
            {
                var about = new List<Vector4>();
                var bary = new List<Vector4>();
                var turns = new List<Vector4>();
                var list = new List<Vector3>();
                var random = new System.Random(7);
                for (int p = 0; p < shape.Count; p++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int face = -1; face <= 1; face += 2)
                        {
                            for (int i = 0; i < Along; i++)
                            {
                                for (int j = 0; j < Up; j++)
                                {
                                    // the diagonals alternate: a facetted skin, not a grid of boards
                                    bool other = (i + j) % 2 == 1;
                                    for (int k = 0; k < 2; k++)
                                    {
                                        Corners(i, j, k, other, out Vector2Int u, out Vector2Int v, out Vector2Int w);
                                        float chance = (float)random.NextDouble();
                                        // a side of a facet turns where it is a rim of the blade: the outer lip, the throat, the top
                                        Vector3 t = new Vector3(Rim(v, w), Rim(w, u), Rim(u, v));
                                        Vector2Int[] three = { u, v, w };
                                        for (int c = 0; c < 3; c++)
                                        {
                                            list.Add(Vector3.zero);
                                            about.Add(new Vector4(p, 0, chance, three[c].x / (float)Along));
                                            Vector3 corner = c == 0 ? a3 : c == 1 ? b3 : c3;
                                            bary.Add(new Vector4(corner.x, corner.y, corner.z, face));
                                            turns.Add(new Vector4(t.x, t.y, t.z, heights[three[c].y]));
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // between two places within reach the ring is closed by a low dark wall: what gets through gets through a throat
                int before = -1;
                for (int p = 0; p < shape.Count; p++)
                {
                    if (!shape.Reach[p]) continue;
                    if (before >= 0)
                    {
                        for (int column = 0; column < 2; column++)
                        {
                            Vector3 Edge(int k, float h) => Vector3.Lerp(shape.Blade(before, 1, 0, h, 1, 1), shape.Blade(p, -1, 0, h, 1, 1), k / 2f);
                            Vector3 a = Edge(column, 0), b = Edge(column + 1, 0), c = Edge(column + 1, 0.6f), d = Edge(column, 0.6f);
                            Vector3[] two = column == 0 ? new[] { a, b, c, a, c, d } : new[] { a, b, d, b, c, d };
                            for (int i = 0; i < 6; i++)
                            {
                                list.Add(two[i]);
                                about.Add(new Vector4(before, 1, 0.3f + 0.4f * column, 0));
                                Vector3 corner = i % 3 == 0 ? a3 : i % 3 == 1 ? b3 : c3;
                                bary.Add(new Vector4(corner.x, corner.y, corner.z, -1));
                                turns.Add(new Vector4(0, 0, 0, 0.3f));
                            }
                        }
                    }

                    before = p;
                }

                points = list.ToArray();
                Mesh = new Mesh { name = "Narrow blades", indexFormat = IndexFormat.UInt32 };
                Mesh.MarkDynamic();
                Move(shape, open);
                Mesh.SetUVs(0, about);
                Mesh.SetUVs(1, bary);
                Mesh.SetUVs(2, turns);
                var index = new int[points.Length];
                for (int i = 0; i < index.Length; i++) index[i] = i;
                Mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
                Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            }

            static void Corners(int i, int j, int k, bool other, out Vector2Int u, out Vector2Int v, out Vector2Int w)
            {
                Vector2Int p00 = new Vector2Int(i, j), p10 = new Vector2Int(i + 1, j), p01 = new Vector2Int(i, j + 1), p11 = new Vector2Int(i + 1, j + 1);
                if (!other)
                {
                    u = p00;
                    v = k == 0 ? p10 : p11;
                    w = k == 0 ? p11 : p01;
                }
                else
                {
                    u = k == 0 ? p00 : p10;
                    v = k == 0 ? p10 : p11;
                    w = p01;
                }
            }

            static float Rim(Vector2Int a, Vector2Int b) =>
                a.x == b.x && (a.x == 0 || a.x == Along) || a.y == b.y && a.y == Up ? 1 : 0;

            /// <summary>The blades turn on their outer edge to where the throats stand now. Nothing is allocated.</summary>
            public void Move(NarrowShape shape, float[] open)
            {
                int at = 0;
                for (int p = 0; p < shape.Count; p++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int face = -1; face <= 1; face += 2)
                        {
                            for (int i = 0; i < Along; i++)
                            {
                                for (int j = 0; j < Up; j++)
                                {
                                    bool other = (i + j) % 2 == 1;
                                    for (int k = 0; k < 2; k++)
                                    {
                                        Corners(i, j, k, other, out Vector2Int u, out Vector2Int v, out Vector2Int w);
                                        points[at++] = shape.Blade(p, side, u.x / (float)Along, heights[u.y], face, open[p]);
                                        points[at++] = shape.Blade(p, side, v.x / (float)Along, heights[v.y], face, open[p]);
                                        points[at++] = shape.Blade(p, side, w.x / (float)Along, heights[w.y], face, open[p]);
                                    }
                                }
                            }
                        }
                    }
                }

                Mesh.SetVertices(points);
            }
        }

        /// <summary>A shard folded along its length: two facets, the point ahead.</summary>
        static readonly Vector3[] shard =
        {
            new Vector3(0, 0.05f, 1.05f), new Vector3(-0.48f, -0.14f, -0.35f), new Vector3(0, 0.22f, -0.55f),
            new Vector3(0, 0.05f, 1.05f), new Vector3(0, 0.22f, -0.55f), new Vector3(0.48f, -0.14f, -0.35f)
        };

        public static Mesh Flood(int count)
        {
            var points = new Vector3[count * 6];
            var luck = new Vector4[count * 6];
            var bary = new Vector3[count * 6];
            var random = new System.Random(11);
            for (int i = 0; i < count; i++)
            {
                // where it comes from is spread evenly, the rest is chance
                Vector4 l = new Vector4((float)((i * 0.6180339887) % 1.0), (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                for (int k = 0; k < 6; k++)
                {
                    points[i * 6 + k] = shard[k];
                    luck[i * 6 + k] = l;
                    bary[i * 6 + k] = k % 3 == 0 ? a3 : k % 3 == 1 ? b3 : c3;
                }
            }

            return Loose("Narrow flood", points, luck, bary);
        }

        /// <summary>Plates of the streams, <paramref name="each"/> to a place.</summary>
        public static Mesh Jets(int places, int each)
        {
            var points = new Vector3[places * each * 6];
            var about = new Vector4[points.Length];
            var bary = new Vector3[points.Length];
            var random = new System.Random(13);
            int at = 0;
            for (int p = 0; p < places; p++)
            {
                for (int i = 0; i < each; i++)
                {
                    Vector4 a = new Vector4(p, i, each, (float)random.NextDouble());
                    for (int k = 0; k < 6; k++, at++)
                    {
                        points[at] = shard[k];
                        about[at] = a;
                        bary[at] = k % 3 == 0 ? a3 : k % 3 == 1 ? b3 : c3;
                    }
                }
            }

            return Loose("Narrow jets", points, about, bary);
        }

        static Mesh Loose(string name, Vector3[] points, Vector4[] about, Vector3[] bary)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(points);
            m.SetUVs(0, about);
            m.SetUVs(1, bary);
            var index = new int[points.Length];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            return m;
        }

        /// <summary>
        /// The roots, one for each place within reach: pieces of six-sided crystal with pointed ends and a gap between them, side twigs on the
        /// thick ones; where one is hardly close to anybody there, a thread of small flat plates.
        /// </summary>
        public static Mesh Roots(NarrowShape shape, AheadBook.Place[] places, Vector3 neck)
        {
            var points = new List<Vector3>();
            var about = new List<Vector4>();
            var bary = new List<Vector3>();
            var turns = new List<Vector3>();
            var random = new System.Random(17);
            for (int p = 0; p < shape.Count; p++)
            {
                if (!shape.Reach[p]) continue;
                float tie = Mathf.Clamp01(places[p].tie), thick = Thick(tie);
                bool thread = tie < Threaded;
                // the way, measured
                const int steps = 48;
                var way = new Vector3[steps + 1];
                var far = new float[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    way[i] = shape.Root(p, i / (float)steps, neck, thick);
                    if (i > 0) far[i] = far[i - 1] + Vector3.Distance(way[i - 1], way[i]);
                }

                float whole = far[steps], piece = thread ? 1.0f : 2.6f + 1.2f * tie, gap = thread ? 0.6f : 0.12f;
                int n = 0;
                for (float from = 0; from < whole - 0.4f; from += piece + gap, n++)
                {
                    float to = Mathf.Min(whole, from + piece), share = (from + to) / 2 / whole;
                    Vector3 a = At(way, far, from), b = At(way, far, to);
                    float r = thick * Mathf.Lerp(1.35f, 0.7f, share);
                    if (thread) Flat(a, b, Mathf.Max(0.3f, r), p, from, points, about, bary, turns, random);
                    else Crystal(a, b, to < whole - 0.5f ? r : r * 0.55f, p, from, points, about, bary, turns, random);
                    // twigs off the thick ones, to one side and the other
                    if (thread || tie < 0.55f || n % 3 != 1 || share > 0.82f || share < 0.2f) continue;
                    Vector3 along = (b - a).normalized, aside = Vector3.Cross(Vector3.up, along) * (n % 2 == 0 ? 1 : -1);
                    Vector3 root = Vector3.Lerp(a, b, 0.6f), end = root + (along * 0.6f + aside).normalized * (1.6f + 2.2f * tie);
                    end.y = LifeDesk.Ground + 0.12f;
                    Crystal(root, end, r * 0.45f, p, from + piece, points, about, bary, turns, random);
                }
            }

            var m = new Mesh { name = "Narrow roots", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(points);
            m.SetUVs(0, about);
            m.SetUVs(1, bary);
            m.SetUVs(2, turns);
            var index = new int[points.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            return m;
        }

        /// <summary>Below this tie one is a stranger there: the root is a thread.</summary>
        public const float Threaded = 0.45f;

        /// <summary>Half the breadth of a root for how close one is to those who lead there.</summary>
        public static float Thick(float tie) => 0.10f + 0.72f * tie * tie;

        static Vector3 At(Vector3[] way, float[] far, float s)
        {
            int i = 1;
            while (i < far.Length - 1 && far[i] < s) i++;
            return Vector3.Lerp(way[i - 1], way[i], Mathf.InverseLerp(far[i - 1], far[i], s));
        }

        static void Face(Vector3 x, Vector3 y, Vector3 z, Vector3 turning, int place, float far, float chance, List<Vector3> points,
            List<Vector4> about, List<Vector3> bary, List<Vector3> turns)
        {
            points.Add(x);
            points.Add(y);
            points.Add(z);
            for (int c = 0; c < 3; c++)
            {
                about.Add(new Vector4(place, far, chance, 0));
                bary.Add(c == 0 ? a3 : c == 1 ? b3 : c3);
                turns.Add(turning);
            }
        }

        static void Crystal(Vector3 a, Vector3 b, float r, int place, float far, List<Vector3> points, List<Vector4> about, List<Vector3> bary,
            List<Vector3> turns, System.Random random)
        {
            const int sides = 5;
            Vector3 along = (b - a).normalized, x = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(x, along);
            float length = Vector3.Distance(a, b), point = Mathf.Min(0.3f * length, r * 0.9f), twist = (float)random.NextDouble() * 6;
            for (int i = 0; i < sides; i++)
            {
                float u = twist + i * Mathf.PI * 2 / sides, v = twist + (i + 1) * Mathf.PI * 2 / sides;
                Vector3 p = x * Mathf.Cos(u) * r + y * Mathf.Sin(u) * r, q = x * Mathf.Cos(v) * r + y * Mathf.Sin(v) * r;
                Vector3 p0 = a + along * point + p, q0 = a + along * point + q, p1 = b - along * point + p * 0.82f, q1 = b - along * point + q * 0.82f;
                float chance = (float)random.NextDouble();
                // lit: the ends, where the crystal is cut; its long ridges only softly
                Face(a, q0, p0, new Vector3(1, 0.4f, 0.4f), place, far, chance, points, about, bary, turns);
                Face(p0, q0, q1, new Vector3(0.35f, 0, 1), place, far, chance, points, about, bary, turns);
                Face(p0, q1, p1, new Vector3(1, 0.35f, 0), place, far, chance, points, about, bary, turns);
                Face(p1, q1, b, new Vector3(0.4f, 0.4f, 1), place, far, chance, points, about, bary, turns);
            }
        }

        static void Flat(Vector3 a, Vector3 b, float r, int place, float far, List<Vector3> points, List<Vector4> about, List<Vector3> bary,
            List<Vector3> turns, System.Random random)
        {
            Vector3 along = (b - a).normalized, x = Vector3.Cross(Vector3.up, along).normalized * r * 1.3f, mid = (a + b) / 2 + Vector3.up * r * 0.7f;
            float chance = (float)random.NextDouble();
            Face(a, mid, a + x + (b - a) * 0.5f, new Vector3(1, 1, 0.3f), place, far, chance, points, about, bary, turns);
            Face(mid, b, a + x + (b - a) * 0.5f, new Vector3(1, 0.3f, 1), place, far, chance, points, about, bary, turns);
            Face(a, mid, a - x + (b - a) * 0.5f, new Vector3(1, 1, 0.3f), place, far, chance * 0.5f, points, about, bary, turns);
            Face(mid, b, a - x + (b - a) * 0.5f, new Vector3(1, 0.3f, 1), place, far, chance * 0.5f, points, about, bary, turns);
        }
    }
}
