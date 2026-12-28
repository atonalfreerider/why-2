using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// One head of Data/frontier/heads.json (Tools/frontier/heads.py): the same net of points and facets for everybody, moved. Metres,
    /// x to one side, y up, z where the face looks; the origin on the axis of the neck under the chin. Its mesh has two parts: the face,
    /// neck, ears and eyes (submesh 0) and the glass of the vault over the mind (submesh 1).
    /// </summary>
    public sealed class HeadShape
    {
        public string Id;

        /// <summary>The brain's size.</summary>
        public float Litres;

        public Mesh Mesh;

        /// <summary>The ellipsoid the mind fills: its middle and half its breadth, height and length. It is nearly as large as the brain, never larger
        /// than the glass around it has room for (Tools/frontier/heads.py, LAID).</summary>
        public Vector3 MindAt, MindHalf;

        /// <summary>Places other things hold on to.</summary>
        public Vector3 Brow, Nape, Chin, Crown, Neck, EyeL, EyeR;

        /// <summary>How low and high the head reaches (the neck's clean cut, the top of the skull), how far ahead and behind, and to each side.</summary>
        public float Foot, Top, Front, Back, Side;

        internal Vector3[] Points;
        internal int[][] Facets;
        internal int[] Kinds;
        internal HashSet<long> Hard;

        /// <summary>
        /// The head seen from the side, in heights of it (the neck's cut 0, the crown 1; ahead +, from the middle), for those who draw
        /// one flat: how far back and how far ahead it reaches at a height.
        /// </summary>
        public void Reaches(float up, out float back, out float ahead)
        {
            float high = Crown.y - Neck.y, y = Neck.y + Mathf.Clamp(up, 0.004f, 0.985f) * high, low = float.MaxValue, most = float.MinValue;
            foreach (int[] f in Facets)
            {
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = Points[f[k]], b = Points[f[(k + 1) % 3]];
                    if ((a.y - y) * (b.y - y) > 0 || Mathf.Abs(b.y - a.y) < 1e-6f) continue;
                    float z = Mathf.Lerp(a.z, b.z, (y - a.y) / (b.y - a.y));
                    low = Mathf.Min(low, z);
                    most = Mathf.Max(most, z);
                }
            }

            float middle = 0.5f * (Front + Back);
            back = (low - middle) / high;
            ahead = (most - middle) / high;
        }

        /// <summary>The mind as seen from the side, in the same measure: its middle (ahead, up) and its half sizes.</summary>
        public void MindSide(out Vector2 at, out Vector2 half)
        {
            float high = Crown.y - Neck.y;
            at = new Vector2((MindAt.z - 0.5f * (Front + Back)) / high, (MindAt.y - Neck.y) / high);
            half = new Vector2(MindHalf.z, MindHalf.y) / high;
        }

        /// <summary>The side between two points, whichever way round.</summary>
        internal static long Between(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
    }

    /// <summary>
    /// The heads and the stone of the mind, one of each for everybody, made the first time they are asked for. Main thread.
    /// A head in the scene is a <see cref="Head"/>.
    /// </summary>
    public static class HeadShapes
    {
        public const string Resource = "Data/frontier/heads";

        /// <summary>What a facet of a head is (heads.json); the mind's own facets are 5.</summary>
        public const int Face = 0, Glass = 1, Eye = 2, Neck = 3, Ear = 4, Mind = 5;

        /// <summary>The shards of the mind.</summary>
        public const int Shards = 28;

        sealed class File
        {
            public string[] names;
            public int[][] facets;
            public int[] kinds;
            public int[][] hard;
            public Entry[] heads;
        }

        sealed class Entry
        {
            public string id;
            public float litres;
            public float[][] points;
            public MindEntry mind;
            public Dictionary<string, float[]> marks;
        }

        sealed class MindEntry
        {
            public float[] at, half;
        }

        static File file;
        static readonly Dictionary<string, HeadShape> shapes = new Dictionary<string, HeadShape>();
        static Mesh stone;
        static Vector3[] middles, faces;

        /// <summary>Nobody's head in particular: the middle between the man and the woman, point by point. For whoever the viewer is.</summary>
        public const string Anyone = "anyone";

        /// <summary>The head with this id: man, woman, child, old, anyone, or a species of Data/peoples.json. A man's where there is none.</summary>
        public static HeadShape Get(string id)
        {
            if (shapes.TryGetValue(id, out HeadShape s) && s.Mesh != null) return s;
            if (file == null)
            {
                TextAsset text = Resources.Load<TextAsset>(Resource);
                if (text == null)
                {
                    Debug.LogError("[Why] HeadShapes: no " + Resource);
                    return null;
                }

                file = JsonConvert.DeserializeObject<File>(text.text);
            }

            Entry entry = id == Anyone ? Between(Array.Find(file.heads, h => h.id == "man"), Array.Find(file.heads, h => h.id == "woman"))
                : Array.Find(file.heads, h => h.id == id);
            s = Make(entry ?? file.heads[0]);
            shapes[id] = s;
            return s;
        }

        static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        /// <summary>The middle of two heads: all of them have the same points in the same order.</summary>
        static Entry Between(Entry a, Entry b)
        {
            if (a == null || b == null || a.points.Length != b.points.Length) return a ?? b;
            float[] Mid(float[] x, float[] y) => new[] { (x[0] + y[0]) / 2, (x[1] + y[1]) / 2, (x[2] + y[2]) / 2 };
            Entry e = new Entry
            {
                id = Anyone, litres = (a.litres + b.litres) / 2, points = new float[a.points.Length][], marks = new Dictionary<string, float[]>(),
                mind = new MindEntry { at = Mid(a.mind.at, b.mind.at), half = Mid(a.mind.half, b.mind.half) }
            };
            for (int i = 0; i < e.points.Length; i++) e.points[i] = Mid(a.points[i], b.points[i]);
            foreach (KeyValuePair<string, float[]> m in a.marks) e.marks[m.Key] = Mid(m.Value, b.marks[m.Key]);
            return e;
        }

        static HeadShape Make(Entry e)
        {
            HeadShape s = new HeadShape
            {
                Id = e.id, Litres = e.litres, MindAt = V(e.mind.at), MindHalf = V(e.mind.half), Brow = V(e.marks["brow"]), Nape = V(e.marks["nape"]),
                Chin = V(e.marks["chin"]), Crown = V(e.marks["crown"]), Neck = V(e.marks["neck"]), EyeL = V(e.marks["eyeL"]), EyeR = V(e.marks["eyeR"]),
                Points = new Vector3[e.points.Length], Hard = new HashSet<long>()
            };
            foreach (int[] h in file.hard) s.Hard.Add(HeadShape.Between(h[0], h[1]));
            for (int i = 0; i < e.points.Length; i++)
            {
                Vector3 p = V(e.points[i]);
                s.Points[i] = p;
                s.Foot = Mathf.Min(s.Foot, p.y);
                s.Top = Mathf.Max(s.Top, p.y);
                s.Front = Mathf.Max(s.Front, p.z);
                s.Back = Mathf.Min(s.Back, p.z);
                s.Side = Mathf.Max(s.Side, Mathf.Abs(p.x));
            }

            // the neck ends in a clean cut: closed here, or one would look into it from below
            int[][] facets = Lid(s, out int[] kinds);
            s.Facets = facets;
            s.Kinds = kinds;

            // who lies beyond each side: the light of an outline comes on where that facet has turned away from the eye
            int n = facets.Length;
            Vector3[] normals = new Vector3[n];
            Dictionary<long, (int first, int second)> beside = new Dictionary<long, (int, int)>(n * 3);
            for (int t = 0; t < n; t++)
            {
                int[] f = facets[t];
                normals[t] = Vector3.Cross(s.Points[f[1]] - s.Points[f[0]], s.Points[f[2]] - s.Points[f[0]]).normalized;
                for (int k = 0; k < 3; k++)
                {
                    long key = HeadShape.Between(f[(k + 1) % 3], f[(k + 2) % 3]);
                    beside[key] = beside.TryGetValue(key, out (int first, int second) b) ? (b.first, t) : (t, -1);
                }
            }

            float[] far = FromMind(s, facets);
            Builder mesh = new Builder();
            List<int> solid = new List<int>(n * 3), glass = new List<int>(n * 3);
            for (int t = 0; t < n; t++)
            {
                int[] f = facets[t];
                int kind = kinds[t];
                Vector3 hard = Vector3.zero;
                Vector3[] beyond = new Vector3[3];
                for (int k = 0; k < 3; k++)
                {
                    long key = HeadShape.Between(f[(k + 1) % 3], f[(k + 2) % 3]);
                    hard[k] = s.Hard.Contains(key) ? 1 : 0;
                    (int first, int second) = beside[key];
                    int other = first == t ? second : first;
                    // an open side (the neck's cut, an ear's rim) turns wherever one sees the facet
                    beyond[k] = other >= 0 ? normals[other] : -normals[t];
                }

                float chance = Mathf.Repeat(t * 0.6180339887f + 0.31f, 1);
                List<int> into = kind == Glass ? glass : solid;
                for (int k = 0; k < 3; k++)
                {
                    bool pupil = file.names[f[k]].StartsWith("e0", StringComparison.Ordinal);
                    into.Add(mesh.Corner(s.Points[f[k]], normals[t], k, kind, hard, chance, beyond, new Vector4(0, 0, pupil ? 1 : 0, far[t])));
                }
            }

            s.Mesh = mesh.ToMesh("Head " + e.id, solid, glass);
            s.Mesh.bounds = new Bounds(new Vector3(0, 0.5f * (s.Top + s.Foot), 0.5f * (s.Front + s.Back)),
                new Vector3(3 * s.Side, 1.3f * (s.Top - s.Foot), 1.3f * (s.Front - s.Back) + 0.05f));
            return s;
        }

        /// <summary>
        /// Where each facet stands among all of them by how far it lies from the mind, 0 the nearest to 1 the farthest, a little unevenly:
        /// of a forebear's face so much is blue, from the mind outward, as its mind has grown (<see cref="Head.Life"/>).
        /// </summary>
        static float[] FromMind(HeadShape s, int[][] facets)
        {
            int n = facets.Length;
            float[] key = new float[n], far = new float[n];
            int[] order = new int[n];
            for (int t = 0; t < n; t++)
            {
                int[] f = facets[t];
                Vector3 d = (s.Points[f[0]] + s.Points[f[1]] + s.Points[f[2]]) / 3 - s.MindAt;
                key[t] = new Vector3(d.x / s.MindHalf.x, d.y / s.MindHalf.y, d.z / s.MindHalf.z).magnitude * (0.85f + 0.3f * Mathf.Repeat(t * 0.7548777f, 1));
                order[t] = t;
            }

            Array.Sort(order, (a, b) => key[a].CompareTo(key[b]));
            for (int i = 0; i < n; i++) far[order[i]] = (i + 0.5f) / n;
            return far;
        }

        /// <summary>The facets of the file, and a fan over the open foot of the neck.</summary>
        static int[][] Lid(HeadShape s, out int[] kinds)
        {
            List<int> ring = new List<int>();
            for (int i = 0; i < s.Points.Length; i++)
                if (s.Points[i].y < s.Foot + 0.001f) ring.Add(i);
            ring.Sort((a, b) => Mathf.Atan2(s.Points[a].z - s.Neck.z, s.Points[a].x).CompareTo(Mathf.Atan2(s.Points[b].z - s.Neck.z, s.Points[b].x)));
            List<int[]> facets = new List<int[]>(file.facets);
            List<int> what = new List<int>(file.kinds);
            for (int i = 1; i + 1 < ring.Count; i++)
            {
                int[] f = { ring[0], ring[i], ring[i + 1] };
                // Unity's front, cross(b - a, c - a), looks down
                if (Vector3.Cross(s.Points[f[1]] - s.Points[f[0]], s.Points[f[2]] - s.Points[f[0]]).y > 0) (f[1], f[2]) = (f[2], f[1]);
                facets.Add(f);
                what.Add(Neck);
            }

            kinds = what.ToArray();
            return facets.ToArray();
        }

        /// <summary>The corners of a mesh of facets as WhyHead.shader reads them: three of its own for every facet.</summary>
        sealed class Builder
        {
            readonly List<Vector3> at = new List<Vector3>(1024), normal = new List<Vector3>(1024), a = new List<Vector3>(1024), b = new List<Vector3>(1024), c = new List<Vector3>(1024);
            readonly List<Vector4> corner = new List<Vector4>(1024), hard = new List<Vector4>(1024), about = new List<Vector4>(1024);

            public int Corner(Vector3 p, Vector3 n, int which, int kind, Vector3 sides, float chance, Vector3[] beyond, Vector4 more)
            {
                at.Add(p);
                normal.Add(n);
                corner.Add(new Vector4(which == 0 ? 1 : 0, which == 1 ? 1 : 0, which == 2 ? 1 : 0, kind));
                hard.Add(new Vector4(sides.x, sides.y, sides.z, chance));
                a.Add(beyond[0]);
                b.Add(beyond[1]);
                c.Add(beyond[2]);
                about.Add(more);
                return at.Count - 1;
            }

            public Mesh ToMesh(string name, params List<int>[] parts)
            {
                Mesh mesh = new Mesh { name = name, subMeshCount = parts.Length };
                mesh.SetVertices(at);
                mesh.SetNormals(normal);
                mesh.SetUVs(0, corner);
                mesh.SetUVs(1, hard);
                mesh.SetUVs(2, a);
                mesh.SetUVs(3, b);
                mesh.SetUVs(4, c);
                mesh.SetUVs(5, about);
                for (int i = 0; i < parts.Length; i++) mesh.SetTriangles(parts[i], i, false);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        /// <summary>The middle of every shard of the stone, parts of the ellipsoid it fills.</summary>
        public static Vector3[] Middles
        {
            get
            {
                if (middles == null || stone == null) Stone();
                return middles;
            }
        }

        /// <summary>The outer face of every shard, three corners each, in the same measure (for who merges many minds into one mesh).</summary>
        internal static Vector3[] Faces
        {
            get
            {
                if (faces == null || stone == null) Stone();
                return faces;
            }
        }

        /// <summary>
        /// The stone of the mind: twenty-eight shards that stop short of one another, seven round each end, fourteen round the middle, as in
        /// Frontier/Person/PersonMind, but its corners lie on an ellipsoid of radius one, so that a head scales it to its own vault and it
        /// fills it.
        /// </summary>
        public static Mesh Stone()
        {
            if (stone != null) return stone;
            const int Round = 7;
            // cut by hand, not turned: every corner stands out as far as it likes, the same for all shards that meet there
            Vector3 Cut(float along, float around, int which)
            {
                float a = 2 * Mathf.PI * around / Round, broad = Mathf.Sqrt(1 - along * along) * (0.93f + 0.14f * Frontier.PersonLaw.Chance(which, 61));
                return new Vector3(broad * Mathf.Sin(a), broad * Mathf.Cos(a), along + 0.10f * (Frontier.PersonLaw.Chance(which, 62) - 0.5f));
            }

            Vector3 behind = new Vector3(0, -0.05f, -1.06f), point = new Vector3(0, 0.08f, 1.08f);
            Vector3[] back = new Vector3[Round], front = new Vector3[Round];
            for (int i = 0; i < Round; i++)
            {
                back[i] = Cut(-0.48f, i, i);
                front[i] = Cut(0.42f, i + 0.5f, Round + i);
            }

            Builder mesh = new Builder();
            List<int> tri = new List<int>(Shards * 21);
            middles = new Vector3[Shards];
            faces = new Vector3[Shards * 3];
            int shard = 0;
            void Wedge(Vector3 x, Vector3 y, Vector3 z)
            {
                Vector3[] face = { x, y, z }, low = new Vector3[3];
                Vector3 middle = (face[0] + face[1] + face[2]) / 3;
                for (int k = 0; k < 3; k++)
                {
                    face[k] = Vector3.Lerp(face[k], middle, 0.11f);
                    low[k] = face[k] * 0.55f;
                }

                middles[shard] = (face[0] + face[1] + face[2]) / 3;
                Array.Copy(face, 0, faces, shard * 3, 3);
                void Facet(Vector3 i, Vector3 j, Vector3 k, int wall)
                {
                    Vector3 n = Vector3.Cross(j - i, k - i).normalized;
                    if (Vector3.Dot(n, i + j + k) < 0 && wall == 0) n = -n;
                    // nothing of the stone is an outline of its own: its faces are lit on their sides, its walls not
                    Vector3[] beyond = { n, n, n };
                    float chance = Frontier.PersonLaw.Chance(shard, 63);
                    Vector3 sides = wall == 0 ? Vector3.one : Vector3.zero;
                    Vector3[] p = { i, j, k };
                    for (int m = 0; m < 3; m++) tri.Add(mesh.Corner(p[m], n, m, Mind, sides, chance, beyond, new Vector4(shard, wall, 0, 0)));
                }

                Facet(face[0], face[1], face[2], 0);
                for (int k = 0; k < 3; k++)
                {
                    int l = (k + 1) % 3;
                    Facet(face[k], low[k], low[l], 1);
                    Facet(face[k], low[l], face[l], 1);
                }

                shard++;
            }

            for (int i = 0; i < Round; i++)
            {
                int j = (i + 1) % Round;
                Wedge(behind, back[j], back[i]);
                Wedge(back[i], back[j], front[i]);
                Wedge(front[i], back[j], front[j]);
                Wedge(front[i], front[j], point);
            }

            stone = mesh.ToMesh("Mind stone", tri);
            stone.bounds = new Bounds(Vector3.zero, new Vector3(3, 3, 3));
            return stone;
        }

        // ------------------------------------------------------------------ materials

        static readonly Dictionary<int, Material[]> materials = new Dictionary<int, Material[]>();

        /// <summary>
        /// The materials of all heads that draw from a render queue on: the face and neck (it writes depth), the mind after it, the glass of
        /// the vault last, over both. So heads that stand before one another overlap rightly.
        /// </summary>
        internal static Material[] Materials(int queue)
        {
            if (materials.TryGetValue(queue, out Material[] m) && m[0] != null) return m;
            Shader shader = Shader.Find("Why/Head");
            if (shader == null)
            {
                Debug.LogError("[Why] HeadShapes: no shader Why/Head");
                return null;
            }

            Material Make(string name, int at, float part, float depth)
            {
                Material mat = new Material(shader) { name = name, renderQueue = at };
                mat.SetFloat("_Part", part);
                mat.SetFloat("_ZWrite", depth);
                return mat;
            }

            m = new[] { Make("Head", queue, 0, 1), Make("Head mind", queue + 1, 2, 1), Make("Head glass", queue + 2, 1, 0) };
            materials[queue] = m;
            return m;
        }
    }
}
