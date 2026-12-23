using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// The scale of space, as the wheel of a radial compressor: every size we know by name is a blade that leaves our line when that has shrunk to
    /// its size, and sweeps outward exponentially, so each new one opens inside the last (<see cref="SpaceLaw"/>). A blade is cut from a few flat
    /// facets (<see cref="BladeForm"/>) that run outward as fast as they are far. Between the bodies on a blade and on the next smaller one a wedge
    /// says that the one is a small spot of the other (<see cref="SpaceWedges"/>). When the first view of cosmic time is reached the blades peel
    /// off the line, the largest first.
    ///
    /// One mesh of faces and one of their edges serve every view: they only say which blade and where on it a vertex is, and the shader places it by
    /// the law (Why/SpaceBlade). What a point of the screen shows of them, <see cref="SpaceSight"/> knows; the words on them are
    /// <see cref="SpaceNames"/>, their answer to the pointer <see cref="SpacePointer"/>.
    /// </summary>
    public sealed class ExpansionGridLayer : GraphLayer
    {
        /// <summary>Anchor of the blades themselves, for the tour.</summary>
        public const string AnchorKey = "matter:_expansion";

        /// <summary>Key of the shared <see cref="MatterScale"/> (<see cref="GraphContext.Share"/>).</summary>
        public const string ScaleKey = "matter.scale";

        /// <summary>The smoke checks: the scale of space is read out in the views of space, the shaders' law is the code's, and what is read out at a
        /// point of the screen is what is drawn there.</summary>
        public const string SmokeCheck = "scale-of-space", LawCheck = "space-law", SightCheck = "space-sight";

        static readonly string[] CheckedViews = { "cosmos", "stars", "earth" };

        /// <summary>The views that tell the story of space; in all others the blades are what stands behind another story.</summary>
        static readonly string[] OwnViews = { "overview", "cosmos", "stars", "earth" };

        /// <summary>The blades of the running scene (null before they are built).</summary>
        public static ExpansionGridLayer Current { get; private set; }

        /// <summary>How far along a blade reaches now, in e-folds, for the strands that run out on the rims (they end at its tip).</summary>
        public static float StrandTip { get; private set; }

        const string ShaderName = "Why/SpaceBlade", DepthShaderName = "Why/SpaceDepth";

        static readonly int EndsId = Shader.PropertyToID("_Ends");

        const int Queue = GraphMaterials.QueueMatter - 300;

        /// <summary>How fast the blades follow a view's matter emphasis (per second), as the rest of the red layer does.</summary>
        const float EmphasisSpeed = 1.6f;

        /// <summary>Behind another story (no more emphasis on matter than the first) the blades are dark; they come back toward the
        /// second. The light that runs along time keeps the share <see cref="QuietRun"/> of its strength there.</summary>
        const float QuietAt = 0.6f, FullAt = 1f, QuietRun = 0.45f;

        /// <summary>The blades step back as a lens comes this close to their end (arc), and are gone there.</summary>
        const float LeftBehindArc = 0.06f;

        /// <summary>Below this share of their light the blades at a point are too faint to read out.</summary>
        const float ReadoutVisibility = 0.1f;

        /// <summary>Facets that run out a second, and how fast one may go at most in the middle of the screen (px at 1080p a second): close by they
        /// slow down, so that one can look at them.</summary>
        const float RunsOut = 0.2f, FastestPx = 26;

        /// <summary>By so many facets their own tones repeat (Why/SpaceBlade), so the count may start again.</summary>
        const int FacetsRound = 64;

        /// <summary>Seconds in which the light runs along time once, the length of its tail and of its head (shares of its way) and how much of its
        /// time it takes to come and to go.</summary>
        const double RunSeconds = FlowClock.WrapSeconds / 400;
        const float RunTail = 0.09f, RunHead = 0.045f, RunComes = 0.06f, RunGoes = 0.16f;

        /// <summary>The peel: seconds before the first blade opens, between one blade and the next smaller, and in which one opens.</summary>
        const float PeelFrom = 0.4f, PeelEach = 0.2f, PeelSeconds = 0.9f;

        /// <summary>WHY_BLADES of Why/SpaceBlade.</summary>
        public const int Most = 16;

        const string Blurb =
            "Each blade is a size of space we know by name, from all we can see down to one person, and each one opens inside a larger one. The swing " +
            "outward is our own zooming in. Space itself grows as well, about 1,100 times since the first light, but what gravity holds together does not. " +
            "The small bright spot on one is the whole of the next, and each rib on the way between them is ten times wider.";

        public override int Order => 6;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;    // size; facets along, or e-folds before a blade's end; row, or share of a fin's angle
            public Vector4 P;      // blade's rank or -1 - rank; highlight id or which fin; corner of the facet or side of the line; facet's number or end
            public Vector3 Other;  // of a line: its other end (along, row), how strong it is
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3)
        };

        static readonly int ProbeId = Shader.PropertyToID("_Probe"), BranchId = Shader.PropertyToID("_WhySpaceBranch"), FadeId = Shader.PropertyToID("_WhySpaceFade"), QuietId = Shader.PropertyToID("_Quiet"),
            CellsId = Shader.PropertyToID("_Cells"), RunId = Shader.PropertyToID("_Run"), HoverId = Shader.PropertyToID("_Hover"),
            OpenId = Shader.PropertyToID("_WhySpaceOpen"), LitId = Shader.PropertyToID("_WhySpaceLit");

        Vertex[] shellVertices, rimVertices;
        int[] shellIndices, rimIndices;
        Material shells, rims;
        MeshRenderer shellRenderer, rimRenderer, depthRenderer;
        MatterScale scale;
        MatterLayout layout;
        List<SpaceShell> all;
        List<SpaceGap> gaps;
        SpaceSight sight;

        /// <summary>The arcs of the epochs of matter: where one of them or a turning point stands, a date may stand too.</summary>
        float[] epochArcs;
        readonly SpaceNames names = new SpaceNames();
        readonly SpacePointer pointer = new SpacePointer();
        ViewWatch watch;
        float emphasis = -1, shown = -1, quiet = -1, pace = 1;
        double runOut, runOutAt;
        int branchLaw = -1;
        bool ours = true;

        // how far each blade has peeled off (0 to 1), and the clock of the peel
        readonly float[] open = new float[Most];
        float peel;
        bool pushOpen = true;

        /// <summary>The share of its light each blade has, and whether it was ever handed to the shader.</summary>
        readonly float[] light = new float[Most];
        bool lit;

        /// <summary>A blade without a body has this share of the light of one with a body; so fast (a second) it goes from one to the other.</summary>
        const float Bare = 1f / 3, LightSpeed = 1.5f;

        /// <summary>A shot list's <c>space=0</c> leaves the blades out, to see what they cost; its <c>flow=SECONDS</c> has stopped the clock.</summary>
        static bool left, stopped;

        // the readout of the middle of the screen, looked at again only when the camera, the law or the screen changes
        int readCamera = -1, readLaw = -1, readWidth, readHeight;
        bool middleSeen;
        SpaceLod.Reading middle;

        /// <summary>Seconds a peel takes of so many blades.</summary>
        float PeelLasts => PeelFrom + PeelEach * (all.Count - 1) + PeelSeconds;

        // ------------------------------------------------------------------ the blades

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out string error);
            if (file == null)
            {
                Debug.LogWarning("[Why] ExpansionGridLayer: " + error);
                return;
            }

            layout = MatterLayout.Build(file);
            if (layout.IsEmpty) return;
            scale = new MatterScale(layout);
            all = SpaceShells.All(layout);
            epochArcs = new float[file.Epochs.Count + 1];
            for (int i = 0; i < file.Epochs.Count; i++) epochArcs[i] = DeepTime.Arc(file.Epochs[i].Ya);
            epochArcs[file.Epochs.Count] = layout.BigBangArc;
            gaps = SpaceShells.Gaps(all);
            List<SpaceSight.Wall> seen = new List<SpaceSight.Wall>(all.Count);
            foreach (SpaceShell shell in all) seen.Add(new SpaceSight.Wall { Size = shell.Size });
            sight = new SpaceSight(seen, open);
            Build();
            Anchors.Register(new Anchor
            {
                Key = AnchorKey, Label = "Scale of space", Blurb = Blurb, Level = GraphLevel.Matter,
                YearsAgo = layout.BigBangYa, EndYearsAgo = 0, Y = GraphStyle.MatterY, Rho = 0,
                Ids = SpaceShells.Ids, Tier = 2
            });
            ctx.Share(ScaleKey, scale);
            names.Prepare(ctx, all);
            Debug.Log($"[Why] ExpansionGridLayer.Prepare {sw.ElapsedMilliseconds} ms: {all.Count} blades, {shellVertices.Length} + {rimVertices.Length} vertices");
        }

        /// <summary>
        /// The facets of a blade: triangles between rows of corners, every other row half a facet farther along. Each
        /// has corners of its own, so that it is flat. The lit edges are straight pieces from corner to corner, only where the form turns.
        /// </summary>
        void Build()
        {
            List<Vertex> facets = new List<Vertex>(12_000), lines = new List<Vertex>(8_000);
            List<int> lineIndices = new List<int>(12_000);
            void Line(float size, float rank, float id, Vector2 a, Vector2 b, float strong)
            {
                int first = lines.Count;
                for (int end = 0; end < 2; end++)
                    for (int side = -1; side < 2; side += 2)
                    {
                        Vector2 at = end == 0 ? a : b, other = end == 0 ? b : a;
                        lines.Add(new Vertex { Pos = new Vector3(size, at.x, at.y), P = new Vector4(rank, id, side, end), Other = new Vector3(other.x, other.y, strong) });
                    }

                Quad(lineIndices, first, first + 1, first + 2, first + 3);
            }

            float Half(int row) => (row & 1) != 0 ? 0.5f : 0;
            for (int rank = 0; rank < all.Count; rank++)
            {
                SpaceShell shell = all[rank];
                float size = (float)shell.Size;
                Vertex At(int k, int row, int corner, float number) => new Vertex { Pos = new Vector3(size, k + Half(row), row), P = new Vector4(rank, shell.Id, corner, number) };
                for (int row = -1; row < BladeForm.Rows; row++)
                {
                    bool odd = (row & 1) != 0;
                    for (int k = 0; k < BladeForm.Along; k++)
                    {
                        float number = 2 * k;
                        facets.Add(At(k, row, 0, number));
                        facets.Add(At(k + 1, row, 1, number));
                        facets.Add(At(odd ? k + 1 : k, row + 1, 2, number));
                        facets.Add(At(odd ? k : k + 1, row, 0, number + 1));
                        facets.Add(At(k + 1, row + 1, 1, number + 1));
                        facets.Add(At(k, row + 1, 2, number + 1));
                    }
                }

                // the edge of the lip, the rim, the ridge and the foot
                foreach ((int row, float strong) in new[] { (-1, 0.35f), (0, 1f), (1, 0.5f), (BladeForm.Rows, 0.3f) })
                    for (int k = 0; k < BladeForm.Along; k++)
                        Line(size, rank, shell.Id, new Vector2(k + Half(row), row), new Vector2(k + 1 + Half(row), row), strong);

                // the edge at its tip, from its lip down to its foot
                for (int row = -1; row < BladeForm.Rows; row++) Line(size, rank, shell.Id, new Vector2(999, row), new Vector2(999, row + 1), 0.8f);
            }

            shellVertices = facets.ToArray();
            shellIndices = new int[facets.Count];
            for (int i = 0; i < shellIndices.Length; i++) shellIndices[i] = i;
            rimVertices = lines.ToArray();
            rimIndices = lineIndices.ToArray();
        }

        static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
            indices.Add(c);
            indices.Add(b);
            indices.Add(d);
        }

        static Mesh ToMesh(string name, Vertex[] vertices, int[] indices)
        {
            const MeshUpdateFlags quietly = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, quietly);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, quietly);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length), quietly);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f); // the shader places it
            mesh.UploadMeshData(true);
            return mesh;
        }

        public override void Upload(GraphContext ctx)
        {
            if (shellVertices == null) return;
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogError("[Why] ExpansionGridLayer: shader " + ShaderName + " is missing; space is not drawn");
                shellVertices = null;
                return;
            }

            // the ground of all: the blades hide one another and are hidden by the lands, and everything else is laid over them
            shells = Tune(new Material(shader) { renderQueue = Queue }, false);
            rims = Tune(new Material(shader) { renderQueue = Queue + 1 }, true);
            shellRenderer = AddMesh("SpaceShells", ToMesh("SpaceShells", shellVertices, shellIndices), shells);
            rimRenderer = AddMesh("SpaceRims", ToMesh("SpaceRims", rimVertices, rimIndices), rims);
            Vertex[] screen = { new Vertex { Pos = new Vector3(-1, -1) }, new Vertex { Pos = new Vector3(3, -1) }, new Vertex { Pos = new Vector3(-1, 3) } };
            Shader depth = Shader.Find(DepthShaderName);
            if (depth != null) depthRenderer = AddMesh("SpaceDepth", ToMesh("SpaceDepth", screen, new[] { 0, 1, 2 }), new Material(depth) { renderQueue = Queue + 2 });
            names.ShadeWith(AddMesh);
            pointer.Build(transform);
            shellVertices = rimVertices = null;
            shellIndices = rimIndices = null;
            Current = this;
            Peel(0);
            for (int rank = 0; rank < light.Length; rank++) light[rank] = 1;
            Shader.SetGlobalFloatArray(LitId, light);
            SmokeChecks.Register(SmokeCheck, Check);
            SmokeChecks.Register(LawCheck, SameLaw);
            SmokeChecks.Register(SightCheck, SameSight);
            Frontier.FrontierShots.Setting("space", v => left = v == "0");
            // and one to stop the flow clock at a second: either side of its wrap the picture must be the same
            Frontier.FrontierShots.Setting("flow", v =>
            {
                FlowClock.Reset(double.Parse(v, CultureInfo.InvariantCulture));
                if (!stopped) FlowClock.Hold();
                stopped = true;
            });
        }

        static Material Tune(Material m, bool rim)
        {
            m.SetColor("_Ground", GraphStyle.Background);
            m.SetFloat("_Rim", rim ? 1 : 0);
            m.SetFloat("_ZWrite", rim ? 0 : 1);
            m.SetFloat("_Dims", SpaceSight.Ends.z);
            m.SetVector("_Form", new Vector4(BladeForm.RootAngle, BladeForm.TipAngle, BladeForm.Narrows, BladeForm.Lip));
            m.SetVector("_Sculpt", new Vector4(BladeForm.Ridge, BladeForm.Rake, BladeForm.RakeAtTip, 0));
            m.SetVector(CellsId, new Vector4(BladeForm.FacetLong, 0, LinePx, 0));
            return m;
        }

        /// <summary>Half the width of a facet's run (px at 1080p), as the lines' widths are counted.</summary>
        const float LinePx = 0.8f;

        public override void OnFocus(ViewPreset preset)
        {
            SpaceLaw.Head(preset);
            names.OnFocus(preset);
            string like = preset == null ? null : ViewNames.Like(preset);
            ours = preset == null || Array.IndexOf(OwnViews, like) >= 0;
        }

        /// <summary>Moves the peel on: at the start the blades open one after the other from the largest, and then they stay; on the way from one
        /// view to another the law carries them, and none is ever away.</summary>
        void Peel(float dt)
        {
            if (GraphReveal.On) peel = PeelLasts; // the opening grows them itself
            bool done = peel >= PeelLasts;
            if (done && !pushOpen) return;
            peel = Mathf.Min(peel + dt, PeelLasts);
            for (int rank = 0; rank < all.Count; rank++)
                open[rank] = peel >= PeelLasts ? 1 : Mathf.SmoothStep(0, 1, (peel - PeelFrom - PeelEach * (all.Count - 1 - rank)) / PeelSeconds);

            pushOpen = peel < PeelLasts;
            Shader.SetGlobalFloatArray(OpenId, open);
            readCamera = -1;
        }

        /// <summary>
        /// The places on the screen where a blade leaves our line with no event there: the blades stand round the line and not at a date,
        /// so no date is written beside such a place. Empty where space is not the story told.
        /// </summary>
        public void Feet(Camera cam, float near, List<Vector2> into)
        {
            into.Clear();
            if (all == null || !ours || shown <= 0 || GraphReveal.On) return;
            float ends = Mathf.Lerp(BladeForm.EndsInLens, BladeForm.EndsOnClock, SpaceLaw.Now.OnTheClock);
            Vector2 On(float u)
            {
                Vector3 s = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, GraphStyle.MatterY, 0));
                return s.z > 0 ? (Vector2)s : new Vector2(-1e6f, -1e6f);
            }

            foreach (SpaceShell shell in all)
            {
                BladeForm.Stretch(SpaceLaw.Now, shell.Size, ends, out double from, out double full);
                if (full <= from) continue;
                Vector2 foot = On((float)SpaceLaw.Now.ArcAt(from));
                bool met = false;
                for (int i = 0; i < epochArcs.Length && !met; i++) met = (On(epochArcs[i]) - foot).sqrMagnitude < near * near;
                IReadOnlyList<Causes.TurningPoint> points = Causes.CausesLayer.Current != null ? Causes.CausesLayer.Current.Web?.Points : null;
                for (int i = 0; points != null && i < points.Count && !met; i++) met = (On(points[i].Arc) - foot).sqrMagnitude < near * near;
                if (!met) into.Add(foot);
            }
        }

        /// <summary>How far the blade of a rank has peeled off (0 to 1).</summary>
        public float Open(int rank) => open[rank];

        /// <summary>
        /// Blades that carry a body are the story beside those that do not: <paramref name="carried"/> says for each rank how much of a body stands on it.
        /// Where no body stands anywhere, every blade keeps its full light.
        /// </summary>
        public void Carry(float[] carried)
        {
            float any = 0;
            foreach (float body in carried) any = Mathf.Max(any, body);
            bool moved = false;
            for (int rank = 0; rank < light.Length; rank++)
            {
                float target = Mathf.Lerp(1, Mathf.Lerp(Bare, 1, rank < carried.Length ? carried[rank] : 0), any);
                // at a stop only the two blades of its wedge are lit
                target = Mathf.Lerp(target, SpaceStop.BladeLight(rank), SpaceStop.Shown);
                float next = lit ? Mathf.MoveTowards(light[rank], target, GraphTime.Delta * LightSpeed) : target;
                moved |= next != light[rank];
                light[rank] = next;
            }

            lit = true;
            if (moved) Shader.SetGlobalFloatArray(LitId, light);
        }

        /// <summary>How bright the blades are behind a point of the screen: 0 in the dark between them, most beside a rim.</summary>
        public float Glare(Camera cam, Vector2 screen) =>
            sight != null && shown > 0 && sight.Look(cam, screen, out SpaceSight.Hit hit) ? shown * hit.There * light[hit.Shell] * (hit.Angle < 0.35f ? 1 : 0.5f) : 0;

        // ------------------------------------------------------------------ every frame

        /// <summary>
        /// The law follows the view; the blades follow its matter emphasis (life's views dim the red tier unless the director points
        /// at matter), run; the names and the pointer's card keep to their blades, and the middle of the screen is read out.
        /// </summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (shells == null) return;
            SpaceLaw.Tick();
            float target = 1f;
            GraphRoot root = GraphRoot.Instance;
            if (root != null && root.CurrentPreset != null) target = ours ? root.CurrentPreset.MatterEmphasis : Mathf.Min(root.CurrentPreset.MatterEmphasis, QuietAt);
            if (Highlighter.IsHighlighted(SpaceShells.Ids) || Highlighter.IsHighlighted(layout.AllIds)) target = 1f;
            emphasis = emphasis < 0 ? target : Mathf.MoveTowards(emphasis, target, GraphTime.Delta * EmphasisSpeed);

            // a lens on the human branch has left the red tier behind
            WarpState warp = GraphWarp.Current;
            float ends = Mathf.Lerp(BladeForm.EndsInLens, BladeForm.EndsOnClock, SpaceLaw.Now.OnTheClock);
            shells.SetFloat(EndsId, ends);
            rims.SetFloat(EndsId, ends);
            sight.Reaching = ends;
            float light = emphasis * Mathf.Lerp(1, Mathf.InverseLerp(MatterLayout.EndArc, MatterLayout.EndArc + LeftBehindArc, warp.FocusArc), warp.FadeAmount);
            if (Mathf.Abs(light - shown) > 1e-3f || (light <= 0 && shown > 0))
            {
                shown = light;
                GraphMaterials.SetAlpha(shells, light);
                GraphMaterials.SetAlpha(rims, light);
            }

            float calm = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(QuietAt, FullAt, emphasis));
            if (calm != quiet)
            {
                quiet = calm;
                shells.SetFloat(QuietId, calm);
                rims.SetFloat(QuietId, calm);
                readLaw = -1;
            }

            bool drawn = shown > 0 && !left;
            if (shellRenderer.enabled != drawn)
            {
                shellRenderer.enabled = rimRenderer.enabled = drawn;
                if (depthRenderer != null) depthRenderer.enabled = drawn;
            }

            if (watch.Again() is ViewPreset view) OnFocus(view);
            if (branchLaw != SpaceLaw.Version)
            {
                branchLaw = SpaceLaw.Version;
                Branch();
            }

            Peel(GraphTime.Delta);
            // the strands on the rims end at the tips; the last of them is the Sun's, which opens with the sixth blade from the smallest
            StrandTip = Mathf.Max(ends * open[Math.Min(5, all.Count - 1)], 1e-3f);
            names.Tick(ctx, rig, this, ends);
            Readout(rig);
            Weave();
            Run(warp);
            bool answers = Readable && drawn && calm <= 0 && root != null && !root.TourActive;
            Vector4 hover = pointer.Tick(rig, sight, all, names, answers);
            shells.SetVector(HoverId, hover);
            rims.SetVector(HoverId, hover);
        }

        /// <summary>Where the human branch leaves the red tier now, and which way it runs: the blades dissolve before it.</summary>
        void Branch()
        {
            Vector3 end = GraphWarp.ToWorld(MatterLayout.EndArc, GraphStyle.MatterY, 0), outward = GraphWarp.NormalAt(MatterLayout.EndArc, GraphWarp.Current);
            Shader.SetGlobalVector(BranchId, new Vector4(end.x, end.z, outward.z, -outward.x));
            Shader.SetGlobalVector(FadeId, new Vector4(SpaceSight.Fade.x, SpaceSight.Fade.y, SpaceSight.Ends.x, SpaceSight.Ends.y));
        }

        /// <summary>The facets run outward by the clock that never stops.</summary>
        void Weave()
        {
            double now = FlowClock.Seconds, passed = now - runOutAt;
            runOutAt = now;
            if (passed < 0) runOut = now * RunsOut; // the clock was set anew: a capture begins, and must repeat
            else
            {
                float most = middleSeen ? Mathf.Min(1, FastestPx / Mathf.Max(RunsOut * middle.FacetPx, 1e-3f)) : 1;
                pace = Mathf.Lerp(pace, most, 1 - Mathf.Exp(-4 * (float)passed));
                runOut += Math.Min(passed, 1) * RunsOut * pace;
            }

            runOut %= FacetsRound;
            Vector4 cells = new Vector4(BladeForm.FacetLong, 0, LinePx, (float)runOut);
            if (sight != null) sight.Run = (float)(runOut % 1);
            shells.SetVector(CellsId, cells);
            rims.SetVector(CellsId, cells);
        }

        /// <summary>The light runs along time, from the Big Bang (or where the lens begins) to the end of the red tier, and starts again.</summary>
        void Run(WarpState warp)
        {
            double from = SpaceLaw.Now.PathAt(layout.BigBangArc), to = SpaceLaw.Now.PathAt(MatterLayout.EndArc), half = warp.FadeHalfLength + warp.FadeSoftness;
            from = from + (Math.Max(from, -half) - from) * warp.FadeAmount;
            to = to + (Math.Min(to, half) - to) * warp.FadeAmount;
            float at = (float)(FlowClock.Seconds / RunSeconds % 1), way = (float)(to - from);
            float strength = GraphReveal.On ? 0 : Mathf.SmoothStep(0, 1, at / RunComes) * Mathf.SmoothStep(0, 1, (1 - at) / RunGoes) * Mathf.Lerp(1, QuietRun, quiet);
            strength *= 1 - SpaceStop.Shown * 5 / 6; // the light that runs is time: it steps back with the line
            Vector4 run = new Vector4((float)(from + (to - from) * at), Mathf.Max(RunTail * way, 1e-3f), strength, Mathf.Max(RunHead * way, 1e-3f));
            shells.SetVector(RunId, run);
            rims.SetVector(RunId, run);
        }

        // ------------------------------------------------------------------ the scale of space

        /// <summary>Where round the middle of the screen a blade is looked for, one place after another (shares of its height).</summary>
        static readonly Vector2[] Middle =
        {
            Vector2.zero, new Vector2(0, -0.09f), new Vector2(-0.09f, 0), new Vector2(0.09f, 0), new Vector2(0, 0.09f), new Vector2(0.16f, 0.12f), new Vector2(-0.16f, 0.12f),
            new Vector2(0.16f, -0.12f), new Vector2(-0.16f, -0.12f)
        };

        /// <summary>From farther than this the eye has the whole clock before it, and the middle of the screen is no place to measure.</summary>
        const float WholeClock = 16;

        /// <summary>A facet smaller than this (px at 1080p) is not worth speaking of.</summary>
        const float SmallestFacetPx = 4;

        /// <summary>
        /// Publishes the scale of space of the blade one sees nearest the middle of the screen, or clears it: in a headset (no pixel to speak of),
        /// while the graph grows from the Big Bang, before the whole clock, and where no blade is seen.
        /// </summary>
        void Readout(CameraRig rig)
        {
            Camera cam = rig != null ? rig.Cam : null;
            if (cam == null || !Readable || !shellRenderer.enabled)
            {
                middleSeen = false;
                SpaceLod.Clear();
                return;
            }

            if (rig.Version != readCamera || SpaceLaw.Version != readLaw || cam.pixelWidth != readWidth || cam.pixelHeight != readHeight)
            {
                readCamera = rig.Version;
                readLaw = SpaceLaw.Version;
                readWidth = cam.pixelWidth;
                readHeight = cam.pixelHeight;
                middleSeen = false;
                foreach (Vector2 off in Middle)
                {
                    if (!Read(cam, cam.pixelRect.center + off * readHeight, out SpaceLod.Reading here) || !Shows(here) || here.FacetPx < SmallestFacetPx) continue;
                    middle = here;
                    middleSeen = true;
                    break;
                }
            }

            if (middleSeen && !(SpaceLaw.Now.OnTheClock > 0.5f && rig.Pose.Distance > WholeClock)) SpaceLod.Publish(middle);
            else SpaceLod.Clear();
        }

        /// <summary>True when the blades may be read out at all, in the middle of the screen or by the probe (G).</summary>
        public bool Readable => shells != null && shown > 0f && !Xr.XrSession.Active && !GraphReveal.On;

        /// <summary>True when the blade of a reading shows strongly enough to read out.</summary>
        public bool Shows(SpaceLod.Reading reading) => Readable && shown * reading.Fade >= ReadoutVisibility;

        /// <summary>
        /// The scale of space at a screen point (pixels, as <see cref="Camera.ScreenPointToRay(Vector3)"/> takes them): the blade one sees there, how
        /// long one of its facets is, and the metres a pixel covers of it. False where no blade is seen.
        /// </summary>
        public bool Read(Camera cam, Vector2 screen, out SpaceLod.Reading reading)
        {
            reading = default;
            if (sight == null || shells == null || !sight.Look(cam, screen, out SpaceSight.Hit hit)) return false;
            double size = all[hit.Shell].Size, radius = size + Math.Log10(0.5), then = SpaceLaw.Then(hit.U, size) - size;
            double facet = SpaceLod.FacetLog10(radius + then, hit.Swing);
            reading = new SpaceLod.Reading
            {
                U = hit.U,
                Rho = hit.Rho,
                YearsAgo = DeepTime.YearsAgo(hit.U),
                Log10Size = size + then,
                Log10Facet = facet,
                Log10MetresPerPixel = facet - Math.Log10(Math.Max(hit.FacetPx * SpaceSight.Px(cam), 1e-6)),
                ComovingLog10 = radius,
                Log10Then = then,
                CrestDecade = (int)Math.Round(size),
                FacetPx = hit.FacetPx,
                Fade = hit.There
            };
            return true;
        }

        // ------------------------------------------------------------------ smoke checks

        /// <summary>
        /// Where a view frames space (outside the tour, which aims every stop at its own anchor, and outside a headset) its scale is
        /// published, finite, with cells to see. Logs the reading, so a run's numbers can be compared with its frames.
        /// </summary>
        static IEnumerable<string> Check(ViewPreset view)
        {
            if (view == null || Array.IndexOf(CheckedViews, view.Id) < 0) yield break;
            GraphRoot root = GraphRoot.Instance;
            if (root == null || root.TourActive || Xr.XrSession.Active) yield break;

            // what the red tier asks of the processor, for the log: at rest, and while the camera moves
            const int rounds = 50;
            double Cost(bool moving)
            {
                Stopwatch sw = Stopwatch.StartNew();
                for (int i = 0; i < rounds; i++)
                {
                    if (moving && Current != null) Current.readCamera = -1;
                    foreach (GraphLayer layer in root.Layers)
                        if (layer is ExpansionGridLayer or MatterLayer or MatterBodiesLayer or ImpactorLayer) layer.Tick(root.Context, root.Rig);
                }

                return sw.Elapsed.TotalMilliseconds / rounds;
            }

            Debug.Log($"[Why] {SmokeCheck} {view.Id}: the red tier's C# takes {Cost(false):0.000} ms a frame, {Cost(true):0.000} ms while the camera moves");

            if (!SpaceLod.Published)
            {
                yield return $"no scale of space is read out in the {view.Id} view: a blade should be seen in the middle of the screen";
                yield break;
            }

            SpaceLod.Reading r = SpaceLod.Current;
            Debug.Log($"[Why] {SmokeCheck} {view.Id}: {SpaceLod.Describe(r, false)} at {DeepTime.FormatYearsAgo(r.YearsAgo, DeepTime.NowYear)}, " +
                      $"rho {r.Rho:0.00}, blade 10^{r.ComovingLog10:0.00} m, a facet {r.FacetPx:0} px");
            if (double.IsNaN(r.Log10MetresPerPixel) || double.IsInfinity(r.Log10MetresPerPixel)) yield return $"metres per pixel is not finite in the {view.Id} view ({r.Log10MetresPerPixel})";
            if (!(r.FacetPx >= SmallestFacetPx)) yield return $"no facet can be seen in the middle of the {view.Id} view ({r.FacetPx:0.0} px)";
        }

        /// <summary>The law is written twice (<see cref="SpaceLaw"/>, WhySpace.hlsl): the graphics card's answers over the view's times and
        /// all sizes are compared with the code's, once a view.</summary>
        IEnumerable<string> SameLaw(ViewPreset view)
        {
            if (Current == null || view == null || GraphWarp.Animating) yield break;
            const int n = 48;
            int pass = shells.FindPass("WhySpaceProbe");
            if (pass < 0)
            {
                yield return "the shader has no probe pass";
                yield break;
            }

            RenderTexture target = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear), before = RenderTexture.active;
            Texture2D read = new Texture2D(n, n, TextureFormat.RGBAFloat, false, true);
            Material probe = new Material(shells);
            probe.SetVector(ProbeId, new Vector4(layout.BigBangArc, MatterLayout.EndArc, -1, 28));
            Graphics.Blit(null, target, probe, pass);
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, n, n), 0, 0);
            RenderTexture.active = before;
            Color[] got = read.GetPixels();
            RenderTexture.ReleaseTemporary(target);
            Destroy(read);
            Destroy(probe);

            double worst = 0;
            string where = null;
            int compared = 0;
            foreach (Color c in got)
            {
                double swing = SpaceLaw.Now.Swing(c.r, c.g);
                if (swing > 12 || swing < -40) continue; // far off any screen
                double off = Math.Abs(swing - c.a) + Math.Abs(SpaceLaw.Now.Rho(c.r, c.g) - c.b) / (SpaceLaw.Now.Rho(c.r, c.g) + SpaceLaw.Now.Reach);
                compared++;
                if (off <= worst) continue;
                worst = off;
                where = $"u {c.r:0.0000}, size {c.g:0.00}: {c.b:0.0000} there, {SpaceLaw.Now.Rho(c.r, c.g):0.0000} here";
            }

            Debug.Log($"[Why] {LawCheck} {view.Id}: {compared} points compared, off by {worst:0.00000} e-folds at most ({where})");
            if (compared < n) yield return $"only {compared} points of the law could be compared";
            if (worst > 0.01) yield return $"the shaders' law of space is not the code's: off by {worst:0.0000} e-folds at {where}";
        }

        /// <summary>
        /// What is read out at a point of the screen is the blade that is drawn there: at points all over every view of space, and on its blades, they are drawn once
        /// more so that each pixel says which one it is and how much room its facets have, and that is compared with <see cref="SpaceSight"/>.
        /// </summary>
        IEnumerable<string> SameSight(ViewPreset view)
        {
            GraphRoot root = GraphRoot.Instance;
            if (Current == null || view == null || Array.IndexOf(CheckedViews, view.Id) < 0 || GraphWarp.Animating || root == null || root.TourActive || Xr.XrSession.Active || !shellRenderer.enabled) yield break;
            int pass = shells.FindPass("WhySpaceSeen");
            if (pass < 0)
            {
                yield return "the shader has no pass that says which blade is seen";
                yield break;
            }

            Camera cam = root.Rig.Cam;
            int wide = cam.pixelWidth, high = cam.pixelHeight;
            RenderTexture target = RenderTexture.GetTemporary(wide, high, 32, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear), before = RenderTexture.active;
            CommandBuffer draw = new CommandBuffer { name = "SpaceSeen" };
            draw.SetRenderTarget(target);
            draw.ClearRenderTarget(true, true, new Color(-99, 0, 0, 0));
            draw.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
            draw.DrawMesh(shellRenderer.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity, shells, 0, pass);
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            RenderTexture.active = target;
            Texture2D read = new Texture2D(wide, high, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);

            // where the blades are drawn, so that a view whose blades are thin on it is compared on them all the same
            List<Vector2> drawn = new List<Vector2>();
            for (int y = 40; y < high - 40; y += 40)
                for (int x = 40; x < wide - 40; x += 40)
                    if (read.GetPixel(x, y).r > -90) drawn.Add(new Vector2(x, y));
            const int across = 5, down = 4, on = 20;
            int seen = 0, other = 0;
            double worst = 0;
            string wrong = null, off = null;
            int points = across * down + Math.Min(on, drawn.Count);
            for (int i = 0; i < points; i++)
            {
                Vector2 at = i < across * down ? new Vector2(Mathf.Round(wide * (0.2f + 0.15f * (i % across))), Mathf.Round(high * (0.2f + 0.2f * (i / across))))
                    : drawn[(i - across * down) * drawn.Count / Math.Min(on, drawn.Count)];
                Color c = read.GetPixel((int)at.x, (int)at.y);
                bool there = c.r > -90, here = sight.Look(cam, at + new Vector2(0.5f, 0.5f), out SpaceSight.Hit hit);
                double size = here ? all[hit.Shell].Size : -99;
                if (there) seen++;
                if (there == here && (!there || Math.Abs(size - c.r) < 0.01))
                {
                    // on the edge between two facets of a blade the two may fall on either side as well: the nearest of what is drawn within two pixels counts
                    double apart = there && c.b > 0 ? double.MaxValue : 0;
                    for (int k = 0; k < 9 && apart > 0; k++)
                    {
                        Color d = read.GetPixel(Mathf.Clamp((int)at.x + 2 * (k % 3 - 1), 0, wide - 1), Mathf.Clamp((int)at.y + 2 * (k / 3 - 1), 0, high - 1));
                        if (Math.Abs(d.r - size) < 0.01) apart = Math.Min(apart, Math.Abs(Math.Log(Math.Max(hit.FacetPx, 1e-3f) / Math.Max(d.g, 1e-3f), 2)));
                    }

                    if (apart <= worst) continue;
                    worst = apart;
                    off = $"at {at.x:0},{at.y:0} on the blade of 10^{size:0.0} m a facet has {c.g:0} px and {hit.FacetPx:0} read, {hit.Angle:0.00} down, {hit.Swing:0.00} e-folds out";
                    continue;
                }

                // beside an edge the two may fall on either side
                bool beside = false;
                for (int k = 0; k < 9 && !beside; k++)
                {
                    int x = Mathf.Clamp((int)at.x + 3 * (k % 3 - 1), 0, wide - 1), y = Mathf.Clamp((int)at.y + 3 * (k / 3 - 1), 0, high - 1);
                    Color d = read.GetPixel(x, y);
                    beside = here ? Math.Abs(d.r - size) < 0.01 : d.r < -90;
                }

                if (beside) continue;
                other++;
                wrong ??= $"at {at.x:0},{at.y:0} the blade of 10^{c.r:0.0} m is drawn ({c.a:0.00} of it, row {c.b:0.00}) and 10^{size:0.0} m read ({hit.There:0.00}, {hit.Angle:0.00} down)";
            }

            Destroy(read);
            Debug.Log($"[Why] {SightCheck} {view.Id}: {seen} of {points} points show a blade, {other} read wrongly ({wrong}), facets off by 2^{worst:0.00} at most ({off})");
            if (drawn.Count < on) yield return $"the {view.Id} view shows too little of a blade: {drawn.Count} points of a grid of 40 px";
            if (other > 0) yield return $"in the {view.Id} view {other} of {points} points read another blade than is drawn: {wrong}";
            if (worst > 0.25) yield return $"in the {view.Id} view the room of a facet is read off by 2^{worst:0.00}: {off}";
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            SpaceLod.Clear();
        }
    }
}
