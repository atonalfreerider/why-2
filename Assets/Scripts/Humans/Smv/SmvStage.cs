using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Director;
using Why.Humans.Bands;
using Why.Humans.Lives;
using Debug = UnityEngine.Debug;

namespace Why.Humans.Smv
{
    /// <summary>
    /// Women and men of the United States from 1950 to now, on two bands that stand one behind the other: women near, men far,
    /// each on a base line of its own with a clear gap between them. Every line is a life of <see cref="SmvSimulation"/>; its
    /// height is its modeled social market value. From afar a few lives are lines, and every life is a point that lives it again
    /// and again; more of them become lines as the camera comes closer. One life of each sex is picked out in white, the one
    /// nearest the average, so the others can be read by it; the famous Americans of the time are named where they were born.
    /// <para>While the tour speaks of the stream or of generations the same lines lie down into the stream they come from, where the lives of
    /// highest value run nearest the middle, couples run side by side and children leave their mothers' lines.</para>
    /// <para>The bands lean back so that they face the view's own camera: heights are true there, and equal for both.</para>
    /// </summary>
    public sealed partial class SmvStage : GraphLayer
    {
        const string PresetId = "smv", LodContext = "United States 1950 - now";

        /// <summary>The first year on the bands.</summary>
        const double EraStart = 1949.2;

        /// <summary>The points kept of each life, and those of a line that can be followed by eye and of one that is one of thousands.</summary>
        const int Steps = 96, LineSteps = 191, FineSteps = 48;

        /// <summary>The simulation's sudden steps (coming of age, a marriage) are drawn as slopes this many years wide on each side.</summary>
        const double SmoothYears = 2.1;

        /// <summary>World units a value of 10 rises over the base line, and the rho of the two base lines.</summary>
        const float Rise = 2.0f, WomenRho = 0.1f, MenRho = 0.7875f;

        /// <summary>Where the stream's middle runs while the lines lie in it (rho).</summary>
        const float StreamRho = 0.475f;

        /// <summary>Childhood is outside the market: a line comes up from the base line between these ages.</summary>
        const float GrowsFrom = 15f, GrownAt = 20f;

        /// <summary>The two lives picked out were born in these years: they come of age, peak and grow old inside the view.</summary>
        const double FollowedFrom = 1953, FollowedTo = 1958;

        const int OldestAge = 100;

        /// <summary>Of the lines shown from afar every so manieth is drawn at the view's own distance: few enough to follow one.</summary>
        const int FewStride = 3;

        /// <summary>Pixels per world unit from which the rest of the lines shown from afar come in, and then all lines.</summary>
        const float MoreFromPx = 185f, MoreFullPx = 240f, FineFromPx = 280f, FineFullPx = 380f;

        /// <summary>Calendar years the points of light live through in a second.</summary>
        const float YearsPerSecond = 7f;

        /// <summary>How strong the white line of a followed life is where it lies on the base line (1 where it stands high).</summary>
        const float LowStrength = 0.3f;

        /// <summary>The stop of the tour that speaks of the middle between women and men: it needs the lines in the stream.</summary>
        const string MiddleStop = "smv_scale";

        /// <summary>Where "Women" and "Men" stand in the stream, between its middle (0) and its edge (1): clear of the arrow's ring over it.</summary>
        const float SideInStream = 0.25f;

        const float SideSize = 22f, NoteSize = 15f;

        /// <summary>How far under its base line "Women" or "Men" stands on a tall screen (px at 1080p).</summary>
        const float TallSideDrop = 19f;

        /// <summary>Where the note about a typical life may stand if the screen ends before it does.</summary>
        static readonly Vector2[] NoteFallbacks = { new Vector2(-190, 18), new Vector2(-330, 18) };

        /// <summary>The same on a tall screen for a note of two lines: under its peak too, where the tour's arrow and caption take
        /// the places over it.</summary>
        static readonly Vector2[] TallNoteFallbacks = { new Vector2(-190, 18), new Vector2(-330, 18), new Vector2(-100, -36) };

        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), FoldId = Shader.PropertyToID("_Fold"), PxId = Shader.PropertyToID("_Px");
        static readonly VertexAttributeDescriptor[] Layout = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3) };
        static readonly Color Plate = new Color(0.008f, 0.016f, 0.05f, 0.8f);

        public override int Order => 42;

        SmvPopulation population;
        SmvSimulation sim;
        Color[] table;
        List<SmvPerson> rows;
        int fewRows, coarseRows;
        float leanY, leanRho, middle;
        readonly List<FamousLife> white = new List<FamousLife>();
        readonly LineMeshBuilder ground = new LineMeshBuilder(256);
        FamousLives famous;

        // the life whose value is integrated: its values, and their first and second integral at every step
        SmvPerson integrated;
        double[] values = new double[0], once, twice;

        Material lines, points, moreLines, fineLines, groundMaterial;
        MeshRenderer linesRenderer, pointsRenderer, moreRenderer, fineRenderer, groundRenderer, famousRenderer;
        LabelSpec heightNote, tallHeightNote, womanNote, tallWomanNote;
        readonly List<LabelSpec> sides = new List<LabelSpec>(), typical = new List<LabelSpec>(), generations = new List<LabelSpec>();
        readonly List<IdRange> generationIds = new List<IdRange>();
        float alpha = -1, fold = 1, more, fine;
        int labelled = -1;
        string arrowAt;
        bool published, handheld, labelledTall;

        void Awake() => handheld = SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx)
        {
            population = ctx.Shared<SmvPopulation>(SmvPopulation.SharedKey);
            ViewPreset view = ViewPresets.Get(PresetId);
            if (population == null || view == null) return;
            Stopwatch sw = Stopwatch.StartNew();
            sim = population.Sim;
            float pitch = view.Pitch * Mathf.Deg2Rad;
            leanY = Rise * Mathf.Cos(pitch) / view.YScale;
            leanRho = Rise * Mathf.Sin(pitch) / view.RhoScale;
            BuildTable();
            float[] women = Average(false), men = Average(true);
            int womanPeak = Peak(women), manPeak = Peak(men);
            SmvPerson woman = Nearest(false, women, womanPeak), man = Nearest(true, men, manPeak);
            Follow(woman, womanPeak);
            Follow(man, manPeak);
            AddFamous(ctx);
            famous = new FamousLives(white, ctx.Labels, 2, 0.5f, 3);
            // no man's name lies on the lines of the women below: on the upper half of their part
            famous.Bar = new[] { On(true, EraStart, 0.5f), On(true, sim.NowYear, 0.5f), On(true, sim.NowYear, 0.9f), On(true, EraStart, 0.9f) };
            BuildGround();
            AddLabels(ctx, woman, womanPeak, man, manPeak);
            HumanWorld world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            if (world != null) AddGenerations(ctx, world);
            Debug.Log($"[Why] SmvStage.Prepare {sw.ElapsedMilliseconds} ms ({rows.Count} lives, {fewRows} and {coarseRows} from afar; typical peak: women {womanPeak}, " +
                      $"men {manPeak}; middle rho {middle:0.000}, half width {sim.Envelope[sim.StepAt(1950)]:0.000} to {sim.Envelope[sim.StepCount - 1]:0.000}; {white.Count} white)");
        }

        /// <summary>The data-space place of a value (0..1) over the base line of a band.</summary>
        Vector3 On(bool woman, double year, float value) =>
            new Vector3(population.U(year), GraphStyle.HumansY + leanY * value, (woman ? WomenRho : MenRho) + leanRho * value);

        /// <summary>The rho a place across the stream is drawn at while the lines lie in it.</summary>
        float InStream(float rho) => StreamRho + rho - middle;

        /// <summary>A person's value (0..1) at a year, between the simulation's quarter-year steps.</summary>
        float ValueAt(SmvPerson p, double year) => (Sample(sim.SampleY, p, year) - GraphStyle.HumansY) / GraphStyle.SmvHeight;

        float Sample(float[] samples, SmvPerson p, double year)
        {
            float k = Mathf.Clamp((float)((year - sim.StartTime) / SmvSimulation.Step), p.FirstStep, p.LastStep);
            int i = Math.Min((int)k, p.LastStep), j = Math.Min(i + 1, p.LastStep);
            return Mathf.Lerp(samples[p.SampleOffset + i - p.FirstStep], samples[p.SampleOffset + j - p.FirstStep], k - i);
        }

        /// <summary>0: a line at the view's own distance; 1: one a step closer; 2: one from near.</summary>
        static int TierOf(SmvPerson p) => !SmvGeometry.InCoarseTier(p) ? 2 : p.SexIndex % (SmvGeometry.CoarseStride * FewStride) == 0 ? 0 : 1;

        /// <summary>Every life of the era in even steps, one row each: the lives shown from farthest first.</summary>
        void BuildTable()
        {
            rows = new List<SmvPerson>(sim.People.Count);
            for (int tier = 0; tier < (handheld ? 2 : 3); tier++)
            {
                foreach (SmvPerson p in sim.People)
                {
                    if (p.SampleCount > 4 && TierOf(p) == tier && Math.Min(p.Death, sim.NowYear) - Math.Max(p.Enter, EraStart) > 1) rows.Add(p);
                }

                if (tier == 0) fewRows = rows.Count;
                if (tier == 1) coarseRows = rows.Count;
            }

            table = new Color[rows.Count * Steps];
            for (int r = 0; r < rows.Count; r++)
            {
                SmvPerson p = rows[r];
                double from = Math.Max(p.Enter, EraStart), to = Math.Min(p.Death, sim.NowYear);
                for (int k = 0; k < Steps; k++)
                {
                    double year = from + (to - from) * k / (Steps - 1);
                    // how much of a child in eighths goes with the value, which stays under 1
                    float child = Mathf.Round(8 * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(GrowsFrom, GrownAt, (float)(year - p.Birth)))));
                    table[r * Steps + k] = new Color(population.U(year), (float)Math.Max(sim.NowYear - year, 0),
                        2 * child + Mathf.Clamp(Smooth(p, year), 0.001f, 1f), Sample(sim.SampleRho, p, year));
                }
            }

            int first = sim.StepAt(EraStart), last = sim.StepCount - 1;
            for (int k = first; k <= last; k++) middle += sim.Center[k] / (last - first + 1);
        }

        /// <summary>The average value of a sex at every age, over all the people simulated.</summary>
        float[] Average(bool male)
        {
            float[] sum = new float[OldestAge], count = new float[OldestAge];
            foreach (SmvPerson p in sim.People)
            {
                if (p.Male != male) continue;
                for (int k = p.FirstStep; k <= p.LastStep; k += 4)
                {
                    int age = (int)(sim.TimeOf(k) - p.Birth);
                    if (age < SmvModel.AdultAge || age >= OldestAge) continue;
                    sum[age] += (sim.SampleY[p.SampleOffset + k - p.FirstStep] - GraphStyle.HumansY) / GraphStyle.SmvHeight;
                    count[age]++;
                }
            }

            for (int a = 0; a < OldestAge; a++) sum[a] /= Mathf.Max(count[a], 1);
            return sum;
        }

        static int Peak(float[] average)
        {
            int peak = (int)SmvModel.AdultAge;
            for (int a = peak; a < 70; a++)
            {
                if (average[a] > average[peak]) peak = a;
            }

            return peak;
        }

        /// <summary>The parent of the followed years whose life runs nearest the average of the sex, and peaks when it does.</summary>
        SmvPerson Nearest(bool male, float[] average, int peak)
        {
            SmvPerson best = null;
            float least = float.MaxValue;
            foreach (SmvPerson p in sim.People)
            {
                if (p.Male != male || p.Immigrant || p.Children == 0 || p.Birth < FollowedFrom || p.Birth > FollowedTo || p.LastStep < sim.StepCount - 1) continue;
                float cost = 0;
                for (int a = (int)SmvModel.AdultAge; a < 66; a++)
                {
                    float d = ValueAt(p, p.Birth + a + 0.5) - average[a];
                    cost += d * d;
                }

                if (cost >= least) continue;
                least = cost;
                best = p;
            }

            return best;
        }

        /// <summary>A person's value about a year: up from the base line as a child grows up, and without the simulation's sudden steps.</summary>
        float Smooth(SmvPerson p, double year)
        {
            float age = (float)(year - p.Birth), child = (SmvModel.Height(0, Mathf.Min(age, SmvModel.AdultAge - 0.01f)) - GraphStyle.HumansY) / GraphStyle.SmvHeight;
            float grown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(GrowsFrom, GrownAt, age));
            if (grown <= 0) return child;
            if (integrated != p) Integrate(p);
            double k = (year - sim.StartTime) / SmvSimulation.Step - p.FirstStep;
            const double h = SmoothYears / SmvSimulation.Step;
            return Mathf.Lerp(child, (float)((TwiceAt(k + h) - 2 * TwiceAt(k) + TwiceAt(k - h)) / (h * h)), grown);
        }

        /// <summary>
        /// Integrates a person's value over time, twice: the second difference of that is the average about any moment, nearer
        /// years counting more, without a step anywhere.
        /// </summary>
        void Integrate(SmvPerson p)
        {
            integrated = p;
            int n = p.SampleCount;
            if (values.Length < n)
            {
                values = new double[n];
                once = new double[n];
                twice = new double[n];
            }

            for (int i = 0; i < n; i++)
            {
                values[i] = (sim.SampleY[p.SampleOffset + i] - GraphStyle.HumansY) / GraphStyle.SmvHeight;
                if (i == 0) continue;
                once[i] = once[i - 1] + 0.5 * (values[i - 1] + values[i]);
                twice[i] = twice[i - 1] + once[i - 1] + values[i - 1] / 2 + (values[i] - values[i - 1]) / 6;
            }
        }

        /// <summary>The twice integrated value at a step; before its first and after its last sample a value stays as it is there.</summary>
        double TwiceAt(double k)
        {
            int last = integrated.SampleCount - 1;
            if (k <= 0) return 0.5 * values[0] * k * k;
            int i = Math.Min((int)k, last);
            double f = k - i, slope = i < last ? values[i + 1] - values[i] : 0;
            return twice[i] + f * (once[i] + f * (0.5 * values[i] + f * slope / 6));
        }

        /// <summary>The year a followed life stands highest, about the age its sex does.</summary>
        double Top(SmvPerson p, int peak)
        {
            double top = p.Birth + peak + 0.5;
            for (double year = top - 1; year <= top + 1; year += 0.1)
            {
                if (Smooth(p, year) > Smooth(p, top)) top = year;
            }

            return top;
        }

        void Follow(SmvPerson p, int peak)
        {
            if (p == null) return;
            float topAlong = (float)((Top(p, peak) - p.Birth) / (sim.NowYear - p.Birth));
            FamousLife life = Life(null, population.Id(p), !p.Male, false, p.Birth, sim.NowYear, 11f, year => Smooth(p, year), new[] { topAlong });
            life.Strength = new float[FigureLines.Steps];
            for (int k = 0; k < FigureLines.Steps; k++)
            {
                // where the life lies on the base line it steps back into it
                float value = Smooth(p, p.Birth + (sim.NowYear - p.Birth) * k / (FigureLines.Steps - 1));
                life.Strength[k] = Mathf.Lerp(LowStrength, 1, Mathf.SmoothStep(0, 1, value / 0.12f));
            }

            white.Add(life);
        }

        FamousLife Life(FamousLife of, int id, bool woman, bool ended, double born, double end, float prominence, Func<double, float> value, float[] marks)
        {
            FamousLife life = new FamousLife
            {
                Id = of?.Id, Name = of?.Name, Role = of?.Role, Years = of?.Years, Blurb = of?.Blurb, HighlightId = id, Row = white.Count, Tier = 1,
                Woman = woman, Ended = ended, Prominence = prominence, Born = born, End = end, Marks = marks, Followed = of == null,
                BornHere = born > EraStart, Points = new Vector3[FigureLines.Steps], YearsAgo = new float[FigureLines.Steps]
            };
            double from = Math.Max(born, EraStart);
            for (int k = 0; k < FigureLines.Steps; k++)
            {
                double year = from + (end - from) * k / (FigureLines.Steps - 1);
                life.Points[k] = On(woman, year, value(year));
                life.YearsAgo[k] = (float)Math.Max(sim.NowYear - year, 0);
            }

            return life;
        }

        /// <summary>The famous Americans who lived in these years, on the same bands, at the height the streams give them.</summary>
        void AddFamous(GraphContext ctx)
        {
            List<FamousLife> all = ctx.Shared<List<FamousLife>>(FamousLives.SharedKey);
            if (all == null) return;
            int first = GraphIds.Figure(population.CivIndex, 0), last = GraphIds.Lifeline(population.CivIndex, 0) - 1;
            foreach (FamousLife of in all)
            {
                if (of.HighlightId < first || of.HighlightId > last || of.End < EraStart + 2) continue;
                float Value(double year)
                {
                    float t = Mathf.Clamp01((float)((year - of.Born) / (of.End - of.Born))) * (FigureLines.Steps - 1);
                    int k = Math.Min((int)t, FigureLines.Steps - 2);
                    return (Mathf.Lerp(of.Points[k].y, of.Points[k + 1].y, t - k) - GraphStyle.HumansY) / GraphStyle.SmvHeight;
                }

                FamousLife life = Life(of, of.HighlightId, of.Woman, of.Ended, of.Born, of.End, of.Prominence, Value, null);
                life.Label = new LabelSpec
                {
                    Text = of.Label.Text, Data = life.Points[0], Priority = of.Label.Priority, Rank = of.Prominence, SizePx = 15, Color = of.Label.Color,
                    Align = TextAlignmentOptions.Left, PixelOffset = FigureLines.NameOffset, AnchorKey = of.Label.AnchorKey, Ids = of.Label.Ids, Hidden = true
                };
                if (!Xr.XrSession.Active) life.Label.OnClick = () => of.Label.OnClick?.Invoke();
                ctx.Labels?.Add(life.Label);
                white.Add(life);
            }
        }

        /// <summary>The two base lines, and at their beginning the measure of the height.</summary>
        void BuildGround()
        {
            Color32 blue = new Color(0.24f, 0.46f, 1f, 0.8f), measure = new Color(0.62f, 0.68f, 0.82f, 0.75f);
            for (int side = 0; side < 2; side++)
            {
                bool woman = side == 0;
                List<Vector3> basis = new List<Vector3>();
                for (double year = EraStart; year < sim.NowYear; year += 1) basis.Add(On(woman, year, 0));
                basis.Add(On(woman, sim.NowYear, 0));
                ground.AddPolyline(basis, blue, 1.4f, 0, GraphIds.None);
                Vector3 tip = On(woman, EraStart, 1f);
                ground.AddSegment(On(woman, EraStart, 0), tip, measure, 1.2f, 0, GraphIds.None, 1f);
                ground.AddSegment(On(woman, EraStart + 0.5, 0.95f), tip, measure, 1.2f, 0, GraphIds.None, 1f);
                ground.AddSegment(On(woman, EraStart - 0.5, 0.95f), tip, measure, 1.2f, 0, GraphIds.None, 1f);
            }
        }

        void AddLabels(GraphContext ctx, SmvPerson woman, int womanPeak, SmvPerson man, int manPeak)
        {
            LabelSpec Add(LabelSpec spec)
            {
                spec.Hidden = true;
                spec.Undimmed = true;
                ctx.Labels?.Add(spec);
                return spec;
            }

            // women before men, the beginning before the end, and then the same for a tall screen, which has no room beside
            // the bands: ShowLabels counts on this order
            for (int i = 0; i < 8; i++)
            {
                bool begins = i % 2 == 0, tall = i >= 4;
                sides.Add(Add(new LabelSpec
                {
                    Text = i % 4 < 2 ? "Women" : "Men", Priority = 95, SizePx = SideSize, Color = Color.white, AnchorKey = "smv:us",
                    Align = begins != tall ? TextAlignmentOptions.Right : TextAlignmentOptions.Left,
                    PixelOffset = new Vector2(tall ? 0 : begins ? -16 : 14, 0)
                }));
            }

            // at the upper band, where reading begins
            LabelSpec Height(string text, float at, TextAlignmentOptions align, Vector2 offset) => Add(new LabelSpec
            {
                Text = text, Data = On(false, EraStart, at), Priority = 94, SizePx = NoteSize, Color = new Color(0.92f, 0.95f, 1f), Align = align,
                PixelOffset = offset, AnchorKey = "smv:us"
            });
            // every line here is a woman's or a man's by the data, and its height the model's curve for that; a famous life has its own years
            heightNote = Height("Height: how much\nothers seek them out,\nby the model's curve for\na woman or man of that\nage. A famous life is\nhigh in its own years", 0.80f,
                TextAlignmentOptions.Right, new Vector2(-16, 0));
            tallHeightNote = Height("Height: how much others seek them out, by\nthe model's curve for a woman or man of that\nage. A famous life is high in its own years", 1f,
                TextAlignmentOptions.Left, new Vector2(0, 36));
            CultureInfo c = CultureInfo.InvariantCulture;
            void Typical(SmvPerson p, int peak, string word)
            {
                if (p == null) return;
                double year = Top(p, peak);
                typical.Add(Add(new LabelSpec
                {
                    Text = $"A typical {word} is most sought after at {peak.ToString(c)}, in this model", Data = On(!p.Male, year, Smooth(p, year)), Priority = 93,
                    SizePx = NoteSize + 1, Color = Color.white, Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(10, 18), Plate = Plate,
                    Fallbacks = NoteFallbacks, AnchorKey = "smv:us"
                }));
            }

            Typical(woman, womanPeak, "woman");
            if (woman != null)
            {
                // on a tall screen one line is wider than the room beside the arrow: it gets one of its own, of two
                womanNote = typical[typical.Count - 1];
                Typical(woman, womanPeak, "woman");
                tallWomanNote = typical[typical.Count - 1];
                tallWomanNote.Text = tallWomanNote.Text.Replace(" at ", "\nat ");
                tallWomanNote.Fallbacks = TallNoteFallbacks;
                typical.Remove(womanNote);
                typical.Remove(tallWomanNote);
            }

            Typical(man, manPeak, "man");
        }

        /// <summary>The generations' names, shown while the lines lie in the stream: each where its first lives begin.</summary>
        void AddGenerations(GraphContext ctx, HumanWorld world)
        {
            foreach (Generation g in world.UsGenerations)
            {
                if (g == null || string.IsNullOrEmpty(g.id)) continue;
                int from = sim.FirstBornAtOrAfter(g.from), to = sim.FirstBornAtOrAfter(g.to + 1) - 1;
                if (to < from) continue;
                IdRange ids = new IdRange(GraphIds.Lifeline(population.CivIndex, from), GraphIds.Lifeline(population.CivIndex, to));
                generationIds.Add(ids);
                double year = Math.Max(g.from, EraStart);
                int k = sim.StepAt(year);
                LabelSpec label = new LabelSpec
                {
                    Text = g.name ?? g.id, Data = new Vector3(population.U(year), GraphStyle.HumansY, InStream(sim.Center[k] + sim.Envelope[k])),
                    Priority = 30, SizePx = 15, Color = Color.white, PixelOffset = new Vector2(6, 16), Plate = Plate, AnchorKey = "gen:" + g.id, Ids = ids, Hidden = true
                };
                ctx.Labels?.Add(label);
                generations.Add(label);
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (table == null || rows.Count == 0) return;
            Texture2D texture = new Texture2D(Steps, rows.Count, TextureFormat.RGBAFloat, false, true)
            {
                name = "SmvLives", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(table);
            texture.Apply(false, true);
            table = null;

            const int queue = GraphMaterials.QueueHumans + 2;
            Material Make(float size, bool light)
            {
                Material m = new Material(Shader.Find("Why/Stage")) { renderQueue = queue };
                m.SetTexture("_Lives", texture);
                m.SetVector("_Stage", new Vector4(WomenRho, MenRho, leanY, leanRho));
                m.SetVector("_Stream", new Vector4(StreamRho - middle, GraphStyle.HumansY, 0, 0));
                m.SetColor("_Women", StreamViews.Women);
                m.SetColor("_Men", StreamViews.Men);
                m.SetFloat("_Size", size);
                m.SetFloat("_Points", light ? 1 : 0);
                return m;
            }

            lines = Make(1.2f, false);
            points = Make(1.3f, true);
            moreLines = Make(1f, false);
            fineLines = Make(0.9f, false);
            linesRenderer = AddMesh("SmvStageLives", Lines("SmvStageLives", 0, fewRows, LineSteps), lines);
            moreRenderer = AddMesh("SmvStageLivesMore", Lines("SmvStageLivesMore", fewRows, coarseRows, LineSteps), moreLines);
            pointsRenderer = AddMesh("SmvStagePoints", Points("SmvStagePoints", rows.Count), points);
            if (rows.Count > coarseRows) fineRenderer = AddMesh("SmvStageLivesFine", Lines("SmvStageLivesFine", coarseRows, rows.Count, FineSteps), fineLines);
            groundMaterial = GraphMaterials.Line(Color.white, 1f, queue - 1);
            groundRenderer = AddMesh("SmvStageGround", ground.ToMesh("SmvStageGround"), groundMaterial);
            Mesh whiteMesh = famous.Upload();
            if (whiteMesh != null) famousRenderer = AddMesh("SmvStageFamous", whiteMesh, famous.Material);
            Show(false);
        }

        int Code(int row, int corner) => row * 8 + (rows[row].Male ? 4 : 0) + corner;

        /// <summary>Two vertices at every step of every life; the shader finds their places on the curve through the table's points.</summary>
        Mesh Lines(string name, int from, int to, int steps)
        {
            Vector3[] vertices = new Vector3[(to - from) * steps * 2];
            int[] indices = new int[(to - from) * (steps - 1) * 6];
            int v = 0, i = 0;
            for (int r = from; r < to; r++)
            {
                float id = population.Id(rows[r]);
                for (int k = 0; k < steps; k++, v += 2)
                {
                    vertices[v] = new Vector3(Code(r, 0), k / (steps - 1f), id);
                    vertices[v + 1] = new Vector3(Code(r, 1), k / (steps - 1f), id);
                    if (k == 0) continue;
                    indices[i++] = v - 2;
                    indices[i++] = v - 1;
                    indices[i++] = v;
                    indices[i++] = v;
                    indices[i++] = v - 1;
                    indices[i++] = v + 1;
                }
            }

            return ToMesh(name, vertices, indices);
        }

        Mesh Points(string name, int count)
        {
            Vector3[] vertices = new Vector3[count * 4];
            int[] indices = new int[count * 6];
            for (int r = 0; r < count; r++)
            {
                SmvPerson p = rows[r];
                float years = Mathf.Max((float)(Math.Min(p.Death, sim.NowYear) - Math.Max(p.Enter, EraStart)), 4f);
                for (int c = 0; c < 4; c++) vertices[r * 4 + c] = new Vector3(Code(r, c), FlowClock.SeamlessRate(YearsPerSecond / years), population.Id(p));
                int a = r * 4, b = r * 6;
                indices[b] = a;
                indices[b + 1] = indices[b + 4] = a + 1;
                indices[b + 2] = indices[b + 3] = a + 2;
                indices[b + 5] = a + 3;
            }

            return ToMesh(name, vertices, indices);
        }

        static Mesh ToMesh(string name, Vector3[] vertices, int[] indices)
        {
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, flags);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, flags);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Length), flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void Show(bool on)
        {
            linesRenderer.enabled = pointsRenderer.enabled = groundRenderer.enabled = on;
            moreRenderer.enabled = on && more > 0.002f;
            if (fineRenderer != null) fineRenderer.enabled = on && fine > 0.002f;
            if (famousRenderer != null) famousRenderer.enabled = on;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (lines == null || rig == null) return;
            GraphRoot root = GraphRoot.Instance;
            bool on = root != null && root.CurrentPreset != null && root.CurrentPreset.Id == PresetId;
            if (!on && alpha <= 0)
            {
                if (alpha < 0) alpha = 0;
                return;
            }

            // the lines rise out of the stream as the view opens, and lie down in it again while the tour speaks of the stream
            if (alpha <= 0) fold = 1;
            float dt = GraphTime.Delta;
            bool generation = on && root.TourActive && GenerationHighlighted();
            bool lie = generation || on && root.TourActive && DirectorMode.Current?.CurrentStepId == MiddleStop;
            alpha = Mathf.MoveTowards(alpha, on ? 1 : 0, dt * 1.4f);
            fold = Mathf.MoveTowards(fold, lie ? 1 : 0, dt * 0.55f);
            float unit = rig.PixelsPerUnit(rig.Pose.Target);
            more = Mathf.MoveTowards(more, Mathf.Max(Mathf.InverseLerp(MoreFromPx, MoreFullPx, unit), lie ? 1 : 0), dt * 1.4f);
            fine = Mathf.MoveTowards(fine, fineRenderer != null ? Mathf.InverseLerp(FineFromPx, FineFullPx, unit) : 0, dt * 1.4f);

            float down = Mathf.SmoothStep(0, 1, fold), standing = Mathf.Clamp01(1 - 2 * down);
            Apply(lines, alpha * Mathf.Lerp(1f, 0.55f, fine), down);
            Apply(moreLines, alpha * more * Mathf.Lerp(0.9f, 0.55f, fine), down);
            Apply(points, alpha * (1 - 0.6f * down), down);
            Apply(fineLines, alpha * fine * 0.5f, down);
            groundMaterial.SetFloat(AlphaId, alpha * standing);
            famous.Tick(rig, ctx.Labels, alpha * standing, on && standing > 0.5f);
            Show(alpha > 0.002f);
            ShowLabels(ctx, !on ? 0 : lie && down > 0.5f ? generation ? 3 : 2 : !lie && down < 0.5f ? 1 : 0, DirectorMode.Current?.AttentionTarget?.Key);
            TickLaws(rig, dt);
            if (on && alpha > 0.5f)
            {
                HumansLod.Publish(fine > 0.5f ? SmvLayer.PeoplePerLine : more > 0.5f ? SmvLayer.PeoplePerCoarseLine : SmvLayer.PeoplePerCoarseLine * FewStride, LodContext);
                published = true;
            }
            else if (published)
            {
                if (HumansLod.Context == LodContext) HumansLod.Publish(0, "");
                published = false;
            }
        }

        static void Apply(Material m, float a, float down)
        {
            m.SetFloat(AlphaId, a);
            m.SetFloat(FoldId, down);
            m.SetFloat(PxId, LabelSystem.UiScale);
        }

        bool GenerationHighlighted()
        {
            if (!Highlighter.HasHighlight) return false;
            // the whole population lights every generation at once: that is not one of them
            int lit = 0;
            foreach (IdRange ids in generationIds)
            {
                if (Highlighter.IsHighlighted(ids)) lit++;
            }

            return lit > 0 && lit < generationIds.Count;
        }

        /// <summary>The words of each state: 0 none, 1 the bands, 2 the stream, 3 its generations; not the one the tour's arrow names itself.</summary>
        void ShowLabels(GraphContext ctx, int words, string pointed)
        {
            bool tall = ScreenLayout.IsPortrait;
            if (words == labelled && pointed == arrowAt && tall == labelledTall) return;
            labelled = words;
            labelledTall = tall;
            arrowAt = pointed;
            double now = sim.NowYear;
            for (int i = 0; i < sides.Count; i++)
            {
                bool woman = i % 4 < 2, begins = i % 2 == 0;
                double year = begins ? EraStart : now;
                int k = sim.StepAt(year);
                sides[i].Hidden = words == 0 || tall != (i >= 4);
                sides[i].Data = words >= 2
                    ? new Vector3(population.U(year), GraphStyle.HumansY, InStream(sim.Center[k] + (woman ? -SideInStream : SideInStream) * sim.Envelope[k]))
                    : On(woman, year, tall ? 0 : begins ? 0.24f : 0.3f);
                if (tall && i >= 4) sides[i].PixelOffset = new Vector2(0, words == 1 ? -TallSideDrop : 0);
            }

            heightNote.Hidden = words != 1 || tall;
            tallHeightNote.Hidden = words != 1 || !tall;
            foreach (LabelSpec s in typical) s.Hidden = words != 1;
            if (womanNote != null)
            {
                womanNote.Hidden = words != 1 || tall;
                tallWomanNote.Hidden = words != 1 || !tall;
            }

            foreach (LabelSpec s in generations) s.Hidden = words != 3 || s.AnchorKey == pointed;
            ctx.Labels?.MarkDirty();
        }
    }
}
