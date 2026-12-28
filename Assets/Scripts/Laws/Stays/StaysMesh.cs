using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Laws
{
    /// <summary>
    /// The one head of "Who stays" and the mesh that holds many of them (LwStays.shader). No portrait and no sex: the head
    /// is the middle between the man and the woman of Data/frontier/heads.json, point by point, cut a little differently for
    /// each by a seed from its id. The same seed says in which order its facets come off, so that one head always crumbles
    /// the same way; the face (eyes, nose, mouth) is never among the first, so that at 60 in 100 it still looks at one.
    /// In heights of the head: y 0 at the foot of the neck, 1 at the crown, the middle of front and back on the axis, z ahead.
    /// Round the foot of the neck may lie a ring of plates, the seat: what stays when the one who holds it goes.
    /// </summary>
    internal sealed class StaysMesh
    {
        /// <summary>Share of the shell that leaves before the first facet of the face does.</summary>
        const float FaceHolds = 0.42f;

        /// <summary>What a facet of the ring is (LwStays.shader), after the kinds of <see cref="HeadShapes"/>.</summary>
        const int Ring = 6;

        /// <summary>Plates round the ring, how far out its upper and lower edge stand, and how high these are (heights of a head).</summary>
        const int Plates = 14;

        const float Inner = 0.215f, Outer = 0.285f, High = 0f, Low = -0.04f;

        struct Facet
        {
            public int A, B, C, Kind;
        }

        /// <summary>A chance that is the same in every run, from 0 to 1.</summary>
        struct Seed
        {
            uint s;

            public Seed(string id)
            {
                s = 2166136261u;
                foreach (char c in id) s = (s ^ c) * 16777619u;
                if (s == 0) s = 1;
                Next();
                Next();
            }

            public float Next()
            {
                s ^= s << 13;
                s ^= s >> 17;
                s ^= s << 5;
                return (s >> 8) / 16777216f;
            }
        }

        readonly Vector3[] points;
        readonly Facet[] facets;
        readonly int[][] beside;
        readonly bool[][] hard;
        readonly Vector3[] shards;
        readonly Vector3 mindAt, mindHalf;

        /// <summary>The farthest the head reaches from its axis, and from its crown to the foot of the neck, in its own heights.</summary>
        public float Reach { get; private set; }

        /// <summary>Facets of one head, mind and shell (the lid of the neck left out: nobody sees into a head from below).</summary>
        public int FacetsPerHead => facets.Length + shards.Length / 3;

        StaysMesh(Vector3[] points, Facet[] facets, int[][] beside, bool[][] hard, Vector3[] shards, Vector3 mindAt, Vector3 mindHalf)
        {
            this.points = points;
            this.facets = facets;
            this.beside = beside;
            this.hard = hard;
            this.shards = shards;
            this.mindAt = mindAt;
            this.mindHalf = mindHalf;
        }

        /// <summary>The middle of the man and the woman; null where there are no heads.</summary>
        public static StaysMesh Neutral()
        {
            HeadShape man = HeadShapes.Get("man"), woman = HeadShapes.Get("woman");
            if (man == null || woman == null || man.Points.Length != woman.Points.Length) return null;
            Vector3 Mid(Vector3 a, Vector3 b) => 0.5f * (a + b);
            float neck = Mid(man.Neck, woman.Neck).y, high = Mid(man.Crown, woman.Crown).y - neck;
            float middle = 0.25f * (man.Front + woman.Front + man.Back + woman.Back);
            Vector3 U(Vector3 p) => (p - new Vector3(0, neck, middle)) / high;

            Vector3[] points = new Vector3[man.Points.Length];
            float reach = 0;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = U(Mid(man.Points[i], woman.Points[i]));
                reach = Mathf.Max(reach, new Vector2(points[i].x, points[i].z).magnitude);
            }

            float foot = 0.5f * (man.Foot + woman.Foot);
            List<Facet> facets = new List<Facet>();
            for (int t = 0; t < man.Facets.Length; t++)
            {
                int[] f = man.Facets[t];
                if (man.Points[f[0]].y < foot + 0.001f && man.Points[f[1]].y < foot + 0.001f && man.Points[f[2]].y < foot + 0.001f) continue;
                facets.Add(new Facet { A = f[0], B = f[1], C = f[2], Kind = man.Kinds[t] });
            }

            // who lies beyond each side, and which sides are hard
            int n = facets.Count;
            Dictionary<long, (int first, int second)> pairs = new Dictionary<long, (int, int)>(n * 3);
            for (int t = 0; t < n; t++)
            {
                Facet f = facets[t];
                for (int k = 0; k < 3; k++)
                {
                    long key = Side(f, k);
                    pairs[key] = pairs.TryGetValue(key, out (int first, int second) p) ? (p.first, t) : (t, -1);
                }
            }

            int[][] beside = new int[n][];
            bool[][] edges = new bool[n][];
            for (int t = 0; t < n; t++)
            {
                beside[t] = new int[3];
                edges[t] = new bool[3];
                for (int k = 0; k < 3; k++)
                {
                    long key = Side(facets[t], k);
                    (int first, int second) = pairs[key];
                    beside[t][k] = first == t ? second : first;
                    edges[t][k] = man.Hard.Contains(key);
                }
            }

            Vector3[] unit = HeadShapes.Faces;
            Vector3 at = U(Mid(man.MindAt, woman.MindAt)), half = Mid(man.MindHalf, woman.MindHalf) / high;
            Vector3[] shards = new Vector3[unit.Length];
            // a little smaller than the brain, so that no shard stands out of the shell
            for (int i = 0; i < unit.Length; i++) shards[i] = at + Vector3.Scale(unit[i], 0.86f * half);
            return new StaysMesh(points, facets.ToArray(), beside, edges, shards, at, half) { Reach = reach };
        }

        static long Side(Facet f, int k)
        {
            int a = k == 0 ? f.B : k == 1 ? f.C : f.A, b = k == 0 ? f.C : k == 1 ? f.A : f.B;
            return HeadShape.Between(a, b);
        }

        /// <summary>
        /// The mesh of so many heads, in three parts: the shell, the glass of its vault, and the mind, which may be drawn after
        /// the glass. A head's place in the list is the one it has in the uniforms.
        /// </summary>
        public Mesh Make(string name, IReadOnlyList<string> ids, Bounds bounds, bool ring)
        {
            int perHead = FacetsPerHead, corners = 3 * (perHead + (ring ? 2 * Plates : 0)) * ids.Count;
            var pos = new List<Vector3>(corners);
            var normal = new List<Vector3>(corners);
            var middle = new List<Vector4>(corners);
            var corner = new List<Vector4>(corners);
            var hards = new List<Vector4>(corners);
            var own = new List<Vector4>(corners);
            var a = new List<Vector3>(corners);
            var b = new List<Vector3>(corners);
            var c = new List<Vector3>(corners);
            var drift = new List<Vector3>(corners);
            var solid = new List<int>(corners);
            var glass = new List<int>(corners / 2);
            var stone = new List<int>(corners / 4);

            int shell = facets.Length, mind = shards.Length / 3;
            Vector3[] p = new Vector3[points.Length], normals = new Vector3[shell];
            float[] share = new float[perHead];
            float[] key = new float[perHead];
            int[] order = new int[perHead];

            for (int h = 0; h < ids.Count; h++)
            {
                Seed seed = new Seed(ids[h]);
                // cut a little differently: broader, longer, higher by a few hundredths, and no point quite where it was
                Vector3 stretch = new Vector3(1 + 0.07f * (seed.Next() - 0.5f), 1 + 0.04f * (seed.Next() - 0.5f), 1 + 0.06f * (seed.Next() - 0.5f));
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 jitter = new Vector3(seed.Next() - 0.5f, seed.Next() - 0.5f, seed.Next() - 0.5f) * 0.022f;
                    // the foot of the neck stays flat
                    if (points[i].y < 0.02f) jitter.y = 0;
                    p[i] = Vector3.Scale(points[i], stretch) + jitter;
                }

                for (int t = 0; t < shell; t++)
                {
                    Facet f = facets[t];
                    normals[t] = Vector3.Cross(p[f.B] - p[f.A], p[f.C] - p[f.A]).normalized;
                }

                // the order in which they come off: all by chance, but the first are never of the face
                for (int t = 0; t < perHead; t++)
                {
                    float r = seed.Next();
                    bool face = false;
                    if (t < shell)
                    {
                        Facet f = facets[t];
                        Vector3 m = (p[f.A] + p[f.B] + p[f.C]) / 3;
                        face = f.Kind == HeadShapes.Eye || f.Kind == HeadShapes.Face && m.z > 0.2f && m.y > 0.2f && m.y < 0.68f && Mathf.Abs(m.x) < 0.2f;
                    }

                    key[t] = face ? 1 + r : r;
                    order[t] = t;
                }

                // the mind and the shell each lose their own share: a chance of 73 leaves 73 of 100 of both in place
                Array.Sort(order, 0, shell, Comparer<int>.Create((x, y) => key[x].CompareTo(key[y])));
                // the first places are filled from what is not face; after them face and the rest come off mixed
                int early = Mathf.RoundToInt(FaceHolds * shell);
                for (int i = early; i < shell; i++) key[order[i]] = seed.Next();
                Array.Sort(order, early, shell - early, Comparer<int>.Create((x, y) => key[x].CompareTo(key[y])));
                Array.Sort(order, shell, mind, Comparer<int>.Create((x, y) => key[x].CompareTo(key[y])));
                for (int i = 0; i < shell; i++) share[order[i]] = (i + 0.5f) / shell;
                for (int i = 0; i < mind; i++) share[order[shell + i]] = (i + 0.5f) / mind;

                Vector3 centre = Vector3.Scale(mindAt, stretch);
                for (int t = 0; t < perHead; t++)
                {
                    Vector3 v0, v1, v2, n0;
                    int kind;
                    Vector3 sides = Vector3.zero;
                    Vector3 n1, n2, n3;
                    if (t < shell)
                    {
                        Facet f = facets[t];
                        v0 = p[f.A];
                        v1 = p[f.B];
                        v2 = p[f.C];
                        n0 = normals[t];
                        kind = f.Kind;
                        for (int k = 0; k < 3; k++) sides[k] = hard[t][k] ? 1 : 0;
                        n1 = beside[t][0] >= 0 ? normals[beside[t][0]] : -n0;
                        n2 = beside[t][1] >= 0 ? normals[beside[t][1]] : -n0;
                        n3 = beside[t][2] >= 0 ? normals[beside[t][2]] : -n0;
                    }
                    else
                    {
                        int s = 3 * (t - shell);
                        v0 = Vector3.Scale(shards[s], stretch);
                        v1 = Vector3.Scale(shards[s + 1], stretch);
                        v2 = Vector3.Scale(shards[s + 2], stretch);
                        n0 = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                        if (Vector3.Dot(n0, (v0 + v1 + v2) / 3 - centre) < 0) n0 = -n0;
                        kind = HeadShapes.Mind;
                        n1 = n2 = n3 = n0;
                    }

                    Vector3 m = (v0 + v1 + v2) / 3;
                    // out from the axis of the head, somewhat up and down as the facet lies
                    Vector3 way = (m - new Vector3(0, 0.55f, 0)).normalized + 0.5f * n0;
                    way.Normalize();
                    Vector4 mid = new Vector4(m.x, m.y, m.z, share[t]);
                    float chance = seed.Next();
                    Vector4 mine = new Vector4(h, seed.Next(), seed.Next(), seed.Next());
                    List<int> into = t >= shell ? stone : kind == HeadShapes.Glass ? glass : solid;
                    for (int k = 0; k < 3; k++)
                    {
                        into.Add(pos.Count);
                        pos.Add(k == 0 ? v0 : k == 1 ? v1 : v2);
                        normal.Add(n0);
                        middle.Add(mid);
                        corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind));
                        hards.Add(new Vector4(sides.x, sides.y, sides.z, chance));
                        own.Add(mine);
                        a.Add(n1);
                        b.Add(n2);
                        c.Add(n3);
                        drift.Add(way);
                    }
                }

                // the ring: two facets a plate, a share no chance reaches, so none of it ever leaves
                if (!ring) continue;
                for (int i = 0; i < 2 * Plates; i++)
                {
                    int plate = i / 2;
                    float from = 2 * Mathf.PI * (plate + 0.06f) / Plates, to = 2 * Mathf.PI * (plate + 0.94f) / Plates;
                    Vector3 At(float a, float r, float y) => new Vector3(r * Mathf.Sin(a), y, r * Mathf.Cos(a));
                    Vector3 u0 = At(from, Inner, High), u1 = At(to, Inner, High), l0 = At(from, Outer, Low), l1 = At(to, Outer, Low);
                    Vector3 v0 = u0, v1 = i % 2 == 0 ? l0 : l1, v2 = i % 2 == 0 ? l1 : u1;
                    Vector3 n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                    Vector3 m = (v0 + v1 + v2) / 3;
                    if (Vector3.Dot(n, new Vector3(m.x, 0.4f, m.z)) < 0) n = -n;
                    float chance = Mathf.Repeat(plate * 0.6180339f, 1);
                    // the side that splits a plate is no edge of it
                    Vector3 sides = i % 2 == 0 ? new Vector3(1, 0, 1) : new Vector3(1, 1, 0);
                    for (int k = 0; k < 3; k++)
                    {
                        solid.Add(pos.Count);
                        pos.Add(k == 0 ? v0 : k == 1 ? v1 : v2);
                        normal.Add(n);
                        middle.Add(new Vector4(m.x, m.y, m.z, 2));
                        corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, Ring));
                        hards.Add(new Vector4(sides.x, sides.y, sides.z, chance));
                        own.Add(new Vector4(h, 0.5f, 0.5f, 0.5f));
                        a.Add(n);
                        b.Add(n);
                        c.Add(n);
                        drift.Add(Vector3.zero);
                    }
                }
            }

            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, subMeshCount = 3 };
            mesh.SetVertices(pos);
            mesh.SetNormals(normal);
            mesh.SetUVs(0, middle);
            mesh.SetUVs(1, corner);
            mesh.SetUVs(2, hards);
            mesh.SetUVs(3, own);
            mesh.SetUVs(4, a);
            mesh.SetUVs(5, b);
            mesh.SetUVs(6, c);
            mesh.SetUVs(7, drift);
            mesh.SetTriangles(solid, 0, false);
            mesh.SetTriangles(glass, 1, false);
            mesh.SetTriangles(stone, 2, false);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
