using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// "What may come?", asked of the whole tree: every crown becomes the field of what may become of it. The surer a leaf, the more solid it is;
    /// beyond today's edge light goes on as far as one in twenty got, and today's edge stays as a rim. Leaves of today are drawn where they
    /// always are (WhyFate.hlsl says how sure each is), what lies beyond by Why/ChFate. Asked of one thing it is <see cref="ChainFateStage"/>.
    /// </summary>
    public sealed class ChainFateLayer : GraphLayer
    {
        public override int Order => 90;

        /// <summary>
        /// Points of loose light. A field is there to show how open a future is, not how large the thing is: every firm has so many to begin with
        /// and one more for each of its leaves, up to so many; what may still come to a trade is a thin fringe, a quarter of a point for a leaf.
        /// </summary>
        const float ForFirm = 60, MostForFirm = 340, ForTrade = 0.25f;

        /// <summary>Beyond so many times today nobody looks.</summary>
        const float Farthest = 12f;

        /// <summary>Grains on the rim of a crown: of one with few leaves, and of the largest.</summary>
        const int OnSmallRim = 80, OnRim = 320;

        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public ushort X, Y, Z, W;
            public sbyte OutX, OutY, OutZ, Sky;
            public float Of, Times;
            public ushort High, Gold, Chance, Until;
        }

        static readonly VertexAttributeDescriptor[] CornerIs =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 4)
        };

        static readonly int SureId = Shader.PropertyToID("_ChSure"), AheadId = Shader.PropertyToID("_ChAhead");

        /// <summary>So much nearer than in the first view one sees the leaves of a crown, and beside them where it ends today: from here on, and whole there.</summary>
        const float EdgeFrom = 0.70f, EdgeWhole = 0.45f;

        /// <summary>One looks at the tree from so near that today's edge is drawn, 0 to 1.</summary>
        internal static float Near { get; private set; }

        ChainNet net;
        ChainField field;
        Texture2D table;
        float[] rows, share, flat;
        ChainField.Fate[] fates;
        readonly Dictionary<ChainField.Fate, int> first = new Dictionary<ChainField.Fate, int>();
        Task<Corner[]> making;
        MeshRenderer beyond;
        ChainFateNames names;
        float on, wrote = -1;

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            ChainFate.Reset();
            Shader.SetGlobalVector(AheadId, Vector4.zero);
            field = ChainField.Now;
            if (net == null || field == null || field.Chances == null || !(ChainForm.Now is ChainTree))
            {
                field = null;
                return;
            }

            transform.SetParent(ChainRoot.Transform, false);
            fates = new ChainField.Fate[net.Nodes.Count];
            for (int i = 0; i < fates.Length; i++) fates[i] = field.FateOf(net.Nodes[i]);
            names = new ChainFateNames(net, fates, ctx, this);
            FrontierShots.Setting("fate", v =>
            {
                FrontierState.Lens = Lens.Future;
                ChainFate.Jump(float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture));
            });
            ChainWords.Before.Add(Sentence);
            // all keeps its colour and its light; only what falls down in the wood grows quiet, so that one sees what is solid and what is loose
            ChainState.StreamLight.Add(l => Asks ? 0.12f * ChainForm.Now.Quiet(l) : null);
            if (FrontierMode.Words[(int)Mode.Why] is ModeWords words)
            {
                Func<bool> others = words.Aside;
                words.Aside = () => ChainFate.Asked || others != null && others();
                Func<string> light = words.Light;
                words.Light = () => ChainScene.Now == Scene.Fate && ChainFateWords.Leaf != null ? ChainFateWords.Leaf : Asks && ChainFate.Asked && ChainState.Main == null && ChainState.Land < 0 ? ChainFate.Years > 0.05f && Near > 0.5f ? ChainFateWords.Ahead : ChainFateWords.Rule : light?.Invoke();
            }
        }

        /// <summary>The table of chances, and the light that lies beyond today: made when the question is asked for the first time.</summary>
        void Make()
        {
            table = new Texture2D(ChainFate.Row, fates.Length, TextureFormat.RFloat, false, true) { name = "Chain chances", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            rows = new float[ChainFate.Row * fates.Length];
            Shader.SetGlobalTexture(SureId, table);
            // what a curve needs is worked out here once, so that the worker only reads
            float[] warm = new float[ChainFate.Row];
            share = new float[fates.Length];
            flat = new float[fates.Length];
            ChainGpu gpu = ChainGpu.Now;
            for (int i = 0; i < fates.Length; i++)
            {
                flat[i] = gpu.Reach[i] > 1e-4f ? gpu.Tall[i] / gpu.Reach[i] : 0.4f;
                if (fates[i] == null) continue;
                ChainFate.Fill(fates[i], 1, 10, warm, 0);
                Vector4 leaves = ChainForm.Now.Leaves(net.Nodes[i]);
                share[i] = leaves.x > 0 ? Mathf.Clamp01(leaves.y / leaves.x) : 0;
            }

            making = Task.Run(Field);
        }

        // ---------------------------------------------------------------- what lies beyond today

        Corner[] Field()
        {
            List<Corner>[] all = new List<Corner>[fates.Length];
            Parallel.For(0, fates.Length, i =>
            {
                ChainPad pad = fates[i] != null ? ChainLeavesLayer.PadOf(net, i) : null;
                if (pad == null || net.Moments[net.Moments.Count - 1].Facts[i] == null) return;
                List<Corner> to = all[i] = new List<Corner>();
                System.Random chance = new System.Random(4100 + i);
                ChainFateLobes lobes = new ChainFateLobes(pad);
                Loose(i, lobes, chance, to);
                Rim(i, lobes, to);
            });
            int count = 0;
            foreach (List<Corner> c in all) count += c?.Count ?? 0;
            Corner[] corners = new Corner[3 * count];
            int at = 0;
            foreach (List<Corner> of in all)
            {
                if (of == null) continue;
                foreach (Corner c in of)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Corner own = c;
                        own.Of += k;
                        corners[at++] = own;
                    }
                }
            }

            return corners;
        }

        /// <summary>
        /// The loose light of a thing: what its leaves of today crumble into where they may be gone, and the leaves after the last of today, each
        /// with the chance it needs to be there. Only those are made that may ever be seen. They lie round the crown, not before it, so that
        /// what is sure is not hidden by what is not.
        /// </summary>
        void Loose(int i, ChainFateLobes lobes, System.Random chance, List<Corner> to)
        {
            float Next() => (float)chance.NextDouble();
            ChainNet.Node facts = net.Moments[net.Moments.Count - 1].Facts[i];
            float leaves = (float)ChainTreeLaw.Leaves(facts), points;
            bool firm = facts.kind == "company", few = ChainLeavesLayer.Few > 1;
            if (firm) points = Mathf.Min(MostForFirm, ForFirm + leaves * (few ? 0.5f : 1));
            // a small crown may be made of a few leaves only: its light is finer. On a phone a quarter of it is enough
            else points = Mathf.Max(leaves, 2) * ForTrade * Mathf.Clamp(Mathf.Sqrt(60 / Mathf.Max(1, leaves)), 1, 4) / (few ? ChainLeavesLayer.Few + 1 : 1);
            int crumbs = firm ? Mathf.CeilToInt(points) : 0, tries = crumbs + Mathf.CeilToInt(points * (Farthest - 1));
            for (int k = 0; k < tries; k++)
            {
                bool own = k < crumbs, gold;
                float times = own ? (k + Next()) / crumbs : 1 + (Farthest - 1) * (k - crumbs + Next()) / (tries - crumbs), until = Next(), kind = Next();
                gold = kind < share[i];
                if (until >= (own ? 1 - Surest(i, times, gold, false) : Surest(i, times, gold, true))) continue;
                Vector3 way = Out(i, chance), edge = lobes.Edge(way);
                Vector3 at = edge * (Mathf.Sqrt(times) * Mathf.Lerp(0.95f, 1.04f, Next()));
                Vector2 rank = lobes.Pad.Ranks(own ? at : edge * 0.98f);
                to.Add(new Corner
                {
                    X = Mathf.FloatToHalf(at.x), Y = Mathf.FloatToHalf(at.y), Z = Mathf.FloatToHalf(at.z), W = Mathf.FloatToHalf(Mathf.Lerp(0.65f, 1.05f, Next())),
                    OutX = Signed(way.x), OutY = Signed(way.y), OutZ = Signed(way.z), Sky = Signed(0.6f + 0.4f * way.y),
                    Of = 4 * i, Times = Mathf.Max(1e-3f, times), High = Part(rank.x + 0.10f * (Next() - 0.5f)), Gold = Part(kind), Chance = Part(Next()), Until = Part(until)
                });
            }
        }

        /// <summary>The surest this leaf of a kind ever is, in any of the years, or the least sure (the rule of ChainKind in WhyFate.hlsl).</summary>
        float Surest(int i, float times, bool gold, bool most)
        {
            float best = most ? 0 : 1;
            foreach (int y in ChainFate.Stops)
            {
                float kept = ChainFate.Kept(net.Nodes[i], y), left = 1 - share[i] + share[i] * kept, sure = ChainFate.Chance(fates[i], times * (gold ? left / kept : left), y);
                best = most ? Mathf.Max(best, sure) : Mathf.Min(best, sure);
            }

            return best;
        }

        /// <summary>A crown stands on its twigs: nothing grows down there. What stands in the ground grows to all sides.</summary>
        Vector3 Out(int i, System.Random chance)
        {
            Vector3 way;
            do way = Around((float)chance.NextDouble(), (float)chance.NextDouble());
            while (way.y < -0.12f && !ChainLeavesLayer.InGround(net, i));
            return way;
        }

        /// <summary>A way out of a crown, evenly round it but for those toward the viewer and away from them.</summary>
        internal static Vector3 Around(float u, float v)
        {
            float z = Mathf.Lerp(-0.42f, 0.55f, u), r = Mathf.Sqrt(1 - z * z), a = 2 * Mathf.PI * v;
            return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
        }

        void Rim(int i, ChainFateLobes lobes, List<Corner> to)
        {
            int points = Mathf.Clamp(8 * Mathf.RoundToInt(0.8f * Mathf.Sqrt(lobes.Pad.At.Length)), OnSmallRim, OnRim) / ChainLeavesLayer.Few, k = 0;
            foreach (Vector4 at in lobes.Rim(flat[i], points))
            {
                to.Add(new Corner
                {
                    X = Mathf.FloatToHalf(1.02f * at.x), Y = Mathf.FloatToHalf(1.02f * at.y), Z = Mathf.FloatToHalf(at.z), W = Mathf.FloatToHalf(at.w), OutY = 127, Sky = 127,
                    Of = 4 * i, Times = -points, High = Part(lobes.Pad.Ranks(at).x), Gold = Part(0.5f), Chance = Part(Mathf.Repeat(k * 0.618034f, 1)), Until = Part((k++ + 0.5f) / points)
                });
            }
        }

        static sbyte Signed(float v) => (sbyte)Mathf.RoundToInt(127 * Mathf.Clamp(v, -1, 1));

        static ushort Part(float v) => (ushort)Mathf.RoundToInt(65535 * Mathf.Clamp01(v));

        void Show(Corner[] corners)
        {
            Mesh mesh = new Mesh { name = "Chain field of chances", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(corners.Length, CornerIs);
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length);
            int[] index = new int[corners.Length];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            beyond = AddMesh("FateField", mesh, new Material(Shader.Find("Why/ChFate")) { name = "Chain field of chances" });
        }

        // ---------------------------------------------------------------- every frame

        static bool Asks => ChainRoot.Back <= 0 && FrontierState.Lens == Lens.Future && (ChainScene.Now == Scene.None || ChainScene.Now == Scene.Fate) && FrontierMode.Now == Mode.Why && FrontierRoot.Here && ChainState.Net != null && ChainState.Net.Today && ChainState.Shock == null;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (field == null) return;
            bool asked = Asks || ChainScene.Now == Scene.Fate;
            if (!asked && on <= 0 && !ChainFate.Asked) return;
            float dt = GraphTime.Delta;
            ChainFate.Tick(asked, dt);
            if (table == null) Make();
            if (making != null && making.IsCompleted)
            {
                Show(making.Result);
                making = null;
            }

            on = Mathf.MoveTowards(on, asked && Asks ? 1 : 0, 2.2f * dt);
            if (wrote != ChainFate.Years) Write();
            Near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(EdgeFrom * ChainRoot.Far, EdgeWhole * ChainRoot.Far, ChainRoot.Distance));
            Shader.SetGlobalVector(AheadId, new Vector4(on, ChainFate.Years / 10, Near, 0));
            names.Tick(asked && Asks && ChainScene.Now == Scene.None && ChainState.Main == null && ChainState.Land < 0, ChainFate.Nearest(ChainFate.Years), rig, dt);
            if (beyond != null) beyond.enabled = on > 0;
        }

        void Write()
        {
            wrote = ChainFate.Years;
            first.Clear();
            for (int i = 0; i < fates.Length; i++)
            {
                int at = i * ChainFate.Row;
                if (fates[i] == null)
                {
                    ChainFate.Fill(rows, at, ChainFate.NotCounted);
                    continue;
                }

                // trades share one curve
                if (first.TryGetValue(fates[i], out int same)) Array.Copy(rows, same, rows, at, ChainFate.Row);
                else ChainFate.Fill(fates[i], ChainFate.Kept(net.Nodes[i], ChainFate.Years), ChainFate.Years, rows, first[fates[i]] = at);
            }

            table.SetPixelData(rows, 0);
            table.Apply(false, false);
        }

        // ---------------------------------------------------------------- what is said

        /// <summary>A thing cannot do without another if so much of its work stops with it.</summary>
        const float Needed = 0.3f;

        readonly List<ChainNet.Node> top = new List<ChainNet.Node>(), feed = new List<ChainNet.Node>();
        string said;
        int saidFor = -1;

        string Sentence()
        {
            if (ChainScene.Now == Scene.Fate && ChainFateStage.First != null) return ChainFateWords.Sentence;
            if (FrontierState.Lens == Lens.Future && !ChainState.Net.Today && ChainScene.Now == Scene.None && ChainState.Main == null && ChainState.Land < 0) return ChainFateWords.Past;
            if (!ChainFate.Asked || ChainState.Main != null || ChainState.Land >= 0) return null;
            int years = ChainFate.Nearest(ChainFate.Years);
            if (years == saidFor) return said;
            saidFor = years;
            if (top.Count == 0) Gather();
            if (years == 0 || top.Count == 0) return said = ChainFateWords.Today;
            return said = $"<b><color=#FFFFFF>\u2248 {ChainFate.OneIn(Gone(top, years))} of the firms at the top are gone or bought {ChainFate.In(years)}.</color></b>" +
                          (feed.Count == 0 ? "" : $"\nOf those that feed them \u2248 {ChainFate.OneIn(Gone(feed, years))}.");
        }

        float Gone(List<ChainNet.Node> firms, int years)
        {
            float all = 0;
            foreach (ChainNet.Node n in firms) all += ChainFate.Gone(fates[n.Index], years);
            return all / firms.Count;
        }

        /// <summary>The firms whose crowns hang highest, and those among all that they cannot do without, step by step down.</summary>
        void Gather()
        {
            bool Firm(ChainNet.Node n) => n.Here && n.kind == "company" && fates[n.Index] != null;
            float most = 0;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (Firm(n)) most = Mathf.Max(most, n.level);
            }

            HashSet<ChainNet.Node> seen = new HashSet<ChainNet.Node>();
            Queue<ChainNet.Node> open = new Queue<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!Firm(n) || n.level < most - 0.3f) continue;
                top.Add(n);
                seen.Add(n);
                open.Enqueue(n);
            }

            while (open.Count > 0)
            {
                foreach (ChainNet.Link l in open.Dequeue().Needs)
                {
                    if (l.need < Needed || !seen.Add(l.From)) continue;
                    open.Enqueue(l.From);
                    if (Firm(l.From)) feed.Add(l.From);
                }
            }
        }

        void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            if (table != null) Destroy(table);
            Shader.SetGlobalVector(AheadId, Vector4.zero);
        }
    }

    /// <summary>Where a crown ends: its lobes, and how much broader than tall they are, measured from its own leaves. Any thread.</summary>
    internal sealed class ChainFateLobes
    {
        /// <summary>A leaf lies within so much of the breadth of its lobe, on average, squared (ChainPad: 0.84 to 1.06 of it).</summary>
        const float Mean = 0.9065f;

        public readonly ChainPad Pad;
        readonly float broad = 1, tall = 1;

        public ChainFateLobes(ChainPad pad)
        {
            Pad = pad;
            if (pad.Lobe.Length < 2) return;
            // the ellipsoid that fits all leaves on their lobes best: a (x x + z z) + b y y is the same for each
            double uu = 0, uv = 0, vv = 0, u1 = 0, v1 = 0;
            for (int i = 0; i < pad.At.Length; i++)
            {
                Vector3 d = (pad.At[i] - pad.Lobe[pad.On[i]]) / pad.Wide[pad.On[i]];
                double u = d.x * d.x + d.z * d.z, v = d.y * d.y;
                // the few that close the gaps between the lobes lie on none of them
                if (u + v < 0.4 || u + v > 1.6) continue;
                (uu, uv, vv, u1, v1) = (uu + u * u, uv + u * v, vv + v * v, u1 + u, v1 + v);
            }

            double all = uu * vv - uv * uv;
            if (all < 1e-3) return;
            double a = Mean * (u1 * vv - v1 * uv) / all, b = Mean * (v1 * uu - u1 * uv) / all;
            if (a <= 0 || b <= 0) return;
            broad = Mathf.Clamp((float)(1 / Math.Sqrt(a)), 0.9f, 1.2f);
            tall = Mathf.Clamp((float)(1 / Math.Sqrt(b)), 0.7f, 1.1f);
        }

        /// <summary>Where the crown ends that way: at the outside of the lobe that reaches furthest.</summary>
        public Vector3 Edge(Vector3 way)
        {
            float most = 0.35f;
            Vector3 w = Round(way);
            float ww = w.sqrMagnitude;
            for (int k = 0; k < Pad.Lobe.Length; k++) most = Mathf.Max(most, Ends(Round(Pad.Lobe[k]), w, ww, Pad.Wide[k]));
            return way * most;
        }

        /// <summary>A place in a room in which every lobe is a ball.</summary>
        Vector3 Round(Vector3 p) => new Vector3(p.x / broad, p.y / tall, p.z / broad);

        /// <summary>How far one has to go that way to come out of a lobe; 0: one does not meet it.</summary>
        static float Ends(Vector3 lobe, Vector3 way, float ww, float wide)
        {
            float along = Vector3.Dot(lobe, way), left = along * along - ww * (lobe.sqrMagnitude - wide * wide);
            return left > 0 ? (along + Mathf.Sqrt(left)) / ww : 0;
        }

        /// <summary>
        /// The outline of a crown as one sees it from the front: along every lobe where no other lies beyond it; below, where it stands on its twigs,
        /// there is none. Points as far apart as they look, and how far that is, in half breadths. <paramref name="flat"/>: how much lower than broad
        /// the whole crown is.
        /// </summary>
        public List<Vector4> Rim(float flat, int points)
        {
            const int Fine = 900;
            const float Low = -0.05f;
            float Step(Vector3 a, Vector3 b) => a.y < Low && b.y < Low ? 0 : new Vector2(b.x - a.x, flat * (b.y - a.y)).magnitude;
            float all = 0, gone = 0;
            Vector3 last = Outline(0);
            for (int k = 1; k <= Fine; k++)
            {
                Vector3 at = Outline(2 * Mathf.PI * k / Fine);
                all += Step(last, at);
                last = at;
            }

            float each = all / points;
            List<Vector4> on = new List<Vector4>(points);
            for (int k = 1; k <= Fine && on.Count < points; k++)
            {
                Vector3 at = Outline(2 * Mathf.PI * k / Fine);
                float step = Step(last, at);
                while (step > 0 && gone + step >= (on.Count + 0.5f) * each && on.Count < points)
                {
                    Vector3 p = Vector3.Lerp(last, at, ((on.Count + 0.5f) * each - gone) / step);
                    on.Add(new Vector4(p.x, p.y, p.z, each));
                }

                gone += step;
                last = at;
            }

            return on;
        }

        Vector3 Outline(float turn)
        {
            Vector3 way = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0), w = Round(way);
            float most = 0.35f, deep = 0, ww = w.sqrMagnitude;
            for (int k = 0; k < Pad.Lobe.Length; k++)
            {
                Vector3 lobe = Pad.Lobe[k];
                float far = Ends(Round(new Vector3(lobe.x, lobe.y, 0)), w, ww, Pad.Wide[k]);
                if (far <= most) continue;
                (most, deep) = (far, lobe.z);
            }

            return new Vector3(way.x * most, way.y * most, deep);
        }
    }
}
