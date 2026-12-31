using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace Why
{
    /// <summary>
    /// A UI or behavior module (HUD, director, loading screen...). Discovered by reflection and created
    /// by <see cref="GraphRoot"/>, so modules never need to be wired into the scene by hand.
    /// </summary>
    public abstract class GraphModule : MonoBehaviour
    {
        public virtual int Order => 0;

        /// <summary>Called right after creation, before loading starts.</summary>
        public virtual void Init(GraphRoot root) { }

        /// <summary>Called once every layer is uploaded.</summary>
        public virtual void OnLoaded(GraphRoot root) { }
    }

    /// <summary>
    /// Bootstraps the causality graph: camera and post-processing, layers and modules, asynchronous
    /// loading, and focus transitions between <see cref="ViewPresets"/>. It also follows the shape of the
    /// screen (<see cref="ScreenLayout"/>): when it flips between landscape and portrait the current view is
    /// re-framed for the new shape, and V toggles a 9:16 window for recording phone videos.
    /// </summary>
    public sealed class GraphRoot : MonoBehaviour
    {
        /// <summary>Seconds the camera takes to re-frame the view after the screen changes orientation.</summary>
        public const float ReframeSeconds = 0.9f;

        /// <summary>
        /// Which graph this root builds (<see cref="GraphScene"/>): "why" (the causality graph) or "economy". Only
        /// layers and modules that belong to it are created (<see cref="GraphScenesAttribute"/>).
        /// </summary>
        [SerializeField] string scene = GraphScene.Why;

        public static GraphRoot Instance { get; private set; }

        public CameraRig Rig { get; private set; }

        /// <summary>The runtime bloom (Genesis surges it for the Big Bang's flash).</summary>
        public Bloom Bloom { get; private set; }

        /// <summary>Keeps the hue of light that piles up (null in the hills, which are drawn below what clips).</summary>
        public HueGuard Hue { get; private set; }
        public LabelSystem Labels { get; private set; }
        public GraphContext Context { get; private set; }
        public IReadOnlyList<GraphLayer> Layers => layers;
        public IReadOnlyList<GraphModule> Modules => modules;

        public bool IsLoaded { get; private set; }
        public float LoadProgress { get; private set; }
        public string LoadStatus { get; private set; } = "Starting";
        public double LoadSeconds { get; private set; }
        public ViewPreset CurrentPreset { get; private set; }

        /// <summary>When false, number keys do not change the focus (e.g. while the director runs).</summary>
        public bool AllowPresetKeys { get; set; } = true;

        public event Action Loaded;
        public event Action<ViewPreset> FocusChanged;

        /// <summary>Raised when something (HUD button, key) asks for the guided tour.</summary>
        public event Action TourRequested;

        /// <summary>
        /// Raised (in LateUpdate, once every canvas has been re-scaled) after the screen flipped between landscape
        /// and portrait and the current preset has been re-framed; e.g. the director re-frames its step.
        /// </summary>
        public event Action OrientationChanged;

        /// <summary>Set by the director while the guided tour runs (HUD dims its own controls).</summary>
        public bool TourActive { get; set; }

        public void RequestTour() => TourRequested?.Invoke();

        readonly List<GraphLayer> layers = new List<GraphLayer>();
        readonly List<GraphModule> modules = new List<GraphModule>();
        int layoutVersion, orientationVersion;
        bool reframePending;

        void Awake()
        {
            Instance = this;
            switching = false;
            GraphScene.Set(scene);
            Anchors.Clear();
            Highlighter.Reset();
            Humans.HumansLod.Publish(0, "");        // what one line stands for is said anew by the layers of this scene, if at all
            GraphWarp.Set(WarpState.Polar);
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;

            // the first view, the canvases and the modules' layouts all depend on the shape of the screen
            ScreenLayout.Refresh();
            layoutVersion = ScreenLayout.Version;
            orientationVersion = ScreenLayout.OrientationVersion;

            SetupCamera();
            SetupPostProcessing();

            Labels = new GameObject("Labels").AddComponent<LabelSystem>();
            Labels.transform.SetParent(transform, false);
            Labels.Init(Rig);

            Context = new GraphContext { NowYear = DeepTime.NowYear, Labels = Labels, Root = transform };

            foreach (Type t in FindTypes<GraphLayer>().OrderBy(t => t.FullName))
            {
                GameObject go = new GameObject(t.Name);
                go.transform.SetParent(transform, false);
                layers.Add((GraphLayer)go.AddComponent(t));
            }

            layers.Sort((a, b) => a.Order.CompareTo(b.Order));

            foreach (Type t in FindTypes<GraphModule>().OrderBy(t => t.FullName))
            {
                GameObject go = new GameObject(t.Name);
                go.transform.SetParent(transform, false);
                modules.Add((GraphModule)go.AddComponent(t));
            }

            modules.Sort((a, b) => a.Order.CompareTo(b.Order));
            foreach (GraphModule m in modules)
            {
                // one module failing to start must not leave the ones after it uninitialized
                try
                {
                    m.Init(this);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Why] {m.GetType().Name}.Init failed: {e}");
                }
            }
        }

        IEnumerator Start()
        {
            CurrentPreset = ViewPresets.Initial;
            GraphWarp.Set(CurrentPreset.Warp());
            Rig.SetPose(CurrentPreset.Pose());

            Stopwatch sw = Stopwatch.StartNew();

            // 1. text assets (main thread)
            LoadStatus = "Reading";
            HashSet<string> paths = new HashSet<string>();
            foreach (GraphLayer layer in layers)
            {
                foreach (string p in layer.RequiredTexts) paths.Add(p);
            }

            foreach (string p in paths)
            {
                TextAsset ta = Resources.Load<TextAsset>(p);
                if (ta == null)
                {
                    Debug.LogWarning($"[Why] missing text resource '{p}'");
                    continue;
                }

                Context.SetText(p, ta.text);
                Resources.UnloadAsset(ta);
            }

            foreach (string p in layers.SelectMany(l => l.RequiredBytes).Distinct())
            {
                TextAsset ta = Resources.Load<TextAsset>(p);
                if (ta == null)
                {
                    Debug.LogWarning($"[Why] missing binary resource '{p}'");
                    continue;
                }

                Context.SetBytes(p, ta.bytes);
                Resources.UnloadAsset(ta);
            }

            double read = sw.Elapsed.TotalSeconds;
            LoadProgress = 0.1f;

            // 2. prepare the layers on worker threads. One that says what it needs starts as soon as that stands; any other waits for
            // all of the tens below its own (below Order 30, axis, matter, life and the human world, none waits). A ten that stands
            // ready goes to the graphics card meanwhile, for a share of every frame
            LoadStatus = "Working out the paths";
            int uploaded = 0, count = layers.Count;
            work = new Work[count];
            Context.OnShared = () => Begin(sw);
            Begin(sw);
            while (true)
            {
                int done = 0, open = int.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    if (work[i].Done) done++;
                    else open = Mathf.Min(open, Ten(layers[i]));
                }

                if (done == count) break;
                uploaded = UploadSome(uploaded, layers.TakeWhile(l => Ten(l) < open).Count());
                LoadProgress = 0.1f + 0.85f * (done + uploaded) / (2 * count);
                yield return null;
            }

            Context.OnShared = null;

            // 3. upload what is left (main thread)
            double prepared = sw.Elapsed.TotalSeconds;
            LoadStatus = "Drawing";
            while (uploaded < count)
            {
                uploaded = UploadSome(uploaded, count);
                LoadProgress = 0.1f + 0.85f * (count + uploaded) / (2 * count);
                yield return null;
            }

            LoadSeconds = sw.Elapsed.TotalSeconds;
            LoadProgress = 1;
            LoadStatus = "Ready";
            IsLoaded = true;
            Debug.Log($"[Why] graph loaded in {LoadSeconds:0.00} s ({layers.Count} layers, {Anchors.All().Count} anchors)");
            Debug.Log($"[Why] loading: read after {read:0.00} s, prepared after {prepared:0.00} s, {uploadMs / 1000:0.00} s of uploads; the longest: " +
                      string.Join(", ", uploads.OrderByDescending(u => u.ms).Take(24).Select(u => $"{u.name} {u.ms:0}")));
            Debug.Log("[Why] preparing: " + string.Join(", ", Enumerable.Range(0, count).OrderByDescending(i => work[i].To - work[i].From).Take(24)
                .Select(i => $"{layers[i].GetType().Name} {1000 * (work[i].To - work[i].From):0} from {work[i].From:0.00}")));
            work = null;

            Labels.MarkDirty();
            foreach (GraphModule m in modules)
            {
                // modules that removed themselves (desktop-only, headset-only, smoke test) are skipped
                if (m == null) continue;
                try
                {
                    m.OnLoaded(this);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Why] {m.GetType().Name}.OnLoaded failed: {e}");
                }
            }
            Loaded?.Invoke();
            // the first view was chosen before the layers stood: tell them now
            if (CurrentPreset != null) foreach (GraphLayer layer in layers.Except(broken)) layer.OnFocus(CurrentPreset);
        }

        /// <summary>
        /// Layers that failed while they were built, for want of a data file, say. They stay dark, and the rest goes on: one that throws
        /// in every frame would stop all that come after it, and the keys.
        /// </summary>
        readonly HashSet<GraphLayer> broken = new HashSet<GraphLayer>();

        /// <summary>
        /// Main-thread time a frame of the loading gives to uploads (ms); a layer that takes longer has a frame of its own. Before the
        /// eyes stands a still card with a thin bar, so it may be long, except in a headset, where the card has to follow the head.
        /// </summary>
        double UploadMs => Rig.XrOrigin != null ? 8 : 40;

        /// <summary>How long each layer's Upload took, for the line in the log.</summary>
        readonly List<(string name, double ms)> uploads = new List<(string name, double ms)>();

        double uploadMs;

        /// <summary>A layer's Prepare: whether it has begun, whether it is done, and when (seconds of the loading).</summary>
        struct Work
        {
            public bool Begun;
            public volatile bool Done;
            public double From, To;
        }

        /// <summary>One for each of the layers, while they are prepared.</summary>
        Work[] work;

        static int Ten(GraphLayer l) => l.Order < 30 ? 0 : l.Order / 10;

        /// <summary>Starts every layer that waits for nothing any more. Called at first, and on any thread when something new stands.</summary>
        void Begin(Stopwatch sw)
        {
            Work[] all = work;
            if (all == null) return;
            lock (all)
            {
                int open = int.MaxValue;
                for (int i = 0; i < all.Length; i++) if (!all[i].Done) open = Mathf.Min(open, Ten(layers[i]));
                for (int i = 0; i < all.Length; i++)
                {
                    GraphLayer layer = layers[i];
                    if (all[i].Begun || Ten(layer) > open && !(layer.Needs is string[] keys && keys.All(Context.Has))) continue;
                    int at = i;
                    all[i].Begun = true;
                    Task.Run(() =>
                    {
                        all[at].From = sw.Elapsed.TotalSeconds;
                        try
                        {
                            layer.Prepare(Context);
                        }
                        catch (Exception e)
                        {
                            lock (broken) broken.Add(layer);
                            Debug.LogError($"[Why] {layer.GetType().Name}.Prepare failed: {e}");
                        }

                        all[at].To = sw.Elapsed.TotalSeconds;
                        all[at].Done = true;
                        Begin(sw);
                    });
                }
            }
        }

        /// <summary>
        /// Uploads prepared layers in their order, from <paramref name="next"/> up to <paramref name="end"/>, for one frame's share of
        /// time, and returns the first one still to come. A layer's Upload may read what its own and lower tiers prepared.
        /// </summary>
        int UploadSome(int next, int end)
        {
            Stopwatch frame = Stopwatch.StartNew();
            while (next < end && frame.Elapsed.TotalMilliseconds < UploadMs)
            {
                GraphLayer layer = layers[next++];
                lock (broken) if (broken.Contains(layer)) continue;        // its Prepare failed: there is nothing to draw
                double from = frame.Elapsed.TotalMilliseconds;
                try
                {
                    layer.Upload(Context);
                }
                catch (Exception e)
                {
                    lock (broken) broken.Add(layer);
                    Debug.LogError($"[Why] {layer.GetType().Name}.Upload failed: {e}");
                }

                double ms = frame.Elapsed.TotalMilliseconds - from;
                uploads.Add((layer.GetType().Name, ms));
                uploadMs += ms;
                if (ms > 50) Debug.Log($"[Why] {layer.GetType().Name}.Upload {ms:0} ms");
            }

            return next;
        }

        void Update()
        {
            float dt = GraphTime.Delta;
            // first, so every layer's Tick and every material see this frame's moment on the clock that never stops
            FlowClock.Tick();
            FollowScreen();
            GraphWarp.Tick(dt);
            Highlighter.Tick(dt);

            if (IsLoaded && LayerClock.On)
            {
                foreach (GraphLayer layer in layers)
                {
                    long t0 = Stopwatch.GetTimestamp();
                    if (!broken.Contains(layer)) layer.Tick(Context, Rig);
                    LayerClock.AddLayer(layer.GetType().Name, Stopwatch.GetTimestamp() - t0);
                }
            }
            else if (IsLoaded)
            {
                foreach (GraphLayer layer in layers)
                {
                    if (!broken.Contains(layer)) layer.Tick(Context, Rig);
                }
            }

            LayerClock.EndFrame();

            Keyboard kb = UI.HudKit.TypingInField() ? null : Keyboard.current;          // what is typed into a field is meant for the field
            if (kb != null && kb.vKey.wasPressedThisFrame) ScreenLayout.ToggleVertical();
            if (kb != null && kb.tabKey.wasPressedThisFrame && IsLoaded) OpenOtherScene();
            if (kb != null && AllowPresetKeys && IsLoaded)
            {
                foreach (ViewPreset p in ViewPresets.All)
                {
                    if (p.Key == KeyCode.None) continue;
                    if (KeyPressed(kb, p.Key)) Focus(p);
                }
            }
        }

        void LateUpdate()
        {
            // after every canvas scaler has run this frame, so listeners measure the new canvas sizes
            if (!reframePending) return;
            reframePending = false;
            Reframe();
        }

        /// <summary>
        /// Labels re-place when the screen changes size (the camera may not move); a flip between landscape and
        /// portrait re-frames the view in LateUpdate.
        /// </summary>
        void FollowScreen()
        {
            ScreenLayout.Refresh();
            if (layoutVersion == ScreenLayout.Version) return;
            layoutVersion = ScreenLayout.Version;
            Labels.MarkDirty();
            if (orientationVersion == ScreenLayout.OrientationVersion) return;
            orientationVersion = ScreenLayout.OrientationVersion;
            reframePending = true;
            // seen before any layer has sent the camera to the new shape
            Leaves = Rig.Flying && CurrentPreset != null && CurrentPreset.Id != Frontier && Mathf.Abs(Rig.Goal.Distance - sent.Distance) < 1e-3f && (Rig.Goal.Target - sent.Target).sqrMagnitude < 1e-4f;
        }

        CameraPose sent;

        /// <summary>The window was turned while the camera is on its way to another view than the present: it goes on to it.</summary>
        public bool Leaves { get; private set; }

        /// <summary>
        /// Re-applies the current preset for the new screen shape (presets frame differently in portrait) without
        /// announcing a focus change, then tells the modules.
        /// </summary>
        void Reframe()
        {
            // the places the ways of seeing were left in belong to the old shape
            for (int i = 0; i < 3; i++) Why.Frontier.FrontierMode.Forget((Why.Frontier.Mode)i);
            if (CurrentPreset != null)
            {
                GraphWarp.AnimateTo(CurrentPreset.Warp(), ReframeSeconds);
                // under the Tree and "What next" their stages have sent the camera to the new shape in this frame's Update already (an arm
                // that is picked has its own pose, above the card): nothing is sent after it
                bool leaving = Rig.Leaving, present = Why.Frontier.FrontierRoot.Ready && Why.Frontier.FrontierRoot.Here && !Leaves && !leaving;
                if (!present)
                {
                    // on the way out of something told the rig takes no other flight; this one is the same, to the new shape
                    Rig.Leaving = false;
                    Rig.FlyTo(CurrentPreset.Pose(), ReframeSeconds);
                    Rig.Leaving = leaving;
                }
                else if (Why.Frontier.FrontierMode.Now == Why.Frontier.Mode.Where) Rig.FlyTo((ViewPresets.Get(Frontier) ?? CurrentPreset).Pose(), ReframeSeconds);
                foreach (GraphLayer layer in layers.Except(broken)) layer.OnFocus(CurrentPreset);
            }

            OrientationChanged?.Invoke();
        }

        static bool KeyPressed(Keyboard kb, KeyCode code)
        {
            switch (code)
            {
                case KeyCode.Alpha1: return kb.digit1Key.wasPressedThisFrame;
                case KeyCode.Alpha2: return kb.digit2Key.wasPressedThisFrame;
                case KeyCode.Alpha3: return kb.digit3Key.wasPressedThisFrame;
                case KeyCode.Alpha4: return kb.digit4Key.wasPressedThisFrame;
                case KeyCode.Alpha5: return kb.digit5Key.wasPressedThisFrame;
                case KeyCode.Alpha6: return kb.digit6Key.wasPressedThisFrame;
                case KeyCode.Alpha7: return kb.digit7Key.wasPressedThisFrame;
                case KeyCode.Alpha8: return kb.digit8Key.wasPressedThisFrame;
                case KeyCode.Alpha9: return kb.digit9Key.wasPressedThisFrame;
                case KeyCode.Alpha0: return kb.digit0Key.wasPressedThisFrame;
                default: return false;
            }
        }

        /// <summary>Seconds the screen takes to fade to the background before the other scene opens.</summary>
        const float SceneFadeSeconds = 0.35f;

        /// <summary>Above every canvas of the scene, the loading card's included.</summary>
        const int SceneFadeOrder = 31000;

        /// <summary>A switch is under way: a second press of Tab (or the menu's button) waits for it.</summary>
        static bool switching;

        /// <summary>
        /// Tab (or the headset menu): from anywhere in time to the present, <see cref="Frontier"/>, and back to where one was. From the
        /// economy's archive and the life-story scene it returns to the universe. <see cref="OpenScene(string)"/> opens a scene by name.
        /// </summary>
        public static void OpenOtherScene()
        {
            if (GraphScene.IsEconomy || GraphScene.IsPersonal) OpenScene(GraphScene.Why);
            else if (Instance != null) Instance.ToThePresentAndBack();
        }

        /// <summary>The view of the present, opened up as land.</summary>
        public const string Frontier = "frontier";

        /// <summary>The view of the clock one leaves for the present, so that the same key leads back. The rules, which lead to it and back too, are none: they
        /// are passed over, or the two would only lead to each other.</summary>
        ViewPreset cameFrom;

        static bool Passing(ViewPreset preset) => preset.Id == Frontier || preset.Id == Laws.RootsFrame.View;

        void ToThePresentAndBack()
        {
            if (CurrentPreset != null && CurrentPreset.Id == Frontier)
            {
                Back();
                return;
            }

            // a tour keeps the screen for itself: the present would open without its interface, and the film of the beginning would pull the camera back
            if (TourActive) Director.DirectorMode.Current?.ExitTour();
            Focus(Frontier);
        }

        /// <summary>
        /// The way out of the present, to where one came from: the view Tab left, or, where the present was come to by the wheel, the view
        /// that still counts as the one looked at.
        /// </summary>
        public void Back() => Focus(CurrentPreset != null && CurrentPreset.Id != Frontier ? CurrentPreset : cameFrom ?? ViewPresets.Initial);

        /// <summary>Opens a named scene ("Why", "Economy", or "Personal") with a smooth fade on desktop.</summary>
        public static void OpenScene(string next)
        {
            if (string.IsNullOrWhiteSpace(next)) return;
            if (Instance == null || Xr.XrSession.Active)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(next);
                return;
            }

            if (switching) return;
            switching = true;
            Instance.StartCoroutine(Instance.FadeTo(next));
        }

        IEnumerator FadeTo(string next)
        {
            AsyncOperation load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(next);
            if (load == null)
            {
                switching = false;
                yield break;
            }

            load.allowSceneActivation = false;
            Canvas canvas = UiFactory.CreateCanvas("Scene fade", SceneFadeOrder, transform);
            Image veil = UiFactory.Rect(canvas.transform, "Veil").Fill().gameObject.AddComponent<Image>();
            Color c = GraphStyle.Background;
            for (float t = 0; t < SceneFadeSeconds; t += Time.unscaledDeltaTime)
            {
                c.a = t / SceneFadeSeconds;
                veil.color = c;
                yield return null;
            }

            c.a = 1;
            veil.color = c;
            load.allowSceneActivation = true;
        }

        /// <summary>Re-scale the graph to a preset: animates the warp and flies the camera.</summary>
        public void Focus(ViewPreset preset, float seconds = 2.2f)
        {
            if (preset == null) return;
            if (Passing(preset) && CurrentPreset != null && !Passing(CurrentPreset)) cameFrom = CurrentPreset;
            CurrentPreset = preset;
            GraphWarp.AnimateTo(preset.Warp(), seconds);
            Rig.Leaving = false;
            Rig.FlyTo(preset.Pose(), seconds);
            sent = Rig.Goal;
            foreach (GraphLayer layer in layers.Except(broken)) layer.OnFocus(preset);
            FocusChanged?.Invoke(preset);
        }

        public void Focus(string presetId, float seconds = 2.2f) => Focus(ViewPresets.Get(presetId), seconds);

        void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Xr.XrSession.Active ? new Color(0f, 0f, 0f, 1f) : GraphStyle.Background;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.fieldOfView = CameraRig.FieldOfView;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = false;

            Rig = cam.GetComponent<CameraRig>();
            if (Rig == null) Rig = cam.gameObject.AddComponent<CameraRig>();
        }

        ScreenSpaceReflectionVolumeSettings mirror;

        /// <summary>
        /// The sea of the present as a dark mirror (Why/FrSea; URP's reflections of what is on the screen). It costs a desktop's card
        /// about a millisecond wherever it is on, so it is on only while that sea is in sight, and never on a phone or a headset.
        /// </summary>
        public bool Mirror
        {
            get => mirror != null && mirror.mode.value != ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled;
            set
            {
                if (mirror != null && value != Mirror)
                    mirror.mode.Override(value ? ScreenSpaceReflectionVolumeSettings.ReflectionMode.OpaquesAndTransparents : ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
            }
        }

        void SetupMirror(VolumeProfile profile)
        {
            // off has to be said, or the renderer's feature mirrors in every view
            ScreenSpaceReflectionVolumeSettings m = profile.Add<ScreenSpaceReflectionVolumeSettings>(true);
            m.mode.Override(ScreenSpaceReflectionVolumeSettings.ReflectionMode.Disabled);
            if (Xr.XrSession.Active || SystemInfo.deviceType == DeviceType.Handheld || !SystemInfo.supportsComputeShaders || SystemInfo.graphicsMemorySize < 3000) return;
            mirror = m;
            // the past frames smooth it: without them the picture in the water flickers while the camera turns
            m.temporalFiltering.Override(true);
            m.resolution.Override(ScreenSpaceReflectionVolumeSettings.Resolution.Half);
            m.upscalingMethod.Override(ScreenSpaceReflectionVolumeSettings.UpscalingMethod.Bilateral);
            m.marchingMethod.Override(ScreenSpaceReflectionVolumeSettings.MarchingMethod.Hierarchical);
            m.maxRaySteps.Override(64);
            m.objectThickness.Override(0.01f);
            m.clampReflectedColor.Override(true);
            m.maxColorValue.Override(0.85f);
            m.screenEdgeFadeDistance.Override(0.12f);
            m.reflectSky.Override(false);
        }

        void SetupPostProcessing()
        {
            GameObject go = new GameObject("PostProcessing");
            go.transform.SetParent(transform, false);
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            Bloom bloom = profile.Add<Bloom>(true);
            Bloom = bloom;
            // The hills draw their data at intensity 1 at most and keep HDR for what the pointer holds (hover, selection),
            // so their bloom starts above 1: a highlight, not the default state. A strong bloom that starts below 1 turns
            // every overlap of the dense hills white, and the hues that carry their meaning go with it.
            bool hills = GraphScene.IsEconomy && Economy.EconomyLayouts.UseHills;
            bloom.threshold.Override(hills ? 1.1f : 0.9f);
            bloom.intensity.Override(1.15f);
            bloom.scatter.Override(0.72f);
            // a headset renders two eyes at 72-90 Hz on a phone GPU: cheaper bloom, no vignette (it would sit on the eyes)
            bool xr = Xr.XrSession.Active;
            bloom.highQualityFiltering.Override(!xr);
            // a glow that dies away in the dark falls through a few dozen shades only: a fine noise hides their edges, which show
            // as rings around every light. The hills' colours are measured to the last step, so they stay as drawn
            Rig.GetComponent<Camera>().GetUniversalAdditionalCameraData().dithering = !hills && !xr;

            // The hills carry their meaning in hue, drawn LDR (intensity 1 at most) in the palette's sRGB targets
            // (EconomyStyle.Roles, spec 3.2), so their frame is left as drawn: a tonemapper compresses light colours (Neutral
            // maps linear 1.0 to 0.63) and draws touching pairs under the palette's floors (PaletteCheck, -smokeextra palette).
            // The universe keeps it for its additive HDR light.
            Tonemapping tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(hills ? TonemappingMode.None : TonemappingMode.Neutral);

            if (!xr)
            {
                // no vignette over the hills: it darkens the marks toward the frame's edges and draws touching pairs under the
                // palette's floors there (PaletteCheck reads them at the centre and toward the edges)
                if (!hills)
                {
                    Vignette vignette = profile.Add<Vignette>(true);
                    vignette.intensity.Override(0.32f);
                    vignette.smoothness.Override(0.45f);
                }
            }
            else if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                // nothing samples the depth texture; MSAA keeps the thin lines clean in the lenses
                urp.supportsCameraDepthTexture = false;
                urp.msaaSampleCount = 4;
                urp.renderScale = 1f;
            }

            SetupMirror(profile);
            volume.sharedProfile = profile;
            if (!hills) Hue = HueGuard.Attach(Rig.GetComponent<Camera>());
        }

        static IEnumerable<Type> FindTypes<T>()
        {
            Type baseType = typeof(T);
            return baseType.Assembly.GetTypes()
                .Where(t => baseType.IsAssignableFrom(t) && !t.IsAbstract && GraphScene.Includes(t));
        }
    }
}
