using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// A plain stand-in for the mind, the cut stone in the head that the river runs through: eighty shards that light one after the other as
    /// the strands pass. It goes when PersonMind (order S3) is there; what the river asks of it is <see cref="Light"/>.
    /// </summary>
    public sealed class PersonMindStandIn
    {
        const int Shards = 80;
        public const float Radius = 0.092f;

        /// <summary>Degrees a second it turns.</summary>
        const float Turns = 7;

        static Mesh mesh;
        static Vector3[] middle;
        static Shader shader;

        readonly GameObject go;
        readonly Material material;
        readonly Vector4[] want = new Vector4[Shards], shown = new Vector4[Shards];
        static readonly int ShardId = Shader.PropertyToID("_PnShard"), OnId = Shader.PropertyToID("_On");
        float turned, there = -1;

        public PersonMindStandIn(Transform under)
        {
            if (mesh == null) Build();
            if (shader == null) shader = Shader.Find("Why/PnMindStandIn");
            go = new GameObject("Mind");
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            material = new Material(shader) { name = "Mind" };
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
        }

        /// <summary>Lights the shard that lies this way from the middle, seen from the person (x to their right, z ahead), in a colour.</summary>
        public void Light(Vector3 way, Color tier, float much)
        {
            Vector3 d = Quaternion.Euler(0, -turned, 0) * way.normalized;
            int best = 0;
            float most = -2;
            for (int i = 0; i < Shards; i++)
            {
                float dot = Vector3.Dot(d, middle[i]);
                if (dot <= most) continue;
                most = dot;
                best = i;
            }

            want[best] = new Vector4(tier.r * much, tier.g * much, tier.b * much, 0);
        }

        /// <summary>One frame. on: how much of it is there.</summary>
        public void Tick(float on, float dt)
        {
            turned = Mathf.Repeat(turned + Turns * dt, 360);
            go.transform.localRotation = Quaternion.Euler(0, turned, 0);
            float rise = 1 - Mathf.Exp(-dt / 0.12f), fall = Mathf.Exp(-dt / 0.55f);
            for (int i = 0; i < Shards; i++)
            {
                shown[i] = Vector4.Lerp(shown[i], want[i], rise);
                want[i] *= fall;
            }

            material.SetVectorArray(ShardId, shown);
            if (there != on) material.SetFloat(OnId, there = on);
        }

        /// <summary>A stone of eighty faces: twenty, each cut in four. Every corner knows its face and where in it it lies.</summary>
        static void Build()
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            Vector3[] p = { new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            Vector3[] v = new Vector3[Shards * 3];
            Vector4[] more = new Vector4[Shards * 3];
            int[] tri = new int[Shards * 3];
            middle = new Vector3[Shards];
            int face = 0;
            for (int i = 0; i < f.Length; i += 3)
            {
                Vector3 a = p[f[i]].normalized, b = p[f[i + 1]].normalized, c = p[f[i + 2]].normalized, ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                Vector3[][] four = { new[] { a, ab, ca }, new[] { ab, b, bc }, new[] { ca, bc, c }, new[] { ab, bc, ca } };
                foreach (Vector3[] q in four)
                {
                    middle[face] = (q[0] + q[1] + q[2]).normalized;
                    for (int k = 0; k < 3; k++)
                    {
                        // a little uneven, so that it is cut and not turned
                        v[3 * face + k] = q[k] * Radius * (0.90f + 0.20f * PersonLaw.Chance(Mathf.RoundToInt(q[k].x * 97) * 31 + Mathf.RoundToInt(q[k].y * 89), Mathf.RoundToInt(q[k].z * 83)));
                        more[3 * face + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, face);
                        tri[3 * face + k] = 3 * face + k;
                    }

                    face++;
                }
            }

            mesh = new Mesh { name = "PersonMind" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, more);
            mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one);
            mesh.UploadMeshData(true);
        }
    }
}
