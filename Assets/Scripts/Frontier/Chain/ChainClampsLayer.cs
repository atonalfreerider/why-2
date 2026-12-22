using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The hands on the necks: where a state, or whoever guards a strait, can close what others need, a ring of steel stands round the
    /// neck just over the thing it grows from: two arms with their hinge behind the wood, open to the front (ChCut.shader, CH_CLAMP).
    /// One for each thing, that of the strongest hand (<see cref="ChainHands"/>). At the first glance the seven that weigh most; with a
    /// pick those on what is lit; under "Power" the strongest there are, larger. They stand without names: the one the pointer is on, or
    /// that a finger has touched, closes a little, for it can, and beside it stands who holds it (ChainHandWords). When that state stops
    /// its trade, a ring is shut on every limb that was cut.
    /// </summary>
    public sealed class ChainClampsLayer : GraphLayer
    {
        public override int Order => 72;

        internal static ChainClampsLayer Now { get; private set; }

        /// <summary>Rings at the same time (as in ChCut.shader), how many at the first glance, and how many under "Power".</summary>
        const int Most = 16, AtRest = 7, Asked = 8;

        /// <summary>How bright they are at the first glance, with a pick or a stop, under "Power" and as the way that is closed, and with the pointer on them.</summary>
        const float Calm = 0.8f, Picked = 0.9f, Bright = 1.4f, Pointed = 1.7f;

        /// <summary>Half as wide as the smallest ring is drawn, label pixels; and how much larger that is under "Power", and where a hand shuts it.</summary>
        const float Least = 8.5f, Larger = 1.5f, Largest = 1.9f;

        /// <summary>No more of them than this for one holder under "Power", that all who hold something are seen.</summary>
        const int Each = 2;

        /// <summary>How near the pointer must come to one, and a finger, label pixels.</summary>
        const float Near = 15, NearUpright = 60;

        /// <summary>Seconds in which one that is pointed at closes a little and opens again, and how far; and how long it must have said who holds it before a click goes on to its thing, for a finger comes without pointing first.</summary>
        const float Nods = 1.3f, Nod = 0.55f, Read = 0.35f;

        static readonly int ClampsId = Shader.PropertyToID("_ChClamps"), LightId = Shader.PropertyToID("_Light");

        sealed class Clamp
        {
            public int Node = -1, Link = -1;
            public float At, On;
            public bool Wanted;

            /// <summary>How bright it is because one points at it, 0 to 1; seconds since that began, as long as it still moves.</summary>
            public float Lit, Since = Nods;
        }

        readonly Clamp[] clamps = new Clamp[Most];
        readonly Vector4[] tells = new Vector4[Most];
        readonly List<(int node, int link, float at)> want = new List<(int, int, float)>();
        readonly Dictionary<string, int> held = new Dictionary<string, int>();
        readonly HashSet<string> reasons = new HashSet<string>();
        ChainNet net;
        ChainHands hands;
        MeshRenderer mesh;
        (int Version, int Lens, ChainNet.Node Main, int Land, ChainShock Shock, int Moment) laid;
        bool asked;
        float large;

        /// <summary>The one that says who holds it, for how long, and for how long it had when the button or the finger came down; the one a finger has touched.</summary>
        Clamp over, touched;
        float overFor, before;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            net = ChainState.Net;
            Now = this;
            mesh = null;
            over = touched = null;
            if (net == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            hands = ChainHands.Now = new ChainHands(net);
            for (int i = 0; i < clamps.Length; i++)
            {
                Clamp c = clamps[i] = new Clamp();
                // it has no name of its own: what there is to say stands at the ring
                Pick pick = new Pick { Kind = "hand", Data = c, Stand = () => ChainRoot.ToWorld(On(c.Link, c.At)), Reach = () => 1.3f * ChainForm.Now.Thick(net.Links[c.Link]), Clicked = () => Touch(c) };
                FrontierPicks.Add(this, pick, Near, 0, float.PositiveInfinity, () => !ChainRoot.Upright && Stands(c), Mode.Why);
                FrontierPicks.Add(this, pick, NearUpright, 0, float.PositiveInfinity, () => ChainRoot.Upright && Stands(c), Mode.Why);
            }

            mesh = AddMesh("Hands", Build(), ChainStopLayer.Paint("CH_CLAMP", (int)RenderQueue.Geometry + 22, true));
            laid = default;
            asked = false;
            large = 1;
        }

        /// <summary>It is there to be pointed at. While something has stopped its story has the word.</summary>
        static bool Stands(Clamp c) => c.Node >= 0 && c.Wanted && c.On > 0.5f && ChainState.Shock == null;

        /// <summary>
        /// Two arms, each from the hinge (0) round to the front (1): how far round, the turn round the bar itself, how thick it still is there
        /// and how far beyond its end, for its ends are round; and which ring, which arm.
        /// </summary>
        static Mesh Build()
        {
            const int Round = 18, Sides = 10, Cap = 3;
            List<Vector4> at = new List<Vector4>();
            List<Vector2> of = new List<Vector2>();
            List<int> index = new List<int>();
            for (int k = 0; k < Most; k++)
            {
                for (int arm = -1; arm <= 1; arm += 2)
                {
                    for (int s = 0; s <= Round + Cap; s++)
                    {
                        float end = Mathf.Max(0, s - Round) / (float)Cap;
                        for (int c = 0; c < Sides; c++)
                        {
                            if (s < Round + Cap)
                            {
                                int a = at.Count, b = c + 1 < Sides ? a + 1 : a + 1 - Sides;
                                index.AddRange(new[] { a, a + Sides, b, b, a + Sides, b + Sides });
                            }

                            at.Add(new Vector4(Mathf.Min(1, s / (float)Round), c / (float)Sides, Mathf.Sqrt(Mathf.Max(0, 1 - end * end)), end));
                            of.Add(new Vector2(k, arm));
                        }
                    }
                }
            }

            List<Vector3> none = new List<Vector3>(at.Count);
            for (int i = 0; i < at.Count; i++) none.Add(Vector3.zero);
            Mesh m = new Mesh { name = "Chain hands" };
            m.SetVertices(none);
            m.SetUVs(0, at);
            m.SetUVs(1, of);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (mesh == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            if (ChainRoot.Shown <= 0.002f)
            {
                if (mesh.enabled) mesh.enabled = false;
                foreach (Clamp b in clamps) b.Node = b.Link = -1;
                asked = false;
                laid = default;
                Point();
                return;
            }

            // what they were chosen by
            (int, int, ChainNet.Node, int, ChainShock, int) now = (ChainRoot.Version, (int)FrontierState.Lens + (ChainScene.Before ? 16 : 0), ChainState.Main, ChainState.Land, ChainState.Shock, net.Now);
            if (!laid.Equals(now))
            {
                laid = now;
                Choose();
            }

            bool there = ChainRoot.Shown > 0.97f && ChainState.Settled01 >= 1, any = false;
            foreach (Clamp b in clamps) b.Wanted = false;
            foreach ((int node, int link, float at) in want)
            {
                Clamp has = null, free = null;
                foreach (Clamp b in clamps)
                {
                    if (b.Node == node && b.Link == link) has = b;
                    else if (b.Node < 0) free ??= b;
                }

                if (has == null && free != null && there)
                {
                    has = free;
                    (has.Node, has.Link, has.On) = (node, link, 0);
                }

                if (has == null) continue;
                has.Wanted = true;
                has.At = at;
            }

            Point();
            float light = ChainState.Shock != null ? Bright : asked ? Bright : ChainState.Main != null || ChainState.Land >= 0 ? Picked : Calm;
            for (int k = 0; k < Most; k++)
            {
                Clamp b = clamps[k];
                float on = 0;
                if (b.Node >= 0)
                {
                    b.On = Mathf.MoveTowards(b.On, b.Wanted && there ? 1 : 0, 2.4f * GraphTime.Delta);
                    b.Lit = Mathf.MoveTowards(b.Lit, b == over ? 1 : 0, 5 * GraphTime.Delta);
                    b.Since = Mathf.Min(Nods, b.Since + GraphTime.Delta);
                    on = Mathf.SmoothStep(0, 1, b.On) * Mathf.Lerp(light, Pointed, b.Lit);
                    // it shuts as the limb is cut, and opens as it grows together again
                    tells[k] = new Vector4(b.Link, b.At, on, Mathf.Max(ChainState.Rings(b.Node), Nod * Mathf.Sin(Mathf.PI * b.Since / Nods)));
                    if (b.On <= 0 && !b.Wanted) b.Node = b.Link = -1;
                }

                tells[k].z = on;
                any |= on > 0;
            }

            large = Mathf.MoveTowards(large, ChainState.Shock != null && !ChainState.Returning ? Largest : asked ? Larger : 1, 1.6f * GraphTime.Delta);
            if (mesh.enabled != any) mesh.enabled = any;
            if (any)
            {
                mesh.sharedMaterial.SetVectorArray(ClampsId, tells);
                mesh.sharedMaterial.SetFloat(LightId, Least * large);
            }
        }

        /// <summary>The ring of a way that is closed, by the thickest limb it stands on, and where; null: there is none.</summary>
        internal static (ChainNet.Link limb, float at) Closed(ChainStory s)
        {
            ChainNet.Link limb = null;
            foreach (ChainNet.Link l in s.Ways)
            {
                if (s.Through != null && l.From == s.Through && (limb == null || ChainForm.Now.Thick(l) > ChainForm.Now.Thick(limb))) limb = l;
            }

            return (limb, limb != null ? ChainHands.Neck(ChainForm.Now, limb, null, out _) : 0);
        }

        /// <summary>Where a place on a limb is this moment, 0 at who pays, 1 at who is paid.</summary>
        internal static Vector3 On(int link, float at)
        {
            float s = at * (ChainGpu.WaySteps - 1);
            int k = Mathf.Min((int)s, ChainGpu.WaySteps - 2);
            return Vector3.Lerp(ChainGpu.Now.Way(link, k), ChainGpu.Now.Way(link, k + 1), s - k);
        }

        void Choose()
        {
            want.Clear();
            bool today = net.Today && !ChainScene.Before, picks = ChainState.Main != null || ChainState.Land >= 0;
            asked = today && FrontierState.Lens == Lens.Power && !picks && ChainState.Shock == null;
            if (today && ChainState.Shock != null)
            {
                ChainStory s = ChainState.Story;
                foreach (ChainNet.Link l in s.Ways)
                {
                    // a way that is closed is the ring itself, on all that passes there
                    if (want.Count < Most && (s.Through != null ? l.From == s.Through : s.Middle.Contains(l.From) && hands.Closes(ChainState.Shock, l.From))) want.Add((s.Through != null ? s.Main.Index : l.from, l.Index, ChainHands.Neck(ChainForm.Now, l, null, out _)));
                }
            }
            else if (today && picks)
            {
                foreach (int i in hands.All)
                {
                    if (want.Count < Most && net.Nodes[i].Here && Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0) Hold(i, null);
                }
            }
            else if (today && (asked || FrontierState.Lens == Lens.People)) Weightiest();
        }

        /// <summary>Those that would cost most if they shut; under "Power" no two for the same reason and not too many of one holder.</summary>
        void Weightiest()
        {
            ChainSpots seen = Seen();
            held.Clear();
            reasons.Clear();
            foreach (int i in hands.Weightiest(ChainTree.Whole))
            {
                if (want.Count >= (asked ? Asked : AtRest)) return;
                ChainNet.Gate g = hands.Of(i);
                held.TryGetValue(g.by, out int has);
                if (asked && (has >= Each || reasons.Contains(g.by + g.what))) continue;
                int before = want.Count;
                Hold(i, seen);
                if (want.Count == before) continue;
                held[g.by] = has + 1;
                reasons.Add(g.by + g.what);
            }
        }

        void Hold(int node, ChainSpots seen)
        {
            (ChainNet.Link neck, float at) = ChainHands.NeckOf(ChainForm.Now, net.Nodes[node], seen);
            if (neck != null) want.Add((node, neck.Index, at));
        }

        /// <summary>The whole tree as the first view shows it.</summary>
        ChainSpots Seen()
        {
            ChainForm form = ChainForm.Now;
            ChainSpots places = new ChainSpots(net, ChainRoot.Opening(), ChainRoot.Free);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && ChainTreeLaw.Leaves(n) > 0) places.Thing(n, form.Of(n), 18);
            }

            return places;
        }

        // ---- the one that is pointed at

        /// <summary>A click on it, or a finger: who holds it; once one has read that, on to its thing.</summary>
        void Touch(Clamp c)
        {
            if (c == over && before > Read) FrontierState.Picked = ChainLayer.PickOf(net.Nodes[c.Node]);
            else touched = c;
        }

        /// <summary>One at a time says who holds it: the one the pointer is on, else the one touched last, until something else is.</summary>
        void Point()
        {
            Clamp at = FrontierPicks.Hovered?.Data as Clamp;
            if (at != touched && (FrontierPicks.Hovered != null || PointerInput.ReleasedThisFrame)) touched = null;
            at ??= touched;
            if (at != null && !Stands(at)) at = touched = null;
            overFor = at == over ? overFor + GraphTime.Delta : 0;
            if (PointerInput.PressedThisFrame) before = overFor;
            if (at != null && at != over && at.Since >= Nods) at.Since = 0;
            over = at;
        }

        /// <summary>Whose ring says who holds it, or null.</summary>
        internal ChainNet.Node Told => over != null ? net.Nodes[over.Node] : null;

        /// <summary>Where the rings that can be pointed at stand this moment, and half as wide as they are drawn, label pixels.</summary>
        internal void Rings(List<(ChainNet.Node of, Vector3 at, float half)> into)
        {
            foreach (Clamp c in clamps)
            {
                if (Stands(c)) into.Add((net.Nodes[c.Node], On(c.Link, c.At), Least * large));
            }
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh.GetComponent<MeshFilter>().sharedMesh);
        }
    }

    /// <summary>
    /// Who can close what others need: of each thing the strongest hand on it, how much of the thing that hand can stop, and the neck it
    /// lies on. By rule from the gates in the file.
    /// </summary>
    internal sealed class ChainHands
    {
        /// <summary>A hand that can stop less than this of what passes is none; nor is one that hardly shuts anything when it closes (what only costs more, or lasts some weeks).</summary>
        const float Holds = 0.3f, Shuts = 0.5f;

        /// <summary>Those of the file that is loaded.</summary>
        public static ChainHands Now;

        readonly ChainNet net;
        readonly ChainNet.Gate[] gates;
        readonly float[] holds;
        readonly List<int> all = new List<int>();

        public ChainHands(ChainNet net)
        {
            this.net = net;
            gates = new ChainNet.Gate[net.Nodes.Count];
            holds = new float[net.Nodes.Count];
            foreach (ChainNet.Gate g in net.Gates)
            {
                if (g.node < 0 || g.strength < Shuts) continue;
                float strong = g.strength * Reaches(g, net.Nodes[g.node]);
                if (strong <= holds[g.node]) continue;
                gates[g.node] = g;
                holds[g.node] = strong;
            }

            for (int i = 0; i < gates.Length; i++)
            {
                if (gates[i] != null && holds[i] >= Holds) all.Add(i);
                else gates[i] = null;
            }

            all.Sort((a, b) => holds[a] != holds[b] ? holds[b].CompareTo(holds[a]) : net.Nodes[b].usd.CompareTo(net.Nodes[a].usd));
        }

        /// <summary>The things a hand lies on, the strongest hand first.</summary>
        public IReadOnlyList<int> All => all;

        /// <summary>The strongest hand on a thing, or null.</summary>
        public ChainNet.Gate Of(int node) => gates[node];

        /// <summary>
        /// Those of a tree that would cost most if they shut, the first first: how much a hand can stop, how hard the thing is to go round,
        /// and how many leaves hang on it.
        /// </summary>
        public List<int> Weightiest(ChainTreeLaw tree)
        {
            float Weighs(int i) => holds[i] * net.Nodes[i].gate * Mathf.Sqrt((float)tree.Load[i]);
            List<int> of = new List<int>();
            foreach (int i in all)
            {
                if (net.Nodes[i].Here && tree.Grows[i]) of.Add(i);
            }

            of.Sort((a, b) => Weighs(b).CompareTo(Weighs(a)));
            return of;
        }

        /// <summary>
        /// Of all limbs that grow out of a thing the one its hand lies on, and where on it: the thickest that is a neck, and rather one
        /// that no leaves hide, where one knows how the tree is seen. Null: none is drawn.
        /// </summary>
        public static (ChainNet.Link limb, float at) NeckOf(ChainForm form, ChainNet.Node n, ChainSpots seen)
        {
            const float Hides = 0.15f;
            (ChainNet.Link limb, float at) best = default;
            float most = 0;
            foreach (ChainNet.Link l in n.Feeds)
            {
                float weighs = l.Moment == ChainState.Net.Now ? form.Thick(l) * (0.2f + l.Gate) : 0;
                if (weighs <= most) continue;
                float at = Neck(form, l, seen, out bool hidden);
                weighs *= hidden ? Hides : 1;
                if (weighs <= most) continue;
                most = weighs;
                best = (l, at);
            }

            return best;
        }

        /// <summary>
        /// Where on a limb the neck is, 0 at who pays, 1 at who is paid: the first place over the crown it has come out of, and, where one
        /// knows how the tree is seen, one that no leaves hide.
        /// </summary>
        public static float Neck(ChainForm form, ChainNet.Link l, ChainSpots seen, out bool hidden)
        {
            const float Over = 0.10f, Half = 9;
            hidden = false;
            Vector3[] way = form.WayOf(l);
            if (way == null) return 0.95f;
            ChainForm.Body b = form.Of(l.From);
            float swell = Mathf.Pow(Mathf.Max(b.Fibre, 1e-5f) / 0.002f, 0.55f), out_ = -1, first = 0;
            for (int s = way.Length - 1; s >= 0.55f * (way.Length - 1); s--)
            {
                Vector3 d = way[s] - b.At;
                bool inside = (d.x * d.x + d.z * d.z) / Mathf.Max(1e-8f, b.Broad * b.Broad) + d.y * d.y / Mathf.Max(1e-8f, b.Tall * b.Tall) < 1.05f;
                if (inside) out_ = -1;
                else if (out_ < 0) out_ = 0;
                else out_ += (way[s] - way[s + 1]).magnitude;
                if (out_ < Over * swell) continue;
                float t = Mathf.Min(s / (way.Length - 1f), 0.97f);
                if (seen == null || !seen.Hidden(way[s], Half)) return t;
                if (first <= 0) first = t;
            }

            hidden = seen != null;
            return first > 0 ? first : 0.8f;
        }

        /// <summary>It is this hand that has stopped it: a whole land stands still that holds it.</summary>
        public bool Closes(ChainShock shock, ChainNet.Node n) =>
            gates[n.Index] is ChainNet.Gate g && shock.Stops(n.Index) && shock.Stopped.Count > 1 && g.Zone >= 0 && g.Zone == n.Zone;

        /// <summary>
        /// How much of a thing the hand on it reaches: all of a firm in that land; of a trade spread over the world only a part; of what
        /// passes a strait as much as passes it. What is no hand but a price (a tariff, a subsidy, a rate of interest) reaches nothing.
        /// </summary>
        float Reaches(ChainNet.Gate g, ChainNet.Node n)
        {
            switch (g.kind)
            {
                case "strait":
                    return n.kind == "place" ? 1 : Mathf.Clamp01(5 * (Strait(g, n)?.need ?? 0));
                case "export control":
                    // of a trade spread over the world no more than its own firms make, or what is made with its ore
                    return n.Zone >= 0 ? 1 : 0.35f;
                case "sanction":
                    // whoever buys no more from one land shuts that land out: the neck of the thing itself stays open
                    return g.to == "all" ? n.Zone >= 0 ? 1 : 0.8f : n.Zone >= 0 && FrontierRoot.Land.ZoneOf(g.to) == n.Zone ? 1 : 0;
                case "licence":
                    // what a land asks of its own closes little of what the whole world does; what is shut out already loses nothing more
                    return n.Zone >= 0 ? g.Zone == n.Zone ? 1 : 0.6f : g.to == g.by ? 0.1f : 0.7f;
                default:
                    return 0;
            }
        }

        /// <summary>The limb through which a trade needs the strait a hand lies on; its need is the part that passes there. Null: nobody counted it.</summary>
        ChainNet.Link Strait(ChainNet.Gate g, ChainNet.Node n)
        {
            foreach (ChainNet.Link l in n.Needs)
            {
                if (l.From.kind != "place") continue;
                foreach (ChainNet.Gate o in net.Gates)
                {
                    if (o.node == l.from && o.by == g.by && o.kind == "strait") return l;
                }
            }

            return null;
        }

        /// <summary>Who holds it, in a few true words: "held by Taiwan", "Iran can stop a fifth of it".</summary>
        public string Said(int i)
        {
            ChainNet.Gate g = gates[i];
            ChainNet.Node n = net.Nodes[i];
            string by = ChainWords.StateOf(g.by), who = ChainWords.Titled(by), to = ChainWords.StateOf(g.to);
            // a trade of the whole world, of which it holds a part; or the very land that is kept out
            bool part = n.Zone < 0, own = g.Zone >= 0 && g.Zone == n.Zone, all = g.to == "all", against = !all && !own && FrontierRoot.Land.ZoneOf(g.to) == n.Zone && n.Zone >= 0;
            switch (g.kind)
            {
                case "strait":
                    return Strait(g, n) is ChainNet.Link l ? $"{who} can stop {ChainWords.PartOf(l.need)} of it" : $"{who} can close it";
                case "sanction":
                    // the file says out of what: "can shut any bank out of the dollar"
                    return g.what.StartsWith("can ", StringComparison.Ordinal) ? $"{who} {g.what}" : all ? $"{who} can shut anyone out" : $"{who} can shut {to} out";
                case "licence":
                    if (against) return $"shut out of {by}";
                    if (own) return $"needs a yes from {by}";
                    return part && !all && g.to != g.by ? $"{who} can shut some out" : $"a part needs a yes from {by}";
                default:
                    if (against) return $"{who} can shut it out";
                    return !all ? $"{who} can keep it from {to}" : part ? $"{who} can hold back a part of {(ChainWords.Many(n) ? "them" : "it")}" : $"held by {by}";
            }
        }
    }
}
