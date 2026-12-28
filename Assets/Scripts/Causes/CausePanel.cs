using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The card of a turning point, at the right edge: what it was, why it happened and what it made possible, each cause and
    /// effect with how it worked and how much hung on it. Under it the walk along the chain: "Why?" steps to the cause, "And
    /// then?" to the effect, the lens opens around every stop and the links taken stay lit, so whoever starts at now
    /// ("Why are you here?" in the overview) draws the line from themselves to the Big Bang.
    /// </summary>
    public sealed class CausePanel : GraphModule
    {
        /// <summary>Between the HUD and its tooltip.</summary>
        const int CanvasOrder = 41;

        const float LandscapeWidth = 380f, StepHeight = 50f, Pad = 16f, RowPad = 10f, RowInset = 6f;

        /// <summary>Foot of the walk's buttons over the bottom edge (canvas units): above the views' bar; in portrait the card is a sheet over it.</summary>
        const float LandscapeFoot = 102f, PortraitFoot = 18f;

        /// <summary>Most rows of a card: now has seven causes, and one way on.</summary>
        const int MaxRows = 10;

        const string ViewPrefix = "cause:";

        /// <summary>The card's last line; while the pointer is on a row it names the row's source instead.</summary>
        const string Judgment = "How much hung on it, and the laws: judged by an AI";

        /// <summary>The same where the card names no law.</summary>
        const string JudgedNeed = "How much hung on it: judged by an AI";

        /// <summary>The clock's middle carries the name of the turning point reached if it stands this high on screen (canvas units).</summary>
        const float MiddleFoot = 190f;

        /// <summary>Seconds a step of the walk takes, a flight from a view of another kind, and a button is held before the walk goes on by itself.</summary>
        const float StepSeconds = 1.25f, OpenSeconds = 2.4f, HoldSeconds = 0.55f;

        /// <summary>One cause or effect in the card.</summary>
        sealed class Row
        {
            public RectTransform Rect;
            public Image Dot;
            public TextMeshProUGUI Name, Without, How;
            public CauseLink Link;
            public TurningPoint To;

            /// <summary>The law of the book at work between the two, the words that lead to its card, and the law the pointer rests on: the row may
            /// be given another one meanwhile.</summary>
            public Law Law, Pointed;
            public Button AtWork;
            public TextMeshProUGUI AtWorkName;
        }

        GraphRoot root;
        CausesLayer layer;
        Canvas canvas;
        RectTransform card, walk, start, caption, captionRoom;
        Image tier;
        TextMeshProUGUI title, date, blurb, why, then, nobody, judged, backTo, onTo, backLabel;
        HoldRelay back, on;
        TextMeshProUGUI captionText, startText, startWay;
        Vector2 middleRow;
        Image startRim;
        UiFade cardFade, walkFade, startFade, captionFade;
        TurningPoint captionOf;
        bool captionDated;
        Canvas people;
        ViewPreset from;
        readonly List<Row> rows = new List<Row>();
        readonly HashSet<string> told = new HashSet<string>(StringComparer.Ordinal);
        float width = LandscapeWidth, held;
        int layoutVersion = -1;
        bool own, judgedLaw, linked;

        public override int Order => 60;

        /// <summary>True while the card is open.</summary>
        public bool Open => layer != null && layer.Selected != null;

        /// <summary>A law's card stands in this one's place: the turning point stays chosen and this card waits behind it.</summary>
        static bool Behind => LawCard.Current != null && LawCard.Current.Open;

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Causes", CanvasOrder, transform);
            card = HudKit.FramedPanel(canvas.transform, "Card", 1, true);
            tier = UiFactory.Panel(card, "Tier", Color.white, false);
            tier.pixelsPerUnitMultiplier = 3f;
            title = HudKit.Line(card, "Name", "", 22, GraphStyle.Text);
            date = HudKit.Line(card, "Date", "", 14, GraphStyle.TextDim);
            blurb = UiFactory.Text(card, "Blurb", "", 15, GraphStyle.Text);
            why = HudKit.Line(card, "Why", "Why?", 17, GraphStyle.Text, FontStyles.Bold);
            then = HudKit.Line(card, "Then", "And then?", 17, GraphStyle.Text, FontStyles.Bold);
            nobody = HudKit.Line(card, "Nobody", "", 15, GraphStyle.TextDim);
            judged = HudKit.Line(card, "Judged", Judgment, 14, GraphStyle.TextDim);
            for (int i = 0; i < MaxRows; i++) rows.Add(BuildRow());
            Button close = HudKit.Button(card, "Close", "\u00D7", 18, Dismiss);
            ((RectTransform)close.transform).Place(Vector2.one, Vector2.one, new Vector2(-10, -10), new Vector2(28, 28));

            walk = UiFactory.Rect(canvas.transform, "Walk");
            back = BuildStep("Back", "\u25C4  Why?", TextAlignmentOptions.TopLeft, () => Step(true), out backLabel, out backTo);
            on = BuildStep("On", "And then?  \u25BA", TextAlignmentOptions.TopRight, () => Step(false), out _, out onTo);

            caption = UiFactory.Panel(canvas.transform, "Light", new Color(0.008f, 0.009f, 0.013f, 0.88f), false).rectTransform;
            captionText = HudKit.Line(caption, "Name", "", 16, GraphStyle.Text, FontStyles.Normal, TextAlignmentOptions.Center);
            captionText.rectTransform.Fill();
            captionFade = new UiFade(caption.gameObject, 0, 6f, false);
            captionRoom = UiFactory.Rect(canvas.transform, "Light's room");
            captionRoom.gameObject.SetActive(false);
            LabelSystem.KeepClear(captionRoom);
            SmokeChecks.Register("first glance", FirstGlance.Check);

            start = HudKit.FramedPanel(canvas.transform, "Start", 0.94f);
            startRim = start.GetComponent<Image>();
            Button go = HudKit.Button(start, "Go", "Why are you here?", 17, StartWalk);
            ((Image)go.targetGraphic).color = new Color(1, 1, 1, 0.012f);
            ((RectTransform)go.transform).Fill(1, 1, 1, 1);
            startText = go.GetComponentInChildren<TextMeshProUGUI>();
            startWay = HudKit.Line(start, "Way", "", 14, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Bottom);
            startWay.rectTransform.Fill(0, 8, 0, 0);
            start.Place(Vector2.zero, new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            Way();

            cardFade = new UiFade(card.gameObject, 0, 6f, true);
            walkFade = new UiFade(walk.gameObject, 0, 6f, true);
            startFade = new UiFade(start.gameObject, 0, 3f, true);
            LabelSystem.KeepClear(card);
            LabelSystem.KeepClear(walk);
            LabelSystem.KeepClear(start);
            root.FocusChanged += OnFocusChanged;
            // "cause=<turning point>": its card as a walk opens it; "cause=none" closes it
            Frontier.FrontierShots.Setting("cause", v =>
            {
                if (layer == null) return;
                if (v == "none") Close();
                else if (layer.Web.Points.Find(p => p.Id == v) is TurningPoint p) Go(p, null);
                else Debug.LogError($"[Why] no turning point is called '{v}'");
            });
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            layer = CausesLayer.Current;
            if (layer != null) layer.SelectedChanged += OnSelected;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (root != null) root.FocusChanged -= OnFocusChanged;
            if (layer != null) layer.SelectedChanged -= OnSelected;
        }

        Row BuildRow()
        {
            Row row = new Row();
            Button b = HudKit.Button(card, "Row", "", 14, () => Take(row));
            Image fill = (Image)b.targetGraphic;
            fill.color = new Color(1, 1, 1, 0.009f);
            row.Rect = (RectTransform)b.transform;
            row.Dot = UiFactory.Panel(row.Rect, "Dot", Color.white, false);
            row.Dot.pixelsPerUnitMultiplier = 4f;
            HudKit.PlaceTopLeft(row.Dot.rectTransform, RowPad, 12, new Vector2(8, 8));
            row.Name = HudKit.Line(row.Rect, "Name", "", 15, GraphStyle.Text);
            row.Without = HudKit.Line(row.Rect, "Without", "", 14, GraphStyle.TextDim);
            row.How = UiFactory.Text(row.Rect, "How", "", 14, new Color(0.8f, 0.82f, 0.86f));
            row.How.lineSpacing = 3;
            b.gameObject.AddComponent<HoverRelay>().Changed = inside =>
            {
                if (layer == null) return;
                if (inside) layer.Pointed = row.Link;
                else if (layer.Pointed == row.Link) layer.Pointed = null;
                judged.text = layer.Pointed != null ? "Source: " + layer.Pointed.Reference : Footer;
            };

            // under how it came about: the law of the book at work there, a way to its card
            row.AtWork = HudKit.Button(row.Rect, "At work", "", 14, () => LawDesk.Show(row.Law));
            Image ground = (Image)row.AtWork.targetGraphic;
            ground.color = new Color(1, 1, 1, 0.012f);
            row.AtWorkName = row.AtWork.GetComponentInChildren<TextMeshProUGUI>();
            row.AtWorkName.alignment = TextAlignmentOptions.TopLeft;
            row.AtWorkName.textWrappingMode = TextWrappingModes.Normal;
            row.AtWorkName.rectTransform.Fill(5, 0, 5, 2);
            row.AtWork.gameObject.AddComponent<HoverRelay>().Changed = inside =>
            {
                if (!inside) LawDesk.Unpoint(row.Pointed);
                row.Pointed = inside ? row.Law : null;
                if (inside) LawDesk.Point(row.Pointed);
            };
            return row;
        }

        HoldRelay BuildStep(string name, string label, TextAlignmentOptions align, Action step, out TextMeshProUGUI head, out TextMeshProUGUI to)
        {
            RectTransform frame = HudKit.FramedPanel(walk, name, 1);
            Button b = HudKit.Button(frame, "Button", "", 16, null);
            ((Image)b.targetGraphic).color = new Color(1, 1, 1, 0.022f);
            RectTransform r = ((RectTransform)b.transform).Fill(1, 1, 1, 1);
            head = HudKit.Line(r, "Label", label, 17, GraphStyle.Text, FontStyles.Normal, align);
            head.rectTransform.Fill(14, 0, 14, 5);
            to = HudKit.Line(r, "To", "", 14, GraphStyle.TextDim, FontStyles.Normal, align);
            to.rectTransform.Fill(14, 0, 14, 26);
            to.overflowMode = TextOverflowModes.Ellipsis;
            HoldRelay hold = b.gameObject.AddComponent<HoldRelay>();
            hold.Pressed = step;
            return hold;
        }

        // ------------------------------------------------------------------ the card

        void OnSelected(TurningPoint p)
        {
            layer.Pointed = null;
            ShowPeople(p == null);
            if (p == null)
            {
                Way();
                return;
            }

            Fill(p);
            judged.text = Footer;
            if (!own) Fly(p); // a click in the graph
        }

        /// <summary>The list of the people alive stands at the same edge: it steps aside while the card is open.</summary>
        void ShowPeople(bool show)
        {
            if (people == null)
            {
                foreach (Canvas c in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (c.name == "FigureTracker") people = c;
                }
            }

            if (people != null) people.enabled = show;
        }

        /// <summary>Says what the screen has room for: everything, else no laws, else only the strongest links' sentences, else names alone.</summary>
        void Fill(TurningPoint p)
        {
            Color hue = GraphStyle.Level(p.Level);
            tier.color = hue;
            title.text = p.Name;
            date.text = p.When;
            blurb.text = p.Blurb;
            float room = ScreenLayout.IsPortrait ? 0.5f * UiFactory.CanvasSize.y : UiFactory.CanvasSize.y - Foot - StepHeight - HudKit.Gap - 70f;
            for (int say = 0; say < 4; say++)
            {
                if (Lay(p, say) <= room) break;
            }

            judged.text = Footer;

            CauseLink b = p.Back, a = p.Ahead;
            backLabel.text = b != null ? "\u25C4  Why?" : "\u25C4  The whole way";
            backTo.text = b != null ? b.From.Name : "Big Bang to now";
            onTo.text = a != null ? a.To.Name : "What may happen next";
        }

        float Lay(TurningPoint p, int say)
        {
            float inner = width - 2 * Pad, y = Pad;
            HudKit.PlaceTopLeft(tier.rectTransform, Pad, y + 8, new Vector2(12, 12));
            HudKit.PlaceTopLeft(title.rectTransform, Pad + 22, y - 1, new Vector2(inner - 60, 30));
            y += 30;
            HudKit.PlaceTopLeft(date.rectTransform, Pad + 22, y, new Vector2(inner - 22, 20));
            y += 24;
            float tall = HudKit.Measure(blurb, blurb.text, inner).y;
            HudKit.PlaceTopLeft(blurb.rectTransform, Pad, y, new Vector2(inner, tall));
            y += tall + 14;

            int next = 0;
            judgedLaw = false;
            HudKit.PlaceTopLeft(why.rectTransform, Pad, y, new Vector2(inner, 24));
            y += 27;
            // where the card leads to a law of the book, the lines that only name one in words keep silent: they look like links
            LawBook book = LawDesk.Book;
            linked = false;
            if (book != null)
            {
                foreach (CauseLink l in p.Causes) linked |= book.Between(l.From.Id, l.To.Id) != null;
                foreach (CauseLink l in p.Effects) linked |= book.Between(l.From.Id, l.To.Id) != null;
            }

            told.Clear();
            foreach (CauseLink l in p.Causes) y = Place(next++, y, l, l.From, "without it: ", say, l == p.Causes[0]);
            nobody.gameObject.SetActive(p.Causes.Count == 0);
            if (p.Causes.Count == 0)
            {
                // only the first of all has none; the others' are missing from the data
                nobody.text = p == layer.Web.First ? "Nobody knows." : "Its cause is not traced here.";
                HudKit.PlaceTopLeft(nobody.rectTransform, Pad, y, new Vector2(inner, 22));
                y += 26;
            }

            y += 10;
            HudKit.PlaceTopLeft(then.rectTransform, Pad, y, new Vector2(inner, 24));
            y += 27;
            told.Clear();
            foreach (CauseLink l in p.Effects) y = Place(next++, y, l, l.To, "without this: ", say, l == p.Effects[0]);
            if (p.Effects.Count == 0) y = Place(next++, y, null, null, "", say, true);
            for (int i = next; i < rows.Count; i++) rows[i].Rect.gameObject.SetActive(false);

            HudKit.PlaceTopLeft(judged.rectTransform, Pad, y + 4, new Vector2(inner, 20));
            y += 24 + Pad - 6;

            // in portrait one sheet with the buttons on its foot, else the card over them
            bool sheet = ScreenLayout.IsPortrait;
            card.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin, sheet ? Foot - RowInset : Foot + StepHeight + HudKit.Gap),
                new Vector2(width, sheet ? y + StepHeight + RowInset : y));
            return y;
        }

        /// <summary>One row at a height; returns the height below it. A row without a link is the way on from now.</summary>
        float Place(int index, float y, CauseLink l, TurningPoint to, string without, int say, bool strongest)
        {
            if (index >= rows.Count) return y;
            Row row = rows[index];
            row.Link = l;
            row.To = to;
            row.Rect.gameObject.SetActive(true);
            float inner = width - 2 * RowInset, text = inner - 2 * RowPad;
            GraphLevel level = to != null ? to.Level : GraphLevel.Humans;
            row.Dot.color = GraphStyle.Level(level);
            row.Name.text = to != null ? to.Name : "Everyone alive now";
            HudKit.PlaceTopLeft(row.Name.rectTransform, RowPad + 16, 6, new Vector2(text - 16, 20));
            row.Without.text = l != null && l.Judged ? without + l.Without : "";
            float side = HudKit.Measure(row.Without, row.Without.text).x;
            HudKit.PlaceTopLeft(row.Without.rectTransform, inner - RowPad - side, 7, new Vector2(side, 20));

            float tall = 28;
            Law law = l == null ? null : LawDesk.Book?.Between(l.From.Id, l.To.Id);
            if (row.Pointed != null && row.Pointed != law)
            {
                LawDesk.Unpoint(row.Pointed);
                row.Pointed = null;
            }

            row.Law = law;
            string how = l == null ? "What they own, and what may follow." : l.How;
            bool said = say < 2 || say == 2 && strongest;
            row.How.gameObject.SetActive(said);
            if (said)
            {
                // a law once a list: seven rows of the same one say nothing
                if (l != null && l.Law != null && !linked && say == 0 && told.Add(l.Law) && (judgedLaw = true)) how += "\n<color=#" + UiFactory.Hex(Color.Lerp(GraphStyle.TextDim, GraphStyle.Level(l.LawLevel), 0.3f)) + ">" + l.Law + "</color>";
                row.How.text = how;
                float lines = HudKit.Measure(row.How, how, text).y;
                HudKit.PlaceTopLeft(row.How.rectTransform, RowPad, 28, new Vector2(text, lines));
                tall = 28 + lines + 7;
            }

            // that a law was at work here was judged by an AI too
            judgedLaw |= row.Law != null;
            row.AtWork.gameObject.SetActive(row.Law != null);
            if (row.Law != null)
            {
                row.AtWorkName.text = "At work here: <color=#" + UiFactory.Hex(LawUi.Ink(row.Law.Level)) + ">" + LawUi.Rich(row.Law.name) + "\u00A0\u203A</color>";
                row.AtWorkName.color = GraphStyle.TextDim;
                float wide = HudKit.Measure(row.AtWorkName, row.AtWorkName.text, text).x, high = HudKit.Measure(row.AtWorkName, row.AtWorkName.text, text).y;
                float at = tall - (said ? 4 : 2);
                HudKit.PlaceTopLeft((RectTransform)row.AtWork.transform, RowPad - 5, at, new Vector2(wide + 11, high + 4));
                tall = at + high + 7;
            }

            HudKit.PlaceTopLeft(row.Rect, RowInset, y, new Vector2(inner, tall));
            return y + tall + 4;
        }

        string Footer => judgedLaw ? Judgment : JudgedNeed;

        /// <summary>Whether a rect on screen (pixels) meets what this has standing: the card, its buttons, the start, the note.</summary>
        public bool Covers(Rect r) => Meets(card, r) || Meets(walk, r) || Meets(start, r) || Meets(caption, r);

        static readonly Vector3[] corners = new Vector3[4];

        public static CausePanel Current { get; private set; }

        static bool Meets(RectTransform t, Rect r)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return false;
            t.GetWorldCorners(corners);
            return r.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }

        static float Foot
        {
            get
            {
                if (!ScreenLayout.IsPortrait) return LandscapeFoot;
                HudKit.SafeInsets(UiFactory.CanvasScale, out float safe, out float _);
                return PortraitFoot + safe;
            }
        }

        static float Margin => ScreenLayout.IsPortrait ? 8f : HudKit.Margin;

        void Layout()
        {
            layoutVersion = ScreenLayout.Version;
            width = ScreenLayout.IsPortrait ? UiFactory.CanvasSize.x - 2 * Margin : LandscapeWidth;
            float inset = ScreenLayout.IsPortrait ? RowInset : 0;
            walk.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-Margin - inset, Foot), new Vector2(width - 2 * inset, StepHeight));
            float half = (width - 2 * inset - HudKit.Gap) * 0.5f;
            ((RectTransform)back.transform.parent).Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(half, StepHeight));
            ((RectTransform)on.transform.parent).Place(new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(half, StepHeight));
            if (Open) Fill(layer.Selected);
        }

        /// <summary>Closes the card; the links walked go dark with it.</summary>
        void Close()
        {
            if (layer == null) return;
            layer.Walked.Clear();
            layer.Select(null);
            Way();
            layer.Refresh();
        }

        /// <summary>Closed by hand: back to the view the card was opened in.</summary>
        void Dismiss()
        {
            Close();
            if (from != null && Near) root.Focus(from, OpenSeconds);
        }

        /// <summary>True while the view is a lens of this card.</summary>
        bool Near => root.CurrentPreset != null && root.CurrentPreset.Id.StartsWith(ViewPrefix, StringComparison.Ordinal);

        // ------------------------------------------------------------------ the walk

        void StartWalk()
        {
            if (layer == null) return;
            layer.Walked.Clear();
            layer.WholeWalked = false;
            Go(layer.Web.Now, null);
        }

        /// <summary>A row was clicked: along its link, or on from now.</summary>
        void Take(Row row)
        {
            if (row.To != null) Go(row.To, row.Link);
            else Ahead();
        }

        void Step(bool towardCause)
        {
            HudKit.ReleaseSelection();
            TurningPoint p = layer != null ? layer.Selected : null;
            if (p == null) return;
            CauseLink l = towardCause ? p.Back : p.Ahead;
            if (l != null) Go(towardCause ? l.From : l.To, l);
            else if (towardCause) Leave("overview");
            else Ahead();
        }

        /// <summary>On from now: the present and its possible futures.</summary>
        void Ahead() => Leave("frontier");

        /// <summary>To another view, the walked line still lit.</summary>
        void Leave(string view)
        {
            layer.Select(null);
            root.Focus(view, OpenSeconds);
        }

        /// <summary>Once a walk has drawn the line from now to the Big Bang, the button in the overview says how long it is.</summary>
        void Way()
        {
            int links = 0;
            for (TurningPoint p = layer != null ? layer.Web.Now : null; p != null && p != layer.Web.First; links++)
            {
                CauseLink walked = null;
                foreach (CauseLink l in p.Causes)
                {
                    if (walked == null && layer.Walked.Contains(l)) walked = l;
                }

                p = walked?.From;
                if (p == null) links = -1;
            }

            if (layer != null) layer.WholeWalked = links == layer.Web.Chain.Count - 1;
            startWay.text = links > 0 ? links + " links from you to the Big Bang" : "";
            float wide = Mathf.Max(HudKit.Measure(startText, startText.text).x, HudKit.Measure(startWay, startWay.text).x);
            startText.rectTransform.Fill(0, links > 0 ? 18 : 0, 0, 0);
            start.sizeDelta = new Vector2(Mathf.Round(wide) + 40, links > 0 ? 58 : 38);
        }

        void Go(TurningPoint p, CauseLink by)
        {
            if (by != null) layer.Walked.Add(by);
            own = true;
            layer.Select(p);
            own = false;
            layer.Refresh();
            Fly(p);
        }

        void Fly(TurningPoint p)
        {
            bool near = Near;
            if (!near) from = root.CurrentPreset;
            layer.LensFoot = ScreenLayout.IsPortrait ? card.anchoredPosition.y + card.sizeDelta.y + 8 : LensFootLandscape;
            own = true;
            root.Focus(Lens(p), near ? StepSeconds : OpenSeconds);
            own = false;
        }

        /// <summary>A view chosen elsewhere closes the card; what was walked stays lit in it.</summary>
        void OnFocusChanged(ViewPreset preset)
        {
            if (!own && Open) layer.Select(null);
        }

        // ------------------------------------------------------------------ the lens

        /// <summary>
        /// The view of one stop: time is stretched so that all its causes stand left of it and all its effects right of it, as
        /// far apart on screen as there is room, whether years or billions of years lie between, with the emphasis and tilt of
        /// the view that shows its time. The axis runs across the middle, left of the card, over the room the arcs hang in; in
        /// portrait across the upper part, over the card.
        /// </summary>
        ViewPreset Lens(TurningPoint p)
        {
            ViewPreset like = ViewPresets.Get(Like(p.YearsAgo));
            bool portrait = ScreenLayout.IsPortrait;
            float distance = !portrait && like.ScreenDistance > 0 ? like.ScreenDistance : like.Distance;
            float pitch = Mathf.Clamp(like.Pitch, 50, 58);
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), aspect = ScreenLayout.Aspect;
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), cos = Mathf.Cos(pitch * Mathf.Deg2Rad);

            // the target stands this far up the ground from the axis for the axis to run at AxisY; the axis is then this deep
            float below = portrait ? PortraitAxisY : AxisY, up = below * tan * distance / (sin + below * tan * cos), deep = distance - up * cos;
            Vector2 canvas = UiFactory.CanvasSize;
            float unit = canvas.y * 0.5f / (deep * tan); // canvas units per world unit along the axis

            // the stretch of time: from its oldest cause to its latest effect; those of the same instant tell no distance, so
            // there the next on the chain that stands apart does
            double at = p.YearsAgo, old = at, late = at;
            foreach (CauseLink l in p.Causes) old = Math.Max(old, l.From.YearsAgo);
            foreach (CauseLink l in p.Effects) late = Math.Min(late, l.To.YearsAgo);
            if (old - at < 1e-3 * at) old = Apart(p, true)?.YearsAgo ?? at;
            if (at - late < 1e-3 * at) late = Apart(p, false)?.YearsAgo ?? at;

            // time stretched so that the stop stands in the middle of it, as far as a scale between linear and logarithmic can
            double range = old - late, offset, over = at * at - old * late, under = old + late - 2 * at;
            if (late >= at) offset = 0.45 * old;
            else if (old <= at || under <= 0) offset = over > 0 ? 3 * range : 0;
            else offset = Math.Min(over / under, 3 * range);
            offset = Math.Max(offset, 0.5 + 1e-3 * at);
            double whole = Math.Log((old + offset) / (late + offset));
            float left = portrait ? 80f : 200f, right = canvas.x - (portrait ? 80f : 550f);
            float k = (float)((right - left) / unit / Math.Max(whole, 1e-6));
            float x = left + (float)(Math.Log((old + offset) / (at + offset)) / whole) * (right - left);
            double yaOld = Math.Min((at + offset) * Math.Exp((x + 60) / unit / k) - offset, DeepTime.AgeU);
            double yaNew = Math.Max((at + offset) * Math.Exp(-(canvas.x - x + 60) / unit / k) - offset, 0);
            ViewPreset lens = new ViewPreset
            {
                Id = ViewPrefix + p.Id, Title = "Why are you here?", Subtitle = Progress(p),
                YaOld = yaOld, YaNew = yaNew, LogOffset = offset,
                Length = (float)(k * Math.Log((yaOld + offset) / (yaNew + offset))),
                RhoScale = like.RhoScale, YScale = like.YScale, StrataEmphasis = like.StrataEmphasis, MatterEmphasis = like.MatterEmphasis,
                TargetRho = like.TargetRho, TargetY = like.TargetY, Pitch = pitch, Distance = distance, PortraitWidth = 0.1f
            };
            WarpState w = lens.Warp();
            float u = Mathf.Max(p.Arc, DeepTime.NowArc);
            Vector3 outward = GraphWarp.NormalAt(u, w);
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            float across = -(2 * x / canvas.x - 1) * deep * tan * aspect;
            lens.FixedYaw = yaw;
            lens.FixedTarget = GraphWarp.ToWorld(u, 0, 0, w) + outward * up + Quaternion.Euler(0, yaw, 0) * Vector3.right * across;
            return lens;
        }

        /// <summary>How far below the middle the axis runs (of half the screen's height); in portrait it runs above it.</summary>
        const float AxisY = 0.1f, PortraitAxisY = -0.56f;

        /// <summary>What the arcs keep clear at the foot of a lens (canvas units): the views' bar.</summary>
        const float LensFootLandscape = 132f;

        /// <summary>The nearest point back (or ahead) on the chain that stands apart from this one in time at all.</summary>
        static TurningPoint Apart(TurningPoint p, bool towardCause)
        {
            TurningPoint q = p;
            while (true)
            {
                CauseLink l = towardCause ? q.Back : q.Ahead;
                if (l == null) return q == p || Math.Abs(q.YearsAgo - p.YearsAgo) < 1e-3 * p.YearsAgo ? null : q;
                q = towardCause ? l.From : l.To;
                if (Math.Abs(q.YearsAgo - p.YearsAgo) >= 1e-3 * p.YearsAgo) return q;
            }
        }

        /// <summary>The view that shows this time.</summary>
        static string Like(double yearsAgo) =>
            yearsAgo > 4.6e9 ? "cosmos" : yearsAgo > 3.8e9 ? "earth" : yearsAgo > 2.4e8 ? "complex_life" : yearsAgo > 1e7 ? "mammals"
            : yearsAgo > 3.1e5 ? "hominins" : yearsAgo > 6000 ? "prehistory" : yearsAgo > 260 ? "civilizations" : "modern";

        string Progress(TurningPoint p)
        {
            if (p == layer.Web.Now) return "What led to this moment";
            if (p == layer.Web.First) return "Where the chain begins";
            int steps = p.Step >= 0 ? layer.Web.Chain.Count - 1 - p.Step : 0;
            return steps == 0 ? "Beside the main chain" : steps == 1 ? "One step back from now" : steps + " steps back from now";
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (layer == null || !root.IsLoaded) return;
            bool turned = layoutVersion >= 0 && layoutVersion != ScreenLayout.Version;
            if (layoutVersion != ScreenLayout.Version) Layout();
            if (turned && Open && Near) Fly(layer.Selected);
            if (root.TourActive && (Open || layer.Walked.Count > 0)) Close();

            float dt = GraphTime.Delta;
            bool here = layer.Shown > 0.5f;
            cardFade.Show(Open && here && !Behind);
            walkFade.Show(Open && here && !Behind);
            // (at a stop among the sizes its place, the present, is out of the picture: it would hang cut off at the edge)
            startFade.Show(!Open && here && !root.Rig.Flying && !Why.Matter.SpaceStop.Here && root.CurrentPreset != null && root.CurrentPreset.Id == "overview");
            cardFade.Tick(dt);
            walkFade.Tick(dt);
            startFade.Tick(dt);
            if (startFade.Alpha > 0)
            {
                // before now, on the empty inside: under it the streams run on into the lands; on a wide screen past the dates
                Vector2 now = layer.ScreenOf(layer.Web.Now) / UiFactory.CanvasScale;
                bool upright = ScreenLayout.IsPortrait;
                start.pivot = new Vector2(1, upright ? 0 : 0.5f);
                start.anchoredPosition = new Vector2(Mathf.Round(now.x - (upright ? 12 : 58)), Mathf.Round(now.y + (upright ? 6 : 0)));

                // its rim lights up when the light on the chain arrives at now
                float arrived = layer.LightOn == layer.Web.Now ? Mathf.Clamp01(1 - layer.LightAway) : 0;
                startRim.color = new Color(1, 1, 1, Mathf.Lerp(0.16f, 0.95f, arrived * arrived));
            }

            Caption(dt, here);

            if (Open && here && !Behind) Keys(dt);
        }

        /// <summary>
        /// Where the whole clock shows, the light on the chain says what it has reached, one name at a time: in the middle of the
        /// clock's face, like the date on a watch, and beside the branch once it runs there. A turning point under the pointer is
        /// named there with its date. In the unrolled views the names stand under the axis already.
        /// </summary>
        void Caption(float dt, bool here)
        {
            TurningPoint touched = layer.Hovered, p = touched ?? layer.LightOn;
            // (in "Everything" "The present" says it already, and a stop among the sizes is about size alone)
            bool show = here && !Open && p != null && (touched != null || !Why.Matter.SpaceStop.Here) && !(touched == null && p == layer.Web.Now && (FirstGlance.Held || root.CurrentPreset != null && root.CurrentPreset.Id == "overview")) && GraphWarp.Current.Unroll < 0.02f && !root.Rig.Flying && (touched != null || layer.LightAway < 0.86f);
            if (show && (p != captionOf || captionDated != (touched != null)))
            {
                captionOf = p;
                captionDated = touched != null;
                captionText.text = OnClock(p) ? CausesLayer.Wrap(p.Name, 12) : p.Name;
                if (captionDated && p.YearsAgo > 0) captionText.text += "\n<size=14><color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">" + p.When + "</color></size>";
                captionText.color = Color.Lerp(Color.white, GraphStyle.Level(p.Level), 0.25f);
                captionText.fontSize = OnClock(p) ? 14 : 16; // on the clock it stands between dates
                caption.sizeDelta = HudKit.Measure(captionText, captionText.text) + (OnClock(p) ? new Vector2(6, 4) : new Vector2(14, 6));
            }

            // under the pointer the labels around make room for it; for the light that passes they stay where they are, but on an
            // upright screen, where a name is as wide as the clock's face, no date ever stands in the row across its middle
            Vector2 middle = (Vector2)root.Rig.Cam.WorldToScreenPoint(Vector3.zero) / UiFactory.CanvasScale;
            bool face = middle.y > MiddleFoot, asked = show && captionDated;
            // (in "Everything" at rest the note finds itself a free place instead: none is held for it)
            bool row = !asked && face && !FirstGlance.Held && ScreenLayout.IsPortrait && here && !Open && GraphWarp.Current.Unroll < 0.02f && !root.Rig.Flying;
            if (captionRoom.gameObject.activeSelf != (asked || row)) captionRoom.gameObject.SetActive(asked || row);
            if (row) captionRoom.Place(Vector2.zero, new Vector2(0.5f, 0.5f), middle, MiddleRow());
            captionFade.Show(show);
            captionFade.Tick(dt);
            FirstGlance.Note = default;
            if (captionFade.Alpha <= 0 || captionOf == null) return;
            caption.anchorMin = caption.anchorMax = Vector2.zero;
            if (FirstGlance.Held && !asked)
            {
                // on the first picture the note stands right at the point of the line it speaks of, on the inside: in the middle of
                // the clock it read as if it had happened at the Big Bang
                Vector2 toward = OnClock(captionOf) ? layer.InsideOnScreen(captionOf) : Vector2.left;
                float most = Mathf.Max(Mathf.Abs(toward.x), Mathf.Abs(toward.y), 1e-3f);
                caption.pivot = new Vector2(0.5f - 0.5f * toward.x / most, 0.5f - 0.5f * toward.y / most);
                caption.anchoredPosition = layer.ScreenOf(captionOf) / UiFactory.CanvasScale + toward * 14f;
            }
            else if (OnClock(captionOf) && face)
            {
                caption.pivot = new Vector2(0.5f, 0.5f);
                caption.anchoredPosition = middle;
            }
            else if (OnClock(captionOf))
            {
                // a view close to the ring, the clock's middle under the bar: at the light, on the inside, past the dates
                Vector2 toward = layer.InsideOnScreen(captionOf);
                float most = Mathf.Max(Mathf.Abs(toward.x), Mathf.Abs(toward.y), 1e-3f);
                caption.pivot = new Vector2(0.5f - 0.5f * toward.x / most, 0.5f - 0.5f * toward.y / most);
                caption.anchoredPosition = layer.ScreenOf(captionOf) / UiFactory.CanvasScale + toward * 86f;
            }
            else
            {
                // clear of the arcs and the dates beside the branch
                caption.pivot = new Vector2(1, 0.5f);
                caption.anchoredPosition = layer.ScreenOf(captionOf) / UiFactory.CanvasScale + new Vector2(-54, 0);
            }

            if (asked) captionRoom.Place(Vector2.zero, caption.pivot, caption.anchoredPosition, caption.sizeDelta);
            else if (FirstGlance.Held) Settle();
        }

        /// <summary>Where the passing note may stand beside its own place, in its own heights and widths.</summary>
        static readonly Vector2[] NoteShifts = { Vector2.zero, new Vector2(0, -0.9f), new Vector2(0, 0.9f) };

        int noteShift;
        readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>(64);

        /// <summary>
        /// In "Everything" the note never lies on a name: it keeps the place it has while that is free, else takes another, and waits
        /// unseen while there is none, or while it would only say again what a name there says ("Big Bang").
        /// </summary>
        void Settle()
        {
            standing.Clear();
            root.Labels.Shown(standing);
            foreach ((LabelSpec spec, Rect _, float _) in standing)
                if (spec.Glance > 0 && captionText.text.StartsWith(spec.Text, StringComparison.Ordinal))
                {
                    captionFade.Snap(0);
                    return;
                }

            float scale = UiFactory.CanvasScale;
            Vector2 size = caption.sizeDelta, own = caption.anchoredPosition;
            for (int k = -1; k < NoteShifts.Length; k++)
            {
                int i = k < 0 ? noteShift : k;
                Vector2 at = own + Vector2.Scale(NoteShifts[i], size);
                Rect box = new Rect((at - Vector2.Scale(caption.pivot, size)) * scale, size * scale);
                if (root.Labels.Meets(box) || box.Overlaps(FirstGlance.Kept) || Meets(start, box)) continue;
                noteShift = i;
                caption.anchoredPosition = at;
                if (captionFade.Alpha > 0.5f) FirstGlance.Note = box;
                return;
            }

            captionFade.Snap(0);
        }

        /// <summary>One line as wide as the widest name the light can reach on the clock.</summary>
        Vector2 MiddleRow()
        {
            if (middleRow.x > 0) return middleRow;
            float size = captionText.fontSize;
            captionText.fontSize = 14;
            foreach (TurningPoint p in layer.Web.Points)
            {
                if (OnClock(p)) middleRow = Vector2.Max(middleRow, new Vector2(HudKit.Measure(captionText, CausesLayer.Wrap(p.Name, 12)).x, 0));
            }

            middleRow = new Vector2(middleRow.x + 4, HudKit.Measure(captionText, "Fire").y);
            captionText.fontSize = size;
            return middleRow;
        }

        static bool OnClock(TurningPoint p) => p.YearsAgo > GraphWarp.BasePath.HandoffYearsAgo;

        /// <summary>The arrows walk like the buttons, Esc closes; a button or an arrow held keeps walking.</summary>
        void Keys(float dt)
        {
            Keyboard kb = Keyboard.current;
            bool typing = kb == null || HudKit.TypingInField();
            if (!typing && kb.escapeKey.wasPressedThisFrame)
            {
                Dismiss();
                return;
            }

            if (!typing && kb.leftArrowKey.wasPressedThisFrame) Step(true);
            else if (!typing && kb.rightArrowKey.wasPressedThisFrame) Step(false);

            bool toward = back.Held || !typing && kb.leftArrowKey.isPressed, away = on.Held || !typing && kb.rightArrowKey.isPressed;
            held = toward != away ? held + dt : 0;
            if (held < HoldSeconds || root.Rig.Flying || layer.Selected == null) return;

            // held: on to the next stop, but not out of the chain at its ends
            if ((toward ? layer.Selected.Back : layer.Selected.Ahead) != null) Step(toward);
        }

        /// <summary>Says when a button goes down and whether it is held.</summary>
        sealed class HoldRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public Action Pressed;

            public bool Held { get; private set; }

            public void OnPointerDown(PointerEventData e)
            {
                Held = true;
                Pressed?.Invoke();
            }

            public void OnPointerUp(PointerEventData e) => Held = false;

            void OnDisable() => Held = false;
        }
    }
}
