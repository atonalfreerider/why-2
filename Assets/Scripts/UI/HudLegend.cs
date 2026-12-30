using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Humans;
using Why.Matter;

namespace Why.UI
{
    /// <summary>
    /// Bottom-left key to the graph with two readouts, above it or, in the universe on a wide screen, on its row. In the
    /// universe the key is one line: a dot and a name for each of the three tiers, the one the view is in bright and with the
    /// laws that hold there; the whole clock also says once how its space is read. The readouts: in the tier of matter how far
    /// a finger's width reaches into space where one points, and how many people one line stands for while lifelines are
    /// visible, which stays through the tour with the key. The economy keys each view by its own key (<see cref="Economy.HillPresets.Key"/>)
    /// or, for the views of the whole wave, the hills' hues and grammar, so the key stays true in every view and at every
    /// tour stop (it is the one key the tour keeps on screen), and in every year (the attention cloud's swatch only where the
    /// cloud is drawn).
    /// </summary>
    public sealed class HudLegend
    {
        /// <summary>The tiers and the laws that hold in each.</summary>
        static readonly (string name, Color color, string laws)[] Tiers =
        {
            ("Matter", GraphStyle.Matter, "gravity gathers it, heat spreads it"),
            ("Life", GraphStyle.Life, "survive, reproduce, give way, eat"),
            ("Humans", GraphStyle.Humans, "return favours, copy your tribe, climb"),
        };

        /// <summary>How space is read, where all of it is on screen.</summary>
        const string SpaceWords = "Around: time.  Up: rank.  Outward: further from us.";

        /// <summary>
        /// The hills' grammar (the views of the whole wave): time and the year shown, what is measured (ridge widths) and what
        /// is a drawing choice (heights), and the compressed scale of the company lines. The hills run time back from the crest,
        /// so no screen direction here: the past lies behind the crest, and the arrow the wave draws in the world beyond it
        /// (in the views of the whole wave, which this key serves) points to later years whichever way the camera looks; the
        /// flat charts say "left to right" in their own keys. The arrow comes last: a portrait screen shows only the first
        /// two lines of the reading. The landscape view's key adds a line on its fences to these (HillPresets.Key).
        /// </summary>
        internal const string EconomyGrammar =
            "Road and ribs: time, one rib a year; the bright crest is the year shown, the past behind it.\nEach ridge is an industry, as wide as its share of what the economy produces.\nHigher layers depend on lower ones; the heights are a drawing choice, not measured.\nGold stones are companies, larger with their market value.\nEach small stone is a group of households.\nThe arrow beyond the crest points to later years.";

        /// <summary>The attention cloud's swatch: its stars are the most-followed Americans.</summary>
        const string Attention = "The most-followed Americans";

        /// <summary>The hills' hues: capital, people, the two motives money is spent with, the state, attention, and the
        /// universe's matter and life, which the raw industries keep.</summary>
        internal static readonly (string, Color)[] EconomySwatches =
        {
            ("Owners and profit", Economy.EconomyStyle.Capital), ("People and wages", Economy.EconomyStyle.Wages), ("Spent on wants", Economy.EconomyStyle.Desire),
            ("Spent from fear", Economy.EconomyStyle.Fear), ("Government", Economy.EconomyStyle.Government), (Attention, Economy.HillPresets.White),
            ("Raw matter", Economy.EconomyStyle.Matter), ("Life (farming)", Economy.EconomyStyle.Life),
        };

        /// <summary>The same where the attention cloud is not drawn (1972's view, a year before it; see
        /// <see cref="Economy.HillPresets.AttentionDrawn"/>): no swatch for a mark that is not on screen.</summary>
        internal static readonly (string, Color)[] EconomySwatchesNoAttention = System.Array.FindAll(EconomySwatches, s => s.Item1 != Attention);

        static readonly (string, Color)[] PersonalSwatches =
        {
            ("Matter", GraphStyle.Matter), ("Life", GraphStyle.Life), ("Humans", GraphStyle.Humans),
            ("Economic altitude & rivers, where told", new Color(1f, .76f, .24f)), ("Happiness, where told", new Color(.22f, .92f, .52f)),
            ("Fame & bridges", new Color(.28f, .86f, 1f)), ("Fear, where told", new Color(.48f, .82f, 1f)),
            ("Desire, where told", new Color(1f, .28f, .52f)),
        };

        const string PersonalGrammar =
            "Left to right: deep-time spine → your life chapters → 2026 frontier → branches into 2027 and after.\nVertical altitude: economic quintile, where told (floor) & logarithmic Instagram follower cloud (above).\nAll personal data stays 100% offline (~/.why-personal/profile.json), never committed to Git.";

        /// <summary>Space between swatches (tighter in the economy, which has more of them).</summary>
        const float EconomyItemGap = 13f;
        const float SwatchSize = 10f;
        const float SwatchGap = 7f;
        const float RowGap = 6f;

        /// <summary>Space over and under a readout's words.</summary>
        const float ReadoutPad = 7f;

        // the universe's one line: a dot for each tier (larger for the tier the view is in), its name, and room to the next
        const float TierDot = 8f, TierDotHere = 11f, TierDotGap = 8f, TierGap = 24f, TierSize = 15f, TierRow = 20f;

        /// <summary>The widest a key's swatch rows and reading run before they wrap (reference pixels).</summary>
        const float MaxTextWidth = 580f;

        /// <summary>The legend's widest (the preset bar keeps clear of it, so it never moves with the view).</summary>
        public static float MaxWidth => MaxTextWidth + 2 * HudKit.Pad;


        /// <summary>How quickly the legend eases to a new height (per second, exponential).</summary>
        const float MoveRate = 9f;

        readonly RectTransform legend;
        readonly TextMeshProUGUI grammar;
        readonly List<(Image dot, TextMeshProUGUI label)> swatches = new List<(Image, TextMeshProUGUI)>();
        readonly RectTransform readout;
        readonly TextMeshProUGUI readoutText;
        readonly UiFade readoutFade;
        readonly RectTransform space;
        readonly TextMeshProUGUI spaceText;
        readonly UiFade spaceFade;

        /// <summary>The metres the space readout shows, rounded as it shows them (0: hidden).</summary>
        double shownSpace;

        /// <summary>Whether the readouts were last laid out with the space readout in its slot (<see cref="SpaceHeld"/>).</summary>
        bool spaceLaidOut;

        /// <summary>The readouts stand on the key's row, right of it, instead of above it.</summary>
        bool beside;

        // where the scale of space was last read: the pointer, the camera and the warp then, and whether the pointer was on it
        Vector2 readAt, flownAt = new Vector2(-1, -1);
        int readCam = -1, readLaw = -1, readWarp = -1;
        bool underPointer;
        SpaceLod.Reading pointed;

        // the universe's key: a dot and a name for each tier; the tier shown (-1: all three), none yet
        readonly Image[] tierDots;
        readonly TextMeshProUGUI[] tierNames;

        /// <summary>Where the row of the tiers ends (canvas units from the key's left edge); 0 without one.</summary>
        float rowEnd;
        int shownTier = int.MinValue;

        const string RulesWords = "The whiter an equation, the better it is proven.";
        string ownWords, secondWords;

        /// <summary>What was proposed for the beginning itself, each a way to its card (in "The rules", on a wide screen), and in grey before it what became of it.</summary>
        public static readonly (string before, string words, string law)[] Proposed =
        {
            ("Proposed for the beginning itself, and fell when tested:", "E8 as the root of all particles", "e8-symmetry"), (null, "the holofractal proton", "holofractal"),
            ("Still open:", "a universe without a first edge", "universe-models")
        };

        const float ProposedSize = 13.5f, ProposedHigh = 22;

        RectTransform proposed;
        CanvasGroup second;
        float proposedWide, firstWide;

        /// <summary>The key's own dark ground: under a second line only as wide as the first, which stands closer to the drawing.</summary>
        readonly RectTransform ground;
        readonly UiFade legendFade;
        bool shown = true;

        (string, Color)[] shownItems;
        string shownReading;
        float shownGap, maxTextWidth = MaxTextWidth, firstLine, lineAdvance;
        int maxLines;
        double shownPeople = -1;
        string shownContext;
        float bottom, bottomTarget;

        /// <summary>How far the key still has to rise to where it comes to rest (canvas units): a picture that ends above it is measured by that, not by every step of the way.</summary>
        public static float Rising { get; private set; }

        float left = HudKit.Margin;

        /// <summary>Legend width in reference pixels (at most <see cref="MaxWidth"/>).</summary>
        public float Width { get; private set; }

        /// <summary>Legend height in reference pixels.</summary>
        public float Height { get; private set; }

        public HudLegend(Transform parent)
        {
            bool why = !GraphScene.IsEconomy && !GraphScene.IsPersonal;
            float small = why ? HudKit.SizeBody : HudKit.SizeSmall;
            legend = Panel(parent, "Legend");
            legend.Place(Vector2.zero, Vector2.zero, new Vector2(HudKit.Margin, HudKit.Margin), Vector2.one);
            ground = (RectTransform)legend.Find("Plate");
            grammar = UiFactory.Text(legend, "Grammar", "", why ? small : small - 0.5f, Color.Lerp(GraphStyle.TextDim, GraphStyle.Text, why ? 0.6f : 0.4f));
            grammar.overflowMode = TextOverflowModes.Ellipsis;
            firstLine = HudKit.Measure(grammar, "Ag").y;
            lineAdvance = HudKit.Measure(grammar, "Ag\nAg").y - firstLine;
            if (why)
            {
                tierDots = new Image[Tiers.Length];
                tierNames = new TextMeshProUGUI[Tiers.Length];
                for (int i = 0; i < Tiers.Length; i++)
                {
                    tierDots[i] = UiFactory.Panel(legend, "Dot " + Tiers[i].name, Tiers[i].color, false);
                    tierNames[i] = HudKit.Line(legend, "Tier " + Tiers[i].name, "", TierSize, GraphStyle.Text);
                }

                SetTier(-1);
            }
            else
            {
                SetView(null);
            }

            readout = Panel(parent, "LifelineReadout");
            readout.Place(Vector2.zero, Vector2.zero, Vector2.zero, readout.sizeDelta);
            readoutText = HudKit.Line(readout, "Text", "", small, GraphStyle.Text);
            readoutFade = new UiFade(readout.gameObject, 0, 4f, false);

            // the scale of space wraps to the key's width (a portrait screen is narrower than its one line)
            space = Panel(parent, "SpaceReadout");
            space.Place(Vector2.zero, Vector2.zero, Vector2.zero, space.sizeDelta);
            spaceText = UiFactory.Text(space, "Text", "", small, GraphStyle.Text);
            spaceFade = new UiFade(space.gameObject, 0, 4f, false);
            legendFade = new UiFade(legend.gameObject, 1, 4f, false);
            SetBottom(HudKit.Margin, true);

            // the graph's labels keep out from under the key and the readouts (a label there showed through the panel)
            LabelSystem.KeepClear(why ? HudSoft.Words(legend, HudKit.Pad, HudKit.Pad) : legend);
            // (over a readout, on a tall screen, names of moments come down to it: off the rim of its plate too, which would dim them)
            LabelSystem.KeepClear(why ? HudSoft.Words(readout, HudKit.Pad, ReadoutPad - HudSoft.SpillY) : readout);
            LabelSystem.KeepClear(why ? HudSoft.Words(space, HudKit.Pad, ReadoutPad - HudSoft.SpillY) : space);
        }

        /// <summary>The words stand on the picture itself, over a soft plate.</summary>
        static RectTransform Panel(Transform parent, string name) => HudSoft.Plate(parent, name);

        /// <summary>Steps the key and the readouts aside, or brings them back (the frontier has its own).</summary>
        public void Show(bool show)
        {
            if (show == shown) return;
            shown = show;
            legendFade.Show(show);
            if (show && tierNames != null) LayoutTiers(); // words are measured while active: the tier may have changed meanwhile
        }

        /// <summary>The universe's key: the tier whose laws hold on screen (0 matter, 1 life, 2 humans, -1 all three).</summary>
        public bool SetTier(int tier)
        {
            if (tierNames == null || tier == shownTier) return false;
            shownTier = tier;
            return shown && LayoutTiers();
        }

        /// <summary>The second line said by someone else, under the dots of all three tiers (the graph of causes); null: the key's own.</summary>
        public bool SetReading(string words)
        {
            if (words == secondWords) return false;
            secondWords = words;
            return tierNames != null && shown && LayoutTiers();
        }

        /// <summary>The tiers in one line, the laws beside the one that holds; on a screen too narrow for that, under them.</summary>
        bool LayoutTiers()
        {
            bool all = shownTier < 0, below = false, own = ownWords != null;
            float width = 0;
            rowEnd = 0;
            // where the view says one thing of its own instead, no tier stands there
            for (int i = 0; i < Tiers.Length; i++)
            {
                tierDots[i].gameObject.SetActive(!own);
                tierNames[i].gameObject.SetActive(!own);
            }

            for (int pass = 0; pass < 2 && !own; pass++)
            {
                float x = HudKit.Pad;
                for (int i = 0; i < Tiers.Length; i++)
                {
                    bool here = i == shownTier;
                    float dot = here || all ? TierDotHere : TierDot;
                    tierNames[i].text = here && !below ? "<b>" + Tiers[i].name + "</b>:  " + Tiers[i].laws
                        : here ? "<b>" + Tiers[i].name + "</b>" : Tiers[i].name;
                    tierNames[i].color = here || all ? GraphStyle.Text : GraphStyle.TextDim;
                    Color c = Tiers[i].color;
                    c.a = here || all ? 1 : 0.6f;
                    tierDots[i].color = c;
                    // the factory sprite's 14 px corners shrunk to half the dot: a disc
                    tierDots[i].pixelsPerUnitMultiplier = 14f / (dot * 0.5f);
                    Vector2 size = HudKit.FitText(tierNames[i]);
                    HudKit.PlaceTopLeft(tierDots[i].rectTransform, x + (TierDotHere - dot) * 0.5f, HudKit.Pad + (TierRow - dot) * 0.5f, new Vector2(dot, dot));
                    HudKit.PlaceTopLeft(tierNames[i].rectTransform, x + TierDotHere + TierDotGap, HudKit.Pad + (TierRow - size.y) * 0.5f, size);
                    x += TierDotHere + TierDotGap + size.x;
                    width = x;
                    x += TierGap;
                }

                if (all || below || width <= HudKit.Pad + maxTextWidth) break;
                below = true;
            }

            rowEnd = width;
            string laws = below ? Tiers[shownTier].laws : "";
            string reading = ownWords ?? secondWords ?? (all ? SpaceWords : laws.Length > 0 ? char.ToUpperInvariant(laws[0]) + laws.Substring(1) : "");
            grammar.gameObject.SetActive(reading.Length > 0);
            float y = own ? HudKit.Pad + 1 - RowGap : HudKit.Pad + TierRow;
            if (reading.Length > 0)
            {
                grammar.text = reading;
                Vector2 g = HudKit.Measure(grammar, reading, maxTextWidth);
                HudKit.PlaceTopLeft(grammar.rectTransform, HudKit.Pad, y + RowGap - 1, g);
                width = Mathf.Max(width, HudKit.Pad + g.x);
                y += RowGap - 1 + g.y;
            }

            // (upright the drawing is longer than the screen and there is no room under its last equation: the search finds them there)
            bool more = own && !ScreenLayout.IsPortrait && Why.Laws.LawDesk.Book != null;
            if (more && proposed == null) BuildProposed();
            if (proposed != null) proposed.gameObject.SetActive(more);
            if (more)
            {
                HudKit.PlaceTopLeft(proposed, HudKit.Pad, y + 2, new Vector2(proposedWide, ProposedHigh));
                // (what keeps off the key goes by its first line: the second hangs below where the key stood)
                firstWide = Mathf.Ceil(width + HudKit.Pad);
                width = Mathf.Max(width, HudKit.Pad + proposedWide);
                y += 2 + ProposedHigh;
            }

            return Resize(Mathf.Ceil(width + HudKit.Pad), Mathf.Ceil(y + HudKit.Pad));
        }

        void BuildProposed()
        {
            proposed = UiFactory.Rect(legend, "Proposed");
            HudSoft.Under(proposed, "Plate").rectTransform.Fill(-HudSoft.SpillX, -2, -HudSoft.SpillX, -HudSoft.SpillY);
            // (the key itself takes no clicks: these words do)
            second = proposed.gameObject.AddComponent<CanvasGroup>();
            second.ignoreParentGroups = true;
            float x = 0;
            foreach ((string before, string words, string id) in Proposed)
            {
                Why.Laws.Law law = Why.Laws.LawDesk.Book.Of(id);
                if (law == null) continue;
                if (before != null)
                {
                    TextMeshProUGUI head = HudKit.Line(proposed, "Head", before, ProposedSize, GraphStyle.TextDim);
                    Vector2 size = HudKit.FitText(head);
                    HudKit.PlaceTopLeft(head.rectTransform, x > 0 ? x += 6 : 0, 0.5f * (ProposedHigh - size.y), size);
                    x += size.x + 8;
                }

                Button b = Why.Laws.LawUi.Bare(proposed, id, () => Why.Laws.LawDesk.Show(law));
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                t.text = words + "\u00A0\u203A";
                t.fontSize = ProposedSize;
                t.color = Color.white;
                float wide = Mathf.Ceil(HudKit.Measure(t, t.text).x) + 10;
                HudKit.PlaceTopLeft((RectTransform)b.transform, x, 0, new Vector2(wide, ProposedHigh));
                Why.Laws.LawUi.Hover(b.gameObject, on =>
                {
                    if (on) Why.Laws.LawDesk.Point(law);
                    else Why.Laws.LawDesk.Unpoint(law);
                });
                x += wide + 8;
            }

            proposedWide = x;
        }

        bool Resize(float width, float height)
        {
            bool resized = width != Width || height != Height;
            Width = width;
            Height = height;
            legend.sizeDelta = new Vector2(Width, Height);
            ground.Fill(-HudSoft.SpillX, Dropped - HudSoft.SpillY, (Dropped > 0 ? Width - firstWide : 0) - HudSoft.SpillX, -HudSoft.SpillY);
            if (readout != null && space != null) ApplyBottom();
            return resized;
        }

        /// <summary>
        /// Shows the key of a view (null: the scene's own): its swatches in rows, then its reading, wrapped to the legend's
        /// width. True when the legend changed size (the HUD lays its bottom edge out again). Nothing is laid out when the key
        /// is the one shown, so the HUD asks every frame in the economy, whose wave key follows the year on screen.
        /// </summary>
        public bool SetView(ViewPreset preset)
        {
            string id = preset?.Id;
            (string, Color)[] items;
            string reading;
            float gap;
            if (GraphScene.IsEconomy)
            {
                Economy.HillPresets.ViewKey key = Economy.HillPresets.Key(id);
                items = key != null ? key.Swatches : Economy.HillPresets.AttentionDrawn ? EconomySwatches : EconomySwatchesNoAttention;
                reading = key != null ? key.Reading : EconomyGrammar;
                gap = EconomyItemGap;
            }
            else if (GraphScene.IsPersonal)
            {
                items = PersonalSwatches;
                reading = PersonalGrammar;
                gap = EconomyItemGap;
            }
            else
            {
                // the universe's key goes by tier (SetTier); in "The rules", which are white, it says what the white means instead
                string own = id == Why.Laws.RootsFrame.View ? RulesWords : null;
                if (own == ownWords || tierNames == null) return false;
                ownWords = own;
                return shown && LayoutTiers();
            }

            if (ReferenceEquals(items, shownItems) && reading == shownReading) return false;
            shownItems = items;
            shownReading = reading;
            shownGap = gap;
            return Layout();
        }

        /// <summary>The legend's widest on this screen (a portrait screen is narrower than its usual width) and the most lines
        /// of reading it shows (0: all): the key wraps again to them.</summary>
        public void SetMaxWidth(float outer, int lines)
        {
            float width = Mathf.Clamp(outer - 2 * HudKit.Pad, 160f, MaxTextWidth);
            if (Mathf.Approximately(width, maxTextWidth) && lines == maxLines) return;
            maxTextWidth = width;
            maxLines = lines;
            if (shownItems != null) Layout();
            if (tierNames != null) LayoutTiers();
            // the space readout wraps again to the new width on the next tick
            if (shownSpace > 0) shownSpace = -1;
        }

        /// <summary>Lays the shown key out: the swatches in rows, then the reading, wrapped to the legend's width. True when
        /// the legend changed size.</summary>
        bool Layout()
        {
            (string, Color)[] items = shownItems;
            string reading = shownReading;
            float gap = shownGap;

            // the swatches in rows that wrap at the legend's width (a pool: views differ in how many they have)
            float rowHeight = HudKit.SizeBody + 6, x = HudKit.Pad, y = HudKit.Pad, right = HudKit.Pad;
            for (int i = 0; i < items.Length; i++)
            {
                if (i == swatches.Count) swatches.Add(MakeSwatch());
                (Image dot, TextMeshProUGUI label) = swatches[i];
                dot.gameObject.SetActive(true);
                label.gameObject.SetActive(true);
                dot.color = items[i].Item2;
                label.text = items[i].Item1;
                Vector2 size = HudKit.FitText(label);
                float w = SwatchSize + SwatchGap + size.x;
                if (x > HudKit.Pad && x + w > HudKit.Pad + maxTextWidth)
                {
                    x = HudKit.Pad;
                    y += rowHeight;
                }

                HudKit.PlaceTopLeft(dot.rectTransform, x, y + (rowHeight - SwatchSize) * 0.5f, new Vector2(SwatchSize, SwatchSize));
                HudKit.PlaceTopLeft(label.rectTransform, x + SwatchSize + SwatchGap, y + (rowHeight - size.y) * 0.5f, size);
                right = Mathf.Max(right, x + w);
                x += w + gap;
            }

            for (int i = items.Length; i < swatches.Count; i++)
            {
                swatches[i].dot.gameObject.SetActive(false);
                swatches[i].label.gameObject.SetActive(false);
            }

            if (items.Length > 0) y += rowHeight + RowGap;

            // how to read the marks, wrapped to the swatches' width; past the most lines it ends with the last whole sentence
            // that fits (with an ellipsis where not even the first does)
            Vector2 g = HudKit.Measure(grammar, reading, maxTextWidth);
            float most = maxLines > 0 ? Mathf.Ceil(firstLine + (maxLines - 1) * lineAdvance) : g.y;
            for (int stop = reading.Length; g.y > most && (stop = reading.LastIndexOf(". ", stop - 1, StringComparison.Ordinal)) > 0;)
                g = HudKit.Measure(grammar, reading = reading.Substring(0, stop + 1), maxTextWidth);
            g.y = Mathf.Min(g.y, most);
            grammar.text = reading;
            HudKit.PlaceTopLeft(grammar.rectTransform, HudKit.Pad, y, g);

            return Resize(Mathf.Ceil(Mathf.Max(right, HudKit.Pad + g.x) + HudKit.Pad), Mathf.Ceil(y + g.y + HudKit.Pad - 2));
        }

        (Image, TextMeshProUGUI) MakeSwatch()
        {
            int n = swatches.Count;
            Image dot = UiFactory.Panel(legend, "Swatch " + n, Color.white, false);
            // shrink the factory sprite's 14 px corners to half the swatch size: a dot
            dot.pixelsPerUnitMultiplier = 14f / (SwatchSize * 0.5f);
            TextMeshProUGUI label = HudKit.Line(legend, "Swatch label " + n, "", HudKit.SizeBody, GraphStyle.Text);
            return (dot, label);
        }

        /// <summary>
        /// Move the legend (and the readouts above it) so its bottom edge sits at y (canvas units), at once or
        /// easing there (e.g. when the preset bar beneath it steps aside for the tour).
        /// </summary>
        public void SetBottom(float y, bool instant)
        {
            bottomTarget = Mathf.Round(y);
            Rising = bottomTarget - Mathf.Round(bottom);
            ReportTop();
            if (!instant) return;
            bottom = bottomTarget;
            ApplyBottom();
        }

        /// <summary>Distance of the legend and the readouts from the left screen edge (canvas units).</summary>
        public void SetLeft(float x)
        {
            left = Mathf.Round(x);
            ApplyBottom();
        }

        /// <summary>Whether the readouts stand beside the key (a wide screen of the universe) or above it.</summary>
        public void SetReadoutsBeside(bool value)
        {
            if (value == beside) return;
            beside = value;
            ApplyBottom();
        }

        /// <summary>The legend at the bottom, the scale of space just above it while it holds its slot, the lifelines above that;
        /// or both to its right, their one line level with its first.</summary>
        void ApplyBottom()
        {
            Rising = bottomTarget - Mathf.Round(bottom);
            float y = Mathf.Round(bottom) - Dropped;
            legend.anchoredPosition = new Vector2(left, y);
            if (beside)
            {
                float x = left + Width + HudKit.Gap, row = y + Height - HudKit.Pad - TierRow * 0.5f;
                space.anchoredPosition = new Vector2(x, row - space.sizeDelta.y * 0.5f);
                spaceLaidOut = SpaceHeld;
                if (spaceLaidOut) x += space.sizeDelta.x + HudKit.Gap;
                readout.anchoredPosition = new Vector2(x, row - readout.sizeDelta.y * 0.5f);
                ReportTop();
                return;
            }

            float top = y + Height + Between;
            space.anchoredPosition = new Vector2(left, top);
            spaceLaidOut = SpaceHeld;
            if (spaceLaidOut) top += space.sizeDelta.y + Between;
            readout.anchoredPosition = new Vector2(left, top);
            ReportTop();
        }

        /// <summary>The second line hangs under the key's own place, so that the key reaches no higher into the drawing of the rules than before.</summary>
        float Dropped => proposed != null && proposed.gameObject.activeSelf ? ProposedHigh + 2 : 0;

        /// <summary>
        /// True while the space readout holds its slot above the key: while it shows, and after it hides until it has faded
        /// out, so the lifeline readout above it moves down into the slot only once the panel is gone, never over it while it
        /// still fades (<see cref="Tick"/> lays the readouts out again when this changes).
        /// </summary>
        bool SpaceHeld => spaceFade != null && (spaceFade.Shown || spaceFade.Alpha > 0f);

        /// <summary>Tells the tour's panel placement where the legend block ends (canvas units above the bottom edge): the
        /// legend and, while they show (the space readout while it holds its slot), the readouts above it; bottom-left cards
        /// and the portrait sheet dock above it.</summary>
        void ReportTop()
        {
            bool read = readoutFade != null && readoutFade.Shown;
            float foot = bottomTarget - Dropped;
            Director.PanelPlacement.LegendTop = beside ? foot + Height : foot + Height +
                (SpaceHeld ? Between + space.sizeDelta.y : 0) + (read ? Between + readout.sizeDelta.y : 0);
            Director.PanelPlacement.LegendRight = left + (Dropped > 0 ? firstWide : Width) + (beside && read ? HudKit.Gap + readout.sizeDelta.x : 0);
            Director.PanelPlacement.LegendRow = rowEnd > 0 ? new Vector2(left + rowEnd, foot + Height - HudKit.Pad - TierRow * 0.5f) : default;
        }

        /// <summary>Room between blocks that stand over each other: none for the universe's, which have no frames but the same rims.</summary>
        float Between => tierNames != null ? 0 : HudKit.Gap;

        /// <summary>
        /// Follow <see cref="HumansLod"/>: show what one lifeline stands for, hide when none are drawn. While the graph grows
        /// from the Big Bang (<see cref="GraphReveal"/>) it stays hidden: the lines are not drawn yet, though the camera close
        /// to the flash makes the nearest stream's lines readable by zoom alone.
        /// </summary>
        public void Tick(float dt, CameraRig rig)
        {
            if (bottom != bottomTarget)
            {
                bottom = Mathf.Lerp(bottom, bottomTarget, 1f - Mathf.Exp(-MoveRate * dt));
                if (Mathf.Abs(bottom - bottomTarget) < 0.5f) bottom = bottomTarget;
                ApplyBottom();
            }

            double people = HumansLod.PeoplePerLine;
            if (double.IsNaN(people) || double.IsInfinity(people) || GraphReveal.On || !shown) people = 0;
            // the views of one mind draw no road: its measure would count nothing on the screen
            if (GraphScene.IsEconomy && Economy.Land.LandView.PresetId is "mind" or "atom" or "dilemma") people = 0;
            // (upright the button for the rules at work stands beside this line: the stream's name, which it carries itself, is left out)
            string context = tierNames != null && ScreenLayout.IsPortrait ? "" : HumansLod.Context ?? "";
            if (people != shownPeople || context != shownContext)
            {
                shownPeople = people;
                shownContext = context;
                readoutFade.Show(people > 0); // activates the panel before its text is measured
                if (people > 0) SetReadout(people, context);
                if (beside) ApplyBottom();
                else ReportTop();
            }

            TickSpace(rig);
            if (second != null)
            {
                second.alpha = 1 - HudTimeTrack.Telling;
                second.blocksRaycasts = HudTimeTrack.Telling < 0.5f;
            }

            legendFade.Tick(dt);
            readoutFade.Tick(dt);
            spaceFade.Tick(dt);
            // the space readout has faded out: only now the lifeline readout moves down into its slot above the key
            if (SpaceHeld != spaceLaidOut) ApplyBottom();
        }

        /// <summary>
        /// How long a facet is of the blade of space the pointer is on: "here" is what one points at, so nothing is said on a phone,
        /// in a headset, during the tour or while the graph grows from the Big Bang. The text is built again only when what it shows
        /// changes.
        /// </summary>
        void TickSpace(CameraRig rig)
        {
            bool asked = shown && shownTier == 0 && !GraphReveal.On && !GraphRoot.Instance.TourActive;
            double metres = asked && UnderPointer(rig) ? FacetLength(pointed) : 0;
            if (metres == shownSpace) return;
            bool show = metres > 0, moved = spaceFade.Shown != show;
            shownSpace = metres;
            spaceFade.Show(show); // activates the panel before its text is measured
            if (show) SetSpace(metres);
            if (show || moved) ApplyBottom();
        }

        /// <summary>The scale of space under the pointer (<see cref="pointed"/>), read again when it, the camera, the warp or the blades moved. An icon and a name say their own size,
        /// a finger rests on nothing, and what a flight brings under a pointer that has not moved since was not asked for.</summary>
        bool UnderPointer(CameraRig rig)
        {
            ExpansionGridLayer grid = ExpansionGridLayer.Current;
            if (grid == null || !grid.Readable || !PointerInput.Available || SystemInfo.deviceType == DeviceType.Handheld || ScreenLayout.IsPortrait) return false;
            Vector2 at = PointerInput.Position;
            if (rig.Flying) flownAt = at;
            if (at == flownAt || GraphRoot.Instance.Labels.Hovered != null || MatterBodiesLayer.Under(rig, at, out _)) return false;
            if (at == readAt && readCam == rig.Version && readWarp == GraphWarp.Version && readLaw == SpaceLaw.Version) return underPointer;
            readAt = at;
            readCam = rig.Version;
            readWarp = GraphWarp.Version;
            readLaw = SpaceLaw.Version; // (the blades go on into the new view after the camera has arrived)
            Rect screen = new Rect(0, 0, rig.Cam.pixelWidth, rig.Cam.pixelHeight);
            underPointer = screen.Contains(at) && !HudKit.PointerOverUi() && grid.Read(rig.Cam, at, out pointed) && grid.Shows(pointed);
            return underPointer;
        }

        /// <summary>The length of a facet of the blade, to two digits (metres).</summary>
        static double FacetLength(SpaceLod.Reading r)
        {
            double metres = Math.Pow(10, r.Log10Facet);
            if (!(metres > 0) || double.IsInfinity(metres)) return 0;
            double digit = Math.Pow(10, Math.Floor(Math.Log10(metres)) - 1);
            return Math.Round(metres / digit) * digit;
        }

        void SetSpace(double metres)
        {
            string text = "One facet here is about <b>" + SpaceLod.Length(Math.Log10(metres)) + "</b> long";
            spaceText.text = text;
            Vector2 size = HudKit.Measure(spaceText, text, maxTextWidth);
            HudKit.PlaceTopLeft(spaceText.rectTransform, HudKit.Pad, ReadoutPad, size);
            space.sizeDelta = new Vector2(Mathf.Ceil(size.x + 2 * HudKit.Pad), Mathf.Ceil(size.y + 2 * ReadoutPad));
        }

        /// <summary>
        /// What one line stands for at the current zoom; in the economy it names the mark it counts (the road's lines), since
        /// the moving dots on the hills count something else.
        /// </summary>
        void SetReadout(double people, string context)
        {
            // the universe names the stream alone ("United States", not "United States 1950 - now"): its years stand on the axis
            int years = tierNames != null ? context.IndexOfAny(Digits) : -1;
            if (years > 0) context = context.Substring(0, years).TrimEnd();
            string noun = people > 0.5 && people < 1.5 ? " person" : " people";
            string text = (GraphScene.IsEconomy ? "Road: " : "") + "1 line = <b>" + HudKit.FormatCount(people) + "</b>" + noun + " at this zoom";
            if (context.Length > 0)
            {
                text += "<color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">  " + (tierNames != null ? "\u00B7" : "-") + "  " + Escape(context) + "</color>";
            }

            readoutText.text = text;
            Vector2 size = HudKit.FitText(readoutText);
            HudKit.PlaceTopLeft(readoutText.rectTransform, HudKit.Pad, ReadoutPad, size);
            readout.sizeDelta = new Vector2(Mathf.Ceil(size.x + 2 * HudKit.Pad), Mathf.Ceil(size.y + 2 * ReadoutPad));
        }

        static readonly char[] Digits = "0123456789".ToCharArray();

        /// <summary>Context strings are data: keep them from opening rich-text tags.</summary>
        static string Escape(string s) => s.Replace("<", "<noparse><</noparse>");
    }
}
