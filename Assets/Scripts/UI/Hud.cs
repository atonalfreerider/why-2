using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;
using Why.Matter;

namespace Why.UI
{
    /// <summary>
    /// The on-screen UI around the graph (everything except the guided tour's own panel): the current view's name and what one
    /// sees in it, the way to the other views (the universe's time track, <see cref="HudTimeTrack"/>; the other scenes' preset
    /// bar), the key with the lifeline readout, the tour and help buttons, label tooltips and click-to-focus, the controls
    /// sheet and F3 stats. All neutral grey and white; the tiers and swatches are the only hue. While the tour runs, the title,
    /// the track or bar and the tour / help buttons step aside for the director (its panel has its own controls, and a help
    /// sheet would sit over the narration while autoplay moves on beneath it), and labels show no tooltips and take no clicks.
    /// The frontier has an interface of its own: there everything but the two buttons steps aside.
    ///
    /// On a portrait screen (500x889 canvas units at 9:16, so the text reads on a phone) the same blocks re-flow
    /// in place: the title stands beside the buttons at the top (the universe's sentence runs on under them), the track or bar
    /// runs along the bottom edge (above the safe area) with the legend and readouts stacked above it, and the help sheet
    /// stacks its columns.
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
        const float TitlePad = 10f, TitleRowY = 19f, SubtitleRowY = 45f;

        // the universe's title: the view's name large, one sentence under it, no brand line and no panel but a soft plate
        const float NameSize = 25f, SentenceSize = 16f, PortraitNameSize = 21f, PortraitSentenceSize = 14.5f, SentenceWidth = 640f;

        /// <summary>
        /// What one sees in each view, in one sentence: the universe's titles say it here (and one view's name in plainer words);
        /// the presets' own texts are the tours'. Views without one (a followed life, the lens) show their preset's.
        /// </summary>
        static readonly Dictionary<string, (string name, string sentence)> Sentences = new Dictionary<string, (string, string)>
        {
            { "overview", (null, "One path from the Big Bang to you: matter, then life, then us.") },
            { "cosmos", (null, "Space stretches, and gravity gathers matter into galaxies.") },
            { "stars", (null, "A cloud of gas falls in on itself and lights up: the Sun.") },
            { "earth", (null, "Rock gathers into a planet, a collision makes the Moon, life begins.") },
            { "life", (null, "Every branch is a kind of living thing, and all of them grew from one.") },
            { "complex_life", (null, "Cells join into bodies, and the tree spreads into plants and animals.") },
            { "permian_triassic", (null, "Most species die out, and the few that are left fill the world again.") },
            { "mammals", (null, "Small in the dinosaurs' shadow, everywhere once they are gone.") },
            { "kpg", (null, "A rock from beyond Jupiter ends the age of dinosaurs.") },
            { "hominins", (null, "One branch of apes stands up, picks up stones, and becomes us.") },
            { "prehistory", (null, "Our species walks out of Africa and, near the end, begins to farm.") },
            { "civilizations", (null, "Each stream is a people. The wider it runs, the more power it holds.") },
            { "modern", (null, "With machines, people and wealth multiply, and the streams widen.") },
            { "footprint", (null, "People above the life they farm, above the matter they dig.") },
            { "smv", ("Women and men", "Each line is a life. It rises while others seek that person out.") },
            { "present", (null, "Every line that has not ended arrives here.") },
            { "frontier", (null, "Why it is as it is, where everyone stands, what may come.") },
        };

        /// <summary>A left click that moves further than this (1080p pixels) is a drag, not a click.</summary>
        const float ClickSlopPx = 6f;

        // click-to-focus
        const float FocusSeconds = 1.3f;
        const float FocusZoom = 0.6f;
        const float FocusMinDistance = 0.3f;
        const float FocusDim = 0.6f;

        GraphRoot root;
        Canvas hudCanvas, overlay;
        RectTransform canvasRect, titleBlock, tourRect, helpRect, viewsRect;
        UiFade hudFade, titleFade, presetFade, topButtonsFade;
        TextMeshProUGUI presetTitle, presetSubtitle;
        HudPresetBar presetBar;
        HudTimeTrack track;
        HudLegend legend;
        HudTooltip tooltip;
        HudHelp help;
        HudViews views;

        static Hud current;
        static object speaker;
        static string said, leadsTo;
        static Action leads;
        static int sheetFrame = -9;
        readonly EscapeShield escape = new EscapeShield();

        /// <summary>While a part of a view is looked at more closely: a sentence that stands under the view's name in place of its own, and under that a word that leads
        /// back to the whole. Without either, who spoke falls silent (and only who spoke last does).</summary>
        public static void Say(object who, string sentence, string to = null, Action back = null)
        {
            if (sentence == null && to == null)
            {
                if (speaker != who) return;
                speaker = null;
            }
            else speaker = who;

            said = sentence;
            leadsTo = to;
            leads = back;
        }

        static string headName, headWhen, keyWords;

        /// <summary>A part that draws a state over the open view gives the title its own name and the small words beside it; null gives it back.</summary>
        public static void Head(string name, string small)
        {
            headName = name;
            headWhen = small;
        }

        /// <summary>Such a part's own second line of the key; null gives it back.</summary>
        public static void Key(string words) => keyWords = words;

        /// <summary>How far down the title's block reaches (canvas units from the top), at the tallest it grows to.</summary>
        public static float TitleFoot => current != null ? current.TitleBottom : HudKit.Margin;

        /// <summary>How far to the right the key at the lower left reaches (canvas units).</summary>
        public static float KeyReach => current != null && current.legend != null ? HudKit.Margin + current.legend.Width : HudKit.Margin;

        /// <summary>The camera has come near to one thing of the open view, by a click on it: what it is stands under the view's name, and the word there, Escape and
        /// Backspace lead back to the whole view.</summary>
        public static void Near(string sentence)
        {
            Hud hud = current;
            if (hud == null || !Universe || FrontierShown || hud.aside) return;
            hud.near = true;
            Say(hud, sentence, hud.titleName, hud.goBack);
        }

        bool near;
        Action goBack;
        FrontierWord back;

        void GoBack()
        {
            if (!near || root.CurrentPreset == null) return;
            root.Focus(root.CurrentPreset);
        }

        /// <summary>A sheet (the help, the ways to see) is open, or was closed just now: the keys and clicks are its own.</summary>
        public static bool SheetUp => Time.frameCount - sheetFrame <= 1;

        string saidShown, leadsShown, headShown;
        /// <summary>The graph has risen over the clock: the bar of time and its moments mean nothing then.</summary>
        bool graphAway;
        HudStats stats;

        Vector2 laidOutSize, brandSize;
        string titleName = "", titleSentence = "", titleWhen;
        int laidOutVersion = -1;
        float titleWidth = TitleWidth, sentenceWidth = TitleWidth, titleRow = TitleRowY, titleHeight = 24, subtitleRow = SubtitleRowY, subtitleTwoLines, subtitleThreeLines, subtitleSixLines;
        float legendBottomWithBar = HudKit.Margin, legendBottomAlone = HudKit.Margin;
        bool loaded, tourWasActive, ownsHighlight, pressValid, probing, wandered;
        readonly object probeKey = new object();
        IdRange focusIds = IdRange.Empty;
        Vector2 pressPosition;
        LabelSpec resolvedLabel;
        Anchor resolvedAnchor;

        /// <summary>
        /// The frontier is on screen: its own interface takes the place of the title, the key, the readouts and the track, and
        /// the number keys 1 to 5 are its lenses'.
        /// </summary>
        public static bool FrontierShown { get; private set; }

        static bool Universe => !GraphScene.IsEconomy && !GraphScene.IsPersonal;

        /// <summary>The help sheet is up: the key that closes it does nothing else.</summary>
        public static bool HelpOpen { get; private set; }

        /// <summary>
        /// "Your life" shows one of its new pictures, which have a frame of their own (<see cref="Personal.LifeFrame"/>): none of this
        /// interface is seen but the help.
        /// </summary>
        bool aside;

        /// <summary>A card lies over the foot of the screen, where the key stands.</summary>
        bool sheeted;

        /// <summary>What the earlier drawing's bar and key leave free at the foot for the four words.</summary>
        static float Lift => GraphScene.IsPersonal ? ScreenLayout.IsPortrait ? 58 : 40 : 0;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            current = this;
            goBack = GoBack;
            (headName, headWhen, keyWords) = (null, null, null);
            hudCanvas = UiFactory.CreateCanvas("Hud", SortingOrder, transform);
            canvasRect = (RectTransform)hudCanvas.transform;
            RectTransform content = UiFactory.Rect(canvasRect, "Content").Fill();

            // built while active so every text can be measured; the fades are created afterwards. The track first: its shade
            // lies under the other words
            FrontierShown = false;
            if (Universe) track = new HudTimeTrack(content, (p, s) => Choose(p, s), GraphRoot.OpenScene);
            BuildTitle(content);
            float stackTop = BuildTopButtons(content);
            legend = new HudLegend(content);
            if (track == null) presetBar = new HudPresetBar(content, p => Choose(p));
            // the graph's labels keep out from under the track or bar while it shows (it fades out for the tour)
            RectTransform way = track != null ? track.Rect : presetBar.Rect;
            LabelSystem.KeepClear(way);
            stats = new HudStats(content, stackTop);

            overlay = UiFactory.CreateCanvas("HudOverlay", OverlaySortingOrder, transform);
            help = new HudHelp(overlay.transform);
            if (Universe) views = new HudViews(overlay.transform, root);
            tooltip = new HudTooltip(overlay.transform);

            presetFade = new UiFade(way.gameObject, 1, 4f, true);
            hudFade = new UiFade(content.gameObject, 0, 1.6f, true);

            root.FocusChanged += OnFocusChanged;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            loaded = true;
            hudFade.Show(true);
            OnFocusChanged(root.CurrentPreset);
            if (!aside) return;
            // a new picture of "Your life" from the start: nothing of this is seen even while the screen fades in
            titleFade.Snap(0);
            presetFade.Snap(0);
            topButtonsFade.Snap(0);
        }

        void OnDestroy()
        {
            escape.Drop();
            if (root != null) root.FocusChanged -= OnFocusChanged;
            HelpOpen = false;
            if (current == this) current = null;
            Say(this, null);
        }

        // ------------------------------------------------------------------ building

        /// <summary>A view chosen on the bar or the track. On an upright screen an open card of a rule would lie over it, the same view
        /// chosen anew as well: it goes.</summary>
        void Choose(ViewPreset p, float seconds = 2.2f)
        {
            if (ScreenLayout.IsPortrait) Laws.LawDesk.Show(null);
            root.Focus(p, seconds);
        }

        /// <summary>
        /// The view's title block: brand, title and subtitle on a panel that grows with them (the subtitle in full text color,
        /// two lines at most; how to read the colors is the legend's job).
        /// </summary>
        void BuildTitle(RectTransform parent)
        {
            RectTransform block = titleBlock = HudSoft.Corner(parent, "Title");
            block.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(HudKit.Margin, -HudKit.Margin), new Vector2(TitleWidth, TitleHeight));
            // the graph's labels keep out from under the title while it shows (it fades out for the tour; the Sun's icon ran
            // under its edge in the mammals view), measured as it grows and shrinks with the view's title
            LabelSystem.KeepClear(block);

            if (!Universe)
            {
                string brandText = GraphScene.IsEconomy ? "WHY  \u00B7  ECONOMY" : "WHY  \u00B7  PERSONAL";
                TextMeshProUGUI brand = HudKit.Line(block, "Brand", brandText, HudKit.SizeSmall, GraphStyle.TextDim, FontStyles.Bold);
                brand.characterSpacing = 30;
                brandSize = HudKit.FitText(brand);
                HudKit.PlaceTopLeft(brand.rectTransform, TitlePad, TitlePad - 2, brandSize);
            }

            presetTitle = HudKit.Line(block, "Preset", "", HudKit.SizeTitle, GraphStyle.Text);
            presetTitle.overflowMode = TextOverflowModes.Ellipsis;

            presetSubtitle = UiFactory.Text(block, "Subtitle", "", HudKit.SizeBody, GraphStyle.Text);
            presetSubtitle.overflowMode = TextOverflowModes.Ellipsis;
            if (Universe) back = new FrontierWord(block, "Back", "", SentenceSize, Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.4f), () => leads?.Invoke()) { Reach = 8 };
            SizeTitle();
            LayoutTitle();

            titleFade = new UiFade(block.gameObject, 0, 2.5f, true);
        }

        /// <summary>The economy's scene on an upright screen: its names are longer than the room beside the buttons, so the name may
        /// take a second line, and the sentence and the key have more lines (the pictures there begin low enough).</summary>
        static bool Tall => GraphScene.IsEconomy && ScreenLayout.IsPortrait;

        /// <summary>What a second line of the name adds (0: it stands on one).</summary>
        float titleExtra;

        /// <summary>The title's letters and rows on this screen, and what two and three lines under it take.</summary>
        void SizeTitle()
        {
            titleRow = TitleRowY;
            subtitleRow = SubtitleRowY;
            titleHeight = 24;
            if (Universe)
            {
                bool tall = ScreenLayout.IsPortrait;
                presetTitle.fontSize = tall ? PortraitNameSize : NameSize;
                presetSubtitle.fontSize = tall ? PortraitSentenceSize : SentenceSize;
                titleRow = 0;
                titleHeight = tall ? 27 : 32;
                subtitleRow = titleHeight + 3;
            }

            subtitleTwoLines = HudKit.Measure(presetSubtitle, "Ag\nAg").y;
            subtitleThreeLines = HudKit.Measure(presetSubtitle, "Ag\nAg\nAg").y;
            subtitleSixLines = HudKit.Measure(presetSubtitle, "Ag\nAg\nAg\nAg\nAg\nAg").y;
        }

        /// <summary>
        /// Sizes the title's panel to its texts at the current wrapping widths: the title on one line (an ellipsis past the
        /// width), the subtitle wrapped to two lines at most (three on a portrait screen, which the portrait framings leave
        /// room for), an ellipsis past them.
        /// </summary>
        void LayoutTitle()
        {
            float inner = Mathf.Max(40f, titleWidth - 2 * TitlePad), wide = Mathf.Max(inner, sentenceWidth - 2 * TitlePad);
            if (Universe) WriteTitle(inner);
            presetTitle.textWrappingMode = TextWrappingModes.NoWrap;
            float title = HudKit.Measure(presetTitle, presetTitle.text).x;
            titleExtra = 0;
            if (Tall && title > inner)
            {
                presetTitle.textWrappingMode = TextWrappingModes.Normal;
                titleExtra = HudKit.Measure(presetTitle, "Ag\nAg").y - HudKit.Measure(presetTitle, "Ag").y;
            }

            title = Mathf.Min(title, inner);
            HudKit.PlaceTopLeft(presetTitle.rectTransform, TitlePad, TitlePad + titleRow, new Vector2(Mathf.Max(title, 1), titleHeight + titleExtra));

            bool subtitled = presetSubtitle.text.Length > 0;
            float row = subtitleRow + titleExtra - (Universe && (headName != null ? headWhen : titleWhen) != null && presetTitle.text == (headName ?? titleName) ? WhenRise : 0);
            Vector2 sub = subtitled ? HudKit.Measure(presetSubtitle, presetSubtitle.text, wide) : Vector2.zero;
            sub.y = Mathf.Min(sub.y, (Tall ? subtitleSixLines : ScreenLayout.IsPortrait ? subtitleThreeLines : subtitleTwoLines) + HeadRow);
            HudKit.PlaceTopLeft(presetSubtitle.rectTransform, TitlePad, TitlePad + row, new Vector2(Mathf.Max(sub.x, 1), Mathf.Max(sub.y, 1)));

            float width = Mathf.Max(brandSize.x, Mathf.Max(title, sub.x)) + 2 * TitlePad;
            float height = TitlePad + (subtitled ? row + sub.y : titleRow + titleHeight + titleExtra) + TitlePad;
            if (back != null)
            {
                back.Show(leadsTo != null);
                if (leadsTo != null)
                {
                    back.Text.text = "\u2039  " + leadsTo;
                    back.Place(TitlePad, height + 0.5f * BackHigh - TitlePad + 2);
                    height += BackHigh;
                }
            }

            titleBlock.sizeDelta = new Vector2(Mathf.Ceil(Mathf.Min(width, wide + 2 * TitlePad)), Mathf.Ceil(height));
        }

        /// <summary>A part's own title on a phone has its small words on a line of their own: the sentence keeps its lines under it.</summary>
        float HeadRow => headName != null && ScreenLayout.IsPortrait ? WhenRow : 0;

        /// <summary>The room of the word that leads back to the whole view.</summary>
        const float BackHigh = 28;

        /// <summary>A line of its own for the view's time stands this much closer to the name, and this far over the sentence.</summary>
        const int WhenRise = 3, WhenRow = 21;

        /// <summary>
        /// The universe's title: the view's time in dimmer letters after its name, or where the buttons leave no room for both
        /// on a line of its own over the sentence.
        /// </summary>
        void WriteTitle(float room)
        {
            string name = headName ?? titleName, small = headName != null ? headWhen : titleWhen;
            presetTitle.text = name;
            string sentence = said ?? titleSentence;
            presetSubtitle.text = sentence;
            if (small == null) return;
            string when = "<color=#" + UiFactory.Hex(Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.3f)) + ">" + small + "</color>";
            string both = name + "<space=14><size=" + presetSubtitle.fontSize.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ">" + when + "</size>";
            if (!ScreenLayout.IsPortrait && HudKit.Measure(presetTitle, both).x <= room) presetTitle.text = both;
            else presetSubtitle.text = "<line-height=" + WhenRow + ">" + when + "\n</line-height>" + sentence;
        }

        /// <summary>A view's name and the sentence under it: the universe's own, else the preset's.</summary>
        static (string name, string sentence) Words(ViewPreset preset)
        {
            (string name, string sentence) own = default;
            if (Universe && preset.Id != null) Sentences.TryGetValue(preset.Id, out own);
            return (own.name ?? preset.Title ?? "", own.sentence ?? preset.Subtitle ?? "");
        }

        /// <summary>Tour and help buttons, top-right. Returns the y below them (for the stats panel).</summary>
        float BuildTopButtons(RectTransform parent)
        {
            RectTransform group = UiFactory.Rect(parent, "TopButtons").Fill();
            Button tour = TopButton(group, "TourButton", ButtonName("Guided tour", "T", true), root.RequestTour);
            tourRect = (RectTransform)tour.transform;
            if (GraphScene.IsPersonal) tourRect.gameObject.SetActive(false);
            Button helpButton = TopButton(group, "HelpButton", ButtonName("Help", "H", true), () => help.Toggle());
            helpRect = (RectTransform)helpButton.transform;
            if (Universe)
            {
                Button viewsButton = TopButton(group, "ViewsButton", ButtonName("Views", "C", true), () => views.Toggle());
                viewsRect = (RectTransform)viewsButton.transform;
                ((Image)viewsButton.targetGraphic).color = QuietButton;
            }

            ((Image)helpButton.targetGraphic).color = QuietButton;
            PlaceTopButtons(HudKit.Margin, HudKit.Margin);
            // the graph's labels keep out from under the buttons, and so from the strip between them and the screen's edges
            // (the group fades out for the tour); the group itself fills the screen, so each button is a block
            if (!GraphScene.IsPersonal) LabelSystem.KeepClear(tourRect);
            LabelSystem.KeepClear(helpRect);
            if (viewsRect != null) LabelSystem.KeepClear(viewsRect);

            topButtonsFade = new UiFade(group.gameObject, 1, 4f, true);
            return HudKit.Margin + TopButtonHeight + HudKit.Gap;
        }

        /// <summary>Tour and help buttons, right-aligned this far from the right and top screen edges.</summary>
        void PlaceTopButtons(float right, float top)
        {
            tourRect.anchoredPosition = new Vector2(-right, -top);
            float offset = tourRect.gameObject.activeSelf ? tourRect.sizeDelta.x + HudKit.Gap * 0.6f : 0f;
            helpRect.anchoredPosition = new Vector2(-right - offset, -top);
            if (viewsRect != null) viewsRect.anchoredPosition = new Vector2(-right - offset - helpRect.sizeDelta.x - HudKit.Gap * 0.6f, -top);
            ButtonsReach = right + TopButtonsWidth;
        }

        /// <summary>How far in from the right edge the help and tour buttons reach (canvas units): what stands beside them begins there.</summary>
        public static float ButtonsReach { get; private set; }

        /// <summary>Width of the top buttons together.</summary>
        float TopButtonsWidth => (tourRect.gameObject.activeSelf ? tourRect.sizeDelta.x + HudKit.Gap * 0.6f : 0f) + helpRect.sizeDelta.x
            + (viewsRect != null ? viewsRect.sizeDelta.x + HudKit.Gap * 0.6f : 0f);

        /// <summary>The fill of the buttons beside the tour's, which comes first.</summary>
        static readonly Color QuietButton = new Color(0.05f, 0.058f, 0.085f, 0.42f);

        static Button TopButton(RectTransform parent, string name, string label, System.Action onClick)
        {
            Button b = HudKit.Button(parent, name, label, HudKit.SizeBody, onClick);
            ((RectTransform)b.transform).Place(Vector2.one, Vector2.one, Vector2.zero, new Vector2(0, TopButtonHeight));
            NameButton((RectTransform)b.transform, label);
            return b;
        }

        static string ButtonName(string name, string key, bool keyed) => !keyed ? name : name + "  <color=#" +
            UiFactory.Hex(Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.35f)) + ">(" + key + ")</color>";

        /// <summary>Gives a top button its label and the width it takes.</summary>
        static void NameButton(RectTransform button, string label)
        {
            TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
            text.text = label;
            button.sizeDelta = new Vector2(HudKit.Measure(text, label).x + 30, TopButtonHeight);
        }

        /// <summary>The universe's top buttons name their keys except on a portrait screen: a phone's, or a phone video's.</summary>
        void NameTopButtons()
        {
            if (!Universe) return;
            bool keyed = !ScreenLayout.IsPortrait;
            NameButton(tourRect, ButtonName(!FrontierShown ? "Guided tour" : keyed ? "Show me around" : "Show me", "T", keyed));
            NameButton(helpRect, ButtonName("Help", "H", keyed));
            NameButton(viewsRect, ButtonName("Views", "C", keyed));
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
                    views?.Show(false);
                    views?.Forget();
                }

                topButtonsFade.Show(!tour && !aside);
                StepAside();
            }

            // on an upright screen the card of a person or a group is a sheet at the foot: the key does not look out behind it
            bool sheet = GraphScene.IsEconomy && (Economy.UI.PersonInspector.SheetShown || Economy.UI.PlayerPanel.SheetShown);
            if (sheet != sheeted)
            {
                sheeted = sheet;
                StepAside();
            }

            bool graph = CauseGraph.CgState.Blend > 0.5f;
            if (graph != graphAway)
            {
                graphAway = graph;
                StepAside();
            }

            if (track != null) FollowFrontier(tour);
            HandleKeys(tour);
            HandleClicks(tour);
        }

        /// <summary>
        /// The title and the way to the other views show while neither the tour nor the frontier has the screen; the title
        /// goes as soon as the frontier is on the way (its own words open it).
        /// </summary>
        void StepAside()
        {
            bool show = !root.TourActive && !FrontierShown && !aside;
            titleFade.Show(show && !(track != null && root.CurrentPreset?.Id == GraphRoot.Frontier && Underway));
            presetFade.Show(show && !graphAway);
            legend.Show(!aside && !sheeted && (root.TourActive || !FrontierShown));
            legend.SetBottom(LegendBottom, false);
        }

        /// <summary>The picture moves by itself: the camera flies, or time unrolls or rolls back.</summary>
        bool Underway => root.Rig.Flying || GraphWarp.Animating;

        /// <summary>
        /// Steps the universe's interface aside at the frontier. Its lenses then have the keys 1 to 5; the other number keys
        /// still open their views.
        /// </summary>
        void FollowFrontier(bool tour)
        {
            bool shown = FrontierRoot.Here;
            if (shown != FrontierShown)
            {
                FrontierShown = shown;
                laidOutVersion = -1; // the tour's button changes its name
                if (!shown && root.CurrentPreset != null) SetTitle(root.CurrentPreset); // hidden, it kept the last view's
                StepAside();
            }

            // the way in: not where one already is, nor in the tour, where a label takes no clicks
            LabelSpec door = Humans.Bands.BandAnnotations.PresentDoor;
            if (door != null && door.Hidden != (shown || tour))
            {
                door.Hidden = shown || tour;
                root.Labels.MarkDirty();
            }

            if (Humans.Bands.BandAnnotations.PlaceDoor()) root.Labels.MarkDirty();

            if (tour) return; // the director holds the keys
            root.AllowPresetKeys = !shown;
            Keyboard kb = Keyboard.current;
            if (!shown || kb == null || !kb.anyKey.wasPressedThisFrame || HudKit.TypingInField()) return;
            foreach (ViewPreset p in ViewPresets.All)
            {
                // under "What next" 6 to 9 are words of its row (NextBar): they do not also lead away
                if (FrontierMode.Now == Mode.Next && p.Key != KeyCode.Alpha0) continue;
                if (LateKey(kb, p.Key)) root.Focus(p);
            }
        }

        static bool LateKey(Keyboard kb, KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Alpha6: return kb.digit6Key.wasPressedThisFrame;
                case KeyCode.Alpha7: return kb.digit7Key.wasPressedThisFrame;
                case KeyCode.Alpha8: return kb.digit8Key.wasPressedThisFrame;
                case KeyCode.Alpha9: return kb.digit9Key.wasPressedThisFrame;
                case KeyCode.Alpha0: return kb.digit0Key.wasPressedThisFrame;
                default: return false;
            }
        }

        /// <summary>Seconds of the way into the frontier: the camera's, and in them the path's back onto its own clock.</summary>
        const float FrontierSeconds = 3f, RollBackSeconds = 1.3f;

        /// <summary>
        /// The way from a view that unrolls time into the frontier, as one move: the lands stand only once time lies on its own
        /// path again, so the path rolls back first and they rise while the camera still turns down toward them. (At the pace
        /// of any other flight it would arrive over an empty sea.)
        /// </summary>
        void EaseIntoFrontier(ViewPreset preset)
        {
            if (track == null || preset.Id != GraphRoot.Frontier || root.TourActive || GraphWarp.Current.Unroll < 0.02f) return;
            GraphWarp.AnimateTo(preset.Warp(), RollBackSeconds);
            root.Rig.FlyTo(preset.Pose(), FrontierSeconds);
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

            if (track != null)
            {
                track.Tick(root, dt);
                FollowTier();
            }

            if (said != saidShown || leadsTo != leadsShown || headName != headShown)
            {
                headShown = headName;
                saidShown = said;
                leadsShown = leadsTo;
                LayoutTitle();
            }

            back?.Tick(dt);

            titleFade.Tick(dt);
            presetFade.Tick(dt);
            if (presetFade.Shown) presetBar?.Tick(dt);
            topButtonsFade.Tick(dt);
            legend.Tick(dt, root.Rig);
            help.Tick(dt);
            HelpOpen = help.Open;
            views?.Tick(dt);
            stats.Tick(dt, root);
            UpdateTooltip(size, dt);
        }

        /// <summary>
        /// The key's tier: the open view's, until the viewer steers; from then on that of the moment in the middle of the
        /// screen (all three while most of time is on it).
        /// </summary>
        void FollowTier()
        {
            if (keyWords != null)
            {
                legend.SetTier(-1);
                legend.SetReading(keyWords);
                return;
            }

            legend.SetReading(null);
            if (root.Rig.UserActive) wandered = true;
            // "The rules" is no moment on the line, and has words of its own there
            if (root.CurrentPreset != null && root.CurrentPreset.Id == Why.Laws.RootsFrame.View)
            {
                legend.SetTier(-1);
                return;
            }

            int tier = wandered || !track.ViewTier(out int own) ? track.Covered > 0.9f ? -1 : HudTimeTrack.TierAt(track.Centre) : own;
            legend.SetTier(tier);
        }

        void HandleKeys(bool tour)
        {
            bool sheet = help.Open || views != null && views.Open;
            if (sheet) sheetFrame = Time.frameCount;
            // Escape is the open sheet's, and nothing that lies under it hears the key (in the tour it is the director's)
            escape.Stand(sheet && !tour);
            if (escape.Pressed)
            {
                help.Show(false);
                views?.Show(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null || HudKit.TypingInField()) return;

            // during the tour Esc belongs to the director (it would close the sheet and exit the tour at once)
            if (!tour && views != null && views.Keys(kb)) return;
            // "/" is the search's in the universe; "?" opens the help there, and either elsewhere
            if (!tour && (kb.hKey.wasPressedThisFrame || (kb.slashKey.wasPressedThisFrame && (!Universe || kb.shiftKey.isPressed)))) help.Toggle();
            if (kb.f3Key.wasPressedThisFrame) stats.Toggle();
            if (kb.gKey.wasPressedThisFrame && !GraphScene.IsEconomy && !GraphScene.IsPersonal) probing = !probing;
            if (kb.escapeKey.wasPressedThisFrame || near && kb.backspaceKey.wasPressedThisFrame)
            {
                // one step back at a time: the sheet, the card a tap holds, the thing one has come near to
                if (help.Open) help.Show(false);
                else if (tour || MomentCard.LetGo() || SpacePointer.LetGo()) return;
                else if (near) GoBack();
                else
                {
                    ClearFocus();
                    Frontier.FrontierBody.Whole();
                }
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
                pressValid = !shift && !tour && !help.Open && !(views != null && views.Open) && !HudKit.PointerOverUi();
                pressPosition = position;
            }

            if (!PointerInput.ReleasedThisFrame || !pressValid) return;
            pressValid = false;
            float slop = ClickSlopPx * LabelSystem.UiScale;
            if ((position - pressPosition).sqrMagnitude > slop * slop) return;

            LabelSpec hovered = root.Labels.Hovered;
            // a label with an action of its own (the overview's doors) runs it in the label system; the HUD does not also focus it
            if (hovered != null && hovered.OnClick != null) return;
            // on the tree a name without one is only a word: nothing flies off with whoever touches it
            if (FrontierShown && FrontierMode.Now == Mode.Why) return;
            if (hovered != null) FocusLabel(hovered);
            else ClearFocus();
        }

        /// <summary>Highlight what a label stands for and fly closer to its anchor.</summary>
        void FocusLabel(LabelSpec label)
        {
            // what stands before the eye like a body is picked: a name there that stands for nothing to pick leads nowhere
            if (Frontier.FrontierBody.Stands) return;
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
            SpacePointer.LetGo();
            Near(hasAnchor && !string.IsNullOrEmpty(anchor.Blurb) ? anchor.Blurb : null);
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
            if (preset != null && preset.Id != GraphRoot.Frontier) views?.Forget();
            // what was picked in one view is let go in the next, and on the way back to the whole of the same one
            ClearFocus();
            near = false;
            Say(this, null);
            if (!loaded || preset == null) return;
            EaseIntoFrontier(preset);
            presetBar?.SetActive(preset);
            track?.SetActive(preset);
            wandered = false;
            legend.SetView(preset);
            bool away = GraphScene.IsPersonal && Personal.PersonalPresets.PictureOf(preset) != Personal.LifePicture.Before;
            if (away != aside)
            {
                aside = away;
                help.Show(false);
                topButtonsFade.Show(!away && !root.TourActive);
                StepAside();
            }

            if (aside) return;

            if (track != null && preset.Id == GraphRoot.Frontier && !root.TourActive)
            {
                StepAside(); // the last view's title goes as it is
                return;
            }

            // a new view fades its title in; re-scaling the same lens only updates the subtitle
            bool newTitle = Words(preset).name != titleName;
            SetTitle(preset);
            if (root.TourActive || FrontierShown) return;
            if (newTitle) titleFade.Replay();
            titleFade.Show(true); // back from a flight to the frontier that never landed
        }

        void SetTitle(ViewPreset preset)
        {
            (titleName, titleSentence) = Words(preset);
            titleWhen = Universe ? HudTimeTrack.When(preset) : null;
            presetTitle.text = titleName;
            presetSubtitle.text = titleSentence;
            LayoutTitle();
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
            presetTitle.text = titleName = title;
            presetSubtitle.text = subtitle;
            LayoutTitle();
        }

        void Relayout(Vector2 size)
        {
            bool portrait = ScreenLayout.IsPortrait;
            SizeTitle();
            NameTopButtons();
            if (portrait) RelayoutPortrait(size);
            else RelayoutLandscape(size);
            help.Layout(size, portrait);
            views?.Layout(size, portrait);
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
            float titleRoom = Universe ? SentenceWidth : TitleWidth;
            PlaceTitle(HudKit.Margin, HudKit.Margin, titleRoom, titleRoom);
            PlaceTopButtons(HudKit.Margin, HudKit.Margin);
            stats.Place(HudKit.Margin, HudKit.Margin + TopButtonHeight + HudKit.Gap);
            legend.SetLeft(HudKit.Margin);
            legend.SetMaxWidth(HudLegend.MaxWidth, 0);
            legend.SetReadoutsBeside(track != null);
            legendBottomAlone = HudKit.Margin + Lift;
            legendBottomWithBar = HudKit.Margin + Lift;
            if (track != null)
            {
                legendBottomWithBar = track.Layout(size, false, 0);
                return;
            }

            presetBar.SingleRow();

            float barWidth = presetBar.Width;
            float clearOfLegend = HudKit.Margin + HudLegend.MaxWidth + HudKit.Gap * 2;
            float left = Mathf.Max((size.x - barWidth) * 0.5f, clearOfLegend);
            if (left + barWidth <= size.x - HudKit.Margin)
            {
                presetBar.Place(left, HudKit.Margin + Lift, 1);
                return;
            }

            presetBar.Flow(size.x - HudKit.Margin - clearOfLegend);
            if (presetBar.Rows <= 2)
            {
                presetBar.Place(clearOfLegend, HudKit.Margin + Lift, 1);
                return;
            }

            float barHeight = presetBar.Flow(size.x - 2 * HudKit.Margin);
            presetBar.Place(HudKit.Margin, HudKit.Margin + Lift, 1);
            legendBottomWithBar = HudKit.Margin + Lift + barHeight + HudKit.Gap;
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
            // the universe's sentence starts lower than the buttons end: it has the whole width
            float beside = Mathf.Max(160f, size.x - 2 * m - TopButtonsWidth - HudKit.Gap * 2);
            PlaceTitle(m, top, beside, Universe ? size.x - 2 * m : beside);
            PlaceTopButtons(m, top);
            stats.Place(m, top + TopButtonHeight + HudKit.Gap);
            legend.SetLeft(m);
            // the bottom band above the bar is short on a phone: the key keeps its swatches and the start of its reading
            legend.SetMaxWidth(size.x - 2 * m, Tall ? 5 : 2);
            legend.SetReadoutsBeside(false);

            float bottom = m + safeBottom + Lift;
            legendBottomAlone = bottom;
            if (track != null)
            {
                legendBottomWithBar = track.Layout(size, true, safeBottom);
                return;
            }

            float barHeight = presetBar.Flow(size.x - 2 * m);
            presetBar.Place(m, bottom, 1);
            legendBottomWithBar = bottom + barHeight + HudKit.Gap;
        }

        /// <summary>
        /// The title block's top-left corner (canvas units from the top-left) and the widths of its title and subtitle. Beside
        /// the portrait buttons a long title (a followed figure's name) ends in an ellipsis instead of running under them.
        /// </summary>
        void PlaceTitle(float left, float top, float width, float below)
        {
            titleWidth = width;
            sentenceWidth = below;
            titleBlock.anchoredPosition = new Vector2(left, -top);
            LayoutTitle();
        }

        /// <summary>The legend only makes room for the preset bar while the bar is shown (not during the tour).</summary>
        float LegendBottom => root.TourActive || graphAway ? legendBottomAlone : legendBottomWithBar;

        /// <summary>
        /// The bottom of the view title's block, canvas units down from the top of the screen, at the tallest it grows to on this
        /// screen (two subtitle lines, three in portrait), whether or not it shows: the tour steps it aside, and the tour's
        /// picture cards (<see cref="TourPictures"/>) stand below its place, so it never comes back under them and they do not
        /// move with each view's subtitle.
        /// </summary>
        public float TitleBottom => titleBlock == null
            ? HudKit.Margin + TitleHeight
            : -titleBlock.anchoredPosition.y + Mathf.Max(titleBlock.sizeDelta.y,
                TitlePad + subtitleRow + titleExtra + (ScreenLayout.IsPortrait ? subtitleThreeLines : subtitleTwoLines) + HeadRow + TitlePad);

        /// <summary>
        /// Preset buttons explain their view; labels with an anchor explain what they mark, except while the tour runs: as
        /// with clicks, the director owns the screen then, and a label drifting under a resting pointer put its tooltip over
        /// the tour's card (the overlay sits above it). Nor, in the universe, on the way to a view: after a click on the way
        /// into the present one note after another opened along the flight.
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

            Rect thing = default;
            ViewPreset preset = presetBar != null && presetFade.Shown ? presetBar.HoveredPreset : null;
            if (preset != null)
            {
                tooltip.Show(preset, preset.Title, null, preset.Subtitle);
            }
            else if (presetBar != null && presetFade.Shown && presetBar.SceneHovered)
            {
                string target = presetBar.HoveredSceneTarget;
                if (target == GraphScene.Personal)
                    tooltip.Show(presetBar, "Your life", null,
                        "The next five years as ways one can compare, the narrow places on them, and how you came here. All of it stays on this computer.");
                else if (target == GraphScene.Why)
                    tooltip.Show(presetBar, "Back to the universe", "TAB",
                        "From the Big Bang to this moment: matter, life and people. The economy is the newest link of that chain.");
                else
                    tooltip.Show(presetBar, "On to the economy", null,
                        "The newest link of the chain: one country's economy, the United States, where every dollar is someone's choice.");
            }
            else if (!help.Open && !root.TourActive && !MomentCard.IsOpen && !(Universe && Underway) && TryHoveredAnchor(out LabelSpec label, out Anchor anchor))
            {
                tooltip.ShowAnchor(label, anchor, label.Text);
                if (!PointerInput.IsXr) thing = root.Labels.Where(label);
            }
            else if (probing && !help.Open && TryProbe(screen, out string heading, out string metaText, out string body))
            {
                tooltip.Update(probeKey, heading, metaText, body);
            }
            else
            {
                tooltip.Hide();
            }

            float unit = Mathf.Max(overlay.scaleFactor, 1e-4f);
            tooltip.Tick(pointer, canvasSize, dt, new Rect(thing.position / unit, thing.size / unit));
        }

        /// <summary>
        /// The scale probe (G): the point of the matter plane under the cursor, read off the physical map the
        /// scale is read from (<see cref="MatterScale"/>): metres from our lineage, metres and years per world unit; and,
        /// where a blade of space is under the cursor (<see cref="ExpansionGridLayer.Read"/>), the area one pixel
        /// covers on it, the length of one of its facets and which blade it is.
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
            rho = Mathf.Max(rho, 0);
            if (!scale.Holds(u, rho)) return false;

            double log10Radius = scale.Log10Radius(u, rho);
            double log10Scale = scale.Log10MetresPerUnit(u, rho);
            double log10Years = Math.Log10(Math.Max(MatterScale.YearsPerUnit(u), 1e-300));

            heading = Power(log10Radius) + " m from our own place";
            string when = DeepTime.FormatYearsAgo(DeepTime.YearsAgo(u), root.Context.NowYear).ToUpperInvariant();
            metaText = when + "    " + "INSIDE: " + scale.Inside(scale.SizeAt(u, rho)).ToUpperInvariant();

            body = "1 unit of the graph outward = " + Power(log10Scale) + " m\n" +
                   "1 unit along the clock = " + Power(log10Years) + " years";

            // the blade under the cursor as it is drawn: the area a
            // pixel covers of it and how long its facets are there, as the legend says it. By the readout's rule: never in a
            // headset or while the graph grows from the Big Bang (Readable), and only where the blade under the cursor shows
            // (Shows: the view, the lens and the blades' own fades there)
            ExpansionGridLayer blades = ExpansionGridLayer.Current;
            if (blades != null && blades.Readable && blades.Read(root.Rig.Cam, screen, out SpaceLod.Reading here) && blades.Shows(here))
            {
                body += "\n" + SpaceLod.Describe(here, false, true) +
                        "\non the blade of 10^" + here.Log10Size.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m";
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
