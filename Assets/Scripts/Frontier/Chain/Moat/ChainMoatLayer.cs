using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The moats on the whole tree: rings round a crown, one for each year a rival with enough money would need (<see cref="MoatRings"/>).
    /// At rest they are thin and quiet, and five have a word: the shallow ones at the very top, the deep ones of those who feed them.
    /// Asked "Who is hard to push out?" all of them step into full light, trades and goods too, and all else steps back. Nobody looked it
    /// up for years before today: there the rings draw in.
    /// </summary>
    public sealed class ChainMoatLayer : GraphLayer
    {
        public override int Order => 82;

        /// <summary>From one ring to the next on the whole tree, units of the stage: some three pixels of a wide screen, on one held upright a little more.</summary>
        internal static float Row => ChainRoot.Upright ? 0.0290f : 0.0225f;

        /// <summary>The most panels round a ring here, and the most rings of all things together.</summary>
        const int Panels = 16, MostRings = 1100;

        /// <summary>How many trades and goods have rings when one asks for them; from how many leaves on a thing is large enough.</summary>
        const int Trades = 24;

        const float Large = 0.9f;

        /// <summary>From how many pixels a ring on there is anything to see of them (a screen 1080 high), and how many seconds everything has stood where it should before nothing is worked out any more.</summary>
        const float Fine = 1.2f, Enough = 3;

        const string Says = "The more rings, the longer rivals need to get in.";

        /// <summary>One thing with a moat, or with none, and how much is seen of it now.</summary>
        sealed class Ringed
        {
            public ChainNet.Node Node;
            public ChainField.Moat Moat;
            public float Rows, Open, Lit;
            public bool Asked, Root;

            public MoatRings.Shape Form;
            public Pick Pick;
        }

        ChainNet net;
        readonly List<Ringed> ringed = new List<Ringed>();
        Ringed[] of;
        MoatRings drawn;
        float size = 1, asks, still;
        (int version, int moment, Lens lens, ChainNet.Node main, ChainNet.Node pointed, int land, Scene scene, int more) was;
        ChainMoatNames names;

        /// <summary>Those who try to push out the one that is pointed at: their rings rise with its own.</summary>
        readonly HashSet<ChainNet.Node> tries = new HashSet<ChainNet.Node>();
        ChainNet.Node tried;

        static bool Small => SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            if (net == null || ChainField.Now == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            ChainMoatWords.Forget();
            of = new Ringed[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (ChainField.Now.Of(n) is not ChainField.Moat m) continue;
                Ringed c = new Ringed { Node = n, Moat = m, Rows = ChainMoatWords.Rows(m), Root = ChainLeavesLayer.InGround(net, n.Index) };
                // the count is right: as many rings as years, the half of one for half a year
                float all = MoatRings.Rings(c.Rows), seen = all - (all - c.Rows > 0.25f ? 0.5f : 0);
                if (Mathf.Abs(seen - c.Rows) > 0.01f) Debug.LogError($"[Why] {n.id} has a moat of {c.Rows} years and {seen} rings");
                c.Pick = new Pick
                {
                    Kind = ChainMoat.Kind, Id = n.id, Name = n.name, Data = n, Reach = () => 0.5f * (MoatRings.Outer(c.Form) - c.Form.Inner) + c.Form.Step, Named = () => ChainLayer.Quiet(n.Index),
                    Stand = () => ChainRoot.ToWorld(MoatRings.Place(c.Form, 0.5f * (MoatRings.Rings(c.Form.Years) - 1), -0.5f * Mathf.PI))
                };
                c.Form = new MoatRings.Shape
                {
                    Years = c.Rows, Kinds = ChainMoatWords.Code(m.kinds), Seed = n.Index % 17 * 0.61f, Count = -100, Worn = MoatRings.Bite(m), Loose = m.trend < 0 ? 1 : 0,
                    Side = -0.5f * Mathf.PI + (n.Index % 2 == 0 ? 1 : -1) * (0.3f + 0.4f * (n.Index * 7 % 10) / 10f)
                };
                ringed.Add(of[n.Index] = c);
                FrontierPicks.Add(this, c.Pick, 9, 0, float.PositiveInfinity, () => c.Open > 0.5f && ChainScene.Now == Scene.None && (!ChainRoot.Upright || FrontierState.Lens == Lens.Power || ChainState.Picked == c.Node), Mode.Why);
            }

            // what is asked of the lens: the firms at the top, whatever they stand on, the firms with a deep moat, and the largest of all else
            foreach (ChainNet.Node n in ChainMoatWords.Top(net)) of[n.Index].Asked = true;
            List<Ringed> trades = ringed.FindAll(c => c.Node.kind != "company" && c.Moat.Any && !c.Root);
            trades.Sort((a, b) => ChainTreeLaw.Leaves(b.Node).CompareTo(ChainTreeLaw.Leaves(a.Node)));
            for (int i = 0; i < trades.Count && i < Trades; i++) trades[i].Asked = true;
            foreach (Ringed c in ringed) c.Asked |= c.Node.kind == "company" && c.Moat.Any && ChainTreeLaw.Leaves(c.Node) >= Large;

            int ringsAsked = 0;
            foreach (Ringed c in ringed) ringsAsked += c.Asked && c.Moat.Any ? MoatRings.Rings(c.Rows) : 0;
            if (ringsAsked > MostRings) Debug.LogError($"[Why] the moats ask for {ringsAsked} rings, and there is room for {MostRings}");
            drawn = new MoatRings(transform, "Rings", Panels, MostRings);
            now = this;
            names = new ChainMoatNames(this, ctx, net, AddMesh);
            ChainMoat.Start(net);
            ChainWords.Before.Add(() => Asking && ChainState.Picked == null && ChainState.Land < 0 && ChainScene.Now == Scene.None ? ChainRoot.Upright ? askedTall ??= Sentence(true) : asked ??= Sentence(false) : null);
            // everything else steps back while one asks who is hard to push out
            ChainState.BodyLight.Add(n => Asking ? of[n.Index] != null && of[n.Index].Asked ? 0.62f : 0.40f : (float?)null);
            ChainState.StreamLight.Add(l => Asking ? 0.26f : (float?)null);
            if (FrontierMode.Words[(int)Mode.Why] is ModeWords words)
            {
                Func<string> leaf = words.Light;
                // while somebody points at rings; else that line tells what a leaf is
                words.Light = () => First && FrontierPicks.Hovered?.Kind == ChainMoat.Kind ? Says : leaf?.Invoke();
            }
        }

        /// <summary>The whole tree of today as it is found, with nobody asking anything yet.</summary>
        static bool First => FrontierState.Lens == Lens.People && ChainState.Net != null && ChainState.Net.Today && ChainState.Picked == null && ChainState.Land < 0 && ChainState.Shock == null && ChainScene.Now == Scene.None;

        string asked, askedTall;

        /// <summary>What the sentence at the top is while one asks: what a ring means, and what they show today.</summary>
        static string Sentence(bool tall) => ChainMoatWords.Now is not string shows ? null : $"{Says}\n<b><cspace=-0.04em><color=#FFFFFF>{(tall ? shows : shows.Replace(". ", ".\n"))}</color></cspace></b>";

        /// <summary>One asks who is hard to push out, of today, and no scene has the stage.</summary>
        internal static bool Asking => FrontierState.Lens == Lens.Power && ChainState.Net != null && ChainState.Net.Today && ChainState.Shock == null && ChainScene.Now == Scene.None;

        /// <summary>For how long that has been asked, in seconds: the rings spread from the ground upward, and only then do names come.</summary>
        internal static float Asks => now != null ? now.asks : 0;

        /// <summary>The rings of a thing as they lie now, or null: all of them, however many have come.</summary>
        internal static MoatRings.Shape? FormOf(ChainNet.Node n) => now != null && now.of != null && n != null && now.of[n.Index] is Ringed c && c.Open > 0 && c.Moat.Any ? c.Form : (MoatRings.Shape?)null;

        /// <summary>The same if they are seen now.</summary>
        internal static MoatRings.Shape? Seen(int node) => now != null && now.of != null && now.of[node] is Ringed c && c.Open > 0.5f && c.Moat.Any ? c.Form : (MoatRings.Shape?)null;

        static ChainMoatLayer now;

        /// <summary>Where the names of moats stand on the whole tree just now, and their hairlines: for whoever else writes there (px from the lower left corner of the screen).</summary>
        public static IReadOnlyList<Rect> Written => now?.names?.Written ?? (IReadOnlyList<Rect>)Array.Empty<Rect>();

        public static IReadOnlyList<(Vector2 from, Vector2 to)> Lines => now?.names?.Lines ?? (IReadOnlyList<(Vector2, Vector2)>)Array.Empty<(Vector2, Vector2)>();

        /// <summary>
        /// Where the rings of a thing lie: round its crown, in the plane of its rim. The crown is tipped toward who looks
        /// (<see cref="ChainPad"/>), and they are tipped with it: the tree is seen nearly from the side, where level rings would be lines.
        /// </summary>
        static MoatRings.Shape Lay(int i, in MoatRings.Shape like, float size)
        {
            ChainGpu g = ChainGpu.Now;
            MoatRings.Shape f = like;
            float grown = g.Leaf[i] / Mathf.Max(1e-6f, ChainTree.Whole.Leaf), reach = Mathf.Max(1e-4f, g.Reach[i]), tall = g.Tall[i];
            f.Step = Row * grown * size;
            f.Broad = 0.66f * f.Step;
            f.Thick = 0.34f * f.Step;
            // the rim of the shell, and the slope of its plane (ChainPad.Dish)
            f.Middle = g.At[i] + Vector3.up * ((ChainPad.Middle + ChainPad.Hollow) * tall);
            f.Rise = Mathf.Min(0.42f, ChainPad.Tip / ChainPad.Deep * tall / reach);
            f.Inner = 1.05f * reach + 0.5f * f.Step;
            return f;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (of == null || ChainGpu.Now == null) return;
            if (ChainRoot.Shown <= 0.002f || !(ChainForm.Now is ChainTree) || ChainTree.Whole == null)
            {
                names.Hide(ctx);
                drawn.Shown = false;
                return;
            }

            drawn.Shown = true;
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
            drawn.Clear();
            foreach (Ringed c in ringed)
            {
                int i = c.Node.Index;
                bool own = ChainState.Main == c.Node, over = pointed == c.Node, against = tries.Count > 0 && tries.Contains(c.Node), told = !picked && ((List<ChainNet.Node>)ChainMoatWords.Told).Contains(c.Node);
                // with a thing its chain: whoever stands in that shows how hard it is to push out
                bool lit = picked && Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0, asked = asking && !picked && c.Asked && asks > 0.05f * c.Node.level;
                bool there = today && c.Moat.Any && c.Node.Here && fine > Fine && ChainState.Shock == null && (told || own || over || against || lit || asked);
                // new rings wait until the crown they lie round has come (by 0.8 of a change all new wood has, ChainSap), and one that goes is
                // gone before its wood moves far
                there &= c.Open > 0 || ChainState.Settled01 >= 0.8f;
                c.Open = Mathf.MoveTowards(c.Open, there ? 1 : 0, dt / (over || against ? 0.3f : there ? 0.45f : today ? 0.6f : 0.25f));
                if (c.Open <= 0)
                {
                    c.Lit = 0;
                    continue;
                }

                // asked, those who are named stand out; the others are only there, so that each ring can still be told apart
                c.Lit = Mathf.Lerp(c.Lit, own || over ? 1 : asked ? names.Speaks(c.Node) ? 0.86f : 0.1f : told ? 0.45f : lit || against ? 0.42f : 0, over || against ? quick : near);
                // seen from near they are drawn there
                float near01 = ChainMoatStage.Now != null && ChainMoatStage.Now.Node == c.Node ? ChainMoatStage.Now.Open : 0;
                float grown = Mathf.Clamp01(ChainRoot.Shown * 2.2f - 1.2f * c.Node.level / 14 - 0.12f) * c.Open;
                c.Form = Lay(i, c.Form, size);
                float open = grown * grown * (3 - 2 * grown);
                if (open <= 0.02f || near01 > 0.5f) continue;
                float stands = picked ? Mathf.Clamp01((ChainState.Glow[i] - 0.085f) / 0.8f) : 1, quiet = (c.Node.chain == 0 ? 1 : 0.8f) * (c.Root ? 0.6f : 1);
                c.Form.Light = Mathf.Lerp(0.45f * quiet, 1.7f, c.Lit) * Mathf.Lerp(0.2f, 1, stands) * (asked && !own && !over ? Mathf.Lerp(0.5f, 1, c.Lit) : 1);
                // at rest they are thin lines round the crowns, broad only where one is asked about
                c.Form.Broad = Mathf.Lerp(0.26f, 0.56f, c.Lit) * c.Form.Step;
                c.Form.Thick = Mathf.Lerp(0.18f, 0.34f, c.Lit) * c.Form.Step;
                c.Form.Open = open;
                drawn.Add(c.Form);
            }

            drawn.Draw();
            names.Tick(ctx, rig, false);
        }

        /// <summary>Nothing has changed for a while and the tree stands still: all rings are what they should be.</summary>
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
            drawn?.Dispose();
        }
    }
}
