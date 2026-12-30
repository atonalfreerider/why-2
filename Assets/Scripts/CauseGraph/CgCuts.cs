using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.CauseGraph
{
    /// <summary>
    /// The two static meshes of the graph. Neither knows a place: a corner knows the number of its body, a link's corner the numbers of its two
    /// ends, and the shaders look the places up in the tables <see cref="CgDraw"/> writes.
    /// </summary>
    static class CgCuts
    {
        /// <summary>All bodies, each a stone of its own cut: causes of about 8 facets, most laws of 12, the great ones of 22.</summary>
        public static Mesh Stones(CgBook book)
        {
            var pos = new List<Vector3>();
            var normal = new List<Vector3>();
            var corner = new List<Vector4>();
            var a = new List<Vector4>();
            var b = new List<Vector3>();
            var c = new List<Vector3>();
            foreach (CgNode n in book.nodes)
            {
                var chance = new System.Random(n.Index * 7919 + 17);
                float Any() => (float)chance.NextDouble();
                int points = n.Kind == CgKind.Cause ? 6 : n.Kind == CgKind.Drive ? 8 : n.size > 0.24f ? 13 : n.size > 0.12f ? 11 : 8;
                List<Vector3> p = Strewn(points, Any);
                List<int> f = Hull(p);

                var flat = new Vector3[f.Count / 3];
                var beside = new Dictionary<(int, int), int>();
                for (int t = 0; t < flat.Length; t++)
                {
                    int x = f[3 * t], y = f[3 * t + 1], z = f[3 * t + 2];
                    flat[t] = Vector3.Cross(p[y] - p[x], p[z] - p[x]).normalized;
                    if (Vector3.Dot(flat[t], p[x] + p[y] + p[z]) < 0) flat[t] = -flat[t];
                    (beside[(x, y)], beside[(y, z)], beside[(z, x)]) = (t, t, t);
                }

                for (int t = 0; t < flat.Length; t++)
                {
                    int x = f[3 * t], y = f[3 * t + 1], z = f[3 * t + 2];
                    // the facet beyond the side that lies opposite to each corner
                    Vector3 ox = Beyond(y, z), oy = Beyond(z, x), oz = Beyond(x, y);
                    float own = Any();
                    for (int k = 0; k < 3; k++)
                    {
                        pos.Add(p[f[3 * t + k]]);
                        normal.Add(flat[t]);
                        corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, n.Index));
                        a.Add(new Vector4(ox.x, ox.y, ox.z, own));
                        b.Add(oy);
                        c.Add(oz);
                    }
                }

                Vector3 Beyond(int from, int to) => beside.TryGetValue((to, from), out int o) ? flat[o] : Vector3.up;
            }

            var mesh = new Mesh { name = "Graph stones", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(pos);
            mesh.SetNormals(normal);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, a);
            mesh.SetUVs(2, b);
            mesh.SetUVs(3, c);
            int[] all = new int[pos.Count];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            mesh.SetIndices(all, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Points on a ball, as even as a spiral lays them and then pushed out of place: no two stones are cut alike, and none is a ball.</summary>
        static List<Vector3> Strewn(int many, System.Func<float> any)
        {
            var p = new List<Vector3>(many);
            Quaternion turn = Quaternion.Euler(50 * any() - 25, 360 * any(), 50 * any() - 25);
            // longer one way than the others, as crystals are, and that way more or less upright
            Vector3 grown = new Vector3(0.80f + 0.16f * any(), 1.12f + 0.26f * any(), 0.80f + 0.16f * any());
            for (int i = 0; i < many; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / many, r = Mathf.Sqrt(1 - y * y), t = 2.39996f * i;
                Vector3 at = new Vector3(r * Mathf.Cos(t), y, r * Mathf.Sin(t)) + 0.62f * new Vector3(any() - 0.5f, any() - 0.5f, any() - 0.5f);
                p.Add(turn * Vector3.Scale(at.normalized, grown));
            }

            return p;
        }

        /// <summary>The facets of the smallest body that holds all points (few points: every three are tried).</summary>
        internal static List<int> Hull(List<Vector3> p)
        {
            var f = new List<int>();
            for (int i = 0; i < p.Count; i++)
            for (int j = i + 1; j < p.Count; j++)
            for (int k = j + 1; k < p.Count; k++)
            {
                Vector3 n = Vector3.Cross(p[j] - p[i], p[k] - p[i]);
                int over = 0, under = 0;
                for (int q = 0; q < p.Count && (over == 0 || under == 0); q++)
                {
                    if (q == i || q == j || q == k) continue;
                    if (Vector3.Dot(n, p[q] - p[i]) > 0) over++;
                    else under++;
                }

                if (over > 0 && under > 0) continue;
                f.AddRange(over > 0 ? new[] { i, k, j } : new[] { i, j, k });
            }

            return f;
        }

        public const int Pieces = 18;

        /// <summary>Links (its two ends, its number in the table), each a ribbon of <see cref="Pieces"/> pieces that the shader bends between its two ends.</summary>
        public static Mesh Links(IReadOnlyList<(int a, int b, int k)> links)
        {
            int per = 2 * (Pieces + 1);
            var along = new Vector4[links.Count * per];
            var pos = new Vector3[along.Length];
            int[] all = new int[links.Count * Pieces * 6];
            for (int k = 0, w = 0; k < links.Count; k++)
            {
                for (int s = 0; s <= Pieces; s++)
                for (int side = 0; side < 2; side++)
                {
                    int v = k * per + 2 * s + side;
                    pos[v] = new Vector3((float)s / Pieces, side == 0 ? -1 : 1, 0);
                    along[v] = new Vector4(links[k].a, links[k].b, links[k].k, (links[k].k * 0.6180339f) % 1f);
                }

                for (int s = 0; s < Pieces; s++)
                {
                    int v = k * per + 2 * s;
                    (all[w], all[w + 1], all[w + 2], all[w + 3], all[w + 4], all[w + 5]) = (v, v + 1, v + 2, v + 2, v + 1, v + 3);
                    w += 6;
                }
            }

            var mesh = new Mesh { name = "Graph links", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, along);
            mesh.SetIndices(all, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
