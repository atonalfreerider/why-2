using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the names of the Why mode say and how much each of them matters. Any part of the mode may ask; the names' own layer
    /// finds them their places (<see cref="ChainNamesLayer"/>). Main thread.
    /// </summary>
    public static class ChainNames
    {
        /// <summary>From here on a name is always there, whatever is lit, and before all others.</summary>
        public const float Always = 10000;

        internal static string[] Lines { get; private set; } = Array.Empty<string>();

        internal static float[] Ranks { get; private set; } = Array.Empty<float>();

        internal static int Version { get; private set; }

        internal static void Reset(int nodes)
        {
            Lines = new string[nodes];
            Ranks = new float[nodes];
            Array.Fill(Ranks, float.NaN);
            Version++;
        }

        /// <summary>A second, smaller line under a name ("held by Taiwan"); null takes it away.</summary>
        public static void Under(int node, string line)
        {
            if (Lines[node] == line) return;
            Lines[node] = line;
            Version++;
        }

        /// <summary>How much a name matters: 0 for never, <see cref="Always"/> and above for always, NaN as the form weighs it.</summary>
        public static void Rank(int node, float rank)
        {
            if (Ranks[node].Equals(rank)) return;
            Ranks[node] = rank;
            Version++;
        }

        /// <summary>Takes back all that was asked.</summary>
        public static void Clear()
        {
            Array.Clear(Lines, 0, Lines.Length);
            Array.Fill(Ranks, float.NaN);
            Version++;
        }
    }

    /// <summary>
    /// The names in the tree: at the first glance the few that tell the story, more on the way in; with a pick, or when something
    /// stops, those that are lit. A name stands just over its own crown, else beside it, a root's under it; never on wood or leaves
    /// that shine, never nearer to another thing than to its own. With a pick, where all that is lit must be told, and at rest for the
    /// few that tell the story, one may stand a little way off with a hairline back. Of the others at rest one that finds no place is
    /// left out, and the next has its turn.
    /// </summary>
    public sealed class ChainNamesLayer : GraphLayer
    {
        /// <summary>The name of the picked one (null: nothing is picked): what stands under it asks where it is.</summary>
        internal static LabelSpec PickedName { get; private set; }

        public override int Order => 80;

        /// <summary>Names at the first glance, how many more each time the camera comes twice as near, and how many fewer twice as far; some stay.</summary>
        const int Far = 14, FarUpright = 12, More = 11, Fewer = 6, Least = 3;

        /// <summary>Letters, px of a screen 1080 high: a name, and the picked one; on an upright screen all are a little larger.</summary>
        const float Size = 16.5f, Main = 21, Upright = 1.06f;

        /// <summary>Seconds between two looks for places while something moves, and how long they go on when it rests: until all lights are as they will stay.</summary>
        const float Every = 0.15f, Linger = 0.9f;

        /// <summary>Seconds the tree stands before its names come: the wood has grown then, and the clock behind it is gone.</summary>
        const float Stand = 0.5f;

        /// <summary>A name is there once its thing has come so far to where it will stand, 0 to 1, and has so much of its light: the lowest first, as they grow.</summary>
        const float Arrived = 0.9f, Bright = 0.33f;

        /// <summary>So often they look for places while all is on its way: what will be does not change while it comes.</summary>
        const int Rounds = 7;

        /// <summary>A name keeps its place unless another is better by so much: while the picture moves, and when it has come to rest.</summary>
        const float Keep = 0.35f, Settle = 0.07f;

        /// <summary>
        /// The places tried, the best first: which way the words run from there (-1: they end there), parts of the half breadth and
        /// height of its leaves and px from their middle; whether the words stand over (1) or under (-1) that place; what it costs.
        /// </summary>
        static readonly (int side, float w, float h, float x, float y, int up, float cost)[] Places =
        {
            (0, 0, 1, 0, 3, 1, 0), (0, -0.4f, 0.92f, 0, 3, 1, 0.04f), (0, 0.4f, 0.92f, 0, 3, 1, 0.04f), (1, 0.05f, 1, 0, 3, 1, 0.08f), (-1, -0.05f, 1, 0, 3, 1, 0.08f),
            (1, 1, 0, 10, 0, 0, 0.16f), (-1, -1, 0, -10, 0, 0, 0.16f), (1, 0.8f, 0.6f, 11, 0, 1, 0.14f), (-1, -0.8f, 0.6f, -11, 0, 1, 0.14f), (1, 0.8f, -0.6f, 11, 0, -1, 0.22f), (-1, -0.8f, -0.6f, -11, 0, -1, 0.22f),
            (0, 0, 1, 0, 13, 1, 0.14f), (0, 0, -1, 0, -3, -1, 0.30f), (1, 1, 0, 20, 0, 0, 0.30f), (-1, -1, 0, -20, 0, 0, 0.30f), (1, 1, 0, 14, 12, 0, 0.30f), (-1, -1, 0, -14, 12, 0, 0.30f),
            (1, 0.05f, 1, 4, 13, 1, 0.20f), (-1, -0.05f, 1, -4, 13, 1, 0.20f)
        };

        const int Under = 12, Away = 100;

        /// <summary>From here on a place is no good, and from here on, among what is lit, not good enough to let others choose before.</summary>
        const float Poor = 0.72f, Bad = 0.55f;

        /// <summary>The names over this rank tell the story: at rest too they may stand a little way off, with a line, where it is crowded; and the very first are never left out.</summary>
        const float First = 986.5f, Story = 994.5f;

        /// <summary>
        /// Where one goes far out the names fade while the tree grows narrower from the first to the second breadth, px of a screen 1080
        /// high; the picked one's goes last. The clock and its stars have the screen from there on.
        /// </summary>
        const float Small = 420, Smaller = 300, Smallest = 260;

        /// <summary>So many things make a full tree: from afar what is small in the middle of its crown has no name there, but for those that tell the story.</summary>
        const int Full = 80;

        /// <summary>Px kept clear over and under a name, a little more than the label system itself asks for, and at its ends: two in a row are not one.</summary>
        const float Air = 4.3f, Ends = 9;

        /// <summary>So near to its middle a small crown is pointed at, px: the button keeps off that.</summary>
        const float Reached = 14;

        /// <summary>So far a name glides to another place, px.</summary>
        const float Leap = 70;

        sealed class Name
        {
            public LabelSpec Spec;
            public int Of, Place = -1;
            public float Rank, Line;
            public bool Want, Root;

            /// <summary>It found only a bad place among what is lit: it looks before the others from now on.</summary>
            public bool Hard;

            /// <summary>What it says in one row, and broken in two (null: it is short), each with what someone wrote under it; how broad and how high that is (em).</summary>
            public readonly string[] Says = new string[2];
            public readonly float[] Em = new float[2], High = new float[2];

            /// <summary>Which of the two it shows.</summary>
            public int Rows;

            /// <summary>The middle of its leaves on the screen, half their breadth and height; where the words begin or end from there; and the same without gliding: px.</summary>
            public Vector2 Middle, Half, At, Goal;

            /// <summary>How far over the middle of its leaves the ground is, px.</summary>
            public float Soil;

            /// <summary>The room it took on the screen, px.</summary>
            public Rect Takes;
        }

        ChainNet net;
        Name[] names;
        readonly List<Name> order = new List<Name>();
        readonly List<Rect> taken = new List<Rect>();
        readonly List<(Vector2 a, Vector2 b)> leads = new List<(Vector2, Vector2)>();
        static readonly Comparison<Name> ByRank = (a, b) =>
        {
            if (a.Hard != b.Hard && a.Rank < ChainNames.Always && b.Rank < ChainNames.Always) return a.Hard ? -1 : 1;
            return b.Rank != a.Rank ? b.Rank.CompareTo(a.Rank) : a.Of.CompareTo(b.Of);
        };

        LabelSystem labels;
        int laid = -1, asked = -1, moved = -1, rounds;

        /// <summary>The room the button of the picked one takes under its name, as last told (ChainReasons.StopRoom).</summary>
        Vector3 room;
        float shown, stood, look, turned, late, keep, unit = 1, strong = 1, strongest = 1;
        bool full, stopped, anew, driven;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            net = ChainState.Net;
            if (net == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            ChainNames.Reset(net.Nodes.Count);
            names = new Name[net.Nodes.Count];
            List<LabelSpec> specs = new List<LabelSpec>();
            for (int i = 0; i < names.Length; i++)
            {
                ChainNet.Node node = net.Nodes[i];
                Name name = names[i] = new Name { Of = i };
                name.Spec = new LabelSpec
                {
                    Priority = 100, Text = node.Brief, Fixed = true, Hidden = true, OnTop = true, Undimmed = true, Candidates = false, SizePx = Size, Align = TextAlignmentOptions.Center,
                    Color = Color.Lerp(Color.white, node.Tint, 0.07f),
                    OnClick = () => Choose(node.id)
                };
                specs.Add(name.Spec);
                order.Add(name);
            }

            labels = ctx.Labels;
            labels.Replace(this, specs);
            Round();
            hairs = new ChainHairs((mesh, paint) => AddMesh("Hairlines", mesh, paint));
        }

        void OnDestroy() => hairs?.Destroy();

        /// <summary>A click on a name picks what it names.</summary>
        static void Choose(string id)
        {
            if (FrontierPicks.Twin(new Pick { Id = id }, Mode.Why) is Pick p) FrontierState.Picked = p;
        }

        // ---- what they say

        float Weight(int of) => !net.Nodes[of].Here ? -1 : float.IsNaN(ChainNames.Ranks[of]) ? ChainForm.Now.Weight(net.Nodes[of]) : ChainNames.Ranks[of];

        /// <summary>The short form at a glance, the whole one when its chain is lit, in one row or two, and under it what someone wrote there.</summary>
        void Write()
        {
            float large = ChainRoot.Upright ? Upright : 1;
            for (int i = 0; i < names.Length; i++)
            {
                Name n = names[i];
                ChainNet.Node node = net.Nodes[i];
                // at rest a screen held upright has no room for it
                string line = full || !ChainRoot.Upright ? ChainNames.Lines[i] : null;
                n.Spec.SizePx = (node == ChainState.Main ? Main : Size) * large;
                n.Hard = false;
                string said = full ? node.Said : node.Brief, under = string.IsNullOrEmpty(line) ? "" : $"\n<size=84%><alpha=#B4>{line}";
                (n.Says[0], n.Says[1]) = (said, Broken(said));
                for (int k = 1; k >= 0; k--)
                {
                    if (n.Says[k] == null) continue;
                    n.Says[k] += under;
                    n.Em[k] = Em(n.Spec, n.Says[k]);
                    n.High[k] = 1.2f * (1 + k + (under.Length > 0 ? 0.84f : 0));
                }

                if (!node.Here) continue;
                ChainForm.Body body = ChainForm.Now.Of(node);
                n.Root = body.At.y - body.Tall < ChainForm.Now.Ground;
            }
        }

        /// <summary>A long name in two rows, broken where they come out most alike; null: it is short.</summary>
        static string Broken(string said)
        {
            int at = -1, longest = said.Length;
            for (int i = 1; i < said.Length - 1 && said.Length > 10; i++)
            {
                int longer = Mathf.Max(i, said.Length - i - 1);
                if (said[i] == ' ' && longer < longest) (at, longest) = (i, longer);
            }

            return at < 0 ? null : $"{said.Substring(0, at)}\n{said.Substring(at + 1)}";
        }

        float Em(LabelSpec l, string text)
        {
            labels.SetText(l, text);
            return l.WidthEm;
        }

        // ---- when they look for a place

        /// <summary>Something stood before the tree when it was last looked.</summary>
        bool before;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (names == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            if (ChainRoot.Shown <= 0.002f || Passage.HoldsTree)
            {
                if (shown <= 0) return;
                shown = stood = 0;
                foreach (Name n in names)
                {
                    n.Want = !(n.Spec.Hidden = true);
                    n.Line = 0;
                }

                hairs.Clear();
                hairs.Show();
                ctx.Labels.MarkDirty();
                return;
            }

            PickedName = ChainState.Picked != null ? names[ChainState.Picked.Index].Spec : null;
            float dt = GraphTime.Delta;
            bool lit = ChainState.Main != null || ChainState.Land >= 0, stops = ChainState.Shock != null;
            // while what belongs to a pick still grows they stay as they are; and what has been laid anew stands nowhere yet: until it does they are gone
            anew = laid != ChainRoot.Version;
            bool said = !ChainForm.Now.Busy && (anew || asked != ChainNames.Version || full != lit || stopped != stops || room != UI.ChainReasons.StopRoom);
            if (said)
            {
                for (int i = 0; i < names.Length && anew; i++) names[i].Place = -1;
                rounds = 0;
                laid = ChainRoot.Version;
                asked = ChainNames.Version;
                (full, stopped, room) = (lit, stops, UI.ChainReasons.StopRoom);
                Write();
                look = 0;
            }

            // while all is on its way, the camera too, each is given the place it will have when that has come to rest
            bool comes = !stops && (rig.Flying || ChainState.Settled01 < 1 || lit && Dawns());
            // they look for places while something moves and a little longer
            unit = LabelSystem.UiScale;
            bool moves = said || comes || moved != rig.Version || ChainRoot.Shown < 1 || ChainRoot.Turned != turned || stops;
            // something has come to stand before the tree, or has gone, though nothing of the tree or the eye moved
            if (before != ChainScene.Before)
            {
                before = ChainScene.Before;
                moves = true;
                look = 0;
            }

            (moved, turned, shown) = (rig.Version, ChainRoot.Turned, ChainRoot.Shown);
            bool stands = stood >= Stand;
            stood = shown > 0.97f ? stood + Mathf.Min(dt, 0.05f) : 0;
            moves |= !stands;
            look -= dt;
            late = moves ? Linger : late - dt;
            // at rest it is enough to see now and then whether others have set a name
            if (look <= 0 && late <= 0)
            {
                look = Every;
                if (Pushed()) late = Linger;
            }

            // what had its place before it came keeps it; after a hand has moved the picture the best is sought anew
            driven = !comes && (moves || driven);
            keep = comes || driven && !moves ? Settle : Keep;
            bool changed = moves;
            Fade(rig.Cam);
            if (look <= 0 && late > 0 && !(ChainForm.Now.Busy && stands))
            {
                look = stops ? 2 * Every : Every;
                Aim(rig, comes);
                Look(rig.Cam, shown > 0.85f && ChainState.Settled01 > 0.6f && !ChainScene.Before, lit || stops);
                changed = true;
            }

            Aim(rig, false);
            if (Lead(dt) || changed) ctx.Labels.MarkDirty();
        }

        // ---- the eye they are laid out for

        /// <summary>Everything is taken where it will stand, as bright as it will be, and seen from where one will look at it.</summary>
        bool ahead;

        Matrix4x4 eye;
        CameraPose goal;
        float distance, screenWide, screenHigh;

        /// <summary>Takes everything as it is now, or as it will be when it has come to rest.</summary>
        void Aim(CameraRig rig, bool then)
        {
            Camera cam = rig.Cam;
            ahead = then;
            // the land has come under the ground: the places are sought once more
            if (ChainLandLayer.Now != null && slabbed != ChainLandLayer.Now.Laid) (slabbed, rounds) = (ChainLandLayer.Now.Laid, 0);
            (screenWide, screenHigh) = (cam.pixelWidth, cam.pixelHeight);
            Matrix4x4 view = cam.worldToCameraMatrix;
            distance = ChainRoot.Distance;
            if (ahead)
            {
                CameraPose to = rig.Goal;
                if (to.Target != goal.Target || to.Yaw != goal.Yaw || to.Pitch != goal.Pitch || to.Distance != goal.Distance) rounds = 0;
                goal = to;
                if (rig.Flying && rig.XrOrigin == null)
                {
                    Quaternion turn = Quaternion.Euler(to.Pitch, to.Yaw, 0);
                    view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(to.Target - turn * Vector3.forward * to.Distance, turn, Vector3.one).inverse;
                    distance = Mathf.Max(1e-4f, to.Distance);
                }
            }

            eye = cam.projectionMatrix * view * ChainRoot.Transform.localToWorldMatrix;
        }

        /// <summary>On the screen, px, and how many px a unit is there; 0: behind the eye.</summary>
        Vector3 On(Vector3 p)
        {
            float w = eye.m30 * p.x + eye.m31 * p.y + eye.m32 * p.z + eye.m33;
            if (w <= 0.05f) return Vector3.zero;
            return new Vector3(((eye.m00 * p.x + eye.m01 * p.y + eye.m02 * p.z + eye.m03) / w + 1) * 0.5f * screenWide, ((eye.m10 * p.x + eye.m11 * p.y + eye.m12 * p.z + eye.m13) / w + 1) * 0.5f * screenHigh, ChainRoot.PixelsAtOne / w);
        }

        Func<Vector3, Vector3> on;

        ChainForm.Body Body(int i)
        {
            ChainNet.Node node = net.Nodes[i];
            if (ahead) return node.Here ? ChainForm.Now.Of(node) : default;
            ChainGpu now = ChainGpu.Now;
            return new ChainForm.Body { At = now.At[i], Foot = now.Foot[i], Broad = now.Reach[i], Tall = now.Tall[i], Knot = now.Knot[i] };
        }

        Vector3 Way(ChainNet.Link l, int step) => ahead ? ChainTree.On(l, step) : ChainGpu.Now.Way(l.Index, step);

        /// <summary>How much it has to do with what is picked, or with what has stopped.</summary>
        static float Lit(int i) => Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]);

        /// <summary>The lights come on one after the other along what is picked: how bright a thing is, or will be.</summary>
        float Light(int i) => !ahead || !full ? ChainState.Glow[i] : Lit(i) > 0 ? Lit(i) : ChainState.Chain.Count == 0 ? 0.3f : 0.085f;

        float Light(ChainNet.Link l) => ahead && full ? ChainState.LinkLit[l.Index] : ChainState.LinkGlow[l.Index];

        /// <summary>Some of what belongs to the picked thing has not its light yet.</summary>
        bool Dawns()
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (Lit(i) > 0 && ChainState.Glow[i] < Bright) return true;
            }

            return false;
        }

        readonly List<(LabelSpec spec, Rect letters, float em)> told = new List<(LabelSpec, Rect, float)>();
        readonly List<Rect> others = new List<Rect>();

        /// <summary>The names others have set on the screen take their room first: of who sits on the ring, of a person, of a moat.</summary>
        void Others()
        {
            told.Clear();
            others.Clear();
            labels.Shown(told);
            for (int i = 0; i < told.Count; i++)
            {
                (LabelSpec spec, Rect r, float em) = told[i];
                if (ReferenceEquals(spec.Owner, this)) continue;
                float high = 0.25f * em + 2 * unit;
                others.Add(Wider(new Rect(r.x - 2 * unit, r.y - high, r.width + 4 * unit, r.height + 2 * high)));
            }
        }

        /// <summary>One of them has come to stand where a name is: that one looks for another place.</summary>
        bool Pushed()
        {
            Others();
            foreach (Name n in names)
            {
                for (int k = 0; n.Want && k < others.Count; k++)
                {
                    if (others[k].Overlaps(n.Takes)) return true;
                }
            }

            return false;
        }

        /// <summary>The names grow faint with the tree.</summary>
        void Fade(Camera cam)
        {
            ChainTreeLaw.Room room = ChainTree.Whole.Space;
            float deep = cam.WorldToScreenPoint(ChainRoot.ToWorld(new Vector3(0, 0.5f * room.High, 0))).z, wide = deep > cam.nearClipPlane ? room.Wide * ChainRoot.PixelsAtOne / (deep * unit) : Small;
            float all = Mathf.InverseLerp(Smaller, Small, wide), picked = Mathf.InverseLerp(Smallest, Smaller, wide);
            if (all >= 1 && strong >= 1) return;
            (strong, strongest) = (all, picked);
            foreach (Name n in names) n.Spec.Color.a = Strong(n);
        }

        float Strong(Name n) => net.Nodes[n.Of] == ChainState.Main ? strongest : strong;

        /// <summary>Those are shown that have a place and whose things have come and have their light.</summary>
        void Look(Camera cam, bool settled, bool lit)
        {
            // while something stands before the tree no name of it shows: none is looked for
            if (!ChainScene.Before && (!ahead || rounds++ < Rounds)) Seek(cam, lit);
            settled &= stood >= Stand && !anew;
            foreach (Name n in names)
            {
                bool want = settled && n.Place >= 0 && ChainGpu.Now.Glided[n.Of] >= Arrived && (!lit || ChainState.Shock != null || ChainState.Glow[n.Of] > Bright);
                // to a place far from the one it had it does not glide through the picture: it goes here and comes there
                if (want && n.Want && (n.At - n.Goal).sqrMagnitude > Leap * Leap * unit * unit) want = false;
                if (want && !n.Want) n.At = n.Goal;
                n.Want = want;
                n.Spec.Hidden = !want;
            }
        }

        /// <summary>Which names are wanted, the weightiest first, and a place for each.</summary>
        void Seek(Camera cam, bool lit)
        {
            Paint(lit);
            foreach (Name n in names) n.Rank = Weight(n.Of);
            order.Sort(ByRank);
            taken.Clear();
            leads.Clear();
            foreach ((Vector2 a, Vector2 b) in UI.ChainReasons.Hairlines) leads.Add((a, b));
            // where they will be when the camera rests nobody knows
            if (!ahead)
            {
                Others();
                taken.AddRange(others);
            }

            // the slab under the ground and the words that say whose land it is belong to the picked crown: names give way to them
            if (ChainLandLayer.Now != null && ChainLandLayer.Now.Zone >= 0)
            {
                ChainLandLayer.Now.Corners(chains);
                Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity), high = -low;
                foreach (Vector3 p in chains) (low, high) = (Vector2.Min(low, On(p)), Vector2.Max(high, On(p)));
                taken.Add(Rect.MinMaxRect(low.x, low.y, high.x, high.y));
                // and to the chain that hangs down to it, but for its first link at the crown
                ChainLandLayer.Chains(chains);
                for (int k = 0; k + Piece < chains.Count; k += Piece)
                {
                    Vector2 a = On(chains[k % ChainLandLayer.Steps == 0 ? k + 1 : k]), b = On(chains[k + Piece]);
                    float r = 5 * unit;
                    taken.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y)));
                }

                if (UI.ChainLandWords.Takes(ahead, out Rect home)) taken.Add(home);
            }

            // on a tall screen the golden ring and all beside it is taken: no name of a firm lies across its rim
            if (!lit && ChainRoot.Upright && FrontierState.Lens != Lens.Attention)
            {
                float rim = ChainRing.Rim(on ??= On);
                if (rim < screenHigh) taken.Add(new Rect(0, rim, screenWide, screenHigh - rim));
            }

            // where the words of the first view stand
            if (!lit && !ChainRoot.Upright) taken.Add(new Rect(0, cam.pixelHeight - 180 * ScreenLayout.UiScale, 432 * ScreenLayout.UiScale, 180 * ScreenLayout.UiScale));
            // a small tree has fewer to tell, and one that is far away
            float nearer = Mathf.Log(ChainRoot.Far / distance, 2);
            int most = Mathf.Max(Least, Mathf.Min(ChainRoot.Upright ? FarUpright : Far, 5 + here / 4) + Mathf.RoundToInt((nearer > 0 ? More : Fewer) * nearer)), count = 0;
            // what another part of the mode names itself has its name
            foreach (Name n in names) count += ChainNames.Ranks[n.Of] == 0 && net.Nodes[n.Of].Here && ChainForm.Now.Weight(net.Nodes[n.Of]) > First ? 1 : 0;
            foreach (Name n in order)
            {
                bool want = n.Rank > 0 && (ahead || Strong(n) > 0.02f), always = n.Rank >= ChainNames.Always;
                if (want && !always) want = lit ? Lit(n.Of) > 0 : count < most && !Lost(n);
                if (want && Body(n.Of).Broad > 1e-4f && Measure(n) && Find(n, always, lit)) count++;
                else n.Place = -1;
            }
        }

        static bool Whole(int i) => ChainTree.Whole != null && ChainTree.Whole.Grows[i];

        /// <summary>One of the many small things in the middle of a full tree, seen from afar: there is no dark place for its name.</summary>
        bool Lost(Name n) => here > Full && n.Rank < Story && distance > 0.85f * ChainRoot.Far && Body(n.Of).Broad < 0.3f && Mathf.Abs(Body(n.Of).At.x) < 0.5f * ChainTree.Whole.Space.Crown;

        /// <summary>Where its leaves are on the screen, and how large; false: not there.</summary>
        bool Measure(Name n)
        {
            ChainForm.Body b = Body(n.Of);
            Vector3 s = On(b.At);
            if (s.z <= 0) return false;
            n.Middle = s;
            n.Half = Leaves(b, s.z);
            // the free place is measured from the outer edge of the rings of its moat: no word begins on them
            if (full && Lit(n.Of) > 0) n.Half = Vector2.Max(n.Half, Rings(n).half);
            if (n.Root) n.Soil = On(new Vector3(b.At.x, ChainForm.Now.Ground, b.At.z)).y - s.y;
            return s.x > 0 && s.x < screenWide && s.y > 0 && s.y < screenHigh;
        }

        /// <summary>Half the breadth and height of the leaves of a thing, px: from above one sees more of them.</summary>
        static Vector2 Leaves(in ChainForm.Body b, float px)
        {
            float steep = ChainRoot.Pitch * Mathf.Deg2Rad;
            return new Vector2(b.Broad * px, (b.Tall * Mathf.Cos(steep) + 0.9f * b.Broad * Mathf.Sin(steep)) * px);
        }

        // ---- what is on the screen: a coarse picture of it

        const int Rough = 8; // px of a screen 1080 high to a side of its cells
        int across, up, here;
        float cell = 1;
        float[] busy = Array.Empty<float>();
        double[] sums = Array.Empty<double>();

        /// <summary>The crowns one sees, and how much each counts: the smallest hardly.</summary>
        readonly List<(int of, Rect at, float part)> crowns = new List<(int, Rect, float)>();

        /// <summary>The limbs of what is lit, piece by piece: from and to on the screen, half their thickness, and what they join.</summary>
        readonly List<(Vector2 a, Vector2 b, float half, int from, int to)> limbs = new List<(Vector2, Vector2, float, int, int)>();

        /// <summary>All that shines and has some breadth: the middle of its leaves on the screen, half their breadth and height.</summary>
        readonly List<(int of, Vector2 at, Vector2 half)> bodies = new List<(int, Vector2, Vector2)>();

        /// <summary>So many steps of a chain make one piece that names keep off.</summary>
        const int Piece = 4;

        readonly List<Vector3> chains = new List<Vector3>();
        int slabbed;

        /// <summary>
        /// Paints coarsely where wood and leaves shine: a name finds the dark without asking the screen.
        /// </summary>
        void Paint(bool lit)
        {
            cell = Rough * Mathf.Max(0.5f, ScreenLayout.UiScale);
            across = Mathf.CeilToInt(screenWide / cell);
            up = Mathf.CeilToInt(screenHigh / cell);
            int size = across * up;
            if (busy.Length != size)
            {
                busy = new float[size];
                sums = new double[(across + 1) * (up + 1)];
            }

            Array.Clear(busy, 0, size);
            ChainForm form = ChainForm.Now;
            here = 0;
            crowns.Clear();
            limbs.Clear();
            bodies.Clear();
            for (int i = 0; i < names.Length; i++)
            {
                if (!net.Nodes[i].Here) continue;
                ChainForm.Body b = Body(i);
                if (b.Broad <= 1e-4f) continue;
                Vector3 s = On(b.At);
                if (s.z <= 0) continue;
                here++;
                Vector2 half = Leaves(b, s.z);
                float glow = Light(i);
                if (half.x > 2 * unit && glow >= 0.3f) bodies.Add((i, s, half));
                if (half.x > 3 * unit && glow > 0.3f)
                {
                    // where it has the rings of a moat it reaches as far as they do
                    Vector2 edge = lit && Lit(i) > 0 ? Vector2.Max(0.85f * half, Rings(names[i]).half) : 0.85f * half;
                    crowns.Add((i, new Rect((Vector2)s - edge, 2 * edge), Mathf.Min(1, half.x / (7 * unit))));
                }

                float light = Shine(glow);
                // the twigs open upward from where its wood meets to its leaves
                Vector3 foot = On(b.Foot);
                if (foot.z > 0 && foot.y < s.y)
                {
                    for (float y = foot.y; y < s.y; y += cell)
                    {
                        float t = (y - foot.y) / (s.y - foot.y), x = Mathf.Lerp(foot.x, s.x, t), open = Mathf.Lerp(0.05f, 0.8f, t) * half.x;
                        Fill(x - open, y, x + open, y + cell, 0.5f * light);
                    }
                }

                // and the fingers of a root downward
                if (Whole(i) && ChainTree.Whole.Root[i])
                {
                    float deep = (0.12f + 2.2f * b.Knot) * s.z;
                    for (float y = 0; y < deep; y += cell) Fill(foot.x - 0.9f * y - cell, foot.y - y - cell, foot.x + 0.9f * y + cell, foot.y - y, 0.4f * light);
                }

                for (float y = -half.y; y < half.y; y += cell)
                {
                    float v = Mathf.Min(1, (y + 0.5f * cell) / Mathf.Max(half.y, 1e-3f)), open = half.x * Mathf.Sqrt(Mathf.Max(0, 1 - v * v));
                    Fill(s.x - open, s.y + y, s.x + open, s.y + y + cell, light);
                }
            }

            foreach (ChainNet.Link l in net.Links)
            {
                float thick = l.Moment == net.Now ? form.Thick(l) : 0;
                if (thick <= 0) continue;
                float light = Shine(Light(l));
                if (lit && Light(l) >= Bright)
                {
                    const int Pieces = 8;
                    Vector3 from = On(Way(l, 0));
                    for (int k = 1; k <= Pieces; k++)
                    {
                        Vector3 to = On(Way(l, k * (ChainGpu.WaySteps - 1) / Pieces));
                        if (from.z > 0 && to.z > 0) limbs.Add((from, to, thick * to.z, l.from, l.to));
                        from = to;
                    }
                }

                // a short one has more steps than it crosses cells
                Vector2 span = On(Way(l, 0)) - On(Way(l, ChainGpu.WaySteps - 1));
                int stride = Mathf.Clamp((int)(ChainGpu.WaySteps * cell / (1.5f * span.magnitude + cell)), 1, 8);
                for (int k = 0; k < ChainGpu.WaySteps; k += stride)
                {
                    Vector3 s = On(Way(l, k));
                    float own = thick * s.z, r = Mathf.Max(0.45f * cell, own);
                    // a thread is thinner than a cell of this picture: so much less light
                    if (s.z > 0) Fill(s.x - r, s.y - r, s.x + r, s.y + r, light * Mathf.Clamp(own / (0.4f * cell), 0.3f, 1));
                }
            }

            // the ring over it, and the air inside it
            Vector3 ring = ahead ? ChainTree.Over : form.Crown;
            for (int k = 0; k < 48; k++)
            {
                float turn = k * Mathf.PI / 48;
                Vector3 far = form.RingRadius * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)), a = On(ring + far), b = On(ring + new Vector3(far.x, 0, -far.z));
                if (a.z <= 0 || b.z <= 0) continue;
                float r = Mathf.Max(cell, 0.06f * a.z);
                Fill(Mathf.Min(a.x, b.x) - r, Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x) + r, Mathf.Max(a.y, b.y), lit ? 0.05f : 0.3f);
                Fill(a.x - r, a.y - r, a.x + r, a.y + r, lit ? 0.12f : 0.8f);
                Fill(b.x - r, b.y - r, b.x + r, b.y + r, lit ? 0.12f : 0.8f);
            }


            // and the green line on the ground
            for (float x = -6.6f; x < 6.6f; x += 0.06f)
            {
                Vector3 s = On(new Vector3(x, form.Ground, 0));
                if (s.z > 0) Fill(s.x - 0.03f * s.z, s.y - 0.06f * s.z, s.x + 0.03f * s.z, s.y + 0.05f * s.z, 0.45f);
            }

            int wide = across + 1;
            for (int j = 0; j < up; j++)
            {
                double row = 0;
                for (int i = 0; i < across; i++)
                {
                    row += busy[j * across + i];
                    sums[(j + 1) * wide + i + 1] = sums[j * wide + i + 1] + row;
                }
            }
        }

        /// <summary>What has stepped back into the dark may stand behind a name.</summary>
        static float Shine(float glow) => Mathf.Clamp(1.9f * (glow - 0.07f), 0.03f, 1);

        void Fill(float x0, float y0, float x1, float y1, float light)
        {
            int i0 = Mathf.Max(0, (int)(x0 / cell)), i1 = Mathf.Min(across - 1, (int)(x1 / cell)), j0 = Mathf.Max(0, (int)(y0 / cell)), j1 = Mathf.Min(up - 1, (int)(y1 / cell));
            if (x1 < 0 || y1 < 0) return;
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (busy[j * across + i] < light) busy[j * across + i] = light;
                }
            }
        }

        /// <summary>How much of a part of the screen is covered, on average.</summary>
        float Busy(Rect r)
        {
            int i0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin / cell), 0, across - 1), i1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax / cell), i0 + 1, across), j0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin / cell), 0, up - 1), j1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax / cell), j0 + 1, up);
            int wide = across + 1;
            return (float)((sums[j1 * wide + i1] - sums[j0 * wide + i1] - sums[j1 * wide + i0] + sums[j0 * wide + i0]) / ((i1 - i0) * (j1 - j0)));
        }

        /// <summary>The same as a price: a little wood across the letters is bad already.</summary>
        float Covered(Rect q)
        {
            float part = Busy(q);
            return part + Mathf.Min(0.05f, 1.6f * part);
        }

        // ---- a place for one name

        Vector2 Spot(Name n, int place, float tall)
        {
            (int _, float w, float h, float x, float y, int over, float _) = Places[place];
            Vector2 at = new Vector2(w * n.Half.x + x * unit, h * n.Half.y + (y + Mathf.Sign(over) * (over == 0 ? 0 : 1)) * unit + 0.5f * over * tall);
            // under what stands in the ground: under the line of the ground too
            if (n.Root && over < 0) at.y = Mathf.Min(at.y, n.Soil - 13 * unit - 0.5f * tall);
            return at;
        }

        static Rect At(Vector2 from, int side, float w, float h) => new Rect(from.x - (side < 0 ? w : side > 0 ? 0 : 0.5f * w), from.y - 0.5f * h, w, h);

        /// <summary>There is room for a name: inside the free part of the screen, off all names set before and off the words of the interface.</summary>
        bool Room(Rect q)
        {
            Rect free = ChainRoot.Free;
            float w = screenWide, h = screenHigh;
            if (q.xMin < free.xMin * w || q.xMax > free.xMax * w || q.yMin < free.yMin * h || q.yMax > free.yMax * h || UI.ChainReasons.Covers(q) || labels.UnderHud(q) && !UI.ChainReasons.Passes(q)) return false;
            for (int k = 0; k < taken.Count; k++)
            {
                if (q.Overlaps(taken[k])) return false;
            }

            return true;
        }

        /// <summary>
        /// While something is lit no word lies on another lit thing or across a limb that shines: it would be read as that one's name, and
        /// push that one's name out. The picked one's name has to stand somewhere.
        /// </summary>
        bool Glares(Name n, Rect q, bool lit)
        {
            if (!lit || n.Rank >= ChainNames.Always) return false;
            for (int k = 0; k < crowns.Count; k++)
            {
                (int of, Rect at, float _) = crowns[k];
                if (of != n.Of && Lit(of) > 0 && q.Overlaps(at)) return true;
            }

            for (int k = 0; k < limbs.Count; k++)
            {
                (Vector2 a, Vector2 b, float half, int from, int to) = limbs[k];
                if (from != n.Of && to != n.Of && Through(a, b, new Rect(q.x - half, q.y - half, q.width + 2 * half, q.height + 2 * half))) return true;
            }

            return false;
        }

        /// <summary>All places a little way off, the nearest first, px.</summary>
        static Vector2[] round;

        static void Round()
        {
            const int Step = 14;
            List<Vector2> all = new List<Vector2>();
            for (int y = -11 * Step; y <= 11 * Step; y += Step)
            {
                for (int x = -17 * Step; x <= 17 * Step; x += Step) all.Add(new Vector2(x, y));
            }

            all.Sort((a, b) => a.sqrMagnitude != b.sqrMagnitude ? a.sqrMagnitude.CompareTo(b.sqrMagnitude) : a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            round = all.ToArray();
        }

        /// <summary>Where the letters stand in the room of a name and its button: at its top, and in the middle over the button.</summary>
        static Vector2 Letters(Vector2 whole, int side, float spare, float below) => whole + new Vector2(0.5f * side * spare, 0.5f * below);

        /// <summary>The button under the letters would lie on an oval of the screen.</summary>
        static bool Lies(Rect whole, Vector3 button, Vector2 at, Vector2 half)
        {
            float x = Mathf.Max(0, Mathf.Abs(at.x - whole.center.x) - 0.5f * button.x) / half.x,
                y = Mathf.Max(0, Mathf.Max(whole.yMin - at.y, at.y - whole.yMin - button.y)) / half.y;
            return x * x + y * y < 1;
        }

        /// <summary>
        /// What it costs that the button would lie on the picked crown: on its leaves, where a click has to reach the crown (a small one
        /// is pointed at within some px of its middle, ChainLayer), or that it or the name over it would lie on the rings of its moat.
        /// </summary>
        float OnCrown(Name n, Rect whole, Vector3 button, (Vector2 at, Vector2 half) rings)
        {
            if (Lies(whole, button, n.Middle, Vector2.Max(n.Half, Reached * unit * Vector2.one))) return 3;
            // seen from near the rings are large: then both rather stand a way off, with a line
            return rings.half.x > 0 && Lies(whole, new Vector3(whole.width, whole.height), rings.at, rings.half) ? 6 : 0;
        }

        /// <summary>The oval the rings of its moat take on the screen; none: nothing.</summary>
        (Vector2 at, Vector2 half) Rings(Name n)
        {
            if (!(ChainMoatLayer.FormOf(net.Nodes[n.Of]) is MoatRings.Shape f)) return default;
            Vector3 s = On(f.Middle);
            float outer = MoatRings.Outer(f) * s.z;
            return (s, new Vector2(outer, outer * Mathf.Max(0.3f, f.Rise)));
        }

        /// <summary>The room of the button under this name: only the picked one has one.</summary>
        Vector3 Button(Name n) => n.Spec == PickedName ? UI.ChainReasons.StopRoom : default;

        /// <summary>Where the letters of a name stand at its place beside its thing, from the middle of the leaves; with the button under them.</summary>
        Vector2 Stands(Name n, int place, int rows)
        {
            float size = n.Spec.SizePx * unit, w = n.Em[rows] * size;
            Vector3 button = Button(n);
            return Letters(Spot(n, place, n.High[rows] * size + button.y), Places[place].side, Mathf.Max(w, button.x) - w, button.y);
        }

        /// <summary>
        /// The best place for a name: over its crown, beside it; where all that is lit must be told, a little way off. False: there is
        /// no clear place, and it is better left out. The name of the picked one and the button under it look for one place together:
        /// were the button a thing the name keeps clear of, the two would chase each other round the crown.
        /// </summary>
        bool Find(Name n, bool always, bool lit)
        {
            // from far out a line would be longer than what it leads to
            bool off = lit || always || n.Rank > First && distance < 1.2f * ChainRoot.Far;
            float size = n.Spec.SizePx * unit, best = float.PositiveInfinity, most = !off ? Poor : always ? 9 : n.Rank > Story ? lit ? 9 : 4 : lit ? 2.4f : 2.2f;
            Vector3 button = Button(n);
            float below = button.y;
            (Vector2 at, Vector2 half) rings = below > 0 ? Rings(n) : default;
            int place = -1, rows = 0;
            Rect found = default;
            Vector2 at = default;
            // the place it has comes first: while things move hardly another is better, and those that cannot be are not looked at
            for (int k = n.Place >= 0 && n.Place != Away ? -1 : 0; k < 2 * Places.Length; k++)
            {
                int j = k < 0 ? n.Place : k % Places.Length, r = k < 0 ? n.Rows : k / Places.Length;
                if (n.Says[r] == null || k >= 0 && j == n.Place && r == n.Rows) continue;
                float cost = Places[j].cost + r * Second - (k < 0 ? keep : 0), w = n.Em[r] * size, h = n.High[r] * size + below, broad = Mathf.Max(w, button.x);
                // the wood of a root goes up from it
                if (n.Root && Places[j].up > 0) cost += 0.25f;
                else if (n.Root && j == Under) cost -= 0.25f;
                if (cost >= best) continue;
                Vector2 spot = Spot(n, j, h);
                Rect q = At(n.Middle + spot, Places[j].side, broad, h);
                if ((cost += (lit ? 6 : 9) * Covered(q)) >= best || q.yMin < button.z || !Room(Wider(q)) || Glares(n, q, lit)) continue;
                if ((cost += Near(n, q, lit)) >= best || (cost += Crossed(q)) >= best) continue;
                if (below > 0 && (cost += OnCrown(n, q, button, rings)) >= best) continue;
                (best, place, rows, found, at) = (cost, j, r, q, Letters(spot, Places[j].side, broad - w, below));
            }

            // no clear place beside its thing: a dark one a little way off, and a line; the very first names and those that are lit stay beside it if that is worse
            if (best > Poor && !lit && !always && n.Rank <= Story) (best, place) = (float.PositiveInfinity, -1);
            float clear = Poor - (n.Place == Away ? keep : 0);
            for (int r = 0; r < 2 && best > clear && off; r++)
            {
                if (n.Says[r] == null) continue;
                float w = n.Em[r] * size, h = n.High[r] * size + below, broad = Mathf.Max(w, button.x), least = 0.35f + r * Second, reach = Mathf.Max(n.Half.x, n.Half.y), far = 80 * unit;
                // the place it has comes first
                for (int k = n.Place == Away && r == n.Rows ? -1 : 0; k < round.Length; k++)
                {
                    Vector2 to = k < 0 ? n.Goal - Letters(default, n.Goal.x < 0 ? -1 : 1, broad - w, below) : round[k] * unit;
                    // they lie in order: all that follow cost more
                    if (k >= 0 && least + (to.magnitude - reach) / far >= Mathf.Min(best, most)) break;
                    if (Mathf.Abs(to.x) < n.Half.x + 12 * unit && Mathf.Abs(to.y) < n.Half.y + h) continue;
                    Vector2 shore = Shore(n, to), from = n.Middle + to, end = n.Middle + shore;
                    // and at another height one would think that it stands there
                    float cost = least + ((to - shore).magnitude + 0.25f * Mathf.Abs(to.y)) / far - (k < 0 ? keep : 0);
                    if (cost >= best || cost >= most) continue;
                    Rect q = At(from, to.x < 0 ? -1 : 1, broad, h);
                    if ((cost += 6 * Covered(q)) >= best || q.yMin < button.z || !Room(Wider(q)) || Glares(n, q, lit)) continue;
                    if ((cost += Crossed(q) + 0.9f * Along(from, end)) >= best) continue;
                    if ((cost += Astray(n.Of, q, lit)) >= best || (cost += Struck(n.Of, from, end, lit)) >= best) continue;
                    if (below > 0 && (cost += OnCrown(n, q, button, rings)) >= best) continue;
                    (best, place, rows, found, at) = (cost, Away, r, q, Letters(to, to.x < 0 ? -1 : 1, broad - w, below));
                }
            }

            if (lit && keep < Keep && best > Bad) n.Hard = true;
            if (place < 0 || best > most) return false;
            if (place != n.Place || rows != n.Rows || place == Away) n.Goal = at;
            labels.SetText(n.Spec, n.Says[rows]);
            n.Spec.Width = n.Em[rows] * n.Spec.SizePx;
            int runs = place == Away ? at.x < 0 ? -1 : 1 : Places[place].side;
            TextAlignmentOptions align = runs < 0 ? TextAlignmentOptions.Right : runs > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            if (n.Spec.Align != align)
            {
                n.Spec.Align = align;
                n.Spec.TextVersion++; // a label on the screen reads its side again
                n.At = at;
            }

            (n.Place, n.Rows) = (place, rows);
            taken.Add(n.Takes = Wider(found));
            if (place == Away) leads.Add((n.Middle + at, n.Middle + Shore(n, at)));
            return true;
        }

        /// <summary>What a second row costs: on an upright screen there is less room beside things.</summary>
        static float Second => ChainRoot.Upright ? 0.08f : 0.22f;

        Rect Wider(Rect r)
        {
            // the label system's own room is in pixels of the window: in a small one two names would else be one too near for it
            float air = Mathf.Max(Air * unit, labels.Padding + 0.3f);
            return new Rect(r.x - Ends * unit, r.y - air, r.width + 2 * Ends * unit, r.height + 2 * air);
        }

        /// <summary>The place on the edge of its own leaves that is nearest to a name, from their middle.</summary>
        static Vector2 Shore(Name n, Vector2 to)
        {
            float x = to.x / Mathf.Max(n.Half.x, 1), y = to.y / Mathf.Max(n.Half.y, 1);
            return 0.92f / Mathf.Max(1e-4f, Mathf.Sqrt(x * x + y * y)) * to;
        }

        /// <summary>What it costs to stand nearer to something else than to one's own, or right over or under it: it would be read as that one's name.</summary>
        float Near(Name n, Rect q, bool lit)
        {
            float me = Gap(q, n.Middle, n.Half), other = float.PositiveInfinity, over = float.PositiveInfinity, mine = Upon(q, n.Middle, n.Half);
            Vector2 middle = q.center;
            for (int i = 0; i < bodies.Count; i++)
            {
                (int of, Vector2 at, Vector2 half) = bodies[i];
                if (of == n.Of || Mathf.Abs(at.x - middle.x) > 220 * unit + half.x || Mathf.Abs(at.y - middle.y) > 140 * unit + half.y) continue;
                other = Mathf.Min(other, Gap(q, at, half));
                over = Mathf.Min(over, Upon(q, at, half));
            }

            // at rest, where others have no name of their own, it would surely be taken for theirs
            return (lit ? 1 : 1.6f) * ((other < me - 1 ? 0.8f : 0.3f * Mathf.Max(0, 1 - (other - me) / (12 * unit))) + (over < 20 * unit && over < mine - 1 ? 0.5f : 0));
        }

        static float Gap(Rect q, Vector2 at, Vector2 half) =>
            new Vector2(Mathf.Max(0, Mathf.Abs(at.x - q.center.x) - half.x - 0.5f * q.width), Mathf.Max(0, Mathf.Abs(at.y - q.center.y) - half.y - 0.5f * q.height)).magnitude;

        static float Upon(Rect q, Vector2 at, Vector2 half) =>
            Mathf.Abs(at.x - q.center.x) < half.x + 0.5f * q.width - 4 ? Mathf.Max(0, Mathf.Abs(at.y - q.center.y) - half.y - 0.5f * q.height) : float.PositiveInfinity;

        /// <summary>
        /// What it costs a name that stands a little way off to come close to something else: it would be read as that one's name, and
        /// surely so at rest, where that one may have none.
        /// </summary>
        float Astray(int of, Rect q, bool lit)
        {
            float cost = 0, wide = (lit ? 18 : 30) * unit, most = lit ? 0.7f : 1.2f, x0 = q.x - wide, x1 = q.x + q.width + wide, y0 = q.y - wide, y1 = q.y + q.height + wide;
            for (int k = 0; k < crowns.Count; k++)
            {
                (int i, Rect at, float part) = crowns[k];
                if (i == of || most * part <= cost || !Reaches(at, x0, y0, x1, y1)) continue;
                cost = Mathf.Max(cost, most * part * (1 - Gap(q, at.center, 0.5f * at.size) / wide));
            }

            return cost;
        }

        /// <summary>
        /// What it costs that a hairline laid before runs through a place or close by; and that a new one would run through words, over
        /// another, or through the leaves of something else, whose name it would seem to bring.
        /// </summary>
        float Crossed(Rect q)
        {
            float cost = 0;
            q = new Rect(q.x - Air * unit, q.y - unit, q.width + 2 * Air * unit, q.height + 2 * unit);
            for (int k = 0; k < leads.Count; k++) cost += Through(leads[k].a, leads[k].b, q) ? ChainRoot.Upright ? OverWords : 0.8f : 0;
            return cost;
        }

        /// <summary>What a line through words costs on a tall screen, where the names stand close under the ring: nearly any other place is better.</summary>
        const float OverWords = 3;

        float Struck(int of, Vector2 a, Vector2 b, bool lit)
        {
            // most lie far from so short a line: they are told apart before one counts
            float cost = 0, x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), y0 = Mathf.Min(a.y, b.y), y1 = Mathf.Max(a.y, b.y);
            for (int k = 0; k < crowns.Count; k++)
            {
                (int i, Rect at, float part) = crowns[k];
                if (i != of && Reaches(at, x0, y0, x1, y1) && Through(a, b, at)) cost += (lit ? 0.8f : 1.6f) * part;
            }

            for (int k = 0; k < taken.Count; k++) cost += Reaches(taken[k], x0, y0, x1, y1) && Through(a, b, taken[k]) ? ChainRoot.Upright ? OverWords : 0.9f : 0;
            for (int k = 0; k < leads.Count; k++)
            {
                (Vector2 c, Vector2 d) = leads[k];
                if (Mathf.Max(c.x, d.x) < x0 || Mathf.Min(c.x, d.x) > x1 || Mathf.Max(c.y, d.y) < y0 || Mathf.Min(c.y, d.y) > y1) continue;
                cost += Turn(a, b, c) * Turn(a, b, d) < 0 && Turn(c, d, a) * Turn(c, d, b) < 0 ? lit ? 0.6f : 1.5f : 0;
            }

            return cost;
        }

        /// <summary>A place touches the box between two corners.</summary>
        static bool Reaches(in Rect q, float x0, float y0, float x1, float y1)
        {
            float x = q.x, y = q.y;
            return x <= x1 && x + q.width >= x0 && y <= y1 && y + q.height >= y0;
        }

        /// <summary>How much wood and how many leaves a hairline runs over, on average.</summary>
        float Along(Vector2 a, Vector2 b)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / cell));
            float sum = 0;
            for (int k = 0; k < steps; k++)
            {
                Vector2 p = Vector2.Lerp(a, b, (k + 0.5f) / steps) / cell;
                sum += busy[Mathf.Clamp((int)p.y, 0, up - 1) * across + Mathf.Clamp((int)p.x, 0, across - 1)];
            }

            return sum / steps;
        }

        static float Turn(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);

        static bool Through(Vector2 a, Vector2 b, Rect q)
        {
            float from = 0, to = 1;
            return Within(a.x, b.x, q.x, q.x + q.width, ref from, ref to) && Within(a.y, b.y, q.y, q.y + q.height, ref from, ref to) && from < to;
        }

        /// <summary>What part of a way from a to b lies between two bounds; false: it runs beside them.</summary>
        static bool Within(float a, float b, float low, float high, ref float from, ref float to)
        {
            float e = b - a;
            (low, high) = (low - a, high - a);
            if (e < 1e-6f && e > -1e-6f) return low <= 0 && high >= 0;
            (low, high) = e > 0 ? (low / e, high / e) : (high / e, low / e);
            if (low > from) from = low;
            if (high < to) to = high;
            return true;
        }

        // ---- every frame: they go with their things

        ChainHairs hairs;
        readonly List<(LabelSpec spec, Rect letters, float em)> drawn = new List<(LabelSpec, Rect, float)>(160);
        readonly HashSet<LabelSpec> onScreen = new HashSet<LabelSpec>();

        /// <summary>Every name goes with its thing, and glides where it was given another place; the hairlines go with them. True: something moved.</summary>
        bool Lead(float dt)
        {
            bool changed = false;
            float glide = 1 - Mathf.Exp(-9 * dt);
            hairs.Clear();
            // a name that found no room after all is not shown, and no line may lead to nothing
            drawn.Clear();
            onScreen.Clear();
            labels.Shown(drawn);
            foreach ((LabelSpec spec, Rect _, float _) in drawn) onScreen.Add(spec);
            foreach (Name n in names)
            {
                n.Line = Mathf.MoveTowards(n.Line, n.Want && n.Place == Away && onScreen.Contains(n.Spec) ? 1 : 0, 4 * dt);
                if (!n.Want && n.Line <= 0) continue;
                Vector3 leaves = ChainGpu.Now.At[n.Of];
                if (n.Want)
                {
                    if (!Measure(n)) continue;
                    Vector2 goal = n.Place == Away ? n.Goal : n.Goal = Stands(n, n.Place, n.Rows);
                    if ((n.At - goal).sqrMagnitude > 0.04f)
                    {
                        n.At = Vector2.Lerp(n.At, goal, glide);
                        changed = true;
                    }
                    else n.At = goal;

                    Vector3 at = ChainRoot.ToWorld(leaves);
                    Vector2 off = n.At / unit;
                    if ((at - n.Spec.Data).sqrMagnitude > 1e-10f || off != n.Spec.PixelOffset) changed = true;
                    n.Spec.Data = at;
                    n.Spec.PixelOffset = off;
                }

                if (n.Line <= 0) continue;
                hairs.Add(leaves, Shore(n, n.At), n.At + new Vector2(n.At.x < 0 ? 6 : -6, 0) * unit, n.Line * Strong(n));
            }

            hairs.Show();
            return changed;
        }
    }

    /// <summary>Hairlines from names to the things they name (Why/ChHair): each goes with its thing, its two ends given in pixels from where that is seen.</summary>
    internal sealed class ChainHairs
    {
        readonly Mesh mesh;
        readonly MeshRenderer body;
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<Vector4> ends = new List<Vector4>();
        readonly List<Vector2> of = new List<Vector2>();
        readonly List<int> index = new List<int>();

        /// <param name="add">Makes the renderer, in the layer the lines belong to.</param>
        public ChainHairs(Func<Mesh, Material, MeshRenderer> add)
        {
            mesh = new Mesh { name = "ChainHairlines" };
            mesh.MarkDynamic();
            body = add(mesh, new Material(Shader.Find("Why/ChHair")) { name = "ChainHairlines", renderQueue = 3950 });
            body.enabled = false;
        }

        public void Destroy() => UnityEngine.Object.Destroy(mesh);

        public void Clear()
        {
            at.Clear();
            ends.Clear();
            of.Clear();
            index.Clear();
        }

        /// <param name="thing">Where the thing is, as the tree is measured.</param>
        public void Add(Vector3 thing, Vector2 shore, Vector2 words, float light)
        {
            int v = at.Count;
            for (int k = 0; k < 4; k++)
            {
                at.Add(thing);
                ends.Add(new Vector4(shore.x, shore.y, words.x, words.y));
                of.Add(new Vector2(k, light));
            }

            index.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
        }

        /// <summary>A line from the edge of the letters to the oval their thing covers; none where they stand close to it.</summary>
        public void Tie(Vector3 thing, Rect letters, Vector2 middle, Vector2 half, float close, float light)
        {
            Vector2 words = new Vector2(Mathf.Clamp(middle.x, letters.xMin, letters.xMax), Mathf.Clamp(middle.y, letters.yMin, letters.yMax)), way = words - middle;
            float far = new Vector2(way.x / Mathf.Max(1, half.x), way.y / Mathf.Max(1, half.y)).magnitude;
            if (far <= 1) return;
            Vector2 shore = middle + way / far;
            if ((words - shore).magnitude >= close) Add(thing, shore, words, light);
        }

        public void Show()
        {
            body.enabled = at.Count > 0;
            if (!body.enabled) return;
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.SetUVs(0, ends);
            mesh.SetUVs(1, of);
            mesh.SetTriangles(index, 0, false);
            mesh.bounds = ChainGpu.Stage;
        }
    }
}
