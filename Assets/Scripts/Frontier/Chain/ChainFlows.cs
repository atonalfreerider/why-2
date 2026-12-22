using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Packets that run along the ways: money down in one colour, goods up in the maker's. Built once from how much each link
    /// carries; the shader (Why/ChFlow) finds their place, so they follow the form, a pick and a shock by themselves.
    /// </summary>
    public sealed class ChainFlows
    {
        readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(),
            tint = new List<Vector4>();
        readonly List<int> index = new List<int>();
        uint seed = 11;

        float Chance()
        {
            seed = seed * 1664525u + 1013904223u;
            return (seed >> 8) * (1f / 16777216f);
        }

        /// <summary>
        /// Packets of one link. <paramref name="up"/>: goods, from who makes to who buys; else money, the other way.
        /// <paramref name="width"/> is the radius of the stream in chain units, <paramref name="px"/> the size of a grain in pixels
        /// plus <paramref name="size"/> chain units, <paramref name="seconds"/> how long the way takes.
        /// </summary>
        public void Stream(int link, bool up, int count, float width, float seconds, float px, float size, Color colour, float light)
        {
            float rate = FlowClock.SeamlessRate(1f / Mathf.Max(0.1f, seconds));
            for (int i = 0; i < count; i++)
            {
                // a round stream: evenly over its cross-section
                float r = width * Mathf.Sqrt(Chance()), turn = 6.2831853f * Chance();
                Vector4 at = new Vector4(link, (i + 0.9f * Chance()) / count, (up ? -1 : 1) * rate, px * (0.75f + 0.5f * Chance()));
                Vector4 lane = new Vector4(r * Mathf.Cos(turn), r * Mathf.Sin(turn), size * (0.7f + 0.6f * Chance()), 0);
                Vector4 c = new Vector4(colour.r, colour.g, colour.b, light * (0.7f + 0.6f * Chance()));
                int first = a.Count;
                for (int k = 0; k < 3; k++)
                {
                    a.Add(at);
                    b.Add(new Vector4(lane.x, lane.y, lane.z, k));
                    tint.Add(c);
                    index.Add(first + k);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            Vector3[] none = new Vector3[a.Count];
            m.SetVertices(none);
            m.SetUVs(0, a);
            m.SetUVs(1, b);
            m.SetUVs(2, tint);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        public static Material Material(string name, float boost = 1, int queue = 3260)
        {
            Material m = new Material(Shader.Find("Why/ChFlow")) { name = name, renderQueue = queue };
            m.SetFloat("_Boost", boost);
            return m;
        }
    }
}
