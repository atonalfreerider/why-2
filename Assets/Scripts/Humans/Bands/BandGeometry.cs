using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Humans.Lives;

namespace Why.Humans.Bands
{
    /// <summary>What the geometry pass learned about one stream: used for its names, its anchor and the crowd in it.</summary>
    public sealed class StreamInfo
    {
        public Civ Civ;

        /// <summary>Largest share of world power (0..1) the stream ever held.</summary>
        public double MaxShare;

        /// <summary>Band center at the stream's first data slice (anchor position, on the band).</summary>
        public float AnchorRho;

        /// <summary>The drawn band, oldest first: clock arc and the two edges (west, east).</summary>
        public float[] U, Lo, Hi;
    }

    /// <summary>Where a war was drawn (used for its anchor and label).</summary>
    public sealed class WarInfo
    {
        public War War;
        public int Id;

        /// <summary>Band center of the first listed stream alive when the war began.</summary>
        public float Rho;
    }

    /// <summary>
    /// Builds the civilization streams of the BLUE layer (worker thread):
    /// <list type="bullet">
    /// <item><see cref="Fill"/> - one band per stream, its width the stream's share of power (Why/Stream draws its outline),
    /// plus the sheet where humans rise out of the life layer;</item>
    /// <item><see cref="Path"/> - our path along the inner edge of the layer, and <see cref="LifePath"/> the green half of the
    /// level jump;</item>
    /// <item><see cref="Links"/> - lineage links from a parent stream to a child that is not its neighbor;</item>
    /// <item><see cref="WarMarks"/> - where a war began and ended in each stream that fought it;</item>
    /// <item><see cref="Gaps"/> - the men it took: a bite out of the stream's outer edge, the men's side.</item>
    /// </list>
    /// All geometry follows <see cref="HumanWorld.TryBand"/> exactly, so other human layers can draw lives inside the same bands.
    /// </summary>
    public sealed class BandGeometry
    {
        /// <summary>Height of the war marks above the bands.</summary>
        public const float WarY = 0.01f;

        // neighbors differ a little in brightness, so two streams side by side stay two
        const float IntensityMin = 0.82f;
        const float IntensityRange = 0.36f;

        // our path (the inner edge of the human layer)
        const float PathAlpha = 0.9f;
        const float PathWidthPx = 1.8f;
        const float PathWidthWorld = 0.0015f;
        const float PathIntensity = 1.5f;
        const double EnvelopeGridYears = 2;
        const int EnvelopeSmoothRadius = 6;      // grid cells, two passes: takes the kinks off hand-overs
        const float EnvelopeMinWidth = 0.02f;    // emerging slivers do not claim the inner edge (rho)

        // the level jump: Homo sapiens rises out of the Hominidae lineage
        const double JumpBaseYearsAgo = 330_000;
        const int JumpSteps = 32;
        const float JumpIntensity = 2.5f;
        const float JumpWidthPx = 2.4f;
        const float JumpWidthWorld = 0.003f;

        // lineage links between streams
        const float LinkY = 0.004f;
        const float LinkLift = 0.03f;
        const float LinkGapFade = 0.6f;       // links spanning long gaps in time are fainter
        const double LinkGapFadeYears = 600;
        const float LinkWidthPx = 1.2f;
        const float LinkWidthWorld = 0.0006f;
        const double MaxLinkGapYears = 1000;

        /// <summary>Pulses on a link per unit of its length (data space): cause runs from the parent to the child.</summary>
        const float LinkPhasePerUnit = 1f;

        // wars: subtle marks whose brightness grows with the death toll (x10 deaths = +WarIntensityPerDecade)
        const float WarAlpha = 0.5f;
        const float WarEndTickAlpha = 0.5f;   // relative to the start tick
        const float WarLineAlpha = 0.35f;     // relative to the start tick
        const float WarTickWidthPx = 1.2f;
        const float WarLineWidthPx = 1.0f;
        const float WarWidthWorld = 0.0004f;
        const float WarIntensityMin = 0.7f;
        const float WarIntensityMax = 1.5f;
        const float WarIntensityPerDecade = 0.3f;

        // the men a war took: a bite as deep as their share of all men, open for as long as they are missed
        const float GapY = 0.001f;
        const float GapLeast = 0.004f;        // a smaller share of the men closes the bite
        const float GapTold = 0.03f;          // and one of this share is told in words, from close by
        const double GapStepMin = 0.5, GapStepGrowth = 0.0025, GapStepOffset = 200;

        public readonly SurfaceMeshBuilder Fill = new SurfaceMeshBuilder();
        public readonly SurfaceMeshBuilder Gaps = new SurfaceMeshBuilder();

        /// <summary>Where each bite is deepest: its rim and the stream's edge there (u, y, rho), and the share of all men who are missing.</summary>
        public readonly List<(Vector3 Rim, Vector3 Edge, float Share)> Missing = new List<(Vector3, Vector3, float)>();
        public readonly LineMeshBuilder Path = new LineMeshBuilder(4_096);
        public readonly LineMeshBuilder LifePath = new LineMeshBuilder(64);
        public readonly LineMeshBuilder Links = new LineMeshBuilder(2_048);
        public readonly LineMeshBuilder WarMarks = new LineMeshBuilder(8_192);
        public readonly List<StreamInfo> Streams = new List<StreamInfo>();
        public readonly List<WarInfo> Wars = new List<WarInfo>();

        readonly HumanWorld world;
        readonly double now;

        // scratch buffers (reused per stream)
        readonly List<StreamSample> samples = new List<StreamSample>(2048);
        readonly List<Vector3> inner = new List<Vector3>(2048);
        readonly List<Vector3> outer = new List<Vector3>(2048);
        readonly List<Color32> colors = new List<Color32>(2048);
        readonly List<LinePoint> pts = new List<LinePoint>(2048);
        readonly List<double> knots = new List<double>(128);

        /// <summary>Our path: the level jump, the inner edge of prehistory, then the inner envelope of history.</summary>
        readonly List<LinePoint> path = new List<LinePoint>(2048);

        // smoothed inner edge of the layer (rho) on a regular grid of years
        double envStart;
        float[] envelope = Array.Empty<float>();

        public BandGeometry(HumanWorld world)
        {
            this.world = world;
            now = world.NowYear;
        }

        /// <summary>Builds everything. Worker thread.</summary>
        /// <param name="demography">demography.json, for how many men each war took in each stream</param>
        public void Build(string demography)
        {
            BuildHumanity();
            for (int i = 0; i < world.Civs.Count; i++)
            {
                Civ c = world.Civs[i];
                if (c != world.Humanity && c.Samples.Count > 0) BuildStream(c);
            }

            BuildEnvelope();
            BuildHistoryPath();
            BuildLinks();
            BuildWars();
            BuildGaps(demography);
        }

        // ------------------------------------------------------------------ prehistory and the level jump

        /// <summary>
        /// Prehistoric humanity: one stream from 300 ka that widens with world population until it opens into the first
        /// civilizations. It rises out of the life layer's inner track (Hominidae): the jump from the green level to the blue.
        /// </summary>
        void BuildHumanity()
        {
            Civ h = world.Humanity;
            double start = h.StartYear, handOff = world.HistomapStartYear;
            StreamSampler.Build(now, start, handOff, false, null, start, double.PositiveInfinity, double.PositiveInfinity, samples);
            StreamInfo info = new StreamInfo { Civ = h, MaxShare = 1, AnchorRho = Center(h, start) };
            AddBand(h, info, 1f);
            BuildJump(h, start, handOff);
        }

        /// <summary>
        /// The level jump and the first part of our path: a connector from the Hominidae track (life layer, rho 0) up to the
        /// inner edge of the new stream, a sheet opening from it to the stream's full width, then the inner edge of prehistory
        /// up to the first civilizations.
        /// </summary>
        void BuildJump(Civ h, double start, double handOff)
        {
            float uTop = DeepTime.Arc(now - start);
            float uBottom = DeepTime.Arc(Math.Max(JumpBaseYearsAgo, now - start + 1));
            if (!world.TryBand(h, start, out float lo, out float hi)) return;

            // the connector leaves the Hominidae track at LifeY tangentially and merges into the inner edge of the human layer
            // at the moment Homo sapiens appears; green fades into blue on the way up
            path.Clear();
            pts.Clear();
            inner.Clear();
            outer.Clear();
            colors.Clear();
            for (int k = 0; k <= JumpSteps; k++)
            {
                float f = k / (float)JumpSteps;
                float e = f * f * (3f - 2f * f);
                Vector3 p = new Vector3(Mathf.Lerp(uBottom, uTop, f), Mathf.Lerp(GraphStyle.LifeY, GraphStyle.HumansY, e), lo);
                path.Add(new LinePoint(p, Tint(e), JumpWidthPx, JumpWidthWorld, JumpIntensity));
                pts.Add(new LinePoint(p, Tint(1f - e), JumpWidthPx, JumpWidthWorld, JumpIntensity));

                // the sheet opens from the lineage to the full width of the new stream
                inner.Add(p);
                outer.Add(new Vector3(p.x, p.y, lo + (hi - lo) * Mathf.Pow(e, 1.3f)));
                colors.Add(Tint(e));
            }

            Fill.AddBand(inner, outer, colors, GraphIds.Civ(h.Index));
            LifePath.AddPolyline(pts, CivBandsLayer.LineageId, 1f);

            StreamSampler.Build(now, start, handOff, false, null, start, double.PositiveInfinity, double.PositiveInfinity, samples);
            for (int i = 1; i < samples.Count; i++)
            {
                if (world.TryBand(h, samples[i].Year, out float l, out float _)) AddPath(samples[i].U, l);
            }
        }

        // ------------------------------------------------------------------ civilization streams

        void BuildStream(Civ c)
        {
            (double start, double end) = world.Span(c);
            List<Civ.Sample> data = c.Samples;
            double first = data[0].Year, last = data[data.Count - 1].Year;
            knots.Clear();
            for (int i = 0; i < data.Count; i++) knots.Add(data[i].Year);
            StreamSampler.Build(now, start, c.Extant ? last : end, c.Extant, knots, first,
                c.Extant ? double.PositiveInfinity : last, StreamSampler.MaxYearStep, samples);
            StreamInfo info = new StreamInfo { Civ = c, AnchorRho = Center(c, c.StartYear) };
            foreach (Civ.Sample s in data) info.MaxShare = Math.Max(info.MaxShare, s.Width / HumanWorld.TotalUnits);
            AddBand(c, info, IntensityMin + IntensityRange * Frac(c.Index * 0.618034f));
        }

        /// <summary>One stream's band through <see cref="samples"/>.</summary>
        void AddBand(Civ c, StreamInfo info, float intensity)
        {
            inner.Clear();
            outer.Clear();
            colors.Clear();
            colors.Add(Tint(1));
            foreach (StreamSample s in samples)
            {
                if (!world.TryBand(c, s.Year, out float lo, out float hi)) continue;
                inner.Add(new Vector3(s.U, GraphStyle.HumansY, lo));
                outer.Add(new Vector3(s.U, GraphStyle.HumansY, hi));
            }

            Fill.AddBand(inner, outer, colors, GraphIds.Civ(c.Index), intensity);
            int n = inner.Count;
            info.U = new float[n];
            info.Lo = new float[n];
            info.Hi = new float[n];
            for (int i = 0; i < n; i++)
            {
                info.U[i] = inner[i].x;
                info.Lo[i] = inner[i].z;
                info.Hi[i] = outer[i].z;
            }

            Streams.Add(info);
        }

        // ------------------------------------------------------------------ our path

        void AddPath(float u, float rho) => path.Add(new LinePoint(new Vector3(u, GraphStyle.HumansY, rho), Tint(PathAlpha),
            PathWidthPx, PathWidthWorld, PathIntensity));

        /// <summary>
        /// The inner envelope of the human layer: the inner edge of the westernmost (most relevant) stream at each moment.
        /// Hand-overs between streams follow HumanWorld's emergence; a light smoothing takes the remaining kinks off.
        /// </summary>
        void BuildEnvelope()
        {
            envStart = world.HistomapStartYear;
            int n = Math.Max(2, (int)Math.Ceiling((now - envStart) / EnvelopeGridYears) + 1);
            float[] env = new float[n];
            float carry = 0;
            for (int i = 0; i < n; i++)
            {
                double year = Math.Min(envStart + i * EnvelopeGridYears, now);
                float min = float.NaN;
                foreach (Civ c in world.Civs)
                {
                    if (c == world.Humanity || !world.TryBand(c, year, out float lo, out float hi) || hi - lo < EnvelopeMinWidth) continue;
                    if (float.IsNaN(min) || lo < min) min = lo;
                }

                // a moment without any stream (a gap in the digitization) keeps its neighbor's edge
                if (!float.IsNaN(min)) carry = min;
                env[i] = carry;
            }

            envelope = BoxSmooth(BoxSmooth(env, EnvelopeSmoothRadius), EnvelopeSmoothRadius);
        }

        float InnerEdge(double year)
        {
            double x = Math.Min(Math.Max((year - envStart) / EnvelopeGridYears, 0), envelope.Length - 1.001);
            int i = (int)x;
            return Mathf.Lerp(envelope[i], envelope[i + 1], (float)(x - i));
        }

        /// <summary>
        /// Our path from the first civilizations to the present moment, appended to the level jump and the prehistoric inner
        /// edge so the whole path from the tree of life to now is one continuous line.
        /// </summary>
        void BuildHistoryPath()
        {
            double gridEnd = envStart + (envelope.Length - 1) * EnvelopeGridYears - 3;
            StreamSampler.Build(now, envStart, Math.Min(gridEnd, now - 3), true, null, envStart, double.PositiveInfinity,
                StreamSampler.MaxYearStep, samples);

            // the prehistoric part ends at the hand-over, where the history part begins
            float lastU = path.Count > 0 ? path[path.Count - 1].Data.x : float.MaxValue;
            foreach (StreamSample s in samples)
            {
                if (s.U < lastU) AddPath(s.U, InnerEdge(s.Year));
            }

            Path.AddPolyline(path, CivBandsLayer.LineageId, 1f);
        }

        // ------------------------------------------------------------------ lineage links

        /// <summary>
        /// A stream slides out of its first parent where the two are neighbors (<see cref="StreamLayout.Leaves"/>); every other
        /// parent gets a thin curved link from its band to the child's first full-width moment, so causes that are not
        /// neighbors (a second parent, or a parent that ended generations earlier) stay visible.
        /// </summary>
        void BuildLinks()
        {
            foreach (Civ c in world.Civs)
            {
                if (c == world.Humanity || c.Samples.Count == 0 || c.Parents == null || c.Parents.Length == 0) continue;
                double first = c.Samples[0].Year, emerge = first - HumanWorld.EmergeYears;
                if (!world.TryBand(c, first, out float clo, out float chi)) continue;
                Civ direct = world.Layout?.Leaves(c);
                foreach (string pid in c.Parents)
                {
                    if (pid == null || !world.ById.TryGetValue(pid, out Civ p) || p == c || p == direct || p.Samples.Count == 0) continue;
                    double lastOfParent = p.Extant ? double.PositiveInfinity : p.Samples[p.Samples.Count - 1].Year;
                    double from = Math.Max(emerge, p.Samples[0].Year);
                    if (from >= first) continue; // the parent begins after the child: no causal link
                    if (lastOfParent < from) from = lastOfParent;
                    double gap = first - from;
                    if (gap > MaxLinkGapYears) continue;
                    float fade = 1f - LinkGapFade * Mathf.Clamp01((float)(gap / LinkGapFadeYears));
                    AddLink(from, Center(p, from), first, 0.5f * (clo + chi), fade, GraphIds.Civ(c.Index));
                }
            }
        }

        void AddLink(double from, float rhoFrom, double to, float rhoTo, float alpha, int id)
        {
            double gap = to - from;
            int n = Mathf.Clamp(Mathf.CeilToInt((float)(gap / 2)), 24, 96);
            pts.Clear();
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n;
                float e = f * f * (3f - 2f * f);
                float y = GraphStyle.HumansY + LinkY + LinkLift * Mathf.Sin(Mathf.PI * f);
                pts.Add(new LinePoint(new Vector3(DeepTime.Arc(now - from - gap * f), y, Mathf.Lerp(rhoFrom, rhoTo, e)),
                    Tint(alpha * Mathf.Min(1f, 6f * Mathf.Min(f, 1f - f) + 0.15f)), LinkWidthPx, LinkWidthWorld));
            }

            Links.AddFlowPath(pts, id, LinkPhasePerUnit, Frac(id * 0.137f));
        }

        // ------------------------------------------------------------------ wars

        /// <summary>
        /// Each war scars the streams that fought it: a tick across the band where it began (and ended) and a thin line along
        /// the band through its span. Brightness grows with deaths.
        /// </summary>
        void BuildWars()
        {
            for (int k = 0; k < world.Wars.Count; k++)
            {
                War war = world.Wars[k];
                if (war == null || string.IsNullOrEmpty(war.id)) continue;
                int id = CivBandsLayer.WarId(k);
                double start = war.startYear, end = Math.Max(war.endYear, war.startYear);
                float intensity = Mathf.Clamp(
                    WarIntensityMin + WarIntensityPerDecade * (float)Math.Log10(Math.Max(war.deaths, 1e4) / 1e4),
                    WarIntensityMin, WarIntensityMax);
                WarInfo info = new WarInfo { War = war, Id = id, Rho = float.NaN };

                foreach (string cid in war.civs ?? Array.Empty<string>())
                {
                    if (cid == null || !world.ById.TryGetValue(cid, out Civ c)) continue;
                    (double cs, double ce) = world.Span(c);
                    double a = Math.Max(start, cs), b = Math.Min(end, ce);
                    if (a > b) continue;
                    if (float.IsNaN(info.Rho) && world.TryBand(c, start, out float slo, out float shi))
                    {
                        info.Rho = 0.5f * (slo + shi);
                    }

                    AddWarMark(c, a, b, id, intensity);
                }

                if (float.IsNaN(info.Rho))
                {
                    // nobody listed was alive at the start: fall back to the first one alive during the war
                    foreach (string cid in war.civs ?? Array.Empty<string>())
                    {
                        if (cid == null || !world.ById.TryGetValue(cid, out Civ c)) continue;
                        (double cs, double ce) = world.Span(c);
                        double a = Math.Max(start, cs);
                        if (a <= Math.Min(end, ce))
                        {
                            info.Rho = Center(c, a);
                            break;
                        }
                    }
                }

                if (float.IsNaN(info.Rho)) info.Rho = 0.5f * world.LayerWidth(start);
                Wars.Add(info);
            }
        }

        void AddWarMark(Civ c, double a, double b, int id, float intensity)
        {
            float y = GraphStyle.HumansY + WarY;
            AddWarTick(c, a, y, WarAlpha, id, intensity);
            if (b - a < 1) return;
            AddWarTick(c, b, y, WarEndTickAlpha * WarAlpha, id, intensity);

            // through the span: a center line, sampled like the stream itself
            knots.Clear();
            foreach (Civ.Sample s in c.Samples) knots.Add(s.Year);
            double first = c.Samples[0].Year, last = c.Samples[c.Samples.Count - 1].Year;
            StreamSampler.Build(now, a, b, false, knots, first, c.Extant ? double.PositiveInfinity : last,
                StreamSampler.MaxYearStep, samples);
            pts.Clear();
            foreach (StreamSample s in samples)
            {
                if (!world.TryBand(c, s.Year, out float l, out float h)) continue;
                pts.Add(new LinePoint(new Vector3(s.U, y, 0.5f * (l + h)), Tint(WarLineAlpha * WarAlpha), WarLineWidthPx,
                    WarWidthWorld, intensity));
            }

            WarMarks.AddPolyline(pts, id);
        }

        /// <summary>A short tick across a stream at one moment (skipped where the stream has no width yet).</summary>
        void AddWarTick(Civ c, double year, float y, float alpha, int id, float intensity)
        {
            if (!world.TryBand(c, year, out float lo, out float hi) || hi - lo < 1e-5f) return;
            float u = DeepTime.Arc(now - year);
            WarMarks.AddSegment(new Vector3(u, y, lo), new Vector3(u, y, hi), Tint(alpha), WarTickWidthPx, WarWidthWorld, id,
                intensity);
        }

        // ------------------------------------------------------------------ helpers

        float Center(Civ c, double year) => world.TryBand(c, year, out float lo, out float hi) ? 0.5f * (lo + hi) : 0f;

        /// <summary>Moving average over [i - radius, i + radius], replicating the end values.</summary>
        static float[] BoxSmooth(float[] src, int radius)
        {
            int n = src.Length;
            float[] dst = new float[n];
            for (int i = 0; i < n; i++)
            {
                float sum = 0;
                for (int j = -radius; j <= radius; j++) sum += src[Mathf.Clamp(i + j, 0, n - 1)];
                dst[i] = sum / (2 * radius + 1);
            }

            return dst;
        }

        static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>
        /// The men a war took out of a stream, to scale: a bite out of its outer edge, which is the men's side, as deep as their share
        /// of all men there (<see cref="CivWars.MaleFactor"/>). It opens as the war goes on and closes as those who fought it grow old.
        /// The lives themselves run no farther out than its rim (<see cref="CivEnvelope"/>).
        /// </summary>
        void BuildGaps(string demography)
        {
            Dictionary<string, Dictionary<string, double>> byCiv = CivWars.ParseOverrides(demography);
            colors.Clear();
            colors.Add(Tint(1));
            foreach (Civ c in world.Civs)
            {
                if (c == world.Humanity || c.Samples.Count == 0) continue;
                CivWars wars = CivWars.For(world, c, byCiv);
                if (wars.Wars.Count == 0) continue;
                knots.Clear();
                foreach (WarExposure w in wars.Wars)
                {
                    knots.Add(w.Start);
                    knots.Add(w.End);
                }

                knots.Sort();
                (double start, double end) = world.Span(c);
                end = Math.Min(end, now);
                inner.Clear();
                outer.Clear();
                int next = 0;
                for (double year = Math.Max(start, knots[0]); year <= end;)
                {
                    float missing = 1f - wars.MaleFactor(year);
                    bool there = world.TryBand(c, year, out float lo, out float hi);
                    if (missing <= GapLeast && inner.Count == 1 || !there) EndGap(c);
                    if (there)
                    {
                        float u = DeepTime.Arc(now - year);
                        outer.Add(new Vector3(u, GraphStyle.HumansY + GapY, hi));
                        inner.Add(new Vector3(u, GraphStyle.HumansY + GapY, hi - missing * 0.5f * (hi - lo)));
                        if (missing > deepest.Share) deepest = (inner[inner.Count - 1], outer[outer.Count - 1], missing);
                        // the moment it has closed ends it (and may be the one the next begins from)
                        if (missing <= GapLeast && inner.Count > 1)
                        {
                            Vector3 rim = inner[inner.Count - 1], edge = outer[outer.Count - 1];
                            EndGap(c);
                            inner.Add(rim);
                            outer.Add(edge);
                        }
                    }

                    while (next < knots.Count && knots[next] <= year) next++;
                    double then = year + Math.Max(GapStepMin, GapStepGrowth * (now - year + GapStepOffset));
                    then = next < knots.Count ? Math.Min(then, knots[next]) : then;
                    if (year < end && then > end) then = end;
                    year = then;
                }

                EndGap(c);
            }
        }

        (Vector3 Rim, Vector3 Edge, float Share) deepest;

        void EndGap(Civ c)
        {
            if (inner.Count > 1)
            {
                Gaps.AddBand(inner, outer, colors, GraphIds.Civ(c.Index));
                if (deepest.Share >= GapTold) Missing.Add(deepest);
            }

            deepest = default;
            inner.Clear();
            outer.Clear();
        }

        static Color32 Tint(float alpha) => new Color32(255, 255, 255, (byte)Mathf.Clamp(alpha * 255f, 0, 255));
    }
}
