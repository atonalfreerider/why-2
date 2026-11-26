using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Matter;

namespace Why.UI
{
    /// <summary>
    /// The on-screen UI around the graph (everything except the guided tour's own panel): the current
    /// view's title, the preset bar, the level legend with the lifeline readout, the tour and help
    /// buttons, label tooltips and click-to-focus, the controls sheet and F3 stats. All neutral grey and
    /// white; the legend swatches are the only hue. While the tour runs, the title, preset bar and the
    /// tour / help buttons step aside for the director (its panel has its own controls, and a help sheet
    /// would sit over the narration while autoplay moves on beneath it), and labels show no tooltips and
    /// take no clicks.
    ///
    /// On a portrait screen (500x889 canvas units at 9:16, so the text reads on a phone) the same blocks re-flow
    /// in place: the title wraps beside the buttons at the top, the preset bar becomes full-width rows along the
    /// bottom edge (above the safe area) with the legend and readout stacked above it, and the help sheet stacks
    /// its columns.
    /// </summary>
    [GraphScenes(GraphScene.Why, GraphScene.Economy, GraphScene.Personal)]
    public sealed class Hud : GraphModule
    {
        /// <summary>Below the director's tour panel (50), so a tour card is never covered by a corner block.</summary>
        const int SortingOrder = 40;

        /// <summary>The help sheet and tooltips sit above every panel.</summary>
        const int OverlaySortingOrder = 200;

        const float TitleWidth = 620f;
        const float TopButtonHeight = 30f;

        /// <summary>Height of the title block (brand, title, a two-line subtitle) before it is measured.</summary>
        const float TitleHeight = 100f;

        /// <summary>
        /// The title block's panel: its fill (the view's title and subtitle sit over the bloomed scene, where bare text read
        /// at a median background of 70-82 / 255; at 0.8 the hills' gold halo rings, brighter without a tonemapper, still
        /// rose to about 120 behind the brand line's dim letters) and inner padding; the brand, title and subtitle rows from
        /// its top.
        /// </summary>
        const float TitleFill = 0.9f, TitlePad = 10f, TitleRowY = 19f, SubtitleRowY = 45f;

        /// <summary>A left click that moves further than this (1080p pixels) is a drag, not a click.</summary>
        const float ClickSlopPx = 6f;

        // click-to-focus
        const float FocusSeconds = 1.3f;
        const float FocusZoom = 0.6f;
        const float FocusMinDistance = 0.3f;
        const float FocusDim = 0.6f;

        GraphRoot root;
        Canvas hudCanvas, overlay;
        RectTransform canvasRect, titleBlock, tourRect, helpRect;
        UiFade hudFade, titleFade, presetFade, topButtonsFade;
        TextMeshProUGUI presetTitle, presetSubtitle;
        HudPresetBar presetBar;
        HudLegend legend;
        HudTooltip tooltip;
        HudHelp help;
        HudStats stats;

        Vector2 laidOutSize, brandSize;
        int laidOutVersion = -1;
        float titleWidth = TitleWidth, subtitleTwoLines, subtitleThreeLines;
        float legendBottomWithBar = HudKit.Margin, legendBottomAlone = HudKit.Margin;
        bool loaded, tourWasActive, ownsHighlight, pressValid, probing;
        readonly object probeKey = new object();
        IdRange focusIds = IdRange.Empty;
        Vector2 pressPosition;
        LabelSpec resolvedLabel;
        Anchor resolvedAnchor;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            hudCanvas = UiFactory.CreateCanvas("Hud", SortingOrder, transform);
            canvasRect = (RectTransform)hudCanvas.transform;
            RectTransform content = UiFactory.Rect(canvasRect, "Content").Fill();

            // built while active so every text can be measured; the fades are created afterwards
            BuildTitle(content);
            float stackTop = BuildTopButtons(content);
            legend = new HudLegend(content);
            presetBar = new HudPresetBar(content, p => root.Focus(p), GraphRoot.OpenOtherScene);
            // the graph's labels keep out from under the preset bar while it shows (it fades out for the tour)
            LabelSystem.KeepClear(presetBar.Rect);
            stats = new HudStats(content, stackTop);

            overlay = UiFactory.CreateCanvas("HudOverlay", OverlaySortingOrder, transform);
            help = new HudHelp(overlay.transform);
            tooltip = new HudTooltip(overlay.transform);

            presetFade = new UiFade(presetBar.Rect.gameObject, 1, 4f, true);
            hudFade = new UiFade(content.gameObject, 0, 1.6f, true);

            root.FocusChanged += OnFocusChanged;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            loaded = true;
            hudFade.Show(true);
            OnFocusChanged(root.CurrentPreset);
        }

        void OnDestroy()
        {
            if (root != null) root.FocusChanged -= OnFocusChanged;
        }

        // ------------------------------------------------------------------ building

        /// <summary>
        /// The view's title block: brand, title and subtitle on a panel that grows with them (the subtitle in full text color,
        /// two lines at most; how to read the colors is the legend's job).
        /// </summary>
        void BuildTitle(RectTransform parent)
        {
            RectTransform block = titleBlock = HudKit.FramedPanel(parent, "Title", TitleFill);
            block.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(HudKit.Margin, -HudKit.Margin), new Vector2(TitleWidth, TitleHeight));
            // the graph's labels keep out from under the title while it shows (it fades out for the tour; the Sun's icon ran
            // under its edge in the mammals view), measured as it grows and shrinks with the view's title
            LabelSystem.KeepClear(block);

            string brandText = GraphScene.IsEconomy ? "WHY  \u00B7  ECONOMY"
                : GraphScene.IsPersonal ? "WHY  \u00B7  PERSONAL"
                : "WHY";
            TextMeshProUGUI brand = HudKit.Line(block, "Brand", brandText, HudKit.SizeSmall, GraphStyle.TextDim, FontStyles.Bold);
            brand.characterSpacing = 30;
            brandSize = HudKit.FitText(brand);
            HudKit.PlaceTopLeft(brand.rectTransform, TitlePad, TitlePad - 2, brandSize);

            presetTitle = HudKit.Line(block, "Preset", "", HudKit.SizeTitle, GraphStyle.Text);
            presetTitle.overflowMode = TextOverflowModes.Ellipsis;

            presetSubtitle = UiFactory.Text(block, "Subtitle", "", HudKit.SizeBody, GraphStyle.Text);
            presetSubtitle.overflowMode = TextOverflowModes.Ellipsis;
            subtitleTwoLines = HudKit.Measure(presetSubtitle, "Ag\nAg").y;
            subtitleThreeLines = HudKit.Measure(presetSubtitle, "Ag\nAg\nAg").y;
            LayoutTitle();

            titleFade = new UiFade(block.gameObject, 0, 2.5f, false);
        }

        /// <summary>
        /// Sizes the title's panel to its texts at the current wrapping width: the title on one line (an ellipsis past the
        /// width), the subtitle wrapped to two lines at most (three in the narrow portrait column, which the portrait
        /// framings leave room for), an ellipsis past them.
        /// </summary>
        void LayoutTitle()
        {
            float inner = Mathf.Max(40f, titleWidth - 2 * TitlePad);
            float title = Mathf.Min(HudKit.Measure(presetTitle, presetTitle.text).x, inner);
            HudKit.PlaceTopLeft(presetTitle.rectTransform, TitlePad, TitlePad + TitleRowY, new Vector2(Mathf.Max(title, 1), 24));

            bool subtitled = presetSubtitle.text.Length > 0;
            Vector2 sub = subtitled ? HudKit.Measure(presetSubtitle, presetSubtitle.text, inner) : Vector2.zero;
            sub.y = Mathf.Min(sub.y, ScreenLayout.IsPortrait ? subtitleThreeLines : subtitleTwoLines);
            HudKit.PlaceTopLeft(presetSubtitle.rectTransform, TitlePad, TitlePad + SubtitleRowY, new Vector2(Mathf.Max(sub.x, 1), Mathf.Max(sub.y, 1)));

            float width = Mathf.Max(brandSize.x, Mathf.Max(title, sub.x)) + 2 * TitlePad;
            float height = TitlePad + (subtitled ? SubtitleRowY + sub.y : TitleRowY + 24) + TitlePad;
            titleBlock.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Min(width, titleWidth)), Mathf.Ceil(height));
        }

        /// <summary>Tour and help buttons, top-right. Returns the y below them (for the stats panel).</summary>
        float BuildTopButtons(RectTransform parent)
        {
            RectTransform group = UiFactory.Rect(parent, "TopButtons").Fill();
            string faint = "<color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">";
            Button tour = TopButton(group, "TourButton", "Guided tour  " + faint + "(T)</color>", root.RequestTour);
            ((Image)tour.targetGraphic).color = new Color(1, 1, 1, 0.1f);
            tourRect = (RectTransform)tour.transform;
            if (GraphScene.IsPersonal) tourRect.gameObject.SetActive(false);
            Button helpButton = TopButton(group, "HelpButton", "Help  " + faint + "(H)</color>", () => help.Toggle());
            helpRect = (RectTransform)helpButton.transform;
            PlaceTopButtons(HudKit.Margin, HudKit.Margin);
            // the graph's labels keep out from under the buttons, and so from the strip between them and the screen's edges
            // (the group fades out for the tour); the group itself fills the screen, so each button is a block
            if (!GraphScene.IsPersonal) LabelSystem.KeepClear(tourRect);
            LabelSystem.KeepClear(helpRect);

            topButtonsFade = new UiFade(group.gameObject, 1, 4f, true);
            return HudKit.Margin + TopButtonHeight + HudKit.Gap;
        }

        /// <summary>Tour and help buttons, right-aligned this far from the right and top screen edges.</summary>
        void PlaceTopButtons(float right, float top)
        {
            tourRect.anchoredPosition = new Vector2(-right, -top);
            float offset = tourRect.gameObject.activeSelf ? tourRect.sizeDelta.x + HudKit.Gap * 0.6f : 0f;
            helpRect.anchoredPosition = new Vector2(-right - offset, -top);
        }

        /// <summary>Width of the tour and help buttons together.</summary>
        float TopButtonsWidth => (tourRect.gameObject.activeSelf ? tourRect.sizeDelta.x + HudKit.Gap * 0.6f : 0f) + helpRect.sizeDelta.x;

        static Button TopButton(RectTransform parent, string name, string label, System.Action onClick)
        {
            Button b = HudKit.Button(parent, name, label, HudKit.SizeBody, onClick);
            TextMeshProUGUI text = b.GetComponentInChildren<TextMeshProUGUI>();
            float width = HudKit.Measure(text, label).x + 30;
            ((RectTransform)b.transform).Place(Vector2.one, Vector2.one, Vector2.zero, new Vector2(width, TopButtonHeight));
            return b;
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            if (!loaded) return;

            bool tour = root.TourActive;
            if (tour != tourWasActive)
            {
                tourWasActive = tour;
                if (tour)
                {
                    // the director owns attention now; never clear its highlight from here
                    ownsHighlight = false;
                    help.Show(false);
                }

                titleFade.Show(!tour);
                presetFade.Show(!tour);
                topButtonsFade.Show(!tour);
                legend.SetBottom(LegendBottom, false);
            }

            HandleKeys(tour);
            HandleClicks(tour);
        }

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            hudFade.Tick(dt);
            if (!loaded) return;

            // the canvas size alone misses a flip near square (hysteresis) and safe-area changes; on the frame the
            // screen changes the canvas rect may still have the old size, so that layout uses the size the scaler
            // gives the canvas on the new screen (no frame laid out for the old shape)
            Vector2 size = canvasRect.rect.size;
            if (size != laidOutSize || laidOutVersion != ScreenLayout.Version)
            {
                if (laidOutVersion != ScreenLayout.Version) size = UiFactory.CanvasSize;
                laidOutSize = canvasRect.rect.size;
                laidOutVersion = ScreenLayout.Version;
                Relayout(size);
            }

            if (GraphScene.IsEconomy)
            {
                FollowEconomyTitle();
                // the wave's key follows the year on screen as well as the view (no attention swatch before the cloud is drawn)
                if (root.CurrentPreset != null) legend.SetView(root.CurrentPreset);
            }

            titleFade.Tick(dt);
            presetFade.Tick(dt);
            topButtonsFade.Tick(dt);
            legend.Tick(dt);
            help.Tick(dt);
            stats.Tick(dt, root);
            UpdateTooltip(size, dt);
        }

        void HandleKeys(bool tour)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || HudKit.TypingInField()) return;

            // during the tour Esc belongs to the director (it would close the sheet and exit the tour at once)
            if (!tour && (kb.hKey.wasPressedThisFrame || kb.slashKey.wasPressedThisFrame)) help.Toggle();
            if (kb.f3Key.wasPressedThisFrame) stats.Toggle();
            if (kb.gKey.wasPressedThisFrame && !GraphScene.IsEconomy && !GraphScene.IsPersonal) probing = !probing;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (help.Open) help.Show(false);
                else if (!tour) ClearFocus();
            }
        }

        /// <summary>A left click (not a drag, not over UI) on a label focuses it; on empty space it clears.</summary>
        void HandleClicks(bool tour)
        {
            if (!PointerInput.Available) return;
            Vector2 position = PointerInput.Position;

            if (PointerInput.PressedThisFrame)
            {
                Keyboard kb = Keyboard.current;
                bool shift = kb != null && kb.shiftKey.isPressed; // shift + left drag pans
                pressValid = !shift && !tour && !help.Open && !HudKit.PointerOverUi();
                pressPosition = position;
            }

            if (!PointerInput.ReleasedThisFrame || !pressValid) return;
            pressValid = false;
            float slop = ClickSlopPx * LabelSystem.UiScale;
            if ((position - pressPosition).sqrMagnitude > slop * slop) return;

            LabelSpec hovered = root.Labels.Hovered;
            // a label with an action of its own (the overview's doors) runs it in the label system; the HUD does not also focus it
            if (hovered != null && hovered.OnClick != null) return;
            if (hovered != null) FocusLabel(hovered);
            else ClearFocus();
        }

        /// <summary>Highlight what a label stands for and fly closer to its anchor.</summary>
        void FocusLabel(LabelSpec label)
        {
            bool hasAnchor = Anchors.TryGet(label.AnchorKey, out Anchor anchor);
            IdRange ids = hasAnchor && !anchor.Ids.IsEmpty ? anchor.Ids : label.Ids;
            if (!ids.IsEmpty)
            {
                Highlighter.Set(new[] { ids }, GraphStyle.HighlightGlow, FocusDim);
                ownsHighlight = true;
                focusIds = ids;
            }
            else
            {
                ClearFocus();
            }

            // aim at where the point will be once any running re-scale has finished
            Vector3 data = hasAnchor ? anchor.Data : label.Data;
            CameraPose pose = root.Rig.Pose;
            pose.Target = hasAnchor ? anchor.WorldUnder(GraphWarp.Target)
                : label.Fixed ? label.Data
                : GraphWarp.ToWorld(data.x, data.y, data.z, GraphWarp.Target);
            pose.Distance = Mathf.Max(pose.Distance * FocusZoom, Mathf.Min(pose.Distance, FocusMinDistance));
            root.Rig.FlyTo(pose, FocusSeconds);
        }

        /// <summary>
        /// Clear the highlight set by a click, but only while it is still the active one: the director and
        /// other modules (e.g. following a figure) replace it with their own, which is theirs to clear.
        /// </summary>
        void ClearFocus()
        {
            if (!ownsHighlight) return;
            ownsHighlight = false;
            if (Highlighter.HasHighlight && Highlighter.IsHighlighted(focusIds)) Highlighter.Clear();
        }

        void OnFocusChanged(ViewPreset preset)
        {
            if (!loaded || preset == null) return;
            presetBar.SetActive(preset);
            legend.SetView(preset);

            // a new view fades its title in; re-scaling the same lens only updates the subtitle
            string title = preset.Title ?? "";
            bool newTitle = title != presetTitle.text;
            presetTitle.text = title;
            presetSubtitle.text = preset.Subtitle ?? "";
            LayoutTitle();
            if (newTitle && !root.TourActive) titleFade.Replay();
        }

        /// <summary>
        /// The economy's presets are refreshed in place (the section's title follows the year under the scrubber, "The cut
        /// through 1990"), so the title line follows the focused preset's title between focus changes, without the fade.
        /// </summary>
        void FollowEconomyTitle()
        {
            ViewPreset preset = root.CurrentPreset;
            if (preset == null) return;
            string title = preset.Title ?? "", subtitle = preset.Subtitle ?? "";
            if (title == presetTitle.text && subtitle == presetSubtitle.text) return;
            presetTitle.text = title;
            presetSubtitle.text = subtitle;
            LayoutTitle();
        }

        void Relayout(Vector2 size)
        {
            bool portrait = ScreenLayout.IsPortrait;
            if (portrait) RelayoutPortrait(size);
            else RelayoutLandscape(size);
            help.Layout(size, portrait);
            legend.SetBottom(LegendBottom, true);
        }

        /// <summary>
        /// Keep the preset bar centered but clear of the legend (of its widest, so the bar never moves with the view's key);
        /// when one row does not fit beside it, two rows do, and on a narrower screen the bar takes the bottom edge in as
        /// many rows as it needs, with the legend above it. Never scaled down: scaled to fit one row, its captions were
        /// 5-6 px.
        /// </summary>
        void RelayoutLandscape(Vector2 size)
        {
            // the corner blocks at their authored places (they move in portrait)
            PlaceTitle(HudKit.Margin, HudKit.Margin, TitleWidth);
            PlaceTopButtons(HudKit.Margin, HudKit.Margin);
            stats.Place(HudKit.Margin, HudKit.Margin + TopButtonHeight + HudKit.Gap);
            legend.SetLeft(HudKit.Margin);
            legend.SetMaxWidth(HudLegend.MaxWidth, 0);
            legendBottomAlone = HudKit.Margin;
            legendBottomWithBar = HudKit.Margin;
            presetBar.SingleRow();

            float barWidth = presetBar.Width;
            float clearOfLegend = HudKit.Margin + HudLegend.MaxWidth + HudKit.Gap * 2;
            float left = Mathf.Max((size.x - barWidth) * 0.5f, clearOfLegend);
            if (left + barWidth <= size.x - HudKit.Margin)
            {
                presetBar.Place(left, HudKit.Margin, 1);
                return;
            }

            presetBar.Flow(size.x - HudKit.Margin - clearOfLegend);
            if (presetBar.Rows <= 2)
            {
                presetBar.Place(clearOfLegend, HudKit.Margin, 1);
                return;
            }

            float barHeight = presetBar.Flow(size.x - 2 * HudKit.Margin);
            presetBar.Place(HudKit.Margin, HudKit.Margin, 1);
            legendBottomWithBar = HudKit.Margin + barHeight + HudKit.Gap;
        }

        /// <summary>
        /// Portrait: title top-left (wrapping beside the buttons), buttons and stats top-right; along the
        /// bottom edge the preset bar in full-width rows, with the legend and the lifeline readout above it.
        /// Everything stays inside the safe area.
        /// </summary>
        void RelayoutPortrait(Vector2 size)
        {
            const float m = HudKit.PortraitMargin;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float safeBottom, out float safeTop);
            float top = m + safeTop;
            PlaceTitle(m, top, Mathf.Max(160f, size.x - 2 * m - TopButtonsWidth - HudKit.Gap * 2));
            PlaceTopButtons(m, top);
            stats.Place(m, top + TopButtonHeight + HudKit.Gap);
            legend.SetLeft(m);
            // the bottom band above the bar is short on a phone: the key keeps its swatches and the start of its reading
            legend.SetMaxWidth(size.x - 2 * m, 2);

            float bottom = m + safeBottom;
            float barHeight = presetBar.Flow(size.x - 2 * m);
            presetBar.Place(m, bottom, 1);
            legendBottomWithBar = bottom + barHeight + HudKit.Gap;
            legendBottomAlone = bottom;
        }

        /// <summary>
        /// The title block's top-left corner (canvas units from the top-left) and wrapping width. Beside the
        /// portrait buttons a long title (a followed figure's name) ends in an ellipsis instead of running under them.
        /// </summary>
        void PlaceTitle(float left, float top, float width)
        {
            titleWidth = width;
            titleBlock.anchoredPosition = new Vector2(left, -top);
            LayoutTitle();
        }

        /// <summary>The legend only makes room for the preset bar while the bar is shown (not during the tour).</summary>
        float LegendBottom => presetFade.Shown ? legendBottomWithBar : legendBottomAlone;

        /// <summary>
        /// The bottom of the view title's block, canvas units down from the top of the screen, at the tallest it grows to on this
        /// screen (two subtitle lines, three in portrait), whether or not it shows: the tour steps it aside, and the tour's
        /// picture cards (<see cref="TourPictures"/>) stand below its place, so it never comes back under them and they do not
        /// move with each view's subtitle.
        /// </summary>
        public float TitleBottom => titleBlock == null
            ? HudKit.Margin + TitleHeight
            : -titleBlock.anchoredPosition.y + Mathf.Max(titleBlock.sizeDelta.y,
                TitlePad + SubtitleRowY + (ScreenLayout.IsPortrait ? subtitleThreeLines : subtitleTwoLines) + TitlePad);

        /// <summary>
        /// Preset buttons explain their view; labels with an anchor explain what they mark, except while the tour runs: as
        /// with clicks, the director owns the screen then, and a label drifting under a resting pointer put its tooltip over
        /// the tour's card (the overlay sits above it).
        /// </summary>
        void UpdateTooltip(Vector2 canvasSize, float dt)
        {
            if (!PointerInput.Available) return;
            Vector2 screen = PointerInput.Position;
            // a headset's canvases are a virtual 1080p screen: map the camera's pixels onto it
            Vector2 pointer = PointerInput.IsXr
                ? Vector2.Scale(screen, new Vector2(canvasSize.x / Mathf.Max(root.Rig.Cam.pixelWidth, 1),
                    canvasSize.y / Mathf.Max(root.Rig.Cam.pixelHeight, 1)))
                : screen / Mathf.Max(overlay.scaleFactor, 1e-4f);

            ViewPreset preset = presetFade.Shown ? presetBar.HoveredPreset : null;
            if (preset != null)
            {
                tooltip.Show(preset, preset.Title, null, preset.Subtitle);
            }
            else if (presetFade.Shown && presetBar.SceneHovered)
            {
                string target = presetBar.HoveredSceneTarget;
                if (target == GraphScene.Personal)
                    tooltip.Show(presetBar, "Your Life Story & Predictive Intelligence", "TAB",
                        "Map any individual's life timeline, economic mobility, candidate value rivers, and global fame-cloud position completely offline.");
                else if (target == GraphScene.Why)
                    tooltip.Show(presetBar, "Back to the universe", "TAB",
                        "From the Big Bang to this moment: matter, life and people. The economy is the newest link of that chain.");
                else
                    tooltip.Show(presetBar, "On to the economy", "TAB",
                        "The newest link of the chain: one country's economy, the United States, where every dollar is someone's choice.");
            }
            else if (!help.Open && !root.TourActive && TryHoveredAnchor(out LabelSpec label, out Anchor anchor))
            {
                tooltip.ShowAnchor(label, anchor, label.Text);
            }
            else if (probing && !help.Open && TryProbe(screen, out string heading, out string metaText, out string body))
            {
                tooltip.Update(probeKey, heading, metaText, body);
            }
            else
            {
                tooltip.Hide();
            }

            tooltip.Tick(pointer, canvasSize, dt);
        }

        /// <summary>
        /// The scale probe (G): the point of the matter plane under the cursor, read off the physical map the
        /// grid is drawn from (<see cref="MatterScale"/>): metres from our lineage, metres and years per world unit; and,
        /// as the grid draws its waves there (<see cref="ExpansionGridLayer.Read"/>) where they show, the area one pixel
        /// covers with the finest waves open, the wave under the cursor and its nearest crest.
        /// </summary>
        bool TryProbe(Vector2 screen, out string heading, out string metaText, out string body)
        {
            heading = metaText = body = null;
            if (HudKit.PointerOverUi() || root.Rig == null || root.Rig.Cam == null) return false;
            MatterScale scale = root.Context.Shared<MatterScale>(ExpansionGridLayer.ScaleKey);
            if (scale == null) return false;

            // the matter plane under the cursor, then back through the warp to the clock
            Ray ray = root.Rig.Cam.ScreenPointToRay(screen);
            float planeY = GraphStyle.MatterY * GraphWarp.Current.YScale;
            if (Mathf.Abs(ray.direction.y) < 1e-5f) return false;
            float along = (planeY - ray.origin.y) / ray.direction.y;
            if (along <= 0) return false;
            GraphWarp.Inverse(ray.GetPoint(along), out float u, out float rho);
            if (u < MatterLayout.EndArc || rho < -0.15f) return false;
            float envelope = scale.EnvelopeAt(u);
            if (rho > 1.25f * envelope) return false;
            rho = Mathf.Max(rho, 0);

            double log10Radius = scale.Log10Radius(u, rho);
            double log10Scale = Math.Log10(Math.Max(scale.MetresPerUnit(u, rho), 1e-300));
            double log10Years = Math.Log10(Math.Max(MatterScale.YearsPerUnit(u), 1e-300));
            MatterScale.Knot region = scale.Region(u, rho);
            bool beyond = log10Radius > scale.Log10UniverseRadius(u);

            heading = Power(log10Radius) + " m from our lineage";
            string when = DeepTime.FormatYearsAgo(DeepTime.YearsAgo(u), root.Context.NowYear).ToUpperInvariant();
            metaText = when + "    " + (beyond ? "BEYOND THE OBSERVABLE UNIVERSE" : "INSIDE: " + region.Name.ToUpperInvariant());

            body = "1 unit of the graph outward = " + Power(log10Scale) + " m\n" +
                   "1 unit along the clock = " + Power(log10Years) + " years";

            // the waves under the cursor as the grid draws them (the matter's collapse into our lineage's bodies included): the
            // area a pixel covers with the finest waves open there, as the legend's readout says it of the centre of the screen,
            // and the wave the cursor is in with its nearest crest, so a line on screen can be checked against its number. By
            // the readout's rule: never in a headset or while the graph grows from the Big Bang (Readable), and only where the
            // waves under the cursor show (Shows: the view, the lens and the grid's own fades there)
            ExpansionGridLayer grid = ExpansionGridLayer.Current;
            if (grid != null && grid.Readable && grid.Read(root.Rig.Cam, screen, out SpaceLod.Reading waves) && grid.Shows(waves))
            {
                body += "\n" + SpaceLod.Describe(waves, false, true) +
                        "\nmatter here lies " + Power(waves.ComovingLog10) + " m from us today; nearest crest 10^" + waves.CrestDecade + " m, " +
                        (waves.CrestRho - waves.Rho).ToString("+0.00;-0.00", System.Globalization.CultureInfo.InvariantCulture) + " units from here";
            }
            else if (beyond)
            {
                body += "\nno waves: beyond the observable universe";
            }

            return true;
        }

        /// <summary>10^N with one decimal, and the plain number for small exponents ("10^21.5 m", "36 m").</summary>
        static string Power(double log10)
        {
            if (log10 < 3) return Math.Pow(10, log10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            return "10^" + log10.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>The hovered label's anchor, resolved once per label ("time:" anchors are built on demand).</summary>
        bool TryHoveredAnchor(out LabelSpec label, out Anchor anchor)
        {
            label = root.Labels.Hovered;
            anchor = null;
            if (label == null || HudKit.PointerOverUi()) return false;
            if (label != resolvedLabel)
            {
                resolvedLabel = label;
                resolvedAnchor = Anchors.TryGet(label.AnchorKey, out Anchor a) ? a : null;
            }

            anchor = resolvedAnchor;
            return anchor != null;
        }
    }
}
