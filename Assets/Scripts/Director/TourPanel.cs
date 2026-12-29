using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Laws;

namespace Why.Director
{
    /// <summary>What the narration panel shows.</summary>
    public sealed class PanelContent
    {
        /// <summary>Centered card typography (tour title and end cards) instead of a side popup.</summary>
        public bool Card;

        /// <summary>Small upper-case line above the title (step counter and section).</summary>
        public string Kicker;

        public string Title;

        /// <summary>
        /// The view's key under the title (rich text: colored swatches), shown at once while the body is still being typed:
        /// it is what the viewer needs to read the picture.
        /// </summary>
        public string Key;

        /// <summary>One dim sentence under the key on how to read the view (what height, width or position mean).</summary>
        public string Reading;

        public string Body;

        /// <summary>The law at work at this stop, under the body as a line that leads to its card (<see cref="OpenLaw"/>); null: none.</summary>
        public Law AtWork;

        public Action<Law> OpenLaw;

        /// <summary>Small dim lines under the body: the keyboard controls on a card, where a stop's evidence comes from on a step.</summary>
        public string Footnote;

        /// <summary>Reveal the body with a typewriter.</summary>
        public bool Typewriter;

        /// <summary>Back / play-pause / next buttons and a close button (steps).</summary>
        public bool Transport;

        /// <summary>Card buttons (right = primary, left = secondary); null labels hide them.</summary>
        public string PrimaryLabel, SecondaryLabel;

        public Action Primary, Secondary;
    }

    /// <summary>
    /// The narration popup: a rounded panel with a step counter, a bold title, the narration revealed by a
    /// typewriter, transport buttons and a thin autoplay progress bar. Content changes fade and slide the
    /// panel out and back in (CanvasGroup, smoothstep, unscaled time); the slot is chosen when the new
    /// content is laid out, so the panel lands on the side of the screen away from its target.
    ///
    /// On a portrait screen the panel is a full-width sheet (the canvas width minus
    /// <see cref="PanelPlacement.PortraitSideMargin"/> on each side) with a little less padding; its type is
    /// the landscape type, which the zoomed portrait canvas already draws at phone size (the 17-unit narration
    /// is 37 px on a 1080x1920 frame).
    /// </summary>
    public sealed class TourPanel
    {
        public const float StepWidth = 520f;
        public const float CardWidth = 640f;
        public const float CharactersPerSecond = 60f;

        const float StepPadding = 26f;
        const float CardPadding = 36f;
        const float KickerSize = 12.5f;
        const float StepTitleSize = 22f;
        const float CardTitleSize = 30f;
        const float BodySize = 17f;
        const float KeySize = 14f;
        const float FootnoteSize = 13f;
        const float FooterHeight = 32f;

        /// <summary>The line of the law at work: its words, its formula at this share of its picture (its letters are then a little larger than the
        /// words) and at most so high, but never in letters under this size; how long after the card is in it comes, and how softly.</summary>
        const float AtWorkSize = 13f, LawNameSize = 15.5f, LawScale = 0.265625f, LawHigh = 46f, LawLetter = 14f, LawAfter = 1.5f, LawFades = 0.7f;

        /// <summary>How fast the card steps aside for a law's card, and comes back.</summary>
        const float AsideSeconds = 0.25f;

        /// <summary>Card buttons: at least this wide, and wider when their label needs it (padding on each side).</summary>
        const float CardButtonWidth = 150f, CardButtonPadding = 20f;

        /// <summary>
        /// The panel's fill, nearly opaque as the replay readout's: world labels the label system cannot keep out from under
        /// it (the mobility view's bar captions and records in its tour stop) ghosted through the text at the factory's 0.86.
        /// </summary>
        const float FillAlpha = 0.94f;

        // portrait: the same panel as a sheet (canvas units of the zoomed portrait canvas), a little tighter
        const float PortraitMaxWidth = 760f;
        const float PortraitStepPadding = 20f;
        const float PortraitCardPadding = 28f;
        const float InSeconds = 0.42f;
        const float OutSeconds = 0.2f;
        const float SlideDistance = 28f;
        const float TypeDelay = 0.12f;

        /// <summary>
        /// How quickly a shown panel follows its slot when the slot moves (per second, exponential): a bottom panel stands
        /// on the HUD's legend block, which changes height as the lifeline readout comes and goes.
        /// </summary>
        const float OffsetRate = 9f;

        /// <summary>Height handed to TMP when measuring wrapped text.</summary>
        const float Unbounded = 32767f;

        static readonly Vector3[] Corners = new Vector3[4];

        enum Phase
        {
            Hidden,
            In,
            Shown,
            Out
        }

        readonly RectTransform root;
        readonly CanvasGroup group;
        readonly TextMeshProUGUI kicker, title, key, body, footnote, status;
        readonly Button back, play, next, close, primary, secondary;
        readonly TextMeshProUGUI playLabel, primaryLabel, secondaryLabel;
        readonly RectTransform progressTrack, progressFill;
        readonly Image progressImage;

        readonly RectTransform lawLine;
        readonly CanvasGroup lawGroup;
        readonly Graphic lawGround;
        readonly TextMeshProUGUI lawAt, lawName;
        readonly RawImage lawFormula;
        float lawClock, aside;
        bool asideWanted;

        Phase phase = Phase.Hidden;
        float visibility, typeClock;
        int totalCharacters;
        PanelContent content, pendingContent;
        Func<Vector2, PanelSlot> pendingPlacement;
        PanelSlot slot = PanelSlot.Center;
        Vector2 offset;

        /// <summary>Builds the panel (hidden) under a canvas. Callbacks are the transport buttons.</summary>
        public TourPanel(Transform parent, Action onBack, Action onPlayPause, Action onNext, Action onClose)
        {
            root = UiFactory.Rect(parent, "NarrationPanel");
            group = root.gameObject.AddComponent<CanvasGroup>();

            // a soft drop shadow extending past the panel (a little further below it)
            RectTransform shadowRect = UiFactory.Rect(root, "Shadow").Fill(-30, -38, -30, -24);
            Image shadowImage = shadowRect.gameObject.AddComponent<Image>();
            shadowImage.sprite = ShadowSprite;
            shadowImage.type = Image.Type.Sliced;
            shadowImage.color = new Color(0, 0, 0, 0.55f);
            shadowImage.raycastTarget = false;

            UiFactory.Panel(root, "Border", UiFactory.PanelBorder, false).rectTransform.Fill();
            Color fillColor = UiFactory.PanelColor;
            fillColor.a = FillAlpha;
            Image fill = UiFactory.Panel(root, "Fill", fillColor);
            fill.rectTransform.Fill(1, 1, 1, 1);
            fill.gameObject.AddComponent<PanelClick>().Clicked = CompleteTyping;

            Color bodyColor = Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, 0.8f);
            kicker = Label("Kicker", KickerSize, GraphStyle.TextDim, FontStyles.UpperCase);
            kicker.characterSpacing = 6;
            kicker.textWrappingMode = TextWrappingModes.NoWrap;
            kicker.overflowMode = TextOverflowModes.Ellipsis;
            title = Label("Title", StepTitleSize, GraphStyle.Text, FontStyles.Bold);
            key = Label("Key", KeySize, bodyColor, FontStyles.Normal);
            key.lineSpacing = 6;
            body = Label("Body", BodySize, bodyColor, FontStyles.Normal);
            body.lineSpacing = 8;
            footnote = Label("Footnote", FootnoteSize, GraphStyle.TextDim, FontStyles.Normal);
            status = Label("Status", KickerSize, GraphStyle.TextDim, FontStyles.Normal);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Ellipsis;

            Button law = LawUi.Bare(root, "AtWork", () => content?.OpenLaw?.Invoke(content.AtWork));
            law.navigation = new Navigation { mode = Navigation.Mode.None };
            // no box: in linear light the least white over dark is seen as one
            law.transition = Selectable.Transition.None;
            lawGround = law.targetGraphic;
            lawGround.color = Color.clear;
            lawLine = (RectTransform)law.transform;
            lawGroup = law.gameObject.AddComponent<CanvasGroup>();
            lawAt = UiFactory.Text(lawLine, "Words", "At work", AtWorkSize, GraphStyle.TextDim, TextAlignmentOptions.TopLeft);
            lawName = UiFactory.Text(lawLine, "Name", "", LawNameSize, Color.white, TextAlignmentOptions.TopLeft);
            // under the pointer the grey words turn white with the name, and the name is underlined
            LawUi.Hover(law.gameObject, on =>
            {
                lawAt.color = on ? Color.white : GraphStyle.TextDim;
                lawName.fontStyle = on ? FontStyles.Underline : FontStyles.Normal;
            });
            lawFormula = LawUi.Formula(lawLine, "Formula");

            back = FooterButton("Back", "\u2039 Back", 15, onBack, out _);
            play = FooterButton("PlayPause", "Pause", 15, onPlayPause, out playLabel);
            next = FooterButton("Next", "Next \u203A", 15, onNext, out _);
            close = FooterButton("Close", "\u00D7", 20, onClose, out _);
            secondary = FooterButton("Secondary", "", 15, () => content?.Secondary?.Invoke(), out secondaryLabel);
            primary = FooterButton("Primary", "", 15, () => content?.Primary?.Invoke(), out primaryLabel);
            // the main choice of a card is a full pale button with dark words, as "Place me" is: in grey it looked switched off
            primary.GetComponent<Image>().color = Color.white;
            primaryLabel.color = GraphStyle.Background;
            primaryLabel.fontStyle = FontStyles.Bold;

            progressTrack = UiFactory.Rect(root, "Progress");
            Image track = progressTrack.gameObject.AddComponent<Image>();
            track.color = new Color(1f, 1f, 1f, 0.07f);
            track.raycastTarget = false;
            progressFill = UiFactory.Rect(progressTrack, "Fill");
            progressFill.anchorMin = Vector2.zero;
            progressFill.anchorMax = new Vector2(0, 1);
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
            progressImage = progressFill.gameObject.AddComponent<Image>();
            progressImage.raycastTarget = false;

            // the graph's labels keep out from under the card while it shows (one straddling its edge read half hidden)
            // (a little wider than the card, so that no name stands against its edge)
            LabelSystem.KeepClear(UiFactory.Rect(root, "About").Fill(-6, -13, -6, -13));
            root.gameObject.SetActive(false);
        }

        /// <summary>0..1 eased visibility (the arrow fades with the panel).</summary>
        public float Visibility => Smooth(visibility) * (1 - aside);

        public bool IsHidden => phase == Phase.Hidden;

        /// <summary>Fully shown and not transitioning.</summary>
        public bool IsSettled => phase == Phase.Shown;

        /// <summary>True while showing (or entering) and the content is still being typed.</summary>
        public bool IsTyping =>
            (phase == Phase.In || phase == Phase.Shown) && content != null && content.Typewriter &&
            VisibleCharacters < totalCharacters;

        int VisibleCharacters => Mathf.Max(0, Mathf.FloorToInt(typeClock * CharactersPerSecond));

        /// <summary>
        /// Shows new content. If something is shown it slides out first. placement receives the laid out
        /// panel size and returns the slot to show it in.
        /// </summary>
        public void Present(PanelContent newContent, Func<Vector2, PanelSlot> placement)
        {
            pendingContent = newContent;
            pendingPlacement = placement;
            if (phase == Phase.Hidden) ApplyPending();
            else phase = Phase.Out;
        }

        /// <summary>
        /// Moves the content to another slot (out and back in), keeping the typewriter. While one content slides
        /// out for the next (after Next / Back), the next one is what moves; a panel that is hiding stays hidden.
        /// </summary>
        public void Relocate(Func<Vector2, PanelSlot> placement)
        {
            PanelContent moving = pendingContent ?? content;
            if (moving == null || phase == Phase.Hidden || (phase == Phase.Out && pendingContent == null)) return;
            Present(moving, placement);
        }

        /// <summary>Slides the panel out and deactivates it; one that has stepped aside is gone at once.</summary>
        public void Hide()
        {
            pendingContent = null;
            pendingPlacement = null;
            if (phase == Phase.Hidden) return;
            phase = Phase.Out;
            if (aside >= 1) visibility = 0;
        }

        /// <summary>The panel steps out of sight while another card is read, and comes back as it was.</summary>
        public void SetAside(bool away) => asideWanted = away;

        /// <summary>Reveals the whole text at once.</summary>
        public void CompleteTyping() => typeClock = Mathf.Max(typeClock, (totalCharacters + 1) / CharactersPerSecond);

        /// <summary>Autoplay progress (0..1); a negative value hides the bar. Dimmer while paused.</summary>
        public void SetProgress(float value, bool running)
        {
            bool shown = value >= 0;
            if (progressTrack.gameObject.activeSelf != shown) progressTrack.gameObject.SetActive(shown);
            if (!shown) return;
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
            progressImage.color = new Color(1f, 1f, 1f, running ? 0.55f : 0.22f);
        }

        /// <summary>Play/pause button label and the status line in the footer.</summary>
        public void SetTransport(bool playing, string statusText)
        {
            playLabel.text = playing ? "Pause" : "Play";
            status.text = statusText;
        }

        /// <summary>The panel's current rectangle in canvas units (origin bottom-left).</summary>
        public Rect CanvasRect(float scaleFactor)
        {
            // overlay canvas: world corners are screen pixels
            root.GetWorldCorners(Corners);
            float k = 1f / Mathf.Max(scaleFactor, 1e-4f);
            return Rect.MinMaxRect(Corners[0].x * k, Corners[0].y * k, Corners[2].x * k, Corners[2].y * k);
        }

        /// <summary>
        /// The rectangle the panel stands in once it has slid into its slot (canvas units, origin bottom-left), for panels that
        /// keep clear of it (the tour's picture cards); false while hidden, and while one content slides out for the next (the
        /// next one's slot is chosen only once it is laid out).
        /// </summary>
        public bool TryGetSettledRect(Vector2 canvas, out Rect rect)
        {
            rect = default;
            if (phase == Phase.Hidden || content == null || (phase == Phase.Out && pendingContent != null)) return false;
            rect = PanelPlacement.SlotRect(slot, root.sizeDelta, canvas);
            return true;
        }

        /// <summary>Advances transitions and the typewriter (unscaled time).</summary>
        public void Tick(float dt)
        {
            switch (phase)
            {
                case Phase.In:
                    visibility = Mathf.Min(1, visibility + dt / InSeconds);
                    if (visibility >= 1) phase = Phase.Shown;
                    break;
                case Phase.Out:
                    visibility = Mathf.Max(0, visibility - dt / OutSeconds);
                    if (visibility <= 0)
                    {
                        if (pendingContent != null) ApplyPending();
                        else
                        {
                            phase = Phase.Hidden;
                            content = null;
                            root.gameObject.SetActive(false);
                        }
                    }

                    break;
            }

            if (phase == Phase.Hidden)
            {
                aside = asideWanted ? 1 : 0;
                return;
            }

            aside = Mathf.MoveTowards(aside, asideWanted ? 1 : 0, dt / AsideSeconds);
            if (phase == Phase.Shown) lawClock += dt;
            float line = Smooth(Mathf.Clamp01((lawClock - LawAfter) / LawFades));
            lawGroup.alpha = line;
            lawGroup.interactable = lawGroup.blocksRaycasts = line > 0.5f;

            if (content != null && content.Typewriter && (phase == Phase.In || phase == Phase.Shown))
            {
                typeClock += dt;
                int visible = Mathf.Min(VisibleCharacters, totalCharacters);
                if (body.maxVisibleCharacters != visible) body.maxVisibleCharacters = visible;
            }

            float e = Smooth(visibility);
            group.alpha = e * (1 - aside);
            group.interactable = group.blocksRaycasts = phase != Phase.Out && !asideWanted;
            // a panel on its way out stays where it is: its slot may move for the next stop (the picture cards take the left
            // edge, PanelPlacement.LeftInset), and it would sweep across the screen as it fades
            if (phase != Phase.Out) offset = Vector2.Lerp(offset, PanelPlacement.SlotOffset(slot), 1f - Mathf.Exp(-OffsetRate * dt));
            root.anchoredPosition = offset + PanelPlacement.SlideDirection(slot) * (SlideDistance * (1 - e));
            float scale = 0.985f + 0.015f * e;
            root.localScale = new Vector3(scale, scale, 1);
        }

        void ApplyPending()
        {
            PanelContent c = pendingContent;
            Func<Vector2, PanelSlot> placement = pendingPlacement;
            pendingContent = null;
            pendingPlacement = null;
            if (c == null) return;

            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            bool changed = !ReferenceEquals(c, content);
            content = c;
            Vector2 size = Layout(c);
            if (changed)
            {
                typeClock = c.Typewriter ? -TypeDelay : 0;
                lawClock = 0;
                totalCharacters = CountCharacters();
                body.maxVisibleCharacters = c.Typewriter ? 0 : 99999;
            }

            slot = placement != null ? placement(size) : PanelSlot.Center;
            offset = PanelPlacement.SlotOffset(slot);
            Vector2 anchor = PanelPlacement.SlotAnchor(slot);
            root.anchorMin = root.anchorMax = anchor;
            root.pivot = anchor;
            root.sizeDelta = size;
            visibility = 0;
            phase = Phase.In;
            Tick(0);
        }

        /// <summary>
        /// Width of the panel for this content: fixed in landscape, a full-width sheet in portrait (measured on the
        /// canvas size the screen gives, so this does not wait for the canvas to be re-scaled after an orientation
        /// change).
        /// </summary>
        static float PanelWidth(PanelContent c, bool portrait)
        {
            if (!portrait) return c.Card ? CardWidth : StepWidth;
            return Mathf.Min(PanelPlacement.PortraitSheetWidth(UiFactory.CanvasSize.x), PortraitMaxWidth);
        }

        /// <summary>
        /// Positions every element for the content (top-down) and returns the panel size. A portrait step sheet that would
        /// reach higher than the placement assumes (<see cref="PanelPlacement.PortraitSheetMaxHeight"/>) leaves out the
        /// reading under its key. The swatches, the narration and the evidence footnote stay: the footnote is where the
        /// card keeps apart what was measured, what an AI model (Jev) judged and what the drawing assumes. The longest
        /// narrations still reach higher.
        /// </summary>
        Vector2 Layout(PanelContent c)
        {
            Vector2 size = Layout(c, true);
            if (!ScreenLayout.IsPortrait || c.Card || string.IsNullOrWhiteSpace(c.Reading)) return size;
            return size.y > PanelPlacement.PortraitSheetMaxHeight(UiFactory.CanvasSize.y) ? Layout(c, false) : size;
        }

        /// <summary>The key's swatches and, under them, the reading in the dim text color (when it is shown).</summary>
        static string KeyText(PanelContent c, bool withReading)
        {
            if (!withReading || string.IsNullOrWhiteSpace(c.Reading)) return c.Key;
            string reading = "<color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">" + c.Reading + "</color>";
            return string.IsNullOrEmpty(c.Key) ? reading : c.Key + "\n" + reading;
        }

        Vector2 Layout(PanelContent c, bool withReading)
        {
            bool portrait = ScreenLayout.IsPortrait;
            float width = PanelWidth(c, portrait);
            float pad = c.Card
                ? portrait ? PortraitCardPadding : CardPadding
                : portrait ? PortraitStepPadding : StepPadding;
            float inner = width - 2 * pad;
            TextAlignmentOptions align = c.Card ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft;
            float y = pad;

            bool hasKicker = !string.IsNullOrEmpty(c.Kicker);
            kicker.gameObject.SetActive(hasKicker);
            if (hasKicker)
            {
                kicker.text = c.Kicker;
                kicker.alignment = align;
                float kickerWidth = c.Transport ? inner - 36 : inner;
                Put(kicker.rectTransform, pad, y, kickerWidth, 16);
                y += 16 + (c.Card ? 14 : 10);
            }

            title.text = c.Title ?? "";
            title.fontSize = c.Card ? CardTitleSize : StepTitleSize;
            title.alignment = align;
            float titleHeight = title.GetPreferredValues(title.text, inner, Unbounded).y;
            Put(title.rectTransform, pad, y, inner, titleHeight);
            y += titleHeight + 12;

            string keyText = KeyText(c, withReading);
            bool hasKey = !string.IsNullOrEmpty(keyText);
            key.gameObject.SetActive(hasKey);
            if (hasKey)
            {
                key.text = keyText;
                key.alignment = align;
                float keyHeight = key.GetPreferredValues(key.text, inner, Unbounded).y;
                Put(key.rectTransform, pad, y, inner, keyHeight);
                y += keyHeight + 12;
            }

            bool hasBody = !string.IsNullOrEmpty(c.Body);
            body.gameObject.SetActive(hasBody);
            if (hasBody)
            {
                body.text = c.Body;
                body.alignment = align;
                float bodyHeight = body.GetPreferredValues(body.text, inner, Unbounded).y;
                Put(body.rectTransform, pad, y, inner, bodyHeight);
                y += bodyHeight + 12;
            }

            lawLine.gameObject.SetActive(c.AtWork != null);
            if (c.AtWork != null) y += LayoutLaw(c.AtWork, c.OpenLaw != null, pad, y, inner) + 12;

            bool hasFootnote = !string.IsNullOrEmpty(c.Footnote);
            footnote.gameObject.SetActive(hasFootnote);
            if (hasFootnote)
            {
                footnote.text = c.Footnote;
                footnote.alignment = align;
                float footHeight = footnote.GetPreferredValues(footnote.text, inner, Unbounded).y;
                Put(footnote.rectTransform, pad, y + 2, inner, footHeight);
                y += footHeight + 12;
            }

            y += c.Card ? 10 : 6;
            LayoutFooter(c, width, pad, y);
            y += FooterHeight + pad - 4;

            progressTrack.anchorMin = progressTrack.anchorMax = Vector2.zero;
            progressTrack.pivot = Vector2.zero;
            progressTrack.anchoredPosition = new Vector2(pad, 12);
            progressTrack.sizeDelta = new Vector2(inner, 2);
            return new Vector2(width, Mathf.Ceil(y));
        }

        /// <summary>
        /// "At work", the law's plain name, and under them its formula, small: one button. A formula wider than the panel shrinks to fit;
        /// one whose letters would be too small then is left to the card. Where no card can be opened (in a headset) it is only told.
        /// Returns the height.
        /// </summary>
        float LayoutLaw(Law law, bool opens, float x, float y, float wide)
        {
            float said = Mathf.Ceil(lawAt.GetPreferredValues(lawAt.text).x) + 8;
            lawName.text = LawUi.Rich(law.name) + (opens ? "\u00A0\u203A" : "");
            lawGround.raycastTarget = opens;
            float high = Mathf.Ceil(lawName.GetPreferredValues(lawName.text, wide - said, Unbounded).y);
            // (the small grey words stand on the name's line of writing)
            Put(lawAt.rectTransform, 0, (LawNameSize - AtWorkSize) * 0.9f, said, AtWorkSize * 1.4f);
            Put(lawName.rectTransform, said, 0, wide - said, high);

            LawFormula f = law.formula;
            const float least = LawLetter / LawFormula.Letter;
            float scale = f == null ? 0 : Mathf.Min(LawScale, wide / Mathf.Max(f.w, 1), Mathf.Max(LawHigh / Mathf.Max(f.h, 1), least));
            bool drawn = f != null && scale >= least - 1e-4f;
            lawFormula.gameObject.SetActive(drawn);
            if (drawn)
            {
                LawUi.Write(lawFormula, law);
                Put(lawFormula.rectTransform, 0, high + 4, f.w * scale, f.h * scale);
                high += 4 + Mathf.Ceil(f.h * scale);
            }

            Put(lawLine, x, y, wide, high);
            return high;
        }

        void LayoutFooter(PanelContent c, float width, float pad, float y)
        {
            back.gameObject.SetActive(c.Transport);
            play.gameObject.SetActive(c.Transport);
            next.gameObject.SetActive(c.Transport);
            close.gameObject.SetActive(c.Transport);
            status.gameObject.SetActive(c.Transport);
            bool hasPrimary = !c.Transport && !string.IsNullOrEmpty(c.PrimaryLabel);
            bool hasSecondary = !c.Transport && !string.IsNullOrEmpty(c.SecondaryLabel);
            primary.gameObject.SetActive(hasPrimary);
            secondary.gameObject.SetActive(hasSecondary);

            if (c.Transport)
            {
                const float nextWidth = 92, smallWidth = 80, gap = 8;
                float x = width - pad - nextWidth;
                Put(next.transform as RectTransform, x, y, nextWidth, FooterHeight);
                x -= gap + smallWidth;
                Put(play.transform as RectTransform, x, y, smallWidth, FooterHeight);
                x -= gap + smallWidth;
                Put(back.transform as RectTransform, x, y, smallWidth, FooterHeight);
                Put(status.rectTransform, pad, y, x - pad - 10, FooterHeight);
                status.alignment = TextAlignmentOptions.MidlineLeft;
                Put(close.transform as RectTransform, width - pad - 22, pad - 12, 30, 30);
                return;
            }

            const float cardGap = 12;
            primaryLabel.text = c.PrimaryLabel ?? "";
            secondaryLabel.text = c.SecondaryLabel ?? "";
            float primaryWidth = hasPrimary ? ButtonWidth(primaryLabel) : 0, secondaryWidth = hasSecondary ? ButtonWidth(secondaryLabel) : 0;
            float total = primaryWidth + secondaryWidth + (hasPrimary && hasSecondary ? cardGap : 0);
            float left = (width - total) * 0.5f;
            if (hasSecondary)
            {
                Put(secondary.transform as RectTransform, left, y, secondaryWidth, FooterHeight);
                left += secondaryWidth + cardGap;
            }

            if (hasPrimary) Put(primary.transform as RectTransform, left, y, primaryWidth, FooterHeight);
        }

        /// <summary>A card button as wide as its label needs ("Continue: the economy" overflowed a fixed width).</summary>
        static float ButtonWidth(TextMeshProUGUI label) =>
            Mathf.Ceil(Mathf.Max(CardButtonWidth, label.GetPreferredValues(label.text).x + 2 * CardButtonPadding));

        int CountCharacters()
        {
            if (!body.gameObject.activeSelf || string.IsNullOrEmpty(body.text)) return 0;
            body.maxVisibleCharacters = 99999;
            body.ForceMeshUpdate();
            return body.textInfo.characterCount;
        }

        TextMeshProUGUI Label(string name, float size, Color color, FontStyles style)
        {
            TextMeshProUGUI t = UiFactory.Text(root, name, "", size, color, TextAlignmentOptions.TopLeft, style);
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        Button FooterButton(string name, string text, float fontSize, Action onClick, out TextMeshProUGUI label)
        {
            Button b = UiFactory.Button(root, name, text, fontSize, onClick);
            // keyboard navigation would fight the tour's own keys (Space / Enter / arrows)
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            label = b.GetComponentInChildren<TextMeshProUGUI>();
            return b;
        }

        /// <summary>Places a child by its top-left corner, measured down from the panel's top-left.</summary>
        static void Put(RectTransform rt, float x, float yFromTop, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -yFromTop);
            rt.sizeDelta = new Vector2(width, height);
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);

        static Sprite shadowSprite;

        /// <summary>A soft, 9-sliced drop shadow (a rounded rectangle blurred outward), generated once.</summary>
        static Sprite ShadowSprite
        {
            get
            {
                if (shadowSprite != null) return shadowSprite;
                const int size = 64;
                const float soft = 26f;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "WhyPanelShadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(soft - x - 0.5f, x + 0.5f - (size - soft)));
                        float dy = Mathf.Max(0, Mathf.Max(soft - y - 0.5f, y + 0.5f - (size - soft)));
                        float k = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / soft);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * k * k * (3 - 2 * k)));
                    }
                }

                tex.SetPixels32(px);
                tex.Apply(false, true);
                shadowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(soft, soft, soft, soft));
                return shadowSprite;
            }
        }
    }
}
