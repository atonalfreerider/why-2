using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Matter;
using Debug = UnityEngine.Debug;

namespace Why.Axis
{
    /// <summary>
    /// The time axis. A thin neutral base line runs just inside the content down the straight human branch to the
    /// present; round the clock, from the Big Bang (6 o'clock) to 3 o'clock, our own matter is the line (Matter/SpaceThread.cs)
    /// and no other runs beside it. Tick marks name "nice" moments at every scale (13.8 bn ... 1 CE ... 2000 ...
    /// 1 second ago) so the super-logarithmic clock and the near-linear branch stay legible; a glowing "Now"
    /// beacon rises through all three levels at the tip of the branch.
    ///
    /// Scaffolding only: no hue, low intensity, highlight id 0. Everything lives in data space, so the
    /// same geometry reads as a clock face in polar views and as a ruler in unrolled ones. The base line comes
    /// up along the branch, where life and matter have dissolved and it is the path's only floor.
    ///
    /// Level of detail is per tick and view dependent: a tick fades as a tick of equal or higher rank gets
    /// close on screen, which works for the polar clock and for any unrolled window alike. A tick's label
    /// hides with it and is pushed to the inner side of its tick whatever the camera angle.
    /// </summary>
    [GraphScenes(GraphScene.Why, GraphScene.Economy)]
    public sealed class TimeAxisLayer : GraphLayer
    {
        /// <summary>Height of the ring and ticks: just under the matter level, the floor of the graph.</summary>
        public const float AxisY = GraphStyle.MatterY - 0.005f;

        /// <summary>Radial position of the base ring (just inside the inner track).</summary>
        public const float RingRho = -0.015f;

        /// <summary>Radial position where ticks start; they grow inward from here.</summary>
        public const float TickRho = -0.02f;

        /// <summary>Top of the "Now" beacon: above the highest human lifelines.</summary>
        public const float BeaconTop = GraphStyle.HumansY + GraphStyle.SmvHeight + 0.15f;

        /// <summary>Anchor key of the beacon label ("now" itself is resolved by the core).</summary>
        public const string BeaconAnchor = "now:beacon";

        /// <summary>Anchor key of "You" at the end of the path: a name of the first picture only (FirstGlance).</summary>
        public const string YouAnchor = "now:you";

        // ring sampling: at most ArcStep in u and RingMaxLn in ln(yearsAgo + RingLogOffset), so the ring
        // stays round on the clock and smooth while any preset window unrolls (smallest log offset 400)
        const float ArcStep = 0.0025f;
        const double RingLogOffset = 300;
        const double RingMaxLn = 0.005;

        // base line opacity along the human branch
        const float RingAlphaBranch = 0.55f;

        // level of detail: a tick fades in as its nearest equal-or-higher-rank neighbor moves from
        // FadeStartPx to FadeFullPx away on screen (1080p reference pixels)
        const float FadeStartPx = 5;
        const float FadeFullPx = 16;
        const float LabelHideBelow = 0.08f;
        const float LabelShowAbove = 0.14f;
        const float LabelGapPx = 3, LeastGapPx = 4;

        /// <summary>
        /// A label's one fallback place, tried when its own is taken or a UI block keeps it out, is its own moved toward its
        /// tick until its line box meets the tick's end, and this much further (px at 1080p) where the box runs above or below
        /// the letters (a fifth of an em of room; none beside them). Without it the present view's 1950, a medium tick whose
        /// longer tick sets its label lower, fell under the readout chip and a single year, 1949, took its room.
        /// </summary>
        const float FallbackOverlapPx = 1;

        const float TickWidthWorld = 0.0006f;

        /// <summary>How long the mark of a great moment is; every other is shorter.</summary>
        const float LongestTick = 0.07f;
        const float BeaconIntensity = 2f;
        const float BeaconPulse = 0.2f;

        /// <summary>
        /// The beacon's upper part is a line of its own, from just over the people of the human footprint: that view stretches
        /// heights sixfold, and there the line would run on through the buttons at the top of the screen.
        /// </summary>
        const float BeaconSplit = GraphStyle.HumansY + 0.13f;

        /// <summary>
        /// The plate behind the beacon's "Now" (the present edge's plates, BandAnnotations): the label stands at the bright end
        /// of the human stream, whose lines and bloom otherwise swallow its first letter.
        /// </summary>
        static readonly Color BeaconPlate = new Color(0.02f, 0.027f, 0.047f, 0.92f);

        struct TickStyle
        {
            public float Length;     // radial length (data units)
            public float WidthPx;
            public float Alpha;
            public float Intensity;
            public Color Color;
            public float LabelSize;
            public Color LabelColor;
        }

        public override int Order => 1;

        LineMeshBuilder lines, low, high;
        MeshRenderer lowView, highView;
        DynamicLineMesh tickMesh;
        Material material, beacon;
        LabelSpec now;

        /// <summary>How much of the beacon there is: on the map, which looks down on the lands from above, none (it would lie over them as a loose stroke).</summary>
        float beaconAlpha = 1;

        TimeTick[] ticks;
        int[] tickSegment;       // tick -> segment in tickMesh
        int[] gridSegment;       // tick -> vertical grid segment, or -1
        LabelSpec[] labels;      // tick -> label, or null
        bool[] nudge;            // tick -> label shifted toward the present (the Big Bang tick, clear of the name)
        Vector3[] world;         // tick -> where its base stands, per warp
        Vector3[] screen;        // tick -> screen position of its base, per view

        int lastCam = -1, lastWarp = -1, lastLaw = -1, lastWidth, lastHeight;
        bool lastTour, lastHere;
        int lastBodies = -1;
        GlanceTier lastPointed;

        /// <summary>No date stands so near a place where a blade of space leaves the line, nor so near the edge of the screen (px at 1080p).</summary>
        const float FootClear = 40, EdgeClear = 8;

        readonly List<Vector2> feet = new List<Vector2>(16);

        /// <summary>The marks' own words; the first and the last mark of the deep past that can be read say "years ago" after theirs.</summary>
        string[] said;
        int first = -1, last = -1, settle = -1;
        bool verify;
        readonly HashSet<int> refused = new HashSet<int>(); // marks that found no room with the words, in this view
        float keyTop, lastKeyTop = -1;                      // the top of the key (px)
        readonly Dictionary<LabelSpec, int> mine = new Dictionary<LabelSpec, int>(512);
        readonly List<(LabelSpec spec, Rect letters, float em)> laid = new List<(LabelSpec, Rect, float)>(256);

        /// <summary>Frames the labels get to find their places before the words are given out.</summary>
        const int Settle = 8;

        /// <summary>How often the words wait for the marks to come on screen (a view opened at once draws its names later).</summary>
        const int Waits = 60;

        /// <summary>Frames between looks, while the view rests, whether the marks with the words still stand.</summary>
        const int Again = 60;

        int waited;

        /// <summary>
        /// A scene's dimming of the axis and its ticks (1 = none): the economy's land views set it each frame to the road's
        /// emphasis (0.35 while the land is open); the causality scene never sets it.
        /// </summary>
        public static float SceneAlpha = 1f;

        float appliedAlpha = 1f;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();

            lines = new LineMeshBuilder(2048);
            low = new LineMeshBuilder(32);
            high = new LineMeshBuilder(16);
            BuildRing();
            BuildBeacon(ctx);
            int labelCount = BuildTicks(ctx);

            Debug.Log($"[Why] TimeAxisLayer.Prepare {sw.Elapsed.TotalMilliseconds:0.0} ms " +
                      $"({ticks.Length} ticks, {labelCount} labels, {lines.VertexCount + tickMesh.SegmentCount * 4} vertices)");
        }

        // --- base line and beacon (static) --------------------------------------------------

        /// <summary>The base line of the human branch down to now: it comes up as the clock hands over to that.</summary>
        void BuildRing()
        {
            List<LinePoint> pts = new List<LinePoint>(4096);
            float u = GraphStyle.HandoffFadeStartArc;
            pts.Add(RingPoint(u));
            while (u > DeepTime.NowArc)
            {
                float step = ArcStep;
                double d = Math.Abs(LnAge(u) - LnAge(u - step));
                if (d > RingMaxLn) step = Mathf.Max(step * (float)(RingMaxLn / d), 1e-5f);
                u = Mathf.Max(u - step, DeepTime.NowArc);
                pts.Add(RingPoint(u));
            }

            lines.AddPolyline(pts, GraphIds.None);
        }

        static LinePoint RingPoint(float u)
        {
            float alpha = RingAlphaBranch * (1 - GraphStyle.HandoffFade(u));
            return new LinePoint(new Vector3(u, AxisY, RingRho), Tint(GraphStyle.Axis, alpha), 1.1f, 0.0008f);
        }

        static double LnAge(float u) => Math.Log(DeepTime.YearsAgo(Math.Max(u, 0)) + RingLogOffset);

        /// <summary>
        /// The present moment: a white line rising through matter, life and humans (brightening upward),
        /// with a slow pulse and a notch at each level's height.
        /// </summary>
        void BuildBeacon(GraphContext ctx)
        {
            float u = DeepTime.NowArc;
            float[] ys = { AxisY, GraphStyle.LifeY, GraphStyle.HumansY, BeaconSplit, GraphStyle.HumansY + GraphStyle.SmvHeight, BeaconTop };
            float[] alphas = { 0.45f, 0.65f, 0.8f, 0.9f, 1f, 1f };
            List<LinePoint> pts = new List<LinePoint>(ys.Length), top = new List<LinePoint>(ys.Length);
            for (int i = 0; i < ys.Length; i++)
            {
                LinePoint p = new LinePoint(new Vector3(u, ys[i], 0), Tint(Color.white, alphas[i]), 1.6f, 0.002f, BeaconIntensity);
                if (ys[i] <= BeaconSplit) pts.Add(p);
                if (ys[i] >= BeaconSplit) top.Add(p);
            }

            low.AddPolyline(pts, GraphIds.None, BeaconPulse);
            high.AddPolyline(top, GraphIds.None, BeaconPulse);

            Color32 notch = Tint(Color.white, 0.8f);
            foreach (float y in new[] { GraphStyle.MatterY, GraphStyle.LifeY, GraphStyle.HumansY })
            {
                low.AddSegment(new Vector3(u, y, -0.012f), new Vector3(u, y, 0.012f), notch, 1.5f, 0, GraphIds.None,
                    1.4f);
            }

            Anchor anchor = new Anchor
            {
                Key = BeaconAnchor,
                Label = "Now",
                Blurb = "This moment. Matter, life and humans all arrive here: everything on the clock is part " +
                        "of the chain of causes that leads to this instant.",
                Level = GraphLevel.None,
                YearsAgo = 0,
                EndYearsAgo = 0,
                Y = BeaconTop,
                Rho = 0,
                Tier = 1
            };
            Anchors.Register(anchor);

            ctx.Labels.Add(now = new LabelSpec
            {
                Text = "Now",
                Data = new Vector3(u, BeaconTop, 0),
                Priority = 100,
                SizePx = 15,
                Color = GraphStyle.Text,
                Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, 13),
                AnchorKey = BeaconAnchor,
                Plate = BeaconPlate
            });

            // in "Everything", where the beacon's "Now" is not said, the branch ends in the one who looks (FirstGlance); with a card
            // of its own, so that the pointer on "You" is not told about "Now"
            Anchors.Register(new Anchor
            {
                Key = YouAnchor, Label = "You", Blurb = "The one who is looking. The path on this clock runs from the Big Bang to this moment.",
                Level = GraphLevel.None, YearsAgo = 0, EndYearsAgo = 0, Y = GraphStyle.HumansY, Rho = 0, Tier = 1
            });
            ctx.Labels.Add(new LabelSpec
            {
                Text = "You",
                Data = new Vector3(u, GraphStyle.HumansY, 0),
                Priority = 100,
                SizePx = 16,
                Color = Color.white,
                Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, -20),
                Fallbacks = new[] { new Vector2(-30, 0), new Vector2(0, -38) }, // "The present" often has the place under the tip
                AnchorKey = YouAnchor,
                Plate = BeaconPlate,
                Glance = FirstGlance.Rank("You")
            });
        }

        // --- ticks (dynamic level of detail) ----------------------------------------------------------

        int BuildTicks(GraphContext ctx)
        {
            ticks = TimeTicks.Build(ctx.NowYear).ToArray();
            int n = ticks.Length;
            tickMesh = new DynamicLineMesh(n + 32);
            tickSegment = new int[n];
            gridSegment = new int[n];
            labels = new LabelSpec[n];
            said = new string[n];
            nudge = new bool[n];
            screen = new Vector3[n];

            int labelCount = 0;
            for (int i = 0; i < n; i++)
            {
                TimeTick t = ticks[i];
                TickStyle st = Style(t.Class);
                float end = TickRho - st.Length;
                Color32 c = Tint(st.Color, st.Alpha);
                tickSegment[i] = tickMesh.AddSegment(new Vector3(t.U, AxisY, TickRho), new Vector3(t.U, AxisY, end), c, c,
                    st.WidthPx, TickWidthWorld, GraphIds.None, st.Intensity);

                // faint vertical grid at major moments helps read time across the three levels
                bool interior = t.YearsAgo > 0 && t.YearsAgo < DeepTime.AgeU;
                gridSegment[i] = t.Class == TickClass.Major && interior
                    ? tickMesh.AddSegment(new Vector3(t.U, AxisY, RingRho), new Vector3(t.U, GraphStyle.HumansY, RingRho),
                        Tint(GraphStyle.Axis, 0.1f), Tint(GraphStyle.Axis, 0.025f), 1f, 0, GraphIds.None)
                    : -1;

                if (t.Text == null) continue;
                said[i] = t.Text;
                labels[i] = new LabelSpec
                {
                    Text = t.Text,
                    Data = new Vector3(t.U, AxisY, end),
                    Priority = t.LabelPriority,
                    SizePx = st.LabelSize,
                    Color = st.LabelColor,
                    Align = TextAlignmentOptions.Center,
                    Plate = Behind,
                    // hover tooltip and click-to-focus through the core's dynamic "time:" anchors
                    AnchorKey = "time:" + t.YearsAgo.ToString("R", CultureInfo.InvariantCulture),
                    Fallbacks = new Vector2[1], // set with the offset in PlaceLabel
                    NotAside = true,
                    Tier = GlanceTier.Line
                };
                nudge[i] = t.YearsAgo >= DeepTime.AgeU;
                ctx.Labels.Add(labels[i]);
                mine[labels[i]] = i;
                labelCount++;
            }

            return labelCount;
        }

        /// <summary>The dark ground of a year, and of a name that may lie on the crystals of our own line: neither these nor the strands of the causes run through its letters.</summary>
        public static readonly Color Behind = new Color(0.008f, 0.009f, 0.013f, 0.82f);

        static TickStyle Style(TickClass c)
        {
            switch (c)
            {
                case TickClass.Major:
                    return new TickStyle
                    {
                        Length = LongestTick, WidthPx = 1.4f, Alpha = 0.85f, Intensity = 1.2f, Color = GraphStyle.Axis,
                        LabelSize = 16f, LabelColor = GraphStyle.Text
                    };
                case TickClass.Medium:
                    return new TickStyle
                    {
                        Length = 0.045f, WidthPx = 1.1f, Alpha = 0.6f, Intensity = 1f, Color = GraphStyle.Axis,
                        LabelSize = 14f, LabelColor = GraphStyle.Text
                    };
                case TickClass.Minor:
                    return new TickStyle
                    {
                        Length = 0.03f, WidthPx = 1f, Alpha = 0.45f, Intensity = 1f, Color = GraphStyle.Axis,
                        LabelSize = 14f, LabelColor = GraphStyle.TextDim
                    };
                default:
                    return new TickStyle
                    {
                        Length = 0.02f, WidthPx = 1f, Alpha = 0.6f, Intensity = 1f, Color = GraphStyle.AxisDim,
                        LabelSize = 14f,
                        LabelColor = new Color(GraphStyle.TextDim.r, GraphStyle.TextDim.g, GraphStyle.TextDim.b, 0.75f)
                    };
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (lines == null || tickMesh == null) return;
            material = GraphMaterials.Line(Color.white, 1f, GraphMaterials.QueueOverlay - 10, true, 0f, 1f);
            beacon = GraphMaterials.Line(Color.white, 1f, GraphMaterials.QueueOverlay - 10, true, 0f, 1f);
            AddMesh("TimeAxis", lines.ToMesh("TimeAxis"), material);
            lowView = AddMesh("NowLow", low.ToMesh("NowLow"), beacon);
            highView = AddMesh("NowHigh", high.ToMesh("NowHigh"), beacon);
            AddMesh("TimeTicks", tickMesh.CreateMesh("TimeTicks"), material);
            lines = low = high = null;
        }

        void OnDestroy()
        {
            Destroy(material);
            Destroy(beacon);
        }

        // --- per view ---------------------------------------------------------------------------------

        /// <summary>Re-evaluates tick fades and label placement whenever the camera, warp or screen changes.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (ticks == null || rig == null || rig.Cam == null) return;
            float up = Mathf.MoveTowards(beaconAlpha, Frontier.FrontierRoot.Here ? 0 : 1, GraphTime.Delta * 2.5f);
            if (material != null && (SceneAlpha != appliedAlpha || up != beaconAlpha))
            {
                if (SceneAlpha != appliedAlpha) GraphMaterials.SetAlpha(material, SceneAlpha);
                appliedAlpha = SceneAlpha;
                beaconAlpha = up;
                GraphMaterials.SetAlpha(beacon, appliedAlpha * beaconAlpha);
            }

            if (lowView != null)
            {
                bool stands = beaconAlpha > 0, whole = stands && GraphWarp.Current.YScale <= 4;
                if (lowView.enabled != stands) lowView.enabled = stands;
                if (highView.enabled != whole) highView.enabled = whole;
            }

            bool below = GraphWarp.Target.Unroll < 0.5f;
            // (beside its post, on a wide screen: the axis across the streams ends just before it)
            Vector2 nowAt = new Vector2(below || ScreenLayout.IsPortrait ? 0 : 6, below ? -20 : 13);
            if (now.PixelOffset != nowAt)
            {
                now.Data = new Vector3(DeepTime.NowArc, below ? AxisY : BeaconTop, 0);
                now.PixelOffset = nowAt;
                ctx.Labels.MarkDirty();
            }

            // the layout of the frames before says which marks can be read
            if (settle >= 0 && settle-- == 0) Words(ctx, rig.Cam);

            int width = Screen.width, height = Screen.height;
            keyTop = Director.PanelPlacement.LegendTop * height / Mathf.Max(UiFactory.CanvasSize.y, 1);
            // (a tour that begins or ends changes what stands beside the Big Bang's date, though nothing moves)
            bool tour = GraphRoot.Instance != null && GraphRoot.Instance.TourActive;
            // (nor does it when the pointer on the line brings its dates: one of them has to carry "years ago" then)
            bool sameNames = tour == lastTour && FirstGlance.Pointed == lastPointed && FirstGlance.Here == lastHere && MatterBodiesLayer.Version == lastBodies;
            if (rig.Version == lastCam && GraphWarp.Version == lastWarp && SpaceLaw.Version == lastLaw && width == lastWidth && height == lastHeight &&
                Mathf.Abs(keyTop - lastKeyTop) < 1 && sameNames)
            {
                return;
            }

            // the ticks stand where the warp puts them: a camera that moves only projects them again
            if (world == null || GraphWarp.Version != lastWarp)
            {
                world ??= new Vector3[ticks.Length];
                for (int i = 0; i < ticks.Length; i++) world[i] = GraphWarp.ToWorld(ticks[i].U, AxisY, TickRho);
            }

            lastCam = rig.Version;
            lastWarp = GraphWarp.Version;
            lastLaw = SpaceLaw.Version;
            lastWidth = width;
            lastHeight = height;
            lastKeyTop = keyTop;
            lastTour = tour;
            lastPointed = FirstGlance.Pointed;
            lastHere = FirstGlance.Here;
            lastBodies = MatterBodiesLayer.Version;

            Camera cam = rig.Cam;
            float ui = LabelSystem.UiScale;
            ScreenMap map = new ScreenMap(cam);
            for (int i = 0; i < ticks.Length; i++) screen[i] = map.Point(world[i]);

            float margin = 200 * ui;
            if (ExpansionGridLayer.Current != null) ExpansionGridLayer.Current.Feet(cam, FootClear * ui, feet);
            for (int i = 0; i < ticks.Length; i++)
            {
                Vector3 s = screen[i];
                // off-screen ticks are re-evaluated by the view change that brings them back
                if (s.z <= 0 || s.x < -margin || s.y < -margin || s.x > width + margin || s.y > height + margin) continue;

                float fade = Smooth01((Spacing(i) / ui - FadeStartPx) / (FadeFullPx - FadeStartPx));
                tickMesh.SetFade(tickSegment[i], fade);
                if (gridSegment[i] >= 0) tickMesh.SetFade(gridSegment[i], fade);

                LabelSpec label = labels[i];
                if (label == null) continue;
                if (label.Hidden ? fade > LabelShowAbove : fade < LabelHideBelow) label.Hidden = !label.Hidden;
                if (label.Hidden) continue;
                Rect letters = PlaceLabel(i, label, cam);
                // no date stands among the words of the key, nor on an upright screen anywhere so low, for there the strip of time goes from edge to edge
                if (ScreenLayout.IsPortrait && letters.yMin < keyTop || Director.PanelPlacement.BesideLegend(letters) || letters.xMin < EdgeClear * ui || letters.xMax > width - EdgeClear * ui)
                {
                    label.Hidden = true;
                    continue;
                }

                if (!nudge[i] && AtFoot(i, label, ui))
                {
                    // the blades' feet run into the line without a mark (not the Big Bang's: there they all start, and as the camera
                    // came to rest its date was sometimes taken for standing at a foot and stayed away)
                    label.Hidden = true;
                    tickMesh.SetFade(tickSegment[i], 0);
                    if (gridSegment[i] >= 0) tickMesh.SetFade(gridSegment[i], 0);
                }
            }

            // the words are given once the view rests
            settle = Settle;
            verify = false;
            refused.Clear();
            waited = 0;

            tickMesh.Apply();
            ctx.Labels.MarkDirty();
        }

        /// <summary>True where a mark's words would stand beside the foot of a blade.</summary>
        bool AtFoot(int i, LabelSpec label, float ui)
        {
            if (feet.Count == 0) return false;
            Vector2 middle = (Vector2)screen[i] + label.PixelOffset * ui, half = new Vector2(0.5f * LabelWidth(label), 0.6f * label.SizePx) * ui;
            foreach (Vector2 foot in feet)
            {
                float x = Mathf.Max(0, Mathf.Abs(foot.x - middle.x) - half.x), y = Mathf.Max(0, Mathf.Abs(foot.y - middle.y) - half.y);
                if (x * x + y * y < FootClear * FootClear * ui * ui) return true;
            }

            return false;
        }

        /// <summary>
        /// Gives "years ago" to the oldest and the youngest mark of the deep past that the last layout wrote; a mark that finds no room
        /// with the words gets its own back, and the next one that has room takes them over.
        /// </summary>
        void Words(GraphContext ctx, Camera cam)
        {
            laid.Clear();
            ctx.Labels.Shown(laid);
            bool drawn = false;
            foreach (var l in laid) drawn |= mine.ContainsKey(l.spec);
            if (!drawn && waited++ < Waits)
            {
                settle = Settle;
                return;
            }

            if (verify)
            {
                bool hasFirst = false, hasLast = false, late = false;
                foreach (var l in laid)
                    if (mine.TryGetValue(l.spec, out int i))
                    {
                        hasFirst |= i == first;
                        hasLast |= i == last;
                        late |= Takes(i) && (first >= 0 && ticks[i].YearsAgo > ticks[first].YearsAgo ||
                                             last >= 0 && ticks[i].YearsAgo < ticks[last].YearsAgo);
                    }

                bool again = late;
                if (first >= 0 && !hasFirst)
                {
                    Bare(ctx, first, cam);
                    again |= refused.Add(first);
                    first = -1;
                }

                if (last >= 0 && !hasLast)
                {
                    Bare(ctx, last, cam);
                    again |= refused.Add(last);
                    last = -1;
                }

                // a mark that lost its words hands them on; while both stand, look again later: a name that comes late takes a place,
                // and an older or a younger mark that comes late (the Big Bang's date, upright) takes the words
                if (again)
                {
                    verify = false;
                    settle = Settle;
                    ctx.Labels.MarkDirty();
                }
                else if (first >= 0 || last >= 0) settle = Again;

                return;
            }

            int oldest = -1, youngest = -1;
            foreach (var l in laid)
            {
                if (!mine.TryGetValue(l.spec, out int i) || !Takes(i)) continue;
                if (oldest < 0 || ticks[i].YearsAgo > ticks[oldest].YearsAgo) oldest = i;
                if (youngest < 0 || ticks[i].YearsAgo < ticks[youngest].YearsAgo) youngest = i;
            }

            if (first >= 0 && first != oldest && first != youngest) Bare(ctx, first, cam);
            if (last >= 0 && last != oldest && last != youngest) Bare(ctx, last, cam);
            first = oldest;
            last = youngest;
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? first : last;
                if (i < 0 || k == 1 && last == first) continue;
                ctx.Labels.SetText(labels[i], said[i] + (InTwoRows(i) ? "\nyears ago" : " years ago"));
                PlaceLabel(i, labels[i], cam);
            }

            ctx.Labels.MarkDirty();
            verify = true;
            settle = Settle;
        }

        /// <summary>Whether mark i has the words "years ago" in a row of their own: on an upright screen, which has no room beside the line for both in one, and at the Big Bang on
        /// the clock, where our own line bends back close beside its date.</summary>
        bool InTwoRows(int i) => ScreenLayout.IsPortrait || nudge[i] && GraphWarp.Target.Unroll < 0.5f;

        /// <summary>Whether mark i may carry the words "years ago".</summary>
        bool Takes(int i) => ticks[i].YearsAgo >= 1e4 && !refused.Contains(i) && RoomForWords(i);

        /// <summary>A mark's date without the words, standing where the shorter text belongs: kept where the longer one was centred,
        /// it would hang away from its tick, onto a neighbour.</summary>
        void Bare(GraphContext ctx, int i, Camera cam)
        {
            ctx.Labels.SetText(labels[i], said[i]);
            PlaceLabel(i, labels[i], cam);
        }

        /// <summary>Whether a mark with the words after or under it would still be on the screen.</summary>
        bool RoomForWords(int i)
        {
            // in two rows a date as long as "years ago" grows no wider: it has room where it stands
            bool two = InTwoRows(i);
            if (two && said[i].Length >= 9) return true;
            float ui = LabelSystem.UiScale;
            int letters = two ? 9 : said[i].Length + 10;
            float wide = letters * 0.55f * labels[i].SizePx, side = labels[i].PixelOffset.x, x = screen[i].x;
            float left = side < -1 ? x - (wide + 10) * ui : x - 0.5f * wide * ui, right = side > 1 ? x + (wide + 10) * ui : x + 0.5f * wide * ui;
            return left >= EdgeClear * ui && (side < -1 || right <= Screen.width - EdgeClear * ui);
        }

        /// <summary>Screen distance to the nearest tick of equal or higher rank (pixels).</summary>
        float Spacing(int i)
        {
            float best = float.MaxValue;
            Vector3 s = screen[i];
            int older = ticks[i].Older, younger = ticks[i].Younger;
            if (older >= 0 && screen[older].z > 0) best = Mathf.Min(best, Distance2D(s, screen[older]));
            if (younger >= 0 && screen[younger].z > 0) best = Mathf.Min(best, Distance2D(s, screen[younger]));
            return best;
        }

        /// <summary>
        /// Centers the label just past the inner end of its tick, along the tick's on-screen direction, so
        /// it never covers the ring or the content outside it: beside the tick at 3 and 9 o'clock, under it
        /// at 12 o'clock and in unrolled views, above it at 6 o'clock, left of it along the human branch.
        /// Its fallback is the same place right against the tick (<see cref="FallbackOverlapPx"/>). Returns what its letters take of the screen (px).
        /// </summary>
        Rect PlaceLabel(int i, LabelSpec label, Camera cam)
        {
            // round the clock all dates stand in one row, as far in as the longest marks reach: a second row under a first would
            // look like dates of something else
            label.Data.z = TickRho - (GraphWarp.Target.Unroll < 0.5f ? LongestTick : Style(ticks[i].Class).Length);
            Vector3 d = label.Data;
            Vector3 end = cam.WorldToScreenPoint(GraphWarp.ToWorld(d));
            if (end.z <= 0) return default;

            Vector2 dir = Direction(screen[i], end, new Vector2(0, -1));
            float halfW = LabelWidth(label) * 0.5f;
            float halfH = label.SizePx * 0.575f * (label.Text.IndexOf('\n') < 0 ? 1 : 2);
            // under or over its tick a mark stays centred on it with "years ago" after its date: only the date's own width
            // may carry it aside along a slanting tick
            float aside = Mathf.Abs(dir.y) > Mathf.Abs(dir.x) && said[i] != null ? Mathf.Min(halfW, said[i].Length * 0.275f * label.SizePx) : halfW;
            Vector2 offset = dir * (aside * Mathf.Abs(dir.x) + halfH * Mathf.Abs(dir.y) + LabelGapPx);
            // off our own thread, which a near view shows broader than the marks are long, and off the line where that runs aslant: as far as the date's nearest corner asks
            Vector2 along = cam.WorldToScreenPoint(GraphWarp.ToWorld(d.x + 0.001f, d.y, TickRho)) - cam.WorldToScreenPoint(GraphWarp.ToWorld(d.x - 0.001f, d.y, TickRho));
            Vector2 normal = new Vector2(-along.y, along.x).normalized;
            if (Vector2.Dot(normal, dir) < 0) normal = -normal;
            Vector2 edge = cam.WorldToScreenPoint(GraphWarp.ToWorld(d.x, d.y, 0) - GraphWarp.NormalAt(d.x, GraphWarp.Current) * SpaceThread.HalfBreadth(d.x));
            float thread = Mathf.Max(0, Vector2.Dot(normal, edge - (Vector2)end)) / LabelSystem.UiScale;
            float needs = Mathf.Abs(normal.x) * halfW + Mathf.Abs(normal.y) * halfH + thread;
            offset += normal * Mathf.Max(0, needs + LabelGapPx - Vector2.Dot(normal, offset));
            if (ScreenLayout.IsPortrait)
            {
                // where a narrow screen would cut it, it comes in as far as our line leaves room
                float cut = EdgeClear + 1 + halfW - end.x / LabelSystem.UiScale - offset.x;
                if (cut > 0 && cut * Mathf.Abs(normal.x) <= Vector2.Dot(normal, offset) - needs - LeastGapPx) offset.x += cut;
            }

            // and off the small pictures of what our matter was that lie on it
            Vector2 half = new Vector2(halfW, halfH) * LabelSystem.UiScale;
            for (int k = 0; k < 8 && MatterBodiesLayer.LiesOn(new Rect((Vector2)end + offset * LabelSystem.UiScale - half, 2 * half)); k++) offset += 6 * normal;

            if (nudge[i])
            {
                bool unrolled = GraphWarp.Target.Unroll >= 0.5f;
                // step toward the present so the date keeps clear of the name "Big Bang"; on the clock that way leads onto our own line, and the date stands over its point
                Vector3 ahead = cam.WorldToScreenPoint(GraphWarp.ToWorld(d.x - 0.003f, d.y, d.z));
                // (by half the date's own width, not the words': a step that grew with them carried them off their point; and half a
                // row more for two rows, which reach that much further back up)
                float step = (said[i] != null ? said[i].Length * 0.275f * label.SizePx : halfW) + LabelGapPx + (label.Text.IndexOf('\n') < 0 ? 0 : 0.575f * label.SizePx);
                if (unrolled && ahead.z > 0) offset += Direction(end, ahead, Vector2.zero) * step;
                // our line is at its broadest there, and bends: on along its normal until the date is clear of it
                SeeBeginning(cam, unrolled ? 0.004f : 0.015f);
                for (int k = 0; k < 20 && OnBeginning(new Rect((Vector2)end + offset * LabelSystem.UiScale - half, 2 * half)); k++) offset += 6 * normal;
            }

            float ui = LabelSystem.UiScale;
            label.PixelOffset = offset;
            label.Fallbacks[0] = offset - dir * (LabelGapPx + FallbackOverlapPx * Mathf.Abs(dir.y));
            Rect letters = new Rect((Vector2)end + offset * ui - half, 2 * half);
            if (!nudge[i]) return letters;

            // the roots, small beside the clock, grow out of the Big Bang: its date keeps off their wood
            float Off(Vector2 at) => Laws.RootsLayer.ClearOfWood(cam, new Rect((Vector2)screen[i] + at * ui - half, 2 * half), 8 * ui) / ui;
            float off = Off(offset);
            if (off <= 0) return letters;
            label.PixelOffset = offset + new Vector2(off, 0);
            // a name on the arc beside it may want the same room: then the date stands a line higher up the wood
            Vector2 high = offset + new Vector2(0, 2 * halfH);
            label.Fallbacks[0] = high + new Vector2(Off(high), 0);
            letters.x += off * ui;
            return letters;
        }

        /// <summary>The first stretch of our own line on the screen, from the Big Bang on, on the clock its whole bend there: its middle, and half its breadth (px; less than nothing: behind the camera).</summary>
        readonly Vector3[] beginning = new Vector3[16];

        void SeeBeginning(Camera cam, float step)
        {
            for (int k = 0; k < beginning.Length; k++)
            {
                float u = 1 - k * step;
                Vector3 path = GraphWarp.ToWorld(u, AxisY, 0), on = cam.WorldToScreenPoint(path);
                Vector2 rim = cam.WorldToScreenPoint(path + GraphWarp.NormalAt(u, GraphWarp.Current) * SpaceThread.HalfBreadth(u));
                beginning[k] = new Vector3(on.x, on.y, on.z > 0 ? (rim - (Vector2)on).magnitude : -1);
            }
        }

        bool OnBeginning(Rect r)
        {
            foreach (Vector3 p in beginning)
            {
                Vector2 off = new Vector2(Mathf.Max(0, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), Mathf.Max(0, Mathf.Max(r.yMin - p.y, p.y - r.yMax)));
                if (p.z > 0 && off.sqrMagnitude < p.z * p.z) return true;
            }

            return false;
        }

        /// <summary>Label width in reference pixels (the label system's own estimate once it has seen the label).</summary>
        static float LabelWidth(LabelSpec label)
        {
            if (label.Width > 0) return label.Width;
            int lines = label.Text.IndexOf('\n');
            return (lines < 0 ? label.Text.Length : Mathf.Max(lines, label.Text.Length - lines - 1)) * 0.55f * label.SizePx;
        }

        static Vector2 Direction(Vector3 from, Vector3 to, Vector2 fallback)
        {
            Vector2 v = new Vector2(to.x - from.x, to.y - from.y);
            float length = v.magnitude;
            return length > 0.5f ? v / length : fallback;
        }

        static float Distance2D(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dy = a.y - b.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3 - 2 * x);
        }

        static Color32 Tint(Color c, float alpha) =>
            new Color32((byte)(Mathf.Clamp01(c.r) * 255f + 0.5f), (byte)(Mathf.Clamp01(c.g) * 255f + 0.5f),
                (byte)(Mathf.Clamp01(c.b) * 255f + 0.5f), (byte)(Mathf.Clamp01(alpha) * 255f + 0.5f));
    }
}
