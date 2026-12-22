using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What the shaders of the chain read (WhyChain.hlsl): a row of texels for every node and every link, written each frame, and
    /// the way every stream takes, written when a form lays itself out. A mesh then only says which node or link it belongs to.
    /// </summary>
    public sealed class ChainGpu
    {
        /// <summary>Places stored along each way.</summary>
        public const int WaySteps = 48;

        const int NodeRows = 6, LinkRows = 2;

        static readonly int NodeId = Shader.PropertyToID("_ChNode"), LinkId = Shader.PropertyToID("_ChLink"), WayId = Shader.PropertyToID("_ChWay"),
            ShowId = Shader.PropertyToID("_ChShow"), SizeId = Shader.PropertyToID("_ChSize"), NoiseId = Shader.PropertyToID("_ChNoise");

        /// <summary>The tables in use, for whoever needs to know where a body is this moment (null: no chain).</summary>
        public static ChainGpu Now { get; internal set; }

        readonly ChainNet net;
        readonly Texture2D nodes, links, ways, noise;
        readonly Vector4[] node, link, way;

        /// <summary>Where each node is now, in chain space: on its way from the map or from another year, or where the form stands it.</summary>
        public readonly Vector3[] At;

        /// <summary>How far it reaches now: 0 while it is not here.</summary>
        public readonly float[] Reach;

        // the facts of a node as they are drawn: in another year they glide to what they were then
        readonly Vector4[] soft, works;
        readonly float[] rich;
        bool drawn;

        public ChainGpu(ChainNet net)
        {
            this.net = net;
            int n = Mathf.Max(1, net.Nodes.Count), l = Mathf.Max(1, net.Links.Count);
            nodes = Make("ChainNodes", n, NodeRows);
            links = Make("ChainLinks", l, LinkRows);
            ways = Make("ChainWays", WaySteps, l);
            node = new Vector4[n * NodeRows];
            link = new Vector4[l * LinkRows];
            way = new Vector4[WaySteps * l];
            At = new Vector3[n];
            Reach = new float[n];
            soft = new Vector4[n];
            works = new Vector4[n];
            rich = new float[n];
            for (int i = 0; i < net.Nodes.Count; i++) node[5 * n + i] = ChainLaw.Phase(i);
            noise = new Texture2D(ChainLaw.NoiseSize, ChainLaw.NoiseSize, TextureFormat.RHalf, false, true) { name = "ChainNoise", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            noise.SetPixelData(Array.ConvertAll(ChainLaw.Noise(), Mathf.FloatToHalf), 0);
            noise.Apply(false, true);
        }

        static Texture2D Make(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>The ways of the streams of the year shown, asked from the form.</summary>
        public void LayWays(ChainForm form)
        {
            for (int i = 0; i < net.Links.Count; i++)
            {
                if (net.Links[i].Moment != net.Now) continue;
                float length = 0;
                Vector3 before = default;
                Vector3[] whole = form.WayOf(net.Links[i]);
                for (int s = 0; s < WaySteps; s++)
                {
                    Vector3 p = whole != null ? whole[s] : form.Way(net.Links[i], s / (WaySteps - 1f));
                    if (s > 0) length += (p - before).magnitude;
                    before = p;
                    way[i * WaySteps + s] = new Vector4(p.x, p.y, p.z, length);
                }
            }

            ways.SetPixelData(way, 0);
            ways.Apply(false, false);
        }

        /// <summary>One frame: where everything is, how bright, and how much of it still runs.</summary>
        public void Write(ChainForm form)
        {
            int n = net.Nodes.Count, l = net.Links.Count;
            float near = drawn ? 1 - Mathf.Exp(-3.5f * GraphTime.Delta) : 1;
            drawn = true;
            for (int i = 0; i < n; i++)
            {
                ChainNet.Node a = net.Nodes[i];
                soft[i] = Vector4.Lerp(soft[i], a.Here ? new Vector4((float)a.Size, a.gate, (float)a.people, a.level) : new Vector4(0, 0, 0, soft[i].w), near);
                rich[i] = Mathf.Lerp(rich[i], a.Here && a.usd > 0 ? (float)(a.gold / a.usd) : 0, near);
                works[i] = Vector4.Lerp(works[i], new Vector4(a.works[0], a.works[1], a.works[2], 0), near);
                node[i] = new Vector4(At[i].x, At[i].y, At[i].z, Reach[i]);
                node[n + i] = new Vector4(a.Tint.r, a.Tint.g, a.Tint.b, rich[i]);
                node[2 * n + i] = new Vector4(ChainState.Glow[i], ChainState.Made(i), ChainState.Paid(i), ChainState.Picked == a ? 1 : 0);
                node[3 * n + i] = soft[i];
                node[4 * n + i] = works[i];
            }

            for (int i = 0; i < l; i++)
            {
                ChainNet.Link a = net.Links[i];
                // money flows as long as the buyer works and the seller can deliver; goods as long as the seller can make them
                link[i] = new Vector4(a.Moment == net.Now ? ChainState.LinkGlow[i] * ChainState.Running01 : 0, a.Gate, (float)a.Size, a.need);
                link[l + i] = new Vector4(ChainState.Made(a.to), ChainState.Made(a.from), a.from, a.to);
            }

            nodes.SetPixelData(node, 0);
            nodes.Apply(false, false);
            links.SetPixelData(link, 0);
            links.Apply(false, false);
            Shader.SetGlobalTexture(NodeId, nodes);
            Shader.SetGlobalTexture(LinkId, links);
            Shader.SetGlobalTexture(WayId, ways);
            Shader.SetGlobalTexture(NoiseId, noise);
            Shader.SetGlobalVector(ShowId, new Vector4(ChainRoot.Shown, ChainRoot.Distance, ChainRoot.PixelsAtOne, FlowClock.Wrapped));
            Shader.SetGlobalVector(SizeId, new Vector4(n, l, WaySteps, ChainState.Shock != null ? ChainState.Month : -1));
        }

        /// <summary>Bounds that hold the whole stage: the shaders place things, so the meshes' own would not do.</summary>
        public static Bounds Stage => new Bounds(new Vector3(0, 0.5f * ChainRoot.Height, 0), new Vector3(24, 24, 16));
    }

    /// <summary>
    /// Packets that run along the ways: money down in one colour, goods up in the maker's. Built once from how much each link
    /// carries; the shader (Why/ChFlow) finds their place, so they follow the form, a pick and a shock by themselves.
    /// </summary>
    public sealed class ChainFlows
    {
        readonly System.Collections.Generic.List<Vector4> a = new System.Collections.Generic.List<Vector4>(), b = new System.Collections.Generic.List<Vector4>(),
            tint = new System.Collections.Generic.List<Vector4>();
        readonly System.Collections.Generic.List<int> index = new System.Collections.Generic.List<int>();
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
