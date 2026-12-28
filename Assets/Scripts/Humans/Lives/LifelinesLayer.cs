using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using UnityEngine;
using Why.Humans.Bands;
using Debug = UnityEngine.Debug;

namespace Why.Humans.Lives
{
    /// <summary>
    /// BLUE layer, the people inside the civilization streams. Every stream (prehistoric humanity included)
    /// carries a statistical population drawn as lifelines: born in proportion to the stream's births, living
    /// a lifespan from the era's life table (men also die in the stream's wars), rising and falling with
    /// modeled social market value, women on the inner side of the band and men on the outer side.
    /// The famous are white lives among them (<see cref="FigureLines"/>, <see cref="FamousLives"/>). (The United States from
    /// 1950 is simulated in detail by the smv layer; this layer draws only US lives that end before 1950.)
    ///
    /// Level of detail: lifelines would be noise at overview scale, so the coarse tier (each line N people)
    /// fades in for the human-scale presets or once lifelines are readable on screen (<see cref="LifelineLod"/>),
    /// and the half and quarter tiers (N / 2, N / 4 people per line) add the lines between as soon as those
    /// would stand apart. Lines are additive, so every tier dims a little as denser ones join and the crowd keeps
    /// its brightness instead of blooming into a blob. The two denser meshes are built in the background after
    /// Prepare and uploaded when first needed or once the view is idle, so they never cost load time. The famous are
    /// always drawn, brighter where humans are the subject; the views of the two bands and of the footprint draw their own
    /// people (<see cref="StreamViews.Presence"/>).
    /// </summary>
    public sealed class LifelinesLayer : GraphLayer
    {
        public const string FiguresPath = "Data/figures";

        const string SmvPresetId = "smv", OverviewPresetId = "overview";

        /// <summary>
        /// A human-scale preset shows the coarse tier at least this strongly, even where lifetimes are still short
        /// ticks on screen and would pile up; full strength once they are readable.
        /// </summary>
        const float PresetAlpha = 0.3f;

        /// <summary>A human-scale preset keeps its lifelines until the camera pulls back this far (x its distance).</summary>
        const float PresetHoldFrom = 1.6f, PresetHoldTo = 3f;

        const float FadeSpeed = 1.5f;

        /// <summary>A tier counts as shown (the HUD's "1 line = N people", the side labels) above this alpha.</summary>
        const float ShownAlpha = 0.2f;

        /// <summary>The stream is in the picture as long as it passes no farther from its middle (halves of its height).</summary>
        const float InPicture = 0.75f;

        /// <summary>"Women" and "Men" stand in a stream once it is this wide on the screen (px at 1080p).</summary>
        const float SidesFromPx = 110f;

        /// <summary>From how near on, in shares of the view's own distance.</summary>
        const float SidesWithin = 0.5f;

        /// <summary>Where they stand between the middle of the stream (0) and its edge (1).</summary>
        const float SidePlace = 0.72f;

        /// <summary>Where a famous name has a word's place, the pair moves to another: it looks whether both words stand, this
        /// many frames after placing them and then every <see cref="SideAgain"/> while the view rests (the famous names come later
        /// than the lines), and gives up after <see cref="SideTries"/> places.</summary>
        const int SideSettle = 8, SideAgain = 60, SideTries = 40;
        readonly HashSet<int> sideRefused = new HashSet<int>();
        readonly List<(LabelSpec spec, Rect letters, float em)> sideLaid = new List<(LabelSpec, Rect, float)>(512);
        int sideWait = -1;

        // materials
        const float LineIntensity = 0.75f;
        const float RhoFade = 5f;
        const float PreloadIdleSeconds = 1.5f;

        public override int Order => 30;

        public override IEnumerable<string> RequiredTexts => new[] { FiguresPath, HumanWorld.DemographyPath, Social.SocialPeople.Path };

        LifelineBuild build;
        Task denseTiers;
        LifelineLod lod;
        double[] peoplePerLine;
        string[] names;

        /// <summary>The axis from west to east, which the famous lives' names keep clear of where it is drawn.</summary>
        Vector3[] axis;

        readonly Tier[] tiers = new Tier[LifelineMeshes.TierCount];
        FamousLives famous;
        MeshRenderer famousLives;
        LabelSpec womenLabel, menLabel;
        float uploadedAt;
        int labeledProbe = -1, sideProbe = -1, sideCamera = -1, sideWarp = -1;
        ViewPreset sideView;
        List<Civ> streams;

        /// <summary>One mesh with an animated level-of-detail alpha; its mesh may be uploaded later.</summary>
        sealed class Tier
        {
            public string Name;
            public Material Material;
            public MeshRenderer Renderer;
            public LineMeshBuilder Pending;

            /// <summary>Level-of-detail alpha (how much the tier is shown).</summary>
            public float Alpha;

            float applied = -1f;

            /// <summary>Pushes <see cref="Alpha"/> x <paramref name="scale"/> to the material and hides an invisible mesh.</summary>
            public void Apply(float scale)
            {
                float a = Alpha * scale;
                if (Mathf.Abs(a - applied) < 0.002f) return;
                applied = a;
                GraphMaterials.SetAlpha(Material, a);
                if (Renderer != null) Renderer.enabled = a > 0.002f;
            }

            /// <summary>Forces the next <see cref="Apply"/> (after the renderer was created).</summary>
            public void Invalidate() => applied = -1f;
        }

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            HumanWorld world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            if (world == null || world.Humanity == null)
            {
                Debug.LogWarning("[Why] LifelinesLayer: no shared HumanWorld; lifelines are skipped");
                return;
            }

            LabelSystem labels = ctx.Labels;
            streams = world.Civs;
            // the social graph's popular people: their lifelines are built with the figures; the clouds layer reads them
            Social.SocialPeople people = Social.SocialPeople.Parse(ctx.Text(Social.SocialPeople.Path));
            if (people != null) ctx.Share(Social.SocialPeople.SharedKey, people);
            LifelineBuild b = LifelineBuild.Run(world, ctx.Text(FiguresPath), ctx.Text(HumanWorld.DemographyPath),
                spec => labels?.Add(spec), people);
            if (b.Popular != null) ctx.Share(Social.PopularLines.PathsKey, b.Popular);

            // the figures' exact lifelines, for the modules that follow or connect them
            ctx.Share(FigurePaths.SharedKey, b.Figures.Paths);

            // which side is which, said once while lifelines are shown (PlaceSideLabels)
            womenLabel = SideLabel("Women");
            menLabel = SideLabel("Men");
            womenLabel.With = menLabel;
            menLabel.With = womenLabel;
            labels?.Add(womenLabel);
            labels?.Add(menLabel);
            famous = new FamousLives(b.Figures.Lives, labels);
            axis = BandAnnotations.AxisEnds(world);
            ctx.Share(FamousLives.SharedKey, b.Figures.Lives);
            ctx.Share(FamousLives.DrawnKey, famous);

            build = b;
            LifelineMeshes m = b.Meshes;
            Debug.Log($"[Why] LifelinesLayer.Prepare {sw.ElapsedMilliseconds} ms ({b.Streams} streams; coarse " +
                      $"{m.TierLines[0]} lines / {m.TierPoints[0]} points; " +
                      $"{b.Figures.Drawn} figures, {b.Figures.Skipped} skipped; {b.Popular?.Drawn ?? 0} popular people)");

            // the denser tiers are only needed close up: build them while the rest of the graph loads
            denseTiers = Task.Run(() =>
            {
                Stopwatch dense = Stopwatch.StartNew();
                m.EmitDenseTiers();
                Debug.Log($"[Why] LifelinesLayer dense tiers {dense.ElapsedMilliseconds} ms (half +{m.TierLines[1]} " +
                          $"lines / +{m.TierPoints[1]} points, quarter +{m.TierLines[2]} / +{m.TierPoints[2]})");
            });
        }

        /// <summary><see cref="Civ.Index"/> of the stream the tour's arrow points at, -1 if none.</summary>
        int Spoken()
        {
            string key = Director.DirectorMode.Current?.AttentionTarget?.Key;
            if (key == null || streams == null || !key.StartsWith("civ:", System.StringComparison.Ordinal)) return -1;
            foreach (Civ c in streams)
                if (string.CompareOrdinal(c.Id, 0, key, 4, int.MaxValue) == 0) return c.Index;
            return -1;
        }

        static LabelSpec SideLabel(string text) => new LabelSpec
        {
            Text = text,
            // smaller and dimmer than the names of peoples, which they are not, and under the famous names (36), which keep their place
            Priority = 35,
            SizePx = 15,
            Color = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.5f),
            Undimmed = true, // the tour's stops that compare the two halves dim every other name
            Align = TMPro.TextAlignmentOptions.Center,
            Hidden = true
        };

        public override void Upload(GraphContext ctx)
        {
            if (build == null) return;
            LifelineMeshes m = build.Meshes;
            Mesh lives = famous.Upload();
            if (lives != null) famousLives = AddMesh("FamousLives", lives, famous.Material);
            for (int t = 0; t < tiers.Length; t++)
            {
                // the coarse tier loads with the graph; the denser ones when first needed
                tiers[t] = CreateTier("Lifelines" + t, m.Tiers[t], GraphMaterials.QueueHumans + 1, RhoFade, 0f, t == 0);
            }

            lod = new LifelineLod(m.Probes.ToArray());
            peoplePerLine = build.PeoplePerLine;
            names = build.Names;
            uploadedAt = Time.realtimeSinceStartup;
            build = null;
        }

        Tier CreateTier(string meshName, LineMeshBuilder lines, int queue, float rhoFade, float alpha, bool uploadNow)
        {
            Tier tier = new Tier
            {
                Name = meshName,
                Material = GraphMaterials.Line(Color.white, LineIntensity, queue, true, rhoFade),
                Alpha = alpha,
                Pending = lines
            };
            if (uploadNow) Realize(tier);
            tier.Apply(1f);
            return tier;
        }

        void Realize(Tier tier)
        {
            // an empty builder (no figures file, say) gets no mesh at all
            if (tier.Pending.VertexCount > 0)
            {
                tier.Renderer = AddMesh(tier.Name, tier.Pending.ToMesh(tier.Name), tier.Material);
                tier.Renderer.enabled = false;
                tier.Invalidate();
            }

            tier.Pending = null;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (lod == null || rig == null) return;
            lod.Update(rig);

            // the current preset (GraphRoot sets the first one without OnFocus)
            ViewPreset current = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
            string presetId = current != null ? current.Id : "";
            float presetDistance = current != null ? Mathf.Max(current.Distance, 0.1f) : 1f;
            float preset = PresetWeight(presetId) *
                           (1f - SmoothStep(PresetHoldFrom * presetDistance, PresetHoldTo * presetDistance, rig.Pose.Distance));
            float presence = StreamViews.Presence(presetId), ordinary = StreamViews.Ordinary(presetId);
            float step = GraphTime.Delta * FadeSpeed;
            bool idle = Time.realtimeSinceStartup - uploadedAt > PreloadIdleSeconds && !rig.Flying &&
                        !GraphWarp.Animating && !rig.UserActive;
            bool denseReady = DenseTiersReady();
            bool uploaded = false;

            for (int t = 0; t < tiers.Length; t++)
            {
                Tier tier = tiers[t];
                float readable = lod.Readable(t);
                float target = ordinary * (t == 0 ? Mathf.Max(preset * PresetAlpha, readable) : readable);
                bool built = t == 0 || denseReady;
                if (tier.Pending != null && built && (target > 0f || (idle && !uploaded)))
                {
                    // one deferred upload per frame at most
                    Stopwatch sw = Stopwatch.StartNew();
                    Realize(tier);
                    uploaded = true;
                    Debug.Log($"[Why] LifelinesLayer {tier.Name} uploaded in {sw.ElapsedMilliseconds} ms");
                }

                // nothing to show before the upload (or for a tier without lines)
                tier.Alpha = Mathf.MoveTowards(tier.Alpha, tier.Renderer != null ? target : 0f, step);
            }

            // additive lines: the half tier doubles the lines and the quarter tier doubles them again, so all tiers
            // dim by the square root of the growth (denser, yet only a little brighter overall)
            float lines = 1f + tiers[1].Alpha + 2f * tiers[2].Alpha;
            float density = 1f / Mathf.Sqrt(lines);
            foreach (Tier tier in tiers) tier.Apply(density);

            float near = Mathf.Max(preset, lod.Near);
            famous.StreamNames ??= ctx.Shared<StreamNames>(StreamNames.SharedKey);
            famous.Bar = StreamViews.Named(presetId) ? axis : null;
            // from the whole graph the streams are the subject: the lives in them come with nearness
            famous.Tick(rig, ctx.Labels, StreamViews.Lives(presetId) * near, presetId != OverviewPresetId);
            if (famousLives != null) famousLives.enabled = famous.Visible;
            PlaceSideLabels(ctx, rig, presence > 0.5f && (presetId == SmvPresetId || rig.Pose.Distance < SidesWithin * presetDistance));
            PublishLod(presetId);
        }

        /// <summary>True once the background build of the half and quarter tiers has finished (drops them if it failed).</summary>
        bool DenseTiersReady()
        {
            if (denseTiers == null) return true;
            if (!denseTiers.IsCompleted) return false;
            if (denseTiers.IsFaulted)
            {
                Debug.LogError($"[Why] LifelinesLayer dense tiers failed: {denseTiers.Exception?.GetBaseException()}");
                for (int t = 1; t < tiers.Length; t++) tiers[t].Pending = null;
            }

            denseTiers = null;
            return true;
        }

        /// <summary>
        /// "Women" and "Men" once, in the two halves of the widest stream on the screen, once one is wide enough to hold them
        /// (<see cref="SidesFromPx"/>), and only for who has come close to one stream (<see cref="SidesWithin"/>): from further off, among
        /// the names of peoples, they would read as two more peoples. In the stream the tour's stop speaks of where it can, else in the one that has them while
        /// it holds them, so that a small step of the camera does not send them to another people. The place is chosen when the
        /// view holds still.
        /// </summary>
        void PlaceSideLabels(GraphContext ctx, CameraRig rig, bool allowed)
        {
            bool show = false;
            if (allowed && tiers[0].Alpha >= ShownAlpha)
            {
                if (!rig.Flying && !GraphWarp.Animating && (rig.Version != sideCamera || GraphWarp.Version != sideWarp))
                {
                    sideCamera = rig.Version;
                    sideWarp = GraphWarp.Version;
                    float from = SidesFromPx * LabelSystem.UiScale;
                    // another view chooses anew: where they stood does not hang on the way one came
                    ViewPreset view = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
                    int want = Spoken();
                    if (want < 0 && view == sideView && sideProbe >= 0) want = lod.At(sideProbe).Stream;
                    sideView = view;
                    sideProbe = want < 0 ? -1 : lod.Widest(rig.Cam, SidePlace, from, ctx.Labels, want);
                    if (sideProbe < 0) sideProbe = lod.Widest(rig.Cam, SidePlace, from, ctx.Labels);
                    sideRefused.Clear();
                    sideWait = SideSettle;
                }
                else if (!rig.Flying && sideWait >= 0 && sideWait-- == 0 && sideProbe >= 0 && !womenLabel.Hidden)
                {
                    sideLaid.Clear();
                    ctx.Labels.Shown(sideLaid);
                    bool stands = false;
                    foreach (var l in sideLaid) stands |= l.spec == womenLabel;
                    if (stands)
                    {
                        sideWait = SideAgain;
                    }
                    else if (sideRefused.Count < SideTries)
                    {
                        // this place is taken: the next widest
                        sideRefused.Add(sideProbe);
                        float from = SidesFromPx * LabelSystem.UiScale;
                        int next = lod.Widest(rig.Cam, SidePlace, from, ctx.Labels, lod.At(sideProbe).Stream, sideRefused);
                        if (next < 0) next = lod.Widest(rig.Cam, SidePlace, from, ctx.Labels, -1, sideRefused);
                        if (next >= 0)
                        {
                            sideProbe = next;
                            sideWait = SideSettle;
                        }
                    }
                }

                show = sideProbe >= 0;
            }

            if (show == !womenLabel.Hidden && (!show || sideProbe == labeledProbe)) return;
            womenLabel.Hidden = menLabel.Hidden = !show;
            if (show)
            {
                labeledProbe = sideProbe;
                LodProbe at = lod.At(sideProbe);
                womenLabel.Data = Vector3.Lerp(at.Center, at.Inner, SidePlace);
                menLabel.Data = Vector3.Lerp(at.Center, at.Outer, SidePlace);
            }

            ctx.Labels?.MarkDirty();
        }

        /// <summary>
        /// Tells the HUD how many people a line of the densest shown tier stands for in the stream nearest the
        /// camera target, while this layer's lifelines are shown (not in the smv preset, whose lines the United
        /// States layer owns). While they are hidden or run past the picture's middle, or one life is followed, it clears the readout every frame, so no value outlives the
        /// lines it described; the United States layer ticks after this one and restates its own value while its
        /// lines show.
        /// </summary>
        void PublishLod(string view)
        {
            if (view == SmvPresetId) return;
            int stream = lod.Stream;
            if (view == StreamViews.Follow || tiers[0].Alpha < ShownAlpha || stream < 0 || peoplePerLine[stream] <= 0 || lod.Aside > InPicture)
            {
                if (HumansLod.PeoplePerLine != 0) HumansLod.Publish(0, "");
                return;
            }

            int densest = 0;
            for (int t = 1; t < tiers.Length; t++)
            {
                if (tiers[t].Alpha >= ShownAlpha) densest = t;
            }

            // from afar many streams are in view, and the name of the nearest would only be a riddle
            HumansLod.Publish(peoplePerLine[stream] / (1 << densest), densest > 0 ? names[stream] : "");
        }

        /// <summary>1 in the presets where people are the subject.</summary>
        static float PresetWeight(string id)
        {
            switch (id)
            {
                case "civilizations":
                case "modern":
                case "present":
                case StreamViews.Follow:
                case SmvPresetId:
                    return 1f;
                default:
                    return 0f;
            }
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
