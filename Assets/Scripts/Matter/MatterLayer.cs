using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// RED layer: the matter that became us, from the Big Bang (6 o'clock) clockwise to 3 o'clock, where the straight human branch
    /// leaves the circle. Our own line lies on the clock itself; round it space opens, shell inside shell
    /// (<see cref="ExpansionGridLayer"/>). On the shells of their own size run the strands that lead to the bodies we came out of:
    /// the supercluster and the galaxy swing outward with space, then the Sun's cloud lets go and falls in, against the swing, down to the Sun
    /// and the Earth, and from there the Earth's own shell opens again, with life inside it. Every strand and every body stands where
    /// <see cref="SpaceLaw"/> puts its size. Also here: the burst of the Big Bang, the epochs along the axis, and the names of matter.
    /// </summary>
    public sealed class MatterLayer : GraphLayer
    {
        /// <summary>Resources path of matter.json (the bands of matter and the epochs).</summary>
        public const string DataPath = "Data/matter";

        // lineage (our path along the inner edge)
        const float LineageWidthPx = 2.8f;
        const float LineageWidthWorld = 0.003f;
        const float LineageIntensity = 1.5f;

        // the strands that lead to a body of ours; where the cloud falls in, only a hint of one, for there the matter itself is seen to run
        const float StrandWidthPx = 2.2f, StrandIntensity = 1.25f, HintWidthPx = 1.4f, HintShare = 0.4f;

        /// <summary>The matter that falls in: a cycle carries a grain so far (world units in the picture of its view) in so many seconds; grains beside one another;
        /// half the width of the stream where it leaves the galaxy, in the cloud and where it arrives (world units).</summary>
        const float StreamStep = 0.34f, StreamSeconds = 4096f / 3000f, StreamWide = 0.20f, StreamCloud = 0.07f, StreamNarrow = 0.008f;
        const int StreamGrains = 15;

        /// <summary>The tier's red a shade deeper than its name: laid over black it stays red instead of turning to salmon.</summary>
        static readonly Color Strand = new Color(1f, 0.048f, 0.028f);

        /// <summary>
        /// How the matter that became the Sun and the Earth was spread: over the whole galaxy, then gathering, then falling in as the Sun's
        /// cloud (years ago, log10 of the metres across). The sizes of galaxy, cloud, Sun and Earth and their dates are measured, the way between them is
        /// an estimate.
        /// </summary>
        static readonly (double ya, double size)[] ToTheSun =
            {
                (6.95e9, 20.98), (6.27e9, 19.85), (5.66e9, 18.43), (5.10e9, 16.6), (4.71e9, 15.4), (4.60e9, 14.98), (4.582e9, 14.9), (4.574e9, 13.2), (4.567e9, 9.14)
            },
            ToTheEarth = { (4.582e9, 14.9), (4.574e9, 13.3), (4.562e9, 11.6), (4.54e9, 7.11) };

        /// <summary>On the clock the last of that fall takes no room, so there the way is one even bend from the galaxy down to our own
        /// line: how steeply it comes in, and its points.</summary>
        const float ComesIn = 1.3f;
        const int BendSteps = 96;

        // Big Bang burst
        const int BurstRays = 36;
        const float BurstIntensity = 4.5f;

        /// <summary>A ray reaches full brightness 1 / BurstIgnite of the way out.</summary>
        const float BurstIgnite = 4f;

        // epochs: ticks across the inner edge, labels inside the ring
        const float EpochRho = -0.08f;
        const float TickInner = -0.045f;
        const float TickOuter = 0.02f;

        /// <summary>Epochs closer than this arc share one spot on the clock; their labels are stacked.</summary>
        const float EpochClusterArc = 0.0015f;

        /// <summary>Vertical spacing (px at 1080p) of stacked epoch labels, and their height.</summary>
        const float EpochLabelSpacing = 27f, EpochPx = 15f;

        /// <summary>First highlight id index of the epoch ticks (after the bands).</summary>
        const int EpochIdBase = 100;

        /// <summary>Last matter id index: matter owns the ids 1..999 (<see cref="GraphIds.Matter"/>).</summary>
        const int MaxMatterIndex = 998;

        /// <summary>E-folds after its birth at which a body's shell bears its name, for a camera that has come close.</summary>
        const float NameSwing = 1.5f;

        /// <summary>What the epochs are called on screen, in plain words, where their own name takes an explanation.</summary>
        static readonly Dictionary<string, string> PlainNames = new Dictionary<string, string>
        {
            ["planck_epoch"] = "Planck epoch", ["inflation"] = "Space bursts open", ["quark_epoch"] = "Quarks",
            ["hadron_epoch"] = "Protons and neutrons", ["bbn"] = "First atomic nuclei", ["matter_radiation_equality"] = "Matter outweighs light",
            ["recombination"] = "First light", ["dark_ages"] = "Dark ages", ["cosmic_noon"] = "Most stars are born",
            ["dark_energy"] = "Expansion speeds up", ["solar_nebula_collapse"] = "The cloud falls in", ["solar_system_forms"] = "The Sun lights up",
            ["moon_impact"] = "A world strikes, the Moon forms", ["oldest_rocks"] = "Oldest rocks", ["first_oceans"] = "First oceans"
        };

        /// <summary>The epochs each view names along its axis; the rest speak when the tour or a closer look asks for them.</summary>
        static readonly Dictionary<string, string[]> EpochViews = new Dictionary<string, string[]>
        {
            ["big_bang"] = new[] { "cosmos" }, ["planck_epoch"] = new[] { "cosmos" }, ["inflation"] = new[] { "cosmos" },
            ["quark_epoch"] = new[] { "cosmos" }, ["hadron_epoch"] = new[] { "cosmos" }, ["bbn"] = new[] { "cosmos" },
            ["matter_radiation_equality"] = new[] { "cosmos" }, ["recombination"] = new[] { "cosmos" }, ["first_stars"] = new[] { "cosmos" },
            ["cosmic_noon"] = new[] { "cosmos" }, ["dark_energy"] = new[] { "cosmos" }, ["solar_nebula_collapse"] = new[] { "stars" },
            ["solar_system_forms"] = new[] { "stars" }, ["earth_accretion"] = new[] { "stars" }, ["moon_impact"] = new[] { "earth" },
            ["first_oceans"] = new[] { "earth" }, ["oldest_rocks"] = new[] { "earth" }, ["ice_ages"] = new[] { "hominins" },
            ["holocene"] = new[] { "prehistory" }
        };

        /// <summary>What the chain of causes names as well, at the same moment under the axis.</summary>
        static readonly HashSet<string> SaidByCauses = new HashSet<string> { "big_bang", "solar_nebula_collapse", "solar_system_forms", "earth_accretion", "first_oceans" };

        /// <summary>What a narrow screen, where all names stand on one side of the axis, has no room for: the bodies show it, or the chain says
        /// nearly the same.</summary>
        static readonly HashSet<string> TooMany = new HashSet<string>
        {
            "cosmic_noon", "solar_nebula_collapse", "solar_system_forms", "earth_accretion", "moon_impact", "first_oceans"
        };

        static readonly HashSet<string> UnderTheAxis = new HashSet<string> { "ice_ages", "holocene" };

        /// <summary>What the green layer names as well, and the views in which it does.</summary>
        static readonly Dictionary<string, string[]> SaidByLife = new Dictionary<string, string[]>
        {
            ["great_oxidation"] = new[] { "life" }, ["great_dying"] = new[] { "life", "complex_life", "permian_triassic", "mammals" },
            ["chicxulub"] = new[] { "life", "complex_life", "mammals", "kpg" }
        };

        /// <summary>Persistent glow of our lineage.</summary>
        const float LineageGlow = 1.4f;

        public override int Order => 5;
        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        /// <summary>The layout (read-only once prepared); null if matter.json is missing.</summary>
        public MatterLayout Layout { get; private set; }

        /// <summary>The matter that falls in, in one view: evenly spaced in that view's picture.</summary>
        sealed class Stream
        {
            public string View;
            public MoteMeshBuilder Points;
            public MeshRenderer Renderer;
            public Material Material;
            public float Shown;
        }

        readonly List<Stream> streams = new List<Stream>();
        LineMeshBuilder lines, burst, ticks, strands, falls, bend;
        Material lineMat, burstMat, tickMat, strandMat, fallMat, bendMat;
        float emphasis = -1, onTheClock = -1, fall = 1, told = 1, way = -1;
        bool fallHidden;
        ViewWatch watch;
        int law = -1;
        readonly ViewNames names = new ViewNames();

        /// <summary>An anchor or a name that stands on the shell of its own size, at one time of each view.</summary>
        sealed class Placed
        {
            public Anchor Anchor;
            public LabelSpec Label;
            public double Size;
        }

        readonly List<Placed> placed = new List<Placed>();

        /// <summary>How fast (per second) the red layer eases to a view's matter emphasis.</summary>
        const float EmphasisSpeed = 1.6f;

        /// <summary>Line opacity at zero emphasis (lines keep this much while the shells dim fully).</summary>
        const float LineEmphasisFloor = 0.5f;

        /// <summary>The strands on the rims end where their blades do.</summary>
        static readonly int TipSwingId = Shader.PropertyToID("_TipSwing");

        /// <summary>The strands show above this emphasis.</summary>
        const float StrandsFrom = 0.5f;

        /// <summary>Arc between two points of our own line.</summary>
        const float ArcStep = 0.002f;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(DataPath), out string error);
            if (file == null)
            {
                Debug.LogWarning("[Why] MatterLayer: " + error);
                return;
            }

            MatterLayout layout = MatterLayout.Build(file);
            if (layout.IsEmpty)
            {
                Debug.LogWarning("[Why] MatterLayer: matter.json has no items");
                return;
            }

            lines = new LineMeshBuilder(6_000);
            burst = new LineMeshBuilder(1_000);
            ticks = new LineMeshBuilder(200);
            strands = new LineMeshBuilder(12_000);
            falls = new LineMeshBuilder(1_000);
            bend = new LineMeshBuilder(400);
            BuildStrands(layout);
            BuildLineage(layout);
            BuildBurst(layout);
            List<EpochMark> marks = PlaceEpochs(layout, file);
            BuildEpochTicks(marks);

            RegisterItems(ctx, layout);
            RegisterEpochs(ctx, marks);

            Layout = layout;
            ctx.Share("matter.layer", this);
            Debug.Log($"[Why] MatterLayer.Prepare {sw.ElapsedMilliseconds} ms: {layout.Bands.Count} bodies, {lines.VertexCount + strands.VertexCount + falls.VertexCount + bend.VertexCount} line vertices");
        }

        /// <summary>
        /// The strands: along the rim of the shell of their own size run those of the supercluster, the galaxy, the Sun and the Earth; between the
        /// galaxy and the last two the cloud falls in. Their points hold sizes, and the shader puts them where the law says.
        /// </summary>
        void BuildStrands(MatterLayout layout)
        {
            Rim(layout, "virgo_supercluster", layout.BigBangArc);
            Rim(layout, "milky_way", layout.BigBangArc);
            Fall(layout, "solar_nebula", ToTheSun);
            Fall(layout, "solar_nebula", ToTheEarth);
            Bend(layout, "milky_way", "solar_nebula");
            foreach (string view in new[] { "cosmos", "stars" })
            {
                MatterBand cloud = layout.Find("solar_nebula");
                if (cloud == null) break;
                WarpState warp = ViewPresets.Get(view).Warp();
                SpaceLaw law = SpaceLaw.For(view, warp);
                Stream stream = new Stream { View = view, Points = new MoteMeshBuilder(2_000) };
                Run(stream.Points, Way(ToTheSun), law, warp, cloud.Id, 1, 11);
                Run(stream.Points, Way(ToTheEarth), law, warp, cloud.Id, 0.35f, 12);
                streams.Add(stream);
            }

            Rim(layout, "sun", DeepTime.Arc(ToTheSun[^1].ya));
            Rim(layout, "earth", DeepTime.Arc(ToTheEarth[^1].ya));
        }

        /// <summary>The strand of a body that keeps its size, from an arc to the end of the tier.</summary>
        void Rim(MatterLayout layout, string item, float from)
        {
            MatterBand band = layout.Find(item);
            if (band == null) return;
            List<LinePoint> pts = new List<LinePoint>(1200);
            float end = MatterLayout.EndArc;
            // close together at first: right after a birth the shell bends the most, and a lens spreads a short time over the whole frame
            for (float u = from, step = 2e-5f; u > end; u -= step, step = Mathf.Min(step * 1.02f, Coarsest(u))) pts.Add(Point(u, band.Size));
            pts.Add(Point(end, band.Size));
            strands.AddPolyline(pts, band.Id, 0.8f);
        }

        /// <summary>The longest step along a rim at an arc: the views of the stars and of the early Earth spread a few hundred million years over the whole frame.</summary>
        static float Coarsest(float u) => u > EarlyArcs.x && u < EarlyArcs.y ? 4e-5f : u > EarlyArcs.z && u <= EarlyArcs.x ? 2e-4f : 6e-4f;

        static readonly Vector3 EarlyArcs = new Vector3(DeepTime.Arc(4.35e9), DeepTime.Arc(4.75e9), DeepTime.Arc(3.5e9));

        /// <summary>The strand of matter that changes its size as it gathers: smooth through the points.</summary>
        void Fall(MatterLayout layout, string item, (double ya, double size)[] way)
        {
            MatterBand band = layout.Find(item);
            if (band == null) return;
            List<LinePoint> pts = new List<LinePoint>(way.Length * 24);
            foreach ((float u, double size) in Way(way)) pts.Add(Hint(u, size));
            falls.AddPolyline(pts, band.Id, 0.8f);
        }

        /// <summary>A way through its points, smooth: arcs and sizes.</summary>
        static List<(float u, double size)> Way((double ya, double size)[] way)
        {
            const int steps = 24;
            List<(float, double)> points = new List<(float, double)>(way.Length * steps);
            for (int i = 0; i + 1 < way.Length; i++)
            {
                double before = Slope(way, i), after = Slope(way, i + 1), length = way[i].ya - way[i + 1].ya;
                for (int k = i == 0 ? 0 : 1; k <= steps; k++)
                {
                    double t = k / (double)steps, s = 1 - t;
                    double size = s * s * (1 + 2 * t) * way[i].size + t * t * (3 - 2 * t) * way[i + 1].size + length * (t * s * s * before - t * t * s * after);
                    points.Add((DeepTime.Arc(way[i].ya - length * t), size));
                }
            }

            return points;
        }

        /// <summary>
        /// Matter runs along a way: the way is cut into stretches as long as one another in the picture of a view, and grains carry on from one to the next
        /// in step, so that each seems to run all of it. The stream is loose where it leaves the galaxy and tight where it arrives.
        /// </summary>
        static void Run(MoteMeshBuilder into, List<(float u, double size)> way, SpaceLaw law, in WarpState warp, float id, float share, int seed)
        {
            System.Random rnd = new System.Random(seed);
            float[] along = new float[way.Count];
            Vector3 before = default;
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 at = GraphWarp.ToWorld(way[i].u, GraphStyle.MatterY, law.Rho(way[i].u, way[i].size), warp);
                along[i] = i == 0 ? 0 : along[i - 1] + (at - before).magnitude;
                before = at;
            }

            int steps = Mathf.Max(3, Mathf.CeilToInt(along[^1] / StreamStep));
            (float u, float rho, float half)[] cuts = new (float, float, float)[steps + 1];
            for (int i = 0, j = 1; i <= steps; i++)
            {
                float at = along[^1] * i / steps;
                while (j < way.Count - 1 && along[j] < at) j++;
                float t = Mathf.InverseLerp(along[j - 1], along[j], at), u = Mathf.Lerp(way[j - 1].u, way[j].u, t);
                double size = way[j - 1].size + (way[j].size - way[j - 1].size) * t;
                float half = size > CloudSize ? Mathf.Lerp(StreamCloud, StreamWide, Mathf.InverseLerp((float)CloudSize, (float)ToTheSun[0].size, (float)size))
                    : Mathf.Lerp(StreamNarrow, StreamCloud, Mathf.InverseLerp((float)ToTheSun[^1].size, (float)CloudSize, (float)size));
                cuts[i] = (u, law.Rho(u, size), half / warp.RhoScale);
            }

            int grains = Mathf.Max(4, Mathf.RoundToInt(StreamGrains * share * MoteMeshBuilder.Share));
            for (int k = 0; k < grains; k++)
            {
                float phase = (k + (float)rnd.NextDouble()) / grains, side = (float)(rnd.NextDouble() + rnd.NextDouble() + rnd.NextDouble()) / 1.5f - 1, px = 1.2f + 1.1f * (float)rnd.NextDouble(),
                    light = 0.55f + 0.45f * (float)rnd.NextDouble();
                Vector3 At(int i) => new Vector3(cuts[i].u, GraphStyle.MatterY, (float)law.SizeAt(cuts[i].u, Mathf.Max(cuts[i].rho + side * cuts[i].half, 0)));
                Color32 Lit(int i) => MoteMaterials.Tint(StreamColor, light * Mathf.Clamp01(Mathf.Min(i, steps - i) / 2f));
                for (int i = 0; i < steps; i++) into.Grain(At(i), At(i + 1) - At(i), px, 0, Lit(i), Lit(i + 1), 1.35f, phase, 1 / StreamSeconds, id);
            }
        }

        static readonly Color StreamColor = new Color(1f, 0.13f, 0.06f);

        /// <summary>The size of the Sun's cloud (log10 of the metres across).</summary>
        const double CloudSize = 14.98;

        /// <summary>The same way as the clock shows it: it leaves the galaxy's shell along the circle and comes down evenly to where the Sun lights up.</summary>
        void Bend(MatterLayout layout, string galaxy, string item)
        {
            MatterBand from = layout.Find(galaxy), band = layout.Find(item);
            if (from == null || band == null) return;
            SpaceLaw clock = SpaceLaw.For("", default);
            float first = DeepTime.Arc(ToTheSun[0].ya), last = DeepTime.Arc(ToTheSun[^1].ya), high = clock.Rho(first, from.Size);
            List<LinePoint> pts = new List<LinePoint>(BendSteps + 1);
            List<(float, double)> way = new List<(float, double)>(BendSteps + 1);
            for (int i = 0; i <= BendSteps; i++)
            {
                float t = i / (float)BendSteps, s = 1 - t, u = Mathf.Lerp(first, last, t);
                double size = clock.SizeAt(u, high * s * ((1 + 2 * t) * s + ComesIn * t * t));
                pts.Add(Hint(u, size));
                way.Add((u, size));
            }

            bend.AddPolyline(pts, band.Id, 0.8f);
            Stream stream = new Stream { View = "overview", Points = new MoteMeshBuilder(1_000) };
            Run(stream.Points, way, clock, WarpState.Polar, band.Id, 1, 13);
            streams.Add(stream);
        }

        /// <summary>Decades a year at a point of a way: the harmonic mean of its two sides, so the size only ever falls.</summary>
        static double Slope((double ya, double size)[] way, int i)
        {
            double Side(int k) => (way[k + 1].size - way[k].size) / (way[k].ya - way[k + 1].ya);
            if (i == 0) return 0;
            if (i == way.Length - 1) return Side(i - 1);
            double a = Side(i - 1), b = Side(i);
            return a * b <= 0 ? 0 : 2 * a * b / (a + b);
        }

        static LinePoint Point(float u, double size) =>
            new LinePoint(new Vector3(u, GraphStyle.MatterY, (float)size), Tint(1), StrandWidthPx, 0, StrandIntensity);

        static LinePoint Hint(float u, double size) =>
            new LinePoint(new Vector3(u, GraphStyle.MatterY, (float)size), Tint(HintShare), HintWidthPx, 0, StrandIntensity);

        /// <summary>
        /// Our lineage along the inner edge of the clock, from the Big Bang to the handoff: one segment per
        /// home (universe, galaxy, solar nebula, Sun, Earth), bright and carrying the causal flow pulse.
        /// </summary>
        void BuildLineage(MatterLayout layout)
        {
            float y = GraphStyle.MatterY;
            float end = MatterLayout.EndArc;
            List<LinePoint> pts = new List<LinePoint>(512);
            for (int p = 0; p < layout.Path.Count; p++)
            {
                float from = p == 0 ? layout.BigBangArc : DeepTime.Arc(layout.Path[p].StartYa);
                float to = p + 1 < layout.Path.Count ? DeepTime.Arc(layout.Path[p + 1].StartYa) : end;
                from = Mathf.Max(from, end);
                to = Mathf.Max(to, end);
                if (from <= to) continue;
                pts.Clear();
                pts.Add(LineagePoint(from, y));
                int steps = Mathf.CeilToInt((from - to) / ArcStep);
                for (int k = 1; k < steps; k++) pts.Add(LineagePoint(Mathf.Lerp(from, to, k / (float)steps), y));
                pts.Add(LineagePoint(to, y));
                lines.AddPolyline(pts, layout.BandOf(layout.Path[p]).Id, 1f);
            }
        }

        static LinePoint LineagePoint(float u, float y) =>
            new LinePoint(new Vector3(u, y, 0), Tint(1), LineageWidthPx, LineageWidthWorld, LineageIntensity);

        /// <summary>
        /// A radiant burst at 6 o'clock where the clock and every band begin. Rays are laid out in world
        /// units around the Big Bang (converted to arc with the circle's own scale, so they stay round).
        /// </summary>
        void BuildBurst(MatterLayout layout)
        {
            System.Random rng = new System.Random(13787);
            float u0 = layout.BigBangArc;
            float arcPerUnit = 1f / GraphWarp.BasePath.SigmaPerArc;
            List<LinePoint> pts = new List<LinePoint>(8);
            for (int k = 0; k < BurstRays; k++)
            {
                float theta = 2f * Mathf.PI * (k + 0.6f * (float)rng.NextDouble()) / BurstRays;
                float length = 0.05f + 0.35f * Mathf.Pow((float)rng.NextDouble(), 2f);
                pts.Clear();
                const int steps = 6;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float r = length * (0.04f + 0.96f * t);
                    Vector3 p = new Vector3(u0 + r * Mathf.Cos(theta) * arcPerUnit, GraphStyle.MatterY,
                        r * Mathf.Sin(theta));
                    float fade = 1 - t;
                    // rays ignite just off the center: dozens of additive rays piled up at one point would
                    // saturate every channel and bloom into a white blob instead of a red burst
                    float ignite = Mathf.Clamp01(t * BurstIgnite);
                    pts.Add(new LinePoint(p, Tint(ignite * fade * fade), 0.5f + 1.7f * fade, 0, BurstIntensity));
                }

                burst.AddPolyline(pts, layout.BurstId);
            }
        }

        /// <summary>Where an epoch sits on the clock, its highlight ids and its label offset.</summary>
        sealed class EpochMark
        {
            public MatterEpoch Epoch;
            public float U;
            public IdRange Ids;
            public bool AtBigBang;
            public float LabelOffsetY;
        }

        /// <summary>
        /// Epochs the clock cannot separate (the first moments after the Big Bang, the birth of the solar
        /// system) share one spot: their labels are stacked in time order instead of hiding each other.
        /// </summary>
        static List<EpochMark> PlaceEpochs(MatterLayout layout, MatterFile file)
        {
            List<EpochMark> marks = new List<EpochMark>(file.Epochs.Count);
            // epoch ids follow the band ids (never overlapping them) and stay inside the matter range
            int idBase = Math.Max(EpochIdBase, layout.AllIds.Max - GraphIds.MatterBase + 1);
            for (int e = 0; e < file.Epochs.Count; e++)
            {
                MatterEpoch epoch = file.Epochs[e];
                float u = DeepTime.Arc(epoch.Ya);
                bool atBigBang = layout.BigBangArc - u < EpochClusterArc;
                int id = idBase + e <= MaxMatterIndex ? GraphIds.Matter(idBase + e) : GraphIds.None;
                marks.Add(new EpochMark
                {
                    Epoch = epoch,
                    U = u,
                    AtBigBang = atBigBang,
                    Ids = IdRange.Single(atBigBang ? layout.BurstId : id)
                });
            }

            List<EpochMark> sorted = new List<EpochMark>(marks);
            sorted.Sort((a, b) =>
            {
                int c = b.U.CompareTo(a.U);
                return c != 0 ? c : (a.Epoch.AfterBigBangYears ?? 0).CompareTo(b.Epoch.AfterBigBangYears ?? 0);
            });

            for (int start = 0; start < sorted.Count;)
            {
                int end = start + 1;
                while (end < sorted.Count && sorted[end - 1].U - sorted[end].U < EpochClusterArc) end++;
                int count = end - start;
                for (int k = 0; k < count; k++) sorted[start + k].LabelOffsetY = EpochLabelSpacing * (count - 1 - k);
                start = end;
            }

            return marks;
        }

        void BuildEpochTicks(List<EpochMark> marks)
        {
            foreach (EpochMark mark in marks)
            {
                if (mark.AtBigBang) continue; // the burst marks these
                int tier = Mathf.Clamp(mark.Epoch.Tier, 1, 3);
                float alpha = tier == 1 ? 0.7f : tier == 2 ? 0.5f : 0.35f;
                ticks.AddSegment(new Vector3(mark.U, GraphStyle.MatterY, TickInner),
                    new Vector3(mark.U, GraphStyle.MatterY, TickOuter), Tint(alpha), 1.2f, 0, mark.Ids.Min, 1.3f);
            }
        }

        void RegisterItems(GraphContext ctx, MatterLayout layout)
        {
            // the universe: anchored at the Big Bang; its gas and every body where they began
            MatterItem root = layout.Root;
            Anchors.Register(new Anchor
            {
                Key = "matter:" + root.Id, Label = root.DisplayName, Blurb = root.Blurb, Level = GraphLevel.Matter,
                YearsAgo = root.StartYa, EndYearsAgo = Math.Max(0, root.EndYa), Y = GraphStyle.MatterY, Rho = 0,
                Ids = layout.AllIds, Tier = 1
            });
            if (layout.Gas != null) Register(ctx, layout, layout.Gas, layout.IdsOf(layout.Gas), IdRange.Single(layout.GasId), root.Blurb, 2, 16);
            foreach (MatterBand band in layout.Bands)
            {
                if (band.IsRootHome) continue;
                string density = MatterLayout.DensityText(band.OwnDensity, false);
                string blurb = density == null ? band.Item.Blurb : (band.Item.Blurb + " Average density here: about " + density.TrimStart('~') + ".").TrimStart();
                Register(ctx, layout, band.Item, band.Ids, IdRange.Single(band.Id), blurb, band.InPath ? 1 : 2, band.IsHomeNow ? 46 : band.InPath ? 36 : 16);
            }

            // the whole lineage, for the director
            List<string> whole = new List<string>(layout.Path.Count);
            foreach (MatterItem item in layout.Path) whole.Add(item.DisplayName);
            Anchors.Register(new Anchor
            {
                Key = "matter:_lineage", Label = "Our cosmic lineage",
                Blurb = "The matter that became us: " + string.Join(", then ", whole) + ".",
                Level = GraphLevel.Matter, YearsAgo = root.StartYa, EndYearsAgo = 0, Y = GraphStyle.MatterY, Rho = 0,
                Ids = layout.PathIds, Tier = 1
            });
        }

        /// <summary>
        /// An item's anchor, on the shell of its size where it began, and its name further out on that shell: shown while it is pointed at and up close, not
        /// in the views where the body itself stands (<see cref="MatterBodiesLayer"/> names it there).
        /// </summary>
        void Register(GraphContext ctx, MatterLayout layout, MatterItem item, IdRange ids, IdRange nameIds, string blurb, int tier, float priority)
        {
            double size = item == layout.Gas ? MatterLayout.SizeOf(item) - 0.5 : MatterLayout.SizeOf(item);
            Anchor a = new Anchor
            {
                Key = "matter:" + item.Id, Label = item.DisplayName, Blurb = blurb, Level = GraphLevel.Matter,
                YearsAgo = item.StartYa, EndYearsAgo = Math.Max(0, item.EndYa), Y = GraphStyle.MatterY, Ids = ids, Tier = tier
            };
            Anchors.Register(a);
            LabelSpec label = names.Fine(ctx, new LabelSpec
            {
                Text = a.Label, Data = a.Data, Priority = priority, SizePx = tier == 1 ? 15 : 14, Color = tier == 1 ? GraphStyle.Text : Quiet,
                Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(6, 8), AnchorKey = a.Key, HandoffFade = true, Ids = nameIds
            }, MatterBodiesLayer.StandsIn(item.Id));
            placed.Add(new Placed { Anchor = a, Label = label, Size = size });
        }

        /// <summary>Text a step back from the names, still easy to read over the fan.</summary>
        static readonly Color Quiet = new Color(0.82f, 0.82f, 0.85f);

        void RegisterEpochs(GraphContext ctx, List<EpochMark> marks)
        {
            foreach (EpochMark mark in marks)
            {
                MatterEpoch e = mark.Epoch;
                int tier = Mathf.Clamp(e.Tier, 1, 3);
                Anchor a = new Anchor
                {
                    Key = "epoch:" + e.Id, Label = e.DisplayName, Blurb = e.Blurb, Level = GraphLevel.Matter,
                    YearsAgo = e.Ya, EndYearsAgo = e.Ya, Y = GraphStyle.MatterY, Rho = EpochRho, Ids = mark.Ids,
                    Tier = tier
                };
                Anchors.Register(a);

                // moments the clock cannot resolve say how long after the Big Bang they happened
                double after = e.AfterBigBangYears ?? 0;
                string name = PlainNames.TryGetValue(e.Id, out string plain) ? plain : a.Label;
                bool ladder = mark.AtBigBang;
                if (ladder && after > 0) name += "  <color=#CF8570>" + SinceBigBang(after) + "</color>";
                bool first = e.Id == "big_bang";
                if (first)
                {
                    names.Own(ctx, new LabelSpec
                    {
                        Text = name, Data = new Vector3(mark.U, GraphStyle.MatterY, 0), Priority = 58, SizePx = EpochPx + 1, Color = GraphStyle.Text,
                        // to the left of its point: the quarter of the clock to its right is kept empty (FirstGlance.Kept)
                        Align = TextAlignmentOptions.Right, PixelOffset = new Vector2(-4, -24), AnchorKey = a.Key, Ids = a.Ids, Glance = 1
                    }, "overview");
                }

                // the first moments stand in a ladder beside the Big Bang; every later one over its tick on the axis, or under it
                // in the views where life's and our own line run close above
                bool under = UnderTheAxis.Contains(e.Id);
                LabelSpec Label() => new LabelSpec
                {
                    Text = name, Data = new Vector3(mark.U, GraphStyle.MatterY, ladder || under ? EpochRho : TickOuter),
                    Priority = first ? 58 : tier == 1 ? 34 : tier == 2 ? 26 : 20, SizePx = first ? EpochPx + 2 : under ? 14 : EpochPx,
                    Color = first ? GraphStyle.Text : Quiet, Align = ladder || under ? TextAlignmentOptions.Right : TextAlignmentOptions.Left,
                    PixelOffset = ladder ? new Vector2(-10, mark.LabelOffsetY + LadderFoot) : under ? new Vector2(-6, 0) : e.Id == "moon_impact" ? BesideTheEarth : new Vector2(-2, 17),
                    AnchorKey = a.Key, Ids = a.Ids
                };
                bool shown = EpochViews.TryGetValue(e.Id, out string[] views);
                LabelSpec label = shown ? names.Own(ctx, Label(), views) : null;
                if (TooMany.Contains(e.Id)) names.Wide(label);
                if (SaidByCauses.Contains(e.Id)) names.InTour(label);
                if (ladder)
                {
                    label ??= names.Fine(ctx, Label(), null, "cosmos");
                    names.Bare(label);
                }
                else if (!SaidByLife.TryGetValue(e.Id, out string[] life)) names.Fine(ctx, Label(), views);
                else names.Fine(ctx, Label(), life);
            }
        }

        /// <summary>The ladder begins this far over the axis (px), clear of the axis's own first mark.</summary>
        const float LadderFoot = 42;

        /// <summary>The strike's name stands beside the young Earth that was struck, not over it (px).</summary>
        static readonly Vector2 BesideTheEarth = new Vector2(28, 9);

        /// <summary>Time after the Big Bang for a label, e.g. "10^-36 s", "3 min", "380,000 years".</summary>
        static string SinceBigBang(double years)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double seconds = years * 3.15576e7;
            if (seconds < 0.1) return "10" + SpaceLod.Raised(Math.Round(Math.Log10(seconds)).ToString("0", c)) + " s";
            if (seconds < 120) return seconds.ToString(seconds < 10 ? "0.#" : "0", c) + " s";
            if (seconds < 7200) return (seconds / 60).ToString("0", c) + " min";
            if (seconds < 172800) return (seconds / 3600).ToString("0", c) + " hours";
            if (years < 1) return (seconds / 86400).ToString("0", c) + " days";
            if (years < 1e6) return years.ToString("#,0", c) + " years";
            return (years / 1e6).ToString("0.#", c) + " million years";
        }

        public override void Upload(GraphContext ctx)
        {
            if (lines == null) return;
            names.ShadeWith(AddMesh, "NamesOfMatter", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

            lineMat = Lines("MatterLines", lines, false, 1); // each shell leaves our line where it has already come
            burstMat = Lines("MatterBurst", burst, false, 2);
            tickMat = Lines("MatterTicks", ticks, false);
            strandMat = Lines("MatterStrands", strands, true);
            fallMat = Lines("MatterFalls", falls, true);
            bendMat = Lines("MatterBend", bend, true);
            foreach (Stream stream in streams)
            {
                stream.Material = MoteMaterials.Motes(GraphMaterials.QueueMatter + 1);
                if (stream.Material == null) break;
                stream.Material.SetFloat("_BySize", 1);
                stream.Renderer = AddMesh("Stream " + stream.View, stream.Points.ToMesh("Stream " + stream.View), stream.Material);
                stream.Renderer.enabled = false;
                stream.Points = null;
            }

            Highlighter.SetPersistent("matter", new[] { (Layout.PathIds, LineageGlow) });
            lines = burst = ticks = strands = falls = bend = null;
        }

        /// <summary>
        /// A mesh of lines; <paramref name="bySize"/>: their points hold sizes instead of radii; <paramref name="leads"/>: how they grow in the
        /// opening (0 by their ids, 1 at the very front, 2 out of the Big Bang).
        /// </summary>
        Material Lines(string name, LineMeshBuilder builder, bool bySize, float leads = 0)
        {
            Material m = MoteMaterials.Strands(GraphMaterials.QueueMatter + 1);
            if (m == null) return null;
            m.SetColor("_Color", Strand);
            m.SetFloat("_Flow", 1.1f);
            m.SetFloat("_BySize", bySize ? 1 : 0);
            m.SetFloat("_Leads", leads);
            GraphMaterials.FadeBeforeHumanBranch(m);
            AddMesh(name, builder.ToMesh(name), m);
            return m;
        }

        public override void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            SpaceLaw.Head(preset);
            Place(SpaceLaw.Ahead);
            // where a narrow screen shows cosmic time, the fall ends under its panels and never reaches the cloud
            likes = ViewNames.Like(preset);
            fallHidden = likes == "earth" || ScreenLayout.IsPortrait && likes == "cosmos";
        }

        /// <summary>The view on the way or here (<see cref="ViewNames.Like"/>).</summary>
        string likes;

        /// <summary>Sets the anchors on the shells of the law the view is headed for (the tour asks where they will be), and the names where the shells are now.</summary>
        void Place(SpaceLaw ahead)
        {
            foreach (Placed p in placed)
            {
                p.Anchor.Rho = ahead.Rho(p.Anchor.U, p.Size);
                float u = Mathf.Min(p.Anchor.U, ahead.ArcAfter(p.Size, NameSwing));
                p.Label.Data = new Vector3(Mathf.Max(u, GraphStyle.HandoffFadeStartArc), GraphStyle.MatterY, 0);
            }

            law = -1;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (lineMat == null || rig == null) return;
            SpaceLaw.Tick();
            strandMat.SetFloat(TipSwingId, ExpansionGridLayer.StrandTip);
            if (watch.Again() is ViewPreset view) OnFocus(view);
            if (law != SpaceLaw.Version)
            {
                law = SpaceLaw.Version;
                foreach (Placed p in placed) p.Label.Data.z = SpaceLaw.Now.Rho(p.Label.Data.x, p.Size);
                names.Moved(ctx);
            }

            names.Tick(ctx, rig);

            // emphasis: life-focused views dim the red layer, unless the director points at matter
            float target = 1f;
            GraphRoot root = GraphRoot.Instance;
            if (root != null && root.CurrentPreset != null) target = root.CurrentPreset.MatterEmphasis;
            if (Layout != null && Highlighter.IsHighlighted(Layout.AllIds)) target = 1f;
            float next = emphasis < 0 ? target : Mathf.MoveTowards(emphasis, target, GraphTime.Delta * EmphasisSpeed);
            // where wedges stand they carry the way from the galaxy to the Sun and the Earth, and its strand would join nothing: it is away
            // there, and on the way to there and back for as long as a wedge is seen
            float joins = MatterBodiesLayer.HasWedges(likes) ? 0 : 1 - MatterBodiesLayer.Wedged;
            joins = way < 0 ? joins : Mathf.MoveTowards(way, joins, GraphTime.Delta * EmphasisSpeed);
            foreach (Stream stream in streams)
            {
                if (stream.Renderer == null) continue;
                float runs = Mathf.MoveTowards(stream.Shown, stream.View == likes && !fallHidden && !GraphReveal.On ? Mathf.InverseLerp(StrandsFrom, 1f, next) * joins : 0, GraphTime.Delta * EmphasisSpeed);
                if (runs == stream.Shown) continue;
                stream.Shown = runs;
                stream.Renderer.enabled = runs > 0;
                GraphMaterials.SetAlpha(stream.Material, runs);
            }

            float clock = SpaceLaw.Now.OnTheClock, falls = Mathf.MoveTowards(fall, fallHidden ? 0 : 1, GraphTime.Delta * EmphasisSpeed);
            float named = Mathf.MoveTowards(told, GraphReveal.On ? 0 : 1, GraphTime.Delta * EmphasisSpeed);
            if (Mathf.Abs(next - emphasis) < 1e-3f && clock == onTheClock && falls == fall && named == told && joins == way) return;
            way = joins;
            emphasis = next;
            onTheClock = clock;
            fall = falls;
            told = named;
            // our lineage dims less than the shells: it stays readable; the way the Sun's cloud came is not life's story
            float line = Mathf.Lerp(LineEmphasisFloor, 1f, emphasis);
            GraphMaterials.SetAlpha(lineMat, line);
            // (where matter has no say, in "The rules", our line begins at one point)
            GraphMaterials.SetAlpha(burstMat, line * Mathf.Clamp01(emphasis * 10));
            GraphMaterials.SetAlpha(tickMat, line * told); // the marks of the epochs come with their names, after the opening
            float strand = Mathf.InverseLerp(StrandsFrom, 1f, emphasis);
            GraphMaterials.SetAlpha(strandMat, strand);
            GraphMaterials.SetAlpha(fallMat, strand * (1 - clock) * fall * way);
            GraphMaterials.SetAlpha(bendMat, strand * clock * way);
        }

        static Color32 Tint(float alpha) => new Color32(255, 255, 255, (byte)Mathf.Clamp(alpha * 255f, 0, 255));
    }
}
