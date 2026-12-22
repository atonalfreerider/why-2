using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The mind in somebody's head: a cut stone of twenty-eight shards, long and pointed to where they look, seen through the dark glass of the skull, turning slowly
    /// about its own length (PnMind.shader). By
    /// itself one shard after another lights blue in it. What the river lights, passing through, is written with <see cref="Light"/>. What stays
    /// makes it shine: a light round its middle whose area is the money, gold in its own middle where there is more than pay brings. Of the one
    /// who is looked at, light falls ahead of the brow, so that from behind one sees which way the head looks.
    /// </summary>
    public sealed class PersonMind
    {
        public const int Shards = 28;

        /// <summary>Radius of the stone in a grown head, metres.</summary>
        public const float Radius = 0.080f;

        static Mesh mesh, beam;
        static Material stone, halo, ahead;

        /// <summary>The middle of every shard, parts of the radius, before the stone is turned.</summary>
        static Vector3[] middles;

        static readonly int ShardsId = Shader.PropertyToID("_Shards"), ShineId = Shader.PropertyToID("_Shine"), LooksId = Shader.PropertyToID("_Looks");

        readonly Transform stands;
        readonly GameObject go;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>For each shard the colour of what passed through it and how brightly it is lit, as it is and as it was last asked for.</summary>
        readonly Vector4[] lit = new Vector4[Shards], asked = new Vector4[Shards];

        Vector4 shine;
        Vector3 at = new Vector3(float.NaN, 0, 0);
        float large, turned;
        Quaternion faced;
        bool glows, told;

        /// <summary>How much light falls ahead of the brow, 0 to 1.</summary>
        public float Looks;

        readonly Transform falls;
        readonly MeshRenderer fallen;
        readonly MaterialPropertyBlock beamBlock = new MaterialPropertyBlock();
        float shown = -1;

        internal PersonMind(Transform figure)
        {
            stands = figure;
            go = new GameObject("Mind");
            go.transform.SetParent(figure, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { stone, halo };
            PersonBodies.Plain(renderer);
            // it looks where they look and does not turn with the stone
            GameObject light = new GameObject("Looks");
            light.transform.SetParent(figure, false);
            light.AddComponent<MeshFilter>().sharedMesh = beam;
            fallen = light.AddComponent<MeshRenderer>();
            fallen.sharedMaterial = ahead;
            PersonBodies.Plain(fallen);
            fallen.enabled = false;
            falls = light.transform;
        }

        /// <summary>One shard takes the colour of what runs through it, as brightly as <paramref name="much"/> (0 to 1); it fades by itself.</summary>
        public void Light(int shard, Color tier, float much)
        {
            if (shard < 0 || shard >= Shards || much <= asked[shard].w) return;
            asked[shard] = new Vector4(tier.r, tier.g, tier.b, Mathf.Min(1, much));
            glows = true;
        }

        /// <summary>The same for the shard that lies this way from the middle, in the directions of the stage: whatever the turn, light comes in where the strand does.</summary>
        public void Light(Vector3 way, Color tier, float much)
        {
            Vector3 d = go.transform.InverseTransformDirection(PersonRoot.Stage.TransformDirection(way)).normalized;
            int best = -1;
            float most = -2;
            for (int i = 0; i < Shards; i++)
            {
                float dot = Vector3.Dot(d, middles[i].normalized);
                if (dot <= most) continue;
                most = dot;
                best = i;
            }

            Light(best, tier, much);
        }

        /// <summary>The radius of the light of what stays, metres: its area is the money (<see cref="PersonLaw.Pool"/>).</summary>
        public float Shine { get; private set; }

        /// <summary>The middle of a shard as it is turned now, metres of the stage.</summary>
        public Vector3 Shard(int i) => PersonRoot.Stage.InverseTransformPoint(go.transform.TransformPoint(middles[i]));

        /// <summary>The middle of the stone, metres of the stage.</summary>
        public Vector3 Middle => PersonRoot.Stage.InverseTransformPoint(go.transform.position);

        internal void Write(Vector3 head, Quaternion looks, float small, float size, float pool, float gold, float much, float light, float seed)
        {
            Transform t = go.transform;
            float radius = Radius * small;
            if (at != head || large != radius)
            {
                at = head;
                large = radius;
                t.localPosition = head;
                t.localScale = new Vector3(radius, radius, radius);
                falls.localPosition = head;
                falls.localScale = t.localScale;
            }

            float falling = Looks * light;
            if (falling != shown)
            {
                shown = falling;
                fallen.enabled = falling > 0.01f;
                beamBlock.SetFloat(LooksId, falling);
                fallen.SetPropertyBlock(beamBlock);
            }

            // never quite still: one turn in forty seconds about its own length, so that the point stays where they look
            float turn = FlowClock.Wrapped * (102f / 4096) * 360 + 137 * seed;
            if (turn != turned || looks != faced)
            {
                turned = turn;
                faced = looks;
                t.localRotation = looks * Quaternion.Euler(0, 0, turn);
                falls.localRotation = looks;
            }

            float dt = GraphTime.Delta;
            bool news = !told;
            if (glows)
            {
                glows = false;
                for (int i = 0; i < Shards; i++)
                {
                    Vector4 want = asked[i], now = lit[i];
                    if (want.w <= 0 && now.w <= 0) continue;
                    // a facet changes its tone over a third of a second or slower
                    float w = Mathf.MoveTowards(now.w, want.w, dt / 0.35f);
                    lit[i] = new Vector4(want.x, want.y, want.z, w);
                    asked[i].w = Mathf.Max(0, want.w - dt / 0.9f);
                    glows = true;
                    news = true;
                }
            }

            Shine = much > 0.002f ? pool : 0;
            Vector4 s = new Vector4(Shine / (radius * size), gold / (radius * size), much, light);
            if (s != shine)
            {
                shine = s;
                news = true;
            }

            if (!news) return;
            told = true;
            block.SetVectorArray(ShardsId, lit);
            block.SetVector(ShineId, shine);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>
        /// The one stone everybody has: long, and pointed to where they look (+z), of twenty-eight large shards, each a wedge of its own that
        /// stops short of the next: seven round the blunt end behind, fourteen round its middle, seven that meet in the point ahead.
        /// </summary>
        internal static void Make()
        {
            const int Round = 7;
            // shard, corner of its facet, whether it is one of the side walls of the wedge
            int count = Shards * 7 * 3 + 36;
            Vector3[] v = new Vector3[count];
            Vector4[] about = new Vector4[count];
            int[] outer = new int[Shards * 7 * 3];
            middles = new Vector3[Shards];
            int n = 0;
            // cut by hand, not turned: every corner stands out as far as it likes, the same for all shards that meet there
            Vector3 Cut(float along, float around, float broad, float high, int which)
            {
                float a = 2 * Mathf.PI * around / Round, rough = 0.90f + 0.20f * PersonLaw.Chance(which, 61);
                return new Vector3(broad * rough * Mathf.Sin(a), high * rough * Mathf.Cos(a), along + 0.16f * (PersonLaw.Chance(which, 62) - 0.5f));
            }

            Vector3 behind = new Vector3(0, -0.03f, -1.22f), point = new Vector3(0, 0.10f, 1.40f);
            Vector3[] back = new Vector3[Round], front = new Vector3[Round];
            for (int i = 0; i < Round; i++)
            {
                back[i] = Cut(-0.72f, i, 0.52f, 0.58f, i);
                front[i] = Cut(-0.08f, i + 0.5f, 0.64f, 0.72f, Round + i);
            }

            int shard = 0;
            void Wedge(Vector3 x, Vector3 y, Vector3 z)
            {
                Vector3[] face = { x, y, z }, low = new Vector3[3];
                Vector3 middle = (x + y + z) / 3;
                for (int k = 0; k < 3; k++)
                {
                    face[k] = Vector3.Lerp(face[k], middle, 0.07f);
                    low[k] = face[k] * 0.55f;
                }

                middles[shard] = (face[0] + face[1] + face[2]) / 3;
                void Facet(Vector3 i, Vector3 j, Vector3 k, int wall)
                {
                    v[n] = i;
                    v[n + 1] = j;
                    v[n + 2] = k;
                    for (int m = 0; m < 3; m++) about[n + m] = new Vector4(shard, m, wall, 0);
                    for (int m = 0; m < 3; m++) outer[n + m] = n + m;
                    n += 3;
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

            // behind the stone, facing the eye: the light that reaches further than the stone when much stays, twelve wedges
            int[] ring = new int[36];
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI / 6 * i, b = Mathf.PI / 6 * (i + 1);
                v[n] = Vector3.zero;
                v[n + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[n + 2] = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                for (int m = 0; m < 3; m++) about[n + m] = new Vector4(i, m, 2, 0);
                for (int m = 0; m < 3; m++) ring[3 * i + m] = n + m;
                n += 3;
            }

            mesh = new Mesh { name = "PersonMind", subMeshCount = 2 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, about);
            mesh.SetTriangles(outer, 0, false);
            mesh.SetTriangles(ring, 1, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(8, 8, 8));
            mesh.UploadMeshData(true);

            Shader shader = Shader.Find("Why/PnMind");
            stone = new Material(shader) { name = "PersonStone", renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + 15 };
            stone.SetFloat("_Dst", 0);
            stone.SetFloat("_Depth", 1);
            stone.SetFloat("_Halo", 0);
            halo = new Material(shader) { name = "PersonHalo", renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 19 };
            halo.SetFloat("_Dst", 1);
            halo.SetFloat("_Depth", 0);
            halo.SetFloat("_Halo", 1);
            ahead = new Material(shader) { name = "PersonLooks", renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + 18 };
            ahead.SetFloat("_Dst", 1);
            ahead.SetFloat("_Depth", 0);
            ahead.SetFloat("_Halo", 2);
            Falls();
        }

        /// <summary>
        /// The light ahead of a brow: three rows of cut slivers, a little downward, apart from each other and further apart the further off,
        /// like everything that has not happened yet. A vertex: a place on its row (parts of the stone's radius), the row's way, and across.
        /// </summary>
        static void Falls()
        {
            List<Vector3> v = new List<Vector3>(), way = new List<Vector3>();
            List<Vector4> about = new List<Vector4>();
            List<int> tri = new List<int>();
            Vector3 brow = new Vector3(0, 0.34f, 1.15f);
            float[] begins = { 0.15f, 1.45f, 2.90f, 4.55f }, long_ = { 1.15f, 1.20f, 1.25f, 1.20f };
            int sliver = 0;
            for (int row = -1; row <= 1; row++)
            {
                Vector3 to = new Vector3(row * 0.13f, -0.27f, 1).normalized;
                for (int i = 0; i < (row == 0 ? 4 : 3); i++, sliver++)
                {
                    float from = begins[i] + (row == 0 ? 0 : 0.45f), till = from + long_[i] * (row == 0 ? 1 : 0.8f), broad = (0.11f + 0.075f * i) * (row == 0 ? 1 : 0.65f);
                    float mid = Mathf.Lerp(from, till, 0.34f);
                    int n = v.Count;
                    void Point(float s, float across)
                    {
                        v.Add(brow + to * s);
                        way.Add(to);
                        about.Add(new Vector4(sliver, across * broad, s / 6f, Mathf.Sign(across) * (across == 0 ? 0 : 1)));
                    }

                    Point(from, 0);
                    Point(mid, -1);
                    Point(till, 0);
                    Point(mid, 1);
                    tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
            }

            beam = new Mesh { name = "PersonLooks" };
            beam.SetVertices(v);
            beam.SetUVs(0, about);
            beam.SetUVs(1, way);
            beam.SetTriangles(tri, 0, false);
            beam.bounds = new Bounds(Vector3.zero, new Vector3(16, 16, 16));
            beam.UploadMeshData(true);
        }
    }
}
