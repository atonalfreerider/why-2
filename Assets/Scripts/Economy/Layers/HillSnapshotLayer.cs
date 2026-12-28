using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Economy.Land;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The snapshot (<see cref="HillLandscape"/>): the crest year's economy blown up in front of the wake as the wave's
    /// leading edge. It is an instantaneous cross-section given depth, not a span of time.
    /// <list type="bullet">
    /// <item>Front to back is the dependency hierarchy: raw materials at the back, tech at the front summit.</item>
    /// <item>Left to right runs from consumer-facing to business- and state-facing industries, with the engine of the
    /// moment down the center (AI development in 2025-26).</item>
    /// </list>
    /// This layer draws the terrain (contours and ribs), the tiers' strips, every industry's footprint, the engine's
    /// column and how its supply chain feeds it, the axes, and the wave's front face breaking into the future. The
    /// hills, people, markets, firms, rivers and the government beneath stand on the same surface, drawn by their own
    /// layers.
    /// <para>The block stands ahead of the crest (<see cref="HillLandscape.SnapGap"/> units past it), on its own ground
    /// (<see cref="HillLandscape.SnapGround"/>), so it is drawn, and built, only in the views that look at it
    /// (<see cref="ShownIn"/>): in the others it would stand between the camera and the wave.</para>
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillSnapshotLayer : GraphLayer
    {
        public override int Order => 60;
        /// <summary>The views that show the snapshot (the others leave it unbuilt and hidden): none since the ground is solid (<see cref="Why.Economy.Draw.HillGround"/>),
        /// whose cut at the year shown is the same cross-section.</summary>
        static readonly string[] ShownIn = Array.Empty<string>();
        enum Part { Contours, Ribs, Strips, Footprints, Engine, Face, Count }
        static readonly Color Steel = new Color(.46f, .58f, .72f), Ice = new Color(.62f, .84f, 1), White = new Color(1, .97f, .92f),
            EngineGlow = new Color(.80f, .95f, 1f);
        static readonly string[] TierNames = { "", "RAW MATERIALS · what everything else stands on", "MANUFACTURING · INFRASTRUCTURE",
            "SERVICES", "TECH · the leading edge" };
        readonly List<(Renderer renderer, Part part)> renderers = new List<(Renderer, Part)>();
        readonly List<(TextMeshPro text, int lod)> labels = new List<(TextMeshPro, int)>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        LandSnapshot snapshot; HillLandscape land; GameObject content; LandFrame frame;
        Material engineMaterial; float clock;

        public override void Prepare(GraphContext ctx) { }
        public override void Upload(GraphContext ctx) { frame = EconomyStage.Land(); frame.Place(transform); }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            string view = LandView.PresetId; bool hidden = Array.IndexOf(ShownIn, view) < 0;
            if (hidden) { if (content != null) content.SetActive(false); return; }
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current) Build();
            if (content == null) return;
            content.SetActive(true);
            float d = Vector3.Distance(rig.Cam.transform.position, frame.World(land.SnapCenter));
            int lod = d < 120 ? 2 : d < 320 ? 1 : 0;
            foreach (var e in renderers) if (e.renderer) GraphMaterials.SetAlpha(e.renderer.sharedMaterial, Emphasis(e.part, view, lod));
            foreach (var l in labels)
            {
                bool show = lod >= l.lod && view != "society" && view != "betrayal";
                l.text.gameObject.SetActive(show); if (show) l.text.transform.rotation = rig.Cam.transform.rotation;
            }
            clock += Time.deltaTime;
            if (engineMaterial) engineMaterial.SetColor("_Color", Color.white * (1 + .18f * Mathf.Sin(clock * 1.7f)));
        }

        float Emphasis(Part part, string view, int lod)
        {
            if (view == "society" || view == "betrayal") return part == Part.Contours ? .15f : .04f;
            if (view == "foundation" || view == "government") return part == Part.Contours ? .2f : .08f;
            switch (part)
            {
                case Part.Contours: return .55f;
                case Part.Ribs: return .4f;
                case Part.Strips: return view == "landscape" || view == "overview" || view == "engine" ? .9f : .45f;
                case Part.Footprints: return view == "landscape" || view == "engine" ? .8f : lod >= 1 ? .45f : .25f;
                case Part.Engine: return view == "engine" ? 1 : .75f;
                case Part.Face: return .8f;
            }
            return 1;
        }

        void Build()
        {
            Clear(); snapshot = LandService.Current; land = HillLandscapeLayer.Current;
            if (land == null) return;
            content = new GameObject("Economy snapshot"); content.transform.SetParent(transform, false);
            Terrain(); Strips(); Footprints(); Engine(); Face();
            Debug.Log("[Why] Snapshot " + land.Year + ": " + (land.SnapX1 - land.SnapX0).ToString("F0", LandFacts.Ci) + " x " +
                (land.SnapZ1 - land.SnapZ0).ToString("F0", LandFacts.Ci) + " units, summit " + land.SnapTop.ToString("F0", LandFacts.Ci) +
                "; engine " + land.EngineName + " (" + land.EngineNote + ").");
        }

        /// <summary>Contour lines of the terrain every few units of height, and ribs across it every few units of depth.</summary>
        void Terrain()
        {
            var contours = new LineMeshBuilder(60_000); var ribs = new LineMeshBuilder();
            float x0 = land.SnapX0 - 30, x1 = land.SnapX1 + 30, z0 = land.SnapZ0 - 10, z1 = land.SnapZ1 + 50, step = 2.5f, level = 6f;
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1;
            var h = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) h[i, k] = land.SnapGround(x0 + i * step, z0 + k * step);
            for (int i = 0; i < nx - 1; i++) for (int k = 0; k < nz - 1; k++)
            {
                float xa = x0 + i * step, za = z0 + k * step;
                var cell = new[] { new Vector3(xa, h[i, k], za), new Vector3(xa + step, h[i + 1, k], za), new Vector3(xa + step, h[i + 1, k + 1], za + step), new Vector3(xa, h[i, k + 1], za + step) };
                float min = cell[0].y, max = min; foreach (var v in cell) { min = Mathf.Min(min, v.y); max = Mathf.Max(max, v.y); }
                for (float y = Mathf.Ceil(Mathf.Max(min, .5f) / level) * level; y <= max; y += level)
                {
                    Vector3 first = default; int crossings = 0;
                    for (int e = 0; e < 4; e++)
                    {
                        Vector3 a = cell[e], b = cell[(e + 1) % 4];
                        if ((a.y < y) == (b.y < y)) continue;
                        Vector3 p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                        if (crossings++ % 2 == 0) first = p;
                        else contours.AddSegment(first, p, WithAlpha(Color.Lerp(Steel, Ice, y / Mathf.Max(1, land.SnapTop)), .55f), .8f, 0, 0, 1 + y / Mathf.Max(1, land.SnapTop));
                    }
                }
            }
            // Ribs across the swell, sparser than the contours, so the surface reads as one rising form.
            for (float z = land.SnapZ0; z <= land.SnapZ1; z += 14)
            {
                var pts = new List<Vector3>();
                for (float x = x0; x <= x1; x += 2) pts.Add(new Vector3(x, land.SnapGround(x, z) + .05f, z));
                ribs.AddPolyline(pts, WithAlpha(Steel, .28f), .8f, 0, 0, 1.1f);
            }
            Lines(contours, Part.Contours, false); Lines(ribs, Part.Ribs, false);
        }

        /// <summary>Each tier's strip: its step's edge across the snapshot and its name on the consumer-facing side.</summary>
        void Strips()
        {
            var b = new LineMeshBuilder(); Color[] tier = { EconomyStyle.Government, EconomyStyle.Matter, EconomyStyle.CapitalDim, Color.Lerp(EconomyStyle.CapitalDim, EconomyStyle.Capital, .5f), EconomyStyle.Capital };
            for (int k = 1; k <= 4; k++)
            {
                foreach (float z in new[] { land.SnapT0[k], land.SnapT1[k] })
                {
                    var pts = new List<Vector3>();
                    for (float x = land.SnapX0 - 6; x <= land.SnapX1 + 6; x += 2) pts.Add(new Vector3(x, land.SnapGround(x, z) + .1f, z));
                    b.AddPolyline(pts, WithAlpha(Color.Lerp(tier[k], White, .3f), .6f), 1.2f, 0, 0, 1.5f);
                }
                float mid = .5f * (land.SnapT0[k] + land.SnapT1[k]), side = land.SnapX0 - 10;
                Label("<b>" + TierNames[k] + "</b>", new Vector3(side, land.SnapGround(land.SnapX0 + 4, mid) + 4, mid), .9f, Color.Lerp(tier[k], White, .55f), 0);
            }
            // The axes, named once.
            float zl = land.SnapZ0 - 4;
            Label("← CONSUMER-FACING · households buy it", new Vector3(land.SnapX0 + 30, land.SnapGround(land.SnapX0 + 30, zl) + 6, zl), .7f, new Color(1, .70f, .78f), 0);
            Label("BUSINESS- & STATE-FACING →", new Vector3(land.SnapX1 - 30, land.SnapGround(land.SnapX1 - 30, zl) + 6, zl), .7f, new Color(.70f, .85f, 1), 0);
            Label("BACK: what everything depends on  ·  FRONT: the leading edge →", new Vector3(land.SnapX1 + 14, land.SnapTop * .25f, .5f * (land.SnapZ0 + land.SnapZ1)), .7f, Ice, 1);
            Lines(b, Part.Strips, false);
        }

        /// <summary>Every industry's footprint (its share of value added), outlined on the plateau.</summary>
        void Footprints()
        {
            var b = new LineMeshBuilder(); var data = LandService.Model.Data;
            for (int i = 0; i < land.Hills.Length; i++)
            {
                if (land.Hills[i].Tier == 0) continue;
                Vector4 f = land.SnapFootprint(i); float x0 = f.x - f.y, x1 = f.x + f.y, z0 = f.z - f.w, z1 = f.z + f.w;
                var pts = new List<Vector3>();
                void Edge(float ax, float az, float bx, float bz) { for (int s = 0; s <= 12; s++) { float t = s / 12f; float x = Mathf.Lerp(ax, bx, t), z = Mathf.Lerp(az, bz, t); pts.Add(new Vector3(x, land.SnapGround(x, z) + .15f, z)); } }
                Edge(x0, z0, x1, z0); Edge(x1, z0, x1, z1); Edge(x1, z1, x0, z1); Edge(x0, z1, x0, z0);
                Color c = land.EngineCore[i] ? EngineGlow : Color.Lerp(Steel, Ice, land.EngineAffinity[i]);
                b.AddPolyline(pts, WithAlpha(c, .55f + .35f * land.EngineAffinity[i]), 1.1f, 0, 0, 1.2f + 1.6f * land.EngineAffinity[i]);
                float share = (float)(snapshot.Land.Sectors[i].ValueAdded / Math.Max(1e-9, snapshot.Land.Gdp));
                Label(data.Industries[i].Name + "\n" + LandFacts.Percent(share, 1) + " of GDP · households buy " + LandFacts.Percent(land.ConsumerShare[i]),
                    new Vector3(f.x, land.SnapGround(f.x, z0) + 1.5f, z0 + 1), .32f, new Color(.80f, .86f, .94f), 2);
            }
            Lines(b, Part.Footprints, false);
        }

        /// <summary>The engine: a bright column down the center of the snapshot, a beam over its core, and its supply chain
        /// feeding it from every tier (as close as the measured purchases and the build-out make them).</summary>
        void Engine()
        {
            var b = new LineMeshBuilder(); Vector3 summit = Vector3.zero; int core = 0;
            for (int i = 0; i < land.Hills.Length; i++) if (land.EngineCore[i]) { summit += land.SnapSummit(i); core++; }
            if (core == 0) return;
            summit /= core; summit.y = Mathf.Max(summit.y, land.SnapTop - 4);
            var spine = new List<LinePoint>();
            for (float z = land.SnapZ0 - 6; z <= summit.z; z += 1.5f)
                spine.Add(new LinePoint(new Vector3(summit.x, land.SnapGround(summit.x, z) + .4f, z), WithAlpha(EngineGlow, .9f), 2.6f, 0, 3.4f));
            b.AddFlowPath(spine, 0, .35f);
            Vector3 beamTop = summit + Vector3.up * 34;
            b.AddSegment(summit, beamTop, WithAlpha(EngineGlow, .85f), 3, 0, 0, 5);
            for (int r = 0; r < 4; r++) Circle(b, beamTop - Vector3.up * r * 1.2f, 4 + r * 2.2f, WithAlpha(EngineGlow, .8f - r * .15f), 2 - r * .3f, 5 - r);
            for (int i = 0; i < land.Hills.Length; i++)
            {
                if (land.Hills[i].Tier == 0 || land.EngineAffinity[i] < .25f) continue;
                Vector3 from = land.SnapSummit(i) + Vector3.up * 1.5f; var pts = new LinePoint[25];
                for (int s = 0; s < pts.Length; s++)
                {
                    float t = s / 24f; Vector3 p = Vector3.Lerp(from, summit, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 8;
                    pts[s] = new LinePoint(p, WithAlpha(EngineGlow, .25f + .5f * land.EngineAffinity[i]), .8f + 2.4f * land.EngineAffinity[i], 0, 1.5f + 2.5f * land.EngineAffinity[i]);
                }
                b.AddFlowPath(pts, 0, .4f, i * .3f);
            }
            Label("<b>THE ENGINE · " + land.EngineName + "</b>\n" + land.EngineNote, beamTop + Vector3.up * 5, 1.1f, EngineGlow, 0);
            engineMaterial = Lines(b, Part.Engine, true).sharedMaterial;
        }

        /// <summary>The wave's front face: the cut through the tiers' steps at the leading edge, breaking into the future.</summary>
        void Face()
        {
            var fill = new SurfaceMeshBuilder(); var b = new LineMeshBuilder(); float z = land.SnapZ1 + 3;
            var low = new List<Vector3>(); var high = new List<Vector3>(); var edge = new List<LinePoint>();
            for (float x = land.SnapX0 - 10; x <= land.SnapX1 + 10; x += 1.5f)
            {
                float g = land.SnapGround(x, land.SnapZ1);
                low.Add(new Vector3(x, 0, z)); high.Add(new Vector3(x, g, z));
                edge.Add(new LinePoint(new Vector3(x, g + .1f, land.SnapZ1), WithAlpha(White, .95f), 2.6f, 0, 3.4f));
            }
            fill.AddBand(low, high, new[] { (Color32)WithAlpha(EconomyStyle.Capital, .08f) }, 0, 1.4f);
            b.AddPolyline(edge, 0);
            for (float x = land.SnapX0; x <= land.SnapX1; x += 5)
            {
                float g = land.SnapGround(x, land.SnapZ1); if (g < 2) continue; var arc = new List<LinePoint>();
                for (int s = 0; s <= 16; s++)
                {
                    float t = s / 16f;
                    Vector3 p = new Vector3(x, g + 3 * Mathf.Sin(t * Mathf.PI * .6f) - g * .8f * t * t, land.SnapZ1 + 26 * t);
                    arc.Add(new LinePoint(p, WithAlpha(Color.Lerp(White, EconomyStyle.Capital, .3f), .6f * (1 - t)), 1.4f, 0, 2.2f));
                }
                b.AddFlowPath(arc, 0, .5f, x * .1f);
            }
            Label("<b>" + land.Year + "</b> · the economy at this moment, blown up so its depth can be read: not a span of time",
                new Vector3(HillLandscape.SnapXc, land.SnapTop + 12, land.SnapZ1 + 6), .8f, White, 0);
            Surface(fill, Part.Face);
            var r = Lines(b, Part.Face, true); r.sharedMaterial.SetFloat("_FlowSpeed", .6f);
        }

        static void Circle(LineMeshBuilder b, Vector3 c, float r, Color color, float width, float intensity)
        {
            var pts = new Vector3[49];
            for (int s = 0; s < pts.Length; s++) { float a = s * Mathf.PI * 2 / 48; pts[s] = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            b.AddPolyline(pts, color, width, 0, 0, intensity);
        }

        MeshRenderer Lines(LineMeshBuilder b, Part part, bool flow)
        {
            Mesh mesh = b.ToMesh("Snapshot " + part); owned.Add(mesh);
            Material m = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3200, true, 0, flow ? 1 : 0)); owned.Add(m);
            var r = AddMesh("Snapshot " + part, mesh, m); r.transform.SetParent(content.transform, false); renderers.Add((r, part)); return r;
        }

        void Surface(SurfaceMeshBuilder b, Part part)
        {
            Mesh mesh = b.ToMesh("Snapshot " + part); owned.Add(mesh);
            Material m = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, 3196)); owned.Add(m);
            var r = AddMesh("Snapshot " + part, mesh, m); r.transform.SetParent(content.transform, false); renderers.Add((r, part));
        }

        void Label(string text, Vector3 at, float size, Color color, int lod)
        {
            var go = new GameObject("Snapshot label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(60, 8);
            go.transform.localScale = Vector3.one * size; labels.Add((t, lod));
        }

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            owned.Clear(); renderers.Clear(); labels.Clear(); content = null; engineMaterial = null;
        }

        void OnDestroy() => Clear();
    }
}
