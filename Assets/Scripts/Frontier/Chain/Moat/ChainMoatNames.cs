using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The names of those whose moat is told of on the whole tree, each with its word beside its rings, on dark ground: on the side where
    /// there is room, and where all of it shines a little way off, with a hairline back. Two at the top whose names would stand together
    /// share one word. For as long as they stand here the tree's own names leave them out.
    /// </summary>
    sealed class ChainMoatNames
    {
        /// <summary>How many names stand there when one asks for them, on a wide screen and on an upright one; and how high the letters are.</summary>
        const int Wide = 12, Upright = 8;

        const float Px = 16.5f;

        /// <summary>Two at the top that stand nearer than this to each other share a word: px of a screen 1080 high.</summary>
        const float Together = 150;

        /// <summary>Another place is taken only if it is so much freer, so that no name jumps to and fro.</summary>
        const float Freer = 320;

        /// <summary>
        /// The places a name may have: to the right of its rings (0), to the left (1), over its crown (2); so many lines higher or lower, and
        /// so far off (px of a screen 1080 high; over the crown: aside of its middle); and what it costs to be there and not at the first. A
        /// broad crown bears its name on its top (<see cref="Broad"/>): beside it nobody would know whose it is.
        /// </summary>
        static readonly (int side, float up, float off, float cost)[] Places = Round
        (
            (0, 0, 0, 0), (1, 0, 0, 30), (0, 0.9f, 0, 90), (1, 0.9f, 0, 110), (0, -0.9f, 0, 90), (1, -0.9f, 0, 110), (0, 0, 20, 100), (1, 0, 20, 120), (0, 0.9f, 20, 190), (1, 0.9f, 20, 210), (2, 0, 0, 320),
            (0, 1.8f, 0, 220), (1, 1.8f, 0, 250), (0, -1.8f, 0, 220), (1, -1.8f, 0, 250)
        );

        /// <summary>From this one on they are a little way off, up to so many px, and a hairline leads back. So many lines lie between two rows of them, and so many between a crown and the middle of the name on it.</summary>
        const int Away = 15;

        const float Farthest = 156, Row = 1.3f, Over = 1.9f;

        static (int side, float up, float off, float cost)[] Round(params (int side, float up, float off, float cost)[] near)
        {
            List<(int side, float up, float off, float cost)> far = new List<(int, float, float, float)>();
            for (int row = -4; row <= 5; row++)
            {
                foreach (float off in new float[] { 34, 52, 72, 96, 124, Farthest })
                {
                    float cost = 430 + 4.2f * new Vector2(off, 21 * row).magnitude;
                    far.Add((0, Row * row, off, cost));
                    far.Add((1, Row * row, off, cost + 8));
                }

                for (int aside = -3; row > 0 && row < 5 && aside <= 3; aside++) far.Add((2, Row * row, 34 * aside, 430 + 4.2f * new Vector2(34 * aside, 21 * row).magnitude));
            }

            // the nearest first: once one costs more than what is found all that follow do
            far.Sort((a, b) => a.cost.CompareTo(b.cost));
            far.InsertRange(0, near);
            return far.ToArray();
        }

        /// <summary>From half how many pixels on a crown is broad; what another place than its top costs there; and what it costs to stand nearer to another thing than to one's own.</summary>
        const float Broad = 62, Aside = 420, Astray = 260;

        /// <summary>
        /// Up to so much light under the letters (<see cref="MoatGround.Under"/>) one reads them well; what each px squared costs beyond
        /// that, and before; that a hairline runs over plates and wood; that it strikes out a name; that it crosses another line; that it
        /// meets another thing on its way, where whoever follows it stops, and up to how much that is where the thing is broader than so
        /// many px; and that a name of the tree has to go for it.
        /// </summary>
        const float Fair = 0.12f, Shines = 2.6f, Glints = 0.4f, Runs = 420, Through = 2400, Crosses = 1500, Meets = 400, Broader = 2.5f, From = 16, Hides = 240;

        /// <summary>
        /// So many places of each name are weighed against those of the others when the tree rests, and while it moves; what costs so much
        /// more than the cheapest is none of them; and in so many orders they are set when it rests.
        /// </summary>
        const int Tried = 14, Passing = 6, Orders = 6;

        const float Dearer = 3500, Passingly = 900;

        /// <summary>So often they look again because one of them went elsewhere, or a name of the tree has come to stand across a hairline.</summary>
        const int Agains = 4;

        /// <summary>
        /// So many names look for their places in one frame when the tree rests, where each looks longer, and while it moves; and so much
        /// farther than its farthest place something may still matter to a name, px of a screen 1080 high.
        /// </summary>
        const int Each = 1, Passes = 3;

        const float Margin = 40;

        /// <summary>
        /// With so much beyond that even at its best place a name could hardly be read: it is not written, and the tree may write it where
        /// it likes; from so little on it is there again. And what such a place costs: any other is better.
        /// </summary>
        const float Lost = 0.1f, Found = 0.07f, Unread = 4000;

        /// <summary>
        /// A place for a name: what it costs, wherever the others stand; what its letters cover there, and where its hairline runs, from the
        /// name to the thing (px of the screen); and that one could hardly read it.
        /// </summary>
        struct Try
        {
            public int Place;
            public float Cost;
            public Rect Box;
            public Vector2 From, To;
            public bool Dark;
        }

        /// <summary>One name, or two that share a word, and a label for each side it may stand on.</summary>
        sealed class Said
        {
            public ChainNet.Node Node, With;
            public string Word;
            public readonly LabelSpec[] At = new LabelSpec[3];
            public int Place = -1;

            /// <summary>Its best places, the cheapest first; which of them it has while they are weighed, and in the best order so far.</summary>
            public readonly Try[] Tries = new Try[Tried];
            public int Count, Pick, Best;

            /// <summary>How much is seen of that line, 0 to 1.</summary>
            public float Line;

            /// <summary>How far it still has to go to its place, px of a screen 1080 high.</summary>
            public Vector2 Way;

            /// <summary>There is no dark ground for it anywhere near.</summary>
            public bool Lost;
        }

        /// <summary>For the name that is being placed, at each side: where it is pinned on the screen, and half the size of what stands there. And all its places.</summary>
        readonly (Vector2 at, Vector2 half)[] pins = new (Vector2, Vector2)[3];
        readonly Try[] all = new Try[Places.Length];
        readonly int[] order = new int[Wide];

        readonly object owner;
        readonly ChainNet net;
        readonly List<Said> rest = new List<Said>(), asked = new List<Said>();
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        readonly List<int> held = new List<int>();

        /// <summary>What lies on the screen just now: the middle of each crown and its rings, how far it reaches, and whose it is.</summary>
        readonly List<(Vector4 at, int node)> bodies = new List<(Vector4, int)>();

        /// <summary>For the name that is being placed: its own, and how broad the broadest of them is; and what of others it could meet, things and names.</summary>
        readonly List<Vector4> its = new List<Vector4>(), theirs = new List<Vector4>();
        readonly List<Rect> written = new List<Rect>();
        float large;

        readonly MoatGround ground = new MoatGround();

        /// <summary>What the names of others cover: a hairline through one of them would strike it out.</summary>
        readonly List<Rect> others = new List<Rect>();
        readonly List<(LabelSpec spec, Rect letters, float em)> told = new List<(LabelSpec, Rect, float)>();
        int again;

        /// <summary>The parts of the screen its names cover now, and where the hairlines run (px from the lower left corner).</summary>
        public readonly List<Rect> Written = new List<Rect>();
        public readonly List<(Vector2, Vector2)> Lines = new List<(Vector2, Vector2)>();

        /// <summary>The hairlines: for each name four corners at the place it speaks of, with both ends of the line from there.</summary>
        readonly Mesh hairs = new Mesh { name = "Hairlines of moats" };
        readonly MeshRenderer hair;
        readonly Vector3[] corners = new Vector3[4 * Wide];
        readonly Vector4[] ends = new Vector4[4 * Wide];
        readonly Vector2[] which = new Vector2[4 * Wide];

        List<Said> on;
        float look;

        /// <summary>Which state of the tree's own names these were fitted to; -1: none of them stands.</summary>
        int version = -1;

        /// <summary>How far the look they are taking has come, how many of them have found their places in it, and in how many orders they were set.</summary>
        int step, weighed, ways;

        /// <summary>What the best of these orders costs.</summary>
        float least;
        bool pair, upright, placed, moved, changed, drawn;
        Vector3 eye;
        Quaternion looks, turned;

        public ChainMoatNames(object owner, GraphContext ctx, ChainNet net, Func<string, Mesh, Material, MeshRenderer> add)
        {
            this.owner = owner;
            this.net = net;
            int[] index = new int[6 * Wide];
            for (int k = 0; k < Wide; k++)
            {
                for (int c = 0; c < 6; c++) index[6 * k + c] = 4 * k + (c < 3 ? c : 6 - c);
            }

            hairs.MarkDynamic();
            Hairs(null, 1);
            hairs.SetIndices(index, MeshTopology.Triangles, 0, false);
            hairs.bounds = ChainGpu.Stage;
            hair = add("MoatHairlines", hairs, new Material(Shader.Find("Why/ChMoatHair")) { name = "Hairlines of moats", renderQueue = 3950 });
            hair.enabled = false;
            foreach (ChainNet.Node n in ChainMoatWords.Told) rest.Add(Make(n, rest.Count));
            foreach (ChainNet.Node n in Telling()) asked.Add(rest.Find(s => s.Node == n) ?? Make(n, asked.Count));
            ctx.Labels.Replace(owner, specs);
        }

        /// <summary>
        /// Whose names say most when one asks who is hard to push out: those of the first glance; the two largest at the top that are hard
        /// to push out; then of each part of the economy the one that is hardest to push out, by its years and by what stays there; and the
        /// largest that anyone can enter.
        /// </summary>
        List<ChainNet.Node> Telling()
        {
            List<ChainNet.Node> all = new List<ChainNet.Node>(ChainMoatWords.Told), deep = new List<ChainNet.Node>(), open = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here || all.Contains(n) || ChainTreeLaw.Leaves(n) < 1 || ChainField.Now.Of(n) is not ChainField.Moat m) continue;
                if (m.IsDeep) deep.Add(n);
                else if (!m.Any) open.Add(n);
            }

            float Hard(ChainNet.Node n) => Mathf.Min(ChainField.Now.Of(n).years, ChainMoatWords.Most) * Mathf.Sqrt((float)ChainTreeLaw.Leaves(n));
            deep.Sort((a, b) => Hard(b).CompareTo(Hard(a)));
            open.Sort((a, b) => ChainTreeLaw.Leaves(b).CompareTo(ChainTreeLaw.Leaves(a)));
            List<ChainNet.Node> top = ChainMoatWords.Top(net).FindAll(deep.Contains), more = new List<ChainNet.Node>();
            top.Sort((a, b) => b.value.CompareTo(a.value));
            HashSet<int> had = new HashSet<int>();
            foreach (ChainNet.Node n in deep)
            {
                if (!top.Contains(n) && had.Add(n.chain)) more.Add(n);
            }

            for (int i = 0; i < more.Count && all.Count < Wide; i++)
            {
                if (i < 2 && i < top.Count) all.Add(top[i]);
                all.Add(more[i]);
                if (i < 2 && i < open.Count) all.Add(open[i]);
            }

            if (all.Count > Wide) all.RemoveRange(Wide, all.Count - Wide);

            return all;
        }

        /// <summary>Whether it is one of those called by name when one asks who is hard to push out.</summary>
        public bool Speaks(ChainNet.Node n)
        {
            foreach (Said s in asked)
            {
                if (s.Node == n || s.With == n) return true;
            }

            return false;
        }

        Said Make(ChainNet.Node n, int rank)
        {
            Said s = new Said { Node = n, Word = ChainField.Now.Of(n).Name };
            for (int k = 0; k < 3; k++)
            {
                s.At[k] = new LabelSpec
                {
                    // before the names of those who own it all
                    Text = Text(s), Fixed = true, Hidden = true, OnTop = true, SizePx = Px, Color = Color.Lerp(Color.white, n.Tint, 0.07f), Candidates = false, Priority = 190 - rank,
                    Align = k == 0 ? TextAlignmentOptions.Left : k == 1 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center, OnClick = () => Click(n)
                };
                specs.Add(s.At[k]);
            }

            return s;
        }

        static string Text(Said s) => s.With == null ? $"{s.Node.Brief}\n<size=85%><alpha=#B4>{s.Word}" : $"{s.Node.Brief}, {s.With.Brief}\n<size=85%><alpha=#B4>{s.Word}s";

        /// <summary>Asked who is hard to push out one goes to the moat itself, else to the thing.</summary>
        static void Click(ChainNet.Node n)
        {
            if (FrontierState.Lens == Lens.Power) ChainMoat.Open(n);
            else FrontierState.Picked = ChainLayer.PickOf(n);
        }

        public void Hide(GraphContext ctx) => Turn(ctx, null);

        public void Clear() => UnityEngine.Object.Destroy(hairs);

        void Dark(List<Said> all)
        {
            foreach (Said s in all)
            {
                foreach (LabelSpec l in s.At) l.Hidden = true;
                s.Place = -1;
                s.Line = 0;
                s.Way = Vector2.zero;
                s.Lost = false;
            }

            Under(all, false);
            version = -1;
            (step, again) = (0, 0);
            placed = false;
            moved = true;
            hair.enabled = false;
            Written.Clear();
            Lines.Clear();
        }

        /// <summary>Other names stand there now, or none.</summary>
        void Turn(GraphContext ctx, List<Said> to)
        {
            if (on == to) return;
            if (on != null) Dark(on);
            on = to;
            look = 0;
            // the tree writes the others itself, and these again once they are given back
            for (int k = held.Count - 1; k >= 0; k--) Give(k);
            if (on != null) Hold();
            ctx.Labels.MarkDirty();
        }

        /// <summary>Takes the names that stand here from the tree. At every look, for another part may only now have given back what it had taken.</summary>
        void Hold()
        {
            for (int i = 0; i < ChainNames.Ranks.Length; i++)
            {
                // to that question a name without its word says nothing
                if (on == asked || Told(i))
                {
                    if (!float.IsNaN(ChainNames.Ranks[i])) continue;
                    ChainNames.Rank(i, 0);
                    if (!held.Contains(i)) held.Add(i);
                }
                else if (held.Contains(i)) Give(held.IndexOf(i));
            }
        }

        /// <summary>Gives one back, if nobody else has taken it meanwhile.</summary>
        void Give(int k)
        {
            if (ChainNames.Ranks[held[k]] == 0) ChainNames.Rank(held[k], float.NaN);
            held.RemoveAt(k);
        }

        /// <summary>
        /// Whether another part calls it by its name ("what if it stops"): then the tree writes that, and only the word under it comes from
        /// here.
        /// </summary>
        static bool Called(Said s) => ChainNames.Ranks[s.Node.Index] > 0 || s.With != null && ChainNames.Ranks[s.With.Index] > 0;

        /// <param name="here">These stand on the tree now.</param>
        static void Under(List<Said> all, bool here)
        {
            foreach (Said s in all)
            {
                int i = s.Node.Index;
                string line = ChainNames.Lines[i];
                bool called = here && ChainNames.Ranks[i] > 0;
                if (called && string.IsNullOrEmpty(line)) ChainNames.Under(i, s.Word);
                else if (!called && line == s.Word) ChainNames.Under(i, null);
            }
        }

        /// <summary>Whether its name stands here while nothing is asked.</summary>
        bool Told(int node)
        {
            foreach (Said s in rest)
            {
                if (s.Node.Index == node) return !s.Lost;
            }

            return false;
        }

        /// <param name="rested">Nothing on the tree has moved for a while.</param>
        public void Tick(GraphContext ctx, CameraRig rig, bool rested)
        {
            // another part has the names for itself: nothing is given back before it gives them back
            if (!ChainLentNames.Has(null))
            {
                if (version < 0) return;
                Dark(on);
                ctx.Labels.MarkDirty();
                return;
            }

            bool still = ChainRoot.Shown > 0.85f && ChainState.Settled01 > 0.6f && ChainScene.Resting && !ChainScene.Before && ChainState.Shock == null && ChainState.Picked == null && ChainState.Land < 0;
            Turn(ctx, !still ? null : FrontierState.Lens == Lens.Power ? ChainMoatLayer.Asks > 0.7f ? asked : null : FrontierState.Lens == Lens.People ? rest : null);
            if (on == null) return;
            if (upright != ChainRoot.Upright)
            {
                upright = ChainRoot.Upright;
                foreach (LabelSpec l in specs)
                {
                    l.SizePx = ChainLetters.Px(Px);
                    string says = l.Text;
                    ctx.Labels.SetText(l, "");
                    ctx.Labels.SetText(l, says);
                }
            }

            Camera cam = rig.Cam;
            float scale = LabelSystem.UiScale;
            Vector3 from = cam.transform.position;
            Quaternion way = cam.transform.rotation, turn = ChainRoot.Transform.rotation;
            bool same = rested && from == eye && way == looks && turn == turned;
            (eye, looks, turned) = (from, way, turn);
            if (!same) (moved, again) = (true, 0);
            look -= GraphTime.Delta;
            bool looked = look <= 0 && (step > 0 || moved) && Look(ctx, cam, scale, same || !placed);
            if (look <= 0 && step == 0)
            {
                look = 0.25f;
                Hold();
                if (!moved && again < Agains && (changed || Struck(ctx, scale)))
                {
                    moved = true;
                    again++;
                }
            }

            if (version != ChainNames.Version)
            {
                // somebody has given names back, or calls some: at once, or for a while they stand there twice
                Hold();
                Under(on, true);
                version = ChainNames.Version;
                drawn = false;
            }

            if (same && !looked && drawn) return;

            // whose name stands at the pointer needs no other
            ChainNet.Node pointed = FrontierPicks.Hovered?.Data as ChainNet.Node;
            int most = ChainRoot.Upright ? Upright : Wide;
            float slower = Mathf.Exp(-GraphTime.Delta / 0.1f);
            drawn = true;
            for (int k = 0; k < on.Count; k++)
            {
                Said s = on[k];
                s.Way = (s.Way * slower).sqrMagnitude < 0.1f ? Vector2.zero : s.Way * slower;
                drawn &= s.Way == Vector2.zero;
                bool there = s.Place >= 0 && !s.Lost && k < most && !(pair && k == 1) && !(pointed != null && pointed == s.Node && s.With == null) && !Called(s);
                for (int side = 0; side < 3; side++)
                {
                    LabelSpec l = s.At[side];
                    bool show = there && side == Places[s.Place].side;
                    if (l.Hidden == show)
                    {
                        l.Hidden = !show;
                        ctx.Labels.MarkDirty();
                    }

                    if (!show) continue;
                    Vector3 at = ChainRoot.ToWorld(Anchor(s, side, cam, scale, out Vector2 half));
                    Vector2 off = Off(s.Place, half) + s.Way;
                    if ((at - l.Data).sqrMagnitude < 1e-10f && (off - l.PixelOffset).sqrMagnitude < 0.04f) continue;
                    l.Data = at;
                    l.PixelOffset = off;
                    ctx.Labels.MarkDirty();
                }

                bool line = there && s.Place >= Away;
                s.Line = line ? Mathf.MoveTowards(s.Line, 1, GraphTime.Delta / 0.35f) : 0;
                drawn &= !line || s.Line >= 1;
            }

            Hairs(cam, scale);
        }

        /// <summary>Where the names of others stand on the screen. What the tree has written of these here goes as soon as they are placed.</summary>
        void Others(GraphContext ctx, float scale)
        {
            told.Clear();
            others.Clear();
            ctx.Labels.Shown(told);
            foreach ((LabelSpec spec, Rect r, float em) in told)
            {
                bool own = ReferenceEquals(spec.Owner, owner);
                for (int k = 0; k < on.Count && !own; k++) own = !Called(on[k]) && spec.Text?.StartsWith(on[k].Node.Brief, StringComparison.Ordinal) == true;
                if (!own) others.Add(new Rect(r.x - 4 * scale, r.y - 0.2f * em, r.width + 8 * scale, r.height + 0.4f * em));
            }
        }

        /// <summary>Whether a hairline runs through the name of another.</summary>
        bool Struck(GraphContext ctx, float scale)
        {
            if (Lines.Count == 0) return false;
            Others(ctx, scale);
            foreach ((Vector2 a, Vector2 b) in Lines)
            {
                foreach (Rect r in others)
                {
                    if (Cuts(a, b, r)) return true;
                }
            }

            return false;
        }

        /// <summary>Lays the hairlines anew, as they are seen from here.</summary>
        void Hairs(Camera cam, float scale)
        {
            bool any = false;
            for (int k = 0; k < Wide; k++)
            {
                bool line = cam != null && k < on.Count && on[k].Line > 0;
                Vector4 way = default;
                Vector3 at = default;
                if (line)
                {
                    at = Anchor(on[k], Places[on[k].Place].side, cam, scale, out Vector2 half);
                    (Vector2 from, Vector2 to) = Hair(on[k], on[k].Place, half);
                    from += on[k].Way;
                    way = scale * new Vector4(to.x, to.y, from.x, from.y);
                    any = true;
                }

                for (int c = 0; c < 4; c++)
                {
                    corners[4 * k + c] = at;
                    ends[4 * k + c] = way;
                    which[4 * k + c] = new Vector2(c, line ? on[k].Line : 0);
                }
            }

            if (hair != null)
            {
                if (hair.enabled != any) hair.enabled = any;
                if (!any) return;
            }

            hairs.SetVertices(corners);
            hairs.SetUVs(0, ends);
            hairs.SetUVs(1, which);
        }

        /// <summary>From where to where its hairline runs: from the near end of the letters to the edge of what they speak of (px of a screen 1080 high from there).</summary>
        static (Vector2 from, Vector2 to) Hair(Said s, int place, Vector2 half)
        {
            Vector2 off = Off(place, half);
            // one that stands higher sends it off under that part of the word that is nearest
            float wide = 0.4f * Mathf.Max(20, s.At[2].Width);
            if (Places[place].side == 2) return (new Vector2(off.x - Mathf.Clamp(off.x, -wide, wide), off.y - 1.25f * ChainLetters.Px(Px)), new Vector2(0, 2));
            Vector2 from = new Vector2(off.x + (Places[place].side == 0 ? -5 : 5), off.y);
            float far = new Vector2(from.x / Mathf.Max(1, half.x), from.y / Mathf.Max(1, half.y)).magnitude;
            return (from, from * Mathf.Min(1, 1.03f / Mathf.Max(1e-3f, far)));
        }

        /// <summary>How far from where it is pinned a name's letters begin, px of a screen 1080 high.</summary>
        static Vector2 Off(int place, Vector2 half)
        {
            (int side, float up, float away, _) = Places[place];
            float line = ChainLetters.Px(Px);
            return side == 2 ? new Vector2(away, (Over + up) * line) : new Vector2((side == 0 ? 1 : -1) * (half.x + 9 + away), up * line + 1);
        }

        /// <summary>The place on the stage a name is pinned to at a side, and half the size of what stands there (px of a screen 1080 high).</summary>
        Vector3 Anchor(Said s, int side, Camera cam, float scale, out Vector2 half)
        {
            ChainGpu g = ChainGpu.Now;
            int i = s.Node.Index;
            if (s.With != null)
            {
                // two share it: it stands beside the outer one of them, or over the higher one
                int o = s.With.Index;
                bool other = side == 2 ? g.At[o].y > g.At[i].y : cam.WorldToScreenPoint(ChainRoot.ToWorld(g.At[o])).x > cam.WorldToScreenPoint(ChainRoot.ToWorld(g.At[i])).x == (side == 0);
                if (other) i = o;
            }

            half = Vector2.zero;
            if (side == 2) return g.At[i] + new Vector3(0, 1.02f * g.Tall[i], 0);
            Vector3 middle = g.At[i];
            float wide = 0.9f * g.Reach[i], high = 0.5f * g.Tall[i];
            if (ChainMoatLayer.FormOf(net.Nodes[i]) is MoatRings.Shape f)
            {
                // beside its rings, not on them
                float outer = MoatRings.Outer(f);
                middle = f.Middle;
                wide = Mathf.Max(outer, wide);
                high = Mathf.Max(high, outer * Mathf.Max(0.3f, f.Rise));
            }

            half = new Vector2(wide, high) * (ChainRoot.PixelsAtOne / Mathf.Max(1e-3f, cam.WorldToScreenPoint(ChainRoot.ToWorld(middle)).z) / scale);
            return middle;
        }

        /// <summary>
        /// One look at the screen, spread over frames so that none of them takes long: what shines; where things are; the best places of one
        /// name after the other; and in one order after the other which of those each has. Whether they are set now.
        /// </summary>
        /// <param name="rests">There is time to look for the best.</param>
        bool Look(GraphContext ctx, Camera cam, float scale, bool rests)
        {
            int most = Mathf.Min(on.Count, ChainRoot.Upright ? Upright : Wide);
            if (step == 0)
            {
                ground.Paint(cam, net, scale);
                (moved, weighed, ways) = (false, 0, 0);
            }
            else if (step == 1) Survey(ctx, cam, scale);
            else if (weighed < most)
            {
                for (int k = 0; k < (rests ? Each : Passes) && weighed < most; k++, weighed++)
                {
                    if (!(pair && weighed == 1)) Weigh(on[weighed], cam, scale, rests);
                }
            }
            else if (ways < (rests && most > 2 ? Orders : 1)) Arrange(ways++, most, scale);
            else
            {
                Set(most, cam, scale);
                step = 0;
                return true;
            }

            step++;
            return false;
        }

        /// <summary>Where all things are on the screen, and the names of others; and whether two share a word.</summary>
        void Survey(GraphContext ctx, Camera cam, float scale)
        {
            ChainGpu g = ChainGpu.Now;
            Rect part = ChainRoot.Free;
            free = new Rect(part.x * cam.pixelWidth, part.y * cam.pixelHeight, part.width * cam.pixelWidth, part.height * cam.pixelHeight);
            // on a tall screen they stand under the golden ring, as the names of the tree do
            if (ChainRoot.Upright)
            {
                float rim = ChainRing.Rim(p =>
                {
                    Vector3 s = cam.WorldToScreenPoint(ChainRoot.ToWorld(p));
                    return new Vector3(s.x, s.y, s.z > 0 ? ChainRoot.PixelsAtOne / s.z : 0);
                });
                free.yMax = Mathf.Min(free.yMax, rim);
            }
            bodies.Clear();
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                if (!net.Nodes[i].Here || g.Reach[i] <= 0.008f) continue;
                Body(cam, i, g.At[i], g.Reach[i], g.Tall[i]);
                if (ChainMoatLayer.Seen(i) is MoatRings.Shape f) Body(cam, i, f.Middle, MoatRings.Outer(f), 0.4f * MoatRings.Outer(f));
            }

            // two at the top that stand side by side share a word
            bool near = false;
            if (on.Count > 1 && on[0].Word == on[1].Word && !ChainField.Now.Of(on[0].Node).IsDeep)
            {
                Vector2 a = cam.WorldToScreenPoint(ChainRoot.ToWorld(g.At[on[0].Node.Index])), b = cam.WorldToScreenPoint(ChainRoot.ToWorld(g.At[on[1].Node.Index]));
                near = Mathf.Abs(a.x - b.x) < Together * scale && Mathf.Abs(a.y - b.y) < 0.45f * Together * scale;
            }

            pair = near;
            if (near != (on[0].With != null))
            {
                on[0].With = near ? on[1].Node : null;
                foreach (LabelSpec l in on[0].At) ctx.Labels.SetText(l, Text(on[0]));
            }

            Others(ctx, scale);
        }

        /// <summary>Each name goes to the place that is best for all of them.</summary>
        void Set(int most, Camera cam, float scale)
        {
            Written.Clear();
            Lines.Clear();
            changed = false;
            for (int n = 0; n < on.Count; n++)
            {
                Said s = on[n];
                if (n >= most || pair && n == 1)
                {
                    s.Place = -1;
                    continue;
                }

                Try t = s.Tries[s.Best];
                for (int side = 0; side < 3; side++) Pin(s, side, cam, scale);
                Rect now = Letters(s, t.Place, scale, out Vector2 from, out Vector2 to);
                if (s.Place != t.Place)
                {
                    // it glides there
                    if (s.Place >= 0 && !s.Lost) s.Way += (Letters(s, s.Place, scale, out _, out _).position - now.position) / scale;
                    if (s.Place < Away) s.Line = 0;
                }

                changed |= s.Place != t.Place || s.Lost != t.Dark;
                (s.Place, s.Lost) = (t.Place, t.Dark);
                if (s.Lost) continue;
                Written.Add(now);
                if (s.Place >= Away) Lines.Add((from, to));
            }

            placed = true;
        }

        void Pin(Said s, int side, Camera cam, float scale)
        {
            Vector3 at = Anchor(s, side, cam, scale, out Vector2 half);
            pins[side] = (cam.WorldToScreenPoint(ChainRoot.ToWorld(at)), half);
        }

        /// <summary>Finds its best places, each in another part of the screen, as if no other of these names were there.</summary>
        void Weigh(Said s, Camera cam, float scale, bool rests)
        {
            float unit = scale * scale, best = float.PositiveInfinity, dearer = (rests ? Dearer : Passingly) * unit;
            Vector2 low = new Vector2(1e6f, 1e6f), high = -low;
            for (int side = 0; side < 3; side++)
            {
                Pin(s, side, cam, scale);
                low = Vector2.Min(low, pins[side].at - scale * pins[side].half);
                high = Vector2.Max(high, pins[side].at + scale * pins[side].half);
            }

            // no place of it reaches farther
            Vector2 far = scale * new Vector2(Farthest + Mathf.Max(20, s.At[0].Width) + Margin, (5 * Row + Over) * ChainLetters.Px(Px) + Margin);
            Rect reach = Rect.MinMaxRect(low.x - far.x, low.y - far.y, high.x + far.x, high.y + far.y);
            bool broad = false;
            large = 1;
            its.Clear();
            theirs.Clear();
            written.Clear();
            foreach ((Vector4 at, int node) in bodies)
            {
                if (node == s.Node.Index || s.With != null && node == s.With.Index)
                {
                    its.Add(at);
                    large = Mathf.Max(large, at.z);
                    broad |= node == s.Node.Index && at.z > Broad * scale;
                }
                else if (at.z > 2.5f * scale && at.x + at.z > reach.xMin && at.x - at.z < reach.xMax && at.y + at.w > reach.yMin && at.y - at.w < reach.yMax) theirs.Add(at);
            }

            foreach (Rect o in others)
            {
                if (o.Overlaps(reach)) written.Add(o);
            }

            int found = 0;
            for (; found < Places.Length; found++)
            {
                float own = found >= Away || !broad ? Places[found].cost : Places[found].side == 2 ? 0 : Places[found].cost + Aside;
                if (found > Away && (own - Freer) * unit >= best + dearer) break;
                all[found] = Cost(s, found, cam.pixelHeight, scale, (own - (found == s.Place ? Freer : 0)) * unit, best + dearer);
                best = Mathf.Min(best, all[found].Cost);
            }

            s.Count = 0;
            for (int most = rests ? Tried : Passing; s.Count < most;)
            {
                int least = -1;
                for (int k = 0; k < found; k++)
                {
                    if (all[k].Cost < best + dearer && (least < 0 || all[k].Cost < all[least].Cost)) least = k;
                }

                if (least < 0) break;
                Try t = s.Tries[s.Count++] = all[least];
                // one just beside it is no other place
                for (int k = 0; k < found; k++)
                {
                    Vector2 off = all[k].Box.position - t.Box.position;
                    if (Mathf.Abs(off.x) < 0.4f * t.Box.width && Mathf.Abs(off.y) < 0.4f * t.Box.height) all[k].Cost = float.PositiveInfinity;
                }
            }
        }

        /// <summary>
        /// Chooses for each name one of its places so that all together cost least, and keeps that if it is better than in the orders before.
        /// The first goes out from where they stand; the others, for which there is time when the tree rests, from nothing: the first of them
        /// first, the last first, those with the least choice first, or from the middle on.
        /// </summary>
        void Arrange(int way, int most, float scale)
        {
            for (int n = 0; n < most; n++)
            {
                Said s = on[n];
                if (pair && n == 1) s.Count = 0;
                s.Pick = -1;
                for (int k = 0; k < s.Count && way == 0; k++)
                {
                    if (s.Tries[k].Place == s.Place) s.Pick = k;
                }

                order[n] = way < 2 || way == 3 ? n : way == 2 ? most - 1 - n : (n + (way - 3) * most / 3) % most;
                for (int k = n; way == 3 && k > 0 && Choice(on[order[k]]) > Choice(on[order[k - 1]]); k--) (order[k], order[k - 1]) = (order[k - 1], order[k]);
            }

            bool still = false;
            for (int round = 0; round < 4 && !still; round++)
            {
                still = true;
                for (int n = 0; n < most; n++)
                {
                    Said s = on[order[n]];
                    int pick = -1;
                    float cheap = float.PositiveInfinity;
                    for (int k = 0; k < s.Count; k++)
                    {
                        float cost = s.Tries[k].Cost + Among(s, k, most, scale);
                        if (cost < cheap) (cheap, pick) = (cost, k);
                    }

                    still &= pick == s.Pick;
                    s.Pick = pick;
                }
            }

            float sum = 0;
            for (int n = 0; n < most; n++)
            {
                if (on[n].Pick >= 0) sum += on[n].Tries[on[n].Pick].Cost + 0.5f * Among(on[n], on[n].Pick, most, scale);
            }

            if (way > 0 && sum >= least) return;
            least = sum;
            for (int n = 0; n < most; n++) on[n].Best = on[n].Pick;
        }

        /// <summary>By how much its fourth best place is worse than its best: the more, the less choice it has.</summary>
        static float Choice(Said s) => s.Count == 0 ? 0 : s.Tries[Mathf.Min(3, s.Count - 1)].Cost - s.Tries[0].Cost;

        /// <summary>What one of its places costs beside the names that have theirs.</summary>
        float Among(Said s, int k, int most, float scale)
        {
            float cost = 0;
            for (int n = 0; n < most; n++)
            {
                if (on[n] != s && on[n].Pick >= 0) cost += Both(s.Tries[k], on[n].Tries[on[n].Pick], scale);
            }

            return cost;
        }

        /// <summary>What it costs that two stand where they stand: they touch, or the hairline of one runs through the other or over its line.</summary>
        static float Both(in Try a, in Try b, float scale)
        {
            if (a.Dark || b.Dark) return 0;
            float unit = scale * scale, cost = 0, room = 10 * scale, w = Mathf.Min(a.Box.xMax, b.Box.xMax) - Mathf.Max(a.Box.xMin, b.Box.xMin) + room, h = Mathf.Min(a.Box.yMax, b.Box.yMax) - Mathf.Max(a.Box.yMin, b.Box.yMin) + room;
            // two that touch are one too many for whoever writes them
            if (w > 0 && h > 0) cost = 12 * w * h + 300 * unit;
            bool line = a.Place >= Away, other = b.Place >= Away;
            if (line && Cuts(a.From, a.To, b.Box) || other && Cuts(b.From, b.To, a.Box)) cost += Through * unit;
            if (line && other && Left(a.From, a.To, b.From) * Left(a.From, a.To, b.To) < 0 && Left(b.From, b.To, a.From) * Left(b.From, b.To, a.To) < 0) cost += Crosses * unit;
            return cost;
        }

        /// <summary>The part of the screen that is free for them, px.</summary>
        Rect free;

        void Body(Camera cam, int node, Vector3 at, float wide, float tall)
        {
            Vector3 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(at));
            if (p.z > 0) bodies.Add((new Vector4(p.x, p.y, wide * ChainRoot.PixelsAtOne / p.z, tall * ChainRoot.PixelsAtOne / p.z), node));
        }

        /// <summary>How far a body is from the letters, 0 where it lies under them.</summary>
        static float Gap(in Rect r, in Vector4 b)
        {
            float x = Mathf.Max(0, Mathf.Max(b.x - b.z - r.xMax, r.xMin - b.x - b.z)), y = Mathf.Max(0, Mathf.Max(b.y - b.w - r.yMax, r.yMin - b.y - b.w));
            return Mathf.Sqrt(x * x + y * y);
        }

        /// <summary>
        /// What it costs to stand at a place, beside what that costs of itself: plates and wood under the letters; that it could be taken for
        /// another one's; what its hairline runs over; the names of others. As soon as that is more than is of any use it is enough.
        /// </summary>
        Try Cost(Said s, int place, float high, float scale, float cost, float least)
        {
            Rect r = Letters(s, place, scale, out Vector2 from, out Vector2 to);
            float unit = scale * scale;
            if (r.xMin < free.xMin || r.xMax > free.xMax || r.yMin < free.yMin || r.yMax > free.yMax) cost += 1e6f;
            // where the interface has its first words
            if (!ChainRoot.Upright && r.xMin < 450 * scale && r.yMax > high - 200 * scale) cost += 1e5f;
            float light = ground.Under(r, Fair, out float more);
            Try t = new Try { Place = place, Box = r, From = from, To = to, Dark = more > (s.Lost ? Found : Lost) };
            t.Cost = cost += r.width * r.height * (Glints * light + Shines * more) + (t.Dark ? Unread * unit : 0);
            if (cost >= least) return t;
            if (place >= Away) cost += Runs * ground.Along(from, to) * unit;
            foreach (Rect o in written)
            {
                if (r.Overlaps(o)) cost += Hides * unit;
                if (place >= Away && Cuts(from, to, o)) cost += Through * unit;
            }

            t.Cost = cost;
            if (cost >= least) return t;
            // a line says whose it is, unless the name leans on another thing
            float clear = 9 * scale;
            if (place < Away)
            {
                clear = float.PositiveInfinity;
                foreach (Vector4 b in its) clear = Mathf.Min(clear, Gap(r, b));
                clear -= 2 * scale;
            }

            Vector2 low = Vector2.Min(from, to), top = Vector2.Max(from, to);
            foreach (Vector4 b in theirs)
            {
                if (place >= Away && b.x - b.z < top.x && b.x + b.z > low.x && b.y - b.w < top.y && b.y + b.w > low.y && Cuts(from, to, new Rect(b.x - b.z, b.y - b.w, 2 * b.z, 2 * b.w))) cost += Meets * Mathf.Clamp(b.z / (From * scale), 1, Broader) * unit;
                if (b.x - b.z - r.xMax >= clear || r.xMin - b.x - b.z >= clear || b.y - b.w - r.yMax >= clear || r.yMin - b.y - b.w >= clear || b.z <= 5 * scale) continue;
                float gap = Gap(r, b);
                if (gap < clear) cost += (gap > 0 ? 1 : 2) * Astray * Mathf.Min(1, b.z / large) * unit;
            }

            t.Cost = cost;
            return t;
        }

        /// <summary>On which side of a line a point lies: above 0 on the left.</summary>
        static float Left(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);

        /// <summary>Whether a line runs through a part of the screen.</summary>
        static bool Cuts(Vector2 a, Vector2 b, in Rect r)
        {
            float from = 0, to = 1;
            for (int k = 0; k < 2; k++)
            {
                float way = b[k] - a[k], low = r.min[k] - a[k], high = r.max[k] - a[k];
                if (Mathf.Abs(way) < 1e-4f)
                {
                    if (low > 0 || high < 0) return false;
                    continue;
                }

                from = Mathf.Max(from, Mathf.Min(low / way, high / way));
                to = Mathf.Min(to, Mathf.Max(low / way, high / way));
            }

            return from < to;
        }

        /// <summary>What the letters of the name that is being placed cover, and from where to where its hairline runs, px.</summary>
        Rect Letters(Said s, int place, float scale, out Vector2 from, out Vector2 to)
        {
            int side = Places[place].side;
            (Vector2 p, Vector2 half) = pins[side];
            (from, to) = Hair(s, place, half);
            (from, to) = (p + from * scale, p + to * scale);
            p += Off(place, half) * scale;
            float w = Mathf.Max(20, s.At[side].Width) * scale, h = 2.3f * ChainLetters.Px(Px) * scale;
            return new Rect(side == 0 ? p.x : side == 1 ? p.x - w : p.x - 0.5f * w, p.y - 0.5f * h, w, h);
        }
    }
}
