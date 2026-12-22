using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The leaves, the stalks and the twigs of one thing by themselves, so that they can be drawn once more over the darkened tree: the
    /// same shaders at the same place, only later.
    /// </summary>
    sealed class ChainMoatCrown
    {
        /// <summary>A corner of a leaf, as Why/ChLeaf reads it (ChainLeavesLayer).</summary>
        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public ushort X, Y, Z, W;
            public sbyte OutX, OutY, OutZ, Sky;
            public float Of, Before;
            public ushort High, Near, Chance, Lamp;
        }

        static readonly VertexAttributeDescriptor[] CornerIs =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 4)
        };

        readonly MeshRenderer[] drawn;
        readonly Mesh leaves, wood;
        ChainPad pad;

        /// <summary>How many leaves it has, and where each is: as parts of its breadth, its height and its breadth again.</summary>
        public int Count { get; private set; }

        public Vector3 Leaf(int j) => pad.At[j];

        /// <summary>
        /// About how far they reach to the left (x) and to the right (y) in each of so many layers from the lowest to the highest place where
        /// one is seen (<see cref="Over"/>), as parts of its breadth. In a layer without leaves the left is right of the right.
        /// </summary>
        public readonly Vector2[] Sides = new Vector2[20];

        /// <summary>So far over and under its middle leaves are seen, as a part of its height: the near ones hang lower, for one looks down at them.</summary>
        public float Over { get; private set; } = 1;

        /// <param name="add">Makes a mesh a part of the layer.</param>
        /// <param name="queue">Three numbers from here on: wood, stalks, leaves.</param>
        public ChainMoatCrown(System.Func<string, Mesh, Material, MeshRenderer> add, int queue)
        {
            leaves = new Mesh { name = "Leaves of one", indexFormat = IndexFormat.UInt32 };
            wood = new Mesh { name = "Wood of one", indexFormat = IndexFormat.UInt32 };
            Material parts = new Material(Shader.Find("Why/ChWood")) { name = "Wood of one", renderQueue = queue };
            parts.EnableKeyword("CH_PARTS");
            if (SystemInfo.deviceType == DeviceType.Handheld) parts.EnableKeyword("CH_LITE");
            drawn = new[]
            {
                add("MoatWood", wood, parts), add("MoatStalks", leaves, new Material(Shader.Find("Why/ChStalk")) { name = "Stalks of one", renderQueue = queue + 1 }),
                add("MoatLeaves", leaves, new Material(Shader.Find("Why/ChLeaf")) { name = "Leaves of one", renderQueue = queue + 2 })
            };
            Show(false);
        }

        public void Show(bool on)
        {
            foreach (MeshRenderer r in drawn) r.enabled = on;
        }

        /// <summary>All of it is drawn so much smaller, round a place that stays.</summary>
        public void Place(Vector3 round, float size)
        {
            foreach (MeshRenderer r in drawn)
            {
                r.transform.localPosition = (1 - size) * round;
                r.transform.localScale = new Vector3(size, size, size);
            }
        }

        public void Clear()
        {
            Object.Destroy(leaves);
            Object.Destroy(wood);
        }

        /// <summary>Another one's.</summary>
        public void Of(ChainNet net, ChainNet.Node node)
        {
            pad = ChainLeavesLayer.PadOf(net, node.Index);
            int few = ChainLeavesLayer.Few, n = Count = pad == null ? 0 : Mathf.Min((pad.At.Length + few - 1) / few, Mathf.CeilToInt((float)ChainTreeLaw.Leaves(node) / few));
            ChainForm.Body body = ChainForm.Now.Of(node);
            float leans = 0.15f * body.Broad / Mathf.Max(1e-4f, body.Tall);
            Over = 1 + leans;
            Corner[] corners = new Corner[3 * n];
            int[] index = new int[3 * n];
            System.Random chance = new System.Random(800 + node.Index);
            for (int l = 0; l < Sides.Length; l++) Sides[l] = new Vector2(1, -1);
            for (int j = 0; j < n; j++)
            {
                // what is nearer is seen lower and further out
                ref Vector2 side = ref Sides[Mathf.Clamp((int)(0.5f * ((pad.At[j].y + leans * pad.At[j].z) / Over + 1) * Sides.Length), 0, Sides.Length - 1)];
                float x = pad.At[j].x / (1 + 0.15f * pad.At[j].z);
                side = new Vector2(Mathf.Min(side.x, x), Mathf.Max(side.y, x));
                Vector2 light = pad.Light(pad.At[j], pad.Out[j], pad.On[j]);
                Corner c = new Corner
                {
                    X = Mathf.FloatToHalf(pad.At[j].x), Y = Mathf.FloatToHalf(pad.At[j].y), Z = Mathf.FloatToHalf(pad.At[j].z), W = Mathf.FloatToHalf((pad.At[j] - pad.Lobe[pad.On[j]]).magnitude),
                    OutX = Signed(pad.Out[j].x), OutY = Signed(pad.Out[j].y), OutZ = Signed(pad.Out[j].z), Sky = Signed(light.x),
                    Before = j, High = Part(pad.High[j]), Near = Part(pad.Near[j]), Chance = Part((float)chance.NextDouble()), Lamp = Part(light.y)
                };
                for (int k = 0; k < 3; k++)
                {
                    c.Of = 4 * node.Index + k;
                    corners[3 * j + k] = c;
                    index[3 * j + k] = 3 * j + k;
                }
            }

            leaves.Clear();
            leaves.SetVertexBufferParams(corners.Length, CornerIs);
            leaves.SetVertexBufferData(corners, 0, 0, corners.Length);
            leaves.SetIndices(index, MeshTopology.Triangles, 0, false);
            leaves.bounds = ChainGpu.Stage;
            Twigs(node.Index);
        }

        /// <summary>A twig for each lobe, as ChainWoodLayer makes them; of a thing in the ground too, whose root would run before its cup.</summary>
        void Twigs(int i)
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector4> of = new List<Vector4>(), more = new List<Vector4>();
            List<int> index = new List<int>();
            const int rings = 14, sides = 9;
            for (int j = 0; pad != null && j < pad.Lobe.Length; j++)
            {
                int first = at.Count;
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s <= sides; s++)
                    {
                        at.Add(pad.Lobe[j]);
                        of.Add(new Vector4(i, 1, r / (rings - 1f), s / (float)sides));
                        more.Add(new Vector4(j, pad.Lobe.Length, pad.Share[j], j));
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = first + r * (sides + 1) + s, b = a + sides + 1;
                        index.Add(a);
                        index.Add(b);
                        index.Add(a + 1);
                        index.Add(a + 1);
                        index.Add(b);
                        index.Add(b + 1);
                    }
                }
            }

            wood.Clear();
            wood.SetVertices(at);
            wood.SetUVs(0, of);
            wood.SetUVs(1, more);
            wood.SetIndices(index, MeshTopology.Triangles, 0, false);
            wood.bounds = ChainGpu.Stage;
        }

        static sbyte Signed(float v) => (sbyte)Mathf.RoundToInt(127 * Mathf.Clamp(v, -1, 1));

        static ushort Part(float v) => (ushort)Mathf.RoundToInt(65535 * Mathf.Clamp01(v));
    }
}
