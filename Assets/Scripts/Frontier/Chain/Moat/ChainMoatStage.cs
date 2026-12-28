using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Why.Frontier
{
    /// <summary>
    /// One moat from near (<see cref="Scene.Moat"/>). The camera goes down to the crown, all else falls dark, and one looks down on it: the
    /// crown in the middle, round it a ring for each year a rival would need (<see cref="MoatRings"/>). Outside the last ring stand those
    /// who try, small, each on a branch of its own, with as many plates as they hold of the same stream. One after the other sends a plate
    /// across: over few rings it gets in and takes one home; at more it gets as far as the innermost; where there are many it slips and
    /// falls back. Where the moat is worn, panels of the outermost ring are gone and fall; where it grows a ring is laid. Who spends more
    /// than comes in is fed from above, with gold. Who has no moat stands on a bare stem among many like it.
    /// </summary>
    public sealed class ChainMoatStage : GraphLayer
    {
        public override int Order => 84;

        /// <summary>The most years a moat can have here.</summary>
        const int MostYears = 30;

        /// <summary>Everything of it is drawn after everything of the tree.</summary>
        const int Queue = 3400;

        /// <summary>Places along a stem, sides round it, the most stems (the first is its own) and the most loose plates, panels and drops.</summary>
        const int Steps = 48, MostStems = 16, MostBits = 256;

        /// <summary>So many small ones stand beside one that anyone can copy; how many plates one of those who try has at least and at most; and the most drops of gold.</summary>
        const int Crowd = 14, Few = 1, Many = 40, Drops = 30;

        /// <summary>The panels of a ring from near.</summary>
        const int Panels = 22;

        /// <summary>How far those who try get: in, up to the innermost ring, or a good part of the way, where they slip.</summary>
        enum Gate { Enter, Look, Slip }

        /// <summary>Up to so many years one gets in; from so many on nobody gets to the innermost ring.</summary>
        const float Low = 3, High = 6;

        /// <summary>So many of those who try are shown.</summary>
        static int Most => ChainRoot.Upright ? 3 : 4;

        /// <summary>How the camera looks down on the rings; and on a crown that has none, less, so that one sees into the bowl and under it.</summary>
        const float Pitch = 30, Lower = 14;

        /// <summary>The crown stands so much higher over the end of its stem than in the tree, in its own heights: its limbs are seen.</summary>
        internal const float Lift = 0.6f;

        /// <summary>The middle of the crown in the middle.</summary>
        internal Vector3 Crown => Raised(ChainGpu.Now.At[node.Index], ChainGpu.Now.Tall[node.Index]);

        static Vector3 Raised(Vector3 at, float tall) => at + Vector3.up * (Lift * tall);

        /// <summary>
        /// On a screen 1080 high: half the breadth of its crown; how far out the last ring may lie; and from one ring to the next at most.
        /// </summary>
        static float CrownHalf => ChainRoot.Upright ? 100 : 140;

        /// <summary>A screen held upright that is not twice as high as it is wide: under the rings there is room for the words, but not for those who try as well.</summary>
        internal static bool Squat => ChainRoot.Upright && Screen.height < 1.9f * Screen.width;

        /// <summary>No plate is drawn larger than this: one who keeps little has a small crown, and it stays small beside its rivals.</summary>
        const float Largest = 40;

        /// <summary>Half the breadth of the crown in the middle, in pixels of a screen 1080 high.</summary>
        static float Across(ChainNet.Node n) => Mathf.Min(CrownHalf, Largest * ChainPad.Reach * Mathf.Sqrt(Mathf.Max(1, Mathf.CeilToInt((float)ChainTreeLaw.Leaves(n) / ChainLeavesLayer.Few))));

        static float Farthest => ChainRoot.Upright ? 390 : 455;

        const float Apart = 30;

        /// <summary>Where on the screen, from its foot up, the stems come out of the dark: over the words that stand there.</summary>
        static Vector2 Dawn => ChainRoot.Upright ? new Vector2(ChainMoatPanel.Reaches, ChainMoatPanel.Reaches + 0.11f) : new Vector2(0.155f, 0.34f);

        static readonly int StemsId = Shader.PropertyToID("_MoStems"), StemsAreId = Shader.PropertyToID("_MoStemsAre"), OfId = Shader.PropertyToID("_MoOf"), RunId = Shader.PropertyToID("_MoRun"),
            BitsId = Shader.PropertyToID("_MoBits"), VeilId = Shader.PropertyToID("_MoVeil"), ClearId = Shader.PropertyToID("_MoClear"), BehindId = Shader.PropertyToID("_MoBehind"),
            NamesId = Shader.PropertyToID("_MoNames"), NamedId = Shader.PropertyToID("_MoNamed"), WordsId = Shader.PropertyToID("_MoWords"), OverId = Shader.PropertyToID("_MoOver");

        internal static ChainMoatStage Now { get; private set; }

        /// <summary>One that tries to get in: where it stands, how far its plate has got, and what of it is told.</summary>
        internal sealed class Rival
        {
            public string Name;
            public ChainNet.Node Node;

            /// <summary>How broad its name is, px of a screen 1080 high.</summary>
            public float Broad;

            /// <summary>What it works on, and how many plates it has beside the one it wants to push out: as many as its part of the same stream.</summary>
            public float[] Works;
            public int Leaves;

            /// <summary>Where it comes up out of the dark, where its crown rests, and at which turn round the rings it stands.</summary>
            public Vector3 Root, Rest;
            public float Angle;

            /// <summary>How far its plate has got (0 at home, 1 as far as any ever gets), how far that has dropped, how far below its rest it hangs (pixels).</summary>
            public float Got, Peel, Dip;

            /// <summary>How far it gets this time, as a part of how far any ever gets.</summary>
            public float Best = 1;

            /// <summary>How much of it is there: of the many without a name one goes now and then, and another comes.</summary>
            public float Here = 1;

            /// <summary>Its crown, and the plate it has sent.</summary>
            public Vector3 Tip, Sent;
            public bool Carries;

            /// <summary>Where the plates of its crown lie.</summary>
            public ChainPad Pad;
        }

        ChainNet net;
        ChainNet.Node node, next;
        Lens asked;
        bool folk;
        ChainField.Moat moat;
        MoatRings.Shape ring;
        MoatRings rings;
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
        float open, time, unit, fallen, steer, zoom = 1, crossing = -100;
        CameraPose? sent;
        ChainMoatSaid said;

        /// <summary>Whose moat is seen, how much of the stage is open, and the size of a pixel of a screen 1080 high beside its crown.</summary>
        internal ChainNet.Node Node => node;
        internal ChainField.Moat Moat => moat;
        internal float Open => open;
        internal float Unit => unit;
        internal MoatRings.Shape Ring => ring;
        internal IReadOnlyList<Rival> Rivals => rivals;

        /// <summary>So many of them have a name of their own.</summary>
        internal int Named => named;

        /// <summary>How much larger or smaller than meant it is seen, for whoever has zoomed.</summary>
        internal float Zoom => zoom;

        /// <summary>Half the breadth of what stands in the middle where there is no moat: of its crown, or of its bare stem.</summary>
        internal float Middle => Mathf.Max(crowned ? ChainGpu.Now.Reach[node.Index] : 0, Bare);

        /// <summary>The middle of the rings; where nothing keeps others out, that of its crown.</summary>
        internal Vector3 Centre => moat.Any ? ring.Middle : Crown;

        /// <summary>Half the breadth of its own stem where no crown hides the end of it: what carries no crown is as thin as one of many.</summary>
        float Bare => Mathf.Clamp(0.9f * ChainGpu.Now.Knot[node.Index], 3.2f * unit, Mathf.Max(8 * unit, 0.25f * ChainGpu.Now.Reach[node.Index]));

        Matrix4x4 sees;
        Vector2 frame;

        /// <summary>Where a place of the stage is seen: pixels of the interface from the lower left corner of the screen.</summary>
        internal Vector2 See(Vector3 at)
        {
            Vector4 p = sees * new Vector4(at.x, at.y, at.z, 1);
            float near = 0.5f / Mathf.Max(1e-5f, p.w);
            return new Vector2((0.5f + near * p.x) * frame.x, (0.5f + near * p.y) * frame.y);
        }

        /// <summary>What it spends beyond what comes in, a drop for each two billion or less, if that is enough to be seen: so much its owners pour in.</summary>
        static int Pours(ChainNet.Node n) => n.kind == "company" && n.kept < -8 ? Mathf.Min(Drops, Mathf.RoundToInt((float)(-0.6 * n.kept))) : 0;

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
            Material edge = new Material(Shader.Find("Why/ChMoatVeil")) { name = "Shade round the rings", renderQueue = Queue + 4 };
            edge.SetFloat("_Depth", 0);
            shade = AddMesh("MoatShade", screen, edge);

            stemTable = Table("Stems of rivals", Steps, MostStems);
            stemMesh = Tubes();
            Material wood = new Material(Shader.Find("Why/ChMoatStem")) { name = "Stems of rivals", renderQueue = Queue + 5 };
            wood.SetTexture(StemsId, stemTable);
            stems = AddMesh("MoatStems", stemMesh, wood);

            rings = new MoatRings(transform, "MoatRings", Panels, MoatRings.Rings(MostYears) + 1, Queue + 6);
            bitTable = Table("Leaves of rivals", MostBits, 4);
            bitMesh = Sheets();
            Material leaf = new Material(Shader.Find("Why/ChMoatBit")) { name = "Plates of rivals", renderQueue = Queue + 7 };
            leaf.SetTexture(BitsId, bitTable);
            bits = AddMesh("MoatBits", bitMesh, leaf);
            Show(false);
            said = new ChainMoatSaid(this, ctx, AddMesh);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (ChainField.Now.Of(n) is ChainField.Moat m && ChainMoatWords.Rows(m) > MostYears) Debug.LogError($"[Why] {n.id} has a moat of {m.years} years: more rings than there is room for");
            }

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
                // eight flat faces: the shader takes each for one tier
                int first = at.Count, sides = 8;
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

            return Mesh("Loose plates and panels", at, index);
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
            rings.Shown = on && moat != null && moat.Any;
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

            // the question one had: one step back brings it again
            if (next == null) (asked, folk) = (FrontierState.Lens, ChainFolkLayer.Asked);
            next = n;
            steer = 1.5f;
            sent = null;
            calm = 0;
            arrived = false;
            if (!ChainLentNames.Has(this)) ChainLentNames.Take(this, new List<(int, string)>());
            FrontierPicks.Only = this;
            // it is an answer to that question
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
            if (to != Scene.None) return;
            // unless another one was asked in the meantime
            if (FrontierState.Lens == Lens.Power)
            {
                FrontierState.Lens = asked;
                ChainFolkLayer.Asked = folk;
            }
            if (FrontierMode.Now != Mode.Why || !FrontierRoot.Here) return;
            if (ChainState.Picked != null) ChainView.Closer(false);
            else GraphRoot.Instance.Rig.FlyTo(ChainRoot.Opening(), 1.2f);
        }

        /// <summary>
        /// From where it is seen: its crown always as large, the rings round it in the middle of what is free on a wide screen, on one held
        /// upright well up in it, for the words stand under them there.
        /// </summary>
        CameraPose Pose(ChainNet.Node n, CameraRig rig)
        {
            ChainForm.Body b = ChainForm.Now.Of(n);
            ChainField.Moat m = ChainField.Now.Of(n);
            bool tall = ChainRoot.Upright;
            float wide = rig.Cam.pixelWidth, high = rig.Cam.pixelHeight, scale = Mathf.Min(wide, high) / 1080f;
            float reach = Mathf.Max(1e-4f, ChainGpu.Now.Reach[n.Index]), row = 0.019f * b.Leaf / Mathf.Max(1e-6f, ChainTree.Whole.Leaf);
            float px = m.Any ? Across(n) / reach : Mathf.Min(1.1f * 26 / row, (tall ? 110 : 200) / reach);
            Vector3 middle = m.Any ? Lie(n, px).Middle : Raised(b.At, b.Tall);
            float outer = m.Any ? MoatRings.Outer(Lie(n, px)) * px : reach * px, over = (Raised(b.At, b.Tall).y + b.Tall - middle.y) * px;
            px *= scale;
            // all of it in the middle of what is free, from the front of the outermost ring to the end of the words over the crown
            // on a short upright one a little higher still, where no gold falls in from above
            float low = (Span.x - 0.5f) * high / scale, most = (Span.y - 0.5f) * high / scale, up = tall && m.Any ? 0.12f * high / scale + (Squat ? Mathf.Max(0, 100 - Gap(Pours(n))) : 0) : low;
            for (int k = 0; k < 5 && !(tall && m.Any); k++)
            {
                (float from, float to) = Ends(up, m.Any ? outer : 120, over + Room(m, Pours(n)), scale);
                up += to - from < most - low ? 0.5f * (low + most - from - to) : low - from;
            }

            float axis = tall ? 0.5f : m.Any ? 0.47f : 0.505f;
            float pitch = m.Any ? Pitch : Lower;
            Quaternion look = Quaternion.Euler(pitch, 0, 0);
            middle -= look * Vector3.up * (up * scale / px);
            middle -= look * Vector3.right * ((axis - 0.5f) * wide / px);
            return new CameraPose { Target = ChainRoot.Still(middle), Yaw = 0, Pitch = pitch, Distance = ChainRoot.PixelsAtOne / px };
        }

        /// <summary>
        /// The rings of a thing from near, level round its crown, where a unit of the stage has so many pixels of a screen 1080 high.
        /// They lie a little under the shell, the first well clear of it.
        /// </summary>
        MoatRings.Shape Lie(ChainNet.Node n, float px)
        {
            ChainField.Moat m = ChainField.Now.Of(n);
            ChainGpu g = ChainGpu.Now;
            int i = n.Index;
            float years = ChainMoatWords.Rows(m), inner = 1.3f * Mathf.Max(Across(n), 0.6f * CrownHalf), step = Mathf.Min(Apart, (Farthest - inner) / Mathf.Max(1, MoatRings.Rings(years)));
            return new MoatRings.Shape
            {
                Middle = Raised(g.At[i], g.Tall[i]) + Vector3.up * ((ChainPad.Middle - 0.16f) * g.Tall[i]), Inner = inner / px, Step = step / px, Broad = 0.66f * step / px,
                Thick = Mathf.Max(3.5f, 0.3f * step) / px, Years = years, Kinds = ChainMoatWords.Code(m.kinds), Seed = i % 17 * 0.61f, Count = -100,
                Worn = MoatRings.Bite(m), Side = -0.27f * Mathf.PI, Loose = m.trend < 0 ? 1 : 0
            };
        }

        /// <summary>How high over the middle of the screen a place is seen, which is so far up and so far away: what is nearer to the eye is larger, and lower. All in pixels.</summary>
        static float Risen(float up, float away, float eye)
        {
            const float down = 0.5f, along = 0.86603f;
            return (up * along + away * down) * eye / Mathf.Max(1, eye - up * down + away * along);
        }

        /// <summary>From where to where on the screen all of it is seen if the middle of the rings is so far over the middle (px of a screen 1080 high).</summary>
        static (float from, float to) Ends(float up, float outer, float words, float scale)
        {
            float eye = ChainRoot.PixelsAtOne / scale;
            float from = Risen(up, -outer, eye), to = Mathf.Max(Risen(up, outer, eye), Risen(up, 0, eye) + 0.45f * CrownHalf);
            return (from, to + words + Words * LabelSystem.UiScale / scale);
        }

        /// <summary>The part of the screen that is free for it, as parts of its height from the foot up; and how high the words over a crown are (px of a screen 1080 high).</summary>
        static Vector2 Span => ChainRoot.Upright ? new Vector2(0.40f, 0.785f) : new Vector2(0.17f, 0.93f);

        static float Words => ChainRoot.Upright ? 84 : 76;

        /// <summary>How far over the middle of the rings the highest thing is seen, in pixels of a screen 1080 high: the back of the last ring, or of the crown.</summary>
        internal float Head
        {
            get
            {
                ChainGpu g = ChainGpu.Now;
                int i = node.Index;
                float crownTop = 0.866f * (Crown.y + 0.64f * g.Tall[i] - Centre.y) + 0.45f * g.Reach[i];
                return Mathf.Max(crownTop, moat.Any ? 0.45f * MoatRings.Outer(ring) : 0.866f * g.Tall[i] * 0.4f) / unit;
            }
        }

        /// <summary>So much stays free between that and the words over it: for gold that falls in.</summary>
        internal float Free => Gap(drops);

        static float Gap(int drops) => drops > 0 ? 112 : 20;

        /// <summary>The same, and what else stands under its name: without a moat, on a screen held upright, all that is said of it.</summary>
        static float Room(ChainField.Moat m, int drops) => Gap(drops) + (!m.Any && ChainRoot.Upright ? 125 : 0);

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (rings == null || ChainGpu.Now == null) return;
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
            if (tall != ChainRoot.Upright)
            {
                Set(node);
                // the tree sends the camera to its own first view for the new shape: after that it goes to this one's again
                sent = null;
                steer = 1.5f;
                arrived = false;
                calm = 0;
            }

            Vector3 eye = ChainRoot.ToChain(rig.Cam.transform.position);
            Lay();
            float seen = rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(Centre)).z, scale = LabelSystem.UiScale;
            sees = rig.Cam.projectionMatrix * rig.Cam.worldToCameraMatrix * ChainRoot.Transform.localToWorldMatrix;
            frame = new Vector2(rig.Cam.pixelWidth, rig.Cam.pixelHeight) / Mathf.Max(1e-3f, scale);
            zoom = seen <= 0 ? 0 : ChainRoot.PixelsAtOne / seen * unit / Mathf.Max(1e-4f, scale);
            Night(rig, scale);
            Stems(dt);
            Bits(dt, eye);
            Rings();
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

        /// <summary>Sends the camera down as soon as the tree has its place, and once more if it is somewhere else then; whoever takes the camera in hand has it.</summary>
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
            float years = ChainMoatWords.Rows(moat), part = moat.share is float known && known > 0 ? Mathf.Clamp(known, 0.02f, 1) : 0.5f;
            gate = years <= Low ? Gate.Enter : years < High ? Gate.Look : Gate.Slip;
            drops = Pours(n);
            crowned = ChainTreeLaw.Leaves(n) > 0.2;
            foreach (Rival r in rivals) r.Leaves = Mathf.Clamp(Mathf.RoundToInt((float)ChainTreeLaw.Leaves(n) * (1 - part) / part / named), Few, Many);
            // the named ones stand nearest to it
            while (!moat.Any && rivals.Count < Crowd) rivals.Add(new Rival());
            for (int k = 0; k < rivals.Count; k++)
            {
                Rival r = rivals[k];
                r.Works = r.Node?.works ?? n.works;
                if (!moat.Any) r.Leaves = 5 + k % 3;
                r.Pad = new ChainPad(900 + 31 * n.Index + k, r.Leaves, false);
            }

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

        /// <summary>Where the rings lie and how they are seen from here; and where those who try stand, again whenever that has changed.</summary>
        void Lay()
        {
            int i = node.Index;
            ChainGpu g = ChainGpu.Now;
            float reach = Mathf.Max(1e-4f, g.Reach[i]), row = 0.019f * ChainForm.Now.Of(node).Leaf / Mathf.Max(1e-6f, ChainTree.Whole.Leaf);
            float px = moat.Any ? Across(node) / reach : Mathf.Min(1.1f * 26 / row, (ChainRoot.Upright ? 110 : 200) / reach);
            unit = 1 / Mathf.Max(1e-3f, px);
            ring = moat.Any ? Lie(node, px) : new MoatRings.Shape { Middle = Crown };
            int shape = (Squat ? 2 : ChainRoot.Upright ? 1 : 0) + 3 * i;
            if (laid == shape && (laidAt - Centre).sqrMagnitude < 1e-8f * row && Mathf.Abs(laidSize / px - 1) < 1e-3f) return;
            laid = shape;
            laidAt = Centre;
            laidSize = px;
            for (int k = 0; k < rivals.Count; k++) Stand(rivals[k], k, g);
        }

        /// <summary>Where one of them comes up and where its crown rests: outside the last ring.</summary>
        void Stand(Rival r, int k, ChainGpu g)
        {
            bool tall = ChainRoot.Upright;
            int i = node.Index;
            if (!moat.Any)
            {
                // many beside it, as high as itself: every other one to the other side
                int side = k % 2 == 0 ? -1 : 1, n = k / 2;
                float reach = Middle / unit, step = tall ? 44 : reach > 140 ? 46 : 54;
                r.Rest = Crown + new Vector3(side * (reach + (tall ? 46 : 62) + step * n + 9 * (Hash(k, 3) - 0.5f)), (Hash(k, 5) - 0.5f) * 34 - 4, (Hash(k, 7) - 0.3f) * 60) * unit;
                r.Root = new Vector3(r.Rest.x + side * 14 * unit, r.Rest.y - 640 * unit, r.Rest.z);
            }
            else if (tall && Squat)
            {
                // nor under the words: they stand to the left of the stem, across it from them
                Vector2 at = (named < 2 ? new[] { new Vector2(-300, 480) } : named < 3 ? new[] { new Vector2(-405, 440), new Vector2(-215, 555) } :
                    new[] { new Vector2(-430, 415), new Vector2(-205, 465), new Vector2(-390, 600) })[Mathf.Min(k, Mathf.Clamp(named, 1, 3) - 1)];
                r.Angle = -0.5f * Mathf.PI + at.x / 900;
                r.Rest = ring.Middle + new Vector3(at.x * unit, -at.y * unit / 0.866f, 0);
                r.Root = r.Rest + new Vector3(0.1f * at.x * unit, -520 * unit, 0);
            }
            else if (tall)
            {
                // there is no room beside the rings: they stand in a row under them and under the words
                // an odd row would have its middle one on the stem: that one steps to the left of it
                float x = (k - 0.5f * (named - 1)) * (named > 3 ? 235 : 300), drop = 0.62f * MoatRings.Outer(ring) / unit + 488 + 26 * (k % 2);
                if (named % 2 == 1 && k == named / 2) x = -140;
                r.Angle = -0.5f * Mathf.PI + x / 900;
                r.Rest = ring.Middle + new Vector3(x * unit, -drop * unit / 0.866f, 0);
                r.Root = r.Rest + new Vector3(0.1f * x * unit, -520 * unit, 0);
            }
            else
            {
                // round the left side of the rings, from behind to the front
                float[][] turns = { new float[] { 188 }, new float[] { 156, 216 }, new float[] { 150, 188, 226 }, new float[] { 146, 174, 204, 234 } };
                r.Angle = turns[Mathf.Clamp(named, 1, 4) - 1][k] * Mathf.Deg2Rad;
                float far = Mathf.Max(MoatRings.Outer(ring) / unit + 80, 360) * unit;
                r.Rest = ring.Middle + new Vector3(far * Mathf.Cos(r.Angle), 14 * unit, far * Mathf.Sin(r.Angle));
                r.Root = r.Rest + new Vector3(-(40 + 18 * k) * unit, -640 * unit, 0);
            }

            r.Tip = r.Sent = r.Rest;
        }

        /// <summary>How large a plate of the one in the middle is, and of those who try: the side of its triangle.</summary>
        float Side => Mathf.Clamp(ChainGpu.Now.Reach[node.Index] / (ChainPad.Reach * Mathf.Sqrt(Mathf.Max(1, crown.Count))), 10 * unit, Largest * unit);

        static float Radius(float side, int plates) => ChainPad.Reach * Mathf.Sqrt(plates) * side;

        /// <summary>The side of a plate of those who try: as large as in the middle, smaller where one of them would not stay small with that.</summary>
        float Theirs
        {
            get
            {
                int most = 1;
                foreach (Rival r in rivals) most = Mathf.Max(most, r.Leaves);
                // where the plates of the one in the middle are very small, theirs are not: they would be lost
                return Mathf.Min(Mathf.Max(Side, 17 * unit), Broadest * unit / (ChainPad.Reach * Mathf.Sqrt(most)));
            }
        }

        /// <summary>No crown of one who tries is broader than this on each side of its stem, in pixels.</summary>
        const float Broadest = 56;

        /// <summary>Where the middle of words so broad stands that are left of the rings: at their height no panel lies under them.</summary>
        internal float Beside(float x, float half, float low, float high)
        {
            const int Round = 64;
            const float Air = 8;
            if (x >= See(ring.Middle).x) return x;
            float far = MoatRings.Outer(ring), clear = x;
            for (int i = 0; i < Round; i++)
            {
                float turn = 2 * Mathf.PI * i / Round, on = far * Mathf.Sin(turn);
                Vector2 p = See(ring.Middle + new Vector3(far * Mathf.Cos(turn), ring.Rise * on, on));
                if (p.y >= low && p.y <= high) clear = Mathf.Min(clear, p.x - half - Air);
            }

            return clear;
        }

        /// <summary>The far edge of the crown of one who tries: its name stands over that.</summary>
        internal Vector3 Crest(Rival r)
        {
            float radius = Radius(Theirs, r.Leaves);
            // with the plates that reach furthest
            return r.Rest + new Vector3(0, 0.2f * radius, radius + 0.8f * Theirs);
        }

        /// <summary>Where the plate it has sent is: on its way from its crown toward the middle, as far as the moat lets it.</summary>
        Vector3 Gets(Rival r, float got)
        {
            Vector3 home = r.Tip + Vector3.up * (0.45f * Theirs);
            if (!moat.Any) return home;
            ChainGpu g = ChainGpu.Now;
            int i = node.Index, all = MoatRings.Rings(ring.Years);
            Vector3 goal;
            // over the rings, onto the crown
            if (gate == Gate.Enter) goal = Crown + new Vector3(0.55f * g.Reach[i] * Mathf.Cos(r.Angle), 0.3f * g.Tall[i], 0.55f * g.Reach[i] * Mathf.Sin(r.Angle));
            // to the innermost ring, or well short of it
            else goal = MoatRings.Place(ring, gate == Gate.Look ? 0 : 0.2f * all, r.Angle, 14 * unit);
            float q = Mathf.Clamp01(got);
            return Vector3.Lerp(home, goal, q) + Vector3.up * (64 * unit * Mathf.Sin(Mathf.PI * q));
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
            Vector3 at = rig.Cam.WorldToViewportPoint(ChainRoot.ToWorld(Centre));
            float outer = moat.Any ? MoatRings.Outer(ring) / unit : 0, px = scale / rig.Cam.pixelHeight, clear = Mathf.Max(Mathf.Max(outer, ChainGpu.Now.Reach[node.Index] / unit), 150) * zoom;
            float upto = at.y + ((Head + Room(moat, drops)) * zoom + Words) * px, low = at.y - ((moat.Any ? 0.7f * outer : 160) * zoom + 60) * px;
            veil.sharedMaterial.SetVector(BehindId, new Vector4(at.x, 0.5f * (upto + low), (clear + 560) * px, 0.5f * (upto - low) + 300 * px));
            veil.sharedMaterial.SetVector(WordsId, Part(said.Beside));
            veil.sharedMaterial.SetVector(OverId, Part(said.Above));
            shade.sharedMaterial.SetVector(VeilId, new Vector4(0.03f, Mathf.Clamp(at.x, 0.01f, 0.99f), Mathf.Clamp(at.y, 0.01f, 0.99f), 0));
            bool tall = ChainRoot.Upright;
            shade.sharedMaterial.SetVector(ClearId, new Vector4((clear + (tall ? 10 : 40)) * px, (tall ? 250 : 210) * px, (tall ? 210 : 260) * px, 0));
        }

        /// <summary>The middle of a part of the screen and half its size, 0 to 1.</summary>
        Vector4 Part(Rect r) => new Vector4(r.center.x / frame.x, r.center.y / frame.y, 0.5f * r.width / frame.x, 0.5f * r.height / frame.y);

        /// <summary>The rings, from the middle outwards as the picture opens; a light counts them, or follows the plate that tries to cross.</summary>
        void Rings()
        {
            rings.Clear();
            if (moat.Any)
            {
                float shown = Smooth(open);
                int all = MoatRings.Rings(ring.Years);
                MoatRings.Shape s = ring;
                s.Light = 2.3f * shown;
                s.Open = Smooth((time - 0.2f) / 1.4f) * shown;
                // one ring after the other, soon after one has come and now and then again
                float each = Mathf.Clamp(1.9f / all, 0.11f, 0.45f), run = Mathf.Repeat(time - 1.3f, all * each + 15);
                s.Count = crossing > -100 ? crossing : time < 1.3f ? -100 : run / each - 1;
                float lay = Mathf.Repeat(time / 17 + 0.08f, 1);
                s.Laid = moat.trend > 0 ? lay < 0.72f ? lay / 0.72f : Mathf.Clamp01((0.88f - lay) / 0.16f) : 0;
                rings.Add(s);
            }

            rings.Draw();
        }

        void Stems(float dt)
        {
            float shown = Smooth(open);
            fallen += dt * 0.11f;
            // the wood it stands on: from the dark up to where its limbs part under the crown
            ChainGpu g = ChainGpu.Now;
            int i = node.Index;
            float[] works = node.works;
            Vector4 tiers = new Vector4(works[0], works[1], works[2], i * 0.37f);
            float thin = crowned ? Mathf.Clamp(0.9f * g.Knot[i], 3.2f * unit, Mathf.Max(8 * unit, 0.3f * g.Reach[i])) : Bare;
            float thick = Mathf.Clamp(g.Knot[i], thin, crowned ? Mathf.Max(thin, 46 * unit) : 1.6f * thin);
            Vector3 from = g.Foot[i] + Vector3.up * (crowned ? 0 : 0.6f * thin);
            for (int k = 0; k < Steps; k++)
            {
                float d = (1 - k / (Steps - 1f)) * 640 * unit;
                Vector3 p = from - Vector3.up * d + new Vector3(Mathf.Sin(d / (190 * unit) + i) - Mathf.Sin(i), 0, 0) * (13 * unit * Mathf.Clamp01(d / (200 * unit)));
                Vector4 q = p;
                float end = Mathf.Clamp01(1 - d / thin);
                // under a crown it narrows to where its limbs part; a bare one ends in a round
                q.w = Mathf.Lerp(thin, thick, Smooth(d / (420 * unit))) * (crowned ? Mathf.Lerp(0.45f, 1, Smooth(d / (110 * unit))) : Mathf.Sqrt(Mathf.Max(0.001f, 1 - end * end)));
                stemTexel[k] = q;
            }

            made[0] = tiers;
            runs[0] = new Vector4(2.3f * shown, 0.55f, fallen, 640 * unit);

            crossing = -100;
            for (int k = 0; k < MostStems - 1; k++)
            {
                if (k >= rivals.Count)
                {
                    runs[k + 1] = Vector4.zero;
                    continue;
                }

                Rival r = rivals[k];
                Climb(r, k);
                Vector3 sway = new Vector3(Mathf.Sin(time * 0.83f + k * 2.1f), 0.4f * Mathf.Sin(time * 1.13f + k), 0.6f * Mathf.Sin(time * 0.61f + k * 3)) * (1.6f * unit);
                r.Tip = r.Rest + sway - Vector3.up * (r.Dip * unit);
                r.Sent = Gets(r, r.Got) - Vector3.up * (50 * r.Peel * unit);
                if (moat.Any && r.Got > 0.02f)
                {
                    Vector3 d = r.Sent - ring.Middle;
                    float at = (new Vector2(d.x, d.z).magnitude - ring.Inner - 0.5f * ring.Broad) / Mathf.Max(1e-5f, ring.Step);
                    if (at > -0.5f && at < MoatRings.Rings(ring.Years) - 0.5f) crossing = at;
                }

                // it bends as one branch from its root to under its crown
                Vector3 top = r.Tip - Vector3.up * (0.35f * Radius(Theirs, r.Leaves)), a = r.Root, b = Vector3.Lerp(a, new Vector3(r.Rest.x, top.y, r.Rest.z), 0.72f), c = top - Vector3.up * (0.22f * (top.y - a.y)), last = a;
                float thinner = (moat.Any ? 1 : 0.62f) * unit, length = 0;
                for (int s = 0; s < Steps; s++)
                {
                    float t = s / (Steps - 1f), u = 1 - t;
                    Vector3 p = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * top;
                    p.x += 9 * unit * Mathf.Sin(t * 5.2f + k * 1.7f) * u;
                    length += (p - last).magnitude;
                    last = p;
                    Vector4 q = p;
                    q.w = Mathf.Lerp(5.5f, 3.2f, t) * thinner;
                    stemTexel[(k + 1) * Steps + s] = q;
                }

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

        /// <summary>Seconds one of them is at it: where it slips, and where it gets to the rim.</summary>
        const float Long = 12.5f, Short = 9.5f;

        /// <summary>The first is on its way so many seconds earlier than the picture begins.</summary>
        const float Early = 1.5f;

        /// <summary>
        /// They send one after the other. Across many rings a plate gets slower and slower, holds, slips and falls back to where it began;
        /// across fewer it gets as far as the innermost ring and goes back; over one or two it gets in, takes a plate and goes home.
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
                // the one before still has its plate for a while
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

        // ---------------------------------------------------------------- plates, drops and panels

        /// <summary>A panel of a ring (1), a drop (2) or a plate (3). One that has shrunk to a speck is not drawn.</summary>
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

        /// <summary>Which of the three the plate at a part of all plates is, from the middle out, as MoInk has them.</summary>
        static int Tier(float[] w, float part)
        {
            return part < w[2] ? 1 : part < w[2] + w[1] ? 3 : 2;
        }

        /// <summary>How the plates of a small crown lie: tipped a little toward who looks, as all crowns are.</summary>
        static readonly Vector3 Up = new Vector3(0, 0.90f, -0.44f), Back = new Vector3(0, 0.44f, 0.90f);

        void Bits(float dt, Vector3 eye)
        {
            bitCount = 0;
            float shown = Smooth(open);
            bool gold = ChainForm.Now.Leaves(node).y >= 1;
            float side = Theirs;
            for (int k = 0; k < rivals.Count; k++)
            {
                Rival r = rivals[k];
                float here = shown * Smooth((time - 0.35f - 0.12f * k) * 1.3f) * Mathf.Sqrt(r.Here), radius = Radius(side, r.Leaves);
                for (int l = 0; l < r.Leaves; l++)
                {
                    // the same mosaic and the same shell as the crown in the middle, small
                    Vector2 cell = r.Pad.Cell[l];
                    Vector3 on = ChainPad.Dish(cell / (ChainPad.Reach * Mathf.Sqrt(r.Leaves)));
                    Vector3 at = r.Tip + new Vector3(on.x * radius, (on.y - ChainPad.Middle) * 0.7f * radius, on.z * radius);
                    bool down = Mathf.Repeat(cell.y / 0.8660254f, 1) > 0.17f && Mathf.Repeat(cell.y / 0.8660254f, 1) < 0.6f;
                    Bit(at, 0.53f * side * here, down ? -Back : Back, Up, 3, 1.9f * shown, Tier(r.Works, (l + 0.5f) / r.Leaves), Hash(k, l) * 40);
                }

                // the plate it has sent, and the one it brings home
                if (r.Got > 0.02f) Bit(r.Sent, 0.85f * side * here, Back, Up, 3, 2.9f * shown, Tier(r.Works, 0.5f), 5.5f + k);
                if (r.Carries) Bit(r.Got > 0.02f ? r.Sent + new Vector3(0, 0, 0.9f * side) : r.Tip + Vector3.up * (0.45f * side), 0.75f * side * here, Back, Up, 3, 3.2f * shown, gold ? -1 : Tier(node.works, 0.6f), 9.5f);
            }

            if (moat.Any)
            {
                if (gate == Gate.Slip) Lost(side, shown);
                if (ring.Worn > 0) Crumbs(shown);
            }

            if (drops > 0) Pour(eye, shown);

            for (int b = bitCount; b < MostBits; b++) bitTexel[b].w = 0;
            bitTable.SetPixelData(bitTexel, 0);
            bitTable.Apply(false, false);
        }

        /// <summary>One whose plate slips on a deep moat loses it.</summary>
        void Lost(float side, float shown)
        {
            if (rivals.Count == 0) return;
            float now = (time + Early) / Long;
            int round = Mathf.FloorToInt(now), k = round % rivals.Count;
            float t = (now - round - 0.70f) * Long;
            if (t <= 0) return;
            Rival r = rivals[k];
            Vector3 from = Gets(r, r.Best);
            Vector3 at = from + new Vector3((-26 * t + 13 * Mathf.Sin(2.3f * t)) * unit, -(20 * t + 21 * t * t) * unit, -14 * unit);
            float spin = 2.1f * t;
            Vector3 way = new Vector3(Mathf.Cos(spin), 0.45f * Mathf.Sin(1.4f * spin), Mathf.Sin(spin)).normalized, looks = Vector3.Cross(way, new Vector3(Mathf.Sin(0.7f * spin), 0.3f, Mathf.Cos(0.7f * spin))).normalized;
            Bit(at, 0.8f * side * Mathf.Clamp01(3.4f - t), way, looks, 3, 1.8f * shown, Tier(r.Works, 0.5f), 3.3f);
        }

        /// <summary>Panels that come loose from the outermost ring where it is worn, and fall.</summary>
        void Crumbs(float shown)
        {
            int from = moat.trend < 0 ? 7 : 3, all = MoatRings.Rings(ring.Years);
            float length = Mathf.Lerp(13, 6.5f, moat.wear / 3), foot = Dawn.x * frame.y + 14, half = 0.5f * (6.2831853f / Panels) * (ring.Inner + (all - 1) * ring.Step);
            int kinds = ring.Kinds, kind = kinds >> (4 * Mathf.Min(2, (kinds >> 4 & 15) == 0 ? 0 : kinds >> 8 == 0 ? 1 : 2)) & 15;
            for (int k = 0; k < from; k++)
            {
                float now = time / length + 0.37f + k / (float)from + Hash(k, 21) * 0.06f;
                int round = Mathf.FloorToInt(now);
                float t = (now - round) * length, luck = Hash(k + 31 * round, 2), turn = ring.Side + (luck - 0.5f) * 1.6f * Mathf.PI * ring.Worn;
                Vector3 at = MoatRings.Place(ring, all - 1, turn), out_ = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                float hangs = 1.1f, f = Mathf.Max(0, t - hangs), fell = 30 * f * f / (1 + 0.32f * f);
                at += out_ * (12 * Mathf.Min(1, t / hangs) * unit) + new Vector3(5 * Mathf.Sin(1.9f * f + k) * Mathf.Min(1, f), -fell - 4 * Mathf.Min(1, t / hangs), 0) * unit;
                float spin = f * (1.6f + 1.4f * luck) + 0.25f * Mathf.Sin(t * 9) * Mathf.Clamp01(1 - f), c = Mathf.Cos(spin), s = Mathf.Sin(spin);
                Vector3 tangent = new Vector3(-out_.z, 0, out_.x), way = (tangent * c + Vector3.up * s).normalized, looks = (Vector3.up * c - tangent * s).normalized;
                float left = Mathf.Clamp01((330 - fell) / 130) * Mathf.Clamp01(t / 0.3f) * Mathf.InverseLerp(foot, foot + 60, See(at).y);
                if (!Worded(at, half)) Bit(at, half * left, way, looks, 1, 2.1f * shown, kind, 2 + k + 0.3f * round);
            }
        }

        /// <summary>Whether something so large at this place would lie on the words beside.</summary>
        bool Worded(Vector3 at, float size)
        {
            Rect r = said.Beside;
            float by = size / unit * zoom + 8;
            Vector2 p = See(at);
            return p.x > r.xMin - by && p.x < r.xMax + by && p.y > r.yMin - by && p.y < r.yMax + by;
        }

        /// <summary>Gold that falls into its crown from above, from right under the words.</summary>
        void Pour(Vector3 eye, float shown)
        {
            float from = Head + Room(moat, drops) - 18, deep = from - 0.45f * Head, broad = Mathf.Clamp(0.8f * ChainGpu.Now.Reach[node.Index] / unit, 34, 90);
            Vector3 middle = Centre;
            middle.x = ChainGpu.Now.At[node.Index].x;
            for (int k = 0; k < drops; k++)
            {
                float t = Mathf.Repeat(time * 118 / deep + Hash(k, 41), 1), a = 6.2831853f * Hash(k, 43), far = broad * Mathf.Sqrt(Hash(k, 47));
                Vector3 at = middle + new Vector3(far * Mathf.Cos(a), from - t * deep, 0.6f * far * Mathf.Sin(a)) * unit, looks = eye - at;
                looks.y = 0;
                Bit(at, 8.5f * unit, Vector3.down, looks.normalized, 2, 2.6f * shown * Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1 - t) / 0.12f), -1, 0.5f + k);
            }
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
            rings?.Dispose();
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
