using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The moats on the whole tree: a cup of scales round the neck of a firm, right under its crown, a row for each year a rival with
    /// enough money would need. At rest they are quiet, and five have a word: the shallow ones at the very top, the deep ones of those
    /// who feed them. Asked "Who is hard to push out?" all of them step into full light, trades and goods too, and all else steps back.
    /// Nobody looked it up for years before today: there the cups fold away.
    /// </summary>
    public sealed class ChainMoatLayer : GraphLayer
    {
        public override int Order => 82;

        /// <summary>How high a year is on the whole tree, units of the stage: nearly three pixels of a wide screen, on one held upright a little more.</summary>
        internal static float Row => ChainRoot.Upright ? 0.0290f : 0.0225f;

        /// <summary>The same from near, where a crown has room to be broader than its cup is deep.</summary>
        internal const float Near = 0.019f;

        /// <summary>The most cups at once; how many trades and goods have one when one asks for them; from how many leaves on a thing is large enough.</summary>
        const int Most = 72, Trades = 24;

        const float Large = 0.9f;

        /// <summary>From how many pixels a row on there is anything to see of a cup (a screen 1080 high), and how many seconds everything has stood where it should before nothing is worked out any more.</summary>
        const float Fine = 1.2f, Enough = 3;

        const string Says = "The deeper the cup, the longer rivals need to get in.";

        /// <summary>Texels for a cup, as Why/ChMoat reads them.</summary>
        const int Texels = 5;

        static readonly int CupsId = Shader.PropertyToID("_MoCups");

        /// <summary>One thing with a moat, or with none, and how much is seen of it now.</summary>
        sealed class Cup
        {
            public ChainNet.Node Node;
            public ChainField.Moat Moat;
            public float Rows, Open, Lit;
            public bool Rest, Asked, Root;

            /// <summary>The thickest limb that comes in, and the direction it comes from.</summary>
            public int Limb = -1;

            public MoatForm Form;
            public Pick Pick;
        }

        ChainNet net;
        readonly List<Cup> cups = new List<Cup>();
        Cup[] of;
        Mesh mesh;
        Material wood;
        MeshRenderer drawn;
        Texture2D table;
        readonly Vector4[] texel = new Vector4[Most * Texels];
        int perCup, shown = -1, laid = -1;
        float size = 1, asks, still;
        (int version, int moment, Lens lens, ChainNet.Node main, ChainNet.Node pointed, int land, Scene scene, int more) was;
        ChainMoatNames names;

        /// <summary>Those who try to push out the one that is pointed at: their cups rise with its own.</summary>
        readonly HashSet<ChainNet.Node> tries = new HashSet<ChainNet.Node>();
        ChainNet.Node tried;

        static bool Small => SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            if (net == null || ChainField.Now == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            ChainMoatWords.Forget();
            of = new Cup[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (ChainField.Now.Of(n) is not ChainField.Moat m) continue;
                Cup c = new Cup { Node = n, Moat = m, Rows = ChainMoatWords.Rows(m), Root = ChainLeavesLayer.InGround(net, n.Index) };
                c.Rest = n.kind == "company" && m.IsDeep && ChainTreeLaw.Leaves(n) >= Large;
                c.Form.Kinds = ChainMoatWords.Code(m.kinds);
                c.Form.Seed = n.Index % 17 * 0.61f;
                c.Form.Side = -0.5f * Mathf.PI + (n.Index % 2 == 0 ? 1 : -1) * (0.55f + 0.45f * (n.Index * 7 % 10) / 10f);
                c.Pick = new Pick { Kind = ChainMoat.Kind, Id = n.id, Name = n.name, Data = n, Stand = () => ChainRoot.ToWorld(Vector3.Lerp(c.Form.Foot, c.Form.Rim, 0.45f)), Reach = () => 0.9f * c.Form.Wide };
                cups.Add(of[n.Index] = c);
                FrontierPicks.Add(this, c.Pick, 9, 0, float.PositiveInfinity, () => c.Open > 0.5f && ChainScene.Now == Scene.None && (!ChainRoot.Upright || FrontierState.Lens == Lens.Power || ChainState.Picked == c.Node), Mode.Why);
            }

            // what is asked of the lens: the firms at the top, whatever they stand on, the firms with a deep moat, and the largest of all else
            foreach (ChainNet.Node n in ChainMoatWords.Top(net)) of[n.Index].Asked = true;
            List<Cup> trades = cups.FindAll(c => c.Node.kind != "company" && c.Moat.Any && !c.Root);
            trades.Sort((a, b) => ChainTreeLaw.Leaves(b.Node).CompareTo(ChainTreeLaw.Leaves(a.Node)));
            for (int i = 0; i < trades.Count && i < Trades; i++) trades[i].Asked = true;
            foreach (Cup c in cups) c.Asked |= c.Node.kind == "company" && c.Moat.Any && ChainTreeLaw.Leaves(c.Node) >= Large;

            Mesh();
            table = new Texture2D(Most, Texels, TextureFormat.RGBAFloat, false, true) { name = "Chain cups", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            wood = new Material(Shader.Find("Why/ChMoat")) { name = "Chain cups" };
            wood.SetTexture(CupsId, table);
            drawn = AddMesh("Cups", mesh, wood);
            names = new ChainMoatNames(this, ctx, net, AddMesh);
            ChainMoat.Start(net);
            ChainWords.Before.Add(() => Asking && ChainState.Picked == null && ChainState.Land < 0 && ChainScene.Now == Scene.None ? ChainRoot.Upright ? askedTall ??= Sentence(true) : asked ??= Sentence(false) : null);
            // everything else steps back while one asks who is hard to push out
            ChainState.BodyLight.Add(n => Asking ? of[n.Index] != null && of[n.Index].Asked ? 0.62f : 0.40f : (float?)null);
            ChainState.StreamLight.Add(l => Asking ? 0.26f : (float?)null);
            if (FrontierMode.Words[(int)Mode.Why] is ModeWords words)
            {
                Func<string> leaf = words.Light;
                // while somebody points at a cup; else that line tells what a leaf is
                words.Light = () => First && FrontierPicks.Hovered?.Kind == ChainMoat.Kind ? Says : leaf?.Invoke();
            }
        }

        /// <summary>The whole tree of today as it is found, with nobody asking anything yet.</summary>
        static bool First => FrontierState.Lens == Lens.People && ChainState.Net != null && ChainState.Net.Today && ChainState.Picked == null && ChainState.Land < 0 && ChainState.Shock == null && ChainScene.Now == Scene.None;

        string asked, askedTall;

        /// <summary>What the sentence at the top is while one asks: what a cup means, and what they show today.</summary>
        static string Sentence(bool tall) => ChainMoatWords.Now is not string shows ? null : $"{Says}\n<b><color=#FFFFFF>{(tall ? shows : shows.Replace(". ", ".\n"))}</color></b>";

        /// <summary>One asks who is hard to push out, of today, and no scene has the stage.</summary>
        internal static bool Asking => FrontierState.Lens == Lens.Power && ChainState.Net != null && ChainState.Net.Today && ChainState.Shock == null && ChainScene.Now == Scene.None;

        /// <summary>For how long that has been asked, in seconds: the cups rise from the ground upward, and only then do names come.</summary>
        internal static float Asks => now != null ? now.asks : 0;

        /// <summary>The cup of a thing as it stands now, or null: the shape with all its rows, however many are seen.</summary>
        internal static MoatForm? FormOf(ChainNet.Node n) => now != null && now.of != null && n != null && now.of[n.Index] is Cup c && c.Open > 0 ? c.Form : (MoatForm?)null;

        /// <summary>The same if it is seen now.</summary>
        internal static MoatForm? Seen(int node) => now != null && now.of != null && now.of[node] is Cup c && c.Open > 0.5f ? c.Form : (MoatForm?)null;

        static ChainMoatLayer now;

        /// <summary>Where the names of cups stand on the whole tree just now, and their hairlines: for whoever else writes there (px from the lower left corner of the screen).</summary>
        public static IReadOnlyList<Rect> Written => now?.names?.Written ?? (IReadOnlyList<Rect>)Array.Empty<Rect>();

        public static IReadOnlyList<(Vector2 from, Vector2 to)> Lines => now?.names?.Lines ?? (IReadOnlyList<(Vector2, Vector2)>)Array.Empty<(Vector2, Vector2)>();

        /// <summary>Walls of so many rings and sides, one for each cup there may be.</summary>
        void Mesh()
        {
            int rings = Small ? 9 : 15, sides = Small ? 20 : 40;
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            for (int c = 0; c < Most; c++)
            {
                int first = at.Count;
                for (int r = 0; r < rings; r++)
                {
                    for (int s = 0; s <= sides; s++) at.Add(new Vector3(c, Mathf.Pow(r / (rings - 1f), 1.5f), s / (float)sides));
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = first + r * (sides + 1) + s, b = a + sides + 1;
                        index.Add(a);
                        index.Add(a + 1);
                        index.Add(b);
                        index.Add(a + 1);
                        index.Add(b + 1);
                        index.Add(b);
                    }
                }
            }

            perCup = index.Count / Most;
            mesh = new Mesh { name = "Chain cups", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            now = this;
        }

        static float Smooth(float a, float b, float x)
        {
            x = Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3 - 2 * x);
        }

        /// <summary>How far under the middle of a crown the rim of its cup is, if it is deep enough to reach up to there.</summary>
        internal static float Under(float lift, float tall, float reach, float grown) => Mathf.Min(0.9f * lift, tall * (0.34f + 0.16f * Smooth(0.25f, 0.8f, reach / Mathf.Max(1e-4f, grown))));

        /// <summary>
        /// Where the cup of a thing stands. Its rim is right under the crown; one that is not deep enough to reach down to where the wood
        /// meets stands there, round the twigs. A deeper one goes on down round the neck and leans as the limb does that it stands on.
        /// </summary>
        internal static MoatForm Lay(int i, in MoatForm like, float rows, bool root, int limb, float size, out float sink)
        {
            ChainGpu g = ChainGpu.Now;
            MoatForm f = like;
            float grown = g.Leaf[i] / Mathf.Max(1e-6f, ChainTree.Whole.Leaf);
            f.Row = Row * grown * size;
            f.Rows = rows;
            Vector3 at = g.At[i], foot = g.Foot[i];
            float lift = Mathf.Max(1e-4f, at.y - foot.y), high = lift - Under(lift, g.Tall[i], g.Reach[i], grown);
            float up = Mathf.Min(f.Deep, high);
            sink = f.Deep - up;
            f.Wide = MoatForm.Broad(0.92f * g.Reach[i] * up / high, rows, f.Row);
            // the knot of a root is a stone, no neck
            f.Neck = Mathf.Clamp((root ? 0.4f : 1.12f * (1 - 0.62f * ChainState.Net.Nodes[i].gate)) * g.Knot[i], 0.0045f * grown, (root ? 0.35f : 0.8f) * f.Wide);
            Vector3 rim = foot + (at - foot) * (up / lift), axis = Vector3.up;
            if (!root && limb >= 0 && sink > 0)
            {
                Vector3 from = foot - Down(limb, sink + 0.4f * f.Deep);
                axis += (ChainState.Net.Nodes[i].kind == "company" ? 0.75f : 0.30f) * from.normalized;
                axis.z = 0;
                axis = axis.normalized;
            }

            f.Up = axis;
            f.Foot = rim - axis * f.Deep;
            return f;
        }

        /// <summary>The place on a limb so far down from who pays.</summary>
        static Vector3 Down(int limb, float far)
        {
            ChainGpu g = ChainGpu.Now;
            Vector3 last = g.Way(limb, 0);
            for (int s = 1; s < ChainGpu.WaySteps; s++)
            {
                Vector3 p = g.Way(limb, s);
                float step = (p - last).magnitude;
                if (step >= far) return Vector3.Lerp(last, p, far / Mathf.Max(1e-6f, step));
                far -= step;
                last = p;
            }

            return last;
        }

        /// <summary>The thickest limb of each thing, for the year and the shape shown.</summary>
        void Limbs()
        {
            laid = ChainRoot.Version;
            foreach (Cup c in cups)
            {
                c.Limb = -1;
                float most = 0;
                foreach (ChainNet.Link l in c.Node.Needs)
                {
                    float thick = l.Moment == net.Now ? ChainForm.Now.Thick(l) : 0;
                    if (thick <= most) continue;
                    most = thick;
                    c.Limb = l.Index;
                }
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (of == null || ChainGpu.Now == null) return;
            if (ChainRoot.Shown <= 0.002f || !(ChainForm.Now is ChainTree) || ChainTree.Whole == null)
            {
                names.Hide(ctx);
                return;
            }

            if (laid != ChainRoot.Version) Limbs();
            float dt = GraphTime.Delta, fine = Row * ChainRoot.PixelsAtOne / Mathf.Max(1e-3f, ChainRoot.Distance * LabelSystem.UiScale);
            bool asking = Asking, today = net.Today, picked = ChainState.Main != null || ChainState.Land >= 0;
            // a finger points at nothing: there the first touch picks
            ChainNet.Node pointed = asking || First ? FrontierPicks.Hovered?.Data as ChainNet.Node : null;
            asks = asking ? asks + dt : 0;
            if (pointed != tried)
            {
                tried = pointed;
                tries.Clear();
                foreach ((_, ChainNet.Node node) in ChainField.Now.Of(pointed)?.Against ?? Array.Empty<(string, ChainNet.Node)>())
                {
                    if (node != null) tries.Add(node);
                }
            }

            if (Rested(pointed, fine, dt))
            {
                names.Tick(ctx, rig, true);
                return;
            }

            float near = 1 - Mathf.Exp(-3f * dt), quick = 1 - Mathf.Exp(-10f * dt);
            // what one thing stands on is drawn close together: there they are smaller, all of them
            size = Mathf.Lerp(size, picked ? 0.55f : 1, near);
            int n = 0;
            foreach (Cup c in cups)
            {
                int i = c.Node.Index;
                bool own = ChainState.Main == c.Node, over = pointed == c.Node, against = tries.Count > 0 && tries.Contains(c.Node), told = !picked && ((List<ChainNet.Node>)ChainMoatWords.Told).Contains(c.Node);
                // with a thing its chain: whoever stands in that shows how hard it is to push out
                bool lit = picked && Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0, asked = asking && !picked && c.Asked && asks > 0.05f * c.Node.level;
                bool there = today && c.Moat.Any && c.Node.Here && fine > Fine && ChainState.Shock == null && (c.Rest || told || own || over || against || lit || asked);
                // a new cup waits until the wood it sits round has come (by 0.8 of a change all new wood has, ChainSap), and one that goes is
                // gone before its wood moves far
                there &= c.Open > 0 || ChainState.Settled01 >= 0.8f;
                c.Open = Mathf.MoveTowards(c.Open, there ? 1 : 0, dt / (over || against ? 0.3f : there ? 0.45f : today ? 0.6f : 0.25f));
                if (c.Open <= 0)
                {
                    c.Lit = 0;
                    ChainGpu.Now.More[i].x = 0;
                    continue;
                }

                c.Lit = Mathf.Lerp(c.Lit, own || over ? 1 : told ? 0.85f : asked ? 0.72f : lit || against ? 0.42f : 0, over || against ? quick : near);
                // seen from near it has all its rows; that cup stands before this one, which leaves only its neck to the wood
                float near01 = ChainMoatStage.Now != null && ChainMoatStage.Now.Node == c.Node ? ChainMoatStage.Now.Open : 0;
                float grown = Mathf.Clamp01(ChainRoot.Shown * 2.2f - 1.2f * c.Node.level / 14 - 0.12f) * c.Open, rows = Mathf.Min(c.Rows, ChainMoatWords.Most);
                c.Form = Lay(i, c.Form, rows, c.Root, c.Limb, size, out float sink);
                float open = grown * grown * (3 - 2 * grown);
                ChainGpu.Now.More[i].x = sink * open;
                if (open <= 0.02f || near01 > 0.5f || n >= Most) continue;
                Vector4 a = c.Form.Foot, b = c.Form.Up;
                float stands = picked ? Mathf.Clamp01((ChainState.Glow[i] - 0.085f) / 0.8f) : 1, quiet = 0.52f * (c.Node.chain == 0 ? 1 : 0.8f) * (c.Root ? 0.7f : 1);
                float light = Mathf.Lerp(1.05f * quiet, 1.9f, c.Lit) * Mathf.Lerp(0.2f, 1, stands), rim = Mathf.Lerp(0.95f * quiet, 0.95f, c.Lit) * Mathf.Lerp(0.15f, 1, stands);
                // seen from so far a bite is only a sign: this one gets shallower
                float worn = c.Moat.trend < 0 ? rows >= 3 ? 1.4f : 0.45f : 0;
                a.w = c.Form.Row;
                b.w = rows * open;
                texel[n] = a;
                texel[Most + n] = b;
                texel[2 * Most + n] = new Vector4(c.Form.Wide * Mathf.Lerp(0.35f, 1, open), c.Form.Neck, c.Form.Kinds, worn * open);
                texel[3 * Most + n] = new Vector4(c.Form.Side, c.Form.Seed, light, rim);
                texel[4 * Most + n] = new Vector4(i, picked ? 0.8f * (1 - stands) : 0, 0, 0);
                n++;
            }

            if (n != shown)
            {
                shown = n;
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * perCup), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                drawn.enabled = n > 0;
            }

            if (n > 0)
            {
                table.SetPixelData(texel, 0);
                table.Apply(false, false);
            }

            names.Tick(ctx, rig, false);
        }

        /// <summary>Nothing has changed for a while and the tree stands still: every cup is what it should be.</summary>
        bool Rested(ChainNet.Node pointed, float fine, float dt)
        {
            (int, int, Lens, ChainNet.Node, ChainNet.Node, int, Scene, int) now = (ChainRoot.Version, net.Now, FrontierState.Lens, ChainState.Main, pointed, ChainState.Land, ChainScene.Now, (ChainState.Shock != null ? 1 : 0) + (fine > Fine ? 2 : 0));
            float near = ChainMoatStage.Now != null ? ChainMoatStage.Now.Open : 0;
            bool same = now == was && ChainRoot.Shown > 0.999f && ChainState.Settled01 >= 1 && !ChainForm.Now.Busy && (near <= 0 || near >= 1);
            was = now;
            still = same ? still + dt : 0;
            return still > Enough;
        }

        void OnDestroy()
        {
            if (now == this) now = null;
            names?.Clear();
            if (mesh) Destroy(mesh);
            if (table) Destroy(table);
        }
    }
}
