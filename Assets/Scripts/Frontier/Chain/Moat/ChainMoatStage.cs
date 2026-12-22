using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Why.Frontier
{
    /// <summary>
    /// One moat from near (<see cref="Scene.Moat"/>). The camera goes down to the cup, all else falls dark, and beside it, out of the
    /// dark, its rivals climb, each on a stem of its own: they stand as many rows below the rim as they need years, with as many leaves as
    /// they hold of the same stream. Over a low rim one gets in now and then and takes a leaf along; at a higher one it gets as far as the
    /// rim; at a deep cup it climbs, slips and starts again. Where the rim is worn scales are missing and fall; where it grows a row is
    /// laid. Who spends more than comes in is fed from above, with gold. Who has no moat stands on a bare stem among many like it.
    /// </summary>
    public sealed class ChainMoatStage : GraphLayer
    {
        public override int Order => 84;

        /// <summary>Everything of it is drawn after everything of the tree.</summary>
        const int Queue = 3400;

        /// <summary>Places along a stem, sides round it, the most stems and the most loose leaves and scales. The first stem is its own, the last the end of that inside the cup.</summary>
        const int Steps = 48, Sides = 10, MostStems = 16, Within = MostStems - 1, MostBits = 176;

        /// <summary>How many pixels a year is high on a screen 1080 high, at least.</summary>
        const float RowHigh = 26;

        /// <summary>So many small ones stand beside one that anyone can copy; how many leaves one of those who try has at least and at most; and the most drops of gold.</summary>
        const int Crowd = 14, Few = 3, Many = 14, Drops = 30;

        /// <summary>How far those who try get: in, up to the rim, or a good part of the way, where they slip.</summary>
        enum Gate { Enter, Look, Slip }

        /// <summary>Up to so many years one gets in; from so many on nobody gets to the rim.</summary>
        const float Low = 3, High = 6;

        /// <summary>So many of those who try are shown.</summary>
        static int Most => ChainRoot.Upright ? 3 : 4;

        /// <summary>How the camera looks down at it: far enough to see into it.</summary>
        const float Pitch = 11;

        /// <summary>Where on the screen, from its foot up, the stems come out of the dark: over the words that stand there.</summary>
        static Vector2 Dawn => ChainRoot.Upright ? new Vector2(ChainMoatPanel.Reaches, ChainMoatPanel.Reaches + 0.11f) : new Vector2(0.155f, 0.34f);

        static readonly int StemsId = Shader.PropertyToID("_MoStems"), StemsAreId = Shader.PropertyToID("_MoStemsAre"), OfId = Shader.PropertyToID("_MoOf"), RunId = Shader.PropertyToID("_MoRun"),
            BitsId = Shader.PropertyToID("_MoBits"), VeilId = Shader.PropertyToID("_MoVeil"), ClearId = Shader.PropertyToID("_MoClear"), BehindId = Shader.PropertyToID("_MoBehind"),
            NamesId = Shader.PropertyToID("_MoNames"), NamedId = Shader.PropertyToID("_MoNamed"), WordsId = Shader.PropertyToID("_MoWords"), OverId = Shader.PropertyToID("_MoOver");

        internal static ChainMoatStage Now { get; private set; }

        /// <summary>One that tries to get in: where it stands, how far it has got, and what of it is told.</summary>
        internal sealed class Rival
        {
            public string Name;
            public ChainNet.Node Node;

            /// <summary>How broad its name is, px of a screen 1080 high.</summary>
            public float Broad;

            /// <summary>What it works on, and how many leaves it has beside the one it wants to push out: as many as its part of the same stream.</summary>
            public float[] Works;
            public int Leaves;

            /// <summary>Where it comes up out of the dark, where its tip rests, and at which turn of the cup it climbs.</summary>
            public Vector3 Root, Rest;
            public float Turn;

            /// <summary>How far it has got (0 where it rests, 1 as far as it ever gets), how far it has come off the wall, how far below its rest it hangs (pixels).</summary>
            public float Got, Peel, Dip;

            /// <summary>How far it gets this time, as a part of how far any ever gets.</summary>
            public float Best = 1;

            /// <summary>How much of it is there: of the many without a name one goes now and then, and another comes.</summary>
            public float Here = 1;

            /// <summary>Its tip, which way that points, and the highest place of its stem.</summary>
            public Vector3 Tip, Points, Top;
            public bool Carries;
        }

        ChainNet net;
        ChainNet.Node node, next;
        ChainField.Moat moat;
        MoatForm form;
        MoatCup cup;
        ChainMoatCrown crown;
        MeshRenderer veil, shade, stems, bits;
        Texture2D stemTable, bitTable;
        Mesh stemMesh, bitMesh, screen;
        readonly Vector4[] stemTexel = new Vector4[Steps * MostStems], bitTexel = new Vector4[4 * MostBits], made = new Vector4[MostStems], runs = new Vector4[MostStems], are = new Vector4[2], behind = new Vector4[4];
        Vector4 dims;
        readonly List<Rival> rivals = new List<Rival>();
        int bitCount, named, calm, drops;
        Gate gate;
        bool arrived, tall, crowned;
        float open, time, unit, fallen, steer, zoom = 1, small = 1;
        CameraPose? sent;
        ChainMoatSaid said;

        /// <summary>Whose moat is seen, how much of the stage is open, and the size of a pixel of a screen 1080 high beside its cup.</summary>
        internal ChainNet.Node Node => node;
        internal ChainField.Moat Moat => moat;
        internal float Open => open;
        internal float Unit => unit;
        internal MoatForm Form => form;
        internal IReadOnlyList<Rival> Rivals => rivals;

        /// <summary>So many of them have a name of their own.</summary>
        internal int Named => named;

        /// <summary>How much larger or smaller than meant it is seen, for whoever has zoomed.</summary>
        internal float Zoom => zoom;

        /// <summary>Where a place of its crown is seen: a crown far broader than its cup is drawn smaller round the middle of the rim, so that all of it stands over the cup.</summary>
        internal Vector3 Crowned(Vector3 at) => moat.Any ? form.Rim + small * (at - form.Rim) : at;

        internal float Small => small;

        /// <summary>The leaves that stand in it.</summary>
        internal ChainMoatCrown Crown => crown;

        Vector2[] Spread => crown.Sides;

        /// <summary>Half the breadth of what stands in the middle where there is no cup: of its crown, or of its bare stem.</summary>
        internal float Middle => Mathf.Max(crowned ? ChainGpu.Now.Reach[node.Index] : 0, Bare);

        /// <summary>Half the breadth of its own stem where no cup hides the end of it: what carries no crown is as thin as one of many.</summary>
        float Bare => Mathf.Clamp(0.9f * ChainGpu.Now.Knot[node.Index], 3.2f * unit, Carries(0.25f));

        /// <summary>
        /// How thick a stem may be from near, as a part of the crown it carries (half the breadth of both). In the tree it is as thick as all
        /// that runs through it: by itself the one of steel, on which little stays, would look like a rock with a few leaves on it.
        /// </summary>
        float Carries(float part) => crowned ? Mathf.Max(8 * unit, part * small * ChainGpu.Now.Reach[node.Index]) : 8 * unit;

        /// <summary>And the foot of a cup, as a part of its rim.</summary>
        const float Slim = 0.36f;

        Matrix4x4 sees;
        Vector2 frame;

        /// <summary>Where a place of the stage is seen: pixels of the interface from the lower left corner of the screen.</summary>
        internal Vector2 See(Vector3 at)
        {
            Vector4 p = sees * new Vector4(at.x, at.y, at.z, 1);
            float near = 0.5f / Mathf.Max(1e-5f, p.w);
            return new Vector2((0.5f + near * p.x) * frame.x, (0.5f + near * p.y) * frame.y);
        }

        /// <summary>One of them gets in.</summary>
        internal bool Enters => gate == Gate.Enter;

        /// <summary>How far over the middle of the rim (without a moat: of the crown) its highest leaf is seen, in pixels of a screen 1080 high.</summary>
        internal float Head
        {
            get
            {
                ChainGpu g = ChainGpu.Now;
                int i = node.Index;
                float over = moat.Any ? Crowned(g.At[i]).y - form.Rim.y : 0;
                return Mathf.Max(over + small * (g.Tall[i] + 0.1f * g.Reach[i]), 0.19f * form.Wide + 0.45f * form.Row) / unit;
            }
        }

        /// <summary>So much stays free between that leaf and the words over it: for one that climbs over the rim, for gold that falls in.</summary>
        internal float Free => Gap(moat, drops);

        static float Gap(ChainField.Moat m, int drops) => drops > 0 ? 122 : m.Any && ChainMoatWords.Rows(m) <= Low ? 78 : 20;

        /// <summary>The same, and what else stands under its name: without a moat, on a screen held upright, all that is said of it.</summary>
        static float Room(ChainField.Moat m, int drops) => Gap(m, drops) + (!m.Any && ChainRoot.Upright ? 125 : 0);

        /// <summary>What it spends beyond what comes in, a drop for each two billion or less, if that is enough to be seen: so much its owners pour in.</summary>
        static int Pours(ChainNet.Node n) => n.kind == "company" && n.kept < -8 ? Mathf.Min(Drops, Mathf.RoundToInt((float)(-0.6 * n.kept))) : 0;

        static bool Handheld => SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            if (net == null || ChainField.Now == null || !(ChainForm.Now is ChainTree)) return;
            Now = this;
            transform.SetParent(ChainRoot.Transform, false);
            screen = new Mesh { name = "The whole screen" };
            screen.SetVertices(new[] { new Vector3(-1, -1), new Vector3(3, -1), new Vector3(-1, 3) });
            screen.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Triangles, 0, false);
            screen.bounds = ChainGpu.Stage;
            veil = AddMesh("MoatVeil", screen, new Material(Shader.Find("Why/ChMoatVeil")) { name = "Veil over the tree", renderQueue = Queue });
            crown = new ChainMoatCrown(AddMesh, Queue + 1);
            Material edge = new Material(Shader.Find("Why/ChMoatVeil")) { name = "Shade round the cup", renderQueue = Queue + 4 };
            edge.SetFloat("_Depth", 0);
            shade = AddMesh("MoatShade", screen, edge);

            stemTable = Table("Stems of rivals", Steps, MostStems);
            stemMesh = Tubes();
            Material wood = new Material(Shader.Find("Why/ChMoatStem")) { name = "Stems of rivals", renderQueue = Queue + 5 };
            if (Handheld) wood.EnableKeyword("CH_LITE");
            wood.SetTexture(StemsId, stemTable);
            stems = AddMesh("MoatStems", stemMesh, wood);

            cup = new MoatCup(transform, "MoatCup", Queue + 6);
            bitTable = Table("Leaves of rivals", MostBits, 4);
            bitMesh = Sheets();
            Material leaf = new Material(Shader.Find("Why/ChMoatBit")) { name = "Leaves of rivals", renderQueue = Queue + 7 };
            leaf.SetTexture(BitsId, bitTable);
            bits = AddMesh("MoatBits", bitMesh, leaf);
            Show(false);
            said = new ChainMoatSaid(this, ctx);

            ChainScene.Changed += (was, now) =>
            {
                if (now == Scene.Moat) Begin();
                else if (was == Scene.Moat) End(now);
            };
            ChainState.PickedChanged += () =>
            {
                if (ChainScene.Now != Scene.Moat) return;
                if (ChainState.Picked == null || !ChainMoat.Known(ChainState.Picked)) ChainScene.End(Scene.Moat);
                else if (ChainState.Picked != next) Begin();
            };
        }

        static Texture2D Table(string name, int wide, int high) => new Texture2D(wide, high, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        static Mesh Tubes()
        {
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            for (int i = 0; i < MostStems; i++)
            {
                int first = at.Count, sides = i == 0 || i == Within ? 2 * Sides : Sides;
                for (int k = 0; k < Steps; k++)
                {
                    for (int s = 0; s <= sides; s++) at.Add(new Vector3(i, k, s / (float)sides));
                }

                for (int k = 0; k < Steps - 1; k++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = first + k * (sides + 1) + s, b = a + sides + 1;
                        index.Add(a);
                        index.Add(b);
                        index.Add(a + 1);
                        index.Add(a + 1);
                        index.Add(b);
                        index.Add(b + 1);
                    }
                }
            }

            return Mesh("Stems", at, index);
        }

        static Mesh Sheets()
        {
            const int along = 4, across = 2;
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            for (int i = 0; i < MostBits; i++)
            {
                int first = at.Count;
                for (int u = 0; u <= along; u++)
                {
                    for (int v = 0; v <= across; v++) at.Add(new Vector3(i, 2f * u / along - 1, 2f * v / across - 1));
                }

                for (int u = 0; u < along; u++)
                {
                    for (int v = 0; v < across; v++)
                    {
                        int a = first + u * (across + 1) + v, b = a + across + 1;
                        index.Add(a);
                        index.Add(b);
                        index.Add(a + 1);
                        index.Add(a + 1);
                        index.Add(b);
                        index.Add(b + 1);
                    }
                }
            }

            return Mesh("Loose leaves and scales", at, index);
        }

        static Mesh Mesh(string name, List<Vector3> at, List<int> index)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            return mesh;
        }

        void Show(bool on)
        {
            veil.enabled = shade.enabled = stems.enabled = on;
            bits.enabled = on && node != null;
            cup.Shown = on && moat != null && moat.Any;
            crown.Show(on);
        }

        // ---------------------------------------------------------------- the scene

        void Begin()
        {
            ChainNet.Node n = ChainState.Picked;
            if (n == null || !ChainMoat.Known(n))
            {
                ChainScene.End(Scene.Moat);
                return;
            }

            next = n;
            steer = 1.5f;
            sent = null;
            calm = 0;
            arrived = false;
            if (!ChainLentNames.Has(this)) ChainLentNames.Take(this, new List<(int, string)>());
            FrontierPicks.Only = this;
            // it is an answer to that question, and the tree one comes back to shows all others to it
            FrontierState.Lens = Lens.Power;
        }

        void End(Scene to)
        {
            next = null;
            ChainLentNames.GiveBack(this);
            // what was called by name when it began is called again by whoever speaks of it now
            for (int i = 0; i < ChainNames.Ranks.Length; i++)
            {
                if (ChainNames.Ranks[i] > 0) ChainNames.Rank(i, float.NaN);
            }

            if (ReferenceEquals(FrontierPicks.Only, this)) FrontierPicks.Only = null;
            if (to != Scene.None || FrontierMode.Now != Mode.Why || !FrontierRoot.Here) return;
            if (ChainState.Picked != null) ChainView.Closer(false);
            else GraphRoot.Instance.Rig.FlyTo(ChainRoot.Opening(), 1.2f);
        }

        /// <summary>From where a cup is seen as large as all others: so many pixels for each row, its foot and its crown on the screen.</summary>
        CameraPose Pose(ChainNet.Node n, CameraRig rig)
        {
            ChainForm.Body b = ChainForm.Now.Of(n);
            ChainField.Moat m = ChainField.Now.Of(n);
            bool tall = ChainRoot.Upright;
            float wide = rig.Cam.pixelWidth, high = rig.Cam.pixelHeight, scale = Mathf.Min(wide, high) / 1080f, lift = b.At.y - b.Foot.y;
            float grown = b.Leaf / Mathf.Max(1e-6f, ChainTree.Whole.Leaf), row = ChainMoatLayer.Near * grown, deep = ChainMoatWords.Rows(m) * row;
            float rim = m.Any ? b.Foot.y + Mathf.Min(deep, lift - ChainMoatLayer.Under(lift, b.Tall, b.Broad, grown)) : b.At.y, over = b.At.y + b.Tall + 0.1f * b.Broad - rim;
            (float px, float shrunk) = Seen(n, m, Pours(n), b.Broad, over, row, b.At.y - Hung * b.Tall < rim);
            px *= scale;
            float foot = m.Any ? rim - deep : b.Foot.y - 120 * scale / px, broad = m.Any ? MoatForm.Broad(0.92f * b.Broad, ChainMoatWords.Rows(m), row) : 0, neck = m.Any ? Neck(n, broad) : 0;
            // all of it in the middle of what is free, from the lowest scale to the end of the words
            float low = (Span.x - 0.5f) * high / scale, most = (Span.y - 0.5f) * high / scale, up = low;
            for (int k = 0; k < 5; k++)
            {
                (float from, float to) = Ends(up, (rim - foot) * px / scale, broad * px / scale, neck, shrunk * over * px / scale, Room(m, Pours(n)), scale);
                up += to - from < most - low ? 0.5f * (low + most - from - to) : low - from;
            }

            float x = Mathf.Lerp(b.Foot.x, b.At.x, (rim - b.Foot.y) / Mathf.Max(1e-4f, lift)), axis = !tall ? 0.505f : m.Any ? 0.44f : 0.5f;
            Quaternion look = Quaternion.Euler(Pitch, 0, 0);
            Vector3 middle = new Vector3(x, foot - up * scale / px, b.Foot.z);
            middle -= look * Vector3.right * ((axis - 0.5f) * wide / px);
            return new CameraPose { Target = ChainRoot.Still(middle), Yaw = 0, Pitch = Pitch, Distance = ChainRoot.PixelsAtOne / px };
        }

        /// <summary>How high over the middle of the screen a place is seen, which is so far up and so far away: what is nearer to the eye is larger, and lower. All in pixels.</summary>
        static float Risen(float up, float away, float eye)
        {
            const float down = 0.19081f, along = 0.98163f;
            return (up * along + away * down) * eye / Mathf.Max(1, eye - up * down + away * along);
        }

        /// <summary>How broad the foot of a cup is, as a part of its rim (<see cref="ChainMoatLayer.Lay"/>).</summary>
        /// <param name="wide">Half the breadth of its rim, units of the stage.</param>
        static float Neck(ChainNet.Node n, float wide)
        {
            bool root = ChainLeavesLayer.InGround(ChainState.Net, n.Index);
            return Mathf.Clamp((root ? 0.4f : 1.12f * (1 - 0.62f * n.gate)) * ChainGpu.Now.Knot[n.Index] / Mathf.Max(1e-5f, wide), 0.02f, root ? 0.35f : Slim);
        }

        /// <summary>
        /// From where to where on the screen all of it is seen if the middle of its foot is so far over the middle: the front of a broad cup
        /// hangs down under its foot, and the words stand over its highest leaf (px of a screen 1080 high).
        /// </summary>
        static (float from, float to) Ends(float up, float deep, float broad, float neck, float crown, float room, float scale)
        {
            float eye = ChainRoot.PixelsAtOne / scale, from = Risen(up, 0, eye);
            MoatForm f = new MoatForm { Wide = broad, Neck = neck * broad };
            for (int k = 0; k < 10 && broad > 0; k++) from = Mathf.Min(from, Risen(up + 0.05f * k * deep, -f.Wall(0.05f * k), eye));
            float near = eye / Mathf.Max(1, eye - 0.19081f * (up + deep));
            return (from, Risen(up + deep, 0, eye) + near * (crown + room * LabelSystem.UiScale / scale) + Words * LabelSystem.UiScale / scale);
        }

        /// <summary>The part of the screen that is free for it, as parts of its height from the foot up; and how high the words over a crown are (px of a screen 1080 high).</summary>
        static Vector2 Span => ChainRoot.Upright ? new Vector2(0.40f, 0.785f) : new Vector2(0.20f, 0.93f);

        static float Words => ChainRoot.Upright ? 84 : 76;

        /// <summary>Leaves hang so far under the middle of a crown, as a part of its height.</summary>
        const float Hung = 0.75f;

        /// <summary>
        /// How it is seen: so many pixels of a screen 1080 high to a unit of the stage, and so much smaller its crown than it is. The camera
        /// goes nearer to a shallow cup, or its few rows would be lost, but never so near that it looks as deep as one with more rows. No
        /// crown reaches further to the sides than there is room; and where cup, crown and words are too high for the screen the crown gives
        /// way, and only then all of it.
        /// </summary>
        /// <param name="over">How far its highest leaf is over the rim, units of the stage.</param>
        /// <param name="hangs">Whether its leaves reach down beside the cup: on a screen held upright they would hang over the names of those who try.</param>
        static (float px, float shrunk) Seen(ChainNet.Node n, ChainField.Moat m, int drops, float broad, float over, float row, bool hangs)
        {
            bool tall = ChainRoot.Upright;
            broad = Mathf.Max(1e-4f, broad);
            if (!m.Any) return (Mathf.Min(1.1f * RowHigh / row, (tall ? 110 : 200) / broad), 1);
            float rows = ChainMoatWords.Rows(m), wide = MoatForm.Broad(0.92f * broad, rows, row), neck = Neck(n, wide), px = RowHigh + 50 / Mathf.Max(0.5f, rows) * (1 - Mathf.Exp(-rows / 1.6f)), shrunk = 1;
            px = Mathf.Min(px / row, (tall ? 190 : 330) / wide, (tall ? 500 : 560) / (rows * row));
            float scale = Mathf.Max(1e-3f, Mathf.Min(Screen.width, Screen.height) / 1080f), room = (Span.y - Span.x) * Screen.height / scale, foot = (Span.x - 0.5f) * Screen.height / scale;
            for (int t = 0; t < 8; t++)
            {
                shrunk = Mathf.Clamp((!tall ? 500 : hangs ? 255 : 330) / (px * broad), 0.1f, 1);
                (float from, float to) = Ends(foot, rows * row * px, wide * px, neck, 0, Room(m, drops), scale);
                float most = (room - to + from) / Mathf.Max(1, over * px);
                if (most >= shrunk) break;
                if (most >= 0.5f * shrunk)
                {
                    shrunk = most;
                    break;
                }

                px *= 0.93f;
            }

            return (px, shrunk);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (cup == null || ChainGpu.Now == null) return;
            float dt = GraphTime.Delta;
            if (ChainScene.Now == Scene.Moat)
            {
                if (FrontierState.Lens != Lens.Power) ChainScene.End(Scene.Moat);
                else
                {
                    Steer(rig, dt);
                    Alone();
                }
            }

            bool there = next != null && next == node && ChainRoot.Shown > 0.5f && sent != null;
            open = Mathf.MoveTowards(open, there ? 1 : 0, dt / (there ? 1.1f : 0.45f));
            if (open <= 0 && next != node && (next == null || sent != null)) Set(next);
            bool on = node != null && open > 0.001f;
            if (veil.enabled != on) Show(on);
            if (!on)
            {
                said.Hide(ctx);
                return;
            }

            time += dt;
            if (tall != ChainRoot.Upright) Set(node);
            Vector3 eye = ChainRoot.ToChain(rig.Cam.transform.position);
            Lay();
            float seen = rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(form.Rim)).z, scale = LabelSystem.UiScale;
            sees = rig.Cam.projectionMatrix * rig.Cam.worldToCameraMatrix * ChainRoot.Transform.localToWorldMatrix;
            frame = new Vector2(rig.Cam.pixelWidth, rig.Cam.pixelHeight) / Mathf.Max(1e-3f, scale);
            zoom = seen <= 0 ? 0 : ChainRoot.PixelsAtOne / seen * unit / Mathf.Max(1e-4f, scale);
            Night(rig, scale);
            Cup();
            Stems(dt);
            Bits(dt, eye);
            said.Tick(ctx, rig, scale);
            Behind(dt);
        }

        /// <summary>A stem that runs behind a name is dark there.</summary>
        void Behind(float dt)
        {
            for (int k = 0; k < behind.Length; k++)
            {
                bool on = said.Stands(k, out Rect r);
                dims[k] = Mathf.MoveTowards(dims[k], on ? 1 : 0, dt / 0.2f);
                if (on) behind[k] = new Vector4(2 * r.center.x / frame.x - 1, 2 * r.center.y / frame.y - 1, r.width / frame.x, r.height / frame.y);
            }

            are[1] = new Vector4(2 * 13 / frame.x, 2 * 13 / frame.y, 0, 0);
            stems.sharedMaterial.SetVectorArray(StemsAreId, are);
            stems.sharedMaterial.SetVectorArray(NamesId, behind);
            stems.sharedMaterial.SetVector(NamedId, dims);
        }

        /// <summary>The tree calls what is picked by its name, and what is spoken of beside it: not here.</summary>
        static void Alone()
        {
            for (int i = 0; i < ChainNames.Ranks.Length; i++)
            {
                if (ChainNames.Ranks[i] != 0) ChainNames.Rank(i, 0);
            }
        }

        /// <summary>Sends the camera down as soon as the tree has its place, and once more if the cup is somewhere else then; whoever takes the camera in hand has it.</summary>
        void Steer(CameraRig rig, float dt)
        {
            if (rig.Cam == null || !next.Here) return;
            // the tree sends the camera to what is picked in the first frame it is not busy any more: after that it is this one's. While the tree
            // comes back from behind somebody it grows, and with it the place to fly to: a flight begun anew in every frame would never set out
            calm = ChainForm.Now.Busy || ChainRoot.Back > 0 ? 0 : calm + 1;
            if (calm < 4)
            {
                steer = 1.5f;
                return;
            }

            if (sent is CameraPose at && steer <= 0)
            {
                // whoever draws back far enough has seen it
                float away = rig.Pose.Distance / at.Distance;
                arrived |= away < 1.15f;
                if (arrived && away > 3.4f) ChainScene.End(Scene.Moat);
                return;
            }

            steer -= dt;
            CameraPose to = Pose(next, rig);
            if (sent is CameraPose was && (was.Target - to.Target).magnitude < 0.006f * to.Distance && Mathf.Abs(was.Distance / to.Distance - 1) < 0.01f) return;
            rig.FlyTo(to, sent == null ? 1.6f : 1.0f);
            sent = to;
        }

        // ---------------------------------------------------------------- whose it is

        static float Hash(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1);

        void Set(ChainNet.Node n)
        {
            node = n;
            moat = n == null ? null : ChainField.Now.Of(n);
            rivals.Clear();
            FrontierPicks.Clear(this);
            named = 0;
            time = 0;
            tall = ChainRoot.Upright;
            if (moat == null) return;
            crown.Of(net, n);
            int most = Most;
            foreach ((string name, ChainNet.Node of) in Against(moat))
            {
                // "(Pix, UPI)" are examples, not names of their own
                if (name.IndexOf(')') >= 0) continue;
                // where there is little room two long names leave none for a third
                if (tall && name.Length > 22) most = 2;
                if (rivals.Count < most) rivals.Add(new Rival { Name = name, Node = of });
            }

            named = rivals.Count;
            foreach (Rival r in rivals) r.Broad = ChainMoatSaid.Broad(r, named);
            float rows = ChainMoatWords.Rows(moat), part = moat.share is float known && known > 0 ? Mathf.Clamp(known, 0.02f, 1) : 0.5f;
            gate = rows <= Low ? Gate.Enter : rows < High ? Gate.Look : Gate.Slip;
            drops = Pours(n);
            crowned = ChainTreeLaw.Leaves(n) > 0.2;
            foreach (Rival r in rivals) r.Leaves = Mathf.Clamp(Mathf.RoundToInt((float)ChainTreeLaw.Leaves(n) * (1 - part) / part / named), Few, Many);
            // the named ones stand nearest to it
            while (!moat.Any && rivals.Count < Crowd) rivals.Add(new Rival());
            foreach (Rival r in rivals) r.Works = r.Node?.works ?? n.works;

            foreach (Rival r in rivals)
            {
                if (r.Node == null || !ChainMoat.Known(r.Node)) continue;
                Rival to = r;
                Pick pick = new Pick { Kind = ChainMoat.Kind, Id = r.Node.id, Name = r.Name, Data = r.Node, Stand = () => ChainRoot.ToWorld(to.Tip), Reach = () => 30 * unit };
                FrontierPicks.Add(this, pick, 30, 0, float.PositiveInfinity, () => open > 0.6f && ChainScene.Now == Scene.Moat, Mode.Why);
            }

            laid = -1;
            Lay();
            said.Of(this);
        }

        /// <summary>Who tries, by name; where the file only says what kind of them tries, that.</summary>
        internal static IEnumerable<(string name, ChainNet.Node node)> Against(ChainField.Moat m)
        {
            if (m.Against.Length > 0) return m.Against;
            List<(string, ChainNet.Node)> all = new List<(string, ChainNet.Node)>();
            if (Nobody(m) != null || string.IsNullOrEmpty(m.rivals)) return all;
            foreach (string part in m.rivals.Split(';'))
            {
                string[] each = part.Split(',');
                string last = each[each.Length - 1].Trim();
                // "machines that read, write and advise" are one kind, "app banks, payment firms" two
                if (last.IndexOf(" and ", StringComparison.Ordinal) > 0 && !last.StartsWith("and ", StringComparison.Ordinal)) each = new[] { part };
                foreach (string one in each)
                {
                    string name = one.Trim();
                    if (name.StartsWith("and ", StringComparison.Ordinal)) name = name.Substring(4);
                    // what is said of them is no name of one
                    if (name.Length == 0 || name.StartsWith("both ", StringComparison.Ordinal) || name.Contains(" is ") || all.Count == 4) continue;
                    all.Add((name, null));
                }
            }

            return all;
        }

        /// <summary>What is said where nobody tries, or null: "No rival: each area has one grid". What the line about trying says as well is said only there.</summary>
        internal static string Nobody(ChainField.Moat m)
        {
            const string nobody = "nobody";
            if (m.rivals == null || !m.rivals.StartsWith(nobody, StringComparison.OrdinalIgnoreCase)) return null;
            string[] parts = ("No rival" + m.rivals.Substring(nobody.Length)).Trim().Split(new[] { "; " }, 2, StringSplitOptions.None);
            return parts.Length < 2 || Heard(parts[1], m.tried) ? parts[0] : $"{parts[0]}. {char.ToUpperInvariant(parts[1][0])}{parts[1].Substring(1)}";
        }

        /// <summary>Whether most words of it are in another line already.</summary>
        static bool Heard(string say, string other)
        {
            int all = 0, had = 0;
            foreach (string w in say.Split(' '))
            {
                if (w.Length < 4) continue;
                all++;
                if (other != null && other.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) had++;
            }

            return all > 0 && 3 * had > 2 * all;
        }

        int laid;
        Vector3 laidAt;
        float laidSize;

        /// <summary>
        /// Where the cup stands and how it is seen from here; and the ways of those who climb, again whenever it has moved. From near it
        /// stands upright, whatever the limb under it does, so that one can be held against the other.
        /// </summary>
        void Lay()
        {
            int i = node.Index;
            ChainGpu g = ChainGpu.Now;
            bool ground = ChainLeavesLayer.InGround(net, i);
            MoatForm like = default;
            like.Kinds = ChainMoatWords.Code(moat.kinds);
            like.Seed = i % 17 * 0.61f;
            like.Side = -0.5f * Mathf.PI + 0.92f;
            like.Worn = MoatForm.Bite(moat);
            form = ChainMoatLayer.Lay(i, like, ChainMoatWords.Rows(moat), ground, -1, Mathf.Lerp(1, ChainMoatLayer.Near / ChainMoatLayer.Row, Smooth(open)), out _);
            if (!moat.Any)
            {
                form.Rows = 0;
                form.Wide = 0;
                form.Foot = Vector3.Lerp(g.Foot[i], g.At[i], 0.5f);
            }

            form.Neck = Mathf.Lerp(form.Neck, Mathf.Min(form.Neck, Slim * form.Wide), Smooth(open));
            float row = form.Row;
            (float px, float shrunk) = Seen(node, moat, drops, g.Reach[i], g.At[i].y + g.Tall[i] + 0.1f * g.Reach[i] - form.Rim.y, row, g.At[i].y - Hung * g.Tall[i] < form.Rim.y);
            unit = 1 / Mathf.Max(1e-3f, px);
            small = shrunk;
            crown.Place(form.Rim, small);
            int shape = (ChainRoot.Upright ? 1 : 0) + 2 * i;
            if (laid == shape && (laidAt - form.Foot).sqrMagnitude < 1e-8f * row && Mathf.Abs(laidSize / row - 1) < 1e-3f) return;
            laid = shape;
            laidAt = form.Foot;
            laidSize = row;
            for (int k = 0; k < rivals.Count; k++) Stand(rivals[k], k, g);
        }

        /// <summary>Where one of them comes up and where its tip rests: as many rows below the rim as it needs years.</summary>
        void Stand(Rival r, int k, ChainGpu g)
        {
            bool tall = ChainRoot.Upright;
            int i = node.Index;
            r.Turn = -Mathf.PI + 0.42f + 0.13f * k;
            if (!moat.Any)
            {
                // many beside it, as high as itself: every other one to the other side
                int side = k % 2 == 0 ? -1 : 1, n = k / 2;
                float reach = Middle / unit, step = tall ? 44 : reach > 140 ? 46 : 54;
                r.Rest = g.At[i] + new Vector3(side * (reach + (tall ? 46 : 62) + step * n + 9 * (Hash(k, 3) - 0.5f)), (Hash(k, 5) - 0.5f) * 34 - 4, (Hash(k, 7) - 0.3f) * 60) * unit;
                r.Root = new Vector3(r.Rest.x + side * 14 * unit, form.Foot.y - 520 * unit, r.Rest.z);
            }
            else
            {
                // each has room for its name over its leaves, as far as the screen has any
                float far = tall ? Mathf.Clamp(0.5f * rivals[0].Broad + 10, 46, 84) : Mathf.Max(84, 0.5f * rivals[0].Broad + 26);
                float all = far;
                for (int j = 1; j < named; j++)
                {
                    float next = Mathf.Clamp(0.5f * (rivals[j - 1].Broad + rivals[j].Broad) + 16, tall ? 74 : 100, tall ? named < 3 ? 124 : 74 : named > 3 ? 114 : 136);
                    all += next;
                    if (j <= k) far += next;
                }

                // and stands clear of the leaves that hang down beside the cup
                float hangs = Hangs(g.At[i], g.Reach[i], g.Tall[i], form.Foot.y, form.Foot.y + (tall ? 165 : 135) * unit) - form.Wide / unit;
                far += Mathf.Clamp(hangs, 0, Mathf.Max(0, (tall ? 405 : 880) - form.Wide / unit - all));
                r.Rest = form.Foot + new Vector3(-form.Wide - far * unit, 0, -(k % 2) * 12 * unit);
                r.Root = r.Rest + new Vector3(-(16 + 14 * k) * unit, -560 * unit, 0);
            }

            r.Tip = r.Rest;
        }

        /// <summary>How far to the left the leaves of its crown reach in some layers of it, as a part of its breadth.</summary>
        float Leftmost(int from, int to)
        {
            float x = 0;
            for (int l = from; l < to; l++) x = Mathf.Min(x, Spread[l].x);
            return x;
        }

        /// <summary>How far to the left of the middle of the cup leaves of its crown hang between two heights (px).</summary>
        float Hangs(Vector3 at, float reach, float high, float from, float to)
        {
            float far = 0;
            for (int l = 0; l < Spread.Length; l++)
            {
                if (Spread[l].x > Spread[l].y) continue;
                Vector3 low = Crowned(at + new Vector3(Spread[l].x * reach, (2f * l / Spread.Length - 1) * crown.Over * high, 0));
                if (low.y < to && low.y + 2 * small * crown.Over * high / Spread.Length > from) far = Mathf.Max(far, form.Foot.x - low.x);
            }

            return far / unit;
        }

        /// <summary>
        /// Where its tip is once it has got so far, and which way it points there: over to the wall and up it as far as it can hold on;
        /// or over the rim and down to a leaf.
        /// </summary>
        Vector3 Gets(Rival r, float got, out Vector3 points)
        {
            points = Vector3.up;
            if (!moat.Any) return r.Rest + new Vector3(0, got * 6 * unit, 0);
            if (gate != Gate.Enter)
            {
                float v = (gate == Gate.Look ? 1 : 0.68f) * form.Rows * Mathf.Clamp01(got), on = Over(r, got);
                points = new Vector3(r == rivals[0] ? 0.8f * Mathf.Sin(Mathf.PI * on) : 1.9f * on, 1, 0).normalized;
                return Vector3.Lerp(r.Rest + form.Up * (v * form.Row), form.Place(v, r.Turn, 0.62f * form.Row), on);
            }

            ChainGpu g = ChainGpu.Now;
            int i = node.Index;
            float t = Mathf.Clamp01(got), u = 1 - t, over = form.Deep + (74 + 30 * Mathf.Max(0, rivals.IndexOf(r))) * unit;
            Vector3 a = r.Rest, b = a + Vector3.up * (0.9f * over), leaf = Crowned(g.At[i] + new Vector3(Mathf.Min(-0.60f * g.Reach[i], Leftmost(8, 12) * g.Reach[i] + 34 * unit / small), -0.05f * g.Tall[i], -0.35f * g.Reach[i]));
            Vector3 c = new Vector3(Mathf.Lerp(form.Foot.x - form.Wide, leaf.x, 0.45f), form.Foot.y + over, leaf.z);
            Vector3 way = 3 * u * u * (b - a) + 6 * u * t * (c - b) + 3 * t * t * (leaf - c);
            points = way.sqrMagnitude > 1e-12f ? way.normalized : Vector3.up;
            return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * leaf;
        }

        /// <summary>How far it has come over from its own place to the wall. Who has others between itself and the wall climbs higher than their names first.</summary>
        float Over(Rival r, float got)
        {
            float q = Mathf.Clamp01(got / r.Best);
            if (r == rivals[0]) return Smooth(q / 0.55f);
            float first = Mathf.Min(0.8f, 122 * unit / Mathf.Max(1e-5f, (gate == Gate.Look ? 1 : 0.68f) * r.Best * form.Deep));
            return Smooth((q - first) / (1 - first));
        }

        // ---------------------------------------------------------------- each frame

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3 - 2 * x);
        }

        void Night(CameraRig rig, float scale)
        {
            float dark = Smooth(open);
            Vector2 dawn = Dawn;
            veil.sharedMaterial.SetVector(VeilId, new Vector4(Mathf.Lerp(1, 0.035f, dark), 0, 0, Mathf.Lerp(1, 0.05f, dark)));
            veil.sharedMaterial.SetVector(ClearId, new Vector4(0.9f * dawn.x, dawn.y, 0, 0));
            Vector3 at = rig.Cam.WorldToViewportPoint(ChainRoot.ToWorld(moat.Any ? form.Rim : ChainGpu.Now.At[node.Index]));
            float px = scale / rig.Cam.pixelHeight, clear = Mathf.Max(Mathf.Max(form.Wide, small * ChainGpu.Now.Reach[node.Index]) / unit, 150) * zoom;
            float upto = at.y + ((Head + Room(moat, drops)) * zoom + Words) * px, low = at.y - ((moat.Any ? form.Deep / unit : 160) * zoom + 60) * px;
            veil.sharedMaterial.SetVector(BehindId, new Vector4(at.x, 0.5f * (upto + low), (clear + 560) * px, 0.5f * (upto - low) + 300 * px));
            veil.sharedMaterial.SetVector(WordsId, Part(said.Beside));
            veil.sharedMaterial.SetVector(OverId, Part(said.Above));
            shade.sharedMaterial.SetVector(VeilId, new Vector4(0.03f, Mathf.Clamp(at.x, 0.01f, 0.99f), Mathf.Clamp(at.y, 0.01f, 0.99f), 0));
            bool tall = ChainRoot.Upright;
            shade.sharedMaterial.SetVector(ClearId, new Vector4((clear + (tall ? 10 : 40)) * px, (tall ? 250 : 210) * px, (tall ? 210 : 260) * px, 0));
        }

        /// <summary>The middle of a part of the screen and half its size, 0 to 1.</summary>
        Vector4 Part(Rect r) => new Vector4(r.center.x / frame.x, r.center.y / frame.y, 0.5f * r.width / frame.x, 0.5f * r.height / frame.y);

        void Cup()
        {
            if (!moat.Any) return;
            float shown = Smooth(open);
            cup.Form = form;
            cup.Node = node.Index;
            cup.Light = 2.35f * shown;
            cup.Rim = 0.95f * shown;
            // a light runs up over the rows and counts them, soon after one has come and now and then again
            float each = Mathf.Clamp(1.9f / form.Rows, 0.11f, 0.45f), round = form.Rows * each + 15, run = Mathf.Repeat(time - 1.3f, round);
            cup.Count = time < 1.3f ? -100 : run / each - 1;
            float lay = Mathf.Repeat(time / 17 + 0.08f, 1);
            cup.Laid = moat.trend > 0 && form.Rows < MoatCup.MostRows - 1.5f ? lay < 0.72f ? lay / 0.72f : Mathf.Clamp01((0.88f - lay) / 0.16f) : 0;
            cup.Loose = moat.trend < 0 ? 1 : 0;
            cup.Draw();
        }

        void Stems(float dt)
        {
            float shown = Smooth(open);
            fallen += dt * 0.11f;
            // the wood it stands on: from the foot of the cup down into the limb that carries it
            ChainGpu g = ChainGpu.Now;
            int i = node.Index;
            float[] works = node.works;
            Vector4 tiers = new Vector4(works[0], works[1], works[2], i * 0.37f);
            float thin = moat.Any ? form.Neck : Bare, thick = Mathf.Clamp(g.Knot[i], thin, moat.Any || crowned ? Mathf.Max(thin, 46 * unit) : 1.6f * thin);
            // without a cup its end is seen: round, and over the place where the twigs meet
            Vector3 from = moat.Any ? form.Foot + form.Up * (0.4f * form.Row) : g.Foot[i] + form.Up * (0.6f * thin);
            for (int k = 0; k < Steps; k++)
            {
                // up from the root to the cup, as a stem of its own bends: the limb below it goes where the tree wants it, this one goes down
                float d = (1 - k / (Steps - 1f)) * 640 * unit;
                Vector3 p = from - form.Up * d + new Vector3(Mathf.Sin(d / (190 * unit) + i) - Mathf.Sin(i), 0, 0) * (13 * unit * Mathf.Clamp01(d / (200 * unit)));
                Vector4 q = p;
                float end = moat.Any ? 0 : Mathf.Clamp01(1 - d / thin);
                q.w = Mathf.Lerp(thin, thick, Smooth(d / (420 * unit))) * Mathf.Sqrt(Mathf.Max(0.001f, 1 - end * end));
                stemTexel[k] = q;
            }

            made[0] = tiers;
            runs[0] = new Vector4(2.3f * shown, 0.55f, fallen, 640 * unit);

            Inside(tiers, shown);
            for (int k = 0; k < Within - 1; k++)
            {
                if (k >= rivals.Count)
                {
                    runs[k + 1] = Vector4.zero;
                    continue;
                }

                Rival r = rivals[k];
                Climb(r, k);
                float sway = Mathf.Lerp(3.4f, 0.8f, 6 * r.Got) * unit;
                Vector3 tip = Gets(r, r.Got, out Vector3 points) + new Vector3(Mathf.Sin(time * 0.83f + k * 2.1f), 0.4f * Mathf.Sin(time * 1.13f + k), 0.6f * Mathf.Sin(time * 0.61f + k * 3)) * sway;
                tip += new Vector3(-34 * r.Peel, -r.Dip, 0) * unit;
                // it bends as one stem from its root to its tip, wherever that is
                r.Top = tip;
                float rests = Mathf.Min(r.Rest.y, tip.y), high = rests - r.Root.y, far = (tip - r.Rest).magnitude, thinner = (moat.Any ? 1 : 0.62f) * unit, length = 0;
                Vector3 a = r.Root, b = Vector3.Lerp(r.Root, new Vector3(r.Rest.x, rests, r.Rest.z), 0.72f), c = tip - points * ((moat.Any && gate == Gate.Enter ? 0.30f : 0.22f) * high + 0.42f * far), last = a;
                float over = moat.Any && gate != Gate.Enter && r != rivals[0] ? Over(r, r.Got) * (1 - r.Peel) : 0;
                if (over > 0)
                {
                    // in a bow over the heads of those who stand between
                    float rise = tip.y - r.Rest.y;
                    b = Vector3.Lerp(b, r.Rest + Vector3.up * (2.1f * rise), over);
                    c = Vector3.Lerp(c, new Vector3(Mathf.Lerp(r.Rest.x, tip.x, 0.45f), tip.y + 0.1f * rise, 0.5f * (r.Rest.z + tip.z)), over);
                }

                for (int s = 0; s < Steps; s++)
                {
                    float t = s / (Steps - 1f), u = 1 - t;
                    Vector3 p = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * tip;
                    p.x += 9 * unit * Mathf.Sin(t * 5.2f + k * 1.7f) * u;
                    length += (p - last).magnitude;
                    last = p;
                    if (p.y > r.Top.y) r.Top = p;
                    Vector4 q = p;
                    q.w = Mathf.Lerp(4.6f, 2.0f, t) * thinner;
                    stemTexel[(k + 1) * Steps + s] = q;
                }

                r.Tip = tip;
                r.Points = points;
                made[k + 1] = new Vector4(r.Works[0], r.Works[1], r.Works[2], 3.1f + k * 1.7f);
                runs[k + 1] = new Vector4((moat.Any ? 1.9f : 1.3f) * shown * Smooth((time - 0.12f * k) * 1.4f), 0.30f, fallen * 1.3f + 0.21f * k, length);
            }

            Vector2 dawn = Dawn;
            are[0] = new Vector4(Steps, dawn.x, dawn.y, 0);
            stemTable.SetPixelData(stemTexel, 0);
            stemTable.Apply(false, false);
            stems.sharedMaterial.SetVectorArray(OfId, made);
            stems.sharedMaterial.SetVectorArray(RunId, runs);
        }

        /// <summary>
        /// Its own wood goes on inside the cup, from the foot of that up to where the twigs part: over the low rim of a broad one it is
        /// seen, and without it the crown would hang in the air.
        /// </summary>
        void Inside(Vector4 tiers, float shown)
        {
            runs[Within] = Vector4.zero;
            if (!moat.Any || !crowned) return;
            ChainGpu g = ChainGpu.Now;
            float thick = Mathf.Clamp(0.9f * small * g.Knot[node.Index], 3.2f * unit, Mathf.Min(form.Neck, Carries(0.30f)));
            Vector3 foot = form.Foot + form.Up * (0.4f * form.Row), top = Crowned(g.Foot[node.Index]) + form.Up * (0.5f * thick);
            float high = Vector3.Dot(top - foot, form.Up);
            if (high <= 0) return;
            for (int k = 0; k < Steps; k++)
            {
                float t = k / (Steps - 1f), end = Mathf.Clamp01(1 - (1 - t) * high / thick);
                Vector4 q = Vector3.Lerp(foot, top, t);
                q.w = Mathf.Lerp(form.Neck, thick, Smooth(1.5f * t)) * Mathf.Sqrt(Mathf.Max(0.001f, 1 - end * end));
                stemTexel[Within * Steps + k] = q;
            }

            made[Within] = tiers;
            runs[Within] = new Vector4(1.5f * shown, 0.35f, fallen, high);
        }

        /// <summary>Seconds one of them is at it: where it slips, and where it gets to the rim.</summary>
        const float Long = 12.5f, Short = 9.5f;

        /// <summary>The first is on its way so many seconds earlier than the picture begins.</summary>
        const float Early = 1.5f;

        /// <summary>
        /// They go one after the other. At a deep cup it climbs slower and slower, holds on, slips and falls back to where it began; at a
        /// lower one it gets as far as the rim, looks over it and sinks back; into a shallow dish it climbs, takes a leaf and goes home.
        /// </summary>
        void Climb(Rival r, int k)
        {
            r.Peel = 0;
            r.Best = 1;
            r.Carries = false;
            if (!moat.Any)
            {
                r.Got = 0.5f + 0.5f * Mathf.Sin(time * 0.5f + k * 1.9f);
                // one goes, another comes: there is always someone else who can do it
                float life = Mathf.Repeat(time / 19 + 0.13f + 0.8f * Hash(k, 12), 1);
                r.Here = k < named ? 1 : Smooth(life / 0.13f) * (1 - Smooth((life - 0.88f) / 0.12f));
                r.Dip = Mathf.Max(90 * (1 - Smooth((time - 0.05f * k) / 1.4f)), 300 * (1 - r.Here));
                return;
            }

            float length = gate == Gate.Slip ? Long : Short, now = (time + Early) / length;
            int round = Mathf.FloorToInt(now), turn = round % Mathf.Max(1, rivals.Count);
            float p = now - round;
            r.Got = 0;
            r.Dip = 170 * (1 - Smooth((time - 0.15f - 0.2f * k) / 1.4f));
            if (turn != k)
            {
                // the one before still has its leaf for a while
                r.Carries = gate == Gate.Enter && round > 0 && (round - 1) % rivals.Count == k && p < 0.6f;
                return;
            }

            if (gate == Gate.Slip)
            {
                float top = r.Best = Best(round, k);
                if (p < 0.62f)
                {
                    float q = p / 0.62f;
                    // two steps up, half a one back
                    r.Got = top * Mathf.Clamp01(1 - Mathf.Pow(1 - q, 1.7f) + 0.022f * Mathf.Sin(q * 34) * (1 - q));
                }
                else if (p < 0.70f) r.Got = top * (1 - 0.012f * (1 + Mathf.Sin(p * 520)));
                else if (p < 0.79f)
                {
                    float q = (p - 0.70f) / 0.09f;
                    r.Got = top * (1 - q * q);
                    r.Peel = Mathf.Sin(q * Mathf.PI);
                }
                else
                {
                    float q = (p - 0.79f) * length;
                    r.Dip += 13 * Mathf.Exp(-2.2f * q) * Mathf.Sin(7 * q);
                }
            }
            else if (gate == Gate.Look) r.Got = p < 0.42f ? Smooth(p / 0.42f) : p < 0.56f ? 1 - 0.03f * Mathf.Sin((p - 0.42f) / 0.14f * Mathf.PI) : p < 0.84f ? 1 - Smooth((p - 0.56f) / 0.28f) : 0;
            else
            {
                r.Got = p < 0.50f ? Smooth(p / 0.50f) : p < 0.60f ? 1 : p < 0.84f ? 1 - Smooth((p - 0.60f) / 0.24f) : 0;
                r.Carries = p > 0.56f;
            }
        }

        /// <summary>How far it gets this time.</summary>
        static float Best(int round, int k) => Mathf.Lerp(0.72f, 1, Hash(round, k));

        // ---------------------------------------------------------------- leaves and scales

        /// <summary>A leaf (0), a scale (1) or a drop (2). One that has shrunk to a speck is not drawn.</summary>
        void Bit(Vector3 at, float size, Vector3 along, Vector3 looks, int what, float light, int colour, float own)
        {
            if (bitCount >= MostBits || size < 2 * unit) return;
            Vector4 a = at, b = along, c = looks;
            a.w = size;
            b.w = what;
            c.w = light;
            bitTexel[bitCount] = a;
            bitTexel[MostBits + bitCount] = b;
            bitTexel[2 * MostBits + bitCount] = c;
            bitTexel[3 * MostBits + bitCount] = new Vector4(colour, own, 0, 0);
            bitCount++;
        }

        /// <summary>Which of the three the leaf at a part of all leaves is, from the lowest up, as MoInk has them.</summary>
        static int Tier(float[] w, float part)
        {
            return part < w[0] ? 2 : part < w[0] + w[1] ? 3 : 1;
        }

        void Bits(float dt, Vector3 eye)
        {
            bitCount = 0;
            float shown = Smooth(open);
            ChainGpu g = ChainGpu.Now;
            int i = node.Index;
            bool gold = ChainForm.Now.Leaves(node).y >= 1;
            float size = (moat.Any ? 17 : 12.5f) * unit;
            for (int k = 0; k < rivals.Count; k++)
            {
                Rival r = rivals[k];
                Vector3 d = Vector3.Slerp(Vector3.up, r.Points, 0.55f), e = Vector3.Cross(d, Vector3.forward).normalized, f = Vector3.Cross(e, d);
                float here = shown * Smooth((time - 0.35f - 0.12f * k) * 1.3f) * Mathf.Sqrt(r.Here);
                int count = moat.Any ? r.Leaves : 5 + k % 3;
                for (int l = 0; l < count; l++)
                {
                    float turn = l * 2.39996f + k * 1.3f + 0.10f * Mathf.Sin(time * (0.7f + 0.13f * l) + k), last = l / (count - 1f), lean = l == 0 ? 0.25f : Mathf.Lerp(0.75f, 1.45f, last);
                    Vector3 way = d * Mathf.Cos(lean) + (e * Mathf.Cos(turn) + f * Mathf.Sin(turn)) * Mathf.Sin(lean);
                    way = (way + Vector3.down * 0.10f * Mathf.Sin(time * 0.9f + l * 1.7f)).normalized;
                    float s = size * Mathf.Lerp(0.82f, 1.12f, Hash(k * 11 + l, 4)) * here;
                    Vector3 looks = Vector3.Cross(Vector3.Cross(way, Vector3.up + 0.35f * (eye - r.Tip).normalized), way).normalized;
                    // where there are many the lower ones sit further down its stem
                    Bit(r.Tip - r.Points * (Mathf.Max(0, count - 4) * 4.4f * last * unit) + way * (s * 1.05f), s, way, looks, 0, 1.75f * shown, Tier(r.Works, Hash(k * 5 + l, 9)), Hash(k, l) * 40);
                }

                if (r.Carries)
                {
                    // the leaf it has taken
                    Vector3 way = (r.Points + 0.35f * Vector3.up + 0.2f * new Vector3(Mathf.Sin(time * 1.7f), 0, 0)).normalized, looks = Vector3.Cross(Vector3.Cross(way, eye - r.Tip), way).normalized;
                    Bit(r.Tip + way * (1.7f * size), 1.35f * size * here, way, looks, 0, 3.2f * shown, gold ? -1 : Tier(node.works, 0.6f), 5.5f);
                }
            }

            if (moat.Any)
            {
                if (gate == Gate.Slip) Lost(size, shown);
                if (form.Worn > 0) Crumbs(shown);
            }

            if (drops > 0) Pour(eye, shown);

            for (int b = bitCount; b < MostBits; b++) bitTexel[b].w = 0;
            bitTable.SetPixelData(bitTexel, 0);
            bitTable.Apply(false, false);
        }

        /// <summary>One that slips from a deep moat loses a leaf.</summary>
        void Lost(float size, float shown)
        {
            if (rivals.Count == 0) return;
            float now = (time + Early) / Long;
            int round = Mathf.FloorToInt(now), k = round % rivals.Count;
            float t = (now - round - 0.70f) * Long;
            if (t <= 0) return;
            Rival r = rivals[k];
            Vector3 from = Gets(r, r.Best, out _);
            Vector3 at = from + new Vector3((-26 * t + 13 * Mathf.Sin(2.3f * t)) * unit, -(20 * t + 21 * t * t) * unit, -14 * unit);
            float spin = 2.1f * t;
            Vector3 way = new Vector3(Mathf.Cos(spin), 0.45f * Mathf.Sin(1.4f * spin), Mathf.Sin(spin)).normalized, looks = Vector3.Cross(way, new Vector3(Mathf.Sin(0.7f * spin), 0.3f, Mathf.Cos(0.7f * spin))).normalized;
            Bit(at, size * Mathf.Clamp01(3.4f - t), way, looks, 0, 1.8f * shown, Tier(r.Works, 0.5f), 3.3f);
        }

        /// <summary>Scales that come loose where it is worn, and, where it wears on, from all round its rim.</summary>
        void Crumbs(float shown)
        {
            int from = moat.trend < 0 ? 11 : 5;
            float length = Mathf.Lerp(13, 6.5f, moat.wear / 3), foot = Dawn.x * frame.y + 14;
            int all = Mathf.Max(1, Mathf.CeilToInt(form.Rows - 1e-3f));
            for (int k = 0; k < from; k++)
            {
                float now = time / length + 0.37f + k / (float)from + Hash(k, 21) * 0.06f;
                int round = Mathf.FloorToInt(now);
                float t = (now - round) * length, luck = Hash(k + 31 * round, 2), turn = k < 5 ? form.Side + 0.52f * luck - 0.36f : -Mathf.PI * (0.20f + 0.72f * luck);
                float gone = k < 5 ? form.Worn * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow((turn - form.Side) / 0.62f, 2)), 0.6f) : 0, row = Mathf.Max(0.2f, form.Rows - gone - 0.35f);
                Vector3 out_ = (form.Right * Mathf.Cos(turn) + form.Away * Mathf.Sin(turn)).normalized, at = form.Place(row, turn, 0.35f * form.Row);
                float hangs = 1.1f, f = Mathf.Max(0, t - hangs), fell = 30 * f * f / (1 + 0.32f * f);
                // along the wall and to the viewer: words stand beside it
                at += new Vector3(5 * Mathf.Sin(1.9f * f + k) * Mathf.Min(1, f) - 0.05f * fell * out_.x, -fell, -6 * Mathf.Min(1, t / hangs) - 3 * f) * unit;
                float spin = f * (1.6f + 1.4f * luck) + 0.25f * Mathf.Sin(t * 9) * Mathf.Clamp01(1 - f), c = Mathf.Cos(spin), s = Mathf.Sin(spin);
                Vector3 way = (form.Up * c - out_ * s).normalized, looks = (out_ * c + form.Up * s).normalized;
                float left = Mathf.Clamp01((330 - fell) / 130) * Mathf.Clamp01(t / 0.3f) * Mathf.InverseLerp(foot, foot + 60, See(at).y);
                Bit(at, 0.72f * form.Row * left, way, looks, 1, 2.1f * shown, Kind(row, all), 2 + k + 0.3f * round);
            }
        }

        /// <summary>Gold that falls into its crown from above, from right under the words.</summary>
        void Pour(Vector3 eye, float shown)
        {
            float from = Head + Room(moat, drops) - 18, deep = from - 0.45f * Head, broad = Mathf.Clamp(0.8f * small * ChainGpu.Now.Reach[node.Index] / unit, 34, 90);
            Vector3 middle = moat.Any ? form.Rim : ChainGpu.Now.At[node.Index];
            middle.x = Crowned(ChainGpu.Now.At[node.Index]).x;
            for (int k = 0; k < drops; k++)
            {
                float t = Mathf.Repeat(time * 118 / deep + Hash(k, 41), 1), a = 6.2831853f * Hash(k, 43), far = broad * Mathf.Sqrt(Hash(k, 47));
                Vector3 at = middle + new Vector3(far * Mathf.Cos(a), from - t * deep, 0.6f * far * Mathf.Sin(a)) * unit, looks = eye - at;
                looks.y = 0;
                Bit(at, 8.5f * unit, Vector3.down, looks.normalized, 2, 2.6f * shown * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1 - t) / 0.12f), -1, 0.5f + k);
            }
        }

        /// <summary>The colour of a row of this cup, as MoInk has them.</summary>
        int Kind(float row, int all)
        {
            int code = form.Kinds, a = code & 15, b = (code >> 4) & 15, c = code >> 8;
            float x = (all - Mathf.Floor(row) - 0.5f) / all;
            return b == 0 ? a : c == 0 ? x < 0.6f ? a : b : x < 0.5f ? a : x < 0.8f ? b : c;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            cup?.Dispose();
            crown?.Clear();
            foreach (Mesh m in new[] { screen, stemMesh, bitMesh })
            {
                if (m) Destroy(m);
            }

            if (stemTable) Destroy(stemTable);
            if (bitTable) Destroy(bitTable);
        }
    }
}
