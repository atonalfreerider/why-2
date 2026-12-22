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
    /// The grid of space: space opening inside space. Every power of ten is a shell round our own line, a dark solid surface open toward
    /// the viewer and lit along its rim; each leaves our line when that has shrunk to its size, and swings outward exponentially, so each
    /// new one opens inside the last (<see cref="SpaceLaw"/>). The shells of what we know by name are bright; those between them show
    /// where there is room. Into the shells cells are woven, square, that run outward as fast as they are far, grow and split into
    /// smaller ones (<see cref="SpaceLod"/>), and a light runs along time through all of them, again and again: nothing here is ever still.
    ///
    /// One mesh of shells and one of their rims serve every view: they only say which shell and how far along and round it a
    /// vertex is, and the shader places it by the law (Why/SpaceShell). What a point of the screen shows of them, <see cref="SpaceSight"/> knows;
    /// their names are <see cref="SpaceNames"/>, their answer to the pointer <see cref="SpacePointer"/>.
    /// </summary>
    public sealed class ExpansionGridLayer : GraphLayer
    {
        /// <summary>Anchor of the grid itself, for the tour.</summary>
        public const string AnchorKey = "matter:_expansion";

        /// <summary>Key of the shared <see cref="MatterScale"/> (<see cref="GraphContext.Share"/>).</summary>
        public const string ScaleKey = "matter.scale";

        /// <summary>The smoke checks: the scale of space is read out in the views of space, the shaders' law is the code's, and what is read out at a
        /// point of the screen is what is drawn there.</summary>
        public const string SmokeCheck = "scale-of-space", LawCheck = "space-law", SightCheck = "space-sight";

        static readonly string[] CheckedViews = { "cosmos", "stars", "earth" };

        /// <summary>The views that tell the story of space; in all others the shells are what stands behind another story.</summary>
        static readonly string[] OwnViews = { "overview", "cosmos", "stars", "earth" };

        /// <summary>The grid of the running scene (null before it is built).</summary>
        public static ExpansionGridLayer Current { get; private set; }

        const string ShaderName = "Why/SpaceBlade", DepthShaderName = "Why/SpaceDepth";

        /// <summary>Facets along a blade (they run outward, so one more waits at its root), and rows of them from its top down to its foot (ROWS of Why/SpaceBlade); a fin has one row.</summary>
        const int Along = 30, Rows = 3;

        /// <summary>E-folds after which a blade ends: on the clock, and in the three views of cosmic time.</summary>
        const float BladeOnClock = 2.3f, BladeInLens = 3.4f;

        static readonly int EndsId = Shader.PropertyToID("_Ends");

        /// <summary>E-folds a facet is long.</summary>
        const float FacetLong = 0.25f;

        const int Queue = GraphMaterials.QueueMatter - 300;

        /// <summary>How fast the grid follows a view's matter emphasis (per second), as the rest of the red layer does.</summary>
        const float EmphasisSpeed = 1.6f;

        /// <summary>Behind another story (no more emphasis on matter than the first) the shells are walls and rims only; the lines that run
        /// out on them come back toward the second. The light that runs along time keeps the share <see cref="QuietRun"/> of its strength there.</summary>
        const float QuietAt = 0.6f, FullAt = 1f, QuietRun = 0.45f;

        /// <summary>The shells step back as a lens comes this close to their end (arc), and are gone there.</summary>
        const float LeftBehindArc = 0.06f;

        /// <summary>Below this share of their light the shells at a point are too faint to read out.</summary>
        const float ReadoutVisibility = 0.1f;

        /// <summary>Cells that run out a second, and how fast one may go at most in the middle of the screen (px at 1080p a second): close by they slow
        /// down, so that one can look at them.</summary>
        const float RunsOut = 0.125f, FastestPx = 26;

        /// <summary>By so many cells the points in them repeat (Why/SpaceShell), so the count may start again.</summary>
        const int CellsRound = 64;

        /// <summary>Seconds in which the light runs along time once, the length of its tail (a share of its way) and how much of its time it takes to come and to go.</summary>
        const double RunSeconds = FlowClock.WrapSeconds / 400;
        const float RunTail = 0.13f, RunComes = 0.06f, RunGoes = 0.16f;

        const string Blurb =
            "Every power of ten of space is a shell round our own line, and each one opens inside a larger one, from all we can see down to one person. The swing " +
            "outward is our own zooming in. Space itself grows as well, about 1,100 times since the first light, but what gravity holds together does not.";

        public override int Order => 6;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;  // size, facets along, rows down
            public Vector4 P;    // a blade or a fin, highlight id, corner of its facet or side of an edge's line, the facet's number or end of the line's piece
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4)
        };

        static readonly int ProbeId = Shader.PropertyToID("_Probe"), BranchId = Shader.PropertyToID("_WhySpaceBranch"), FadeId = Shader.PropertyToID("_WhySpaceFade"), QuietId = Shader.PropertyToID("_Quiet"),
            CellsId = Shader.PropertyToID("_Cells"), RunId = Shader.PropertyToID("_Run"), HoverId = Shader.PropertyToID("_Hover");

        Vertex[] shellVertices, rimVertices;
        int[] shellIndices, rimIndices;
        Material shells, rims;
        MeshRenderer shellRenderer, rimRenderer, depthRenderer;
        MatterScale scale;
        MatterLayout layout;
        List<SpaceShell> all;
        SpaceSight sight;
        readonly SpaceNames names = new SpaceNames();
        readonly SpacePointer pointer = new SpacePointer();
        ViewWatch watch;
        float emphasis = -1, shown = -1, quiet = -1, pace = 1;
        double runOut, runOutAt;
        int branchLaw = -1;
        bool ours = true;

        /// <summary>A shot list's <c>space=0</c> leaves the shells out, to see what they cost; its <c>flow=SECONDS</c> has stopped the clock.</summary>
        static bool left, stopped;

        // the readout of the middle of the screen, looked at again only when the camera, the law or the screen changes
        int readCamera = -1, readLaw = -1, readWidth, readHeight;
        bool middleSeen;
        SpaceLod.Reading middle;

        // ------------------------------------------------------------------ the shells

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
            List<SpaceSight.Wall> seen = new List<SpaceSight.Wall>(all.Count);
            foreach (SpaceShell shell in all) seen.Add(new SpaceSight.Wall { Size = shell.Size, Bright = shell.Bright });
            sight = new SpaceSight(seen);
            Build();
            Anchors.Register(new Anchor
            {
                Key = AnchorKey, Label = "Scale of space", Blurb = Blurb, Level = GraphLevel.Matter,
                YearsAgo = layout.BigBangYa, EndYearsAgo = 0, Y = GraphStyle.MatterY, Rho = 0,
                Ids = SpaceShells.Ids, Tier = 2
            });
            ctx.Share(ScaleKey, scale);
            names.Prepare(ctx, all);
            Debug.Log($"[Why] ExpansionGridLayer.Prepare {sw.ElapsedMilliseconds} ms: {all.Count} shells, {shellVertices.Length} + {rimVertices.Length} vertices");
        }

        /// <summary>
        /// The facets: triangles between rows of corners, every other row half a facet farther along. Each has corners of its own, so that it is flat and its
        /// edges can be drawn. The lit edges are straight pieces from corner to corner.
        /// </summary>
        void Build()
        {
            List<Vertex> facets = new List<Vertex>(40_000), lines = new List<Vertex>(12_000);
            List<int> lineIndices = new List<int>(18_000);
            foreach (SpaceShell shell in all)
            {
                float size = (float)shell.Size, bright = shell.Bright ? 1 : 0;
                int rows = shell.Bright ? Rows : 1;
                float Half(int row) => (row & 1) != 0 ? 0.5f : 0;
                float Down(int row) => shell.Bright ? row : row * Rows;
                Vertex At(int k, int row, int corner, float number) => new Vertex { Pos = new Vector3(size, k + Half(row), row < 0 ? -1 : Down(row)), P = new Vector4(bright, shell.Id, corner, number) };
                for (int row = -1; row < rows; row++)
                {
                    bool odd = (row & 1) != 0;
                    for (int k = 0; k < Along; k++)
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

                foreach (int row in shell.Bright ? new[] { 0, Rows } : new[] { 0 })
                    for (int k = 0; k < Along; k++)
                    {
                        int first = lines.Count;
                        for (int end = 0; end < 2; end++)
                            for (int side = -1; side < 2; side += 2)
                                lines.Add(new Vertex { Pos = new Vector3(size, k + end + Half(row), Down(row)), P = new Vector4(bright, shell.Id, side, end) });
                        Quad(lineIndices, first, first + 1, first + 2, first + 3);
                    }

                // the edge at its tip, from its top down to its foot
                for (int row = 0; row < rows; row++)
                {
                    int first = lines.Count;
                    for (int end = 0; end < 2; end++)
                        for (int side = -1; side < 2; side += 2)
                            lines.Add(new Vertex { Pos = new Vector3(size, 999, Down(row + end)), P = new Vector4(bright, shell.Id, side, 2 + end) });
                    Quad(lineIndices, first, first + 1, first + 2, first + 3);
                }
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

            // the ground of all: the shells hide one another and are hidden by the lands, and everything else is laid over them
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
            m.SetVector(CellsId, new Vector4(FacetLong, FacetSplits, LinePx, 0));
            return m;
        }

        /// <summary>Half the width of a cell's line (px at 1080p).</summary>
        const float LinePx = 0.8f;

        /// <summary>Room (px at 1080p) at which a facet splits into four.</summary>
        const float FacetSplits = 60;

        public override void OnFocus(ViewPreset preset)
        {
            SpaceLaw.Head(preset);
            names.OnFocus(preset);
            ours = preset == null || Array.IndexOf(OwnViews, ViewNames.Like(preset)) >= 0;
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>
        /// The law follows the view; the shells follow its matter emphasis (life's views dim the red tier unless the director points
        /// at matter); the cells run out, the light runs along time, the names and the pointer's card keep to their shells, and the middle of the screen
        /// is read out.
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
            float ends = Mathf.Lerp(BladeInLens, BladeOnClock, SpaceLaw.Now.OnTheClock);
            shells.SetFloat(EndsId, ends);
            rims.SetFloat(EndsId, ends);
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
                quiet = sight.Quiet = calm;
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

            names.Tick(ctx, rig);
            Readout(rig);
            Weave();
            Run(warp);
            bool answers = Readable && drawn && calm <= 0 && root != null && !root.TourActive;
            Vector4 hover = pointer.Tick(rig, sight, all, names, answers);
            shells.SetVector(HoverId, hover);
            rims.SetVector(HoverId, hover);
        }

        /// <summary>Where the human branch leaves the red tier now, and which way it runs: the shells dissolve before it.</summary>
        void Branch()
        {
            Vector3 end = GraphWarp.ToWorld(MatterLayout.EndArc, GraphStyle.MatterY, 0), outward = GraphWarp.NormalAt(MatterLayout.EndArc, GraphWarp.Current);
            Shader.SetGlobalVector(BranchId, new Vector4(end.x, end.z, outward.z, -outward.x));
            Shader.SetGlobalVector(FadeId, new Vector4(SpaceSight.Fade.x, SpaceSight.Fade.y, SpaceSight.Ends.x, SpaceSight.Ends.y));
        }

        /// <summary>The cells run outward by the clock that never stops.</summary>
        void Weave()
        {
            double now = FlowClock.Seconds, passed = now - runOutAt;
            runOutAt = now;
            if (passed < 0) runOut = now * RunsOut; // the clock was set anew: a capture begins, and must repeat
            else
            {
                float most = middleSeen ? Mathf.Min(1, FastestPx / Mathf.Max(RunsOut * middle.CellPx, 1e-3f)) : 1;
                pace = Mathf.Lerp(pace, most, 1 - Mathf.Exp(-4 * (float)passed));
                runOut += Math.Min(passed, 1) * RunsOut * pace;
            }

            runOut %= CellsRound;
            Vector4 cells = new Vector4(FacetLong, FacetSplits, LinePx, (float)runOut);
            shells.SetVector(CellsId, cells);
            rims.SetVector(CellsId, cells);
        }

        /// <summary>The light runs along time, from the Big Bang (or where the lens begins) to the end of the red tier, and starts again.</summary>
        void Run(WarpState warp)
        {
            double from = SpaceLaw.Now.PathAt(layout.BigBangArc), to = SpaceLaw.Now.PathAt(MatterLayout.EndArc), half = warp.FadeHalfLength + warp.FadeSoftness;
            from = from + (Math.Max(from, -half) - from) * warp.FadeAmount;
            to = to + (Math.Min(to, half) - to) * warp.FadeAmount;
            float at = (float)(FlowClock.Seconds / RunSeconds % 1), tail = RunTail * (float)(to - from);
            float strength = GraphReveal.On ? 0 : Mathf.SmoothStep(0, 1, at / RunComes) * Mathf.SmoothStep(0, 1, (1 - at) / RunGoes) * Mathf.Lerp(1, QuietRun, quiet);
            Vector4 run = new Vector4((float)(from + (to - from) * at), Mathf.Max(tail, 1e-3f), strength, 0);
            shells.SetVector(RunId, run);
            rims.SetVector(RunId, run);
        }

        // ------------------------------------------------------------------ the scale of space

        /// <summary>Where round the middle of the screen cells are looked for, one place after another (shares of its height).</summary>
        static readonly Vector2[] Middle =
        {
            Vector2.zero, new Vector2(0, -0.09f), new Vector2(-0.09f, 0), new Vector2(0.09f, 0), new Vector2(0, 0.09f), new Vector2(0.16f, 0.12f), new Vector2(-0.16f, 0.12f),
            new Vector2(0.16f, -0.12f), new Vector2(-0.16f, -0.12f)
        };

        /// <summary>From farther than this the eye has the whole clock before it, and the middle of the screen is no place to measure.</summary>
        const float WholeClock = 16;

        /// <summary>
        /// Publishes the scale of space of the cells one sees nearest the middle of the screen (or of the shell there, if none are open round it), or clears
        /// it: in a headset (no pixel to speak of), while the graph grows from the Big Bang, before the whole clock, and where no shell is seen.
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
                    if (!Read(cam, cam.pixelRect.center + off * readHeight, out SpaceLod.Reading here) || !Shows(here)) continue;
                    bool open = here.FinestLevel >= 0;
                    if (!middleSeen || open) middle = here;
                    middleSeen = true;
                    if (open) break;
                }
            }

            if (middleSeen && !(SpaceLaw.Now.OnTheClock > 0.5f && rig.Pose.Distance > WholeClock)) SpaceLod.Publish(middle);
            else SpaceLod.Clear();
        }

        /// <summary>True when the grid may be read out at all, in the middle of the screen or by the probe (G).</summary>
        public bool Readable => shells != null && shown > 0f && !Xr.XrSession.Active && !GraphReveal.On;

        /// <summary>True when the shell of a reading shows strongly enough to read out.</summary>
        public bool Shows(SpaceLod.Reading reading) => Readable && shown * reading.Fade >= ReadoutVisibility;

        /// <summary>
        /// The scale of space at a screen point (pixels, as <see cref="Camera.ScreenPointToRay(Vector3)"/> takes them): the shell one sees there, how
        /// wide the smallest cells one can tell apart on it are, and the metres a pixel covers of it. False where no shell is seen.
        /// </summary>
        public bool Read(Camera cam, Vector2 screen, out SpaceLod.Reading reading)
        {
            reading = default;
            if (sight == null || shells == null || !sight.Look(cam, screen, out SpaceSight.Hit hit)) return false;
            double size = all[hit.Shell].Size, radius = size + Math.Log10(0.5), then = SpaceLaw.Then(hit.U, size) - size;
            int level = SpaceLod.FinestLevel(hit.CellPx);
            reading = new SpaceLod.Reading
            {
                U = hit.U,
                Rho = hit.Rho,
                YearsAgo = DeepTime.YearsAgo(hit.U),
                Log10Size = size + then,
                Log10MetresPerPixel = SpaceLod.CellLog10(radius + then, 0) - Math.Log10(Math.Max(hit.CellPx * SpaceSight.Px(cam), 1e-6)),
                ComovingLog10 = radius,
                Log10Then = then,
                FinestLevel = level,
                Log10WaveSpacing = level < 0 ? double.NaN : SpaceLod.CellLog10(radius + then, level),
                CrestDecade = (int)Math.Round(size),
                CrestRho = SpaceLaw.Now.Rho(hit.U, size),
                CellPx = hit.CellPx,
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
                yield return $"no scale of space is read out in the {view.Id} view: a shell should be seen in the middle of the screen";
                yield break;
            }

            SpaceLod.Reading r = SpaceLod.Current;
            Debug.Log($"[Why] {SmokeCheck} {view.Id}: {SpaceLod.Describe(r, false)} at {DeepTime.FormatYearsAgo(r.YearsAgo, DeepTime.NowYear)}, " +
                      $"rho {r.Rho:0.00}, shell 10^{r.ComovingLog10:0.00} m, cells split {r.FinestLevel} times");
            if (double.IsNaN(r.Log10MetresPerPixel) || double.IsInfinity(r.Log10MetresPerPixel)) yield return $"metres per pixel is not finite in the {view.Id} view ({r.Log10MetresPerPixel})";
            if (r.FinestLevel < 0) yield return $"no cell is open in the middle of the {view.Id} view";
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
        /// What is read out at a point of the screen is the shell that is drawn there: at nine points of every view of space the shells are drawn once
        /// more so that each pixel says which one it is and how much room its cells have, and that is compared with <see cref="SpaceSight"/>.
        /// </summary>
        IEnumerable<string> SameSight(ViewPreset view)
        {
            GraphRoot root = GraphRoot.Instance;
            if (Current == null || view == null || Array.IndexOf(CheckedViews, view.Id) < 0 || GraphWarp.Animating || root == null || root.TourActive || Xr.XrSession.Active || !shellRenderer.enabled) yield break;
            int pass = shells.FindPass("WhySpaceSeen");
            if (pass < 0)
            {
                yield return "the shader has no pass that says which shell is seen";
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

            int seen = 0, other = 0;
            double worst = 0;
            string wrong = null, off = null;
            for (int i = 0; i < 9; i++)
            {
                Vector2 at = new Vector2(Mathf.Round(wide * (0.2f + 0.3f * (i % 3))), Mathf.Round(high * (0.25f + 0.25f * (i / 3))));
                Color c = read.GetPixel((int)at.x, (int)at.y);
                bool there = c.r > -90, here = sight.Look(cam, at + new Vector2(0.5f, 0.5f), out SpaceSight.Hit hit);
                double size = here ? all[hit.Shell].Size : -99;
                if (there) seen++;
                if (there == here && (!there || Math.Abs(size - c.r) < 0.01))
                {
                    double apart = there ? Math.Abs(Math.Log(Math.Max(hit.CellPx, 1e-3f) / Math.Max(c.g, 1e-3f), 2)) : 0;
                    if (apart <= worst) continue;
                    worst = apart;
                    off = $"at {at.x:0},{at.y:0} on the shell of 10^{size:0.0} m a cell has {c.g:0} px and {hit.CellPx:0} read, {hit.Angle:0.00} down, {hit.Swing:0.00} e-folds out";
                    continue;
                }

                // beside a rim, and where the dark begins, the two may fall on either side
                bool beside = (there ? c.b : hit.Angle) > SpaceSight.DarkFrom + 0.8f * (SpaceSight.DarkTo - SpaceSight.DarkFrom) - 0.03f;
                for (int k = 0; k < 9 && !beside; k++)
                {
                    int x = Mathf.Clamp((int)at.x + 3 * (k % 3 - 1), 0, wide - 1), y = Mathf.Clamp((int)at.y + 3 * (k / 3 - 1), 0, high - 1);
                    Color d = read.GetPixel(x, y);
                    beside = here ? Math.Abs(d.r - size) < 0.01 : d.r < -90;
                }

                if (beside) continue;
                other++;
                wrong ??= $"at {at.x:0},{at.y:0} the shell of 10^{c.r:0.0} m is drawn ({c.a:0.00} of it, {c.b:0.00} down) and 10^{size:0.0} m read ({hit.There:0.00}, {hit.Angle:0.00})";
            }

            Destroy(read);
            Debug.Log($"[Why] {SightCheck} {view.Id}: {seen} of 9 points show a shell, {other} read wrongly, cells off by 2^{worst:0.00} at most ({off})");
            if (other > 0) yield return $"in the {view.Id} view {other} of 9 points read another shell than is drawn: {wrong}";
            if (worst > 0.6) yield return $"in the {view.Id} view the room of a cell is read off by 2^{worst:0.00}: {off}";
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            SpaceLod.Clear();
        }
    }
}
