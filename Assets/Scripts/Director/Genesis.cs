using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Why.Director
{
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
            Frontier.FrontierShots.Setting("grow", v => Play(float.Parse(v, System.Globalization.CultureInfo.InvariantCulture), root.CurrentPreset, false));
            if (Disabled) return;
            DirectorMode director = root.Modules.OfType<DirectorMode>().FirstOrDefault();
            if (director != null && director.TourRunning) return; // the tour's first stop plays it
            Play(IntroSeconds, null, true);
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
            if (!Playing) return;
            Playing = false;
            Arrived();
            GraphReveal.Off();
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
