using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>
    /// Gathers flat facets into one mesh for the Why/Figure shader: every triangle with corners of its own, its colour and its
    /// light, the lit ridges and open seams of its sides, and the normals of the facets beyond them, from which the shader finds
    /// the outline. Safe to fill on a worker thread; <see cref="ToMesh"/> runs on the main thread.
    /// </summary>
    public sealed class FacetMesh
    {
        /// <summary>What one facet looks like.</summary>
        public struct Face
        {
            /// <summary>The pure colour of its tier (linear).</summary>
            public Color Tier;

            /// <summary>Its own chance (0..1), its light, its solidity and its place on the circuit of light.</summary>
            public float Own, Light, Alpha, Order;

            /// <summary>The lit ridge and the open seam along each side: x the side opposite to the first corner.</summary>
            public Vector3 Ridge, Seam;

            public static Face Of(Color tier, float own, float light = 1, float alpha = 1) => new Face { Tier = tier, Own = own, Light = light, Alpha = alpha };
        }

        readonly List<Vector3> positions = new List<Vector3>(), beyondA = new List<Vector3>();
        readonly List<Vector4> beyondB = new List<Vector4>(), corners = new List<Vector4>(), ridges = new List<Vector4>(), swings = new List<Vector4>(), drifts = new List<Vector4>(),
            infos = new List<Vector4>(), orbits = new List<Vector4>(), seams = new List<Vector4>();

        readonly List<Color> colors = new List<Color>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();

        /// <summary>The highlight id the facets that follow carry.</summary>
        public float Id;

        /// <summary>What the facets that follow share: a way they fly loose (xyz over a round, w rounds a second) from a start in
        /// that round, and the ring they circle on (radius, height, turn, turns a second).</summary>
        public Vector4 Drift, Orbit;

        public float Start;

        public int Facets => positions.Count / 3;
        public int VertexCount => positions.Count;

        /// <summary>One facet: its corners, the normals beyond its sides (x opposite to the first corner), how its corners swing.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, in Face f, Vector3 n0, Vector3 n1, Vector3 n2, Vector4 sa = default, Vector4 sb = default, Vector4 sc = default,
            BoneWeight wa = default, BoneWeight wb = default, BoneWeight wc = default)
        {
            Corner(a, new Vector3(1, 0, 0), n1, n2, sa, f, wa);
            Corner(b, new Vector3(0, 1, 0), n2, n0, sb, f, wb);
            Corner(c, new Vector3(0, 0, 1), n0, n1, sc, f, wc);
        }

        void Corner(Vector3 p, Vector3 which, Vector3 next, Vector3 after, Vector4 swing, in Face f, BoneWeight weight)
        {
            positions.Add(p);
            beyondA.Add(next);
            beyondB.Add(new Vector4(after.x, after.y, after.z, 1));
            colors.Add(new Color(f.Tier.r, f.Tier.g, f.Tier.b, f.Own));
            corners.Add(new Vector4(which.x, which.y, which.z, f.Light));
            ridges.Add(new Vector4(f.Ridge.x, f.Ridge.y, f.Ridge.z, f.Alpha));
            swings.Add(swing);
            drifts.Add(Drift);
            infos.Add(new Vector4(f.Order, Id, Start, 0));
            orbits.Add(Orbit);
            seams.Add(f.Seam);
            weights.Add(weight);
        }

        /// <summary>A facet with nothing beyond its sides: a loose shard, seen from either side.</summary>
        public void Shard(Vector3 a, Vector3 b, Vector3 c, Face f, float rim = 1)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            f.Ridge = Vector3.one * rim;
            Triangle(a, b, c, f, n, n, n);
            Triangle(a, c, b, f, -n, -n, -n);
        }

        /// <summary>
        /// A closed body from corners and triangles that all turn outward (cross(b - a, c - a) points out): finds what lies beyond
        /// every side. <paramref name="face"/> gives each triangle its look; its ridge and seam come by sides.
        /// </summary>
        public void Solid(IReadOnlyList<Vector3> points, IReadOnlyList<int> triangles, System.Func<int, Face> face, System.Func<int, Vector4> swing = null,
            System.Func<int, BoneWeight> weight = null)
        {
            int n = triangles.Count / 3;
            var normals = new Vector3[n];
            var beside = new Dictionary<long, (int first, int second)>(n * 2);
            for (int t = 0; t < n; t++)
            {
                Vector3 a = points[triangles[3 * t]], b = points[triangles[3 * t + 1]], c = points[triangles[3 * t + 2]];
                normals[t] = Vector3.Cross(b - a, c - a).normalized;
                for (int side = 0; side < 3; side++)
                {
                    long key = Key(triangles[3 * t + (side + 1) % 3], triangles[3 * t + (side + 2) % 3]);
                    beside[key] = beside.TryGetValue(key, out (int first, int second) e) ? (e.first, t) : (t, -1);
                }
            }

            var beyond = new Vector3[3];
            for (int t = 0; t < n; t++)
            {
                int i = triangles[3 * t], j = triangles[3 * t + 1], k = triangles[3 * t + 2];
                Face f = face(t);
                for (int side = 0; side < 3; side++)
                {
                    (int first, int second) = beside[Key(triangles[3 * t + (side + 1) % 3], triangles[3 * t + (side + 2) % 3])];
                    int other = first == t ? second : first;
                    beyond[side] = other < 0 ? normals[t] : normals[other];
                    if (other < 0) f.Ridge[side] = 1;
                }

                Triangle(points[i], points[j], points[k], f, beyond[0], beyond[1], beyond[2], swing?.Invoke(i) ?? default, swing?.Invoke(j) ?? default, swing?.Invoke(k) ?? default,
                    weight?.Invoke(i) ?? default, weight?.Invoke(j) ?? default, weight?.Invoke(k) ?? default);
            }
        }

        static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        /// <summary>A small cut stone of eight facets, all its sides lit: an eye, an ember, a world far off.</summary>
        public void Stone(Vector3 at, float radius, Face f, float squash = 1, Vector4 swing = default) =>
            Stone(at, new Vector3(radius, 0, 0), new Vector3(0, radius * squash, 0), new Vector3(0, 0, radius), f, swing);

        /// <summary>A stone of eight facets with these three half axes.</summary>
        public void Stone(Vector3 at, Vector3 x, Vector3 y, Vector3 z, Face f, Vector4 swing = default)
        {
            for (int k = 0; k < 8; k++)
            {
                Vector3 a = at + ((k & 1) == 0 ? x : -x), b = at + ((k & 2) == 0 ? y : -y), c = at + ((k & 4) == 0 ? z : -z);
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, (a + b + c) / 3 - at) < 0) (b, c) = (c, b);
                Vector3 outward = Vector3.Cross(b - a, c - a).normalized;
                f.Ridge = Vector3.one;
                f.Own = Chance(k, VertexCount);
                Triangle(a, b, c, f, outward, outward, outward, swing, swing, swing);
            }
        }

        /// <summary>A ball cut into facets: an icosahedron, each facet cut in four <paramref name="level"/> times (320 facets at 2),
        /// radius 1, all turned outward.</summary>
        public static void Ball(int level, out List<Vector3> points, out List<int> triangles)
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var p = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < p.Count; i++) p[i] = p[i].normalized;
            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int round = 0; round < level; round++)
            {
                var halves = new Dictionary<long, int>();
                int Half(int a, int b)
                {
                    if (halves.TryGetValue(Key(a, b), out int m)) return m;
                    p.Add((p[a] + p[b]).normalized);
                    return halves[Key(a, b)] = p.Count - 1;
                }

                var finer = new List<int>(faces.Count * 4);
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }

                faces = finer;
            }

            for (int i = 0; i < faces.Count; i += 3)
                if (Vector3.Dot(Vector3.Cross(p[faces[i + 1]] - p[faces[i]], p[faces[i + 2]] - p[faces[i]]), p[faces[i]]) < 0)
                    (faces[i + 1], faces[i + 2]) = (faces[i + 2], faces[i + 1]);
            points = p;
            triangles = faces;
        }

        /// <summary>The mesh; a skinned one with <paramref name="bind"/> poses.</summary>
        public Mesh ToMesh(string name, Bounds bounds, Matrix4x4[] bind = null)
        {
            var mesh = new Mesh { name = name, indexFormat = positions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(positions);
            mesh.SetNormals(beyondA);
            mesh.SetTangents(beyondB);
            mesh.SetColors(colors);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, ridges);
            mesh.SetUVs(2, swings);
            mesh.SetUVs(3, drifts);
            mesh.SetUVs(4, infos);
            mesh.SetUVs(5, orbits);
            mesh.SetUVs(6, seams);
            var indices = new int[positions.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices, 0, false);
            if (bind != null)
            {
                mesh.boneWeights = weights.ToArray();
                mesh.bindposes = bind;
            }

            mesh.bounds = bounds;
            return mesh;
        }

        /// <summary>A material of the shader that draws these meshes.</summary>
        public static Material Material(int queue)
        {
            Shader shader = Shader.Find("Why/Figure");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/Figure is missing: nothing cut from facets is drawn");
                return null;
            }

            return new Material(shader) { renderQueue = queue };
        }

        /// <summary>A facet's own chance, the same at every run.</summary>
        public static float Chance(int k, int seed = 0)
        {
            float x = Mathf.Sin(k * 12.9898f + seed * 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
