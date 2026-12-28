using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// The card of what is picked: its name, a sentence or two, a few numbers with a thin bar where one is a share, what can be
    /// done, and in one line where the numbers come from (a click tells the rest). It slides in at the right edge (on a phone up
    /// from below, over the five words), asks its writer again when the year or the lens changes, and a hairline ties it to the
    /// thing in the world.
    /// </summary>
    internal sealed class FrontierCardPanel
    {
        const float Width = 356f, Top = 90f, Pad = 20f;

        /// <summary>What the path and the search box take from the top of a phone's screen.</summary>
        const float Head = 170f;

        const int MaxRows = 8, MaxActs = 3, MaxWords = 60;

        /// <summary>So far over its card a land's lowest shore stands on a phone; so much farther off the camera steps for a tall one.</summary>
        const float Clear = 24, StepBack = 1.35f;

        /// <summary>Seconds between two askings while the year runs.</summary>
        const float AskEvery = 0.2f;

        /// <summary>Closer than this a picked person is lifted out of the crowd by a light of their own.</summary>
        const float PersonNear = 0.008f;

        sealed class Row
        {
            public RectTransform Rect, Track, Fill;
            public TextMeshProUGUI Label, Value;
            public Image FillImage, Grain;
            public float Share, Shown, Solid, LabelWide, ValueWide;
        }

        sealed class Act
        {
            public RectTransform Rect;
            public TextMeshProUGUI Label;
            public float Wide;
            public Action Do;
        }

        readonly RectTransform panel, inside, buttons;
        readonly Image accent, edge, thread, ends, ring, along, upward; // the last two: the line to a name, in two straight pieces
        readonly TextMeshProUGUI title, subtitle, text, source, called;
        readonly FrontierWord close, more, others;
        readonly List<Row> rows = new List<Row>();
        readonly List<Act> acts = new List<Act>();
        readonly CanvasGroup group, insideGroup;
        readonly HashSet<string> cut = new HashSet<string>(StringComparer.Ordinal);

        Pick pick;
        Card card;
        bool portrait, asked = true, told, framed, unfolded;
        float shown, fresh, height, nextAsk, yearAsked, sincePick, tie, footed;

        /// <summary>Where a card starts on a narrow screen: over the row at the foot, which stands higher where it has two lines.</summary>
        float foot => footed + (FrontierMode.Now == Mode.Next ? NextBar.RowExtra : 0);

        /// <summary>The same for whoever else comes up from below on a narrow screen.</summary>
        public static float From { get; private set; }

        int flights;
        Vector2 canvas;

        // the last source folded: the card is laid out again five times a second while the year runs
        string foldedFrom, folded;
        float foldedWidth;

        bool open;

        // the drawing the card holds, and how often a writer had asked to be asked again
        ICardPart part;
        int asks;

        float CardWidth => portrait ? canvas.x - 2 * HudKit.PortraitMargin : card?.Part != null && card.Part.Wide > 0 ? card.Part.Wide : Width;

        /// <summary>The card stands, or is coming; or the reasons do, which take its place in the chain of causes.</summary>
        public bool Open => open || ChainReasons.Open;

        /// <summary>What it is headed while it stands, else null.</summary>
        public string Title => open ? card.Title : ChainReasons.Title;

        /// <summary>How high it reaches from the foot of the screen on a phone.</summary>
        public float Edge => Mathf.Max(shown > 0 ? foot + height : 0, ChainReasons.Edge);

        /// <summary>On a phone it stands over the lower half of the page: what stands beside the lands there goes.</summary>
        public static bool Covers { get; private set; }

        /// <summary>How high it reaches on a narrow screen, from the foot; 0 while it is away. What it speaks of can stand above it.</summary>
        public static float Reaches { get; private set; }

        /// <summary>How far the world stands to the left of its place, for what was picked lay under the card (canvas units).</summary>
        float aside;

        /// <summary>The same as it moves, for what stands at the left edge and would now lie on the lands; 0 again once the viewer has gone elsewhere.</summary>
        public static float Stepped { get; private set; }

        /// <summary>No further is the world moved for one land: the others are what it is held against. A wider card may move it as much more.</summary>
        const float MostAside = 190;

        // the width the card was last laid out with
        float builtWidth;

        public FrontierCardPanel(RectTransform parent)
        {
            RectTransform ties = FrontierUi.Sheet(parent, "Ties");
            edge = FrontierUi.Picture(ties, "Edge", FrontierMark.Thread, GraphStyle.Background, 6);
            thread = FrontierUi.Picture(ties, "Tie", FrontierMark.Thread, FrontierUi.Plain, 6);
            ends = FrontierUi.Picture(ties, "Far tie", FrontierMark.Ends, FrontierUi.Plain, 6);
            ring = FrontierUi.Picture(ties, "Tied", FrontierMark.Ring, FrontierUi.Bright, 22);
            along = Piece(ties, "To its name");
            upward = Piece(ties, "Past the names");
            called = FrontierUi.Bare(HudKit.Line(ties, "Called", "", 17, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center));
            panel = FrontierUi.Glass(parent, "Card");
            group = panel.gameObject.AddComponent<CanvasGroup>();
            accent = UiFactory.Rect(panel, "Accent").gameObject.AddComponent<Image>();
            accent.raycastTarget = false;
            inside = UiFactory.Rect(panel, "Inside").Fill();
            insideGroup = inside.gameObject.AddComponent<CanvasGroup>();
            title = Text("Title", 22, FrontierUi.Bright);
            subtitle = Text("Subtitle", FrontierUi.Small + 1, FrontierUi.Quiet);
            text = Text("Text", 16, FrontierUi.Plain);
            text.lineSpacing = 6;
            source = Text("Source", FrontierUi.Small, GraphStyle.TextDim);
            more = new FrontierWord(inside, "More", "", FrontierUi.Small, FrontierUi.Quiet, null);
            others = new FrontierWord(inside, "Others", "", FrontierUi.Small + 1, FrontierUi.Quiet, Unfold);
            buttons = UiFactory.Rect(inside, "Buttons");
            close = new FrontierWord(inside, "Close", "\u00D7", 22, FrontierUi.Quiet, () => FrontierState.Picked = null);
            // made now, not when the first thing is picked
            while (rows.Count < MaxRows) rows.Add(MakeRow());
            while (acts.Count < MaxActs) AddButton();
            LabelSystem.KeepClear(UiFactory.Rect(panel, "Clear").Fill(-16, -16, -16, -16));
            panel.gameObject.SetActive(false);
            Untie();
        }

        void Untie() => edge.enabled = thread.enabled = ends.enabled = ring.enabled = called.enabled = along.enabled = upward.enabled = false;

        static Image Piece(RectTransform parent, string name)
        {
            Image line = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            return line;
        }

        /// <summary>
        /// The line from the card to a thing's name: level where the name stands beside the card, else down past the ends of all names
        /// (on a phone up past them) and then level to its own. Straight pieces, bright all the way.
        /// </summary>
        void TieName(float dt, CameraRig rig, float scale, Rect at)
        {
            (Vector3 end, Vector3 clear) = pick.AtName();
            Vector3 p = rig.Cam.WorldToScreenPoint(end), q = rig.Cam.WorldToScreenPoint(clear);
            Vector2 name = new Vector2(p.x, p.y) / Mathf.Max(scale, 1e-4f);
            bool free = p.z > 0 && name.x > 0 && name.y > 0 && name.x < canvas.x && name.y < canvas.y && (portrait ? name.y > at.yMax + 14 : name.x < at.xMin - 20);
            tie = Mathf.MoveTowards(tie, free && open ? 1 : 0, dt * (free ? 3 : 8));
            edge.enabled = thread.enabled = ends.enabled = ring.enabled = called.enabled = false;
            along.enabled = tie > 0;
            bool level = !portrait && name.y > at.yMin + 24 && name.y < at.yMax - 26;
            upward.enabled = tie > 0 && !level;
            if (tie <= 0) return;

            Vector2 from = portrait ? new Vector2(Mathf.Clamp(q.x / Mathf.Max(scale, 1e-4f), at.xMin + 24, at.xMax - 24), at.yMax)
                : level ? new Vector2(at.xMin, name.y) : new Vector2(at.xMin + 24, name.y < at.yMin ? at.yMin : at.yMax);
            Vector2 corner = new Vector2(from.x, name.y);
            float first = (corner - from).magnitude, whole = first + Mathf.Abs(corner.x - name.x), drawn = whole * tie;
            Color c = FrontierUi.Plain;
            c.a = 0.8f * tie;
            const float Thick = 1.5f;
            if (upward.enabled)
            {
                float y = Mathf.MoveTowards(from.y, corner.y, drawn);
                upward.color = c;
                upward.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(from.x - 0.5f * Thick, Mathf.Min(from.y, y)), new Vector2(Thick, Mathf.Abs(y - from.y)));
            }

            float x = Mathf.MoveTowards(corner.x, name.x, Mathf.Max(0, drawn - first));
            along.color = c;
            along.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(Mathf.Min(x, corner.x), corner.y - 0.5f * Thick), new Vector2(Mathf.Abs(x - corner.x), Thick));
        }

        TextMeshProUGUI Text(string name, float size, Color color) => UiFactory.Text(inside, name, "", size, color);

        public void Listen()
        {
            FrontierState.PickedChanged += p =>
            {
                asked = false;
                fresh = 0;
                sincePick = 0;
                framed = unfolded = false;
            };
            FrontierState.LensChanged += _ =>
            {
                asked = false;
                // under another lens the card may be taller: on a phone what it speaks of is looked for anew
                if (!portrait) return;
                framed = false;
                sincePick = 0;
            };
        }

        public void Layout(Vector2 size, bool isPortrait, float safeBottom)
        {
            canvas = size;
            // turned the other way, a card may have other parts and other buttons: whoever writes it is asked again
            if (portrait != isPortrait) asked = false;
            portrait = isPortrait;
            footed = safeBottom + 140;
            FrontierUi.Solid(panel, portrait);
            if (card != null) Build();
        }

        // ------------------------------------------------------------------ what it says

        void Ask()
        {
            asked = true;
            asks = FrontierCards.Asks;
            yearAsked = FrontierRoot.Year;
            nextAsk = Time.unscaledTime + AskEvery;
            pick = FrontierState.Picked;
            Card now = null;
            if (pick != null)
            {
                try
                {
                    now = FrontierCards.For(pick) ?? FrontierWatched.Card(pick);
                }
                catch (Exception e)
                {
                    // one part's writer must not take the interface down
                    Debug.LogException(e);
                }
            }

            // under this lens nobody has a word on it: the card goes, the pick stays
            told = now != null;
            if (!told) return;
            card = now;
            panel.gameObject.SetActive(true);
            Build();
        }

        /// <summary>The words of a text; a number is none.</summary>
        static int Count(string s)
        {
            int n = 0;
            bool known = false;
            foreach (char c in s ?? "")
            {
                if (char.IsWhiteSpace(c))
                {
                    known = false;
                }
                else if (!known && char.IsLetterOrDigit(c))
                {
                    known = true;
                    if (char.IsLetter(c)) n++;
                }
            }

            return n;
        }

        /// <summary>The first sentence of a text.</summary>
        static string Sentence(string s)
        {
            for (int i = 0; i + 1 < s.Length; i++)
                if ((s[i] == '.' || s[i] == '?' || s[i] == '!') && s[i + 1] == ' ') return s.Substring(0, i + 1);
            return s;
        }

        /// <summary>A source as one line: its first sentences if they fit, else its first words; whole when it is short.</summary>
        string Folded(string from, float width)
        {
            if (from == foldedFrom && width == foldedWidth) return folded;
            foldedFrom = from;
            foldedWidth = width;
            return folded = Fold(from, width);
        }

        string Fold(string from, float width)
        {
            if (HudKit.Measure(source, from).x <= width) return from;
            float room = width - HudKit.Measure(source, "\u2026 more").x;
            int end = from.Length;
            while (end > 0 && HudKit.Measure(source, from.Substring(0, end)).x > room) end = from.LastIndexOf(' ', end - 1);
            if (end <= 0) return "";
            int stop = from.LastIndexOf('.', end - 1);
            while (stop > 0 && from[stop + 1] != ' ') stop = from.LastIndexOf('.', stop - 1);
            return stop > 0 ? from.Substring(0, stop + 1) : from.Substring(0, end).TrimEnd(',', ';', ':') + "\u2026";
        }

        /// <summary>Lays the card out from top to bottom; more words than a glance takes are cut, sentences first.</summary>
        void Build()
        {
            float width = CardWidth, inner = width - 2 * Pad;
            int most = portrait && !unfolded ? 5 : MaxRows, shownRows = Mathf.Min(card.Rows.Count, most);
            string says = card.Text ?? "", from = card.Source ?? "";
            bool folds = false, whole = card.Whole && !portrait;
            if (!unfolded && !whole && from.Length > 0)
            {
                string line = Folded(from, inner);
                folds = line != from;
                from = line;
            }

            int words = Count(card.Title) + Count(card.Subtitle) + Count(says) + Count(from);
            for (int i = 0; i < shownRows; i++) words += Count(card.Rows[i].Label) + Count(card.Rows[i].Value);
            if (words > MaxWords && !unfolded && !whole)
            {
                int all = words;
                string first = Sentence(says);
                words += Count(first) - Count(says);
                says = first;
                while (words > MaxWords && shownRows > 3)
                {
                    shownRows--;
                    words -= Count(card.Rows[shownRows].Label) + Count(card.Rows[shownRows].Value);
                }

                if (cut.Add(pick.Kind + FrontierState.Lens)) Debug.Log($"[Why] frontier card '{pick.Kind}' under {FrontierState.Lens}: {all} words, cut to {words}");
            }

            // a head with nothing left under it goes too
            while (shownRows > 0 && string.IsNullOrEmpty(card.Rows[shownRows - 1].Value) && shownRows < card.Rows.Count) shownRows--;

            float y = Pad - 2;
            y += Put(title, card.Title, y, inner - 24) + 2;
            y += Put(subtitle, card.Subtitle, y, inner);
            if (says.Length > 0) y += 10;
            y += Put(text, says, y, inner);
            if (part != card.Part)
            {
                part?.Hide();
                // another card about the same thing: it may cover what the last left free
                framed = false;
            }

            part = card.Part;
            // and one of another width comes in anew, not from one frame to the next
            if (builtWidth > 0 && width != builtWidth && shown > 0.35f)
            {
                shown = 0.35f;
                fresh = 0;
                framed = false;
            }

            builtWidth = width;
            if (part != null) y += 10 + part.Build(inside, Pad, y + 10, inner);
            y += shownRows > 0 ? 14 : 0;
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                r.Rect.gameObject.SetActive(i < shownRows);
                if (i >= shownRows) continue;
                y += PutRow(r, card.Rows[i], y, inner);
            }

            // on a phone the rows that found no room can be asked for
            others.Show(portrait && !unfolded && card.Rows.Count > shownRows && shownRows > 0);
            if (others.Rect.gameObject.activeSelf)
            {
                others.Text.text = (card.Rows.Count - shownRows).ToString(CultureInfo.InvariantCulture) + " more";
                others.Place(Pad, y + 9);
                y += 22;
            }

            y += PutButtons(y + 12, inner);
            if (from.Length > 0) y += 12;
            // the source is the button that unfolds it
            more.Act = folds || unfolded ? Unfold : (Action)null;
            if (folds || unfolded) from += " <color=#" + UiFactory.Hex(FrontierUi.Quiet) + (unfolded ? ">less</color>" : ">more</color>");
            HudKit.PlaceTopLeft(more.Rect, Pad, y - 4, new Vector2(inner, 26));
            y += Put(source, from, y, inner);
            height = y + Pad - 4;
            accent.color = card.Accent;
            HudKit.PlaceTopLeft(accent.rectTransform, Pad, 0, new Vector2(34, 3));
            close.Fit();
            close.Rect.Place(Vector2.one, Vector2.one, new Vector2(-8, -9), new Vector2(32, 32));
        }

        void Unfold()
        {
            unfolded = !unfolded;
            Build();
        }

        float Put(TextMeshProUGUI t, string content, float y, float width)
        {
            bool on = !string.IsNullOrEmpty(content);
            t.gameObject.SetActive(on);
            if (!on) return 0;
            if (t.text != content) t.text = content;
            Vector2 size = FrontierUi.Balanced(t, width);
            HudKit.PlaceTopLeft(t.rectTransform, Pad, y, size);
            return size.y;
        }

        Row MakeRow()
        {
            Row r = new Row { Rect = UiFactory.Rect(inside, "Row") };
            r.Label = HudKit.Line(r.Rect, "Label", "", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            r.Value = HudKit.Line(r.Rect, "Value", "", 15, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.TopRight);
            r.Label.textWrappingMode = r.Value.textWrappingMode = TextWrappingModes.Normal;
            Image track = UiFactory.Rect(r.Rect, "Track").gameObject.AddComponent<Image>();
            track.color = new Color(1, 1, 1, 0.09f);
            track.raycastTarget = false;
            r.Track = track.rectTransform;
            r.Grain = UiFactory.Rect(r.Track, "Grain").gameObject.AddComponent<Image>();
            r.Grain.sprite = Grains();
            r.Grain.type = Image.Type.Tiled;
            r.Grain.raycastTarget = false;
            r.FillImage = UiFactory.Rect(r.Track, "Fill").gameObject.AddComponent<Image>();
            r.FillImage.raycastTarget = false;
            r.Fill = r.FillImage.rectTransform;
            return r;
        }

        static Sprite grains;

        /// <summary>One grain with the gap after it, to be laid side by side.</summary>
        static Sprite Grains()
        {
            if (grains != null) return grains;
            const int wide = 6, high = 3;
            Texture2D t = new Texture2D(wide, high, TextureFormat.RGBA32, false) { name = "CardGrain", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            Color32[] c = new Color32[wide * high];
            for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, (byte)(i % wide < 3 ? 255 : 0));
            t.SetPixels32(c);
            t.Apply(false, true);
            grains = Sprite.Create(t, new Rect(0, 0, wide, high), Vector2.zero, 100, 0, SpriteMeshType.FullRect);
            return grains;
        }

        /// <summary>Changes a text and measures it, if it is another one.</summary>
        static void Write(TextMeshProUGUI t, string content, ref float wide)
        {
            if (t.text == content) return;
            t.text = content;
            wide = content.Length > 0 ? HudKit.Measure(t, content).x : 0;
        }

        /// <summary>Two columns: a label or a value too long to share a line with the other goes on under itself.</summary>
        float PutRow(Row r, CardRow row, float y, float width)
        {
            string label = row.Label ?? "", value = row.Value ?? "";
            Write(r.Label, label, ref r.LabelWide);
            Write(r.Value, value, ref r.ValueWide);
            float room = width - 12, l = r.LabelWide, v = r.ValueWide;
            if (l + v > room)
            {
                if (v <= room * 0.4f) l = room - v;
                else if (l <= room * 0.4f) v = room - l;
                else
                {
                    l = room * 0.42f;
                    v = room - l;
                }
            }

            Vector2 left = FrontierUi.Balanced(r.Label, l), right = value.Length > 0 ? FrontierUi.Balanced(r.Value, v) : Vector2.zero;
            HudKit.PlaceTopLeft(r.Label.rectTransform, 0, 2, left);
            HudKit.PlaceTopLeft(r.Value.rectTransform, width - right.x, 2, right);
            float under = 2 + Mathf.Max(left.y, right.y);
            bool share = !float.IsNaN(row.Share);
            r.Track.gameObject.SetActive(share);
            r.Share = share ? Mathf.Clamp01(row.Share) : 0;
            r.Solid = Mathf.Clamp01(row.Solid);
            r.FillImage.color = row.Color;
            r.Grain.color = new Color(row.Color.r, row.Color.g, row.Color.b, 0.62f * row.Color.a);
            r.Grain.enabled = r.Solid < 1;
            HudKit.PlaceTopLeft(r.Track, 0, under + 3, new Vector2(width, 3));
            float h = under + (share ? 13 : 5);
            HudKit.PlaceTopLeft(r.Rect, Pad, y, new Vector2(width, h));
            return h;
        }

        void AddButton()
        {
            int k = acts.Count;
            Button b = HudKit.Button(buttons, "Act", "", 15, () => acts[k].Do?.Invoke());
            FrontierUi.Clickable(b.gameObject);
            acts.Add(new Act { Rect = (RectTransform)b.transform, Label = b.GetComponentInChildren<TextMeshProUGUI>() });
        }

        float PutButtons(float y, float width)
        {
            float x = 0, line = 0;
            for (int i = 0; i < Mathf.Max(card.Buttons.Count, acts.Count); i++)
            {
                if (i >= acts.Count) AddButton();
                bool on = i < card.Buttons.Count;
                Act a = acts[i];
                a.Rect.gameObject.SetActive(on);
                if (!on) continue;
                a.Do = card.Buttons[i].act;
                Write(a.Label, card.Buttons[i].label ?? "", ref a.Wide);
                float w = Mathf.Min(a.Wide + 28, width);
                if (x > 0 && x + w > width)
                {
                    x = 0;
                    line++;
                }

                HudKit.PlaceTopLeft(a.Rect, x, line * 40, new Vector2(w, 32));
                x += w + 8;
            }

            if (card.Buttons.Count == 0) return 0;
            float h = (line + 1) * 40 - 8;
            HudKit.PlaceTopLeft(buttons, Pad, y, new Vector2(width, h));
            return h + 12;
        }

        // ------------------------------------------------------------------ per frame

        public void Tick(float dt, CameraRig rig, float scale)
        {
            // the panel for placing oneself stands in the same place, and so do the reasons
            bool want = FrontierState.Picked != null && !FrontierState.Placing && !ChainReasons.Tells;
            if (want && (!asked || asks != FrontierCards.Asks || told && card == null || Mathf.Abs(FrontierRoot.Year - yearAsked) > 0.02f && Time.unscaledTime >= nextAsk)) Ask();
            open = want && told && asked && ReferenceEquals(pick, FrontierState.Picked);
            shown = Mathf.MoveTowards(shown, open ? 1 : 0, dt * (open ? 4.5f : 7));
            sincePick += dt;
            From = foot;
            Covers = portrait && shown > 0;
            Reaches = Covers ? foot + height : 0;
            if (flights != FrontierPlaces.Flights)
            {
                flights = FrontierPlaces.Flights;
                framed = false;
                // only a flight over the map makes it forget where it stood before a card; one in the Tree or "What next" does not
                if (FrontierMode.Now == Mode.Where)
                {
                    aside = 0;
                    stood = down = null;
                }
            }

            Stepped = Mathf.MoveTowards(Stepped, FrontierRoot.Here && FrontierMode.Now == Mode.Where && Stays(rig) ? aside : 0, dt * 320);
            if (shown <= 0)
            {
                if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
                Untie();
                tie = 0;
                builtWidth = 0;
                if (!open) card = null;
                if (FrontierState.Picked != null) return;
                if (stood != null) Back(rig, ref stood, asideAt);
                if (stood == null) aside = 0;
                if (down != null) Back(rig, ref down, up);
                return;
            }

            fresh = Mathf.MoveTowards(fresh, 1, dt * 5);
            float e = 1 - (1 - shown) * (1 - shown);
            group.alpha = e;
            group.blocksRaycasts = group.interactable = open;
            insideGroup.alpha = Mathf.Lerp(0.25f, 1, fresh);
            float width = CardWidth;
            part?.Tick(dt);
            Rect at = portrait
                ? new Rect(HudKit.PortraitMargin, foot - (1 - e) * 40, width, height)
                : new Rect(canvas.x - HudKit.Margin - width + (1 - e) * 36, canvas.y - Top - height, width, height);
            panel.Place(Vector2.zero, Vector2.zero, at.position, at.size);
            close.Tick(dt);
            more.Tick(dt);
            others.Tick(dt);
            Color small = more.Hovered ? FrontierUi.Quiet : GraphStyle.TextDim;
            if (source.color != small) source.color = small;
            foreach (Row r in rows)
            {
                if (!r.Track.gameObject.activeInHierarchy) continue;
                r.Shown = Mathf.Lerp(r.Shown, r.Share, 1 - Mathf.Exp(-9 * dt));
                float full = Mathf.Max(r.Share > 0 ? 2 : 0, r.Track.sizeDelta.x * r.Shown), solid = full * r.Solid;
                r.Fill.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(solid, 3));
                if (r.Grain.enabled) r.Grain.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(solid + 3, 0), new Vector2(Mathf.Max(0, full - solid - 3), 3));
            }

            Tie(dt, rig, scale, at);
        }

        /// <summary>The hairline from the card to the thing, level where the thing stands beside the card.</summary>
        void Tie(float dt, CameraRig rig, float scale, Rect at)
        {
            if (pick?.AtName != null)
            {
                TieName(dt, rig, scale, at);
                return;
            }

            along.enabled = upward.enabled = false;
            Vector3 p = pick != null ? rig.Cam.WorldToScreenPoint(pick.World) : Vector3.back;
            Vector2 thing = new Vector2(p.x, p.y) / Mathf.Max(scale, 1e-4f);
            bool seen = p.z > 0 && thing.x > 8 && thing.y > 8 && thing.x < canvas.x - 8 && thing.y < canvas.y - 8;
            // of a land beside the card one sees enough; only what lies under it is covered
            bool land = !portrait && pick != null && pick.Kind == "zone" && FrontierMode.Now == Mode.Where;
            bool clear = seen && (portrait ? thing.y > at.yMax + 14 : thing.x < at.xMin - 24 || land && !new Rect(at.x - 24, at.y - 14, at.width + 99, at.height + 99).Contains(thing));
            // a land is lit as a whole: a ring on one place of it would say something else, and lie on its name
            bool lit = pick != null && (pick.Kind == "zone" && FrontierMode.Now == Mode.Where || (pick.Kind == "person" || pick.Kind == "you") && FrontierRoot.Distance < PersonNear);
            tie = Mathf.MoveTowards(tie, clear && open && !lit ? 1 : 0, dt * (clear ? 3 : 8));

            // what the card itself covers is brought out from under it, once, when nothing else moves the camera or the land; for
            // something far behind the place one looks at that would be a journey
            bool still = !rig.Flying && !NextStage.Swinging && Mathf.Abs(FrontierRoot.Year - FrontierRoot.WantYear) < 0.01f;
            if (land && open && !framed && sincePick > 0.9f && still && !PointerInput.Pressed && seen)
            {
                // moved by the viewer since it stepped aside for the card of another land: its place is where it stands now
                if (stood != null && !Still(rig.Pose, asideAt)) stood = null;
                if (stood == null) aside = 0;
                // where it would lie if the world stood in its place
                Vector2 place = thing + new Vector2(aside, 0);
                framed = true;
                float by = new Rect(at.x - 24, at.y - 14, at.width + 99, at.height + 99).Contains(place) ? place.x - at.xMin + 40 : 0;
                // and the land's eastern end, which may lie under it while the place picked does not. A wider card, with the coming years
                // on it, may push the world further, and leaves more air: a land's shore and its tallest ground reach past the places sampled
                bool wide = card.Part != null && !ReferenceEquals(pick, FrontierPlaces.Called);
                by = Mathf.Max(by, East(rig, scale, pick.Zone, at, wide) - at.xMin + (wide ? 64 : 24));
                Aside(rig, scale, Mathf.Min(MostAside + (wide ? Mathf.Max(0, at.width - Width) : 0), by));
            }
            else if (portrait && FrontierMode.Now == Mode.Where && pick != null && pick.Kind == "zone" && open && !framed && sincePick > 0.9f && still && !PointerInput.Pressed && seen)
            {
                framed = true;
                Uncover(rig, scale, at);
            }
            else if (open && !clear && !framed && sincePick > 0.9f && still && p.z < 2.5f * rig.Pose.Distance && !PointerInput.Pressed && seen)
            {
                framed = true;
                CameraPose pose = rig.Pose;
                float unit = scale / FrontierRoot.PixelsAtOne;
                // on a phone up, to the middle of what the card leaves free
                if (portrait && FrontierMode.Now != Mode.Where) pose.Target += rig.Cam.transform.up * ((thing.y - 0.5f * (at.yMax + canvas.y - Head)) * unit * p.z);
                else if (portrait) pose.Target = FrontierPlaces.Lift(rig, pose, pick.World, 0.5f * (at.yMax - Head) * unit);
                else pose.Target += rig.Cam.transform.right * ((thing.x - canvas.x * 0.55f) * unit * p.z);
                Draw(rig, pose);
            }

            edge.enabled = thread.enabled = ends.enabled = ring.enabled = tie > 0;
            bool named = tie > 0 && ReferenceEquals(pick, FrontierPlaces.Called);
            if (named != called.enabled)
            {
                called.enabled = named;
                if (named) called.text = FrontierPlaces.CalledName;
            }

            if (tie <= 0) return;
            Vector2 from = portrait
                ? new Vector2(Mathf.Clamp(thing.x, at.xMin + 24, at.xMax - 24), at.yMax)
                : new Vector2(at.xMin, Mathf.Clamp(thing.y, Mathf.Min(at.yMin + 24, at.yMax - 26), at.yMax - 26));
            Vector2 to = thing - from;
            float length = to.magnitude - 9;
            // light on a dark edge, so it can be followed over bright ground too
            Quaternion turn = Quaternion.Euler(0, 0, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            // and across half the screen only its two ends are drawn
            float far = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(380, 720, length));
            Stretch(edge, from, length * tie, 12, turn, 0.7f * tie * (1 - far));
            Stretch(thread, from, length * tie, 5, turn, 0.75f * tie * (1 - far));
            Stretch(ends, from, length * tie, 5, turn, 0.75f * tie * far);
            Color c = FrontierUi.Bright;
            called.alpha = tie;
            if (named) called.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0), thing + new Vector2(0, 14), new Vector2(300, 24));
            c.a = tie;
            ring.color = c;
            ring.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), thing, ring.rectTransform.sizeDelta);
        }

        /// <summary>Flies to where the card leaves its thing free, and on a phone's map remembers the way back.</summary>
        void Draw(CameraRig rig, CameraPose pose)
        {
            // from far off a tall card would push the look past the last land, and the present would be left altogether
            Vector3 over = FrontierRoot.ToFrontier(pose.Target);
            over.x = Mathf.Clamp(over.x, -7.5f, 8.5f);
            over.z = Mathf.Clamp(over.z, -5.5f, 5.5f);
            pose.Target = FrontierRoot.ToWorld(over);
            CameraPose before = rig.Pose, after = FrontierRoot.Fly(rig, pose, 0.9f);
            if (!portrait || FrontierMode.Now != Mode.Where) return;
            if (down == null || !Still(before, up)) down = before;
            up = after;
        }

        /// <summary>
        /// On a phone a land stands wholly between its card and the head of the page. The map is moved no farther than that asks, and the
        /// camera steps back a little where the land is higher than what the card leaves free.
        /// </summary>
        void Uncover(CameraRig rig, float scale, Rect at)
        {
            if (!Ends(rig, scale, pick.Zone, out Vector3 south, out float lowest, out float highest)) return;
            float low = at.yMax + Clear, high = canvas.y - FrontierReadout.HeadFoot, middle = 0.5f * canvas.y;
            if (lowest >= low && highest <= high) return;
            float back = Mathf.Clamp((highest - lowest) / Mathf.Max(1, high - low), 1, StepBack);
            // from farther off everything draws toward the middle of the screen
            float shore = middle + (lowest - middle) / back, top = middle + (highest - middle) / back;
            // the foot first: what is under the card is not seen at all, while the head of the page is only words
            float by = shore < low ? low - shore : -Mathf.Clamp(top - high, 0, shore - low);
            if (back < 1.01f && Mathf.Abs(by) < 4) return;
            CameraPose pose = rig.Pose;
            pose.Distance *= back;
            pose.Target = FrontierPlaces.Lift(rig, pose, south, (shore + by - middle) * scale / FrontierRoot.PixelsAtOne);
            Draw(rig, pose);
        }

        /// <summary>How low and how high on the screen a land reaches (canvas units), and its lowest place in the world.</summary>
        bool Ends(CameraRig rig, float scale, int zone, out Vector3 south, out float lowest, out float highest)
        {
            const int places = 24;
            FrontierLand land = FrontierRoot.Land;
            south = default;
            lowest = float.MaxValue;
            highest = float.MinValue;
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                if (land.Tiles[i].Zone != zone) continue;
                float half = land.Tiles[i].half * land.Grow(i);
                for (int y = 0; y < places; y++)
                {
                    for (int x = 0; x < places; x++)
                    {
                        Vector2 m = half * new Vector2((x + 0.5f) / places * 2 - 1, (y + 0.5f) / places * 2 - 1);
                        if (land.Rank(i, m, false).y < 0) continue;
                        Vector3 world = FrontierRoot.ToWorld(land.Point(i, m)), p = rig.Cam.WorldToScreenPoint(world);
                        if (p.z <= 0) continue;
                        float on = p.y / Mathf.Max(scale, 1e-4f);
                        highest = Mathf.Max(highest, on);
                        if (on >= lowest) continue;
                        lowest = on;
                        south = world;
                    }
                }
            }

            return highest >= lowest;
        }

        /// <summary>
        /// How far right (canvas units, with the world in its place) a land reaches under the card; far to the left when nothing of it
        /// does, or when it runs on past the edge of the screen, where no step aside would free it (unless that counts too: <paramref name="beyond"/>).
        /// </summary>
        float East(CameraRig rig, float scale, int zone, Rect at, bool beyond)
        {
            const int places = 24;
            FrontierLand land = FrontierRoot.Land;
            float under = -1e5f, end = -1e5f;
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                if (land.Tiles[i].Zone != zone) continue;
                float half = land.Tiles[i].half * land.Grow(i);
                for (int y = 0; y < places; y++)
                {
                    for (int x = 0; x < places; x++)
                    {
                        Vector2 m = half * new Vector2((x + 0.5f) / places * 2 - 1, (y + 0.5f) / places * 2 - 1);
                        if (land.Rank(i, m, false).y < 0) continue;
                        Vector3 p = rig.Cam.WorldToScreenPoint(FrontierRoot.ToWorld(land.Point(i, m)));
                        if (p.z <= 0) continue;
                        Vector2 on = new Vector2(p.x, p.y) / Mathf.Max(scale, 1e-4f) + new Vector2(aside, 0);
                        end = Mathf.Max(end, on.x);
                        if (on.y > at.yMin - 14 && on.y < at.yMax) under = Mathf.Max(under, on.x);
                    }
                }
            }

            return beyond || end < canvas.x ? under : -1e5f;
        }

        /// <summary>Moves the world so far to the left of its place (0: back to it).</summary>
        void Aside(CameraRig rig, float scale, float to)
        {
            float by = to - aside;
            aside = to;
            if (Mathf.Abs(by) < 1) return;
            if (to == 0)
            {
                FrontierRoot.Return(rig, stood.Value, 0.9f);
                stood = null;
                return;
            }

            CameraPose pose = rig.Pose;
            stood ??= pose;
            pose.Target += rig.Cam.transform.right * (by * scale / FrontierRoot.PixelsAtOne * pose.Distance);
            asideAt = FrontierRoot.Fly(rig, pose, 0.9f);
        }

        /// <summary>One still looks from about where the world was moved, or is on the way there.</summary>
        bool Stays(CameraRig rig) => (rig.Pose.Target - asideAt.Target).magnitude < 0.35f * rig.Pose.Distance && Mathf.Abs(Mathf.Log(rig.Pose.Distance / asideAt.Distance)) < 0.3f;

        /// <summary>The map has stepped aside for a card: where it stood before, and where the step ends. Null: it has not.</summary>
        CameraPose? stood;

        CameraPose asideAt;

        /// <summary>On a phone the map is drawn up over a card: where it stood before, and where that flight ends. Null: it was not.</summary>
        CameraPose? down;

        CameraPose up;

        /// <summary>
        /// The card is gone: the map goes back to where it stood, unless the viewer has moved it since. Only on the map: the Tree and
        /// "What next" have places of their own, and from there one comes back to the moved map first.
        /// </summary>
        void Back(CameraRig rig, ref CameraPose? was, in CameraPose moved)
        {
            if (FrontierMode.Now != Mode.Where || rig.Flying) return;
            if (Still(rig.Pose, moved)) FrontierRoot.Return(rig, was.Value, 0.9f);
            was = null;
        }

        static bool Still(in CameraPose a, in CameraPose b) =>
            (a.Target - b.Target).magnitude < 0.05f * b.Distance && Mathf.Abs(Mathf.Log(a.Distance / b.Distance)) < 0.05f
            && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, b.Yaw)) < 2 && Mathf.Abs(a.Pitch - b.Pitch) < 2;

        static void Stretch(Image line, Vector2 from, float length, float thick, Quaternion turn, float alpha)
        {
            Color c = line.color;
            c.a = alpha;
            line.color = c;
            line.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), from, new Vector2(Mathf.Max(0, length), thick));
            line.rectTransform.localRotation = turn;
        }
    }

    /// <summary>
    /// A land's card under the Attention lens, for as long as no part writes one of its own: the people of this land whom most
    /// others watch, out of the famous the search knows.
    /// </summary>
    internal static class FrontierWatched
    {
        const int Most = 5;

        public static Card Card(Pick pick)
        {
            if (pick.Kind != "zone" || FrontierState.Lens != Lens.Attention || !FrontierSearchables.Lists.TryGetValue("famous", out Func<IEnumerable<Pick>> famous)) return null;
            List<Pick> here = new List<Pick>();
            int all = 0;
            foreach (Pick p in famous())
            {
                all++;
                if (p.Zone == pick.Zone) here.Add(p);
            }

            if (all == 0) return null;
            Card card = new Card { Title = pick.Name, Subtitle = "Its most watched people today, by followers", Accent = FrontierLaw.Attention };
            if (here.Count == 0)
            {
                card.Text = "None of the " + all + " most watched people belongs here.";
                return card;
            }

            here.Sort((a, b) => b.Steps.CompareTo(a.Steps));
            double first = Followers(here[0]), people = FrontierRoot.Land.Population(pick.Zone, FrontierState.Today) * 1000;
            double each = people / first;
            card.Text = here[0].Name + (each < 0.8 ? " has more followers than this land has people." :
                each <= 1.25 ? " has about as many followers as this land has people." :
                " has one follower for every " + each.ToString(each < 2.5 ? "0.0" : "0", CultureInfo.InvariantCulture) + " people here.");
            for (int i = 0; i < Mathf.Min(Most, here.Count); i++)
                card.Row(here[i].Name, FrontierLaw.Short(Followers(here[i]), 3), (float)(Followers(here[i]) / first), FrontierLaw.Attention);
            card.Source = FrontierCards.For(here[0])?.Source;
            return card.Button("Meet " + here[0].Name, () => FrontierPlaces.Meet(here[0]));
        }

        /// <summary>A star hangs at the height of its followers.</summary>
        static double Followers(Pick star) => Math.Pow(10, star.Steps) - 1;
    }
}
