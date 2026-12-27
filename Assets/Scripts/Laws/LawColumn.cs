using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Causes;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// What rules here: one quiet line at the right above the bar ("5 rules at work here ›", key L) in every view the book names,
    /// and in the present's pictures; it unfolds into a column of their formulas with their names under them. The pointer on one
    /// lights the arc where it works, a click opens its card. In the present it takes only room where nothing is written, at the
    /// right or else at the left, or stays away. Closed when the app starts, and nothing of it while a tour, a walk or a film runs.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class LawColumn : GraphModule
    {
        const int SortingOrder = 43;

        const float Wide = 330f, Pad = 14f, FormulaHigh = 40f, FormulaScale = 0.3125f, LineHigh = 30f;

        /// <summary>Seconds the view must stand before room is looked for.</summary>
        const float Settle = 0.6f;

        public static LawColumn Current { get; private set; }

        GraphRoot root;
        Canvas canvas;
        RectTransform line, column;
        TextMeshProUGUI lineWords;
        UiFade lineFade, columnFade;
        readonly EscapeShield escape = new EscapeShield();
        CausesLayer causes;

        readonly List<(RectTransform row, Image ground)> rows = new List<(RectTransform, Image)>();
        readonly List<Rect> taken = new List<Rect>(256);
        IReadOnlyList<Law> here;
        string key;
        bool open, placed, forced, wasQuiet;
        int signature;
        CameraPose laid;
        float due = -1;
        Vector2 lineSize;
        Law pointed;

        public override int Order => 63;

        /// <summary>The column stands unfolded.</summary>
        public bool Open => open;

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("What rules here", SortingOrder, transform);

            line = HudKit.FramedPanel(canvas.transform, "Line", 0.93f, true);
            Button unfold = LawUi.Bare(line, "Unfold", () => Show(true));
            ((RectTransform)unfold.transform).Fill();
            lineWords = unfold.GetComponentInChildren<TextMeshProUGUI>();
            lineWords.fontSize = 15;
            lineWords.color = new Color(0.8f, 0.83f, 0.9f);
            LawUi.Hover(unfold.gameObject, on => lineWords.color = on ? Color.white : new Color(0.8f, 0.83f, 0.9f));
            lineFade = new UiFade(line.gameObject, 0, 4f, true);

            column = HudKit.FramedPanel(canvas.transform, "Column", 1f, true);
            // names in the picture make way for them
            LabelSystem.KeepClear(line);
            LabelSystem.KeepClear(column);
            columnFade = new UiFade(column.gameObject, 0, 6f, true);

            // "rulelist=1": unfolded, as the key does; "rulelist=0": folded
            FrontierShots.Setting("rulelist", v =>
            {
                forced = true;
                Show(v != "0");
            });
        }

        public override void OnLoaded(GraphRoot graphRoot) => causes = CausesLayer.Current;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            escape.Drop();
        }

        /// <summary>Whether a rect on screen (pixels) meets the line or the column as they stand.</summary>
        public bool Covers(Rect r) => Meets(line, lineFade, r) || Meets(column, columnFade, r);

        readonly Vector3[] corners = new Vector3[4];

        bool Meets(RectTransform t, UiFade fade, Rect r)
        {
            if (!fade.Shown) return false;
            t.GetWorldCorners(corners);
            return r.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }

        void Show(bool wanted)
        {
            if (open == wanted) return;
            open = wanted;
            if (!open) Unpoint();
            HudKit.ReleaseSelection();
        }

        void Unpoint()
        {
            if (pointed == null) return;
            LawDesk.Unpoint(pointed);
            pointed = null;
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>The name the book has for what one sees: a view of the clock, or a picture of the present.</summary>
        string View()
        {
            if (FrontierHud.Shown)
            {
                if (PersonState.Self != null) return PersonState.Agents ? "machines" : "person";
                switch (FrontierMode.Now)
                {
                    case Mode.Where: return "where";
                    case Mode.Why: return "why";
                    default:
                        // each picture there has rules of its own; the old clocks name theirs themselves
                        switch (NextState.Picture)
                        {
                            case NextPicture.Year: return "next-year";
                            case NextPicture.Stays: return "stays";
                            case NextPicture.Clocks: return null;
                            default: return "next";
                        }
                }
            }

            string id = root.CurrentPreset?.Id;
            return id == "frontier" ? null : id;
        }

        /// <summary>What picture of the present stands, in one number: the line's place is looked for anew when it changes.</summary>
        int Signature()
        {
            int s = ScreenLayout.Version * 397 + 1;
            if (!FrontierHud.Shown) return s;
            s = s * 31 + (int)FrontierState.Lens;
            s = s * 31 + FrontierState.YearOf(FrontierState.Year);
            s = s * 31 + (int)ChainScene.Now;
            s = s * 31 + (int)NextState.Picture;
            s = s * 31 + (FrontierState.Picked?.GetHashCode() ?? 0);
            s = s * 31 + (PersonState.Self?.GetHashCode() ?? 0);
            return s;
        }

        /// <summary>Whether the camera is elsewhere than where room was looked for last; the gentle drift of a picture is not.</summary>
        bool Moved()
        {
            CameraPose p = root.Rig.Pose;
            float near = 0.05f * laid.Distance;
            return (p.Target - laid.Target).sqrMagnitude > near * near || Mathf.Abs(p.Distance - laid.Distance) > near
                || Mathf.Abs(Mathf.DeltaAngle(p.Yaw, laid.Yaw)) > 3 || Mathf.Abs(Mathf.DeltaAngle(p.Pitch, laid.Pitch)) > 3;
        }

        /// <summary>A card stands: the line and the column wait behind it.</summary>
        bool Card() => LawCard.Current != null && LawCard.Current.Open || causes != null && causes.Selected != null;

        void Update()
        {
            if (root == null || !root.IsLoaded || LawDesk.Book == null) return;
            float dt = GraphTime.Delta;
            bool quiet = LawUi.Quiet;
            if (quiet && !wasQuiet) Show(false);
            wasQuiet = quiet;

            string now = quiet && !forced ? null : View();
            int sign = now == null ? 0 : Signature();
            if (sign != signature || now != key)
            {
                // another picture: what stood there may not stand here
                signature = sign;
                if (now != key)
                {
                    key = now;
                    here = now == null ? null : LawDesk.Book.In(now);
                    Unpoint();
                }

                placed = false;
                due = GraphTime.Now + Settle;
            }

            // in the present the picture under it has moved enough: looked at again once it has had time to stand
            if (due < 0 && FrontierHud.Shown && Moved()) due = GraphTime.Now + Settle;

            bool any = here != null && here.Count > 0;
            if (any && due >= 0 && GraphTime.Now >= due)
            {
                due = -1;
                laid = root.Rig.Pose;
                Lay();
            }

            bool card = Card();
            lineFade.Show(any && placed && !open && !card);
            columnFade.Show(any && placed && open && !card);
            lineFade.Tick(dt);
            columnFade.Tick(dt);

            escape.Stand(open && any && placed && !card && !HudKit.TypingInField());
            if (escape.Pressed)
            {
                Show(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            // in the present's "Why" the same key tells the laws of survival
            if (any && !card && !quiet && kb != null && !HudKit.TypingInField() && kb.lKey.wasPressedThisFrame && !(FrontierHud.Shown && FrontierMode.Now == Mode.Why)
                && root.CurrentPreset?.Id != "lens")
            {
                Show(!open);
            }
        }

        // ------------------------------------------------------------------ what it says and where it stands

        /// <summary>How the column can be laid: rows one under another, two beside each other, or all side by side; tight where room is short.</summary>
        static readonly (int across, bool tight)[] Shapes = { (1, false), (2, false), (0, false), (1, true), (2, true), (0, true) };

        /// <summary>Where the tree of what next fills the rest and its head stands over the foot at the left: the small one first.</summary>
        static readonly (int across, bool tight)[] SmallFirst = { (1, true), (1, false), (2, true), (2, false), (0, true), (0, false) };

        /// <summary>Writes the line and the column for this view, and looks for room for them.</summary>
        void Lay()
        {
            int n = here.Count;
            // words are measured only while they are there to see; the fade puts away what is not to show
            line.gameObject.SetActive(true);
            column.gameObject.SetActive(true);
            string words = n + (n == 1 ? " rule at work here \u203A" : " rules at work here \u203A");
            bool keyed = !ScreenLayout.IsPortrait && SystemInfo.deviceType != DeviceType.Handheld && !(FrontierHud.Shown && FrontierMode.Now == Mode.Why);
            lineWords.text = keyed ? words + "  <color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">(L)</color>" : words;
            lineSize = new Vector2(Mathf.Ceil(HudKit.Measure(lineWords, lineWords.text).x) + 24, LineHigh);

            Vector2 screen = UiFactory.CanvasSize;
            bool present = FrontierHud.Shown, portrait = ScreenLayout.IsPortrait;
            if (present) Gather();

            // a phone shows less: the first few
            int most = SystemInfo.deviceType == DeviceType.Handheld ? Mathf.Min(n, 4) : n;
            // upright, the key to the colours stands over the bar of views: the column stays over both
            float low = portrait ? 176f : 100f;
            bool next = present && (key == "next" || key == "next-year") && PersonState.Self == null;
            bool leftFirst = present && (next || key == "stays" || key == "person");

            // the line: at the right over the bar, a little higher where words stand there, else at the left
            bool lineFound = false;
            for (int side = 0; side < 2 && !lineFound; side++)
            {
                bool left = side == 0 ? leftFirst : !leftFirst;
                for (int up = 0; up < 9 && !lineFound; up++)
                {
                    Place(line, left ? HudKit.Margin : screen.x - HudKit.Margin - lineSize.x, low + up * 18f, lineSize);
                    lineFound = !present || Under(line) == 0;
                }
            }

            // the column: the first shape and place that lies on nothing
            bool found = false;
            (int across, bool tight)[] shapes = next && !portrait ? SmallFirst : Shapes;
            for (int i = 0; i < shapes.Length && !found; i++)
            {
                (int across, bool tight) = shapes[i];
                int columns = across == 0 ? most : across;
                float wide = across == 0 ? 250f : Wide;
                if (columns > 1 && (most < 3 && across != 0 || portrait || columns * wide > screen.x - 2 * HudKit.Margin)) continue;
                if (columns == 1 && across == 0) continue;
                // without the present's words to mind, the column is what it is
                if (!present && i > 0) break;
                if (portrait) wide = Mathf.Min(Wide, screen.x - 16);
                // beside the year's strands, which begin close by
                else if (next && columns == 1) wide = Wide - 6;
                Vector2 size = Fill(most, columns, wide, tight);
                for (int side = 0; side < 2 && !found; side++)
                {
                    bool left = side == 0 ? leftFirst : !leftFirst;
                    float from = next && left && !portrait ? 24f : low;
                    for (int up = 0; up < 10 && !found; up++)
                    {
                        float y = from + up * 20f;
                        if (y + size.y > screen.y - 80) break;
                        // under the head that looks along the tree
                        if (next && left && !portrait && y + size.y > 0.31f * screen.y) break;
                        Place(column, left ? HudKit.Margin : screen.x - HudKit.Margin - size.x, y, size);
                        found = !present || Under(column) == 0;
                    }
                }
            }

            // in the present it does not lie on what stands there: no room, no line
            placed = found && lineFound;
        }

        /// <summary>Puts a panel so far from the left and from the foot (canvas units).</summary>
        static void Place(RectTransform t, float x, float y, Vector2 size) => t.Place(Vector2.zero, Vector2.zero, new Vector2(x, y), size);

        /// <summary>The column's rows in so many columns; returns its size.</summary>
        Vector2 Fill(int count, int columns, float wide, bool tight)
        {
            rows.Clear();
            for (int i = column.childCount - 1; i >= 1; i--)
            {
                GameObject old = column.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            float total = wide * columns, top = tight ? 34 : 42;
            TextMeshProUGUI head = HudKit.Line(column, "Head", "What rules here", tight ? 15 : 17, Color.white);
            HudKit.PlaceTopLeft(head.rectTransform, Pad, tight ? 7 : 10, new Vector2(total - 2 * Pad - 34, 24));
            Button close = HudKit.Button(column, "Close", "\u00D7", 18, () => Show(false));
            ((RectTransform)close.transform).Place(Vector2.one, Vector2.one, new Vector2(-6, tight ? -4 : -8), new Vector2(28, 28));

            int per = (count + columns - 1) / columns;
            float tall = top, y = top, over = tight ? 3 : 7;
            for (int i = 0; i < count; i++)
            {
                if (i % per == 0) y = top;
                Law law = here[i];
                float x = i / per * wide;
                Button b = LawUi.Bare(column, "Rule", () => LawDesk.Show(law));
                // the button's own tint would hide the ground's colour
                b.transition = Selectable.Transition.None;
                Image ground = (Image)b.targetGraphic;
                RectTransform r = (RectTransform)b.transform;
                float inner = wide - 2 * Pad;
                RawImage formula = LawUi.Formula(r, "Formula");
                LawUi.Write(formula, law);
                Vector2 size = LawUi.Sized(law.formula, inner + 8, tight ? 28f : FormulaHigh, tight ? 0.25f : FormulaScale);
                HudKit.PlaceTopLeft(formula.rectTransform, Pad - 8, over, size);
                Image dot = UiFactory.Panel(r, "Dot", LawUi.Hue(law.Level), false);
                dot.pixelsPerUnitMultiplier = 3.6f;
                TextMeshProUGUI name = HudKit.Line(r, "Name", law.name, tight ? 14 : 15, new Color(0.84f, 0.86f, 0.91f));
                name.textWrappingMode = TextWrappingModes.Normal;
                float h = HudKit.Measure(name, law.name, inner - 14).y, under = over + size.y + (tight ? 1 : 7);
                HudKit.PlaceTopLeft(dot.rectTransform, Pad - 8, under + 5, new Vector2(9, 9));
                HudKit.PlaceTopLeft(name.rectTransform, Pad + 8, under, new Vector2(inner - 14, h));
                float high = under + h + (tight ? 3 : 8);
                HudKit.PlaceTopLeft(r, x + 4, y, new Vector2(wide - 8, high));
                LawUi.Hover(r.gameObject, on =>
                {
                    ground.color = new Color(1, 1, 1, on ? 0.1f : 0.004f);
                    if (on)
                    {
                        pointed = law;
                        LawDesk.Point(law);
                    }
                    else if (pointed == law)
                    {
                        Unpoint();
                    }
                });
                rows.Add((r, ground));
                y += high + (tight ? 0 : 2);
                tall = Mathf.Max(tall, y);
            }

            return new Vector2(total, tall + (tight ? 4 : 8));
        }

        // ------------------------------------------------------------------ what is written there already

        /// <summary>Where words stand on screen that are not this module's (pixels): asked when the picture has changed.</summary>
        void Gather()
        {
            taken.Clear();
            Camera cam = root.Rig.Cam;
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
            {
                if (!t.enabled || t.alpha < 0.05f || string.IsNullOrWhiteSpace(t.text) || t.transform.IsChildOf(canvas.transform)) continue;
                bool world = t is TextMeshPro;
                if (t is TextMeshProUGUI ui && (ui.canvas == null || !ui.canvas.enabled || ui.canvasRenderer.GetInheritedAlpha() < 0.05f)) continue;
                Bounds b = t.textBounds;
                if (b.size.x <= 0 || b.size.x > 1e5f) continue;
                Vector3 lo = t.transform.TransformPoint(b.min), hi = t.transform.TransformPoint(b.max);
                if (world)
                {
                    lo = cam.WorldToScreenPoint(lo);
                    hi = cam.WorldToScreenPoint(hi);
                    if (lo.z <= 0 || hi.z <= 0) continue;
                }

                taken.Add(Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y)));
            }
        }

        /// <summary>How many of those words, and of the names in the picture, a panel would lie on.</summary>
        int Under(RectTransform t)
        {
            t.GetWorldCorners(corners);
            Rect r = Rect.MinMaxRect(corners[0].x - 4, corners[0].y - 4, corners[2].x + 4, corners[2].y + 4);
            int n = root.Labels.Meets(r) ? 1 : 0;
            foreach (Rect word in taken) n += word.Overlaps(r) ? 1 : 0;
            return n;
        }
    }
}
