using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.Laws;
using Why.Matter;

namespace Why.Director
{
    /// <summary>
    /// Pure deterministic curves for the God's-Eye Genesis Unfold and the continuous 3D Spiral Navigation rail.
    /// Kept pure so EditMode unit tests can verify monotonicity, phase boundaries, and smoothness without launching a scene.
    /// </summary>
    public static class GenesisFlight
    {
        public struct UnfoldSample
        {
            public float Front;
            public float FrontWidth;
            public float Glow;
            public float BladePeel;
            public float E8Showcase;
            public float E8Bloom;
            public float E8Equations;
            public float E8Center;
            public float Pullback;
            public float Flash;
            public float AxisAlpha;
            public float BloomBoost;
            public bool ShowPeople;
        }

        public static float Smoother(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * x * (x * (6f * x - 15f) + 10f);
        }

        /// <summary>
        /// Evaluates the 4-stage God's-Eye Genesis Unfold for normalized progress <paramref name="u"/> in [0, 1]:
        /// [0.00..0.24] Pure black + HDR E8 star with equations softly blooming + Big Bang flash + smooth pullback to God's-Eye;
        /// [0.24..0.58] Cosmos fan blades fanning out one after the other successively;
        /// [0.58..0.79] Biosphere Tree of Life rapidly exploding outward;
        /// [0.79..1.00] Human Civilization braided streams rapidly exploding down to Today.
        /// </summary>
        public static UnfoldSample EvaluateUnfold(float u, float sigmaLife, float sigmaHandoff, float frontEnd)
        {
            u = Mathf.Clamp01(u);
            const float before = -0.05f;
            // Laws sprout smoothly outward from E8 (0 -> 1) across the opening before pullback begins
            float e8Eq = Smoother(Mathf.InverseLerp(0.01f, 0.20f, u));
            float pull = Smoother(Mathf.InverseLerp(0.16f, 0.36f, u));
            float e8Center = 1f - pull;
            float e8Bloom = Mathf.Lerp(4.8f, 0.40f, Smoother(Mathf.InverseLerp(0.16f, 0.38f, u))) * (1f - Smoother(Mathf.InverseLerp(0.88f, 1.0f, u)));

            // Big Bang ignition flash peaking right as pullback begins and cosmos blades launch (keeps E8 + sprouting laws crystal-clear at u < 0.18)
            float flashRise = Smoother(Mathf.InverseLerp(0.18f, 0.25f, u));
            float flashFall = 1f - Smoother(Mathf.InverseLerp(0.26f, 0.39f, u));
            float flash = flashRise * flashFall;

            // Sequential Cosmos fan blades (0 -> 1 across 0.24..0.58)
            float bladePeel = u < 0.23f ? 0f : Smoother(Mathf.InverseLerp(0.24f, 0.58f, u));

            // Growth front along the base path:
            //   0.00..0.22: held before Big Bang (NOTHING on screen except HDR E8 + soft equations)
            //   0.22..0.58: sweeps through Matter/Cosmos up to Earth & origin of life (sigmaLife)
            //   0.58..0.79: rapidly explodes through Biosphere Tree of Life (sigmaLife -> sigmaHandoff)
            //   0.79..1.00: rapidly explodes down Human Civilization branch to Today (sigmaHandoff -> frontEnd)
            float front;
            float glow;
            if (u < 0.22f)
            {
                front = before;
                glow = 8.5f;
            }
            else if (u < 0.58f)
            {
                float k = Smoother(Mathf.InverseLerp(0.22f, 0.58f, u));
                front = Mathf.Lerp(before, sigmaLife, k);
                glow = Mathf.Lerp(9.0f, 7.5f, k);
            }
            else if (u < 0.79f)
            {
                float k = Smoother(Mathf.InverseLerp(0.58f, 0.79f, u));
                front = Mathf.Lerp(sigmaLife, sigmaHandoff, k);
                glow = Mathf.Lerp(10.5f, 8.5f, k);
            }
            else
            {
                float k = Smoother(Mathf.InverseLerp(0.79f, 1.0f, u));
                front = Mathf.Lerp(sigmaHandoff, frontEnd, k);
                glow = 8.5f * (1f - Smoother(Mathf.InverseLerp(0.90f, 1.0f, u)));
            }

            float width = Mathf.Clamp(0.001f + 0.28f * Mathf.Max(front, 0f), 0.001f, 0.45f);
            float axisAlpha = Smoother(Mathf.InverseLerp(0.32f, 0.62f, u));
            float bloomBoost = Mathf.Max(flash * 1.15f, e8Bloom * 0.14f);

            return new UnfoldSample
            {
                Front = front,
                FrontWidth = width,
                Glow = glow,
                BladePeel = bladePeel,
                E8Showcase = u < 0.995f ? 1f : 0f,
                E8Bloom = e8Bloom,
                E8Equations = e8Eq,
                E8Center = e8Center,
                Pullback = pull,
                Flash = flash,
                AxisAlpha = axisAlpha,
                BloomBoost = bloomBoost,
                ShowPeople = u > 0.92f
            };
        }

        /// <summary>Evaluates a smooth Catmull-Rom spline through camera poses (unwrapped yaw, log-interpolated distance).</summary>
        public static CameraPose SampleRail(CameraPose[] knots, float u)
        {
            int n = knots.Length;
            if (n == 0) return default;
            if (n == 1) return knots[0];
            float scaled = Mathf.Clamp01(u) * (n - 1);
            int i1 = Mathf.Min((int)scaled, n - 2);
            float t = scaled - i1;
            int i0 = Mathf.Max(i1 - 1, 0);
            int i2 = i1 + 1;
            int i3 = Mathf.Min(i1 + 2, n - 1);

            Vector3 target = Catmull(knots[i0].Target, knots[i1].Target, knots[i2].Target, knots[i3].Target, t);
            float yaw = Catmull(knots[i0].Yaw, knots[i1].Yaw, knots[i2].Yaw, knots[i3].Yaw, t);
            float pitch = Mathf.Clamp(Catmull(knots[i0].Pitch, knots[i1].Pitch, knots[i2].Pitch, knots[i3].Pitch, t), 15f, 82f);
            float logDist = Catmull(
                Mathf.Log(Mathf.Max(knots[i0].Distance, 0.1f)),
                Mathf.Log(Mathf.Max(knots[i1].Distance, 0.1f)),
                Mathf.Log(Mathf.Max(knots[i2].Distance, 0.1f)),
                Mathf.Log(Mathf.Max(knots[i3].Distance, 0.1f)), t);
            return new CameraPose { Target = target, Yaw = yaw, Pitch = pitch, Distance = Mathf.Exp(logDist) };
        }

        static float Catmull(float p0, float p1, float p2, float p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
    /// <summary>
    /// The opening of the causality graph, on screens and in a headset: darkness, a point of light at the Big Bang (6 o'clock on the
    /// clock of deep time), and out of the point space opens inside space - blade after blade leaves our line, runs with it, turns over and falls back,
    /// by the same law as ever after (<see cref="Matter.SpaceLaw"/>), so what was all there is soon stands far behind. The camera
    /// rides where the newest shell opens and rises as fast as they grow; life roots, civilizations stream down the human branch to
    /// the present, and it comes to rest over the whole graph (<see cref="GraphReveal"/> drives the growth in the shaders).
    ///
    /// It plays once when the graph has loaded (any click, key or pinch skips it; <c>-nointro</c> turns it off) and is the
    /// first stop of the guided tour (a step with <c>"effect": "genesis"</c>), timed to its narration.
    /// </summary>
    public sealed class Genesis : GraphModule
    {
        /// <summary>Length of the opening when the app starts.</summary>
        public const float IntroSeconds = 11f;

        /// <summary>The point lights up in the first, and has gone out the second after it; space opens from a part of the first on.</summary>
        const float FlashSeconds = 0.9f, FlashFades = 1.5f, OpensAfter = 0.55f;

        /// <summary>Longest step of the film in one frame: a long frame must not swallow the point of light.</summary>
        const float MaxStep = 1 / 15f;

        const float FrontWidth = 0.45f, FirstWidth = 0.001f;

        /// <summary>Where the front waits, in world units before the Big Bang: nothing shows until the point has lit up.</summary>
        const float Before = -0.05f;
        const float FrontGlow = 7f;

        /// <summary>
        /// How the front gathers speed: with this power of the time it leaves the point slowly, and more than half of the opening belongs
        /// to the shells of space before the front runs down the human branch.
        /// </summary>
        const float Gathers = 1.65f;

        /// <summary>Branches sprout in sequence: a delay per unit of radius (our lineage first) and a spread per branch.</summary>
        const float LagPerRho = 0.55f, LagSpread = 3.2f;

        /// <summary>Length of the bloom trailing each growing tip (world units along the path).</summary>
        const float Trail = 1.6f;

        /// <summary>The camera at the point (as a share of its last distance, degrees down and to the side) and where it rides the tip. It begins low, for
        /// from above the first shells would be thin blades on a stem.</summary>
        const float FirstDistance = 0.062f, RideDistance = 0.7f, FirstPitch = 38f, FirstYaw = -24f;

        /// <summary>The camera looks this share of its distance from the tip toward the middle of the space that has opened, once the front has come this far.</summary>
        const float Aside = 0.3f, AsideBy = 2.4f;

        /// <summary>World units along the path at which the camera starts to let go of the tip for the whole view, and how far down the human
        /// branch it follows at most.</summary>
        const float LetsGoAt = 5.5f, RidesOn = 1f;

        /// <summary>World units along the path over which the ruler of time comes in: at first there is nothing to measure.</summary>
        const float RulerFrom = 2.5f, RulerBy = 6f;

        /// <summary>The layer of popular people does not follow the growth itself: it waits until the front has come this far out at the present.</summary>
        const string WaitsForPeople = "PopularCloudsLayer";
        const float PeopleOut = 3.5f;

        /// <summary>How far the front must travel past the present for the last, outermost branch to finish.</summary>
        static float FrontEnd => GraphReveal.Length + LagPerRho * 8f + LagSpread + FrontWidth * 2;

        public override int Order => 55;

        /// <summary>True while the graph is growing.</summary>
        public bool Playing { get; private set; }

        /// <summary>True while the continuous 3D spiral rail is running (keeps the Frontier HUD from stealing the screen near Today).</summary>
        public static bool SpiralActive { get; private set; }

        static readonly Func<LabelSpec, bool> SilenceAll = _ => true;
        bool silencedAll;

        GraphRoot root;
        Coroutine running;
        Transform flare;
        Material flareMat;
        float bloomBase;
        bool labelsWereHidden;
        GameObject waiting;

        static bool Disabled
        {
            get
            {
                string[] args = System.Environment.GetCommandLineArgs();
                return args.Contains("-nointro") || args.Contains("-smoketest") || args.Contains("-iconshot");
            }
        }

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        public override void OnLoaded(GraphRoot graphRoot)
        {
            // a list of pictures can let the graph grow again, over so many seconds, into the view it shows
            graphRoot.FocusChanged += p =>
            {
                if (p == null) return;
                if (p.Id == GraphRoot.Frontier) SpiralActive = false;
                if (p.Id != "overview" && Playing) Stop();
            };
            Frontier.FrontierShots.Setting("grow", v => Play(float.Parse(v, CultureInfo.InvariantCulture), root.CurrentPreset, false));
            Frontier.FrontierShots.Setting("unfold", v => PlayUnfold(float.Parse(v, CultureInfo.InvariantCulture)));
            Frontier.FrontierShots.Setting("unfoldat", v => ApplyUnfoldAt(float.Parse(v, CultureInfo.InvariantCulture)));
            Frontier.FrontierShots.Setting("spiralfly", v => PlaySpiral(float.Parse(v, CultureInfo.InvariantCulture)));
            Frontier.FrontierShots.Setting("spiralat", v => ApplySpiralAt(float.Parse(v, CultureInfo.InvariantCulture)));
            if (Disabled) return;
            DirectorMode director = root.Modules.OfType<DirectorMode>().FirstOrDefault();
            if (director != null && director.TourRunning) return; // the tour's first stop plays it
            Play(IntroSeconds, null, true);
        }

        /// <summary>Plays the God's-Eye sequential unfold over <paramref name="seconds"/>: HDR E8 + Big Bang -> Cosmos fan blades -> Biosphere -> Civilization.</summary>
        public void PlayUnfold(float seconds)
        {
            Stop();
            running = StartCoroutine(RunUnfold(Mathf.Max(seconds, 3f)));
        }

        /// <summary>Plays the continuous 3D spiral camera glide along the 13.8-billion-year Polar spiral from Big Bang to Today.</summary>
        public void PlaySpiral(float seconds)
        {
            Stop();
            running = StartCoroutine(RunSpiral(Mathf.Max(seconds, 4f)));
        }

        static float SigmaLife => GraphWarp.BasePath.Sigma(DeepTime.Arc(4.2e9), 4.2e9f);

        void ApplyUnfoldSample(float u, CameraPose overviewPose, Vector3 bang)
        {
            GenesisFlight.UnfoldSample s = GenesisFlight.EvaluateUnfold(u, SigmaLife, GraphWarp.BasePath.SigmaHandoff, FrontEnd);
            RootsLayer.GenesisShowcase = s.E8Showcase;
            RootsLayer.GenesisBloom = s.E8Bloom;
            RootsLayer.GenesisEquations = s.E8Equations;
            RootsLayer.GenesisCenter = s.E8Center;
            ExpansionGridLayer.GenesisPeel = u >= 0.999f ? -1f : s.BladePeel;

            if (u >= 0.999f)
            {
                GraphReveal.Off();
                Axis.TimeAxisLayer.SceneAlpha = 1f;
                if (flareMat != null) flareMat.SetFloat(LightId, 0f);
                if (root.Bloom != null && bloomBase > 0f) root.Bloom.intensity.Override(bloomBase);
                Arrived();
            }
            else
            {
                GraphReveal.Set(s.Front, s.FrontWidth, s.Glow, LagPerRho, LagSpread, Trail);
                Axis.TimeAxisLayer.SceneAlpha = s.AxisAlpha;
                if (flareMat != null) flareMat.SetFloat(LightId, s.Flash);
                if (root.Bloom != null && bloomBase > 0f) root.Bloom.intensity.Override(bloomBase * (1f + s.BloomBoost));
                if (s.ShowPeople) Arrived();
            }

            // Silence ALL clock labels while only E8 + equations are on screen so zero stray text floats over pure black
            bool wantSilence = u < 0.30f;
            if (wantSilence != silencedAll)
            {
                silencedAll = wantSilence;
                if (wantSilence) LabelSystem.Silenced = SilenceAll;
                else if (LabelSystem.Silenced == SilenceAll) LabelSystem.Silenced = null;
                root.Labels.MarkDirty();
            }

            // Camera starts close and intimate on E8 + sprouting equations, then smoothly pulls out to God's-Eye with zero jump
            float closeDist = ScreenLayout.IsPortrait ? 3.20f : 2.25f;
            CameraPose closePose = new CameraPose { Target = bang, Yaw = overviewPose.Yaw, Pitch = 20f, Distance = closeDist };
            float d = Mathf.Exp(Mathf.Lerp(Mathf.Log(closePose.Distance), Mathf.Log(overviewPose.Distance), s.Pullback));
            root.Rig.SetPose(new CameraPose
            {
                Target = Vector3.Lerp(closePose.Target, overviewPose.Target, s.Pullback),
                Yaw = Mathf.Lerp(closePose.Yaw, overviewPose.Yaw, s.Pullback),
                Pitch = Mathf.Lerp(closePose.Pitch, overviewPose.Pitch, s.Pullback),
                Distance = d
            });
        }

        void PrepareUnfold(out CameraPose overviewPose, out Vector3 bang)
        {
            Playing = true;
            labelsWereHidden = root.Labels.DataLabelsHidden && !Frontier.FrontierRoot.Here;
            root.Labels.DataLabelsHidden = true;
            ViewPreset end = ViewPresets.Get("overview");
            if (root.CurrentPreset == null || root.CurrentPreset.Id != "overview") root.Focus(end, 0.01f);
            GraphWarp.Set(end.Warp());
            overviewPose = end.Pose();
            bang = Tip(0);
            GraphLayer popular = root.Layers.FirstOrDefault(l => l.GetType().Name == WaitsForPeople);
            waiting = popular != null ? popular.gameObject : null;
            if (waiting != null) waiting.SetActive(false);
            BuildFlash(bang, overviewPose.Distance * 0.14f);
            if (root.Bloom != null && bloomBase <= 0f) bloomBase = root.Bloom.intensity.value;
        }

        void ApplyUnfoldAt(float u)
        {
            Stop();
            PrepareUnfold(out CameraPose overviewPose, out Vector3 bang);
            ApplyUnfoldSample(u, overviewPose, bang);
            if (u >= 0.999f) Finish();
        }

        IEnumerator RunUnfold(float seconds)
        {
            PrepareUnfold(out CameraPose overviewPose, out Vector3 bang);
            float t = 0f;
            while (t < seconds)
            {
                float step = Mathf.Min(GraphTime.Delta, MaxStep);
                t += step;
                ApplyUnfoldSample(t / seconds, overviewPose, bang);
                yield return null;
            }

            running = null;
            Finish();
            root.Rig.SetPose(overviewPose);
        }

        /// <summary>Builds smooth continuous camera waypoints along the 13.8-billion-year Polar spiral from Big Bang to Today.</summary>
        CameraPose[] BuildSpiralKnots()
        {
            ViewPreset ov = ViewPresets.Get("overview");
            CameraPose over = ov.Pose();
            WarpState polar = WarpState.Polar;
            bool tall = ScreenLayout.IsPortrait;
            float distScale = tall ? 1.18f : 1.0f;

            Vector3 At(double yearsAgo, float y, float rho) => GraphWarp.ToWorld(DeepTime.Arc(yearsAgo), y, rho, polar);

            // Unwrapped yaw angles sweep gently without ever flipping or snapping
            return new[]
            {
                // 0: God's-Eye Overview (seamless handoff from Unfold finale)
                over,
                // 1: Milky Way & cosmic scale blades (8 o'clock)
                new CameraPose { Target = At(1.1e10, GraphStyle.MatterY, 2.0f), Yaw = -16f, Pitch = 46f, Distance = 9.4f * distScale },
                // 2: Solar System & nebula (9:30, ~4.6 Ga)
                new CameraPose { Target = At(4.65e9, GraphStyle.MatterY, 1.8f), Yaw = -24f, Pitch = 46f, Distance = 8.2f * distScale },
                // 3: Early Earth & threshold of life (10:30, ~4.2 Ga)
                new CameraPose { Target = At(4.1e9, Mathf.Lerp(GraphStyle.MatterY, GraphStyle.LifeY, 0.6f), 1.1f), Yaw = -16f, Pitch = 44f, Distance = 6.8f * distScale },
                // 4: Zoomed DOWN onto the emerald Biosphere Tree of Life sprouting branches (Cambrian -> Vertebrates)
                new CameraPose { Target = At(4.5e8, GraphStyle.LifeY, 1.0f), Yaw = 2f, Pitch = 40f, Distance = 4.6f * distScale },
                // 5: Biosphere Tree of Life -> Mammals & Hominins handoff
                new CameraPose { Target = At(8.0e7, GraphStyle.LifeY, 1.0f), Yaw = 12f, Pitch = 42f, Distance = 4.8f * distScale },
                // 6: West-to-East Human Civilization stream flaring exponentially with world population
                new CameraPose { Target = At(450.0, GraphStyle.HumansY, 1.5f), Yaw = 8f, Pitch = 48f, Distance = 8.4f * distScale },
                // 7: Modern Era exponential population cross-section (ready for smooth transition to Earth -> Biomass -> Population stack)
                new CameraPose { Target = At(15.0, GraphStyle.HumansY, 1.9f), Yaw = 4f, Pitch = 46f, Distance = 7.4f * distScale }
            };
        }

        void ApplySpiralAt(float u)
        {
            Stop();
            SpiralActive = true;
            ViewPreset ov = ViewPresets.Get("overview");
            root.Focus(ov, 0.01f);
            GraphWarp.Set(WarpState.Polar);
            CameraPose[] knots = BuildSpiralKnots();
            root.Rig.SetPose(GenesisFlight.SampleRail(knots, u));
        }

        IEnumerator RunSpiral(float seconds)
        {
            SpiralActive = true;
            ViewPreset ov = ViewPresets.Get("overview");
            if (root.CurrentPreset == null || root.CurrentPreset.Id != "overview")
            {
                root.Focus(ov, 0.01f);
                GraphWarp.Set(WarpState.Polar);
            }

            CameraPose[] knots = BuildSpiralKnots();
            float t = 0f;
            while (t < seconds)
            {
                float step = Mathf.Min(GraphTime.Delta, MaxStep);
                t += step;
                float u = Mathf.Clamp01(t / seconds);
                // Smooth ease-in at the start and ease-out at the finale, steady glide through the middle
                float eased = Mathf.Lerp(u, GenesisFlight.Smoother(u), 0.35f);
                root.Rig.SetPose(GenesisFlight.SampleRail(knots, eased));
                yield return null;
            }

            root.Rig.SetPose(knots[knots.Length - 1]);
            SpiralActive = false;
            running = null;
        }

        /// <summary>Plays the opening over some seconds, ending on a view (the overview by default).</summary>
        public void Play(float seconds, ViewPreset end, bool skippable)
        {
            Stop();
            running = StartCoroutine(Run(Mathf.Max(seconds, 4f), end ?? ViewPresets.Initial, skippable));
        }

        /// <summary>Ends the opening at once: everything shown.</summary>
        public void Stop()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            Finish();
        }

        IEnumerator Run(float seconds, ViewPreset end, bool skippable)
        {
            Playing = true;
            labelsWereHidden = root.Labels.DataLabelsHidden && !Frontier.FrontierRoot.Here;          // the present hides them only while it has the screen
            root.Labels.DataLabelsHidden = true;
            GraphReveal.Set(Before, FirstWidth, FrontGlow, LagPerRho, LagSpread, Trail);
            GraphLayer popular = root.Layers.FirstOrDefault(l => l.GetType().Name == WaitsForPeople);
            waiting = popular != null ? popular.gameObject : null;
            if (waiting != null) waiting.SetActive(false);

            // the final arrangement, then the camera put right at the point
            root.Focus(end, 0.01f);
            GraphWarp.Set(end.Warp());
            CameraPose to = end.Pose();
            int turned = ScreenLayout.OrientationVersion;
            Vector3 bang = Tip(0);
            CameraPose from = new CameraPose { Target = bang, Yaw = to.Yaw + FirstYaw, Pitch = FirstPitch, Distance = to.Distance * FirstDistance };
            root.Rig.SetPose(from);
            Vector3 tip = bang;
            Axis.TimeAxisLayer.SceneAlpha = 0;

            // at startup, darkness until the loading card has gone, however long the first frames take
            UI.LoadingOverlay card = root.Modules.OfType<UI.LoadingOverlay>().FirstOrDefault();
            while (card != null && card.enabled && !(skippable && root.CurrentPreset != end)) yield return null;
            BuildFlash(bang, from.Distance);
            if (root.Bloom != null) bloomBase = root.Bloom.intensity.value;

            float t = 0, growStart = FlashSeconds * OpensAfter, letGo = -1;
            while (t < seconds)
            {
                if (turned != ScreenLayout.OrientationVersion)
                {
                    // the screen turned under the film: the view it ends on stands elsewhere now
                    turned = ScreenLayout.OrientationVersion;
                    to = end.Pose();
                    from.Yaw = to.Yaw + FirstYaw;
                }

                float step = Mathf.Min(GraphTime.Delta, MaxStep);
                t += step;
                if (skippable && (root.CurrentPreset != end || t > 0.3f && SkipPressed())) break;          // another view asked for has the camera at once

                // the point: it lights up faster and faster, bursts and dies away
                float rise = Mathf.Clamp01(t / FlashSeconds), light = rise * rise * rise * Mathf.Exp(-Mathf.Max(0, t - FlashSeconds) / (FlashFades * 0.4f));
                flareMat.SetFloat(LightId, light * (1 - Mathf.Clamp01((t - FlashSeconds) / FlashFades)));
                if (root.Bloom != null) root.Bloom.intensity.Override(bloomBase * (1 + light));

                // the growth: the front leaves the point slowly and gathers speed, as space does; its width grows with it
                float g = Mathf.Clamp01((t - growStart) / Mathf.Max(seconds - growStart, 0.1f)), front = Mathf.Lerp(Before, FrontEnd, Mathf.Pow(g, Gathers));
                float glow = FrontGlow * (1 - 0.35f * g) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.75f, 1, g)));
                GraphReveal.Set(front, Mathf.Clamp(FirstWidth + 0.3f * front, FirstWidth, FrontWidth), glow, LagPerRho, LagSpread, Trail);
                Axis.TimeAxisLayer.SceneAlpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(RulerFrom, RulerBy, front));
                if (waiting != null && front > GraphReveal.Length + LagPerRho * PeopleOut) Arrived();

                // the camera rides where the newest shell opens, and rises by as many e-folds a second as it goes on; then the whole view takes over
                float handoff = GraphWarp.BasePath.SigmaHandoff, way = Mathf.Clamp01(front / handoff);
                if (letGo < 0 && front > LetsGoAt) letGo = t;
                float whole = letGo < 0 ? 0 : Smoother(Mathf.InverseLerp(letGo, seconds, t));
                float distance = to.Distance * Mathf.Exp(Mathf.Lerp(Mathf.Lerp(Mathf.Log(FirstDistance), Mathf.Log(RideDistance), way), 0, whole));
                Vector3 opened = GraphWarp.NormalAt(ArcAt(Mathf.Min(front, handoff) * 0.5f), GraphWarp.Current);
                opened *= Aside * distance * Mathf.SmoothStep(0, 1, front / AsideBy);
                tip = Vector3.Lerp(tip, Tip(Mathf.Min(front, handoff + RidesOn)) + opened, 1 - Mathf.Exp(-step * 4));
                root.Rig.SetPose(new CameraPose
                {
                    Target = Vector3.Lerp(tip, to.Target, whole),
                    Yaw = Mathf.Lerp(from.Yaw, to.Yaw, Mathf.Max(way, whole)),
                    Pitch = Mathf.Lerp(from.Pitch, to.Pitch, Mathf.Max(way, whole)),
                    Distance = distance
                });
                yield return null;
            }

            // skipped: into the view it would have ended on, unless the same key has asked for another
            if (t < seconds && root.CurrentPreset == end) root.Rig.FlyTo(to, 0.8f);
            running = null;
            Finish();
        }

        static float Smoother(float x) => x * x * x * (x * (6 * x - 15) + 10);

        /// <summary>
        /// Where the eye rides at an arc length along the base path from the Big Bang: on our own line where all begins, risen to life's by
        /// the time the front reaches the human branch.
        /// </summary>
        static Vector3 Tip(float sigma) =>
            GraphWarp.ToWorld(ArcAt(sigma), Mathf.Lerp(GraphStyle.MatterY, GraphStyle.LifeY, sigma / GraphWarp.BasePath.SigmaHandoff), 0);

        /// <summary>The arc at a length along the base path from the Big Bang.</summary>
        static float ArcAt(float sigma)
        {
            float u;
            if (sigma <= GraphWarp.BasePath.SigmaHandoff)
            {
                u = 1f - sigma / GraphWarp.BasePath.SigmaPerArc;
            }
            else
            {
                double lnYa = GraphWarp.BasePath.LnHandoffC - (sigma - GraphWarp.BasePath.SigmaHandoff) / GraphWarp.BasePath.SigmaPerLn;
                u = DeepTime.Arc(Math.Max(Math.Exp(lnYa) - GraphWarp.BasePath.BranchLogOffset, 0.0));
            }

            return Mathf.Clamp(u, 1e-4f, 1f);
        }

        static bool SkipPressed()
        {
            if (CameraRig.InputLocked) return false;
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
            return PointerInput.IsXr && PointerInput.PressedThisFrame;
        }

        void Arrived()
        {
            if (waiting != null) waiting.SetActive(true);
            waiting = null;
        }

        void Finish()
        {
            SpiralActive = false;
            if (silencedAll)
            {
                silencedAll = false;
                if (LabelSystem.Silenced == SilenceAll) LabelSystem.Silenced = null;
                root.Labels.MarkDirty();
            }
            if (!Playing) return;
            Playing = false;
            Arrived();
            GraphReveal.Off();
            ExpansionGridLayer.GenesisPeel = -1f;
            RootsLayer.GenesisShowcase = RootsLayer.GenesisBloom = RootsLayer.GenesisEquations = RootsLayer.GenesisCenter = 0f;
            Axis.TimeAxisLayer.SceneAlpha = 1;
            root.Labels.DataLabelsHidden = labelsWereHidden || Frontier.FrontierRoot.Here;
            if (root.Bloom != null && bloomBase > 0) root.Bloom.intensity.Override(bloomBase);
            if (flare != null) Destroy(flare.gameObject);
            if (flareMat != null) Destroy(flareMat);
            flare = null;
            flareMat = null;
        }

        // ------------------------------------------------------------------ the point

        /// <summary>Width of the point's quad, in distances of the first camera.</summary>
        const float FlareSize = 1.3f;

        static readonly int LightId = Shader.PropertyToID("_Light");

        void BuildFlash(Vector3 at, float distance)
        {
            if (flare != null) Destroy(flare.gameObject);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Big Bang";
            Destroy(quad.GetComponent<Collider>());
            flareMat = new Material(Shader.Find("Why/SpaceFlash"));
            MeshRenderer mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = flareMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            flare = quad.transform;
            flare.SetParent(transform, false);
            flare.position = at;
            flare.localScale = Vector3.one * (distance * FlareSize);
        }
    }
}
