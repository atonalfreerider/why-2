using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The plates and the limbs of one crown by themselves, so that they can be drawn once more over the darkened tree: the same shaders
    /// at the same place, only later.
    /// </summary>
    sealed class ChainMoatCrown
    {
        readonly MeshRenderer[] drawn;
        readonly Mesh leaves, wood;
        ChainPad pad;

        /// <summary>How many plates it has.</summary>
        public int Count { get; private set; }

        /// <param name="add">Makes a mesh a part of the layer.</param>
        /// <param name="queue">Three numbers from here on: wood, then the plates two further.</param>
        public ChainMoatCrown(System.Func<string, Mesh, Material, MeshRenderer> add, int queue)
        {
            leaves = new Mesh { name = "Leaves of one", indexFormat = IndexFormat.UInt32 };
            wood = new Mesh { name = "Wood of one", indexFormat = IndexFormat.UInt32 };
            Material parts = new Material(Shader.Find("Why/ChWood")) { name = "Wood of one", renderQueue = queue };
            parts.EnableKeyword("CH_PARTS");
            if (SystemInfo.deviceType == DeviceType.Handheld) parts.EnableKeyword("CH_LITE");
            drawn = new[]
            {
                add("MoatWood", wood, parts), add("MoatLeaves", leaves, new Material(Shader.Find("Why/ChLeaf")) { name = "Plates of one", renderQueue = queue + 2 })
            };
            Show(false);
        }

        public void Show(bool on)
        {
            foreach (MeshRenderer r in drawn) r.enabled = on;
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
            int few = ChainLeavesLayer.Few, n = Count = pad == null ? 0 : Mathf.Min(pad.At.Length, Mathf.CeilToInt((float)ChainTreeLaw.Leaves(node) / few));
            ChainLeavesLayer.Corner[] corners = new ChainLeavesLayer.Corner[3 * n];
            int[] index = new int[3 * n];
            System.Random chance = new System.Random(800 + node.Index);
            for (int j = 0; j < n; j++)
            {
                ChainLeavesLayer.Corner c = new ChainLeavesLayer.Corner { Cell = pad.Cell[j], Before = j, Chance = (float)chance.NextDouble() };
                for (int k = 0; k < 3; k++)
                {
                    c.Of = 4 * node.Index + k;
                    corners[3 * j + k] = c;
                    index[3 * j + k] = 3 * j + k;
                }
            }

            leaves.Clear();
            leaves.SetVertexBufferParams(corners.Length, ChainLeavesLayer.CornerIs);
            leaves.SetVertexBufferData(corners, 0, 0, corners.Length);
            leaves.SetIndices(index, MeshTopology.Triangles, 0, false);
            leaves.bounds = ChainGpu.Stage;
            Twigs(node.Index);
        }

        /// <summary>The limbs under the shell, as ChainWoodLayer makes them; of a thing in the ground too, whose root would run before its moat.</summary>
        void Twigs(int i)
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector4> of = new List<Vector4>(), more = new List<Vector4>(), on = new List<Vector4>();
            List<int> index = new List<int>();
            const int rings = 9, sides = 7;
            for (int j = 0; pad != null && j < pad.Limbs.Length; j++)
            {
                ChainPad.Limb limb = pad.Limbs[j];
                int first = at.Count;
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s <= sides; s++)
                    {
                        at.Add(limb.To);
                        of.Add(new Vector4(i, 1, r / (rings - 1f), s / (float)sides));
                        more.Add(new Vector4(j, pad.Limbs.Length, limb.Share, j));
                        on.Add(limb.On);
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
            wood.SetUVs(3, on);
            wood.SetIndices(index, MeshTopology.Triangles, 0, false);
            wood.bounds = ChainGpu.Stage;
        }
    }
}
