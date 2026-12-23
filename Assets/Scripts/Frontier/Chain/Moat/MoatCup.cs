using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Why.Frontier
{
    /// <summary>
    /// One cup of scales for a near view, wherever one is needed: say what shape it has, how bright it is, and <see cref="Draw"/> it.
    /// In the space of its parent, y up; the lamp of the tree shines on it. Main thread.
    /// </summary>
    public sealed class MoatCup : IDisposable
    {
        /// <summary>The most rows a cup can have here, one that is being laid included, and the most scales round it (WhyMoat.hlsl, MoRound).</summary>
        public const int MostRows = 28;

        const int Round = 34;

        static readonly int FootId = Shader.PropertyToID("_MoFoot"), UpId = Shader.PropertyToID("_MoUp"), SizeId = Shader.PropertyToID("_MoSize"),
            MoreId = Shader.PropertyToID("_MoMore"), LookId = Shader.PropertyToID("_MoLook"), CountId = Shader.PropertyToID("_MoCount");

        static Mesh scales;
        static int users;

        readonly GameObject body;
        readonly MeshRenderer drawn;
        readonly Material material;

        /// <summary>Where it stands and what it is like. Its rows can be drawn in part: a cup that opens has more of them from moment to moment.</summary>
        public MoatForm Form;

        /// <summary>How bright the wood is and how bright the rim: 1 is as on the whole tree when it is asked for, 2 near by; and how grey it is.</summary>
        public float Light = 2, Rim = 0.85f, Grey;

        /// <summary>How much of a new row is laid on it, 0 to 1; how loose its rim sits, 0 to 1; the row a light runs over (far off: none).</summary>
        public float Laid, Loose, Count = -100;

        /// <summary>How bright the lip of every row is, not of the rim alone: where a cup is small and its rows are to be counted. 0 on the Tree.</summary>
        public float Lips;

        /// <summary>Whose it is: some fibres have the colours of what that works on. -1: nobody's.</summary>
        public int Node = -1;

        /// <param name="queue">When it is drawn: 2457 among the parts of the tree.</param>
        public MoatCup(Transform parent, string name, int queue = 2457)
        {
            users++;
            if (!scales) scales = Scales();
            material = new Material(Shader.Find("Why/ChMoatScale")) { name = name, renderQueue = queue };
            body = new GameObject(name);
            body.transform.SetParent(parent, false);
            body.AddComponent<MeshFilter>().sharedMesh = scales;
            drawn = body.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            drawn.enabled = false;
        }

        public bool Shown
        {
            get => drawn.enabled;
            set => drawn.enabled = value;
        }

        /// <summary>Hands over what has been set; call it whenever something changed.</summary>
        public void Draw()
        {
            Vector4 foot = Form.Foot, up = Form.Up;
            foot.w = Form.Row;
            up.w = Mathf.Min(Form.Rows, MostRows - 1);
            material.SetVector(FootId, foot);
            material.SetVector(UpId, up);
            material.SetVector(SizeId, new Vector4(Form.Wide, Form.Neck, Form.Kinds, Form.Worn));
            material.SetVector(MoreId, new Vector4(Form.Side, Form.Seed, Light, Rim));
            material.SetVector(LookId, new Vector4(Node, Grey, Laid, Loose));
            material.SetVector(CountId, new Vector4(Count, Time.time % 600, Lips));
        }

        /// <summary>The cup of a moat with the middle of its rim there: how broad it is at the rim and at the foot (half of it), how high a row is, how many rows there are of it now, how bright it is.</summary>
        public void Draw(Vector3 rim, float wide, float neck, float row, ChainField.Moat moat, float rows, float light)
        {
            Form = MoatForm.Of(moat, rim - Vector3.up * (rows * row), row, wide);
            Form.Neck = neck;
            Form.Rows = rows;
            Light = light;
            Draw();
        }

        public void Dispose()
        {
            if (body) Object.Destroy(body);
            if (material) Object.Destroy(material);
            if (--users > 0 || !scales) return;
            Object.Destroy(scales);
            scales = null;
        }

        /// <summary>A small bent sheet for every scale there may be: which row, which scale, where on it.</summary>
        static Mesh Scales()
        {
            int across = SystemInfo.deviceType == DeviceType.Handheld ? 2 : 4, along = SystemInfo.deviceType == DeviceType.Handheld ? 2 : 4;
            List<Vector4> at = new List<Vector4>();
            List<int> index = new List<int>();
            for (int j = 0; j < MostRows; j++)
            {
                for (int s = 0; s < Round; s++)
                {
                    int first = at.Count;
                    for (int v = 0; v <= along; v++)
                    {
                        for (int u = 0; u <= across; u++) at.Add(new Vector4(j, s, 2f * u / across - 1, v / (float)along));
                    }

                    for (int v = 0; v < along; v++)
                    {
                        for (int u = 0; u < across; u++)
                        {
                            int a = first + v * (across + 1) + u, b = a + across + 1;
                            index.Add(a);
                            index.Add(b);
                            index.Add(a + 1);
                            index.Add(a + 1);
                            index.Add(b);
                            index.Add(b + 1);
                        }
                    }
                }
            }

            Mesh mesh = new Mesh { name = "Scales of a cup", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(at.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4));
            mesh.SetVertexBufferData(at, 0, 0, at.Count);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(400, 400, 400));
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
