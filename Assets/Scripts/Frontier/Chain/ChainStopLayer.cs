using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What one sees while something has stopped, beside the wood that runs dry and the leaves that fall: the open wood where its limbs
    /// were cut through, what drips out of it as long as anything still runs there, a dotted outline where a crown hung (ChCut.shader),
    /// and the names with a word for what is left. The tree has gathered round what stopped (<see cref="ChainStory"/> says who belongs
    /// there and who is named); the camera goes where all of it can be seen.
    /// </summary>
    public sealed class ChainStopLayer : GraphLayer
    {
        public override int Order => 74;

        /// <summary>Cut ends at the same time (as in ChCut.shader); dots on the outline of a crown; drops that fall from one end.</summary>
        const int Ends = 48, Dots = 96, Drops = 10, Shades = 8;

        /// <summary>How brightly the open wood shines in the month of the cut, and for good; and after how many months it has sunk to a third.</summary>
        const float Fresh = 1.15f, Old = 0.09f, Cools = 1.4f;

        /// <summary>Letters, label pixels: a finger's screen is held further off its letters' size.</summary>
        static float NameSize => Mathf.Max(ChainRoot.Upright ? 18.5f : 17f, Floor);

        static float MainSize => Mathf.Max(ChainRoot.Upright ? 21f : 20f, Floor);

        /// <summary>In a small window no line under a crown is under 13 px (the second is a little smaller than the name).</summary>
        static float Floor => 13 / (0.94f * Mathf.Max(0.1f, ScreenLayout.LabelScale));

        /// <summary>All labels are drawn a little faint, so that a picked one stands out; what a stop does must be read at once.</summary>
        const float Strong = 1 / 0.85f;

        static readonly int LightId = Shader.PropertyToID("_Light"), EndsId = Shader.PropertyToID("_ChEnds"), ShadeId = Shader.PropertyToID("_ChShade"), BoxId = Shader.PropertyToID("_ChShadeBox"),
            BackId = Shader.PropertyToID("_ChBack");

        ChainNet net;
        GraphContext context;
        MeshRenderer faces, drips, outlines, shades;
        readonly Vector4[] ends = new Vector4[Ends], shade = new Vector4[Shades], box = new Vector4[Shades];
        readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>(160);

        sealed class Name
        {
            public ChainNet.Node Node;
            public LabelSpec Spec;
            public string Said;

            /// <summary>Of what its words were made last: how much is left, the month, and whether all runs again.</summary>
            public float Left, Since;
            public bool Back;

            /// <summary>Half as wide and as high as its letters, label pixels; what one sees of its crown (<see cref="ChainSpots.Outline"/>); and the places it may take, the best first.</summary>
            public Vector2 Half;
            public Rect Shape;
            public ChainSpots.Spot[] Spots;

            /// <summary>The limb and the place on it where a way that is closed has its ring; and that ring, half as wide and as high.</summary>
            public ChainNet.Link Limb;
            public float On;
            public Vector2 Ring;

            /// <summary>Where its thing is, as the tree is measured; and the middle and half of what is seen of it from there, label pixels.</summary>
            public Vector3 Thing;
            public Vector2 Middle, Crown;
        }

        ChainHairs hairs;

        readonly List<Name> names = new List<Name>();
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        LabelSpec sum;
        int summed;
        ChainStory told;
        readonly ChainHush hush = new ChainHush();
        CameraPose? back;
        int laid = -1;
        float centre, steps;
        Vector3 under;
        bool waits;

        /// <summary>In how many rows the line about all that goes on stands, and whether there is no place for it; the view it was laid for, and the slab then.</summary>
        int broken;
        bool nowhere;

        CameraPose aimed;
        int slabbed;
        readonly List<Vector3> hung = new List<Vector3>();

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            context = ctx;
            told = null;
            faces = null;
            names.Clear();
            if (net == null || ChainState.Net == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            faces = AddMesh("Open wood", Faces(), Paint(null, (int)RenderQueue.Geometry + 21, true));
            drips = AddMesh("Last drops", Drips(), Paint("CH_DRIPS", GraphMaterials.QueueLife + 51, false));
            outlines = AddMesh("Where crowns hung", Outlines(), Paint("CH_DOTS", GraphMaterials.QueueLife + 50, false));
            shades = AddMesh("Shades", Corners(), Paint("CH_SHADE", 3900, false));
            shades.sharedMaterial.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
            shades.enabled = false;
            hairs = new ChainHairs((mesh, paint) => AddMesh("Hairlines", mesh, paint));
            Array.Clear(shade, 0, Shades);
            Shows(false);
            ChainState.ShockChanged += Changed;
            called = null;
            // what one points at among what might stop stands out, with the limbs that stand on it
            ChainState.BodyLight.Add(n => ChainOffer.Pointed == null ? (float?)null : ChainOffer.Pointed.Lights(n) ? 1.2f : 0.16f);
            ChainState.StreamLight.Add(l => ChainOffer.Pointed == null ? (float?)null : ChainOffer.Pointed.Lights(l.From) ? 1 : 0.1f);
        }

        internal static Material Paint(string kind, int queue, bool solid)
        {
            Material m = new Material(Shader.Find("Why/ChCut")) { name = "Chain cut " + kind, renderQueue = queue };
            if (kind != null) m.EnableKeyword(kind);
            m.SetFloat("_Dst", solid ? 0 : 1);
            m.SetFloat("_Solid", solid ? 1 : 0);
            return m;
        }

        // ---- the meshes: they only say which end, which dot

        static Mesh Faces()
        {
            const int Rings = 5, Round = 28;
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            for (int e = 0; e < Ends; e++)
            {
                int first = at.Count;
                for (int r = 0; r <= Rings; r++)
                {
                    for (int s = 0; s <= Round; s++) at.Add(new Vector3(e, r / (float)Rings, s / (float)Round));
                }

                for (int r = 0; r < Rings; r++)
                {
                    for (int s = 0; s < Round; s++)
                    {
                        int a = first + r * (Round + 1) + s, b = a + Round + 1;
                        index.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
                }
            }

            Mesh m = new Mesh { name = "Chain open wood", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        static Mesh Drips()
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector2> of = new List<Vector2>();
            List<int> index = new List<int>();
            for (int i = 0; i < 3 * Ends * Drops; i++)
            {
                int drop = i / 3 % Drops;
                index.Add(i);
                at.Add(new Vector3(i / 3 / Drops, drop, (drop + 0.5f) / Drops));
                of.Add(new Vector2(0, i % 3));
            }

            Mesh m = new Mesh { name = "Chain drips", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at);
            m.SetUVs(0, of);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        static Mesh Corners()
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector2> of = new List<Vector2>();
            List<int> index = new List<int>();
            for (int i = 0; i < Shades; i++)
            {
                for (int c = 0; c < 4; c++)
                {
                    at.Add(new Vector3(i, 0, 0));
                    of.Add(new Vector2(2 * (c % 2) - 1, 2 * (c / 2) - 1));
                }

                index.AddRange(new[] { 4 * i, 4 * i + 1, 4 * i + 2, 4 * i + 2, 4 * i + 1, 4 * i + 3 });
            }

            Mesh m = new Mesh { name = "Chain shades" };
            m.SetVertices(at);
            m.SetUVs(0, of);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        /// <summary>Round the crown of each thing, as it looks from the side: how far it reaches in each direction, each dot as far from the next as the others.</summary>
        Mesh Outlines()
        {
            const int Fine = 720;
            List<Vector3> at = new List<Vector3>();
            List<Vector2> of = new List<Vector2>();
            List<int> index = new List<int>();
            Vector2[] edge = new Vector2[Fine + 1];
            float[] far = new float[Fine + 1];
            foreach (ChainNet.Node n in net.Nodes)
            {
                ChainPad pad = ChainLeavesLayer.PadOf(net, n.Index);
                if (pad == null) continue;
                for (int k = 0; k <= Fine; k++)
                {
                    float turn = 2 * Mathf.PI * k / Fine;
                    Vector2 d = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                    float most = 0.25f;
                    for (int j = 0; j < pad.Lobe.Length; j++)
                    {
                        Vector2 c = pad.Lobe[j];
                        float r = 1.02f * pad.Wide[j], on = Vector2.Dot(c, d), off = r * r - (c - on * d).sqrMagnitude;
                        if (off > 0) most = Mathf.Max(most, on + Mathf.Sqrt(off));
                    }

                    edge[k] = most * d;
                    far[k] = k == 0 ? 0 : far[k - 1] + (edge[k] - edge[k - 1]).magnitude;
                }

                for (int k = 0, j = 0; k < Dots; k++)
                {
                    float want = far[Fine] * k / Dots;
                    while (far[j + 1] < want) j++;
                    Vector2 p = Vector2.Lerp(edge[j], edge[j + 1], Mathf.InverseLerp(far[j], far[j + 1], want));
                    for (int c = 0; c < 3; c++)
                    {
                        index.Add(at.Count);
                        at.Add(new Vector3(p.x, p.y, k));
                        of.Add(new Vector2(n.Index, c));
                    }
                }
            }

            Mesh m = new Mesh { name = "Chain outlines", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at);
            m.SetUVs(0, of);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        void Shows(bool on)
        {
            if (faces.enabled != on) faces.enabled = drips.enabled = outlines.enabled = on;
        }

        // ---- when something stops, and when it runs again

        void Changed()
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            bool here = FrontierRoot.Here && FrontierMode.Now == Mode.Why && rig != null;
            if (told == null) back = rig != null && !rig.Flying && ChainState.Picked == null ? rig.Pose : (CameraPose?)null;
            told = ChainState.Story;
            Unname();
            waits = told != null;
            if (told != null)
            {
                hush.Only(None);
                return;
            }

            if (here && ChainState.Main == null && ChainState.Land < 0) rig.FlyTo(back ?? ChainRoot.Opening(), 1.8f);
            back = null;
        }

        /// <summary>On a screen held upright: how high the picture of the stop may reach under the longest sentence of its headline, in heights from the middle.</summary>
        internal static float Top { get; private set; } = 0.31f;

        /// <summary>All that is told, and the ground under it, on the free part of the screen.</summary>
        CameraPose View()
        {
            ChainForm form = ChainForm.Now;
            List<Vector3> places = new List<Vector3>();
            float over = ChainRoot.Upright ? 0.55f : 0.42f;
            void Hold(ChainNet.Node n)
            {
                ChainForm.Body b = form.Of(n);
                places.Add(b.At - new Vector3(b.Broad + 0.1f, 0, 0));
                places.Add(b.At + new Vector3(b.Broad + 0.1f, 0, 0));
                places.Add(b.At + new Vector3(0, b.Tall + (told.Named.Contains(n) ? over : 0.05f), 0));
                // a root, with its fingers
                if (b.At.y < form.Ground) places.Add(b.At - new Vector3(0, b.Tall + 0.12f, 0));
            }

            foreach (ChainNet.Node n in told.All()) Hold(n);
            float least = float.PositiveInfinity, most = float.NegativeInfinity;
            foreach (Vector3 p in places) (least, most) = (Mathf.Min(least, p.x), Mathf.Max(most, p.x));
            centre = 0.5f * (least + most);
            places.Add(new Vector3(centre, form.Ground - 0.40f, 0));
            // what else stands may reach higher than all that, up to the menu
            float high = float.NegativeInfinity;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && ChainTreeLaw.Leaves(n) > 0) high = Mathf.Max(high, form.Of(n).At.y + form.Of(n).Tall);
            }

            if (high > form.Ground) places.Add(new Vector3(centre, high - 0.15f, 0));
            Rect free = ChainRoot.Free;
            // where no land lies under it, the line about all that goes on stands under the lowest root: room for it is kept there
            float line = 0;
            if (!ChainLandLayer.Stops)
            {
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (Roots(n)) places.Add(Bottom(n));
                }

                float screen = ScreenLayout.Height / Mathf.Max(0.1f, ScreenLayout.LabelScale);
                line = (2 * LineHalf(ChainRoot.Upright ? 2 : 1).y + 16) / screen;
            }

            if (!ChainRoot.Upright) free = Rect.MinMaxRect(0.10f, 0.135f + line, 0.90f, 0.93f);
            else
            {
                free.yMin += line;
                // under the longest that the headline will say
                foreach (string words in ChainWords.Told(told)) free.yMax = Mathf.Min(free.yMax, 1 - (UI.FrontierReadout.FootOf(words) + 10) / UiFactory.CanvasSize.y);
                Top = free.yMax - 0.5f;
            }

            CameraPose pose = ChainRoot.Frame(places, free, ChainRoot.Pitch, 0);
            // where a whole land stands still, the lands lie under the ground
            return ChainLandLayer.Stops ? ChainLandLayer.Room(pose, places, free.yMax - 0.5f, true) : pose;
        }

        /// <summary>A thing in the ground, whose root one sees; and how deep its fingers reach.</summary>
        static bool Roots(ChainNet.Node n) => n.Here && ChainTreeLaw.Leaves(n) > 0 && ChainForm.Now.Of(n).At.y < ChainForm.Now.Ground;

        static Vector3 Bottom(ChainNet.Node n)
        {
            ChainForm.Body b = ChainForm.Now.Of(n);
            return b.At - new Vector3(0, Mathf.Max(b.Tall, 0.86f * (0.35f + 2.6f * b.Knot)), 0);
        }

        /// <summary>Half as wide and as high as the line about all that goes on, label pixels, in its longest words.</summary>
        static Vector2 LineHalf(int lines)
        {
            int rows = 0, letters = 0;
            foreach (string row in ChainWords.StillDone(2, lines).Split('\n')) (rows, letters) = (rows + 1, Mathf.Max(letters, row.Length));
            return NameSize * new Vector2(0.24f * letters + 0.1f, 0.1f + 0.6f * rows);
        }

        // ---- the names

        /// <summary>The names of the stop take the place of all others.</summary>
        void Call()
        {
            names.Clear();
            specs.Clear();
            for (int k = 0; k < told.Named.Count; k++)
            {
                ChainNet.Node n = told.Named[k];
                bool main = told.Stopped(n);
                Name name = new Name { Node = n };
                if (n == told.Main) (name.Limb, name.On) = ChainClampsLayer.Closed(told);
                name.Spec = new LabelSpec
                {
                    Text = ChainWords.Label(n) + "\n\u2248 10 months left", Fixed = true, OnTop = true, Hidden = true, Align = TextAlignmentOptions.Center, SizePx = main ? MainSize : NameSize, Priority = 300 - k, Color = GraphStyle.Text
                };
                name.Shape = ChainSpots.Outline(ChainLeavesLayer.PadOf(net, n.Index));
                // as wide as "≈ 10 months left" or "stopped"; where money fails to come, as the longest this name will say from the bar's first
                // step on. In the weeks before it, hardly anything is missed yet: room for those words would leave names out all the years after
                int letters = main ? 8 : 15;
                for (int m = 3; !main && m <= ChainShock.Months; m += 3)
                {
                    string said = told.Under(n, ChainState.Shock.LeftAfter(n.Index, m), m);
                    if (said.EndsWith("income left", StringComparison.Ordinal)) letters = Mathf.Max(letters, said.Length);
                }

                name.Half = name.Spec.SizePx * new Vector2(Mathf.Max(0.29f * ChainWords.Label(n).Length, 0.25f * letters), 1.15f);
                names.Add(name);
                specs.Add(name.Spec);
            }

            sum = new LabelSpec
            {
                // the longest it may say, for its room
                Text = ChainWords.StillDone(2, broken = ChainRoot.Upright ? 2 : 1), Fixed = true, OnTop = true, Hidden = true, Align = TextAlignmentOptions.Center, SizePx = NameSize, Priority = 400, Color = GraphStyle.Text
            };
            specs.Add(sum);
            Array.Clear(shade, 0, Shades);
            summed = -1;
            context.Labels.Replace(this, specs);
        }

        /// <summary>How large the second line is beside the first, of a hundred: on a finger's screen no smaller.</summary>
        static int Second => ChainRoot.Upright ? 100 : 94;

        void Unname()
        {
            names.Clear();
            specs.Clear();
            context.Labels.Clear(this);
            hairs.Clear();
            hairs.Show();
            if (told == null) hush.Back();
        }

        /// <summary>What it costs to write where leaves fall.</summary>
        const float Rains = 11;

        /// <summary>
        /// The places the names may take in this view, the best first: over their own crown, on no other crown, no limb, no other name and
        /// not where leaves fall; what has stopped is named in the hole it leaves, if it is large enough.
        /// </summary>
        void Place(CameraPose pose)
        {
            ChainForm form = ChainForm.Now;
            ChainSpots places = new ChainSpots(net, pose, ChainRoot.Free);
            // where a whole land stands still its slab lies under the ground, and between the two its chains hang
            if (ChainLandLayer.Stops)
            {
                Rect slab = ChainLandLayer.Lies(pose, true);
                slab.yMax = Mathf.Max(slab.yMax, ChainRoot.OnScreen(new Vector3(0, form.Ground, 0), pose).y);
                places.Keep(slab);
                // nor does a name lie across the chains; their first link is at their own crown
                ChainLandLayer.Chains(hung, true);
                for (int k = 0; k + Piece < hung.Count; k += Piece)
                {
                    Vector2 a = places.On(hung[k % ChainLandLayer.Steps == 0 ? k + 1 : k]), b = places.On(hung[k + Piece]), r = new Vector2(6, 0);
                    Vector2 least = Vector2.Min(a, b) - r, most = Vector2.Max(a, b) + r;
                    places.Keep(0.5f * (least + most), 0.5f * (most - least));
                }
            }

            HashSet<ChainNet.Node> rooted = new HashSet<ChainNet.Node>(told.All());
            rooted.RemoveWhere(n => form.Leaves(n).w <= 0.5f);
            ChainShock shock = ChainState.Shock;
            foreach (ChainNet.Link l in net.Links)
            {
                // the tree that has gathered round what stopped, with the roots its limbs end in
                if (ChainTree.Part?.Way[l.Index] == null) continue;
                Vector3[] way = form.WayOf(l);
                places.Limb(way, form.Thick(l));
                if (form.Leaves(l.From).w > 0.5f) rooted.Add(l.From);
                // where it is cut through one wants to look
                bool low = told.Stopped(l.From), high = told.Stopped(l.To);
                for (int k = 0; way != null && k < 5; k++)
                {
                    if (low) places.Open(way[way.Length - 1 - k]);
                    if (high) places.Open(way[k]);
                }
            }

            foreach (ChainNet.Node n in net.Nodes)
            {
                bool here = told.Middle.Contains(n) || told.Round.Exists(o => o.node == n);
                if (!here && (!n.Here || ChainTreeLaw.Leaves(n) <= 0)) continue;
                // what is gold shines through any letters
                Vector4 leaves = form.Leaves(n);
                places.Thing(n, form.Of(n), here ? ChainSpots.Told : 13 + 20 * Mathf.Clamp01(leaves.y / Mathf.Max(1, leaves.x)));
                // what falls later than at once falls through the pictures one looks at; a heap is as broad as the leaves builder makes it (ChainLeafFate)
                float least = shock.Least(n.Index), later = Mathf.Min(shock.Made(n.Index, 0), shock.Paid(n.Index, 0)) - least;
                if (least < 0.9f) places.Fall(form.Of(n), form.Ground, 1.3f * form.Of(n).Leaf * Mathf.Sqrt((1 - least) * leaves.x), Rains * (here ? 1 : 0.4f) * Mathf.Clamp01(0.3f + 1.5f * later));
            }

            places.Ground(form.Ground);
            foreach (ChainNet.Node n in rooted) places.Fingers(form.Of(n).At, 0.35f + 2.6f * form.Of(n).Knot);

            // what stopped is named first, then what is down, then all others that one can see
            int all = names.RemoveAll(n => !told.Stopped(n.Node) && places.Behind(n.Node.Index));
            int main = names.FindIndex(n => !told.Stopped(n.Node));
            if (main < 0) main = names.Count;
            foreach (Name name in names)
            {
                if (name.Limb == null) continue;
                Vector3[] way = form.WayOf(name.Limb);
                Vector3 on = way[Mathf.RoundToInt(name.On * (way.Length - 1))];
                float thick = (places.On(on + new Vector3(form.Thick(name.Limb), 0, 0)) - places.On(on)).magnitude;
                name.Ring = new Vector2(Mathf.Max(12, 1.3f * thick), Mathf.Max(9, 0.7f * thick));
                places.Mark(name.Node.Index, places.On(on), name.Ring);
            }

            for (int i = 0; i < names.Count; i++)
            {
                if (i == main) Line(places, pose);
                int key = names[i].Node.Index;
                (Vector2 at, Vector2 half) = places.Of(key);
                names[i].Spots = places.For(at, half, names[i].Half, i < main && half.x > 1.2f * names[i].Half.x && half.y > 1.4f * names[i].Half.y, key);
            }

            if (main == names.Count) Line(places, pose);
            // something small before a large crown has no name rather than one that seems to be that crown's
            all += names.RemoveAll(n => !told.Stopped(n.Node) && !told.Spoken.Contains(n.Node) && n.Spots[0].Cost >= ChainSpots.Wrong);
            if (all == 0) return;
            specs.Clear();
            foreach (Name name in names) specs.Add(name.Spec);
            specs.Add(sum);
            context.Labels.Replace(this, specs);
        }

        /// <summary>So many steps of a chain make one piece that names keep off.</summary>
        const int Piece = 4;

        /// <summary>
        /// The line about all that goes on stands under the ground: where a whole land stands still beside its slab, never on it, and in
        /// more rows where it is too long for either side; else in the middle under the lowest root.
        /// </summary>
        void Line(ChainSpots places, CameraPose pose)
        {
            const float Apart = 14;
            nowhere = false;
            if (!ChainLandLayer.Stops)
            {
                float low = places.On(new Vector3(centre, ChainForm.Now.Ground, 0)).y;
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (Roots(n)) low = Mathf.Min(low, places.On(Bottom(n)).y);
                }

                Vector2 half = LineHalf(broken), at = new Vector2(places.On(new Vector3(centre, ChainForm.Now.Ground, 0)).x, low - 6 - half.y);
                places.Keep(at, half);
                under = places.Seen(at);
                return;
            }

            Rect slab = ChainLandLayer.Lies(pose, true);
            (Vector2 least, Vector2 most) = (places.Point(slab.min), places.Point(slab.max));
            // a land at the edge hangs a little over it
            float over = 0.05f * (most.x - least.x);
            // the land's name stands beyond the end that is nearer to the land: the line takes the other one, so as not to push it onto the slab
            (Vector3 land, Vector3 left, Vector3 end) = ChainLandLayer.Now.Ends;
            bool named = places.On(end).x - places.On(land).x < places.On(land).x - places.On(left).x;
            List<(Vector2, float)> ways = new List<(Vector2, float)>();
            for (int rows = broken; rows <= 3; rows++)
            {
                Vector2 half = LineHalf(rows);
                ways.Clear();
                for (int k = 0; k < 10; k++)
                {
                    bool right = k % 2 == 1;
                    float x = right ? most.x + over + Apart + half.x : least.x - over - Apart - half.x;
                    ways.Add((new Vector2(x, most.y - half.y - (k / 2) * 0.9f * half.y), 0.4f * (k / 2) + (right == named ? 0.1f : 0)));
                }

                int best = places.Free(ways, half, least.y);
                if (best < 0) continue;
                broken = rows;
                under = places.Seen(ways[best].Item1);
                return;
            }

            nowhere = true;
        }

        static readonly Color Low = new Color(1, 1, 1, Strong), Middle = new Color(0.90f, 0.92f, 0.96f, Strong), Whole = new Color(0.72f, 0.75f, 0.81f, Strong);

        /// <summary>From here on the tree stands, 0 to 1 on the way from the map: before that it has no names.</summary>
        const float Stands = 0.85f;

        /// <summary>On the way to the map, and there, no name of the tree is left.</summary>
        void Hush()
        {
            if (names.Count == 0 || sum.Hidden && names.TrueForAll(n => n.Spec.Hidden)) return;
            foreach (Name name in names) name.Spec.Hidden = true;
            sum.Hidden = true;
            context.Labels.MarkDirty();
        }

        void Write()
        {
            if (names.Count == 0) return;
            bool changed = false;
            float pixels = ChainRoot.PixelsAtOne, scale = Mathf.Max(0.1f, ScreenLayout.LabelScale);
            ChainGpu gpu = ChainGpu.Now;
            foreach (Name name in names)
            {
                int i = name.Node.Index;
                float left = ChainState.Left(i), since = ChainState.Months;
                // asked only when something of it is another than a frame ago
                string under = name.Said != null && left == name.Left && since == name.Since && ChainState.Returning == name.Back ? name.Said : told.Under(name.Node, left, since);
                (name.Left, name.Since, name.Back) = (left, since, ChainState.Returning);
                if (under != name.Said)
                {
                    name.Said = under;
                    // what is left of it is what one looks for: the less, the stronger the letters
                    // half gone or worse, and no time left to say: those are bold
                    bool falls = left < 0.93f, deep = ChainWords.StopStep(left) >= 2 && under[0] != '\u2248';
                    context.Labels.SetText(name.Spec, deep ? $"{ChainWords.Label(name.Node)}\n<size={Second}%><b><cspace=-0.04em>{under}</cspace></b>" : $"{ChainWords.Label(name.Node)}\n<size={Second}%>{under}");
                    name.Spec.Color = deep || left < 0.6f ? Low : falls || under[0] == '\u2248' ? Middle : Whole;
                    changed = true;
                }

                name.Thing = name.Limb != null ? ChainClampsLayer.On(name.Limb.Index, name.On) : gpu.At[i];
                Vector3 world = ChainRoot.ToWorld(name.Thing);
                float leaf = ChainSpots.Out * gpu.Leaf[i];
                Vector2 one = new Vector2(gpu.Reach[i] + leaf, gpu.Tall[i] + leaf) * pixels / Mathf.Max(0.2f, ChainRoot.Distance) / scale, middle = Vector2.Scale(one, name.Shape.center), crown = Vector2.Scale(one, 0.5f * name.Shape.size);
                if (name.Limb != null) (middle, crown) = (Vector2.zero, name.Ring);
                (name.Middle, name.Crown) = (middle, crown);
                Vector2 offset = middle + name.Spots[0].From(crown, name.Half);
                if ((world - name.Spec.Data).sqrMagnitude < 1e-8f && (offset - name.Spec.PixelOffset).sqrMagnitude < 0.5f && !name.Spec.Hidden) continue;
                name.Spec.Data = world;
                name.Spec.PixelOffset = offset;
                name.Spec.Fallbacks ??= new Vector2[name.Spots.Length - 1];
                for (int k = 1; k < name.Spots.Length; k++) name.Spec.Fallbacks[k - 1] = middle + name.Spots[k].From(crown, name.Half);
                name.Spec.Hidden = false;
                changed = true;
            }

            double part = ChainState.Fallen / Math.Max(1, told.Drawn);
            bool none = part < 5e-5 || nowhere;
            int goes = ChainWords.StopStep((float)(1 - part));
            if (!none && goes != summed)
            {
                summed = goes;
                context.Labels.SetText(sum, ChainWords.StillDone(goes, broken));
                changed = true;
            }

            Vector3 foot = ChainRoot.ToWorld(under);
            if ((foot - sum.Data).sqrMagnitude > 1e-6f || sum.Hidden != none)
            {
                sum.Data = foot;
                sum.Hidden = none;
                changed = true;
            }

            if (changed) context.Labels.MarkDirty();
        }

        /// <summary>
        /// The crowns stand so close that a name can seem to be another's: where one stands off its own dotted rim, a thin line says
        /// whose it is. After <see cref="Shade"/>, which looks where the names stand.
        /// </summary>
        void Tie(Camera cam)
        {
            const float Close = 12;
            float unit = LabelSystem.UiScale;
            hairs.Clear();
            foreach (Name name in names)
            {
                if (name.Spec.Hidden) continue;
                Vector3 p = cam.WorldToScreenPoint(name.Spec.Data);
                foreach ((LabelSpec of, Rect letters, float _) in standing)
                {
                    if (of != name.Spec || p.z <= 0) continue;
                    hairs.Tie(name.Thing, new Rect(letters.position - (Vector2)p, letters.size), name.Middle * unit, name.Crown * unit, Close * unit, 1);
                    break;
                }
            }

            hairs.Show();
        }

        /// <summary>A soft shade under each name where the label system has put it: one can read it where leaves hang or fall behind it.</summary>
        void Shade(Camera cam)
        {
            const float Dark = 0.88f, Fast = 3;
            standing.Clear();
            context.Labels.Shown(standing);
            float w = 2f / cam.pixelWidth, h = 2f / cam.pixelHeight, step = Fast * Dark * GraphTime.Delta;
            bool any = false;
            for (int i = 0; i < Shades; i++)
            {
                LabelSpec spec = i < specs.Count ? specs[i] : null;
                bool stands = false;
                foreach ((LabelSpec of, Rect letters, float _) in standing)
                {
                    if (of != spec || of.Hidden) continue;
                    Vector3 p = cam.WorldToScreenPoint(of.Data);
                    if (p.z <= 0) break;
                    stands = true;
                    shade[i] = new Vector4(of.Data.x, of.Data.y, of.Data.z, shade[i].w);
                    box[i] = new Vector4((letters.center.x - p.x) * w, (letters.center.y - p.y) * h, 0.5f * letters.width * w, 0.5f * letters.height * h);
                    break;
                }

                shade[i].w = Mathf.MoveTowards(shade[i].w, stands ? Dark : 0, step);
                any |= shade[i].w > 0;
            }

            shades.enabled = any;
            if (!any) return;
            shades.sharedMaterial.SetFloat(LightId, LabelSystem.UiScale);
            Shader.SetGlobalVectorArray(ShadeId, shade);
            Shader.SetGlobalVectorArray(BoxId, box);
        }

        ChainOffer called;
        static readonly List<ChainNet.Node> None = new List<ChainNet.Node>();
        readonly List<ChainNet.Node> calls = new List<ChainNet.Node>(Called);

        const int Called = 3;

        /// <summary>What one points at among what might stop has its names on the tree, and nothing else has.</summary>
        void Offer(ChainOffer on)
        {
            if (on != called)
            {
                called = on;
                calls.Clear();
                if (on == null)
                {
                    hush.Back();
                    return;
                }

                foreach (ChainNet.Node n in on.Names())
                {
                    if (calls.Count < Called && !calls.Contains(n)) calls.Add(n);
                }
            }

            if (on != null) hush.Only(calls);
        }

        // ---- each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (faces == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            // what still stands steps back behind what has stopped, and keeps its light there (WhyTree.hlsl)
            steps = Mathf.MoveTowards(steps, ChainState.Shock != null ? 1 : 0, 0.9f * GraphTime.Delta);
            Shader.SetGlobalFloat(BackId, ChainTree.Behind.z * steps);
            if (told == null) Offer(ChainRoot.Shown > 0.5f ? ChainOffer.Pointed : null);
            float grip = ChainRoot.Shown > 0.002f ? ChainState.Grip * Mathf.InverseLerp(0.6f, 1, ChainRoot.Shown) : 0;
            Shows(grip > 0.002f);
            if (told != null && ChainRoot.Shown > 0.002f)
            {
                // the screen has another shape, or the tree has gathered round what stopped
                if (laid != ChainRoot.Version && !waits) waits = true;
                if (waits && !ChainForm.Now.Busy)
                {
                    waits = false;
                    laid = ChainRoot.Version;
                    Call();
                    aimed = View();
                    slabbed = ChainLandLayer.Now != null ? ChainLandLayer.Now.Laid : 0;
                    Place(aimed);
                    if (FrontierMode.Now == Mode.Why) rig.FlyTo(aimed, 1.8f);
                }
                // the lands have come under the ground: now one knows where their chains hang, and the places are sought once more
                else if (!waits && ChainLandLayer.Stops && ChainLandLayer.Now != null && slabbed != ChainLandLayer.Now.Laid)
                {
                    slabbed = ChainLandLayer.Now.Laid;
                    Call();
                    Place(aimed);
                }

                hush.Only(None);
            }

            if (ChainRoot.Shown > Stands) Write();
            else Hush();
            if (specs.Count > 0 || shades.enabled)
            {
                Shade(rig.Cam);
                Tie(rig.Cam);
            }
            if (grip <= 0.002f) return;
            Cuts();
            outlines.sharedMaterial.SetFloat(LightId, grip);
            drips.sharedMaterial.SetFloat(LightId, grip);
        }

        /// <summary>Where limbs end in the open this moment.</summary>
        void Cuts()
        {
            int k = 0;
            float shines = Mathf.Lerp(Old, Fresh, Mathf.Exp(-ChainState.Month / Cools));
            foreach (ChainNet.Link l in ChainState.Chain)
            {
                float low = ChainState.Cut(l.from), high = ChainState.Cut(l.to);
                if (low > 0 && k < Ends) ends[k++] = new Vector4(l.Index, 1, shines * low, low);
                if (high > 0 && k < Ends) ends[k++] = new Vector4(l.Index, 0, shines * high, high);
            }

            for (; k < Ends; k++) ends[k] = new Vector4(-1, 0, 0, 0);
            faces.sharedMaterial.SetVectorArray(EndsId, ends);
            drips.sharedMaterial.SetVectorArray(EndsId, ends);
        }

        void OnDestroy()
        {
            foreach (MeshRenderer r in new[] { faces, drips, outlines, shades })
            {
                if (r) Destroy(r.GetComponent<MeshFilter>().sharedMesh);
            }

            hairs?.Destroy();
        }
    }

    /// <summary>
    /// Only these names speak on the tree for a while; what others ask for in the meantime comes when that is over. To be said again in
    /// each frame, for others may ask at any time.
    /// </summary>
    internal sealed class ChainHush
    {
        float[] asked, mine;

        public void Only(List<ChainNet.Node> speak)
        {
            if (asked == null || asked.Length != ChainNames.Ranks.Length)
            {
                asked = (float[])ChainNames.Ranks.Clone();
                mine = (float[])ChainNames.Ranks.Clone();
            }

            for (int i = 0; i < mine.Length; i++)
            {
                if (!ChainNames.Ranks[i].Equals(mine[i])) asked[i] = ChainNames.Ranks[i];
                mine[i] = 0;
            }

            for (int k = 0; k < speak.Count; k++) mine[speak[k].Index] = ChainNames.Always + 50 - k;
            for (int i = 0; i < mine.Length; i++) ChainNames.Rank(i, mine[i]);
        }

        public void Back()
        {
            for (int i = 0; asked != null && i < asked.Length && i < ChainNames.Ranks.Length; i++)
            {
                if (ChainNames.Ranks[i].Equals(mine[i])) ChainNames.Rank(i, asked[i]);
            }

            asked = mine = null;
        }
    }
}
