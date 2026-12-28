using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Why.Director;
using Debug = UnityEngine.Debug;

namespace Why.Humans.Bands
{
    /// <summary>
    /// BLUE layer, civilization streams. Every civilization is a stream at <see cref="GraphStyle.HumansY"/> whose width is its
    /// share of power (Histomap, Sparks 1931, extended to the present), West inside to East outside, each in its own room with
    /// calm gaps between (<see cref="StreamLayout"/>). Streams slide out of their parents and dissolve into their neighbors;
    /// thin lineage links carry the other causes forward.
    ///
    /// Homo sapiens rises out of the life layer's inner track 300,000 years ago (the level jump) as one prehistoric stream that
    /// opens into the first civilizations. Our path follows the inner edge of the layer from that jump to the present moment.
    /// Wars scar the streams that fought them: marks for their years, and a bite out of the men's side for those who did not come back.
    ///
    /// Geometry comes from the shared <see cref="HumanWorld"/> model (built at Order 20), so the lives of the other human layers
    /// fit exactly inside these bands. In the views about the streams (<see cref="StreamViews.Named"/>) their names, the axis
    /// from WEST to EAST and the lineage links are drawn as well.
    /// </summary>
    public sealed class CivBandsLayer : GraphLayer
    {
        /// <summary>
        /// Highlight id of our path (the connector and the inner edge of the human layer). This layer uses the
        /// free range 990 000 .. 999 999 just below the civilization blocks, so highlighting a civilization
        /// never lights our path or its wars, and vice versa.
        /// </summary>
        public const int LineageId = 999_999;

        /// <summary>First highlight id of the war marks (one id per war, in demography.json order).</summary>
        public const int WarIdBase = 990_000;

        /// <summary>Anchor key of our path through the human layer.</summary>
        public const string LineageAnchor = "civ:_lineage";

        /// <summary>Graph context key of the drawn streams (a list of <see cref="StreamInfo"/>).</summary>
        public const string StreamsKey = "humans.streams";

        const float LinkAlpha = 0.08f, AxisAlpha = 0.8f;

        /// <summary>The wars show from this close (pixels per world unit at the camera's target, from .. full), or when the tour points at one.</summary>
        const float WarsFromPx = 330f, WarsFullPx = 520f, WarAlpha = 0.6f;
        const float FadeSpeed = 1.5f;

        static readonly int Body = Shader.PropertyToID("_Body"), Glow = Shader.PropertyToID("_Glow");

        /// <summary>Highlight id of war <paramref name="warIndex"/> (index into HumanWorld.Wars).</summary>
        public static int WarId(int warIndex) => WarIdBase + warIndex;

        public override int Order => 30;

        /// <summary>A mesh whose alpha follows the view.</summary>
        sealed class Part
        {
            public Material Material;
            public MeshRenderer Renderer;
            float alpha = -1, applied = -1;

            public void Move(float target, float step)
            {
                alpha = alpha < 0 ? target : Mathf.MoveTowards(alpha, target, step);
                if (alpha == applied || (Mathf.Abs(alpha - applied) < 0.004f && alpha != target)) return;
                applied = alpha;
                GraphMaterials.SetAlpha(Material, alpha);
                Renderer.enabled = alpha > 0.002f;
            }
        }

        BandGeometry geometry;
        LineMeshBuilder axis;
        Part streams, gaps, path, lifePath, links, wars, axisLine;
        StreamNames names;
        IdRange warIds;
        BandAnnotations.ViewLabels labels = new BandAnnotations.ViewLabels();
        string labelledFor;
        bool labelledTall;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            HumanWorld world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            if (world == null || world.Humanity == null)
            {
                Debug.LogWarning("[Why] CivBandsLayer: no shared HumanWorld; the civilization streams are skipped");
                return;
            }

            BandGeometry g = new BandGeometry(world);
            g.Build(ctx.Text(HumanWorld.DemographyPath));
            ctx.Share(StreamsKey, g.Streams);
            BandAnnotations.ReadNames(ctx.Text(HumanWorld.CivPath));
            labels = BandAnnotations.Register(ctx, world, g);
            names = new StreamNames(world, g.Streams, ctx.Labels);
            ctx.Share(StreamNames.SharedKey, names);
            warIds = new IdRange(WarIdBase, WarIdBase + Mathf.Max(world.Wars.Count - 1, 0));

            // the axis across the streams, at the present edge
            axis = new LineMeshBuilder(2);
            Vector3[] ends = BandAnnotations.AxisEnds(world);
            axis.AddSegment(ends[0], ends[1], new Color32(255, 255, 255, 255), 1.3f, 0, GraphIds.None);
            geometry = g;
            Debug.Log($"[Why] CivBandsLayer.Prepare {sw.ElapsedMilliseconds} ms ({g.Streams.Count} streams, " +
                      $"{g.Wars.Count} wars, {g.Fill.VertexCount} fill vertices, {g.Links.PolylineCount} links)");
        }

        public override void Upload(GraphContext ctx)
        {
            if (geometry == null) return;
            streams = Add("Streams", geometry.Fill.ToMesh("Streams"),
                new Material(Shader.Find("Why/Stream")) { renderQueue = GraphMaterials.QueueHumans });
            // space shows through where the men are missing
            Material space = new Material(Shader.Find("Why/Stream")) { renderQueue = GraphMaterials.QueueHumans + 1 };
            space.SetColor(Body, new Color(0.003f, 0.004f, 0.012f, 1f));
            space.SetVector(Glow, new Vector4(14f, 0f, 0f, 0f));
            gaps = Add("MissingMen", geometry.Gaps.ToMesh("MissingMen"), space);
            path = Add("OurPath", geometry.Path.ToMesh("OurPath"), Line(GraphStyle.Humans, 1f, 1f));

            // the lower half of the level jump still belongs to the life lineage it rises out of
            lifePath = Add("HumansJump", geometry.LifePath.ToMesh("HumansJump"), Line(GraphStyle.Life, 1f, 1f));
            Material link = Line(GraphStyle.Humans, 1.1f, 1.2f);
            link.SetFloat("_FlowFreq", 1.5f);
            link.SetFloat("_FlowSpeed", 0.25f);
            links = Add("LineageLinks", geometry.Links.ToMesh("LineageLinks"), link);
            wars = Add("Wars", geometry.WarMarks.ToMesh("Wars"), Line(GraphStyle.Humans, 1f, 0f));
            axisLine = Add("WestToEast", axis.ToMesh("WestToEast"), Line(GraphStyle.Axis, 1f, 0f));
            geometry = null;
            axis = null;
        }

        static Material Line(Color color, float intensity, float flow) =>
            GraphMaterials.Line(color, intensity, GraphMaterials.QueueHumans + 2, true, 0f, flow);

        Part Add(string meshName, Mesh mesh, Material material) =>
            new Part { Material = material, Renderer = AddMesh(meshName, mesh, material) };

        /// <summary>
        /// Shows the parts of the current view: the streams wherever the branch is seen, their names, axis and links in the
        /// views about them, and the wars from close by or when the tour points at one.
        /// </summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (streams == null || rig == null) return;
            ViewPreset preset = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
            string view = preset != null ? preset.Id : "";
            bool named = StreamViews.Named(view), tall = ScreenLayout.IsPortrait;
            if (view != labelledFor || tall != labelledTall)
            {
                labelledFor = view;
                labelledTall = tall;
                labels.PlaceWest(tall);
                Show(labels.Axis, named);
                Show(labels.Edge, named && !tall);
                Show(labels.TallEdge, named && tall);
                Show(labels.People, StreamViews.Peopled(view));
                Show(labels.Measure, StreamViews.Measured(view));
                // the first measure also says whom it leaves out, which the view of all civilizations has to say; on a tall screen
                // that view has no room for it between the time axis and the streams, so it stands over them
                labels.PlaceMeasure(tall && view == "civilizations");
                if (view == "civilizations" && labels.Measure.Count > 0) labels.Measure[0].Hidden = false;
                ctx.Labels?.MarkDirty();
            }

            float step = GraphTime.Delta * FadeSpeed, presence = StreamViews.Presence(view);
            streams.Move(presence, step);
            gaps.Move(presence, step);
            path.Move(presence, step);
            lifePath.Move(1f, step);
            links.Move(named ? LinkAlpha : 0f, step);
            axisLine.Move(named ? AxisAlpha : 0f, step);
            float close = presence * Mathf.InverseLerp(WarsFromPx, WarsFullPx, rig.PixelsPerUnit(rig.Pose.Target) / LabelSystem.UiScale);
            wars.Move(Highlighter.IsHighlighted(warIds) ? presence : WarAlpha * close, step);
            NameWars(ctx, close > 0.5f);
            NameMissing(ctx, rig, presence > 0.5f);
            names.Tick(rig, ctx.Labels, presence > 0.5f);
        }

        static void Show(List<LabelSpec> group, bool on)
        {
            foreach (LabelSpec label in group) label.Hidden = !on;
        }

        /// <summary>A bite of at least this many pixels (at 1080p) is told in words.</summary>
        const float MissingPx = 7f;

        void NameMissing(GraphContext ctx, CameraRig rig, bool seen)
        {
            bool changed = false;
            foreach ((LabelSpec label, Vector3 rim) in labels.Missing)
            {
                bool hidden = !seen;
                if (seen)
                {
                    Vector3 edge = GraphWarp.ToWorld(label.Data.x, label.Data.y, label.Data.z);
                    float px = (edge - GraphWarp.ToWorld(rim.x, rim.y, rim.z)).magnitude * rig.PixelsPerUnit(edge) / LabelSystem.UiScale;
                    // a little give, so that it does not come and go at the edge
                    hidden = px < (label.Hidden ? MissingPx : 0.85f * MissingPx);
                }

                changed |= hidden != label.Hidden;
                label.Hidden = hidden;
            }

            if (changed) ctx.Labels?.MarkDirty();
        }

        /// <summary>Names the wars from close by, and from anywhere those that are lit; not the one the tour's arrow names itself.</summary>
        void NameWars(GraphContext ctx, bool close)
        {
            bool changed = false;
            string told = DirectorMode.Current?.AttentionTarget?.Key;
            foreach (LabelSpec label in labels.Wars)
            {
                bool hidden = label.AnchorKey == told || !close && !Highlighter.IsHighlighted(label.Ids);
                changed |= hidden != label.Hidden;
                label.Hidden = hidden;
            }

            if (changed) ctx.Labels?.MarkDirty();
        }
    }
}
