using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Frontier;

namespace Why.CauseGraph
{
    /// <summary>
    /// The four players as heads, not stones (order S42): a person is the head of the app; an organisation is a head of the same shape made of
    /// larger small heads that stand in floors; a state a larger one filled to the skin with many more; a swarm of agents a head of bright shards that
    /// find together for some seconds and scatter again. All four look three quarters toward the eye.
    /// </summary>
    public sealed class CgHeads : ICgPart
    {
        /// <summary>How high each stands, world units, by the player's id.</summary>
        static float High(string id) => id == "person" ? 1.0f : id == "state" ? 1.75f : 1.35f;

        /// <summary>How far it looks aside from the eye, degrees, and how long it takes to look to the other side, seconds.</summary>
        const float Aside = 42f, Glide = 0.6f;

        /// <summary>A head changes side only when it stands this far (world units) on the other side of the middle: one on the middle keeps its side.</summary>
        const float Margin = 0.8f;

        sealed class One
        {
            public int node;
            public float high, scale;
            public Vector3 middle;        // of the shape, metres
            public Head head;             // a person
            public Transform root;        // a crowd
            public MeshRenderer crowd;
            public Mesh mesh;
            public float swarm, ordered;
            public int side;              // 1 looks one way, -1 the other, 0 not yet shown
            public float yaw;             // degrees aside now
            public Vector4 told, more;
        }

        /// <summary>Half the breadth such a head takes, as a part of half its height.</summary>
        // A swarm's shards fly out to 0.55 of its height (the radius in CgHead.shader), which is 1.1 of half its height; a shard's own size on top.
        static float Broad(string id) => id == "swarm" ? 1.15f : 0.72f;

        internal static float Broad(int node) => Broad(CgPlaces.Node(node).id);

        /// <summary>Half the room a player's head takes when it stands full: for the camera.</summary>
        internal static Vector3 Room(CgNode player)
        {
            float half = 0.5f * High(player.id), broad = (Broad(player.id) + 0.03f) * half;
            return new Vector3(broad, half, broad);
        }

        static readonly List<One> heads = new List<One>(4);
        static float[] half = System.Array.Empty<float>();
        static readonly int TierId = Shader.PropertyToID("_CgTier"), LookId = Shader.PropertyToID("_CgLook"), SpanId = Shader.PropertyToID("_CgSpan"),
            MoreId = Shader.PropertyToID("_CgMore");
        MaterialPropertyBlock block;
        Material material;

        /// <summary>Half the height of the head drawn at a body now, world units; 0 where there is none. For the names, which keep off it.</summary>
        internal static float Half(int node) => node < half.Length ? half[node] : 0;

        public void Build(CgLayer graph)
        {
            heads.Clear();
            half = new float[graph.Book.nodes.Length];
            block = new MaterialPropertyBlock();
            Shader shader = Shader.Find("Why/CgHead");
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            if (shader == null || shape == null)
            {
                Debug.LogError("[Why] the graph of causes: no shape or no shader for its heads");
                return;
            }

            material = new Material(shader) { name = "Graph heads", renderQueue = 3000 };
            foreach (CgNode n in graph.Book.nodes)
            {
                if (n.Kind != CgKind.Player) continue;
                var one = new One { node = n.Index, high = High(n.id), middle = new Vector3(0, 0.5f * (shape.Top + shape.Foot), 0.5f * (shape.Front + shape.Back)) };
                one.scale = one.high / (shape.Top - shape.Foot);
                if (n.id == "person")
                {
                    one.head = new Head(graph.transform, HeadShapes.Anyone, PeoplesData.Blue, 3000, "Graph person");
                }
                else
                {
                    one.swarm = n.id == "swarm" ? 1 : 0;
                    one.ordered = n.id == "firm" ? 1 : 0;
                    one.mesh = n.id == "firm" ? Tiers(shape, 11)
                        : n.id == "state" ? Crowd(shape, Strewn(shape, 420, 5), 1.38f, false, 5) : Crowd(shape, Strewn(shape, 260, 23), 1.45f, true, 23);
                    var go = new GameObject("Graph head " + n.id);
                    go.transform.SetParent(graph.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = one.mesh;
                    one.crowd = go.AddComponent<MeshRenderer>();
                    one.crowd.sharedMaterial = material;
                    one.crowd.shadowCastingMode = ShadowCastingMode.Off;
                    one.crowd.receiveShadows = false;
                    one.crowd.lightProbeUsage = LightProbeUsage.Off;
                    one.crowd.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    one.crowd.enabled = false;
                    one.root = go.transform;
                    Color c = PeoplesData.Blue;
                    block.Clear();
                    block.SetVector(TierId, new Vector4(c.r, c.g, c.b, 1));
                    block.SetVector(SpanId, new Vector4(shape.Foot, shape.Top, one.middle.z, 0));
                    block.SetVector(LookId, new Vector4(1, 0, one.swarm, 0));
                    one.told = new Vector4(1, 0, one.swarm, 0);
                    one.more = new Vector4(0, 0, one.ordered, 0);
                    block.SetVector(MoreId, one.more);
                    one.crowd.SetPropertyBlock(block);
                }

                heads.Add(one);
                graph.Draw.Elsewhere[n.Index] = true;
            }

            // for pictures: gnear=ID,DIST looks at one body from near
            FrontierShots.Setting("gnear", v =>
            {
                string[] two = v.Split(',');
                CgNode n = graph.Book.Of(two[0]);
                if (n == null || two.Length != 2 || !float.TryParse(two[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float far))
                {
                    Debug.LogError($"[Why] gnear={v}: a body and a distance are wanted");
                    return;
                }

                CameraPose p = graph.Root.Rig.Goal;
                (p.Target, p.Distance) = (CgPlaces.At[n.Index], far);
                graph.Root.Rig.SetPose(p);
            });
        }

        public void Tick(CgLayer graph, CameraRig rig, float seconds, bool on)
        {
            // the upright line through the middle of the four: who stands right of it looks one way, who stands left the other
            Vector3 pivot = default;
            foreach (One o in heads) pivot += CgPlaces.At[o.node] / heads.Count;
            foreach (One o in heads)
            {
                float full = CgPlaces.Node(o.node).size * CgPlaces.Unit;
                // as large as its body is, of its full size: it grows out of the clock with it
                float grown = on && CgState.Blend > 0 && full > 0 ? CgPlaces.Radius[o.node] / full : 0;
                bool show = grown > 0.01f;
                half[o.node] = show ? 0.5f * o.high * grown : 0;
                if (o.head != null)
                {
                    o.head.Shown = show;
                }
                else if (o.crowd.enabled != show) o.crowd.enabled = show;

                if (!show)
                {
                    o.side = 0;
                    continue;
                }

                Vector3 at = CgPlaces.At[o.node], eye = rig.Cam.transform.position - at;
                // those at the left look inward, and so do those at the right
                float off = Vector3.Dot(at - pivot, rig.Cam.transform.right);
                if (o.side == 0)
                {
                    o.side = off > 0.5f ? 1 : -1;
                    o.yaw = o.side * Aside;
                }
                else if (Mathf.Abs(off) > Margin) o.side = off > 0 ? 1 : -1;

                o.yaw = Mathf.MoveTowards(o.yaw, o.side * Aside, 2 * Aside / Glide * seconds);
                Vector3 flat = new Vector3(eye.x, 0, eye.z).normalized;
                Vector3 way = Quaternion.AngleAxis(o.yaw, Vector3.up) * flat;
                way.y = 0.35f * eye.y / Mathf.Max(eye.magnitude, 1e-4f);
                Quaternion facing = Quaternion.LookRotation(way.normalized, Vector3.up);
                float s = o.scale * grown;
                Vector3 foot = at - facing * o.middle * s;
                float dim = graph.Draw.Dim(o.node), light = graph.Draw.Light(o.node), fallen = CgPlaces.Fallen[o.node];
                if (o.head != null)
                {
                    o.head.Root.SetPositionAndRotation(foot, facing);
                    o.head.Root.localScale = new Vector3(s, s, s);
                    // what stood on what was taken away goes out, eyes first
                    o.head.Bright = Mathf.Lerp(0.2f, 1.15f, dim) * (1 + 0.35f * light) * (1 - 0.8f * fallen);
                    o.head.MindBright = Mathf.Lerp(0.2f, 1f, dim) * (1 - 0.9f * fallen);
                    o.head.Awake = 1 - fallen;
                    o.head.Tick();
                    continue;
                }

                o.root.SetPositionAndRotation(foot, facing);
                o.root.localScale = new Vector3(s, s, s);
                // the small ones turn a little further than the large one, to be seen from the side, where a head is known best
                Vector4 look = new Vector4(dim, light, o.swarm, 0.8f * o.yaw / Aside);
                // (a swarm does not scatter before it has its place: at the stair it stands formed)
                Vector4 more = new Vector4(fallen, Mathf.InverseLerp(0.75f, 0.95f, CgState.Blend), o.ordered, 0);
                if (look == o.told && more == o.more) continue;
                (o.told, o.more) = (look, more);
                o.crowd.GetPropertyBlock(block);
                block.SetVector(LookId, look);
                block.SetVector(MoreId, more);
                o.crowd.SetPropertyBlock(block);
            }
        }

        public void Drop()
        {
            foreach (One o in heads)
            {
                if (o.mesh != null) Object.Destroy(o.mesh);
                if (o.root != null) Object.Destroy(o.root.gameObject);
                if (o.head != null && o.head.Root != null) Object.Destroy(o.head.Root.gameObject);
            }

            heads.Clear();
            half = System.Array.Empty<float>();
            if (material != null) Object.Destroy(material);
        }

        // ------------------------------------------------------------------ where the small ones stand

        struct Spot
        {
            public Vector3 at, normal;
            public bool eye;
        }

        /// <summary>The facets of the large head that make its skin (not the cut under the neck), with their normals.</summary>
        static Vector3 Normal(HeadShape s, int t)
        {
            int[] f = s.Facets[t];
            return Vector3.Cross(s.Points[f[1]] - s.Points[f[0]], s.Points[f[2]] - s.Points[f[0]]).normalized;
        }

        static void Eyes(HeadShape s, List<Spot> spots)
        {
            foreach (Vector3 e in new[] { s.EyeL, s.EyeR })
                spots.Add(new Spot { at = e + new Vector3(0, 0, 0.006f), normal = Vector3.forward, eye = true });
        }

        /// <summary>Spread over the skin as evenly as chance lets: each new one the farthest from all before it among a few tried.</summary>
        static List<Spot> Strewn(HeadShape s, int many, int seed)
        {
            var chance = new System.Random(seed);
            int n = s.Facets.Length;
            var sum = new float[n];
            float all = 0;
            for (int t = 0; t < n; t++)
            {
                int[] f = s.Facets[t];
                float a = 0.5f * Vector3.Cross(s.Points[f[1]] - s.Points[f[0]], s.Points[f[2]] - s.Points[f[0]]).magnitude;
                all += Normal(s, t).y < -0.95f ? 0 : a;
                sum[t] = all;
            }

            var spots = new List<Spot>(many);
            Eyes(s, spots);
            while (spots.Count < many)
            {
                Spot best = default;
                float most = -1;
                for (int k = 0; k < 14; k++)
                {
                    float pick = (float)chance.NextDouble() * all;
                    int t = System.Array.BinarySearch(sum, pick);
                    t = Mathf.Min(n - 1, t < 0 ? ~t : t);
                    float u = (float)chance.NextDouble(), v = (float)chance.NextDouble();
                    if (u + v > 1) (u, v) = (1 - u, 1 - v);
                    int[] f = s.Facets[t];
                    Vector3 p = s.Points[f[0]] + u * (s.Points[f[1]] - s.Points[f[0]]) + v * (s.Points[f[2]] - s.Points[f[0]]);
                    float near = float.MaxValue;
                    foreach (Spot o in spots) near = Mathf.Min(near, (o.at - p).sqrMagnitude);
                    if (near <= most) continue;
                    most = near;
                    best = new Spot { at = p, normal = Normal(s, t) };
                }

                spots.Add(best);
            }

            return spots;
        }

        /// <summary>The floors of an organisation, and the height of a small head there as a part of the height of a floor.</summary>
        const int Floors = 6;

        const float OfFloor = 0.80f;

        /// <summary>Where the skin is cut at a height: pieces of line, in their order round the head.</summary>
        static List<(Vector3 a, Vector3 b, Vector3 n)> Cut(HeadShape s, float y)
        {
            var pieces = new List<(Vector3 a, Vector3 b, Vector3 n, float round)>();
            for (int t = 0; t < s.Facets.Length; t++)
            {
                Vector3 n = Normal(s, t);
                if (n.y < -0.95f) continue;
                int[] f = s.Facets[t];
                Vector3 first = default;
                int met = 0;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = s.Points[f[k]], b = s.Points[f[(k + 1) % 3]];
                    if ((a.y - y) * (b.y - y) >= 0) continue;
                    Vector3 p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                    if (met++ == 0) first = p;
                    else
                    {
                        Vector3 m = 0.5f * (first + p);
                        pieces.Add((first, p, n, Mathf.Atan2(m.x, m.z - 0.5f * (s.Front + s.Back))));
                    }
                }
            }

            pieces.Sort((x, z) => x.round.CompareTo(z.round));
            var cut = new List<(Vector3, Vector3, Vector3)>(pieces.Count);
            foreach ((Vector3 a, Vector3 b, Vector3 n, float _) in pieces) cut.Add((a, b, n));
            return cut;
        }

        /// <summary>
        /// An organisation: a few dozen small heads, large enough to be known one by one, in level floors one over another with a dark gap and a
        /// thin ledge between them, up to the crown.
        /// </summary>
        static Mesh Tiers(HeadShape s, int seed)
        {
            float floor = (s.Top - s.Foot) / Floors, size = OfFloor * floor, along = 1.25f * size;
            var spots = new List<Spot>(80);
            var ledges = new List<(Vector3 a, Vector3 b, Vector3 n)>();
            for (int row = 0; row < Floors; row++)
            {
                float y = s.Foot + (row + 0.5f) * floor, round = 0;
                List<(Vector3 a, Vector3 b, Vector3 n)> cut = Cut(s, y);
                foreach ((Vector3 a, Vector3 b, Vector3 _) in cut) round += (b - a).magnitude;
                if (round <= 0) continue;
                int many = Mathf.Max(3, Mathf.RoundToInt(round / along));
                // evenly round the floor, every other floor set half a step on
                float step = round / many, walked = 0, next = ((row & 1) == 0 ? 0.25f : 0.75f) * step;
                foreach ((Vector3 a, Vector3 b, Vector3 n) in cut)
                {
                    float len = (b - a).magnitude;
                    while (next <= walked + len && len > 1e-6f)
                    {
                        spots.Add(new Spot { at = Vector3.Lerp(a, b, (next - walked) / len), normal = n });
                        next += step;
                    }

                    walked += len;
                }

                // the ledge it stands on
                float under = y - 0.46f * floor;
                foreach ((Vector3 a, Vector3 b, Vector3 n) in Cut(s, Mathf.Max(under, s.Foot + 0.03f * floor))) ledges.Add((a, b, n));
            }

            return Crowd(s, spots, size / Mathf.Max(1e-4f, Apart(s, spots.Count)), false, seed, true, ledges, 0.07f * floor);
        }

        // ------------------------------------------------------------------ the small ones

        /// <summary>
        /// A small head of our own cut, a height of one about its middle, the face to +z, 40 facets: a profile that one knows at a few pixels
        /// (neck, nape, skull, brow, nose, chin), narrow at its rim and full in the middle of each side.
        /// </summary>
        /// <param name="clear">Flat sides with a sharp outline, for heads that are seen one by one.</param>
        static List<Vector3> Little(bool clear)
        {
            // ahead, up, half the breadth of the rim there
            float[,] side =
            {
                { -0.14f, -0.50f, 0.10f }, { -0.18f, -0.22f, 0.10f }, { -0.46f, 0.12f, 0.18f }, { -0.30f, 0.43f, 0.16f }, { 0.10f, 0.50f, 0.15f },
                { 0.35f, 0.24f, 0.17f }, { 0.66f, -0.08f, 0.03f }, { 0.34f, -0.15f, 0.12f }, { 0.35f, -0.32f, 0.07f }, { 0.08f, -0.50f, 0.10f }
            };
            float[,] sharp =
            {
                { -0.16f, -0.50f, 0.17f }, { -0.18f, -0.26f, 0.17f }, { -0.46f, 0.10f, 0.19f }, { -0.32f, 0.42f, 0.18f }, { 0.08f, 0.50f, 0.18f },
                { 0.36f, 0.22f, 0.18f }, { 0.64f, -0.12f, 0.10f }, { 0.34f, -0.18f, 0.16f }, { 0.40f, -0.38f, 0.14f }, { 0.06f, -0.50f, 0.17f }
            };
            if (clear) side = sharp;
            float middle = clear ? 0.21f : 0.24f;
            int n = side.GetLength(0);
            var f = new List<Vector3>(n * 12);
            for (int k = 0; k < n; k++)
            {
                int l = (k + 1) % n;
                Vector3 a = new Vector3(side[k, 2], side[k, 1], side[k, 0]), b = new Vector3(side[l, 2], side[l, 1], side[l, 0]);
                Vector3 c = new Vector3(-a.x, a.y, a.z), d = new Vector3(-b.x, b.y, b.z);
                // the two sides, and the band over the edge between them
                f.Add(new Vector3(middle, 0.08f, -0.04f));
                f.Add(a);
                f.Add(b);
                f.Add(new Vector3(-middle, 0.08f, -0.04f));
                f.Add(c);
                f.Add(d);
                f.Add(a);
                f.Add(c);
                f.Add(d);
                f.Add(a);
                f.Add(d);
                f.Add(b);
            }

            return f;
        }

        /// <summary>How far apart so many stand on the skin.</summary>
        static float Apart(HeadShape s, int many)
        {
            float area = 0;
            for (int t = 0; t < s.Facets.Length; t++)
            {
                int[] f = s.Facets[t];
                area += 0.5f * Vector3.Cross(s.Points[f[1]] - s.Points[f[0]], s.Points[f[2]] - s.Points[f[0]]).magnitude;
            }

            return Mathf.Sqrt(area / many);
        }

        /// <summary>
        /// The one mesh of a crowd: a small head (or a shard) at every spot, <paramref name="large"/> times as large as their spacing, and under
        /// them the large head's own skin, drawn in a little and dark, so that no gap shows what lies behind.
        /// </summary>
        static Mesh Crowd(HeadShape s, List<Spot> spots, float large, bool shards, int seed, bool tiers = false,
            List<(Vector3 a, Vector3 b, Vector3 n)> ledges = null, float thick = 0)
        {
            var chance = new System.Random(seed);
            float Any() => (float)chance.NextDouble();
            var pos = new List<Vector3>();
            var corner = new List<Vector4>();
            var place = new List<Vector4>();
            var big = new List<Vector3>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c, float kind, Vector4 where, Vector3 normal)
            {
                pos.Add(a);
                pos.Add(b);
                pos.Add(c);
                for (int k = 0; k < 3; k++)
                {
                    corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind));
                    place.Add(where);
                    big.Add(normal);
                }
            }

            var middle = new Vector3(0, 0.5f * (s.Top + s.Foot), 0.5f * (s.Front + s.Back));
            for (int t = 0; t < s.Facets.Length; t++)
            {
                int[] f = s.Facets[t];
                Vector3 n = Normal(s, t);
                // (between floors the dark inside lies deep: the gaps are to be seen)
                Vector3 In(int k) => (s.Points[f[k]] - middle) * (shards ? 0.70f : tiers ? 0.66f : 0.84f);
                Triangle(In(0), In(1), In(2), 1, new Vector4(middle.x, middle.y, middle.z, 0), n);
            }

            if (ledges != null)
                foreach ((Vector3 a, Vector3 b, Vector3 n) in ledges)
                {
                    Vector3 p = a - middle, q = b - middle, up = new Vector3(0, thick, 0);
                    var where = new Vector4(middle.x, middle.y, middle.z, 0);
                    Triangle(p, q, q + up, 4, where, n);
                    Triangle(p, q + up, p + up, 4, where, n);
                }

            float apart = Apart(s, spots.Count);
            List<Vector3> little = Little(tiers);
            foreach (Spot spot in spots)
            {
                float own = Any(), size = apart * large * (tiers ? 1 : 0.88f + 0.24f * Any()) * (spot.eye ? 1.1f : 1);
                var where = new Vector4(0, 0, 0, own);
                Vector3 at = spot.at - spot.normal * (shards ? 0.05f * apart : tiers ? 0.22f * size : 0.22f * apart);
                (where.x, where.y, where.z) = (at.x, at.y, at.z);
                if (!shards)
                {
                    for (int v = 0; v < little.Count; v += 3) Triangle(little[v] * size, little[v + 1] * size, little[v + 2] * size, spot.eye ? 2 : 0, where, spot.normal);
                    // where the small heads are few enough to be seen one by one, each has its eyes
                    if (tiers)
                        foreach (float side in new[] { -0.27f, 0.27f })
                            Triangle(new Vector3(side, 0.14f, 0.16f) * size, new Vector3(side, 0.03f, 0.30f) * size, new Vector3(side, 0.15f, 0.38f) * size, 3, where, spot.normal);
                    continue;
                }

                // a shard: a low three-sided splinter that lies on the skin, turned as it likes
                Vector3 n = spot.normal, x = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, z = Vector3.Cross(n, x);
                float turn = 6.2832f * Any();
                Vector3 At(float a, float r) => (x * Mathf.Cos(a) + z * Mathf.Sin(a)) * r * size;
                Vector3 p0 = At(turn, 0.62f), p1 = At(turn + 2.0f, 0.55f), p2 = At(turn + 4.1f, 0.50f + 0.2f * Any()), top = n * 0.20f * size;
                float kind = spot.eye ? 2 : 0;
                Triangle(p0, p1, top, kind, where, n);
                Triangle(p1, p2, top, kind, where, n);
                Triangle(p2, p0, top, kind, where, n);
            }

            var mesh = new Mesh { name = "Graph crowd", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(pos);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, place);
            mesh.SetUVs(2, big);
            var all = new int[pos.Count];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            mesh.SetIndices(all, MeshTopology.Triangles, 0, false);
            float reach = s.Top - s.Foot;
            mesh.bounds = new Bounds(middle, new Vector3(3 * reach, 2 * reach, 3 * reach));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
