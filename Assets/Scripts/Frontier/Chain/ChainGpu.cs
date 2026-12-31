using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the shaders of the chain read (WhyChain.hlsl): a row of texels for every node and every link, written each frame, and
    /// the way of every link, written when a form lays itself out: where it ran before and where it runs now. A mesh then only says
    /// which node or link it belongs to, and all of it glides together: into another year, or round what was picked. Main thread.
    /// </summary>
    public sealed class ChainGpu
    {
        /// <summary>Places stored along each way.</summary>
        public const int WaySteps = 48;

        const int NodeRows = 10, LinkRows = 5;

        /// <summary>The most limbs that are drawn at once.</summary>
        public const int MostLimbs = 360;

        /// <summary>How bright the wood is that has nothing to do with what is picked.</summary>
        const float Ghost = 0.20f;

        static readonly int NodeId = Shader.PropertyToID("_ChNode"), LinkId = Shader.PropertyToID("_ChLink"), WayId = Shader.PropertyToID("_ChWay"), WasId = Shader.PropertyToID("_ChWas"),
            ShowId = Shader.PropertyToID("_ChShow"), SizeId = Shader.PropertyToID("_ChSize"), LeafId = Shader.PropertyToID("_ChLeaf"), SlotId = Shader.PropertyToID("_ChSlot");

        /// <summary>The tables in use, for whoever needs to know where a body is this moment (null: no chain).</summary>
        public static ChainGpu Now { get; internal set; }

        readonly ChainNet net;
        readonly Texture2D nodes, links, ways, before, slots;
        readonly Vector4[] node, link, way, was;
        Vector4[] liveWay;
        bool usingLiveWays;

        /// <summary>Where the middle of each node is now, in chain space: on its way from the map, from another year, or where the form stands it.</summary>
        public readonly Vector3[] At;

        /// <summary>How far it reaches to the sides now: 0 while it is not here.</summary>
        public readonly float[] Reach;

        /// <summary>Half its height; how thick its wood is where it meets; how large one leaf and how broad one fibre is.</summary>
        public readonly float[] Tall, Knot, Leaf, Fibre;

        /// <summary>Where its wood meets.</summary>
        public readonly Vector3[] Foot;

        /// <summary>How far each node has come from where it stood to where it stands now, 0 to 1: the ends of its links glide with it.</summary>
        public readonly float[] Glided;

        /// <summary>How far each link's wood has grown, from who is paid to who pays, 0 to 1.</summary>
        public readonly float[] Grown;

        /// <summary>From whose place each link went on when the ways were laid: its own, that of the one between the same two in another year, or nobody's (-1).</summary>
        public readonly int[] Took;

        /// <summary>
        /// Four numbers for each node that a part of the mode may use as it likes, written with the rest: how deep its moat is, what
        /// kind it is, how fast it wears, how fast the thing itself grows.
        /// </summary>
        public readonly Vector4[] More;

        // the facts of a node as they are drawn, and how thick and how bright the wood of each link is: they glide to what they are now
        readonly Vector4[] soft, works, leaves;
        readonly float[] rich, thick, wood;
        readonly bool[] had;

        // the limbs there are to draw, the thickest first
        readonly float[] slot = new float[MostLimbs];
        readonly int[] limb;
        readonly float[] broad;
        readonly Vector3[] hold = new Vector3[WaySteps];
        float back;
        bool drawn;

        public ChainGpu(ChainNet net)
        {
            this.net = net;
            int n = Mathf.Max(1, net.Nodes.Count), l = Mathf.Max(1, net.Links.Count);
            nodes = Make("ChainNodes", n, NodeRows);
            links = Make("ChainLinks", l, LinkRows);
            ways = Make("ChainWays", WaySteps, l);
            before = Make("ChainWaysBefore", WaySteps, l);
            slots = new Texture2D(MostLimbs, 1, TextureFormat.RFloat, false, true) { name = "ChainLimbs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            node = new Vector4[n * NodeRows];
            link = new Vector4[l * LinkRows];
            way = new Vector4[WaySteps * l];
            was = new Vector4[WaySteps * l];
            At = new Vector3[n];
            Foot = new Vector3[n];
            Reach = new float[n];
            Tall = new float[n];
            Knot = new float[n];
            Leaf = new float[n];
            Fibre = new float[n];
            Glided = new float[n];
            Grown = new float[l];
            Took = new int[l];
            More = new Vector4[n];
            soft = new Vector4[n];
            works = new Vector4[n];
            leaves = new Vector4[n];
            rich = new float[n];
            thick = new float[l];
            wood = new float[l];
            had = new bool[l];
            limb = new int[l];
            broad = new float[l];
            Array.Fill(Glided, 1f);
            Array.Fill(Grown, 1f);
            Array.Fill(Took, -1);
            for (int i = 0; i < net.Nodes.Count; i++) node[5 * n + i] = Phase(i);
        }

        /// <summary>Four angles that make a node its own, the same each time.</summary>
        static Vector4 Phase(int i)
        {
            uint seed = (uint)i * 2654435761u + 12345u;
            float Next()
            {
                seed = seed * 1664525u + 1013904223u;
                return (seed >> 8) * (6.2831853f / 16777216f);
            }

            return new Vector4(Next(), Next(), Next(), Next());
        }

        static Texture2D Make(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>Puts a node where it is this moment.</summary>
        internal void Put(int i, in ChainForm.Body b)
        {
            At[i] = b.At;
            Foot[i] = b.Foot;
            Reach[i] = b.Broad;
            Tall[i] = b.Tall;
            Knot[i] = b.Knot;
            Leaf[i] = b.Leaf;
            Fibre[i] = b.Fibre;
            ChainShift.Move(i, ref At[i], ref Reach[i], ref Tall[i]);
        }

        /// <summary>Where a place on a link's way is this moment: 0 at who pays, the last at who is paid.</summary>
        public Vector3 Way(int link, int step)
        {
            ChainNet.Link l = net.Links[link];
            int i = link * WaySteps + step;
            return Vector3.LerpUnclamped(was[i], way[i], Mathf.Lerp(Glided[l.to], Glided[l.from], step / (WaySteps - 1f)));
        }

        /// <summary>
        /// The ways of the links of the year shown, asked from the form. Each starts from where it is this moment; a link that is new in
        /// this year takes over from the one between the same two in the year before, if both of them stood there. To be called before the
        /// nodes start to glide.
        /// </summary>
        public void LayWays(ChainForm form, bool[] stood, bool[] stands)
        {
            for (int o = 0; o < 2 * net.Links.Count; o++)
            {
                // those of the year shown first: they take over from where the others are now
                int i = o % net.Links.Count;
                ChainNet.Link l = net.Links[i];
                if (l.Moment == net.Now != o < net.Links.Count) continue;
                Vector3[] whole = l.Moment == net.Now ? ChainSap.Way(form, l) : null;
                int from = Took[i] = Seen(i) ? i : whole != null && form.Thick(l) > 0 && stood[l.to] && stood[l.from] ? Earlier(l) : -1;
                for (int s = 0; s < WaySteps && from >= 0; s++) hold[s] = Way(from, s);
                if (from >= 0 && from != i)
                {
                    (thick[i], wood[i]) = (thick[from], wood[from]);
                    thick[from] = 0;
                    had[from] = false;
                }

                // one that is new between two that were there before comes along with them, one that goes between two that stay goes along;
                // where it passes the ground it stays in the trunk
                Vector3 top = stood[l.to] && stands[l.to] ? form.Of(l.To).Foot - Foot[l.to] : Vector3.zero;
                Vector3 root = stood[l.from] && stands[l.from] ? form.Of(l.From).Foot - Foot[l.from] : Vector3.zero;
                float high = whole != null ? whole[0].y : hold[0].y, deep = whole != null ? whole[WaySteps - 1].y : hold[WaySteps - 1].y;
                float length = 0;
                for (int s = 0, k = i * WaySteps; s < WaySteps; s++, k++)
                {
                    float y = whole != null ? whole[s].y : hold[s].y;
                    Vector3 goes = high <= 0 || deep >= 0 ? Vector3.Lerp(top, root, s / (WaySteps - 1f)) : y > 0 ? top * Mathf.SmoothStep(0, 1, y / high) : root * Mathf.SmoothStep(0, 1, y / deep);
                    Vector3 to = whole != null ? whole[s] : from >= 0 ? hold[s] + goes : (Vector3)way[k];
                    if (s > 0) length += (to - (Vector3)way[k - 1]).magnitude;
                    was[k] = from >= 0 ? hold[s] : whole != null ? to - goes : to;
                    way[k] = new Vector4(to.x, to.y, to.z, length);
                }

                if (whole != null) had[i] = true;
            }

            ways.SetPixelData(way, 0);
            ways.Apply(false, false);
            before.SetPixelData(was, 0);
            before.Apply(false, false);
            usingLiveWays = false;
        }

        /// <summary>
        /// Computes live root dependency branch curves stretching continuously between the moving geographic HQ nodes
        /// (<paramref name="currentAt"/>) and smoothly blending into the canonical 3D Dependency Tree wood paths as
        /// <paramref name="assemble01"/> goes from 0 (geographic map) to 1 (assembled tree).
        /// </summary>
        public void WriteAssembleWays(Vector3[] currentAt, float assemble01)
        {
            if (liveWay == null) liveWay = new Vector4[way.Length];
            float treeBlend = Mathf.SmoothStep(0.32f, 1.0f, Mathf.Clamp01(assemble01));
            float archScale = 1f - Mathf.SmoothStep(0.55f, 1.0f, Mathf.Clamp01(assemble01));
            for (int i = 0; i < net.Links.Count; i++)
            {
                ChainNet.Link l = net.Links[i];
                int baseIdx = i * WaySteps;
                if (l.Moment != net.Now || !had[i])
                {
                    Array.Copy(way, baseIdx, liveWay, baseIdx, WaySteps);
                    continue;
                }

                Vector3 pTo = currentAt[l.to], pFrom = currentAt[l.from];
                float dist = Vector3.Distance(pTo, pFrom);
                // Curve supply-chain dependencies UNDERNEATH the map surface (sub-surface roots, never overhead arches!)
                float depth = (0.54f + 0.22f * dist) * archScale;
                Vector3 c1 = Vector3.Lerp(pTo, pFrom, 0.33f) - Vector3.up * depth;
                Vector3 c2 = Vector3.Lerp(pTo, pFrom, 0.67f) - Vector3.up * depth;
                float length = 0f;
                Vector3 prev = default;
                for (int s = 0; s < WaySteps; s++)
                {
                    float u = s / (WaySteps - 1f), om = 1f - u;
                    Vector3 geo = om * om * om * pTo + 3f * om * om * u * c1 + 3f * om * u * u * c2 + u * u * u * pFrom;
                    Vector3 tree = way[baseIdx + s];
                    Vector3 pt = Vector3.Lerp(geo, tree, treeBlend);
                    if (s > 0) length += (pt - prev).magnitude;
                    prev = pt;
                    liveWay[baseIdx + s] = new Vector4(pt.x, pt.y, pt.z, length);
                }
            }

            ways.SetPixelData(liveWay, 0);
            ways.Apply(false, false);
            usingLiveWays = true;
        }

        /// <summary>Restores the canonical 3D Dependency Tree branch paths after live geographic assembly finishes.</summary>
        public void RestoreTreeWays()
        {
            if (!usingLiveWays) return;
            ways.SetPixelData(way, 0);
            ways.Apply(false, false);
            usingLiveWays = false;
        }

        /// <summary>Whether a link is drawn this moment, also one that is still going.</summary>
        bool Seen(int i) => had[i] && thick[i] > 2e-4f && ChainSap.Now?.Stays(i) != false;

        /// <summary>The link between the same two that is drawn in another year, or -1.</summary>
        int Earlier(ChainNet.Link l)
        {
            foreach (ChainNet.Link o in net.Links)
            {
                if (o.from == l.from && o.to == l.to && o.Moment != l.Moment && Seen(o.Index)) return o.Index;
            }

            return -1;
        }

        /// <summary>One frame: where everything is, how bright, and how much of it still runs.</summary>
        public void Write(ChainForm form)
        {
            int n = net.Nodes.Count, l = net.Links.Count;
            float dt = GraphTime.Delta, near = drawn ? 1 - Mathf.Exp(-3.5f * dt) : 1;
            drawn = true;
            bool any = ChainState.Main != null || ChainState.Land >= 0 || ChainState.Shock != null || ChainState.Told || ChainRoot.Back > 0;
            back = Mathf.MoveTowards(back, any ? 1 : 0, 2.2f * dt);
            for (int i = 0; i < n; i++)
            {
                ChainNet.Node a = net.Nodes[i];
                soft[i] = Vector4.Lerp(soft[i], a.Here ? new Vector4((float)a.Size, a.gate, (float)a.people, a.level) : new Vector4(0, 0, 0, soft[i].w), near);
                works[i] = Vector4.Lerp(works[i], new Vector4(a.works[0], a.works[1], a.works[2], 0), near);
                Vector4 of = a.Here ? form.Leaves(a) : Vector4.zero;
                leaves[i] = Vector4.Lerp(leaves[i], of, near);
                rich[i] = Mathf.Lerp(rich[i], of.x > 0 ? of.y / of.x : 0, near);
                node[i] = new Vector4(At[i].x, At[i].y, At[i].z, Reach[i]);
                node[n + i] = new Vector4(a.Tint.r, a.Tint.g, a.Tint.b, rich[i]);
                node[2 * n + i] = new Vector4(ChainState.Glow[i], ChainState.Made(i), ChainState.Paid(i), ChainState.Picked == a ? 1 : 0);
                node[3 * n + i] = soft[i];
                node[4 * n + i] = new Vector4(works[i].x, works[i].y, works[i].z, Tall[i]);
                node[6 * n + i] = new Vector4(Foot[i].x, Foot[i].y, Foot[i].z, Knot[i]);
                node[7 * n + i] = leaves[i];
                node[8 * n + i] = More[i];
                node[9 * n + i] = new Vector4(Leaf[i], Fibre[i], ChainState.Cut(i), 0);
            }

            for (int i = 0; i < l; i++)
            {
                ChainNet.Link a = net.Links[i];
                bool now = a.Moment == net.Now;
                // what has nothing to do with what is picked, or with what has stopped, steps back
                bool stays = !now && ChainSap.Now != null && ChainSap.Now.Stays(i);
                float want = now ? form.Thick(a) : stays ? thick[i] : 0, light = now ? Mathf.Lerp(1, Mathf.Lerp(Ghost, 1, ChainState.LinkGlow[i]), back) : stays ? wood[i] : 0;
                thick[i] = Mathf.Abs(thick[i] - want) < 1e-5f ? want : Mathf.Lerp(thick[i], want, near);
                wood[i] = drawn ? Mathf.MoveTowards(wood[i], light, 2.2f * dt) : light;
                // money flows as long as the buyer works and the seller can deliver; goods as long as the seller can make them
                link[i] = new Vector4(now ? ChainState.LinkGlow[i] * ChainState.Running01 : 0, a.Gate, (float)a.Size, a.need);
                link[l + i] = new Vector4(ChainState.Left(a.to), ChainState.Made(a.from), a.from, a.to);
                float len = usingLiveWays && liveWay != null ? liveWay[i * WaySteps + WaySteps - 1].w : way[i * WaySteps + WaySteps - 1].w;
                link[2 * l + i] = new Vector4(thick[i], len, Grown[i], wood[i]);
                if (now) link[3 * l + i] = form.Made(a);
                link[3 * l + i].w = now ? ChainState.Dry(a) : 0;
                link[4 * l + i] = new Vector4(Glided[a.to], Glided[a.from], Fibre[a.from], net.Nodes[a.to].gate);
            }

            int limbs = 0;
            for (int i = 0; i < l; i++)
            {
                if (thick[i] <= 2e-4f || Grown[i] <= 0 || !had[i]) continue;
                limb[limbs] = i;
                broad[limbs++] = -thick[i];
            }

            Array.Sort(broad, limb, 0, limbs);
            for (int i = 0; i < MostLimbs; i++) slot[i] = i < limbs ? limb[i] : -1;

            nodes.SetPixelData(node, 0);
            nodes.Apply(false, false);
            links.SetPixelData(link, 0);
            links.Apply(false, false);
            slots.SetPixelData(slot, 0);
            slots.Apply(false, false);
            Shader.SetGlobalTexture(SlotId, slots);
            Shader.SetGlobalTexture(NodeId, nodes);
            Shader.SetGlobalTexture(LinkId, links);
            Shader.SetGlobalTexture(WayId, ways);
            Shader.SetGlobalTexture(WasId, before);
            Shader.SetGlobalVector(ShowId, new Vector4(ChainRoot.Shown, ChainRoot.Distance, ChainRoot.PixelsAtOne, FlowClock.Wrapped));
            Shader.SetGlobalVector(SizeId, new Vector4(n, l, WaySteps, ChainState.Shock != null ? ChainState.Month : -1));
            Shader.SetGlobalVector(LeafId, new Vector4(form.Ground, back, 0, 0));
        }

        /// <summary>Bounds that hold the whole stage: the shaders place things, so the meshes' own would not do.</summary>
        public static Bounds Stage => new Bounds(new Vector3(0, 0.5f * ChainRoot.Height, 0), new Vector3(24, 24, 24));
    }
}
