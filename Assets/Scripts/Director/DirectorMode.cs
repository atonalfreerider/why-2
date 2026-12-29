using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Laws;
using Debug = UnityEngine.Debug;

namespace Why.Director
{
    /// <summary>
    /// Director mode: a tutor that takes the viewer through the whole graph, from the Big Bang to this
    /// moment, as a narrated guide (Data/tour.json). Each step re-scales the graph to a view preset, flies
    /// the camera to frame the step's anchor, makes the anchor and related things glow (everything else
    /// dims), and shows a narration popup on the side of the screen away from the anchor with an animated
    /// attention arrow pointing at it.
    ///
    /// Controls: T (or GraphRoot.RequestTour) starts; Right / Space / Enter = next (completes the
    /// typewriter first), Left = previous, P = pause/resume autoplay, M = mute the spoken narration, Esc =
    /// exit. Moving the camera, re-scaling from elsewhere or clicking another panel pauses autoplay (and the
    /// voice) so the viewer can look around; Next / Back return to the narration and resume it. Each stop is
    /// spoken by its recorded clip (<see cref="TourNarrator"/>) and lasts at least as long; a stop that asks
    /// the viewer to do something waits for them. A stop's cues step its view through states of its own as
    /// the narration names them. The tour is loaded and validated one frame after the graph has loaded.
    ///
    /// On a portrait screen the popup is a full-width sheet docked at the bottom (at the top only where the
    /// anchor would lie under it), and anchors are framed a little above the middle. The whole graph stands
    /// still there from stop to stop, between the pictures at the top and the sheet, and the arrow is a short
    /// one out of the dark beside its goal.
    /// When the screen flips orientation mid-tour, the current stop is re-framed and the panel re-placed.
    /// </summary>
    [GraphScenes(GraphScene.Why, GraphScene.Economy)]
    public sealed class DirectorMode : GraphModule
    {
        /// <summary>Canvas sorting order: above the HUD.</summary>
        const int SortingOrder = 50;

        const float TransitionSeconds = 2.4f;

        /// <summary>How far the camera target moves from the preset's framing toward the anchor.</summary>
        const float AnchorFraming = 0.7f;

        /// <summary>Gentler for the whole-graph overview, which must keep the clock and the branch in view.</summary>
        const float WholeGraphFraming = 0.35f;

        const float HighlightDim = 0.72f;
        const float TitleCardSeconds = 6f;

        /// <summary>The arrow appears once the camera flight has mostly settled.</summary>
        const float ArrowDelay = 1.1f;

        const float ArrowFadeIn = 0.35f;
        const float ArrowFadeOut = 0.15f;
        const float ArrowRevealSeconds = 0.7f;

        /// <summary>Seconds left on a step when autoplay resumes after it had run out.</summary>
        const float ResumeGrace = 2.5f;

        const float RelocateCooldown = 1.5f;
        const float CaptionSize = 14f;

        /// <summary>The plate behind the arrow's caption (its alpha at full caption alpha): the scene's lines, the Now post and
        /// the anchor's own label otherwise show through the text where the ring sits on bright content. Near opaque: at 0.85
        /// the ring of one of the stop's other highlights still showed between "million" and "years" (the Cambrian's).</summary>
        static readonly Color CaptionPlateColor = new Color(0.02f, 0.027f, 0.047f, 0.95f);

        /// <summary>The caption plate's margin around the text (canvas units, across and up). Up only 1: the line box (1.35 em)
        /// already leaves the letters about 4 units of plate above and below, and the graph's labels near it stand clear of a
        /// thinner plate: at 3 its edges cut 1.5 px off the Milky Way stop's "Cosmic inflation" and 2.4 px off the asteroid
        /// stop's "100 Ma".</summary>
        static readonly Vector2 CaptionPlateMargin = new Vector2(7f, 1f);

        /// <summary>
        /// Portrait: anchors are framed this far (normalized device y) above the middle of the screen (58% of the
        /// height), so a bottom sheet of up to ~45% of the height stays clear of them.
        /// </summary>
        const float PortraitAnchorLift = 0.16f;
        /// <summary>The economy's views whose picture lay under the upright card, and how far (normalized device y) their
        /// middle, or their stop's anchor, is raised, each by what brings it over the card without its top leaving the
        /// screen. (The mobility ladder's upright sheet fits itself over the card instead.)</summary>
        static readonly (string View, float Lift)[] UnderTheCard =
            { ("money", .4f), ("companies", .3f), ("social", .4f), ("people", .36f), ("capture", .36f), ("rivers", .26f), ("ladder", .32f) };

        /// <summary>The economy's views whose picture ran under the card at the left of a wide screen: how far to the right they
        /// stand at their stops, and how far their own picture reaches from the middle, so that a narrower screen cuts none of it
        /// off (both of half the screen's height).</summary>
        static readonly (string View, float Right, float Reach)[] BesideTheCard =
            { ("companies", .18f, 1.17f), ("advantage", .28f, 1.45f), ("rivers", .13f, 1.51f), ("mobility", .41f, 1.32f) };

        /// <summary>How far to the right of the middle a view's picture stands at its stop on this screen (of half the screen's
        /// height); 0 where it stands as outside the tour.</summary>
        public static float BesideCard(string view)
        {
            if (!ScreenLayout.IsPortrait && !Xr.XrSession.Active)
                foreach (var beside in BesideTheCard)
                    if (beside.View == view) return Mathf.Max(0, Mathf.Min(beside.Right, ScreenLayout.Aspect - beside.Reach));
            return 0;
        }

        /// <summary>How far an upright stop on this view is raised, <paramref name="otherwise"/> for a view not named above.</summary>
        static float LiftOver(string view, float otherwise)
        {
            foreach (var under in UnderTheCard)
                if (under.View == view) return under.Lift;
            return otherwise;
        }

        /// <summary>Portrait: views pitched at least this much (degrees) lift their anchor by sliding along the ground.</summary>
        const float LiftAlongGroundPitch = 45f;

        /// <summary>Highlight markers are dropped where the lens has faded the content below this.</summary>
        const float MarkerMinVisibility = 0.15f;

        /// <summary>Our lineage through the three levels, lit on the end card.</summary>
        static readonly string[] LineageKeys = { "matter:_lineage", "clade:_lineage", "civ:_lineage" };

        /// <summary>What glows on the economy tour's end card: the players who own (the 1% and business owners) and the crown.</summary>
        static readonly string[] EconomyEndKeys = { "land:owners", "land:crown" };

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect;
        TourPanel panel;
        AttentionArrow arrow;
        TextMeshProUGUI caption;
        Image captionPlate;
        float captionWidth, brokenWidth;
        string captionLine, captionBroken; // in one line, and in two for where one has no room beside the ring
        bool captionTwo;

        /// <summary>The ring at the arrow's tip as a block that moves the graph's labels aside (LabelSystem.MoveAside) while it shows; the arrow itself does so by <see cref="ArrowInTheWay"/>.</summary>
        RectTransform ringKeepOut;

        /// <summary>On the clock names and dates stand close together: there none comes so near to the arrow (its breadth) or to its ring (the room about it) that it would be read as theirs (canvas units).</summary>
        const float ClockBreadth = 30f, ClockRoom = 12f;

        static bool OnClock => GraphWarp.Target.Unroll < 0.5f;

        /// <summary>How broad the arrow is with its head, and a little (canvas units).</summary>
        const float ArrowBreadth = 16f;

        /// <summary>The arrow leaves its card over the top of it, where a straight one would run through what the stop shows (<see cref="TourStep.Arrow"/>).</summary>
        bool targetOverTop, arrowOverTop;

        // the step's own arrow caption, and the one the arrow shows (switched with the target while it is invisible)
        string targetCaption, arrowCaption;

        // the view state (ViewVariants) the current stop's cues have shown, so leaving the stop can return the view to its default
        ViewVariants.Entry cueView;
        int cueShown = -1;

        readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        TourScript script;
        List<ResolvedStep> steps;

        /// <summary>Current stop: -1 = title card, steps.Count = end card.</summary>
        int index;

        bool active, startRequested, autoplay, pausedByViewer, focusing, savedPresetKeys, attentionShown;
        float stepAge, autoClock, stepDuration, relocateTimer;
        TourNarrator narrator;

        /// <summary>A law's card is open over the tour, which waits; and it was the stop's own line that opened it.</summary>
        bool reading, askedLaw;

        // what the step wants the arrow to show, and what it currently shows (switched while invisible)
        Anchor target, arrowTarget;
        readonly List<Anchor> markers = new List<Anchor>();
        readonly List<Anchor> arrowMarkers = new List<Anchor>();
        int stepVersion, arrowVersion;
        float arrowAlpha, arrowReveal;

        readonly List<IdRange> ranges = new List<IdRange>();

        /// <summary>Where the stop's anchor lands when the flight ends (<see cref="TryGetTargetPoint"/>), and whether it has one.</summary>
        Vector2 stepTargetPoint;

        bool stepHasTarget;

        public override int Order => 50;

        /// <summary>True while the guided tour runs.</summary>
        public bool TourRunning => active;

        /// <summary>True on the tour's closing card (after the last stop).</summary>
        public bool AtEndCard => active && steps != null && index >= steps.Count;

        /// <summary>The anchor the current step points at (null between steps and outside the tour); headsets mark it in 3D.</summary>
        public Anchor AttentionTarget => active ? target : null;

        /// <summary>"Next" from a controller button: completes the typewriter first, then moves on.</summary>
        public void NextStep() => Next();

        /// <summary>"Back" from a headset button.</summary>
        public void PreviousStep() => Previous();

        /// <summary>Shows the whole text of the card at once (the smoke test captures cards complete).</summary>
        public void CompleteTyping() => panel.CompleteTyping();

        /// <summary>The stop on screen (-1: the title card; the number of stops: the end card).</summary>
        public int CurrentStep => active ? index : -1;

        /// <summary>The id of the stop on screen (null on the cards and outside the tour).</summary>
        public string CurrentStepId => active && steps != null && index >= 0 && index < steps.Count ? steps[index].Step.Id : null;

        /// <summary>The time into the current stop of its last cue (0 when it has none or one at its start), for the smoke
        /// test's second frame of a stop whose picture changes with the narration.</summary>
        public float CurrentStepLastCue => active && steps != null && index >= 0 && index < steps.Count && steps[index].Step.Cues.Count > 0
            ? steps[index].Step.Cues.Max(c => c.At) : 0;

        /// <summary>The view of the stop on screen (null on the cards and outside the tour).</summary>
        public string CurrentPresetId => active && steps != null && index >= 0 && index < steps.Count ? steps[index].Preset?.Id : null;

        /// <summary>The stop on screen as its script gives it (null on the cards and outside the tour): its pictures are shown
        /// beside the card (<see cref="UI.TourPictures"/>).</summary>
        public TourStep CurrentTourStep => active && steps != null && index >= 0 && index < steps.Count ? steps[index].Step : null;

        /// <summary>How long the stop on screen lasts when the tour plays on its own (its narration and the pause after it, s);
        /// 0 on the cards and outside the tour.</summary>
        public float CurrentStepSeconds => CurrentTourStep != null ? stepDuration : 0;

        /// <summary>
        /// Where the stop's anchor stands once the camera's flight has ended (canvas units, origin bottom-left; on the screen's
        /// edge when it lies off screen), the point the card was placed away from, for panels that keep clear of it (the
        /// picture cards); false on the cards, at a stop without an anchor, and outside the tour.
        /// </summary>
        public bool TryGetTargetPoint(out Vector2 canvasPoint)
        {
            canvasPoint = stepTargetPoint;
            return stepHasTarget && CurrentTourStep != null;
        }

        /// <summary>The narration card's rectangle once it has slid into its slot (canvas units, origin bottom-left); false while
        /// it is hidden and outside the tour.</summary>
        public bool TryGetCardRect(out Rect rect)
        {
            rect = default;
            return active && panel != null && panel.TryGetSettledRect(CanvasSize, out rect);
        }

        /// <summary>True while the tour runs but does not advance on its own.</summary>
        public bool Paused => active && !autoplay;

        /// <summary>Play / pause from a headset button (starts the tour when it is not running).</summary>
        public void PlayPause()
        {
            if (!active) StartTour();
            else TogglePause();
        }

        /// <summary>
        /// The tour's chapters: one per view, in the order the tour first reaches it, each with the view's title and that
        /// first stop. The headset menu shows one icon per chapter.
        /// </summary>
        public IReadOnlyList<TourChapter> Chapters
        {
            get
            {
                if (root == null || !root.IsLoaded) return System.Array.Empty<TourChapter>();
                EnsureTour();
                if (chapters != null) return chapters;
                chapters = new List<TourChapter>();
                for (int i = 0; i < steps.Count; i++)
                {
                    ViewPreset p = steps[i].Preset;
                    string id = p != null ? p.Id : "";
                    // one chapter per view, where the tour first reaches it (the tour returns to some views)
                    if (chapters.Exists(c => c.PresetId == id)) continue;
                    chapters.Add(new TourChapter { PresetId = id, Title = p != null ? p.Title : steps[i].Step.Title, FirstStep = i });
                }

                return chapters;
            }
        }

        /// <summary>Plays the tour from a stop (starting it when needed), with autoplay on.</summary>
        public void PlayFrom(int stop)
        {
            if (root == null || !root.IsLoaded) return;
            if (!active) StartTour();
            SetAutoplay(true, false);
            GoTo(stop);
        }

        List<TourChapter> chapters;

        Vector2 CanvasSize => canvasRect.rect.size;

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            root.TourRequested += Asked;
            root.FocusChanged += OnFocusChanged;
            root.OrientationChanged += OnOrientationChanged;
            BuildUi();
            // for a list of pictures: tour=5 stands at the fifth stop with its whole text, 0 at the title card, one past the last at the end card
            Frontier.FrontierShots.Setting("tour", v =>
            {
                if (v == "none") ExitTour();
                else if (int.TryParse(v, out int stop)) PlayFrom(stop - 1);
            });
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            if (startRequested) StartTour();
            else StartCoroutine(ValidateNextFrame());
        }

        /// <summary>Loads and validates the tour right after loading, so tour problems are logged without starting it.</summary>
        IEnumerator ValidateNextFrame()
        {
            yield return null; // keep the few milliseconds off the frame that finishes loading
            EnsureTour();
        }

        /// <summary>Loads Data/tour.json and resolves it against the graph once (anchors exist only after loading).</summary>
        void EnsureTour()
        {
            if (steps != null) return;
            Stopwatch sw = Stopwatch.StartNew();
            script = TourScript.Load();
            steps = ResolvedStep.ResolveAll(script, out int unresolved);

            // the spoken narration: a stop lasts at least as long as its clip
            narrator ??= new TourNarrator(gameObject, root.Rig != null ? root.Rig.Cam : Camera.main);
            int spoken = 0;
            foreach (ResolvedStep s in steps)
            {
                s.Narration = TourNarrator.ClipFor(s.Step.Id);
                if (s.Narration == null) continue;
                spoken++;
                s.Duration = Mathf.Max(s.Duration, s.Narration.length + TourNarrator.PauseAfter);
            }

            Debug.Log($"[Why] director: {spoken} of {steps.Count} stops have narration clips");
            Debug.Log($"[Why] director: tour '{script.Title}' ({steps.Count} steps) loaded in " +
                      $"{sw.ElapsedMilliseconds} ms, " +
                      (unresolved > 0 ? $"{unresolved} unresolved keys" : "all keys resolved"));
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            TourScript.Story = null;
            if (root == null) return;
            root.TourRequested -= Asked;
            root.FocusChanged -= OnFocusChanged;
            root.OrientationChanged -= OnOrientationChanged;
            if (active) ExitTour();
        }

        void BuildUi()
        {
            canvas = UiFactory.CreateCanvas("DirectorCanvas", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;

            // the arrow re-meshes every frame: its own sub-canvas keeps the panel from being re-batched
            RectTransform layer = UiFactory.Rect(canvas.transform, "Attention").Fill();
            layer.gameObject.AddComponent<Canvas>();
            RectTransform arrowRect = UiFactory.Rect(layer, "Arrow").Fill();
            arrowRect.pivot = Vector2.zero; // local coordinates = canvas units from the bottom-left corner
            // custom graphics do not get a CanvasRenderer automatically: without one nothing is drawn
            arrowRect.gameObject.AddComponent<CanvasRenderer>();
            arrow = arrowRect.gameObject.AddComponent<AttentionArrow>();
            arrow.raycastTarget = false;

            // the plate first, so it draws under the caption (its sibling: SetCaptionAlpha switches the plate off while the
            // caption is hidden). The graph's labels it stands half over move aside to a candidate place (LabelSystem.MoveAside):
            // a plain keep-out hid the stop's own names instead (Chordates, Fossil fuels), and gave their room to labels under the
            // arrow's ring, so the ring moves labels aside too
            captionPlate = UiFactory.Panel(layer, "CaptionPlate", CaptionPlateColor, false);
            captionPlate.rectTransform.anchorMin = captionPlate.rectTransform.anchorMax = Vector2.zero;
            // a little wider than the plate: a name a few units into it read as cut by it
            RectTransform about = UiFactory.Rect(captionPlate.rectTransform, "About").Fill(-6, -9, -6, -9);
            LabelSystem.MoveAside(about);
            ringKeepOut = UiFactory.Rect(layer, "RingKeepOut");
            ringKeepOut.anchorMin = ringKeepOut.anchorMax = Vector2.zero;
            ringKeepOut.pivot = new Vector2(0.5f, 0.5f);
            ringKeepOut.gameObject.SetActive(false);
            LabelSystem.MoveAside(ringKeepOut);
            root.Labels.Obstacles.Add(ArrowInTheWay);
            caption = UiFactory.Text(layer, "Caption", "", CaptionSize, GraphStyle.Text, TextAlignmentOptions.MidlineLeft);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = Vector2.zero;
            caption.rectTransform.sizeDelta = new Vector2(480, 24);
            SetCaptionAlpha(0);

            panel = new TourPanel(canvas.transform, Previous, TogglePause, Advance, ExitTour);
        }

        // ------------------------------------------------------------------ tour lifecycle

        /// <summary>The director of the scene shown (set when it loads), for the panels that start a story.</summary>
        public static DirectorMode Current { get; private set; }

        /// <summary>Plays a story's walkthrough (a Resources path, <see cref="TourScript.Story"/>) instead of the scene's tour;
        /// leaving it brings the scene's own tour back.</summary>
        public void StartStory(string walkthrough)
        {
            if (Resources.Load<TextAsset>(walkthrough) == null)
            {
                Debug.LogWarning("[Why] tour: no story at Resources/" + walkthrough);
                return;
            }

            if (active) ExitTour();
            TourScript.Story = walkthrough;
            steps = null;    // the story's script loads in its place
            chapters = null;
            StartTour();
        }

        /// <summary>The tour's button or key: where the present has the screen the viewer is shown around in it, else the tour starts.</summary>
        void Asked()
        {
            if (Frontier.FrontierRoot.Here && Frontier.FrontierWalk.Current != null) Frontier.FrontierWalk.Current.Begin();
            else StartTour();
        }

        /// <summary>Starts the guided tour. Requests made while the graph is loading start it once loaded.</summary>
        public void StartTour()
        {
            if (active || root == null) return;
            if (!root.IsLoaded)
            {
                startRequested = true;
                return;
            }

            startRequested = false;
            EnsureTour();
            // a HUD button that started the tour must not keep the selection (Space / Enter would click it)
            ReleaseUiFocus();

            active = true;
            savedPresetKeys = root.AllowPresetKeys;
            root.TourActive = true;
            root.AllowPresetKeys = false;
            autoplay = true;
            pausedByViewer = false;
            GoTo(-1);
        }

        /// <summary>Leaves the tour where it is; the viewer keeps the current view. The whole graph, which had moved over for the card, goes back to its own
        /// place.</summary>
        public void ExitTour()
        {
            if (!active) return;
            active = false;
            CloseLaw();
            if (stoodAside) root.Rig.FlyTo(root.CurrentPreset.Pose(), 0.8f);
            stoodAside = false;
            root.TourActive = false;
            root.AllowPresetKeys = savedPresetKeys;
            Highlighter.Clear();
            panel.Hide();
            if (aboveSheet && root.CurrentPreset != null) root.Rig.FlyTo(root.CurrentPreset.Pose(), TransitionSeconds);
            aboveSheet = false;
            narrator?.Stop();
            Genesis g = Genesis;
            if (g != null && g.Playing) g.Stop();
            ClearCues();
            root.Labels.Narrow(null, null);
            target = null;
            targetCaption = null;
            markers.Clear();
            stepVersion++;
            ReleaseUiFocus();
            if (TourScript.Story != null)
            {
                // a story ends: the scene's own tour is the one the guided-tour button plays again
                TourScript.Story = null;
                steps = null;
                chapters = null;
            }
        }

        /// <summary>The universe tour's last card: on into the present, the newest link of the chain, and around in it.</summary>
        void ContinueIntoPresent()
        {
            ExitTour();
            root.Focus(GraphRoot.Frontier);
            showAround = true;
        }

        /// <summary>The viewer is on the way from the tour's end into the present: once there, they are shown around.</summary>
        bool showAround;

        void ShowAround()
        {
            if (active || root.CurrentPreset == null || root.CurrentPreset.Id != GraphRoot.Frontier) showAround = false;   // they went elsewhere
            else if (Frontier.FrontierRoot.Here && !root.Rig.Flying && Frontier.FrontierWalk.Current != null)
            {
                showAround = false;
                if (!Frontier.FrontierWalk.Running) Frontier.FrontierWalk.Current.Begin();
            }
        }

        /// <summary>The stop's line of the law at work was pressed: its card, as the search opens it.</summary>
        void OpenLaw(Law law)
        {
            ReleaseUiFocus();
            askedLaw = true;
            LawDesk.Show(law);
        }

        void CloseLaw()
        {
            if (askedLaw && LawDesk.Shown != null) LawDesk.Show(null);
            askedLaw = false;
        }

        /// <summary>
        /// While a law's card is open the tour waits: its panel and arrow step aside, voice and clock stand. Once the card is closed it
        /// goes on where it was.
        /// </summary>
        void Wait()
        {
            bool open = active && LawDesk.Shown != null;
            if (open == reading) return;
            reading = open;
            panel.SetAside(open);
            if (open) narrator?.Pause();
            else
            {
                askedLaw = false;
                if (active && autoplay) narrator?.Resume();
            }
        }

        void Restart()
        {
            ReleaseUiFocus();
            SetAutoplay(true, false);
            GoTo(0);
        }

        /// <summary>Keyboard "next": completes the typewriter first, then moves on.</summary>
        void Next()
        {
            if (panel.IsTyping)
            {
                panel.CompleteTyping();
                return;
            }

            Advance();
        }

        void Advance()
        {
            ReleaseUiFocus();
            if (active && index >= steps.Count && !GraphScene.IsEconomy)
            {
                ContinueIntoPresent();
                return;
            }

            if (!active || index >= steps.Count) return;
            ResumeAfterExploring();
            GoTo(index + 1);
        }

        void Previous()
        {
            ReleaseUiFocus();
            if (!active || index <= -1) return;
            ResumeAfterExploring();
            GoTo(index - 1);
        }

        /// <summary>
        /// Navigating back to the narration ends a pause that looking around caused; a pause the viewer chose
        /// (P or the pause button) stays until they resume.
        /// </summary>
        void ResumeAfterExploring()
        {
            if (!pausedByViewer) return;
            autoplay = true;
            pausedByViewer = false;
        }

        void TogglePause()
        {
            ReleaseUiFocus();
            SetAutoplay(!autoplay, false);
        }

        void ToggleNarration()
        {
            ReleaseUiFocus();
            narrator?.ToggleMute();
            RefreshTransport();
        }

        void SetAutoplay(bool on, bool byViewer)
        {
            autoplay = on;
            pausedByViewer = !on && byViewer;
            // the narration pauses with the tour, so voice and progress stay together
            if (on) narrator?.Resume();
            else narrator?.Pause();
            if (on) autoClock = Mathf.Min(autoClock, Mathf.Max(0, stepDuration - ResumeGrace));
            RefreshTransport();
        }

        void RefreshTransport()
        {
            // (a screen for fingers has no keys to name)
            bool keys = !ScreenLayout.IsPortrait;
            string status = autoplay ? Waits ? "Take your time  \u00B7  Next to go on" : keys ? "Autoplay  \u00B7  P to pause" : "Plays by itself"
                : (pausedByViewer ? "Exploring" : "Paused") + (keys ? "  \u00B7  P to resume" : "");
            if (narrator != null && narrator.Muted) status += keys ? "  \u00B7  muted (M)" : "  \u00B7  muted";
            panel.SetTransport(autoplay, status);
        }

        void OnFocusChanged(ViewPreset preset)
        {
            // someone else re-scaled the graph while the tour runs: let the viewer look around
            if (!active || focusing) return;
            stoodAside = aboveSheet = false;
            if (autoplay) SetAutoplay(false, true);
        }

        /// <summary>
        /// The screen flipped between landscape and portrait (V, or a window resized by hand): frame the current
        /// stop again for the new shape and move the panel (re-laid out at its new width) to a fitting slot. The
        /// step keeps its clock, typewriter and highlight.
        /// </summary>
        void OnOrientationChanged()
        {
            if (!active || steps == null) return;
            ViewPreset preset;
            Anchor anchor = null;
            bool card = true;
            if (index < 0)
            {
                preset = TitlePreset();
            }
            else if (index >= steps.Count)
            {
                preset = EndPreset();
                Anchors.TryGet("now", out anchor);
            }
            else
            {
                ResolvedStep s = steps[index];
                preset = s.Preset ?? root.CurrentPreset ?? ViewPresets.All[0];
                anchor = s.Target;
                card = false;
            }

            bool hasTarget = Frame(preset, anchor, out Vector2 placeAt, card ? null : steps[index].Step);
            stepHasTarget = !card && hasTarget;
            stepTargetPoint = placeAt;
            PanelSlot? side = PreferredSlot;
            panel.Relocate(size => PanelPlacement.Choose(size, CanvasSize, hasTarget, placeAt, card, side));
            relocateTimer = RelocateCooldown;
        }

        ViewPreset TitlePreset() => steps.Count > 0 && steps[0].Preset != null ? steps[0].Preset : ViewPresets.All[0];

        /// <summary>The current stop's own side for its card (null on the cards and for stops without one).</summary>
        PanelSlot? PreferredSlot => index >= 0 && index < steps.Count ? PanelPlacement.Preferred(steps[index].Step.Side) : null;

        /// <summary>True on a stop that waits for the viewer (it asks them to do something) instead of moving on.</summary>
        bool Waits => active && steps != null && index >= 0 && index < steps.Count && steps[index].Step.Wait;

        static ViewPreset EndPreset() => ResolvedStep.FindPreset("overview") ?? ViewPresets.All[0];

        // ------------------------------------------------------------------ steps

        void GoTo(int stop)
        {
            // leaving a stop that plays the opening ends it (everything shown)
            Genesis genesis = Genesis;
            if (genesis != null && genesis.Playing) genesis.Stop();
            ClearCues();
            CloseLaw();
            root.Labels.Narrow(null, null);
            targetOverTop = false;

            index = Mathf.Clamp(stop, -1, steps.Count);
            stepAge = 0;
            autoClock = 0;
            relocateTimer = RelocateCooldown;
            target = null;
            targetCaption = null;
            markers.Clear();
            stepVersion++;
            stepHasTarget = false;

            if (index < 0) ShowTitleCard();
            else if (index >= steps.Count) ShowEndCard();
            else ShowStep(steps[index]);
            RefreshTransport();
        }

        void ShowTitleCard()
        {
            Frame(TitlePreset(), null, out _);
            // a view with states of its own opens on the first stop's (a story's first year), not whatever it showed last
            if (steps.Count > 0 && steps[0].Step.Cues.Count > 0 && steps[0].Preset != null && ViewVariants.TryGet(steps[0].Preset.Id, out ViewVariants.Entry first))
                for (int i = 0, n = first.Count(); i < n; i++)
                    if (first.Name(i) == steps[0].Step.Cues[0].Show) { first.Show(i); cueView = first; cueShown = i; break; }
            Highlighter.Clear();
            narrator.Stop();
            stepDuration = TitleCardSeconds;

            float seconds = 0;
            foreach (ResolvedStep s in steps) seconds += s.Duration;
            int minutes = Mathf.Max(1, Mathf.RoundToInt(seconds / 60f));
            panel.Present(new PanelContent
            {
                Card = true,
                Kicker = TourScript.Story != null ? "A story" : "Guided tour",
                Title = script.Title,
                Body = (!string.IsNullOrEmpty(script.Intro)
                           ? script.Intro + $" {steps.Count} stops, about {minutes} minutes. "
                           : GraphScene.IsEconomy
                           ? $"{steps.Count} stops through the economy of the United States, from 1946 to this year, about {minutes} minutes. "
                           : $"{steps.Count} stops through 13.8 billion years of cause and effect, about {minutes} minutes. ") +
                       "The narration moves on by itself; move the camera at any time to pause and look around.",
                Footnote = ScreenLayout.IsPortrait ? null : GraphScene.IsEconomy
                    ? "Space or \u2192 next      \u2190 back      P pause      Esc leave"
                    : "Space or \u2192 next      \u2190 back      P pause      M mute      Esc leave",
                PrimaryLabel = "Begin",
                Primary = Advance,
                SecondaryLabel = "Close",
                Secondary = ExitTour
            }, size => PanelPlacement.Choose(size, CanvasSize, false, Vector2.zero, true));
        }

        Genesis Genesis => root != null ? root.Modules.OfType<Genesis>().FirstOrDefault() : null;

        void ShowStep(ResolvedStep s)
        {
            // anchors of what is built after loading (the followed person, the dilemma's groups) may exist only by now:
            // a tour started as the scene opens resolves its stops before they do
            if (s.Target == null && !string.IsNullOrWhiteSpace(s.Step.AnchorKey)) Anchors.TryGet(s.Step.AnchorKey, out s.Target);
            ViewPreset preset = s.Preset ?? root.CurrentPreset ?? ViewPresets.All[0];
            bool hasTarget;
            Vector2 placeAt;
            Genesis genesis = s.Step.Effect == "genesis" ? Genesis : null;
            if (genesis != null)
            {
                // the opening is the camera's flight: from the flash back to the whole graph, timed to the narration
                // (its re-scale is the tour's own, not the viewer taking over)
                focusing = true;
                genesis.Play(Mathf.Max(s.Duration - 2f, 8f), preset, false);
                focusing = false;
                hasTarget = false;
                placeAt = Vector2.zero;
            }
            else
            {
                hasTarget = Frame(preset, s.Target, out placeAt, s.Step);
            }

            stepHasTarget = hasTarget;
            stepTargetPoint = placeAt;
            target = s.Target;
            targetCaption = s.Step.Caption;
            targetOverTop = s.Step.Arrow == "top";
            root.Labels.Narrow(s.Step.Names, s.Step.Hide);
            markers.AddRange(s.Highlights);
            if (s.Step.Unringed != null) markers.RemoveAll(a => s.Step.Unringed.Contains(a.Key));
            Highlight(s.Target, s.Highlights, GraphStyle.HighlightGlow, HighlightDim);
            stepDuration = s.Duration;
            narrator.Play(s.Narration);

            // the view's title, unless the stop's own title already says it
            string section = string.IsNullOrEmpty(preset.Title) || string.Equals(preset.Title, s.Step.Title, System.StringComparison.OrdinalIgnoreCase)
                ? "" : "   \u00B7   " + preset.Title;
            PanelSlot? side = PanelPlacement.Preferred(s.Step.Side);
            panel.Present(new PanelContent
            {
                Kicker = $"{index + 1} / {steps.Count}{section}",
                Title = s.Step.Title,
                Key = KeyText(s.Step),
                Reading = s.Step.Reading,
                Body = s.Step.Text,
                Footnote = Evidence(s.Step),
                Typewriter = true,
                Transport = true,
                // (the stories and the economy's tour have stops of their own)
                AtWork = TourScript.Story == null && !GraphScene.IsEconomy ? LawDesk.Book?.OfStop(s.Step.Id) : null,
                // (in a headset no card of a law comes: there the line only tells it)
                OpenLaw = Xr.XrSession.Active ? null : OpenLaw
            }, size => PanelPlacement.Choose(size, CanvasSize, hasTarget, placeAt, false, side));
        }

        /// <summary>
        /// A stop's swatches as one rich-text line: a dot in each color and what it marks, each kept together on a line
        /// (the panel sets the sentence on how to read the view under them).
        /// </summary>
        static string KeyText(TourStep step)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (TourSwatch swatch in step.Key)
            {
                if (sb.Length > 0) sb.Append("    ");
                sb.Append("<nobr><color=#").Append(UiFactory.Hex(swatch.Resolve())).Append(">\u25CF</color> ")
                    .Append(swatch.Label).Append("</nobr>");
            }

            return sb.Length > 0 ? sb.ToString() : null;
        }

        /// <summary>
        /// Where a stop's picture comes from, in the three kinds the narration keeps apart: what is measured, what Jev (an
        /// AI model) judged, and what the drawing assumes.
        /// </summary>
        static string Evidence(TourStep step)
        {
            List<string> lines = new List<string>(3);
            if (!string.IsNullOrWhiteSpace(step.Measured)) lines.Add("Measured: " + step.Measured);
            if (!string.IsNullOrWhiteSpace(step.Judged)) lines.Add("Judged by Jev, an AI model: " + step.Judged);
            if (!string.IsNullOrWhiteSpace(step.Assumed)) lines.Add("Assumed: " + step.Assumed);
            return lines.Count > 0 ? string.Join("  \u00B7  ", lines) : null;
        }

        void ShowEndCard()
        {
            if (TourScript.Story != null && !string.IsNullOrEmpty(script.End))
            {
                // a story's end stays on its last picture, in its own words
                Highlighter.Clear();
                narrator.Stop();
                stepDuration = 0;
                panel.Present(new PanelContent
                {
                    Card = true,
                    Kicker = "The end of the story",
                    Title = script.Title,
                    Body = script.End,
                    PrimaryLabel = "Explore",
                    Primary = ExitTour,
                    SecondaryLabel = "Restart",
                    Secondary = Restart
                }, size => PanelPlacement.Choose(size, CanvasSize, false, Vector2.zero, true));
                return;
            }

            Anchors.TryGet("now", out Anchor now);
            bool hasTarget = Frame(EndPreset(), now, out Vector2 placeAt);
            target = now;

            List<Anchor> lineage = new List<Anchor>();
            foreach (string key in GraphScene.IsEconomy ? EconomyEndKeys : LineageKeys)
            {
                if (Anchors.TryGet(key, out Anchor a)) lineage.Add(a);
            }

            Highlight(null, lineage, GraphStyle.HighlightGlow * 0.6f, 0.45f);
            narrator.Stop();
            stepDuration = 0;

            bool economy = GraphScene.IsEconomy;
            bool xr = Xr.XrSession.Active;
            string lit = lineage.Count == 0 ? ""
                : economy ? "The glowing players own capital: the few who steer their own path. "
                : "The glowing path is the chain of causes that led to you. ";
            // the narration's bridge: the economy is where the tour goes next, and the card says so too; the controls
            // after it are the other choice, so they say what they explore
            string next = economy ? ""
                : "The newest link is the one people build on one another: an economy. Go on into the present and see " +
                  "who needs whom, who is paid and what may come of it.\n";
            string explore = economy ? "Explore it on your own" : "Or look around on your own";
            panel.Present(new PanelContent
            {
                Card = true,
                Kicker = "End of the tour",
                Title = economy ? "Every dollar is someone's choice, made in fear or desire."
                    : "This moment is the result of everything before it.",
                Footnote = economy
                    ? "A model, not a measurement: public accounts, judgments by Jev (an AI model) and the drawing's own " +
                      "assumptions, kept apart on each stop's card."
                    : null,
                Body = lit + next + (xr
                    ? explore + " with your hands: pinch and pull to drag the world, pinch with both hands " +
                      "to grow, shrink or turn it, point and pinch to select. Turn your left palm toward you for the " +
                      "menu."
                    : economy
                    ? explore + ": scroll to zoom, right-drag to orbit, the number keys to change the " +
                      "view. Comma and period change the year the land opens; click a player or a lifeline to look " +
                      "inside it. H lists every control; T takes the tour again."
                    : ScreenLayout.IsPortrait ? explore + ": tap what you want to know."
                    : explore + ": scroll to come closer, right-drag to turn, C for every view, H for every key."),
                PrimaryLabel = economy ? "Explore" : "Into the present",
                Primary = economy ? (System.Action)ExitTour : ContinueIntoPresent,
                SecondaryLabel = economy ? "Restart" : "Explore",
                Secondary = economy ? (System.Action)Restart : ExitTour
            }, size => PanelPlacement.Choose(size, CanvasSize, hasTarget, placeAt, true));
        }

        /// <summary>
        /// Re-scales the graph to a preset, then overrides the camera flight to frame the anchor, evaluated
        /// under the preset's final warp (the view keeps some of the preset's context). Returns false
        /// without an anchor; otherwise canvasPoint is where the anchor will be when the flight ends.
        /// </summary>
        bool Frame(ViewPreset preset, Anchor anchor, out Vector2 canvasPoint, TourStep step = null)
        {
            canvasPoint = Vector2.zero;
            aboveSheet = false;
            stoodAside = false;
            focusing = true;
            root.Focus(preset, TransitionSeconds);
            focusing = false;
            CameraPose pose = preset.Pose();
            bool turned = step != null && Turn(ref pose, step, preset);
            TourTall tall = ScreenLayout.IsPortrait ? step?.Tall : null;
            // upright a stop with nothing to point at has its card over the foot of the screen: the views below stand
            // their picture in the part left free (the families' view does so even with its anchor, whose card then
            // keeps to the foot)
            if (anchor == null || ScreenLayout.IsPortrait && preset.Id == "section")
            {
                // (a stop with a framing of its own keeps it)
                if (turned || tall != null)
                {
                    if (tall != null) Stand(ref pose, tall);
                    root.Rig.FlyTo(pose, TransitionSeconds);
                    return false;
                }

                if (!ScreenLayout.IsPortrait)
                {
                    if (step != null) FlyBesideCard(preset);
                    return false;
                }

                float lift = step != null ? LiftOver(preset.Id, 0) : 0;
                if (preset.FixedTarget.HasValue && System.Array.IndexOf(OverSheet, preset.Id) >= 0) FlyAboveSheet(preset);
                else if (lift > 0)
                {
                    CameraPose raised = preset.Pose();
                    raised.Target += PortraitLift(raised, root.Rig.Cam.fieldOfView, lift);
                    root.Rig.FlyTo(raised, TransitionSeconds);
                    aboveSheet = true;
                }

                return false;
            }

            Vector3 world = anchor.WorldUnder(preset.Warp());
            // a stop that comes close, turns the picture or has a framing of its own keeps it; else the whole graph stands upright by one rule
            bool wholeGraph = preset.Polar && preset.PolarArc < 0, close = step != null && (step.Closer > 0 || !string.IsNullOrEmpty(step.CloseOnKey)),
                stands = wholeGraph && ScreenLayout.IsPortrait && !close && !turned && tall == null;
            if (stands) pose = Upright(preset, pose);
            else if (preset.Polar || preset.FixedTarget.HasValue || ScreenLayout.IsPortrait)
            {
                pose.Target = Vector3.Lerp(pose.Target, world, wholeGraph ? WholeGraphFraming : AnchorFraming);
            }
            else
            {
                // along the timeline only: across it the view keeps its own framing, the axis in the lower third and the fan above it
                Vector3 along = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right;
                pose.Target += along * (AnchorFraming * Vector3.Dot(world - pose.Target, along));
            }

            if (close)
            {
                // the view's own framing would keep it too small to read, or look past it: centre on it, and come close
                pose.Target = Anchors.TryGet(step.CloseOnKey, out Anchor on) ? on.WorldUnder(preset.Warp()) : world;
                if (step.Closer > 0) pose.Distance *= step.Closer;
            }

            // (a stop that only turns the graph leaves it turned: it goes home with the tour as well)
            stoodAside = wholeGraph && (step == null || step.Closer <= 0);
            Camera cam = root.Rig.Cam;
            if (ScreenLayout.IsPortrait && !stands)
            {
                float lift = LiftOver(preset.Id, PortraitAnchorLift);
                pose.Target += PortraitLift(pose, cam.fieldOfView, lift);
                aboveSheet = lift > PortraitAnchorLift;
            }

            if (tall != null) Stand(ref pose, tall);
            root.Rig.FlyTo(pose, TransitionSeconds);

            // the screen's aspect and canvas size, not the camera's and the canvas rect's: right after an orientation
            // flip those may not have caught up yet
            Vector2 size = UiFactory.CanvasSize;
            PanelPlacement.ViewportUnderPose(pose, cam.fieldOfView, ScreenLayout.Aspect, world, out Vector2 viewport);
            PanelPlacement.ClampToScreen(Vector2.Scale(viewport, size), false, size, out canvasPoint, out _);
            return true;
        }

        /// <summary>The stop's own framing of a tall screen: farther off, and moved right and down by shares of the screen.</summary>
        void Stand(ref CameraPose pose, TourTall tall)
        {
            pose.Distance *= tall.Distance;
            float high = 2 * pose.Distance * Mathf.Tan(root.Rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            pose.Target += Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * new Vector3(-tall.Right * high * ScreenLayout.Aspect, tall.Down * high, 0);
        }

        /// <summary>The stop's own yaw, pitch and distance in place of the view's; true: it has one of them.</summary>
        static bool Turn(ref CameraPose pose, TourStep step, ViewPreset preset)
        {
            if (step.Yaw.HasValue) pose.Yaw = step.Yaw.Value;
            if (step.Pitch.HasValue) pose.Pitch = step.Pitch.Value;
            if (step.Distance.HasValue) pose.Distance *= step.Distance.Value / preset.Distance;
            return step.Yaw.HasValue || step.Pitch.HasValue || step.Distance.HasValue;
        }

        /// <summary>The stop shows the whole graph, moved over for its card, and no hand has moved it since.</summary>
        bool stoodAside;

        /// <summary>The highest thing the stops speak of in the whole graph on a portrait screen, as the view's own pose has it: so far over the middle, in halves of the screen's width.</summary>
        const float WholeGraphTop = 1.2f;

        /// <summary>The whole graph on a portrait screen: from now up to its highest icon between the sheet and the pictures.</summary>
        static CameraPose Upright(ViewPreset preset, CameraPose pose)
        {
            float high = UiFactory.CanvasSize.y;
            PanelPlacement.ViewportUnderPose(pose, CameraRig.FieldOfView, ScreenLayout.Aspect, GraphWarp.ToWorld(DeepTime.NowArc, 0, 0, preset.Warp()), out Vector2 now);
            (float from, float to) = PanelPlacement.PortraitBand(high);
            return ViewPreset.Refit(pose, new Vector2(2 * now.y - 1, WholeGraphTop * ScreenLayout.Aspect), new Vector2(2 * from / high - 1, 2 * to / high - 1));
        }

        /// <summary>
        /// Moves a pose's target so what was at the middle of the screen shows exactly <paramref name="lift"/>
        /// higher (normalized device y). Steep views slide back along the ground, toward the camera: the old middle
        /// is then d sin(pitch) / ((distance + d cos(pitch)) tan(fov / 2)) above the new one, solved for d. Shallow
        /// views (below <see cref="LiftAlongGroundPitch"/>, where that slide would be long and change the depth a lot)
        /// slide straight down the screen instead, which keeps the depth.
        /// </summary>
        static Vector3 PortraitLift(CameraPose pose, float fovDegrees, float lift = PortraitAnchorLift)
        {
            float tan = Mathf.Tan(fovDegrees * 0.5f * Mathf.Deg2Rad);
            if (pose.Pitch < LiftAlongGroundPitch)
            {
                return Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.down * (lift * pose.Distance * tan);
            }

            float sin = Mathf.Sin(pose.Pitch * Mathf.Deg2Rad), cos = Mathf.Cos(pose.Pitch * Mathf.Deg2Rad);
            float d = lift * tan * pose.Distance / (sin - lift * tan * cos);
            return Quaternion.Euler(0, pose.Yaw, 0) * Vector3.back * d;
        }

        /// <summary>The views whose picture stands above the card of an upright stop without an anchor, and how far up (of
        /// half the screen, from its middle): the card reaches some 45% up it, so the free part's middle is that much
        /// above the screen's.</summary>
        static readonly string[] OverSheet = { "section", "foundation", "regimes", "landscape", "strategy", "advantage", "atom" };

        const float PortraitSheetLift = 0.45f;

        /// <summary>The picture stands above or beside the card: leaving the tour takes the camera back to the view's own pose.</summary>
        bool aboveSheet;

        void FlyBesideCard(ViewPreset preset)
        {
            float right = BesideCard(preset.Id);
            if (right <= 0) return;
            aboveSheet = true;
            // the contest plays its own opening, which ends beside the card (HillAdvantageLayer.AimUnderCard)
            if (preset.Id == "advantage") return;
            CameraPose pose = preset.Pose();
            float half = pose.Distance * Mathf.Tan(root.Rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            pose.Target += Quaternion.Euler(0, pose.Yaw, 0) * Vector3.left * (right * half);
            root.Rig.FlyTo(pose, TransitionSeconds);
        }

        void FlyAboveSheet(ViewPreset preset)
        {
            CameraPose pose = preset.Pose();
            // what a view lowers its picture by to make room for its own folded panel is taken back: that panel is
            // hidden under the card
            if (preset.PortraitTarget.HasValue) pose.Target.y = preset.FixedTarget.Value.y;
            // the regimes' card is the tallest: its block stands higher still
            pose.Target += PortraitLift(pose, root.Rig.Cam.fieldOfView, preset.Id == "regimes" ? .59f : PortraitSheetLift);
            root.Rig.FlyTo(pose, TransitionSeconds);
            aboveSheet = true;
        }

        void Highlight(Anchor main, List<Anchor> others, float glow, float dim)
        {
            ranges.Clear();
            if (main != null && !main.Ids.IsEmpty) ranges.Add(main.Ids);
            foreach (Anchor a in others)
            {
                if (!a.Ids.IsEmpty) ranges.Add(a.Ids);
            }

            if (ranges.Count == 0) Highlighter.Clear();
            else Highlighter.Set(ranges, glow, dim);
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (root == null) return;
            float dt = GraphTime.Delta;
            Wait();
            // who moves the camera beside an open card is exploring: the tour does not go on by itself when it closes
            if (reading && autoplay && !Xr.XrSession.Active && root.Rig.UserActive) SetAutoplay(false, true);
            // where the viewer has steered to is the viewer's: leaving the tour does not take it back
            if (active && root.Rig.UserActive) stoodAside = aboveSheet = false;
            // the keys are the card's while it is open (it takes Escape to itself)
            if (!reading) HandleKeys();
            if (active && !reading) TickAutoplay(dt);
            if (showAround) ShowAround();
            panel.Tick(dt);
        }

        void HandleKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || TextFieldFocused() || CameraRig.InputLocked) return;
            if (!active)
            {
                if (kb.tKey.wasPressedThisFrame && root.IsLoaded) Asked();
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame) ExitTour();
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame ||
                     kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Next();
            else if (kb.leftArrowKey.wasPressedThisFrame) Previous();
            else if (kb.pKey.wasPressedThisFrame) TogglePause();
            else if (kb.mKey.wasPressedThisFrame) ToggleNarration();
        }

        void TickAutoplay(float dt)
        {
            stepAge += dt;
            // on a screen, steering the camera or working another panel (a picker, a form) pauses the tour to explore;
            // in a headset you move all the time (the world is in your hands), so only the menu's pause stops it
            if (autoplay && !Xr.XrSession.Active && (root.Rig.UserActive || ClickedOtherPanel())) SetAutoplay(false, true);

            // the end card waits for the viewer, and so does a stop that asks them to do something
            if (autoplay && index < steps.Count && !panel.IsHidden)
            {
                autoClock += dt;
                if (autoClock >= stepDuration && !Waits) GoTo(index + 1);
            }

            ApplyCues();
            bool timed = index < steps.Count && !Waits;
            panel.SetProgress(timed ? autoClock / Mathf.Max(stepDuration, 0.01f) : -1, autoplay);
        }

        /// <summary>True on the frame the viewer presses on a panel other than the tour's own.</summary>
        bool ClickedOtherPanel()
        {
            Pointer pointer = Pointer.current;
            EventSystem es = EventSystem.current;
            if (pointer == null || es == null || !pointer.press.wasPressedThisFrame) return false;
            uiHits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = pointer.position.ReadValue() }, uiHits);
            return uiHits.Count > 0 && !uiHits[0].gameObject.transform.IsChildOf(canvas.transform);
        }

        /// <summary>
        /// Shows the view state the current stop's cues name for this moment of the stop (its clock runs with the voice,
        /// so a paused tour keeps the state on screen). A view whose states are not registered yet is tried again next frame.
        /// </summary>
        void ApplyCues()
        {
            if (index < 0 || index >= steps.Count) return;
            ResolvedStep s = steps[index];
            if (s.Step.Cues.Count == 0 || s.Preset == null || !ViewVariants.TryGet(s.Preset.Id, out ViewVariants.Entry view)) return;
            TourCue due = null;
            foreach (TourCue c in s.Step.Cues)
            {
                if (c.At <= autoClock) due = c;
            }

            if (due == null) return;
            int state = -1, count = view.Count();
            for (int i = 0; i < count && state < 0; i++)
            {
                if (view.Name(i) == due.Show) state = i;
            }

            if (state < 0 || (state == cueShown && view == cueView)) return;
            view.Show(state);
            cueView = view;
            cueShown = state;
        }

        /// <summary>Leaving a stop whose cues set its view's state returns the view to its own default.</summary>
        void ClearCues()
        {
            cueView?.Show(-1);
            cueView = null;
            cueShown = -1;
        }

        void LateUpdate()
        {
            // after the camera rig and the warp have moved this frame
            if (root != null) UpdateAttention(GraphTime.Delta);
        }

        /// <summary>Tracks the anchor on screen: arrow, target ring, caption and markers.</summary>
        void UpdateAttention(float dt)
        {
            relocateTimer -= dt;
            if (arrowVersion != stepVersion)
            {
                // fade the old arrow out before it re-targets
                arrowAlpha = Mathf.MoveTowards(arrowAlpha, 0, dt / ArrowFadeOut);
                if (arrowAlpha <= 0) AdoptStepTarget();
            }
            else
            {
                bool want = active && (arrowTarget != null || arrowMarkers.Count > 0) && stepAge >= ArrowDelay &&
                            !panel.IsHidden;
                arrowAlpha = Mathf.MoveTowards(arrowAlpha, want ? 1 : 0, dt / (want ? ArrowFadeIn : ArrowFadeOut));
                if (want) arrowReveal = Mathf.MoveTowards(arrowReveal, 1, dt / ArrowRevealSeconds);
            }

            float alpha = arrowAlpha * panel.Visibility;
            // a headset marks the target in the world instead (Xr.XrBeacon): a screen arrow cannot point in stereo
            if (Xr.XrSession.Active) alpha = 0;
            if (alpha <= 0.001f)
            {
                if (attentionShown) HideAttention(dt);
                return;
            }

            attentionShown = true;
            Camera cam = root.Rig.Cam;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-4f);
            Vector2 size = CanvasSize;
            Vector2 tip = Vector2.zero;

            if (arrowTarget != null)
            {
                tip = Project(cam, arrowTarget.World, scale, size, out bool clamped, out Vector2 offscreenDir);
                Rect panelRect = panel.CanvasRect(scale);
                Vector2 start = PanelPlacement.EdgePoint(panelRect, tip, 10f, out Vector2 outward);
                if (ScreenLayout.IsPortrait)
                {
                    if (!clamped)
                    {
                        outward = -FromTheDark(cam, arrowTarget);
                        start = tip - outward * PanelPlacement.PortraitArrow;
                    }
                }
                else if (arrowOverTop)
                {
                    start = new Vector2(Mathf.Clamp(tip.x, panelRect.xMin + 28, panelRect.xMax - 28), panelRect.yMax + 10);
                    outward = Vector2.up;
                }

                // the viewer steered the target under the panel: no curve until the panel moves away
                if (panelRect.Contains(tip)) start = tip;
                arrow.SetArrow(start, outward, tip, offscreenDir, clamped, alpha, arrowReveal);
                // the ring stands at a target on screen (a clamped one gets none)
                ringKeepOut.anchoredPosition = tip;
                // (the ring breathes 1.4 units past its radius, its stroke 1.1 wide, AttentionArrow.DrawTarget; where no caption names the thing, its own name stands at the ring)
                ringKeepOut.sizeDelta = Vector2.one * 2f * (AttentionArrow.RingRadius + (OnClock && captionWidth > 0 ? ClockRoom : 2f));
                if (ringKeepOut.gameObject.activeSelf == clamped) ringKeepOut.gameObject.SetActive(!clamped);
                float captionAlpha = alpha * Smooth(Mathf.InverseLerp(0.5f, 1f, arrowReveal));
                PlaceCaption(start, outward, tip, clamped, offscreenDir, captionAlpha, size);
                if (captionAlpha > 0.5f && captionWidth > 0) Said(true);
                KeepPanelClear(panelRect, tip, clamped, size);
            }
            else
            {
                arrow.ClearArrow(alpha);
                if (ringKeepOut.gameObject.activeSelf) ringKeepOut.gameObject.SetActive(false);
                SetCaptionAlpha(0);
            }

            arrow.Markers.Clear();
            WarpState warp = GraphWarp.Current;
            // a ring under the card, a photograph or the arrow's name, or half under one, is left out
            const float Reach = 9;
            Rect cardBox = Grown(panel.CanvasRect(scale), Reach);
            Rect plate = captionPlate.gameObject.activeSelf ? Grown(PlateRect(), Reach) : default;
            foreach (Anchor m in arrowMarkers)
            {
                // content beyond a lens window has faded away: a ring there would mark empty space
                float u = m.U;
                float visible = GraphWarp.FocusFade(u, warp);
                if (visible < MarkerMinVisibility) continue;
                Vector3 sp = cam.WorldToScreenPoint(GraphWarp.ToWorld(u, m.Y, m.Rho));
                if (sp.z <= 0) continue;
                Vector2 p = new Vector2(sp.x, sp.y) / scale;
                if (p.x < 0 || p.y < 0 || p.x > size.x || p.y > size.y) continue;
                if (arrowTarget != null && (p - tip).sqrMagnitude < 24f * 24f) continue;
                if (cardBox.Contains(p) || plate.Contains(p) || UI.TourPictures.Shows(sp, Reach * scale)) continue;
                arrow.Markers.Add(new Vector3(p.x, p.y, visible));
            }

            arrow.Animate(dt);
        }

        static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

        Rect PlateRect()
        {
            RectTransform rt = captionPlate.rectTransform;
            return new Rect(rt.anchoredPosition - Vector2.Scale(rt.pivot, rt.sizeDelta), rt.sizeDelta);
        }

        /// <summary>Switches the arrow to the current step's anchor while it is invisible.</summary>
        void AdoptStepTarget()
        {
            Said(false);
            arrowVersion = stepVersion;
            arrowTarget = target;
            arrowCaption = targetCaption;
            arrowOverTop = targetOverTop;
            arrowMarkers.Clear();
            arrowMarkers.AddRange(markers);
            arrowReveal = 0;
            if (arrowTarget == null) return;
            captionLine = CaptionText(arrowTarget, arrowCaption);
            captionBroken = Broken(captionLine);
            captionDate = captionLine.Contains(DateGap) ? arrowTarget.When(arrowTarget.YearsAgo) : null;
            const string ago = " years ago";
            captionYears = captionDate != null && captionDate.EndsWith(ago, System.StringComparison.Ordinal) ? captionDate.Substring(0, captionDate.Length - ago.Length) : null;
            captionWidth = caption.GetPreferredValues(captionLine).x;
            brokenWidth = caption.GetPreferredValues(captionBroken).x;
            captionTwo = false;
            caption.text = captionLine;
        }

        /// <summary>A caption in two lines: the date under the name, or without a date the name broken at the space nearest its middle.</summary>
        static string Broken(string text)
        {
            int date = text.IndexOf(DateGap, System.StringComparison.Ordinal);
            if (date > 0) return text.Substring(0, date) + "\n" + text.Substring(date + DateGap.Length);
            int best = -1, middle = text.Length / 2;
            for (int i = text.IndexOf(' '); i > 0; i = text.IndexOf(' ', i + 1))
            {
                if (best < 0 || Mathf.Abs(i - middle) < Mathf.Abs(best - middle)) best = i;
            }

            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        void HideAttention(float dt)
        {
            attentionShown = false;
            arrow.ClearArrow(0);
            if (ringKeepOut.gameObject.activeSelf) ringKeepOut.gameObject.SetActive(false);
            arrow.Markers.Clear();
            arrow.Animate(dt);
            SetCaptionAlpha(0);
            Said(false);
        }

        /// <summary>No name stands across the arrow or on its small rings.</summary>
        void ArrowInTheWay(List<Obstacle> into)
        {
            float scale = canvas.scaleFactor;
            // under the last card of a tall screen a country's name must not end against the screen's side
            if (active && ScreenLayout.IsPortrait && steps != null && index >= steps.Count && !root.Rig.Flying)
            {
                Vector2 on = CanvasSize;
                into.Add(new Obstacle { From = new Vector2(on.x - 6, 0) * scale, To = new Vector2(on.x - 6, on.y) * scale, Half = 6 * scale * Vector2.one, MovesAside = true });
            }

            if (!attentionShown || arrowTarget == null) return;
            foreach (Vector3 m in arrow.Markers) into.Add(new Obstacle { From = (Vector2)m * scale, To = (Vector2)m * scale, Half = 9 * scale * Vector2.one, MovesAside = true });
            const int pieces = 10;
            Vector2 last = arrow.On(0) * scale;
            for (int i = 1; i <= pieces; i++)
            {
                Vector2 next = arrow.On(i / (float)pieces) * scale;
                into.Add(new Obstacle { From = last, To = next, Half = 0.5f * (OnClock ? ClockBreadth : ArrowBreadth) * scale * Vector2.one, MovesAside = true });
                last = next;
            }
        }

        /// <summary>
        /// The way on the screen from a place toward the dark beside it: on the clock into its empty face; where time runs up the screen down to the right, off
        /// our line and its dates.
        /// </summary>
        static Vector2 FromTheDark(Camera cam, Anchor a)
        {
            WarpState w = GraphWarp.Current;
            if (w.Unroll > 0.5f) return new Vector2(0.7f, -0.7f);
            Vector3 at = GraphWarp.ToWorld(a.U, 0, 0), inward = a.U < DeepTime.NowArc ? Vector3.left : -GraphWarp.NormalAt(a.U, w);
            Vector2 way = cam.WorldToScreenPoint(at + 0.1f * inward) - cam.WorldToScreenPoint(at);
            return way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.down;
        }

        /// <summary>The graph's own names and dates that say what stands beside the ring: they rest while it does.</summary>
        readonly List<LabelSpec> saidTwice = new List<LabelSpec>();
        readonly List<(LabelSpec spec, Rect letters, float em)> onScreen = new List<(LabelSpec, Rect, float)>();
        float nextSaid;
        string captionDate, captionYears; // as a caption has it, and as a mark of the axis

        void Said(bool beside)
        {
            if (!beside)
            {
                foreach (LabelSpec s in saidTwice) s.Twin = false;
                if (saidTwice.Count > 0) root.Labels.MarkDirty();
                saidTwice.Clear();
                nextSaid = 0;
                return;
            }

            if (GraphTime.Now < nextSaid) return;
            nextSaid = GraphTime.Now + 0.3f;
            onScreen.Clear();
            root.Labels.Shown(onScreen);
            foreach ((LabelSpec s, Rect _, float _) in onScreen)
            {
                if (s.Twin || s.AnchorKey != arrowTarget.Key && !SameWords(s.Text, captionDate) && !SameWords(s.Text, captionYears)) continue;
                s.Twin = true;
                saidTwice.Add(s);
                root.Labels.MarkDirty();
            }
        }

        /// <summary>Whether two texts are the same but for where their lines break.</summary>
        static bool SameWords(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if ((a[i] == '\n' ? ' ' : a[i]) != (b[i] == '\n' ? ' ' : b[i])) return false;
            return true;
        }

        /// <summary>Canvas position of a world point, clamped to the screen edge when off screen or behind.</summary>
        static Vector2 Project(Camera cam, Vector3 world, float scale, Vector2 canvasSize, out bool clamped,
            out Vector2 offscreenDir)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            Vector2 p = new Vector2(sp.x, sp.y) / scale;
            clamped = PanelPlacement.ClampToScreen(p, sp.z <= 0, canvasSize, out Vector2 tip, out offscreenDir);
            return tip;
        }

        /// <summary>
        /// Names the target beside its ring, on the far side from the incoming arrow so the line never
        /// crosses the text (for clamped targets: inward from the screen edge). On the clock, where all that
        /// surrounds a ring is full, a wide screen has it at the arrow's other end, on the dark beside the card.
        /// </summary>
        void PlaceCaption(Vector2 start, Vector2 outward, Vector2 tip, bool clamped, Vector2 offscreenDir, float alpha, Vector2 size)
        {
            SetCaptionAlpha(alpha);
            if (alpha <= 0.001f) return;

            float gap = clamped ? 20f : AttentionArrow.RingRadius + 10f, along = Mathf.Abs(tip.x - start.x) - 2 * gap;
            bool atCard = !clamped && !ScreenLayout.IsPortrait && !GraphScene.IsEconomy && GraphWarp.Current.Unroll < 0.5f && Mathf.Abs(outward.x) > 0.5f && along > brokenWidth;
            float toLeft = tip.x - gap - 12f, toRight = size.x - 12f - tip.x - gap;
            // in a narrow window neither side may hold one line: then the date goes under the name (and stays there while the picture drifts)
            bool two = captionWidth > (atCard ? along : Mathf.Max(toLeft, toRight)) - (captionTwo ? 24f : 0f);
            if (two != captionTwo)
            {
                captionTwo = two;
                caption.text = two ? captionBroken : captionLine;
            }

            float width = two ? brokenWidth : captionWidth, high = (two ? 2 : 1) * CaptionSize * 1.35f, edge = 0.5f * high + 7f;
            bool left = atCard ? outward.x < 0 : clamped ? offscreenDir.x > 0.3f : arrow.TipDirection.x < -0.3f;
            if (!atCard && width > (left ? toLeft : toRight)) left = toLeft > toRight;

            float y = clamped ? tip.y - offscreenDir.y * 24f : tip.y;
            // a name too long even so keeps inside the window
            float over = Mathf.Max(0, width - (left ? toLeft : toRight));
            // (at the card on that side of the arrow which it does not bend to)
            Vector2 pos = atCard ? new Vector2(start.x, start.y + (tip.y > start.y ? -1 : 1) * (0.5f * high + 9f)) : new Vector2(tip.x + (left ? over - gap : gap - over), y);
            pos.y = Mathf.Clamp(pos.y, edge, size.y - edge);
            RectTransform rt = caption.rectTransform;
            rt.pivot = new Vector2(left ? 1 : 0, 0.5f);
            rt.anchoredPosition = pos;
            caption.alignment = left ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            // the plate spans the text from the same side, a margin wider
            RectTransform plate = captionPlate.rectTransform;
            plate.pivot = rt.pivot;
            plate.anchoredPosition = pos + new Vector2(left ? CaptionPlateMargin.x : -CaptionPlateMargin.x, 0);
            plate.sizeDelta = new Vector2(width + 2 * CaptionPlateMargin.x, high + 2 * CaptionPlateMargin.y);
        }

        /// <summary>
        /// Fades the arrow's caption and its plate together. The plate is shown only while the caption is and has text (the
        /// Now beacon's is empty, where the plate stood beside the ring as a dark pill on the bright lines).
        /// </summary>
        void SetCaptionAlpha(float alpha)
        {
            caption.alpha = alpha;
            Color c = CaptionPlateColor;
            c.a *= alpha;
            captionPlate.color = c;
            bool shown = alpha > 0.001f && captionWidth > 0;
            if (captionPlate.gameObject.activeSelf != shown) captionPlate.gameObject.SetActive(shown);
        }

        /// <summary>If the viewer moves the anchor under the panel, the panel moves to another slot.</summary>
        void KeepPanelClear(Rect panelRect, Vector2 tip, bool clamped, Vector2 size)
        {
            // only once the view has settled: mid-flight the target sweeps across the screen
            if (!active || clamped || !panel.IsSettled || relocateTimer > 0) return;
            if (root.Rig.Flying || GraphWarp.Animating) return;
            if (PanelPlacement.Distance(panelRect, tip) > 12f) return;
            bool card = index < 0 || index >= steps.Count;
            PanelSlot? side = PreferredSlot;
            panel.Relocate(s => PanelPlacement.Choose(s, size, true, tip, card, side));
            relocateTimer = RelocateCooldown;
        }

        /// <summary>What the stop calls its anchor, else the anchor's label, and unless that already carries a date, when it happened (dim).</summary>
        static string CaptionText(Anchor a, string called)
        {
            // the beacon names the present itself: a caption beside its ring printed "Now" a second time
            if (a.Key == "now" && string.IsNullOrEmpty(called)) return "";
            string label = !string.IsNullOrEmpty(called) ? called : string.IsNullOrEmpty(a.Label) ? a.Key : a.Label;
            // "time:" and figures ("Name (born-died)") are labeled with their dates already; the economy's anchors are
            // all in its own recent years, where a deep-time age ("22 months ago") reads as noise
            if (a.Key.StartsWith("time:", System.StringComparison.Ordinal) || GraphScene.IsEconomy) return label;
            foreach (char ch in label)
            {
                if (char.IsDigit(ch)) return label;
            }

            string when = a.When(a.YearsAgo);
            return $"{label}{DateGap}<color=#{UiFactory.Hex(GraphStyle.TextDim)}>{when}</color>";
        }

        /// <summary>What stands between a caption's name and its date.</summary>
        const string DateGap = "    ";

        static bool TextFieldFocused()
        {
            EventSystem es = EventSystem.current;
            GameObject selected = es != null ? es.currentSelectedGameObject : null;
            if (selected == null) return false;
            TMP_InputField field = selected.GetComponent<TMP_InputField>();
            return field != null && field.isFocused;
        }

        /// <summary>Clicked buttons keep the selection; Space / Enter would then click them a second time.</summary>
        static void ReleaseUiFocus()
        {
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);
    }

    /// <summary>A chapter of the guided tour: a view and the first stop that shows it.</summary>
    public struct TourChapter
    {
        public string PresetId;
        public string Title;
        public int FirstStep;
    }
}
