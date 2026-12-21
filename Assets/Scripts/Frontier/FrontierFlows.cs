using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>One end of a flow: a place of a tile (u, v at the 2025 size) on the ground or at a height in steps.</summary>
    public readonly struct FlowEnd
    {
        public const float OnGround = -99f;

        public readonly int Tile;
        public readonly float U, V, Steps;

        public FlowEnd(int tile, float u, float v, float steps)
        {
            Tile = tile;
            U = u;
            V = v;
            Steps = steps;
        }

        public static FlowEnd Ground(int tile, float u, float v) => new FlowEnd(tile, u, v, OnGround);

        /// <summary>At a height in steps (<see cref="FrontierLaw"/>), in the air or under water.</summary>
        public static FlowEnd At(int tile, float u, float v, float steps) => new FlowEnd(tile, u, v, steps);

        internal Vector4 Packed => new Vector4(Tile, U, V, Steps);
    }

    /// <summary>How a flow gets from one end to the other.</summary>
    public enum FlowRise
    {
        /// <summary>Straight through the air, lifted by its arc: between lands, between things that float.</summary>
        Straight,

        /// <summary>Along the ground like a river, then up to its goal: from people up to a company, an owner, a name.</summary>
        Up,

        /// <summary>Down to the ground, then along it: wages, dividends, attention coming down to people.</summary>
        Down,

        /// <summary>Along the ground all the way.</summary>
        Ground
    }

    /// <summary>
    /// Builds a mesh of flows: packets that travel on the flow clock and threads that show a path. Everything is placed on
    /// the GPU from its two ends (FrFlow.shader), so a mesh built once follows the lands through the years and zooms. Fill it
    /// on a worker thread, make the mesh on the main one.
    /// </summary>
    public sealed class FrontierFlows
    {
        readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(), t = new List<Vector4>(), q = new List<Vector4>(),
            c = new List<Vector4>(), color = new List<Vector4>();
        readonly List<int> index = new List<int>();
        uint seed = 7;

        public int Count => index.Count / 3;

        float Chance()
        {
            seed = seed * 1664525u + 1013904223u;
            return (seed >> 8) * (1f / 16777216f);
        }

        void Vertex(FlowEnd from, FlowEnd to, Vector4 time, Vector4 path, Vector4 corner, Vector4 tint)
        {
            a.Add(from.Packed);
            b.Add(to.Packed);
            t.Add(time);
            q.Add(path);
            c.Add(corner);
            color.Add(tint);
        }

        /// <summary>
        /// Packets from one end to the other.
        /// </summary>
        /// <param name="count">How many are on the way at once.</param>
        /// <param name="seconds">How long one takes.</param>
        /// <param name="sizePx">Size on the screen in pixels (a radius), plus <paramref name="sizeWorld"/> world units.</param>
        /// <param name="intensity">Brightness; above 1 it blooms.</param>
        /// <param name="arc">Lift in the middle, in steps.</param>
        /// <param name="bow">Sideways bend in the middle, in world units (positive: left of the way).</param>
        /// <param name="spread">Lanes spread this far sideways, in world units: a river has a width.</param>
        /// <param name="streak">Drawn as streaks along the way instead of dots.</param>
        public void Packets(FlowEnd from, FlowEnd to, Color tint, int count, float seconds, float sizePx, float intensity = 1,
            FlowRise rise = FlowRise.Straight, float arc = 0, float bow = 0, float spread = 0, float sizeWorld = 0, bool streak = false, float clearance = 0.03f)
        {
            float rate = FlowClock.SeamlessRate(1f / Mathf.Max(0.1f, seconds));
            for (int i = 0; i < count; i++)
            {
                Vector4 time = new Vector4((i + 0.8f * Chance()) / count, rate, sizePx * (0.8f + 0.4f * Chance()), sizeWorld);
                Vector4 path = new Vector4((int)rise, arc, bow + spread * (Chance() + Chance() - 1), clearance * (0.6f + 0.8f * Chance()));
                Vector4 light = new Vector4(tint.r, tint.g, tint.b, intensity * (0.75f + 0.5f * Chance()));
                int first = a.Count;
                float kind = streak ? 1 : 0;
                Vertex(from, to, time, path, new Vector4(-1, -1, kind, 0), light);
                Vertex(from, to, time, path, new Vector4(-1, 3, kind, 0), light);
                Vertex(from, to, time, path, new Vector4(3, -1, kind, 0), light);
                index.Add(first);
                index.Add(first + 1);
                index.Add(first + 2);
            }
        }

        /// <summary>A thin line along the same path; <paramref name="pulses"/> a second of light run along it (0: none).</summary>
        public void Thread(FlowEnd from, FlowEnd to, Color tint, float widthPx, float intensity = 1, FlowRise rise = FlowRise.Straight,
            float arc = 0, float bow = 0, int segments = 24, float pulses = 0, float clearance = 0.02f)
        {
            Vector4 path = new Vector4((int)rise, arc, bow, clearance);
            Vector4 light = new Vector4(tint.r, tint.g, tint.b, intensity);
            float rate = pulses > 0 ? FlowClock.SeamlessRate(pulses) : 0;
            int first = a.Count;
            for (int i = 0; i <= segments; i++)
            {
                Vector4 time = new Vector4((float)i / segments, 0, widthPx, 0);
                Vertex(from, to, time, path, new Vector4(-1, 0, 2, rate), light);
                Vertex(from, to, time, path, new Vector4(1, 0, 2, rate), light);
                if (i == segments) break;
                int k = first + 2 * i;
                index.Add(k);
                index.Add(k + 1);
                index.Add(k + 2);
                index.Add(k + 1);
                index.Add(k + 3);
                index.Add(k + 2);
            }
        }

        /// <summary>The mesh (main thread). Its bounds are the whole frontier: the GPU places it.</summary>
        public Mesh ToMesh(string name)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            int n = a.Count;
            m.SetVertexBufferParams(n,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4, 0),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4, 2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4, 0),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4, 2));
            // within a stream Unity keeps its own order of attributes: colour before the texture coordinates
            m.SetVertexBufferData(Weave(a, b), 0, 0, 2 * n, 0);
            m.SetVertexBufferData(Weave(t, q), 0, 0, 2 * n, 1);
            m.SetVertexBufferData(Weave(color, c), 0, 0, 2 * n, 2);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
            return m;
        }

        static Vector4[] Weave(List<Vector4> x, List<Vector4> y)
        {
            Vector4[] w = new Vector4[2 * x.Count];
            for (int i = 0; i < x.Count; i++)
            {
                w[2 * i] = x[i];
                w[2 * i + 1] = y[i];
            }

            return w;
        }

        public void Clear()
        {
            a.Clear();
            b.Clear();
            t.Clear();
            q.Clear();
            c.Clear();
            color.Clear();
            index.Clear();
        }

        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), BoostId = Shader.PropertyToID("_Boost");

        /// <summary>The material that draws such meshes: light that adds up, over the ground and hidden by it.</summary>
        public static Material Material(string name, float boost = 1, int queue = 3250)
        {
            Material m = new Material(Shader.Find("Why/FrFlow")) { name = name, renderQueue = queue };
            m.SetFloat(BoostId, boost);
            return m;
        }

        /// <summary>Fades a flow material; draws nothing at 0 (switch its renderer off too).</summary>
        public static void SetAlpha(Material m, float alpha) => m.SetFloat(AlphaId, alpha);
    }
}
