using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The mind in somebody's head: a cut stone of eighty shards, seen through the dark glass of the skull, turning slowly (PnMind.shader). By
    /// itself one shard after another lights blue in it. What the river lights, passing through, is written with <see cref="Light"/>. What stays
    /// makes it shine: a light round its middle whose area is the money, gold in its own middle where there is more than pay brings.
    /// </summary>
    public sealed class PersonMind
    {
        public const int Shards = 80;

        /// <summary>Radius of the stone in a grown head, metres.</summary>
        public const float Radius = 0.080f;

        static Mesh mesh;
        static Material stone, halo;

        /// <summary>The middle of every shard, parts of the radius, before the stone is turned.</summary>
        static Vector3[] middles;

        static readonly int ShardsId = Shader.PropertyToID("_Shards"), ShineId = Shader.PropertyToID("_Shine");

        readonly Transform stands;
        readonly GameObject go;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>For each shard the colour of what passed through it and how brightly it is lit, as it is and as it was last asked for.</summary>
        readonly Vector4[] lit = new Vector4[Shards], asked = new Vector4[Shards];

        Vector4 shine;
        Vector3 at = new Vector3(float.NaN, 0, 0);
        float large, turned;
        bool glows, told;

        internal PersonMind(Transform figure)
        {
            stands = figure;
            go = new GameObject("Mind");
            go.transform.SetParent(figure, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { stone, halo };
            PersonBodies.Plain(renderer);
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

        internal void Write(Vector3 head, float small, float size, float pool, float gold, float much, float light, float seed)
        {
            Transform t = go.transform;
            float radius = Radius * small;
            if (at != head || large != radius)
            {
                at = head;
                large = radius;
                t.localPosition = head;
                t.localScale = new Vector3(radius, radius, radius);
            }

            // never quite still: one turn in forty seconds, on an axis that leans
            float turn = FlowClock.Wrapped * (102f / 4096) * 360 + 137 * seed;
            if (turn != turned)
            {
                turned = turn;
                t.localRotation = Quaternion.Euler(14, turn, 9);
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

        /// <summary>The one stone everybody has: a ball of twenty sides, each split in four, every shard a wedge of its own that stops short of the next.</summary>
        internal static void Make()
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            Vector3[] p =
            {
                new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1)
            };
            int[] sides =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            // shard, corner of its facet, whether it is one of the side walls of the wedge
            int count = Shards * 7 * 3 + 36;
            Vector3[] v = new Vector3[count];
            Vector4[] about = new Vector4[count];
            int[] outer = new int[Shards * 7 * 3];
            middles = new Vector3[Shards];
            int n = 0;
            // cut by hand, not turned: every corner stands out as far as it likes, the same for all shards that meet there, and the whole is taller than broad
            Vector3 Cut(Vector3 u)
            {
                int which = Mathf.RoundToInt(u.x * 37) + 101 * Mathf.RoundToInt(u.y * 37) + 10007 * Mathf.RoundToInt(u.z * 37);
                float out_ = 0.76f + 0.40f * PersonLaw.Chance(which, 61);
                Vector3 aside = new Vector3(PersonLaw.Chance(which, 62) - 0.5f, PersonLaw.Chance(which, 63) - 0.5f, PersonLaw.Chance(which, 64) - 0.5f);
                return Vector3.Scale((u + aside * 0.34f).normalized, new Vector3(0.86f, 1.10f, 0.92f)) * out_;
            }

            for (int f = 0; f < 20; f++)
            {
                Vector3 a = p[sides[3 * f]].normalized, b = p[sides[3 * f + 1]].normalized, c = p[sides[3 * f + 2]].normalized, ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                for (int q = 0; q < 4; q++)
                {
                    int shard = 4 * f + q;
                    Vector3 x = q == 0 ? a : q == 1 ? ab : q == 2 ? ca : ab, y = q == 0 ? ab : q == 1 ? b : q == 2 ? bc : bc, z = q == 0 ? ca : q == 1 ? bc : q == 2 ? c : ca;
                    Vector3[] face = { Cut(x), Cut(y), Cut(z) }, low = new Vector3[3];
                    Vector3 middle = (face[0] + face[1] + face[2]) / 3;
                    for (int k = 0; k < 3; k++)
                    {
                        face[k] = Vector3.Lerp(face[k], middle, 0.09f);
                        low[k] = face[k] * 0.52f;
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
                }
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
        }
    }
}
