using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// A dial: a line to drag along, with a few marks, and the light where it stands. What it says of itself is in its own units (steps of ten
    /// times more for money and followers).
    /// </summary>
    public sealed class FrontierDial : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler
    {
        const float Knob = 15;

        RectTransform area, fill, knob;
        float from, to, width, zero;
        Action<float> moved;

        public float Value { get; private set; }

        /// <summary><paramref name="zero"/>: where the filled part starts; <paramref name="gold"/>: from where on the line is the colour of owning.</summary>
        public static FrontierDial Make(Transform parent, string name, float width, float from, float to, float zero, Color tint, Action<float> moved, float gold = float.NaN)
        {
            Image hit = UiFactory.Panel(parent, name, Color.clear);
            FrontierDial d = hit.gameObject.AddComponent<FrontierDial>();
            d.area = hit.rectTransform;
            d.from = from;
            d.to = to;
            d.zero = zero;
            d.width = width;
            d.moved = moved;
            d.Line("Line", 0, width, new Color(1, 1, 1, 0.13f), 3);
            if (!float.IsNaN(gold)) d.Line("Gold", d.At(gold), width - d.At(gold), new Color(FrontierLaw.Capital.r, FrontierLaw.Capital.g, FrontierLaw.Capital.b, 0.42f), 3);
            d.fill = d.Line("Fill", 0, 1, tint, 3);
            Image light = UiFactory.Panel(d.area, "Knob", Color.white, false);
            light.pixelsPerUnitMultiplier = 28f / Knob;
            d.knob = light.rectTransform;
            return d;
        }

        RectTransform Line(string name, float x, float w, Color c, float h)
        {
            Image i = UiFactory.Panel(area, name, c, false);
            i.pixelsPerUnitMultiplier = 28f / h;
            RectTransform rt = i.rectTransform;
            rt.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(w, h));
            return rt;
        }

        public float At(float value) => width * Mathf.Clamp01((value - from) / (to - from));

        /// <summary>Stands at a value, telling nobody.</summary>
        public void Show(float value)
        {
            Value = Mathf.Clamp(value, from, to);
            float a = At(zero), b = At(Value);
            knob.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(b, 0), new Vector2(Knob, Knob));
            fill.anchoredPosition = new Vector2(Mathf.Min(a, b), 0);
            fill.sizeDelta = new Vector2(Mathf.Abs(b - a), 3);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e) => OnDrag(e);

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 p)) return;
            float x = p.x + area.pivot.x * area.rect.width;
            Show(from + (to - from) * Mathf.Clamp01(x / width));
            HudKit.ReleaseSelection();
            moved(Value);
        }
    }

    /// <summary>
    /// A bar of one dollar in three parts: what answers a fear, what stays, what answers a desire. The viewer drags the two borders
    /// between them. The outer two have the colours of what such money buys in the viewer's land.
    /// </summary>
    public sealed class FrontierDollar : MonoBehaviour, IPointerDownHandler, IDragHandler, IInitializePotentialDragHandler
    {
        const float Least = 0.02f;

        RectTransform area, one, two;
        TextMeshProUGUI fearText, staysText, desireText;
        readonly RectTransform[] fear = new RectTransform[3], desire = new RectTransform[3], stays = new RectTransform[1];
        Vector2 needs, wants;
        float width, a, b;
        bool first;
        Action<float, float> moved;

        public static FrontierDollar Make(Transform parent, float width, float height, Action<float, float> moved)
        {
            Image hit = UiFactory.Panel(parent, "Dollar", Color.clear);
            FrontierDollar d = hit.gameObject.AddComponent<FrontierDollar>();
            d.area = hit.rectTransform;
            d.width = width;
            d.moved = moved;
            for (int t = 0; t < 3; t++)
            {
                d.fear[t] = d.Piece("Fear", FrontierTiers.Color((Tier)t), height);
                d.desire[t] = d.Piece("Desire", FrontierTiers.Color((Tier)t), height);
            }

            d.stays[0] = d.Piece("Stays", Color.white, height);
            d.fearText = d.Word("FearText", height, TextAlignmentOptions.TopLeft);
            d.staysText = d.Word("StaysText", height, TextAlignmentOptions.Top);
            d.desireText = d.Word("DesireText", height, TextAlignmentOptions.TopRight);
            d.one = d.Grip("One", height);
            d.two = d.Grip("Two", height);
            return d;
        }

        RectTransform Piece(string name, Color tint, float height)
        {
            Image i = UiFactory.Panel(area, name, new Color(tint.r, tint.g, tint.b, 0.55f), false);
            i.pixelsPerUnitMultiplier = 8;
            i.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -5), new Vector2(10, height));
            return i.rectTransform;
        }

        TextMeshProUGUI Word(string name, float height, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = HudKit.Line(area, name, "", 13, GraphStyle.Text, FontStyles.Normal, align);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -height - 12), new Vector2(width, 18));
            return t;
        }

        /// <summary>What each side buys, as shares of matter and of life; the rest is mind.</summary>
        public void Buys(Vector2 needs, Vector2 wants)
        {
            this.needs = needs;
            this.wants = wants;
        }

        RectTransform Grip(string name, float height)
        {
            Image i = UiFactory.Panel(area, name, Color.white, false);
            i.pixelsPerUnitMultiplier = 5;
            i.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(5, height + 10));
            return i.rectTransform;
        }

        /// <summary>Shows a split: the share that answers a fear and the share that answers a desire.</summary>
        public void Show(float fearShare, float desireShare)
        {
            a = fearShare;
            b = 1 - desireShare;
            const float gap = 3, joint = 1;
            void Put(RectTransform[] of, Vector2 cut, float from, float to)
            {
                float x = from * width + 0.5f * gap, all = Mathf.Max(0, (to - from) * width - gap - joint * (of.Length - 1));
                for (int t = 0; t < of.Length; t++)
                {
                    float wide = all * (of.Length == 1 ? 1 : t == 0 ? cut.x : t == 1 ? cut.y : 1 - cut.x - cut.y);
                    of[t].anchoredPosition = new Vector2(x, of[t].anchoredPosition.y);
                    of[t].sizeDelta = new Vector2(Mathf.Max(0, wide), of[t].sizeDelta.y);
                    x += wide + joint;
                }
            }

            Put(fear, needs, 0, a);
            Put(stays, Vector2.zero, a, b);
            Put(desire, wants, b, 1);
            one.anchoredPosition = new Vector2(a * width, 0);
            two.anchoredPosition = new Vector2(b * width, 0);
            fearText.text = $"fear {Cents(a)}";
            staysText.text = $"<b>stays {Cents(b - a)}</b>";
            desireText.text = $"desire {Cents(1 - b)}";
            staysText.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(0.5f * (a + b), 0.32f, 0.68f) * width - 0.5f * width, staysText.rectTransform.anchoredPosition.y);
        }

        static string Cents(float share) => Mathf.RoundToInt(100 * share).ToString(CultureInfo.InvariantCulture) + "¢";

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (!At(e, out float x)) return;
            first = Mathf.Abs(x - a) < Mathf.Abs(x - b) || Mathf.Abs(a - b) < 1e-3f && x < a;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!At(e, out float x)) return;
            if (first) Show(Mathf.Clamp(x, Least, b), 1 - b);
            else Show(a, 1 - Mathf.Clamp(x, a, 1 - Least));
            HudKit.ReleaseSelection();
            moved(a, 1 - b);
        }

        bool At(PointerEventData e, out float x)
        {
            x = 0;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 p)) return false;
            x = Mathf.Clamp01((p.x + area.pivot.x * area.rect.width) / width);
            return true;
        }
    }

    /// <summary>
    /// The panel on the right edge while the viewer places themselves (<see cref="FrontierState.Placing"/>): four dials, then the years ahead
    /// and the ways up with their prices. Every dial moves the figure on the land at once; nothing is saved.
    /// </summary>
    public sealed class FrontierYouPanel : GraphModule
    {
        public override int Order => 320;

        const int SortingOrder = 44;
        const float Glass = 0.98f;
        const float Width = 380, Top = 90, Head = 60, Pad = 18, Inner = Width - 2 * Pad, Small = 13, Body = 15, RowGap = 58, DoingHigh = 36;

        /// <summary>The sliders' ends, in steps: from a debt of $100,000 to $100 billion; from nobody to a billion followers.</summary>
        const float WealthFrom = -2, WealthTo = 8, FollowersTo = 9;

        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
        static readonly Color Soft = new Color(0.74f, 0.77f, 0.84f);

        /// <summary>How light a button is: at rest, chosen.</summary>
        const float Rest = 0.018f, Chosen = 0.42f;

        /// <summary>How light a field or a way's row is: at rest, chosen.</summary>
        const float Row0 = 0.022f, Row1 = 0.05f;

        GraphRoot root;
        FrontierLand land;
        Canvas canvas;
        CanvasGroup group;
        Image fill;
        RectTransform panel, inside, rows, summary, more, lands, ahead, ways, others, dollarBox, foot, check;
        TextMeshProUGUI title, note, rank, summaryText, moreText, othersText, footText, checkText, checkLink, dollarNote;
        FrontierDial age, wealth, followers, income, stays, looksAhead, bold, guard;
        TMP_InputField ageField, wealthField, followersField, incomeField, staysField;
        TextMeshProUGUI landName;

        /// <summary>In the river: what the viewer does, and the way to the field where another work is chosen; it stands before "More about you".</summary>
        RectTransform doing;
        TextMeshProUGUI workName;
        float doingAt;
        FrontierDollar dollar;
        readonly List<(Way way, RectTransform row, Image back, TextMeshProUGUI detail)> wayRows = new List<(Way, RectTransform, Image, TextMeshProUGUI)>();
        readonly List<(int years, Image back, TextMeshProUGUI text)> chips = new List<(int, Image, TextMeshProUGUI)>();
        float shown, height;
        int drawnVersion = -1, drawnAnswer = -1, drawnYear = -1;
        PersonNet.Work shownWork;

        /// <summary>The state of the numbers when the panel put someone there by itself: closing it again takes them away.</summary>
        int begun = -1;

        bool open = true, moreOpen, othersOpen, landsOpen, checkOpen, wasAhead, rankedAhead;
        string ranked;
        Task<double[][]> checking;

        FrontierYouLayer Layer => FrontierYouLayer.Instance;

        bool Ahead => FrontierState.Year > FrontierState.Today + 0.5f;

        /// <summary>The viewer places themselves in the river of money, not on a land: there the years ahead and the ways up are in the picture itself.</summary>
        static bool InRiver => FrontierMode.Now == Mode.Why && PersonRoot.Stage != null;

        public override void OnLoaded(GraphRoot graphRoot)
        {
            root = graphRoot;
            if (Layer == null || Layer.Rates == null) return;
            land = FrontierRoot.Land;
            Build();
            FrontierState.PlacingChanged += OnPlacing;
            FrontierShots.Setting("dollar", v =>   // what answers a fear and what answers a desire, in cents
            {
                string[] parts = v.Split(',');
                Squeeze(float.Parse(parts[0], Ci) / 100, float.Parse(parts[1], Ci) / 100);
            });
        }

        void OnPlacing(bool on)
        {
            if (!on)
            {
                // looked in and touched nothing: nobody was placed
                if (FrontierYou.Version == begun) Leave();
                return;
            }

            open = !Ahead;
            moreOpen = othersOpen = landsOpen = checkOpen = false;
            if (FrontierYou.Zone < 0) Begin();
            drawnVersion = -1;
            Lay();
        }

        /// <summary>Starts with someone of 35 in the middle of the land in view, so that there is a figure to move.</summary>
        void Begin()
        {
            int tile = FrontierRoot.FocusTile;
            FrontierYou.Zone = !InRiver && FrontierRoot.Distance < 3 && tile >= 0 ? land.Tiles[tile].Zone : land.ZoneOf("USA");
            FrontierYou.Wealth = FrontierState.Sea > 0.05f ? Round(FrontierLaw.Dollars(FrontierState.Sea)) : Round(land.Zones[FrontierYou.Zone].median);
            FrontierYou.Touch();
            begun = FrontierYou.Version;
        }

        /// <summary>Takes the viewer off the land again.</summary>
        void Leave()
        {
            FrontierYou.Zone = -1;
            FrontierYou.Touch();
            if (FrontierState.Picked != null && FrontierState.Picked.Kind == "you") FrontierState.Picked = null;
            FrontierState.You = null;
            FrontierState.Sea = 0;
            FrontierState.Goal = 0;
        }

        /// <summary>Two digits are enough for what one owns.</summary>
        static double Round(double v)
        {
            if (Math.Abs(v) < 100) return 0;
            double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(v))) - 1);
            return Math.Round(v / p) * p;
        }

        void Changed()
        {
            FrontierYou.Touch();
        }

        // ---------------------------------------------------------------- building

        void Build()
        {
            canvas = UiFactory.CreateCanvas("You", SortingOrder, transform);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            panel = HudKit.FramedPanel(canvas.transform, "Panel", Glass, true);
            LabelSystem.KeepClear(panel);
            fill = panel.Find("Fill").GetComponent<Image>();
            RectTransform column = UiFactory.Rect(panel, "Column");
            column.anchorMin = new Vector2(0.5f, 0);
            column.anchorMax = new Vector2(0.5f, 1);
            column.sizeDelta = new Vector2(Width, 0);
            title = HudKit.Line(column, "Title", "Place yourself", HudKit.SizeTitle, Color.white, FontStyles.Bold);
            At(title.rectTransform, Pad, 15, 240, 24);
            Button close = HudKit.Button(column, "Close", "×", 18, () => FrontierState.Placing = false);
            close.targetGraphic.color = new Color(1, 1, 1, Rest);
            At((RectTransform)close.transform, Width - Pad - 26, 13, 28, 28);
            note = HudKit.Line(column, "Note", "Stays on this computer.", Small, Soft);
            rank = HudKit.Line(column, "Rank", "", Small, Color.white);
            At(rank.rectTransform, Pad, 40, Inner, 18);
            rank.enableAutoSizing = true;
            rank.fontSizeMin = 9;
            rank.fontSizeMax = Small;

            // ---- what stands below the title scrolls where the screen is too small for it
            RectTransform view = UiFactory.Rect(column, "View");
            view.Fill(1, 1, 1, Head);
            view.gameObject.AddComponent<RectMask2D>();
            inside = UiFactory.Rect(view, "Inside");
            At(inside, -1, 0, Width, 0);
            ScrollRect scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = inside;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            // ---- the four numbers
            rows = Box("Rows");
            Label(rows, "Where you live", 0);
            Button where = HudKit.Button(rows, "Land", "", Body, () =>
            {
                landsOpen = !landsOpen;
                Lay();
            });
            where.targetGraphic.color = new Color(1, 1, 1, Rest);
            At((RectTransform)where.transform, Inner - 190, -5, 190, 28);
            landName = where.GetComponentInChildren<TextMeshProUGUI>();

            float y = 40;
            Color line = new Color(1, 1, 1, 0.55f);
            ageField = Row(rows, "Your age", y, v => SetAge(v));
            age = Dial(rows, "Age", y + 26, 18, 90, 18, line, v => SetAge(Mathf.Round(v)));
            y += RowGap;
            wealthField = Row(rows, "What you own, less what you owe", y, v => SetWealth(v));
            wealth = Dial(rows, "Wealth", y + 26, WealthFrom, WealthTo, 0, new Color(1, 1, 1, 0.75f), v => SetWealth(Round(FrontierLaw.Dollars(v))), 3);
            y += RowGap;
            followersField = Row(rows, "Who follows you", y, v => SetFollowers(v));
            followers = Dial(rows, "Followers", y + 26, 0, FollowersTo, 0, line, v => SetFollowers(v < 0.02f ? 0 : Round(Math.Max(1, Math.Pow(10, v) - 1), 1)));
            y += RowGap - 8;
            doingAt = y;
            doing = UiFactory.Rect(rows, "Doing");
            At(doing, 0, y, Inner, DoingHigh);
            Label(doing, "What you do", 0);
            Button work = HudKit.Button(doing, "Work", "", Body, () => PersonState.Choose(true));
            work.targetGraphic.color = new Color(1, 1, 1, Rest);
            At((RectTransform)work.transform, Inner - 190, -5, 190, 28);
            workName = work.GetComponentInChildren<TextMeshProUGUI>();
            moreText = Link(rows, "More", "More about you", y, () =>
            {
                moreOpen = !moreOpen;
                Lay();
            });
            rows.sizeDelta = new Vector2(Inner, y + 22);

            // ---- folded away until asked
            more = Box("More");
            incomeField = Row(more, "You earn a year", 0, v => SetIncome(v));
            income = Dial(more, "Income", 26, 0, 4.5f, 0, line, v => SetIncome(Round(FrontierLaw.Dollars(v))));
            staysField = Row(more, "You save, of 100 you take home", RowGap, v => SetStays(v / 100));
            stays = Dial(more, "Stays", RowGap + 26, 0, 0.6f, 0, line, v => SetStays(Mathf.Round(v * 100) / 100));
            Label(more, "Your temper", 2 * RowGap + 2);
            looksAhead = Temper("looks ahead", 2 * RowGap + 26, v => FrontierYou.Ahead = v);
            bold = Temper("bold", 2 * RowGap + 52, v => FrontierYou.Bold = v);
            guard = Temper("on guard", 2 * RowGap + 78, v => FrontierYou.Guard = v);
            more.sizeDelta = new Vector2(Inner, 2 * RowGap + 104);

            // ---- the same in one line, once they look ahead
            summary = Box("Summary");
            summaryText = HudKit.Line(summary, "Text", "", Body, GraphStyle.Text);
            summaryText.textWrappingMode = TextWrappingModes.Normal;
            At(summaryText.rectTransform, 0, 0, Inner - 70, 40);
            Button change = HudKit.Button(summary, "Change", "Change", Small, () =>
            {
                open = true;
                Lay();
            });
            change.targetGraphic.color = new Color(1, 1, 1, Rest);
            At((RectTransform)change.transform, Inner - 62, -2, 62, 26);
            summary.sizeDelta = new Vector2(Inner, 40);

            // ---- the years
            ahead = Box("Ahead");
            Label(ahead, "Look ahead", 0);
            int[] years = { 0, 5, 10, 20 };
            const float gap = 6, last = 100;
            float x = 0;
            foreach (int n in years)
            {
                int to = n;
                Button b = HudKit.Button(ahead, "Year" + n, n == 0 ? "Today" : n == 20 ? "+20 years" : "+" + n, Body, () =>
                {
                    begun = -1;
                    FrontierState.Year = FrontierState.Today + to;
                });
                float w = n == 20 ? last : (Inner - last - 3 * gap) / 3;
                At((RectTransform)b.transform, x, 22, w, 32);
                chips.Add((n, (Image)b.targetGraphic, b.GetComponentInChildren<TextMeshProUGUI>()));
                x += w + gap;
            }

            ahead.sizeDelta = new Vector2(Inner, 54);

            // ---- the ways up
            ways = Box("Ways");
            Label(ways, "Ways up, and their price", 0);
            Way(ways, Frontier.Way.Save, "Save", "costs time", FrontierLaw.People);
            Way(ways, Frontier.Way.Build, "Build", "costs risk", FrontierLaw.People);
            Way(ways, Frontier.Way.Seen, "Be seen", "costs privacy", FrontierLaw.Attention);
            others = Box("Others", ways);
            Way(others, Frontier.Way.Home, "A home", "costs a loan", FrontierTiers.Color(Tier.Matter));
            Way(others, Frontier.Way.Study, "Study", "costs years", FrontierTiers.Color(Tier.Mind));
            Way(others, Frontier.Way.Move, "Move to a richer land", "costs home", FrontierLaw.People);
            othersText = Link(ways, "OthersLink", "Other ways", 0, () =>
            {
                othersOpen = !othersOpen;
                Lay();
            });

            // ---- the dollar
            dollarBox = Box("DollarBox");
            Label(dollarBox, "Your dollar: squeeze a side, and more stays", 0);
            dollar = FrontierDollar.Make(dollarBox, Inner, 18, Squeeze);
            At((RectTransform)dollar.transform, 0, 22, Inner, 50);
            dollarBox.sizeDelta = new Vector2(Inner, 74);

            // ---- what this is, once and small
            foot = Box("Foot");
            footText = HudKit.Line(foot, "Text", "", Small, Soft);
            footText.textWrappingMode = TextWrappingModes.Normal;
            At(footText.rectTransform, 0, 0, Inner, 36);
            checkLink = Link(foot, "Check", "How close are these odds?", 38, () =>
            {
                checkOpen = !checkOpen;
                Lay();
            });
            check = Box("CheckBox", foot);
            checkText = HudKit.Line(check, "Text", "", Small, GraphStyle.Text);
            checkText.textWrappingMode = TextWrappingModes.Normal;
            At(checkText.rectTransform, 0, 0, Inner, 60);

            // ---- the lands
            lands = Box("Lands");
            Image cover = UiFactory.Panel(lands, "Cover", new Color(0.028f, 0.031f, 0.042f, 1));
            cover.pixelsPerUnitMultiplier = HudKit.CornerScale;
            cover.rectTransform.Fill(-8, -8, -8, -8);
            int k = 0;
            foreach (FrontierLand.ZoneFacts z in land.Zones)
            {
                int zone = z.Index;
                Button b = HudKit.Button(lands, z.id, z.name, Small, () =>
                {
                    landsOpen = false;
                    SetZone(zone);
                    Lay();
                });
                b.targetGraphic.color = new Color(1, 1, 1, Rest);
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                t.alignment = TextAlignmentOptions.MidlineLeft;
                At((RectTransform)b.transform, k % 2 * (Inner / 2 + 3), k / 2 * 30, Inner / 2 - 3, 27);
                k++;
            }

            lands.sizeDelta = new Vector2(Inner, (k + 1) / 2 * 30 - 3);
            canvas.enabled = false;
            group.alpha = 0;
        }

        RectTransform Box(string name, Transform parent = null)
        {
            RectTransform rt = UiFactory.Rect(parent != null ? parent : inside, name);
            At(rt, 0, 0, Inner, 0);
            return rt;
        }

        static void At(RectTransform rt, float x, float y, float w, float h) => rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

        static void Label(RectTransform parent, string text, float y)
        {
            TextMeshProUGUI t = HudKit.Line(parent, "Label", text, Small, Soft);
            At(t.rectTransform, 0, y, Inner, 18);
        }

        static TextMeshProUGUI Link(RectTransform parent, string name, string text, float y, Action click)
        {
            Button b = HudKit.Button(parent, name, text, Small, click);
            b.targetGraphic.color = new Color(1, 1, 1, 0);
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.color = new Color(0.78f, 0.81f, 0.88f);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.rectTransform.Fill();
            At((RectTransform)b.transform, 0, y, HudKit.Measure(t, text).x + 12, 22);
            return t;
        }

        static TMP_InputField Row(RectTransform parent, string label, float y, Action<double> typed)
        {
            Label(parent, label, y);
            Image back = UiFactory.Panel(parent, label, new Color(1, 1, 1, Row0));
            back.pixelsPerUnitMultiplier = 2.4f;
            At(back.rectTransform, Inner - 122, y - 4, 122, 25);
            RectTransform area = UiFactory.Rect(back.transform, "TextArea");
            area.Fill(8, 1, 8, 1);
            TextMeshProUGUI text = HudKit.Line(area, "Text", "", Body, Color.white, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            text.rectTransform.Fill();
            TMP_InputField input = back.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.fontAsset = text.font;
            input.pointSize = Body;
            input.caretColor = Color.white;
            input.selectionColor = new Color(0.50f, 0.56f, 0.68f, 0.45f);
            input.onFocusSelectAll = true;
            input.onEndEdit.AddListener(s =>
            {
                if (Parse(s, out double v)) typed(v);
                if (Instance != null) Instance.drawnVersion = -1;          // the app may be closing while the cursor still stands here
            });
            return input;
        }

        static FrontierYouPanel Instance => instance != null ? instance : instance = FindAnyObjectByType<FrontierYouPanel>();
        static FrontierYouPanel instance;

        static FrontierDial Dial(RectTransform parent, string name, float y, float from, float to, float zero, Color tint, Action<float> moved, float gold = float.NaN)
        {
            FrontierDial d = FrontierDial.Make(parent, name, Inner, from, to, zero, tint, moved, gold);
            At((RectTransform)d.transform, 0, y - 2, Inner, 24);
            return d;
        }

        FrontierDial Temper(string label, float y, Action<float> set)
        {
            Label(more, label, y);
            FrontierDial d = FrontierDial.Make(more, label, Inner - 110, 0.02f, 0.98f, 0.5f, new Color(1, 1, 1, 0.55f), v =>
            {
                set(v);
                Changed();
            });
            At((RectTransform)d.transform, 110, y - 3, Inner - 110, 24);
            return d;
        }

        void Way(RectTransform parent, Way way, string name, string price, Color tint)
        {
            Image back = UiFactory.Panel(parent, name, new Color(1, 1, 1, Row0));
            back.pixelsPerUnitMultiplier = HudKit.CornerScale;
            Button b = back.gameObject.AddComponent<Button>();
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                FrontierYou.Way = FrontierYou.Way == way ? Frontier.Way.None : way;
                Changed();
                Lay();
            });
            Image dot = UiFactory.Panel(back.transform, "Dot", tint, false);
            dot.pixelsPerUnitMultiplier = 2.8f;
            At(dot.rectTransform, 12, 14, 10, 10);
            TextMeshProUGUI t = HudKit.Line(back.transform, "Name", $"<b><cspace=-0.04em>{name}</cspace></b>  <color=#{ColorUtility.ToHtmlStringRGB(Soft)}>{price}</color>", Body, Color.white);
            At(t.rectTransform, 32, 9, Inner - 40, 22);
            TextMeshProUGUI detail = HudKit.Line(back.transform, "Detail", "", Small, Soft);
            detail.textWrappingMode = TextWrappingModes.Normal;
            detail.lineSpacing = 8;
            At(detail.rectTransform, 32, 34, Inner - 46, 60);
            wayRows.Add((way, back.rectTransform, back, detail));
        }

        // ---------------------------------------------------------------- setting

        void SetAge(double v)
        {
            FrontierYou.Age = Mathf.Clamp((float)v, 14, 100);
            Changed();
        }

        void SetWealth(double v)
        {
            FrontierYou.Wealth = Math.Min(2e12, Math.Max(-1e7, v));
            Changed();
        }

        void SetFollowers(double v)
        {
            FrontierYou.Followers = Math.Min(1e9, Math.Max(0, Math.Round(v)));
            Changed();
        }

        void SetIncome(double v)
        {
            FrontierYou.Income = Math.Min(1e10, Math.Max(0, v));
            Changed();
        }

        void SetStays(double v)
        {
            FrontierYou.Stays = Math.Min(0.95, Math.Max(0, v));
            Changed();
        }

        /// <summary>The viewer's dollar in new parts: what answers a fear, what answers a desire; the rest stays.</summary>
        void Squeeze(float fear, float desire)
        {
            FrontierYou.Fear = fear / Math.Max(1e-3, fear + desire);
            FrontierYou.Stays = Math.Max(0, 1 - fear - desire);
            Changed();
        }

        void SetZone(int zone)
        {
            if (zone == FrontierYou.Zone) return;
            FrontierYou.Zone = zone;
            // from the richest lands there is no richer one to go to
            if (FrontierYou.Way == Frontier.Way.Move && !Layer.MovePays) FrontierYou.Way = Frontier.Way.None;
            Changed();
        }

        static double Round(double v, int digits)
        {
            double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1, Math.Abs(v)))) - digits);
            return Math.Round(v / p) * p;
        }

        /// <summary>Reads "$40,000", "40k", "1.2 million", "-5000".</summary>
        internal static bool Parse(string s, out double v)
        {
            v = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim().ToLowerInvariant().Replace(",", "").Replace("$", "").Replace("−", "-").Replace(" ", "").Replace("%", "");
            double k = 1;
            foreach ((string end, double times) in new[] { ("trillion", 1e12), ("billion", 1e9), ("million", 1e6), ("thousand", 1e3), ("t", 1e12), ("bn", 1e9), ("b", 1e9), ("m", 1e6), ("k", 1e3) })
            {
                if (!s.EndsWith(end, StringComparison.Ordinal)) continue;
                k = times;
                s = s.Substring(0, s.Length - end.Length);
                break;
            }

            if (!double.TryParse(s, NumberStyles.Float, Ci, out v) || double.IsNaN(v) || double.IsInfinity(v)) return false;
            v *= k;
            return true;
        }

        // ---------------------------------------------------------------- one frame

        void Update()
        {
            if (canvas == null) return;
            // while they choose a work the field has the picture to itself
            bool on = FrontierState.Placing && (FrontierRoot.Presence > 0.5f || InRiver) && !root.TourActive && !PersonState.Choosing;
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, 6 * Time.unscaledDeltaTime);
            if (canvas.enabled != shown > 0) canvas.enabled = shown > 0;
            if (shown <= 0) return;
            group.alpha = shown;
            group.interactable = group.blocksRaycasts = on;

            if (Ahead != wasAhead)
            {
                // looking ahead folds the dials: one thing at a time
                wasAhead = Ahead;
                open = !Ahead;
                moreOpen = landsOpen = false;
                Lay();
            }

            if (screen != ScreenLayout.Version || river != InRiver) Lay();
            PersonNet.Work does = InRiver && PersonRoot.Mine ? PersonState.Self.Work : null;
            if (does != shownWork)
            {
                shownWork = does;
                workName.text = does == null ? "" : (does.Short ?? does.who) + " \u203A";
                Lay();
            }
            if (!ReferenceEquals(ranked, Layer.Rank) || rankedAhead != Ahead)
            {
                ranked = Layer.Rank;
                rankedAhead = Ahead;
                rank.text = (Ahead ? "<b>Today</b>" : "<b>You</b>") + ranked;
            }

            int year = Mathf.RoundToInt(FrontierState.Year);
            bool answer = drawnAnswer != Layer.AnswerVersion || drawnYear != year;
            if (drawnVersion != FrontierYou.Version && FrontierYou.Zone >= 0)
            {
                drawnVersion = FrontierYou.Version;
                Values();
                answer = true;
            }

            if (answer && Layer.Taken != null && FrontierYou.Zone >= 0)
            {
                drawnAnswer = Layer.AnswerVersion;
                drawnYear = year;
                Answers(year);
                Lay();
            }

            if (checking != null && checking.IsCompleted)
            {
                Check(checking.Result);
                checking = null;
                Lay();
            }
        }

        /// <summary>Shows the numbers as they are now, on the dials and beside them.</summary>
        void Values()
        {
            double pay = FrontierYou.IncomeOr(land);
            float keeps = (float)FrontierYou.StaysOr(land, Layer.Rates);
            landName.text = land.Zones[FrontierYou.Zone].name;
            age.Show(FrontierYou.Age);
            wealth.Show(FrontierLaw.Money(FrontierYou.Wealth));
            followers.Show(FrontierLaw.Followers(FrontierYou.Followers));
            income.Show(FrontierLaw.Money(pay));
            stays.Show(keeps);
            looksAhead.Show(FrontierYou.Ahead);
            bold.Show(FrontierYou.Bold);
            guard.Show(FrontierYou.Guard);
            Field(ageField, Mathf.RoundToInt(FrontierYou.Age).ToString(Ci));
            Field(wealthField, FrontierYouLayer.Words(FrontierYou.Wealth));
            Field(followersField, HudKit.FormatCount(FrontierYou.Followers));
            Field(incomeField, (FrontierYou.Income == null ? "≈" : "") + FrontierYouLayer.Words(Round(pay)));
            Field(staysField, (FrontierYou.Stays == null ? "≈" : "") + Mathf.RoundToInt(100 * keeps).ToString(Ci));
            double fear = FrontierYou.FearOr(land, Layer.Rates);
            if (FrontierMoneyLayer.Of(FrontierYou.Zone) is LandMoney m) dollar.Buys(new Vector2(m.needs[0], m.needs[1]), new Vector2(m.wants[0], m.wants[1]));
            dollar.Show((float)((1 - keeps) * fear), (float)((1 - keeps) * (1 - fear)));
            summaryText.text = $"{Mathf.RoundToInt(FrontierYou.Age)}, {land.Zones[FrontierYou.Zone].name}, {(FrontierYou.Wealth < 0 ? "owes" : "owns")} {FrontierYouLayer.Words(Math.Abs(FrontierYou.Wealth))}, {HudKit.FormatCount(FrontierYou.Followers)} {(FrontierYou.Followers == 1 ? "follower" : "followers")}";
            foreach ((Way way, RectTransform _, Image back, TextMeshProUGUI _) in wayRows) back.color = new Color(1, 1, 1, FrontierYou.Way == way ? Row1 : Row0);
        }

        static void Field(TMP_InputField f, string s)
        {
            if (!f.isFocused && f.text != s) f.SetTextWithoutNotify(s);
        }

        /// <summary>What the way chosen changes, what it takes, and what goes wrong.</summary>
        void Answers(int year)
        {
            title.text = Ahead ? $"You in {year}" : "Place yourself";
            foreach ((int years, Image back, TextMeshProUGUI text) in chips)
            {
                bool on = years == 0 ? !Ahead : year == (int)FrontierState.Today + years;
                back.color = new Color(1, 1, 1, on ? Chosen : Rest);
                text.color = on ? new Color(0.03f, 0.04f, 0.07f) : GraphStyle.Text;
                text.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
            }

            bool us = land.Zones[FrontierYou.Zone].id == "USA";
            footText.text = "What happened to people like you, not a forecast." + (us ? "" : " Odds from US records.");
            foreach ((Way way, RectTransform _, Image _, TextMeshProUGUI detail) in wayRows)
            {
                if (way == FrontierYou.Way) detail.text = Layer.Says(way, Ahead ? year - FrontierState.Today : FrontierLife.Horizon);
            }
        }

        /// <summary>Stacks what is open from the top down.</summary>
        void Lay()
        {
            if (panel == null) return;
            float y = 74 - Head;
            bool works = shownWork != null;
            if (doing.gameObject.activeSelf != works) doing.gameObject.SetActive(works);
            float link = doingAt + (works ? DoingHigh : 0);
            ((RectTransform)moreText.transform.parent).anchoredPosition = new Vector2(0, -link);
            rows.sizeDelta = new Vector2(Inner, link + 22);
            void Put(RectTransform rt, bool on, float gap)
            {
                if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
                if (!on) return;
                rt.anchoredPosition = new Vector2(Pad, -y);
                y += rt.sizeDelta.y + gap;
            }

            Put(summary, !open, 16);
            float top = y;
            Put(rows, open, 8);
            Put(more, open && moreOpen, 10);
            if (open) y += 6;
            Put(ahead, !InRiver, 20);

            // the ways, each as tall as what it says
            float w = 24;
            void Line((Way way, RectTransform row, Image back, TextMeshProUGUI detail) r, ref float at)
            {
                bool on = FrontierYou.Way == r.way, offered = r.way != Frontier.Way.Move || Layer.MovePays;
                if (r.row.gameObject.activeSelf != offered) r.row.gameObject.SetActive(offered);
                if (!offered) return;
                float h = 38;
                r.detail.gameObject.SetActive(on);
                if (on)
                {
                    float tall = HudKit.Measure(r.detail, r.detail.text, Inner - 46).y;
                    r.detail.rectTransform.sizeDelta = new Vector2(Inner - 46, tall);
                    h = 38 + tall + 12;
                }

                At(r.row, 0, at, Inner, h);
                at += h + 6;
            }

            for (int i = 0; i < 3; i++) Line(wayRows[i], ref w);
            bool more3 = othersOpen || FrontierYou.Way >= Frontier.Way.Home;
            others.gameObject.SetActive(more3);
            othersText.transform.parent.gameObject.SetActive(!more3);
            if (more3)
            {
                float o = 0;
                for (int i = 3; i < wayRows.Count; i++) Line(wayRows[i], ref o);
                At(others, 0, w, Inner, o);
                w += o;
            }
            else
            {
                ((RectTransform)othersText.transform.parent).anchoredPosition = new Vector2(0, -w);
                w += 24;
            }

            ways.sizeDelta = new Vector2(Inner, w);
            Put(ways, !(open && moreOpen) && !InRiver, 14);
            Put(dollarBox, Ahead && !(open && moreOpen), 14);

            float f = 18;
            Vector2 said = HudKit.Measure(footText, footText.text, Inner);
            footText.rectTransform.sizeDelta = new Vector2(Inner, said.y);
            f = said.y + 4;
            ((RectTransform)checkLink.transform.parent).anchoredPosition = new Vector2(0, -f);
            f += 24;
            check.gameObject.SetActive(checkOpen);
            if (checkOpen)
            {
                if (string.IsNullOrEmpty(checkText.text) && checking == null)
                {
                    checkText.text = "Counting…";
                    LifeRates rates = Layer.Rates;
                    checking = Task.Run(() => new FrontierLife(rates, 6000).Fifths(rates.bench.years));
                }

                float tall = HudKit.Measure(checkText, checkText.text, Inner).y;
                checkText.rectTransform.sizeDelta = new Vector2(Inner, tall);
                At(check, 0, f, Inner, tall);
                f += tall + 4;
            }

            foot.sizeDelta = new Vector2(Inner, f);
            Put(foot, Ahead, 8);
            height = y + 6;
            Put(lands, landsOpen && open, 0);
            if (landsOpen && open)
            {
                lands.anchoredPosition = new Vector2(Pad, -(top + 34));
                lands.SetAsLastSibling();
                height = Mathf.Max(height, top + 34 + lands.sizeDelta.y + 20);
            }

            At(inside, inside.anchoredPosition.x, -inside.anchoredPosition.y, Width, height);
            // beside the land on a wide screen; on a tall one below it, over the whole width, so that nothing of the interface looks out from under it
            screen = ScreenLayout.Version;
            river = InRiver;
            Vector2 room = UiFactory.CanvasSize;
            bool portrait = ScreenLayout.IsPortrait;
            float side = 8, low = ScreenLayout.SafeArea.yMin / UiFactory.CanvasScale + 4;
            // a tall screen has no room beside the figure for what its place means: it stands here
            rank.gameObject.SetActive(portrait);
            note.alignment = portrait ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            At(note.rectTransform, portrait ? Inner - 194 : Pad, portrait ? 19 : 40, portrait ? 176 : Inner, 18);
            fill.color = new Color(fill.color.r, fill.color.g, fill.color.b, portrait ? 1 : Glass);
            if (portrait) panel.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, low), new Vector2(room.x - 2 * side, FrontierYouLayer.Sheet * room.y - low));
            else panel.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-HudKit.Margin, -Top), new Vector2(Width, Mathf.Min(height + Head, room.y - Top - HudKit.Margin)));
        }

        int screen = -1;
        bool river; // whether the viewer stood in the river when the rows were laid

        /// <summary>The model's fifths of income after nine years beside the tax records' (at the same size, as it should be).</summary>
        void Check(double[][] m)
        {
            LifeRates.Bench b = Layer.Rates.bench;
            string Of(double[][] t, int from, int to) => Math.Round(t[from][to]).ToString("0", Ci);
            checkText.text = $"Of 100 in the lowest fifth of pay, {b.years} years on:\n<b>≈{Of(m, 0, 0)}</b> still there here, <b>{Of(b.matrix, 0, 0)}</b> in US tax records\n<b>≈{Of(m, 0, 4)}</b> in the top fifth here, <b>{Of(b.matrix, 0, 4)}</b> in the records";
        }
    }
}
