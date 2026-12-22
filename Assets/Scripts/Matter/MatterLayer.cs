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
    /// RED layer: all the matter in the universe, from the Big Bang (6 o'clock) clockwise around the clock
    /// to 3 o'clock, where the straight human branch leaves the circle. The inner track is our current home
    /// (universe, Milky Way, solar nebula, Sun, Earth); other matter splits off outward along the way, and
    /// the rest of the universe fills an envelope that expands exponentially and dissipates underneath the
    /// life and human layers. Ahead of the handoff the bulk dissolves first and Earth last, so matter is
    /// gone by the time the human civilizations begin.
    ///
    /// Built on a worker thread (<see cref="MatterLayout"/>) into three meshes: band fills, the expanding
    /// envelope and the lines (band edges, our lineage with the causal flow pulse, the Big Bang, epochs).
    /// </summary>
    public sealed class MatterLayer : GraphLayer
    {
        /// <summary>Resources path of matter.json (the bands of matter and the epochs).</summary>
        public const string DataPath = "Data/matter";

        // lineage (our path along the inner edge)
        const float LineageWidthPx = 2.8f;
        const float LineageWidthWorld = 0.003f;
        const float LineageIntensity = 1.5f;

        // the strands: the few that lead to a body we know are lit, the rest only hold their place
        const float StrandWidthPx = 2f, StrandIntensity = 1.15f, QuietWidthPx = 1.1f, QuietAlpha = 0.4f;

        /// <summary>The tier's red a shade deeper than its name: laid over black it stays red instead of turning to salmon.</summary>
        static readonly Color Strand = new Color(1f, 0.048f, 0.028f), Ground = new Color(1f, 0.035f, 0.022f);

        /// <summary>How much of a body's fill is laid down: the fan is a dark ground for what stands on it.</summary>
        const float FillShare = 0.5f, EnvelopeShare = 0.8f;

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

        // item labels: the universe and the cosmic web are labeled out in the envelope, this far along
        const float EnvelopeItemLabelArc = 0.04f;

        /// <summary>A band is labeled at least this far (arc) after it starts to form.</summary>
        const float BandLabelArc = 0.0012f;

        // our home bodies are labeled again out in the fan with how thinly their matter is spread, for a camera that has come
        // close (years ago, by depth along our lineage: Laniakea, Virgo, Local Group, Milky Way, solar nebula, Sun, Earth)
        static readonly double[] FanLabelYearsAgo = { 9e9, 6e9, 4e9, 2.5e9, 0, 3.5e8, 1.5e8 };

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

        static readonly HashSet<string> UnderTheAxis = new HashSet<string> { "ice_ages", "holocene" };

        /// <summary>What the green layer names as well, and the views in which it does.</summary>
        static readonly Dictionary<string, string[]> SaidByLife = new Dictionary<string, string[]>
        {
            ["great_oxidation"] = new[] { "life" }, ["great_dying"] = new[] { "life", "complex_life", "permian_triassic", "mammals" },
            ["chicxulub"] = new[] { "life", "complex_life", "mammals", "kpg" }
        };

        /// <summary>A band narrower than this (data units) counts as absent when shading its neighbours.</summary>
        const float MinFillWidth = 1e-4f;

        // envelope rendering and level of detail
        const float EnvelopeRhoFade = 60f;
        const float EnvelopeNoiseScale = 0.35f;
        const float EnvelopeIntensity = 1.1f;
        const float EnvelopeAlphaClose = 0.4f;
        const float EnvelopeLodNear = 1.5f;
        const float EnvelopeLodFar = 9f;

        /// <summary>Persistent glow of our lineage.</summary>
        const float LineageGlow = 1.4f;

        public override int Order => 5;
        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        /// <summary>The layout (read-only once prepared); null if matter.json is missing.</summary>
        public MatterLayout Layout { get; private set; }

        SurfaceMeshBuilder fills, envelope;
        LineMeshBuilder lines;
        Material fillMat, envelopeMat, lineMat;
        float envelopeLod = -1, emphasis = -1;
        readonly ViewNames names = new ViewNames();

        /// <summary>How fast (per second) the red layer eases to a view's matter emphasis.</summary>
        const float EmphasisSpeed = 1.6f;

        /// <summary>Line opacity at zero emphasis (lines keep this much while the fills dim fully).</summary>
        const float LineEmphasisFloor = 0.5f;

        /// <summary>Layout evaluated at every sample: per band inner / outer edge, and the envelope.</summary>
        sealed class Sampled
        {
            public List<float> U;
            public float[][] Inner, Outer;
            public float[] StackOuter, Envelope;
        }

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

            Sampled s = Sample(layout);
            fills = new SurfaceMeshBuilder();
            envelope = new SurfaceMeshBuilder();
            lines = new LineMeshBuilder(6_000);

            BuildFills(layout, s);
            BuildEnvelope(layout, s);
            BuildEdges(layout, s);
            BuildLineage(layout, s);
            BuildBurst(layout);
            List<EpochMark> marks = PlaceEpochs(layout, file);
            BuildEpochTicks(marks);

            RegisterItems(ctx, layout);
            RegisterEpochs(ctx, marks);

            Layout = layout;
            ctx.Share("matter.layer", this);
            Debug.Log($"[Why] MatterLayer.Prepare {sw.ElapsedMilliseconds} ms: {layout.Bands.Count} bands, " +
                      $"{s.U.Count} samples, {fills.VertexCount + envelope.VertexCount} fill + " +
                      $"{lines.VertexCount} line vertices");
        }

        static Sampled Sample(MatterLayout layout)
        {
            List<float> us = layout.Samples();
            int n = layout.Bands.Count, m = us.Count;
            Sampled s = new Sampled
            {
                U = us,
                Inner = new float[n][],
                Outer = new float[n][],
                StackOuter = new float[m],
                Envelope = new float[m]
            };
            for (int b = 0; b < n; b++)
            {
                s.Inner[b] = new float[m];
                s.Outer[b] = new float[m];
            }

            float[] inner = new float[n], outer = new float[n];
            for (int j = 0; j < m; j++)
            {
                layout.Evaluate(us[j], inner, outer, out s.StackOuter[j], out s.Envelope[j]);
                for (int b = 0; b < n; b++)
                {
                    s.Inner[b][j] = inner[b];
                    s.Outer[b][j] = outer[b];
                }
            }

            return s;
        }

        /// <summary>
        /// One filled band per body of matter over its lifetime, shaded as a continuous density profile: each
        /// band is drawn as two halves, from the boundary (where it meets its neighbour's density) to its own
        /// density at the middle and back. Dense bodies peak, the space between them dips into a soft gap, and
        /// there is no step at any boundary.
        /// </summary>
        void BuildFills(MatterLayout layout, Sampled s)
        {
            float y = GraphStyle.MatterY;
            int n = layout.Bands.Count, m = s.U.Count;

            // on-screen brightness of every band's own region at every sample (-1 where it has no width),
            // including the lineage's persistent glow, which the shader applies on top of the vertex colour
            float[][] own = new float[n][];
            for (int b = 0; b < n; b++)
            {
                MatterBand band = layout.Bands[b];
                float glow = band.InPath ? LineageGlow : 1f;
                own[b] = new float[m];
                for (int j = 0; j < m; j++)
                {
                    float u = s.U[j];
                    bool present = band.AliveAt(u) && s.Outer[b][j] - s.Inner[b][j] > MinFillWidth;
                    own[b][j] = present
                        ? band.FillAlpha * band.FillIntensity * glow *
                          MatterLayout.HandoffBias(u, band.HandoffExponent) * layout.ExpansionDim(band, u)
                        : -1f;
                }
            }

            // a band splits out of the region outside it and, if it ends, hands its region back: its brightness
            // blends from that neighbour's over its formation and decay, so nothing steps when it appears or goes
            // (outermost first: each blends with a neighbour that has already blended)
            for (int b = n - 1; b >= 0; b--)
            {
                MatterBand band = layout.Bands[b];
                for (int j = 0; j < m; j++)
                {
                    if (own[b][j] < 0) continue;
                    // and a region keeps part of its neighbour's brightness for good: the regions are decades wide,
                    // and a diffuse one (the solar nebula, the planets) must not drop out against the dense ones
                    // it comes slowly, over the same arc the group opens: a body's birth is a point, not the edge of a panel
                    float r = band.Ramp(s.U[j]) * band.Branch(s.U[j]) * (band.InPath ? 0.42f : 0.1f);
                    float outside = EnvelopeInnerBrightness(s, j);
                    for (int k = b + 1; k < n; k++)
                    {
                        if (own[k][j] < 0) continue;
                        outside = own[k][j];
                        break;
                    }

                    own[b][j] = Mathf.Lerp(outside, own[b][j], r);
                }
            }

            List<Vector3> inner = new List<Vector3>(m), mid = new List<Vector3>(m), outer = new List<Vector3>(m);
            List<Color32> edgeIn = new List<Color32>(m), centre = new List<Color32>(m), edgeOut = new List<Color32>(m);
            foreach (MatterBand band in layout.Bands)
            {
                int b = band.Index;
                float unglow = band.InPath ? 1f / LineageGlow : 1f;
                inner.Clear();
                mid.Clear();
                outer.Clear();
                edgeIn.Clear();
                centre.Clear();
                edgeOut.Clear();
                for (int j = 0; j < m; j++)
                {
                    float u = s.U[j];
                    // one sample more at either end, where the band has no width yet: the wedge between its first moment and
                    // the last one before it belongs to it, and was a black gap
                    int lit = band.AliveAt(u) ? j : j + 1 < m && band.AliveAt(s.U[j + 1]) ? j + 1 : j > 0 && band.AliveAt(s.U[j - 1]) ? j - 1 : -1;
                    if (lit < 0) continue;
                    float ri = s.Inner[b][j], ro = s.Outer[b][j];
                    float a = Mathf.Max(0, own[b][lit]);

                    // neighbours: the nearest band inside / outside with width here; beyond the stack, the envelope
                    float aIn = a, aOut = EnvelopeInnerBrightness(s, j);
                    for (int k = b - 1; k >= 0; k--)
                    {
                        if (own[k][j] < 0) continue;
                        aIn = own[k][j];
                        break;
                    }

                    for (int k = b + 1; k < n; k++)
                    {
                        if (own[k][j] < 0) continue;
                        aOut = own[k][j];
                        break;
                    }

                    inner.Add(new Vector3(u, y, ri));
                    mid.Add(new Vector3(u, y, 0.5f * (ri + ro)));
                    outer.Add(new Vector3(u, y, ro));
                    edgeIn.Add(Tint(0.5f * (a + aIn) * unglow));
                    centre.Add(Tint(a * unglow));
                    edgeOut.Add(Tint(0.5f * (a + aOut) * unglow));
                }

                // the colours carry brightness (alpha x intensity), so both halves use intensity 1
                fills.AddBand(inner, mid, edgeIn, centre, band.Id, 1f, band.Noise);
                fills.AddBand(mid, outer, centre, edgeOut, band.Id, 1f, band.Noise);
            }
        }

        /// <summary>Brightness of the envelope's innermost strip at sample j, in the fills' terms.</summary>
        static float EnvelopeInnerBrightness(Sampled s, int j) =>
            MatterLayout.EnvelopeAlpha(s.U[j], s.StackOuter[j], s.Envelope[j]) * EnvelopeIntensity;

        /// <summary>
        /// The rest of the universe beyond the stack, as radial strips that thin out and break up into
        /// wisps outward. It belongs to the universe until the intergalactic gas (the cosmic web) forms.
        /// </summary>
        void BuildEnvelope(MatterLayout layout, Sampled s)
        {
            int m = s.U.Count;
            int split = m;
            if (layout.EnvelopeItem != null)
            {
                split = 0;
                while (split < m && s.U[split] > layout.EnvelopeItemArc) split++;
            }

            for (int k = 0; k < MatterLayout.EnvelopeStrips; k++)
            {
                // before the split sample the envelope is the universe itself, from it on the envelope item
                AddEnvelopeStrip(s, k, 0, Mathf.Min(split, m - 1), layout.UniverseEnvelopeId);
                if (split < m) AddEnvelopeStrip(s, k, split, m - 1, layout.EnvelopeItemId);
            }
        }

        /// <summary>Envelope strip k over the samples [from, to].</summary>
        void AddEnvelopeStrip(Sampled s, int k, int from, int to, int id)
        {
            float f0 = MatterLayout.StripEdge(k), f1 = MatterLayout.StripEdge(k + 1);
            // each strip blends into the next, and the outermost reaches exactly zero: the universe fans out
            // to transparent black with no border
            float alphaIn = MatterLayout.StripEdgeAlpha(k), alphaOut = MatterLayout.StripEdgeAlpha(k + 1);
            int count = to - from + 1;
            List<Vector3> inner = new List<Vector3>(count), outer = new List<Vector3>(count);
            List<Color32> colsIn = new List<Color32>(count), colsOut = new List<Color32>(count);
            for (int j = from; j <= to; j++)
            {
                float so = s.StackOuter[j], width = s.Envelope[j] - so;
                inner.Add(new Vector3(s.U[j], GraphStyle.MatterY, so + width * f0));
                outer.Add(new Vector3(s.U[j], GraphStyle.MatterY, so + width * f1));
                float a = MatterLayout.EnvelopeAlpha(s.U[j], so, s.Envelope[j]);
                colsIn.Add(Tint(a * alphaIn));
                colsOut.Add(Tint(a * alphaOut));
            }

            envelope.AddBand(inner, outer, colsIn, colsOut, id, EnvelopeIntensity, MatterLayout.StripNoise(k));
        }

        /// <summary>A strand that leads to a body of ours.</summary>
        static bool IsLit(MatterBand band) => band.InPath && band.Item.Bound && band.Item.Id != "local_group" || band.Item.Id == "laniakea";

        /// <summary>
        /// The strands: each body's outer edge, how far from us its matter reaches, from its birth to the present. Those that lead
        /// to a body of ours are lit, the first of them last, over the others; each leaves the one it was born out of and falls to its
        /// own size, so that galaxy, cloud, Sun and Earth hang on one line.
        /// </summary>
        void BuildEdges(MatterLayout layout, Sampled s)
        {
            float y = GraphStyle.MatterY;
            List<LinePoint> pts = new List<LinePoint>(s.U.Count);
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (MatterBand band in layout.Bands)
                {
                    bool lit = IsLit(band);
                    if (band.IsRootHome || lit != (pass == 1)) continue;
                    MatterBand source = lit && band.PathDepth > 0 ? layout.BandOf(layout.Path[band.PathDepth - 1]) : null;
                    if (source != null && (source.IsRootHome || !IsLit(source))) source = null;
                    pts.Clear();
                    for (int j = 0; j < s.U.Count; j++)
                    {
                        float u = s.U[j];
                        if (!band.AliveAt(u)) continue;
                        float inner = s.Inner[band.Index][j], outer = s.Outer[band.Index][j];
                        // the edge fades in with the body's formation and out with its end; one that leads to us is lit from the first
                        float presence = lit && (source != null || u <= band.UFull) ? 1 : band.Ramp(u) * Mathf.Clamp01((outer - inner) / MinFillWidth);
                        float alpha = (lit ? 1 : QuietAlpha) * presence * MatterLayout.HandoffBias(u, band.HandoffExponent);
                        if (source != null && pts.Count == 0)
                            pts.Add(new LinePoint(new Vector3(u, y, s.Outer[source.Index][j]), Tint(alpha), StrandWidthPx, 0, StrandIntensity));
                        pts.Add(new LinePoint(new Vector3(u, y, outer), Tint(alpha), lit ? StrandWidthPx : QuietWidthPx, 0,
                            lit ? StrandIntensity : 0.8f));
                    }

                    lines.AddPolyline(pts, band.Id, lit ? 0.8f : 0);
                }
            }
        }

        /// <summary>
        /// Our lineage along the inner edge of the clock, from the Big Bang to the handoff: one segment per
        /// home (universe, galaxy, solar nebula, Sun, Earth), bright and carrying the causal flow pulse.
        /// </summary>
        void BuildLineage(MatterLayout layout, Sampled s)
        {
            float y = GraphStyle.MatterY;
            float end = MatterLayout.EndArc;
            List<LinePoint> pts = new List<LinePoint>(s.U.Count);
            for (int p = 0; p < layout.Path.Count; p++)
            {
                float from = p == 0 ? layout.BigBangArc : DeepTime.Arc(layout.Path[p].StartYa);
                float to = p + 1 < layout.Path.Count ? DeepTime.Arc(layout.Path[p + 1].StartYa) : end;
                from = Mathf.Max(from, end);
                to = Mathf.Max(to, end);
                if (from <= to) continue;
                pts.Clear();
                pts.Add(LineagePoint(from, y));
                foreach (float u in s.U)
                {
                    if (u < from && u > to) pts.Add(LineagePoint(u, y));
                }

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

                lines.AddPolyline(pts, layout.BurstId);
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
                lines.AddSegment(new Vector3(mark.U, GraphStyle.MatterY, TickInner),
                    new Vector3(mark.U, GraphStyle.MatterY, TickOuter), Tint(alpha), 1.2f, 0, mark.Ids.Min, 1.3f);
            }
        }

        void RegisterItems(GraphContext ctx, MatterLayout layout)
        {
            float[] inner = new float[layout.Bands.Count], outer = new float[layout.Bands.Count];
            float y = GraphStyle.MatterY;

            // the universe: anchored at the Big Bang, labeled out in its expanding envelope
            MatterItem root = layout.Root;
            Anchor universe = new Anchor
            {
                Key = "matter:" + root.Id, Label = root.DisplayName, Blurb = root.Blurb, Level = GraphLevel.Matter,
                YearsAgo = root.StartYa, EndYearsAgo = Math.Max(0, root.EndYa), Y = y, Rho = 0,
                Ids = layout.AllIds, Tier = 1
            };
            Anchors.Register(universe);

            // the envelope item (intergalactic gas): the envelope once it forms. Anchored where it takes over
            // the envelope, labeled a little later where the envelope has widened
            MatterItem gas = layout.EnvelopeItem;
            if (gas != null)
            {
                layout.Evaluate(layout.EnvelopeItemArc, inner, outer, out float so, out float env);
                Anchor a = new Anchor
                {
                    Key = "matter:" + gas.Id, Label = gas.DisplayName, Blurb = gas.Blurb, Level = GraphLevel.Matter,
                    YearsAgo = gas.StartYa, EndYearsAgo = 0, Y = y, Rho = so + 0.3f * (env - so),
                    Ids = layout.IdsOf(gas), Tier = 2
                };
                Anchors.Register(a);
                float uGas = layout.EnvelopeItemArc - EnvelopeItemLabelArc;
                layout.Evaluate(uGas, inner, outer, out so, out env);
                AddItemLabel(ctx, a, new Vector3(uGas, y, so + 0.3f * (env - so)), a.Ids, 16, false, null);
            }

            // stacked bands: labeled where they have formed, anchored at their start
            foreach (MatterBand band in layout.Bands)
            {
                if (band.IsRootHome) continue;
                MatterItem item = band.Item;
                float u = Mathf.Min(band.UFull, band.UStart - BandLabelArc);
                if (!band.Extant) u = Mathf.Max(u, 0.5f * (band.UFull + band.UDecay));
                layout.Evaluate(u, inner, outer, out _, out _);
                float rho = 0.5f * (inner[band.Index] + outer[band.Index]);
                string density = MatterLayout.DensityText(band.OwnDensity, false);
                string blurb = density == null ? item.Blurb
                    : (item.Blurb + " Average density here: about " + density + ".").TrimStart();
                Anchor a = new Anchor
                {
                    Key = "matter:" + item.Id, Label = item.DisplayName, Blurb = blurb, Level = GraphLevel.Matter,
                    YearsAgo = item.StartYa, EndYearsAgo = Math.Max(0, item.EndYa), Y = y, Rho = rho,
                    Ids = band.Ids, Tier = band.InPath ? 1 : 2
                };
                Anchors.Register(a);
                float priority = band.IsHomeNow ? 46 : band.InPath ? 36 : 16;
                AddItemLabel(ctx, a, new Vector3(u, y, rho), IdRange.Single(band.Id), priority, band.InPath, null, MatterBodiesLayer.StandsIn(item.Id));

                // our home bodies again, out in the fan where they have grown and thinned, with the density of
                // their own region so the gaps between the contours read as orders of magnitude
                if (!band.InPath || !band.Extant || item.StartYa <= 0) continue;
                int fanIndex = band.PathDepth - 1;
                if (fanIndex < 0 || fanIndex >= FanLabelYearsAgo.Length || FanLabelYearsAgo[fanIndex] <= 0) continue;
                double fanYa = Math.Min(0.5 * item.StartYa, FanLabelYearsAgo[fanIndex]);
                float uFan = DeepTime.Arc(fanYa);
                if (uFan <= GraphStyle.HandoffFadeStartArc || uFan >= band.UFull) continue;
                layout.Evaluate(uFan, inner, outer, out _, out _);
                string richDensity = MatterLayout.DensityText(band.OwnDensity, true);
                string fanText = richDensity == null ? a.Label : a.Label + "  <alpha=#99>" + richDensity;
                AddItemLabel(ctx, a, new Vector3(uFan, y, 0.5f * (inner[band.Index] + outer[band.Index])),
                    IdRange.Empty, priority - 4, false, fanText);
            }

            // the whole lineage, for the director
            List<string> names = new List<string>(layout.Path.Count);
            foreach (MatterItem item in layout.Path) names.Add(item.DisplayName);
            Anchors.Register(new Anchor
            {
                Key = "matter:_lineage", Label = "Our cosmic lineage",
                Blurb = "The matter that became us: " + string.Join(", then ", names) + ".",
                Level = GraphLevel.Matter, YearsAgo = root.StartYa, EndYearsAgo = 0, Y = y, Rho = 0,
                Ids = layout.PathIds, Tier = 1
            });
        }

        /// <summary>
        /// A body's or a region's name on the fan: while it is pointed at and up close, not in the views where the body itself stands
        /// (<see cref="MatterBodiesLayer"/> names it). <paramref name="text"/> overrides the anchor's name.
        /// </summary>
        void AddItemLabel(GraphContext ctx, Anchor a, Vector3 data, IdRange ids, float priority, bool main, string text, string[] not = null)
        {
            names.Fine(ctx, new LabelSpec
            {
                Text = text ?? a.Label,
                Data = data,
                Priority = priority,
                SizePx = main ? 15 : 14,
                Color = main ? GraphStyle.Text : Quiet,
                Align = TextAlignmentOptions.Left,
                PixelOffset = new Vector2(6, 8),
                AnchorKey = a.Key,
                HandoffFade = true,
                Ids = ids
            }, not);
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
                        Align = TextAlignmentOptions.Center, PixelOffset = new Vector2(4, -26), AnchorKey = a.Key, Ids = a.Ids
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
                    PixelOffset = ladder ? new Vector2(-10, mark.LabelOffsetY + LadderFoot) : under ? new Vector2(-6, 0) : new Vector2(-2, 17),
                    AnchorKey = a.Key, Ids = a.Ids
                };
                bool shown = EpochViews.TryGetValue(e.Id, out string[] views);
                LabelSpec label = shown ? names.Own(ctx, Label(), views) : null;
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

        /// <summary>Time after the Big Bang for a label, e.g. "10^-36 s", "3 min", "380,000 years".</summary>
        static string SinceBigBang(double years)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double seconds = years * 3.15576e7;
            if (seconds < 0.1) return "10<sup>" + Math.Round(Math.Log10(seconds)).ToString("0", c) + "</sup> s";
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

            envelopeMat = GraphMaterials.Surface(Ground, 1f, GraphMaterials.QueueMatter, false,
                EnvelopeRhoFade, EnvelopeNoiseScale);
            envelopeMat.SetFloat("_EdgeSoft", 0f);
            envelopeMat.SetFloat("_NoiseContrast", 2f);
            // the clock ends at 3 o'clock: matter dissolves before the straight human branch
            GraphMaterials.FadeBeforeHumanBranch(envelopeMat);
            AddMesh("MatterEnvelope", envelope.ToMesh("MatterEnvelope"), envelopeMat);

            fillMat = GraphMaterials.Surface(Ground, 1f, GraphMaterials.QueueMatter, false, 0f, 3f);
            // no edge softening: the density profile is continuous across the halves and the bands already
            fillMat.SetFloat("_EdgeSoft", 0f);
            GraphMaterials.FadeBeforeHumanBranch(fillMat);
            AddMesh("MatterBands", fills.ToMesh("MatterBands"), fillMat);

            lineMat = MoteMaterials.Strands(GraphMaterials.QueueMatter + 1);
            if (lineMat != null)
            {
                lineMat.SetColor("_Color", Strand);
                lineMat.SetFloat("_Flow", 1.1f);
                GraphMaterials.FadeBeforeHumanBranch(lineMat);
                AddMesh("MatterLines", lines.ToMesh("MatterLines"), lineMat);
            }

            Highlighter.SetPersistent("matter", new[] { (Layout.PathIds, LineageGlow) });

            fills = null;
            envelope = null;
            lines = null;
        }

        public override void OnFocus(ViewPreset preset) => names.OnFocus(preset);

        /// <summary>Level of detail: the wide envelope recedes when the camera comes close.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (envelopeMat == null || rig == null) return;
            names.Tick(ctx, rig);

            // emphasis: life-focused views dim the red layer, unless the director points at matter
            float target = 1f;
            GraphRoot root = GraphRoot.Instance;
            if (root != null && root.CurrentPreset != null) target = root.CurrentPreset.MatterEmphasis;
            if (Layout != null && Highlighter.IsHighlighted(Layout.AllIds)) target = 1f;
            float next = emphasis < 0 ? target : Mathf.MoveTowards(emphasis, target, GraphTime.Delta * EmphasisSpeed);

            float t = Mathf.InverseLerp(EnvelopeLodNear, EnvelopeLodFar, rig.Pose.Distance);
            float lod = Mathf.Lerp(EnvelopeAlphaClose, 1f, t * t * (3 - 2 * t));
            if (Mathf.Abs(lod - envelopeLod) < 0.01f && Mathf.Abs(next - emphasis) < 1e-3f) return;
            envelopeLod = lod;
            emphasis = next;
            GraphMaterials.SetAlpha(envelopeMat, lod * emphasis * EnvelopeShare);
            GraphMaterials.SetAlpha(fillMat, emphasis * FillShare);
            // our lineage and the contours dim less: the strands stay readable
            if (lineMat != null) GraphMaterials.SetAlpha(lineMat, Mathf.Lerp(LineEmphasisFloor, 1f, emphasis));
        }

        static Color32 Tint(float alpha) => new Color32(255, 255, 255, (byte)Mathf.Clamp(alpha * 255f, 0, 255));
    }
}
