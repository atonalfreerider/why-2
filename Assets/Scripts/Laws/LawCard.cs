using System.Collections.Generic;
using System.Text;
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
    /// The card of a law, at the right edge (on an upright screen a sheet from below), in the clock's views and in the present: whose
    /// time it rules from and how surely it holds, its name, its formula large, one sentence, the one question it was asked with what it
    /// said and what was measured, the law drawn with its measurements, the same shape in the other tiers, and folded away its signs,
    /// limits and sources. It opens whenever <see cref="LawDesk.Shown"/> is set and is the only card while it is open.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class LawCard : GraphModule
    {
        /// <summary>Over the card of a turning point (41) and the frontier's panels (42 to 44), under the tour's (50).</summary>
        const int SortingOrder = 46;

        /// <summary>As wide as the card of a turning point; its foot over the bar of views; what the buttons at the top take.</summary>
        const float Wide = 380f, Pad = 16f, LandscapeFoot = 102f, TopRoom = 70f, PortraitFoot = 108f;

        /// <summary>So much of a wide screen it takes at the right, its margin with it: what must not stand under it keeps left of this.</summary>
        internal const float SideRoom = Wide + HudKit.Margin;

        /// <summary>The formula: at most so high, less where room is short, still less where nothing else is left to give way, and drawn at most at
        /// this share of its picture, so that a short one is not a poster.</summary>
        const float FormulaHigh = 84f, LeastFormula = 56f, TightFormula = 40f, FormulaScale = 0.5f, FormulaPad = 10f;

        const float PlotHigh = 132f, LeastPlot = 96f;

        /// <summary>How far apart formula, sentence, picture and number stand, less where room is short; and how many such gaps lie over the number.</summary>
        const float Apart = 16f, LeastApart = 8f, Gaps = 3.5f;

        /// <summary>The plates of a number that can be turned: how high they are drawn and how high they are hit, with a finger more.</summary>
        const float PlateHigh = 10f, PlateHit = 32f, FingerHit = 40f, PlateGap = 3f;

        /// <summary>The swing: so long after a card came it goes to the next value, so slowly, and so long after that back.</summary>
        const float SwingAfter = 0.6f, SwingGlide = 0.5f, SwingBack = 0.95f;

        /// <summary>Since the app started a card has shown once by itself that its number can be turned, or somebody has turned one.</summary>
        static bool shownHow;

        public static LawCard Current { get; private set; }

        GraphRoot root;
        Canvas canvas, people;
        /// <summary>The name with what stands over it keeps its place at the top; the rest scrolls under it, and a thumb says that it does.</summary>
        RectTransform card, head, window, content, foot, into;
        Image thumb;
        float headHigh, seenHigh, bodyHigh, low, restAt;
        int stood;
        ScrollRect scroll;
        UiFade fade;
        readonly EscapeShield escape = new EscapeShield();
        CausesLayer causes;

        Law law;
        readonly List<Law> back = new List<Law>();
        TurningPoint from;
        bool stepping, unfolded, allClocks, pressedBeside, wasQuiet;
        Vector2 pressedAt;
        int shownAt, closeAt = -1, layoutVersion = -1;

        /// <summary>"Go there" was pressed in this very moment; the flight it began is still under way; the view the card stands in.</summary>
        bool leads, flies;
        /// <summary>Upright, after "Go there": the card is drawn down to its head, so that what one went to is seen.</summary>
        bool folded;
        string view;

        /// <summary>The value the open law's number is turned to; what its picture and words are; when the swing does something next.</summary>
        int turned;

        LawPlot plot;
        LawPlates plates;
        TextMeshProUGUI valueWords, saysWords;
        float plotHigh = PlotHigh, formulaHigh = FormulaHigh, apart = Apart, formulaIs, turnFoot, swingAt = float.NaN;

        /// <summary>The card offers the way to its law's time: not where that time is what one looks at.</summary>
        bool offered;
        float width;

        public override int Order => 62;

        /// <summary>The card stands.</summary>
        public bool Open => law != null;

        /// <summary>It is on its way out: what comes in its place waits for that.</summary>
        internal bool Leaves => law == null && fade != null && fade.Alpha > 0;

        /// <summary>The card's rect on screen, for whoever must not stand under it (pixels, as the camera counts).</summary>
        public Rect OnScreen
        {
            get
            {
                if (!Open) return default;
                Vector3[] c = corners;
                card.GetWorldCorners(c);
                return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
            }
        }

        readonly Vector3[] corners = new Vector3[4];

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Law card", SortingOrder, transform);
            // wholly dark: in linear colour even a hundredth of a bright world shows through
            card = HudKit.FramedPanel(canvas.transform, "Card", 1f, true);
            head = UiFactory.Rect(card, "Head");
            window = UiFactory.Rect(card, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move the card between its lines too
            content = UiFactory.Rect(window, "Content");
            foot = UiFactory.Rect(card, "Foot");
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            thumb = UiFactory.Rect(card, "Thumb").gameObject.AddComponent<Image>();
            thumb.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.8f);
            thumb.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => Thumb());
            Button close = HudKit.Button(card, "Close", "\u00D7", 18, () => LawDesk.Show(null));
            ((RectTransform)close.transform).Place(Vector2.one, Vector2.one, new Vector2(-10, -10), new Vector2(28, 28));
            LabelSystem.KeepClear(card);
            fade = new UiFade(card.gameObject, 0, 6f, true);
            root.FocusChanged += OnFocus;

            LawDesk.ShownChanged += OnShown;
            FrontierShots.Setting("lawcard", v => LawDesk.Show(v == "none" ? null : Named(v)));
            FrontierShots.Setting("lawmore", v =>
            {
                unfolded = v != "0";
                if (Open) Fill(false);
            });
            // "turn=2": the open law's number at the value with that place in its row, from 0
            FrontierShots.Setting("turn", v => Turn(int.Parse(v, System.Globalization.CultureInfo.InvariantCulture)));
            FrontierShots.Setting("lawscroll", v =>
            {
                scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
                Thumb();
            });
        }

        static Law Named(string id)
        {
            Law l = LawDesk.Book?.Of(id);
            if (l == null) Debug.LogError($"[Why] no law is called '{id}'");
            return l;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            causes = CausesLayer.Current;
            if (causes != null) causes.SelectedChanged += OnTurningPoint;
            FrontierState.PickedChanged += OnPicked;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            escape.Drop();
            if (root != null) root.FocusChanged -= OnFocus;
            if (causes != null) causes.SelectedChanged -= OnTurningPoint;
            LawDesk.ShownChanged -= OnShown;
            FrontierState.PickedChanged -= OnPicked;
        }

        // ------------------------------------------------------------------ one card at a time

        /// <summary>A turning point was chosen: its card takes the place.</summary>
        void OnTurningPoint(TurningPoint p)
        {
            if (p != null && Open) LawDesk.Show(null);
        }

        void OnPicked(Pick p)
        {
            if (p != null && Open) LawDesk.Show(null);
        }

        /// <summary>Another view was chosen: the card was about what one saw. "Go there" flies with it open, and the same view framed anew (a
        /// window turned upright) is no other one.</summary>
        void OnFocus(ViewPreset p)
        {
            if (leads || p != null && p.Id == view) return;
            flies = false;
            if (Open && shownAt != Time.frameCount) LawDesk.Show(null);
        }

        void OnShown(Law l)
        {
            shownAt = Time.frameCount;
            closeAt = -1;
            if (l == null)
            {
                law = null;
                back.Clear();
                from = null;
                fade.Show(false);
                People(true);
                return;
            }

            if (!stepping)
            {
                back.Clear();
                from = null;
            }

            // Only one card is seen at a time. The turning point stays chosen, what it lit stays lit and its card waits behind this
            // one, so that closing this one leads back to it; the present's cards go.
            if (causes != null && causes.Selected != null) from = causes.Selected;

            if (law == null)
            {
                // the present's card goes. In "Why" what is picked is the picture itself, with no card: it stays.
                if (!(FrontierHud.Shown && FrontierMode.Now == Mode.Why)) FrontierState.Picked = null;
                FrontierState.Placing = false;
            }

            law = l;
            turned = l.curve?.turn?.start ?? 0;
            swingAt = shownHow || l.curve?.turn == null ? float.NaN : GraphTime.Now + SwingAfter;
            flies = false;
            view = root.CurrentPreset?.Id;
            unfolded = allClocks = folded = false;
            fade.Show(true);
            Fill(true);
        }

        /// <summary>The list of the people alive stands at the same edge: it steps aside, as for the card of a turning point.</summary>
        Law sought;

        void People(bool show)
        {
            // looked for once a card, so that nothing is asked for in the frames in between
            if (people == null && sought != law)
            {
                sought = law;
                foreach (Canvas c in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (c.name == "FigureTracker") people = c;
                }
            }

            if (people != null && (!show || causes == null || causes.Selected == null)) people.enabled = show;
        }

        /// <summary>A click on one of the same shape: its card, and a way back.</summary>
        void Follow(Law next)
        {
            back.Add(law);
            stepping = true;
            LawDesk.Show(next);
            stepping = false;
        }

        void Back()
        {
            if (back.Count > 0)
            {
                Law last = back[back.Count - 1];
                back.RemoveAt(back.Count - 1);
                stepping = true;
                LawDesk.Show(last);
                stepping = false;
            }
            else if (from != null && causes != null)
            {
                TurningPoint p = from;
                LawDesk.Show(null);
                if (causes.Selected != p) causes.Select(p);
            }
        }

        // ------------------------------------------------------------------ every frame

        /// <summary>Which picture of the present stands, in one number: Where, Why or What next, its lens, its tab, the play of a law of survival.</summary>
        static int Standing()
        {
            if (!FrontierHud.Shown) return 0;
            int s = 1 + (int)FrontierMode.Now;
            s = s * 31 + (int)ChainScene.Now;
            s = s * 31 + (int)FrontierState.Lens;
            s = s * 31 + (int)NextState.Picture;
            return s * 31 + (NextState.Chosen?.GetHashCode() ?? 0);
        }

        void Update()
        {
            if (root == null || !root.IsLoaded) return;
            bool quiet = LawUi.Quiet;
            // a tour, a walk or a film begins: what was open closes. What its own script asks for later stays.
            if (quiet && !wasQuiet && Open) LawDesk.Show(null);
            wasQuiet = quiet;
            // the list it was opened from goes first: two panels in one place never shine through each other
            if (fade.Alpha > 0 || LawColumn.Current == null || !LawColumn.Current.Leaves) fade.Tick(GraphTime.Delta);
            escape.Stand(Open && !HudKit.TypingInField() && !Hud.SheetUp);
            if (!Open) return;
            if (escape.Pressed)
            {
                LawDesk.Show(null);
                return;
            }

            Keys();
            Swing();

            // the card was about what one saw: another picture, and it goes (opening it, and "Go there", change the picture themselves)
            flies &= root.Rig.Flying;
            if (Time.frameCount <= shownAt + 2 || flies) stood = Standing();
            else if (Standing() != stood)
            {
                LawDesk.Show(null);
                return;
            }

            // (the button to a law's time goes once that time is what one looks at, and upright another foot stands under the card there)
            if (layoutVersion != ScreenLayout.Version || Mathf.Abs(Low() - low) > 1 || offered != (LawDesk.CanGo?.Invoke(law) == true)) Fill(false);
            if (FrontierState.Placing)
            {
                LawDesk.Show(null);
                return;
            }

            // a click beside it closes it: not a drag, and not one that opens another law or card
            if (!PointerInput.Available) return;
            if (PointerInput.PressedThisFrame)
            {
                pressedBeside = !HudKit.PointerOverUi() && LawDesk.Pointed == null;
                pressedAt = PointerInput.Position;
            }

            if (PointerInput.ReleasedThisFrame && pressedBeside)
            {
                pressedBeside = false;
                float slop = 6f * ScreenLayout.UiScale;
                if ((PointerInput.Position - pressedAt).sqrMagnitude <= slop * slop && !HudKit.PointerOverUi()) closeAt = Time.frameCount + 2;
            }
        }

        /// <summary>The keys , and . turn the number one value down or up; the arrows move time and the camera, so they are not these.</summary>
        void Keys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || law.curve?.turn == null || HudKit.TypingInField() || Hud.SheetUp) return;
            if (kb.commaKey.wasPressedThisFrame) Turn(turned - 1);
            else if (kb.periodKey.wasPressedThisFrame) Turn(turned + 1);
        }

        /// <summary>Turns the number: the line glides, the value and the sentence are written anew, and nothing else moves.</summary>
        void Turn(int to)
        {
            LawTurn turn = Open ? law.curve?.turn : null;
            if (turn == null) return;
            to = Mathf.Clamp(to, 0, turn.values.Length - 1);
            shownHow = true;
            swingAt = float.NaN;
            if (to == turned) return;
            turned = to;
            if (plot != null) plot.Turn(to);
            Told(turn);
        }

        /// <summary>
        /// Once since the app started a card turns its number by itself to the next value and back: plate, line, value and sentence
        /// together, so that one sees that it can be turned, and what that does.
        /// </summary>
        void Swing()
        {
            if (float.IsNaN(swingAt) || GraphTime.Now < swingAt) return;
            LawTurn turn = law.curve.turn;
            bool goes = turned == turn.start;
            shownHow = true;
            swingAt = goes ? GraphTime.Now + SwingBack : float.NaN;
            turned = !goes ? turn.start : turn.start + 1 < turn.values.Length ? turn.start + 1 : turn.start - 1;
            if (plot != null) plot.Turn(turned, SwingGlide);
            Told(turn);
        }

        /// <summary>The value and what the law then says, and its plate the white one.</summary>
        void Told(LawTurn turn)
        {
            if (valueWords != null) valueWords.text = LawUi.Rich(Valued(turn, turned));
            if (saysWords != null) saysWords.text = LawUi.Rich(Sentence(turn, turned));
            if (plates != null) plates.Choose(turned);
        }

        static string Valued(LawTurn t, int i)
        {
            string unit = t.values[i] == "1" && !string.IsNullOrEmpty(t.one) ? t.one : t.unit;
            return string.IsNullOrEmpty(unit) ? t.values[i] : t.values[i] + "\u00A0<color=#" + UiFactory.Hex(Quietly) + ">" + unit + "</color>";
        }

        /// <summary>What it says for a value; the number and what it counts are never torn apart at the end of a line.</summary>
        static string Sentence(LawTurn t, int i) => "<color=#" + UiFactory.Hex(Quietly) + ">" + t.what + ":</color> " + t.says[i].Replace(' ', '\u00A0');

        void LateUpdate()
        {
            if (!Open) return;
            // two frames on: whatever the click opened has spoken by now
            if (closeAt >= 0 && Time.frameCount >= closeAt)
            {
                closeAt = -1;
                if (LawDesk.Pointed == null) LawDesk.Show(null);
                return;
            }

            People(false);
        }

        // ------------------------------------------------------------------ the card

        /// <summary>
        /// Where a sheet from below ends on an upright screen: over the bar of views, and on the clock over the key to the colours, which
        /// stands over that bar and is never cut across. In the present where its cards end: over the highest row at the foot.
        /// </summary>
        internal static float SheetFoot(float keyTop)
        {
            HudKit.SafeInsets(UiFactory.CanvasScale, out float safe, out _);
            return FrontierHud.Shown ? FrontierCardPanel.From : Mathf.Max(safe + PortraitFoot, keyTop + 8);
        }

        /// <summary>
        /// How high upright a sheet from below may be that ends so far over the foot of the screen. In the present a row of small words stands
        /// right under the heading ("steps of ten"; in "Why", as long as nothing is picked, "Show me how"): it is covered whole or left free.
        /// </summary>
        /// <param name="words">Where that row begins, from the top of the screen; 0 on the clock.</param>
        internal static float SheetMost(float foot, out float words)
        {
            float screen = UiFactory.CanvasSize.y;
            HudKit.SafeInsets(UiFactory.CanvasScale, out _, out float safeTop);
            float most = Mathf.Min(0.66f * screen, screen - foot - safeTop - 40);
            words = !FrontierHud.Shown ? 0 : FrontierReadout.HeadFoot + (FrontierMode.Now == Mode.Why && FrontierState.Picked == null ? -8 : 4);
            return most + Cut(screen - foot - most, words);
        }

        /// <summary>How much higher an edge that stands so far from the top has to go to cover a row of small words that begins there, if it goes through it.</summary>
        static float Cut(float top, float words) => words > 0 && top > words && top < words + 20 ? top - words : 0;

        /// <summary>How high over the foot of the screen the card ends, in the picture as it stands.</summary>
        static float Low() => ScreenLayout.IsPortrait ? SheetFoot(Director.PanelPlacement.LegendTop) : LandscapeFoot;

        /// <summary>Writes the card anew for what is shown and the screen as it is.</summary>
        void Fill(bool fromTop)
        {
            bool anew = fromTop || layoutVersion != ScreenLayout.Version;
            layoutVersion = ScreenLayout.Version;
            low = Low();
            bool portrait = ScreenLayout.IsPortrait;
            Vector2 screen = UiFactory.CanvasSize;
            width = portrait ? screen.x - 16 : Wide;
            float held = content.anchoredPosition.y;
            Clear(head);
            Clear(content);
            Clear(foot);

            into = head;
            headHigh = Mathf.Ceil(Head(law));
            float words = 0, most = portrait ? SheetMost(low, out words) : screen.y - low - TopRoom;
            // in the present it may cover all small words under the heading's sentence, but leaves that whole
            float sentence = words > 0 ? FrontierReadout.HeadFoot - 22 : 0;
            if (sentence > 0) most = Mathf.Min(most, screen.y - low - sentence);

            into = content;
            if (anew) (plotHigh, formulaHigh, apart) = (PlotHigh, FormulaHigh, Apart);
            bodyHigh = Write(law, !portrait);
            // where what can be turned would not be in sight whole the picture gives way first, then the formula, then the air between them, and
            // last of all the formula once more; and so the first two do where that brings the whole card into sight
            float seen = most - headHigh - (portrait ? WaysHigh : 0), lack = turnFoot - seen, little = bodyHigh - seen - Pad + 6;
            float byPlot = PlotHigh - LeastPlot, byFormula = Mathf.Max(0, formulaIs - LeastFormula);
            if (little <= byPlot + byFormula) lack = Mathf.Max(lack, little);
            if (anew && lack > 0 && plot != null)
            {
                plotHigh = PlotHigh - Give(byPlot);
                formulaHigh = formulaIs - Give(byFormula);
                apart = Apart - Give(Gaps * (Apart - LeastApart)) / Gaps;
                formulaHigh -= Give(Mathf.Max(0, formulaHigh - TightFormula));
                Clear(content);
                bodyHigh = Write(law, !portrait);
            }

            float Give(float all)
            {
                float given = Mathf.Clamp(lack, 0, all);
                lack -= given;
                return given;
            }

            float under = portrait ? folded ? Unfold() : Ways() : 0;
            // over a firm's picture the card takes the whole side: what stands there is covered, never cut in half
            bool side = !portrait && FrontierHud.Shown && FrontierMode.Now == Mode.Why && FrontierState.Picked != null;
            float room = most - headHigh - under;
            // what would not fit is only the air at its foot: then nothing scrolls
            seenHigh = portrait && folded ? 0 : bodyHigh <= room + Pad - 6 ? Mathf.Min(bodyHigh, room) : Between(room);
            // (the little that is missing to cover a row of words is air over its foot)
            float top = screen.y - low - headHigh - seenHigh - under, air = Cut(top, sentence);
            air += Cut(top - air, words);
            float high = side ? most : headHigh + seenHigh + air + under;
            card.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(portrait ? -8 : -HudKit.Margin, low), new Vector2(width, high + 2));
            HudKit.PlaceTopLeft(head, 1, 1, new Vector2(width - 2, headHigh));
            HudKit.PlaceTopLeft(window, 1, 1 + headHigh, new Vector2(width - 2, seenHigh));
            HudKit.PlaceTopLeft(content, 0, 0, new Vector2(width - 2, bodyHigh));
            HudKit.PlaceTopLeft(foot, 1, 1 + headHigh + seenHigh + air, new Vector2(width - 2, under));
            scroll.vertical = Longer && !(portrait && folded);
            content.anchoredPosition = new Vector2(0, fromTop ? 0 : Mathf.Clamp(held, 0, Mathf.Max(0, bodyHigh - seenHigh)));
            scroll.velocity = Vector2.zero;
            Thumb();
        }

        static void Clear(RectTransform of)
        {
            for (int i = of.childCount - 1; i >= 0; i--)
            {
                GameObject old = of.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
        }

        readonly List<Vector2> taken = new List<Vector2>(128), wholes = new List<Vector2>(4);

        /// <summary>
        /// The largest height up to so much at which the window ends between two lines, never through one, nor through what belongs
        /// together: a question and its answer, a picture and its axes.
        /// </summary>
        float Between(float room)
        {
            taken.Clear();
            taken.AddRange(wholes);
            for (int i = 0; i < content.childCount; i++)
            {
                RectTransform r = (RectTransform)content.GetChild(i);
                if (!r.gameObject.activeSelf) continue;
                float top = -r.anchoredPosition.y;
                if (r.TryGetComponent(out TextMeshProUGUI t))
                {
                    t.ForceMeshUpdate();
                    TMP_TextInfo info = t.textInfo;
                    for (int k = 0; k < info.lineCount; k++) taken.Add(new Vector2(top - info.lineInfo[k].ascender, top - info.lineInfo[k].descender));
                }
                else
                {
                    // a bar goes with what stands under it: it is never the last thing over the foot, which has a bar of its own
                    taken.Add(new Vector2(top, top + r.sizeDelta.y + (r.sizeDelta.y < 3 ? 20 : 0)));
                }
            }

            float cut = room;
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (Vector2 line in taken)
                {
                    if (cut <= line.x - 2 || cut >= line.y + 2) continue;
                    cut = line.x - 3;
                    moved = true;
                }
            }

            return cut > 0.5f * room ? Mathf.Floor(cut) : room;
        }

        bool Longer => bodyHigh > seenHigh + Pad - 5;

        /// <summary>Where one is in a card that is longer than its window.</summary>
        void Thumb()
        {
            thumb.enabled = Longer && !(folded && ScreenLayout.IsPortrait);
            if (!thumb.enabled) return;
            float high = Mathf.Max(24, seenHigh * seenHigh / bodyHigh), along = Mathf.Clamp01(content.anchoredPosition.y / (bodyHigh - seenHigh));
            HudKit.PlaceTopLeft(thumb.rectTransform, width - 7, 1 + headHigh + along * (seenHigh - high), new Vector2(4, high));
        }

        static readonly Color Quietly = new Color(0.66f, 0.69f, 0.76f);
        static readonly Color Plainly = new Color(0.86f, 0.88f, 0.92f);
        static readonly Color Measured = new Color(0.66f, 0.66f, 0.68f);

        /// <summary>What stays in sight: the way back, whose time and how surely, that it fell, and its name.</summary>
        float Head(Law l)
        {
            float inner = width - 2 * Pad - 2, y = Pad - 2;

            string way = back.Count > 0 ? back[back.Count - 1].name : from?.Name;
            if (way != null) y += Link("Back", "\u2190 " + way, Pad, y, inner - 34, 15, Quietly, Back) + 6;

            // whose time, and how surely
            Image dot = UiFactory.Panel(into, "Dot", LawUi.White(l.Grade), false);
            dot.pixelsPerUnitMultiplier = 3.2f;
            HudKit.PlaceTopLeft(dot.rectTransform, Pad, y + 4, new Vector2(11, 11));
            TextMeshProUGUI era = Text("Era", l.Era != null ? l.Era.name : "", 14, Quietly);
            TextMeshProUGUI grade = Text("Grade", l.GradeWords, 14, Plainly);
            float eraWide = HudKit.Measure(era, era.text).x + 2, gradeWide = HudKit.Measure(grade, grade.text).x + 4, room = inner - 18 - 30;
            if (eraWide + gradeWide + 14 <= room)
            {
                HudKit.PlaceTopLeft(era.rectTransform, Pad + 19, y, new Vector2(eraWide, 20));
                HudKit.PlaceTopLeft(grade.rectTransform, Pad + inner - 30 - gradeWide, y, new Vector2(gradeWide, 20));
                y += 27;
            }
            else
            {
                y += Para(era, Pad + 19, y, room) + 2;
                y += Para(grade, Pad + 19, y, room) + 8;
            }

            // a fallen law says so before anything else
            if (l.Grade == LawGrade.Fell)
            {
                TextMeshProUGUI fell = Text("Fell", string.IsNullOrEmpty(l.fell) ? "It fell." : "It fell: " + l.fell, 16, Color.white);
                float h = Para(fell, Pad + 12, y + 7, inner - 22);
                Bar(Pad, y, inner, h + 14, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.16f));
                Bar(Pad, y, 3, h + 14, LawUi.Steel);
                fell.transform.SetAsLastSibling();
                y += h + 14 + 10;
            }

            TextMeshProUGUI name = Text("Name", l.name, 25, Color.white);
            y += Para(name, Pad, y, inner);
            // the name it is known by, where that is another one
            if (!string.IsNullOrEmpty(l.title) && l.title != l.name)
            {
                TextMeshProUGUI known = Text("Known as", l.title, 14, Quietly);
                y += 2 + Para(known, Pad, y + 2, inner);
            }

            return y + 6;
        }

        /// <summary>What scrolls under the name; with the two ways on from the card at its end, where they do not stand under it.</summary>
        float Write(Law l, bool ways)
        {
            float inner = width - 2 * Pad - 2, y = 0.5f * apart;
            wholes.Clear();

            // the formula: the thing one sees first
            float over = width - 2 * FormulaPad - 2;
            Vector2 size = LawUi.Sized(l.formula, over, formulaHigh, FormulaScale);
            RawImage formula = LawUi.Formula(into, "Formula");
            LawUi.Write(formula, l);
            HudKit.PlaceTopLeft(formula.rectTransform, Mathf.Round(0.5f * (width - 2 - size.x)), Mathf.Round(y), size);
            formulaIs = size.y;
            y += size.y + apart;

            TextMeshProUGUI says = Text("Says", l.says, 16, Plainly);
            says.lineSpacing = 4;
            y += Para(says, Pad, y, inner) + apart;

            // a number that can be turned stands high on the card, in sight; else the picture follows what was measured
            bool drawn = l.curve != null && l.curve.line.Length > 1, turns = drawn && l.curve.turn != null;
            turnFoot = 0;
            plot = null;
            plates = null;
            valueWords = saysWords = null;
            if (turns) y = Turned(l.curve, Plot(l.curve, y, inner), inner) + 8;
            if (l.check != null) y = Test(l, y, inner);
            if (drawn && !turns) y = Plot(l.curve, y, inner);
            y = LawOldClocks.Write(into, l, Pad, y, inner, allClocks, () =>
            {
                allClocks = !allClocks;
                Fill(false);
            });
            y = Kin(l, y, inner);
            offered = LawDesk.CanGo?.Invoke(l) == true;
            if (ways) y += More(Pad, y, inner) + 8;
            restAt = y;
            y = Rest(l, y, inner);
            if (ways && offered)
            {
                Go(l, Pad, y + 4, inner);
                y += 46;
            }

            return Mathf.Ceil(y + Pad - 6);
        }

        const float WaysHigh = 50f;

        /// <summary>
        /// Upright the two ways on from a card, to its signs, limits and sources and to its law's time, stand under what scrolls, always in
        /// sight. Returns their height.
        /// </summary>
        float Ways()
        {
            const float High = WaysHigh, GoWide = 170;
            into = foot;
            float inner = width - 2 * Pad - 2;
            Bar(Pad, 0, inner, 1.5f, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f));
            More(Pad, 16, offered ? inner - GoWide - 8 : inner);
            if (offered) Go(law, Pad + inner - GoWide, 8, GoWide);
            return High;
        }

        /// <summary>Under a card drawn down to its head, the word that brings the rest back.</summary>
        float Unfold()
        {
            const float High = 40;
            into = foot;
            float inner = width - 2 * Pad - 2;
            Bar(Pad, 0, inner, 1.5f, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f));
            Link("Open", "Read the card\u00A0\u203A", Pad, 11, inner, 15, Quietly, () =>
            {
                folded = false;
                Fill(true);
            });
            return High;
        }

        /// <summary>The word that unfolds signs, limits and sources; returns its height.</summary>
        float More(float x, float y, float wide) =>
            Link("More", unfolded ? "Hide signs, limits, sources" : "Signs, limits, sources\u00A0\u203A", x, y, wide, 15, Quietly, () =>
            {
                unfolded = !unfolded;
                Fill(false);
                // where the word stands under the card, what it unfolds is brought up into the window
                if (!unfolded || !ScreenLayout.IsPortrait) return;
                content.anchoredPosition = new Vector2(0, Mathf.Clamp(restAt - 8, 0, Mathf.Max(0, bodyHigh - seenHigh)));
                Thumb();
            });

        void Go(Law l, float x, float y, float wide)
        {
            Button go = HudKit.Button(into, "Go", "Go there", 16, () =>
            {
                leads = flies = true;
                LawDesk.Go?.Invoke(l);
                leads = false;
                view = root.CurrentPreset?.Id;
                if (!ScreenLayout.IsPortrait) return;
                folded = true;
                Fill(false);
            });
            HudKit.PlaceTopLeft((RectTransform)go.transform, x, y, new Vector2(wide, 36));
        }

        /// <summary>The one question it was asked: what it said, what was measured, and how far apart in words.</summary>
        float Test(Law l, float y, float inner)
        {
            LawCheck c = l.check;
            float top = y - 8;
            Bar(Pad, top, inner, 2, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f));
            y += 4;
            TextMeshProUGUI question = Text("Question", c.question, 15, Quietly);
            y += Para(question, Pad, y, inner) + 10;

            TextMeshProUGUI says = Text("It says", "It says", 14, Quietly), was = Text("Measured", c.Estimate ? "Estimated" : "Measured", 14, Quietly);
            // what the law says in white, what was measured in grey, as in its picture below
            TextMeshProUGUI said = Text("Said", c.said, 27, Color.white), measured = Text("Value", (c.Estimate ? "\u2248 " : "") + c.measured, 27, Measured);
            float saidWide = HudKit.Measure(said, said.text).x, measuredWide = HudKit.Measure(measured, measured.text).x, half = Mathf.Max(inner * 0.5f, saidWide + 18);
            if (saidWide + 18 + measuredWide <= inner && half + measuredWide <= inner + 0.5f)
            {
                HudKit.PlaceTopLeft(says.rectTransform, Pad, y, new Vector2(half - 8, 20));
                HudKit.PlaceTopLeft(was.rectTransform, Pad + half, y, new Vector2(inner - half, 20));
                HudKit.PlaceTopLeft(said.rectTransform, Pad, y + 18, new Vector2(saidWide, 34));
                HudKit.PlaceTopLeft(measured.rectTransform, Pad + half, y + 18, new Vector2(measuredWide, 34));
                y += 53;
            }
            else
            {
                HudKit.PlaceTopLeft(says.rectTransform, Pad, y, new Vector2(inner, 20));
                HudKit.PlaceTopLeft(said.rectTransform, Pad, y + 18, new Vector2(inner, 34));
                HudKit.PlaceTopLeft(was.rectTransform, Pad, y + 56, new Vector2(inner, 20));
                HudKit.PlaceTopLeft(measured.rectTransform, Pad, y + 74, new Vector2(inner, 34));
                y += 109;
            }

            if (!string.IsNullOrEmpty(c.unit))
            {
                TextMeshProUGUI unit = Text("Unit", c.unit, 14, Quietly);
                y += Para(unit, Pad, y, inner) + 6;
            }

            TextMeshProUGUI miss = Text("Miss", c.miss, 17, Color.white);
            y += Para(miss, Pad, y, inner) + 4;
            wholes.Add(new Vector2(top, y));
            if (c.fitted)
            {
                TextMeshProUGUI fitted = Text("Fitted", "Its numbers were fitted to these same measurements.", 14, Quietly);
                y += Para(fitted, Pad, y, inner) + 4;
            }

            if (l.Grade == LawGrade.Fell)
            {
                TextMeshProUGUI why = Text("Why", l.why, 15, Plainly);
                why.lineSpacing = 3;
                y += 4;
                y += Para(why, Pad, y, inner) + 4;
            }

            return y + 10;
        }

        /// <summary>The law drawn, with words at both ends of both axes.</summary>
        float Plot(LawCurve c, float y, float inner)
        {
            float from = y;
            TextMeshProUGUI up = Text("Y", Axis(c.y, c.yunit, c.logy) + "\u00A0\u2191", 14, Quietly);
            y += Para(up, Pad, y, inner) + 6;
            TextMeshProUGUI top = Text("Y to", c.yto, 14, Plainly), foot = Text("Y from", c.yfrom, 14, Plainly);
            float margin = Mathf.Ceil(Mathf.Max(HudKit.Measure(top, top.text).x, HudKit.Measure(foot, foot.text).x)) + 8;
            top.alignment = foot.alignment = TextAlignmentOptions.TopRight;
            float band = c.second != null && c.second.Length > 1 ? LawPlot.NameBand : 0, high = plotHigh + 2 * band;
            HudKit.PlaceTopLeft(top.rectTransform, Pad, y + band - 3, new Vector2(margin - 8, 18));
            HudKit.PlaceTopLeft(foot.rectTransform, Pad, y + high - band - 17, new Vector2(margin - 8, 18));
            plot = UiFactory.Rect(into, "Plot").gameObject.AddComponent<LawPlot>();
            HudKit.PlaceTopLeft(plot.rectTransform, Pad + margin, y, new Vector2(inner - margin, high));
            plot.Show(c, turned);
            y += high + 7;
            TextMeshProUGUI left = Text("X from", c.xfrom, 14, Plainly), right = Text("X to", c.xto, 14, Plainly);
            right.alignment = TextAlignmentOptions.TopRight;
            HudKit.PlaceTopLeft(left.rectTransform, Pad + margin, y, new Vector2((inner - margin) * 0.5f, 18));
            HudKit.PlaceTopLeft(right.rectTransform, Pad + margin + (inner - margin) * 0.5f, y, new Vector2((inner - margin) * 0.5f, 18));
            y += 19;
            TextMeshProUGUI along = Text("X", Axis(c.x, c.xunit, c.logx) + "\u00A0\u2192", 14, Quietly);
            along.alignment = TextAlignmentOptions.TopRight;
            y += Para(along, Pad, y, inner);
            // what the stones are, said once
            if (c.points.Length > 0)
            {
                string shade = c.Misses || c.turn != null && c.turn.seek && AnyMisses(c) ? " The shade between: the miss." : "";
                TextMeshProUGUI stones = Text("Stones", (c.guess ? "Grey stones: estimates." : "Grey stones: measured.") + shade, 14, Quietly);
                y += 4 + Para(stones, Pad, y + 4, inner);
            }

            wholes.Add(new Vector2(from, y));
            return y + apart;
        }

        /// <summary>Whether at some value of the number what was measured stands off the line.</summary>
        static bool AnyMisses(LawCurve c)
        {
            foreach (float[][] line in c.turn.lines)
            {
                if (new LawCurve { line = line, points = c.points }.Misses) return true;
            }

            return false;
        }

        /// <summary>
        /// The number one can turn, as wide as the picture: its name and value, a plate for each value with a notch under the book's
        /// own and the smallest and the largest under the ends of the row, and what the law then says. Every value has the same room.
        /// </summary>
        float Turned(LawCurve c, float y, float inner)
        {
            LawTurn t = c.turn;
            TextMeshProUGUI name = Text("Turn", t.name, 15, Plainly);
            valueWords = Text("Turned", Valued(t, 0), 17, Color.white);
            valueWords.alignment = TextAlignmentOptions.TopRight;
            float wide = 0;
            for (int i = 0; i < t.values.Length; i++) wide = Mathf.Max(wide, HudKit.Measure(valueWords, LawUi.Rich(Valued(t, i))).x);
            wide = Mathf.Ceil(wide) + 2;
            float left = inner - wide - 12, named = HudKit.Measure(name, name.text).x;
            // side by side where the name keeps a few short lines, else one over the other
            if (left >= Mathf.Min(named, 100))
            {
                float high = HudKit.Measure(name, name.text, left).y;
                HudKit.PlaceTopLeft(name.rectTransform, Pad, y + 2, new Vector2(left, high));
                HudKit.PlaceTopLeft(valueWords.rectTransform, Pad + inner - wide, y, new Vector2(wide, 24));
                y += Mathf.Max(high + 3, 24);
            }
            else
            {
                y += Para(name, Pad, y, inner) + 2;
                float high = 0;
                for (int i = 0; i < t.values.Length; i++) high = Mathf.Max(high, HudKit.Measure(valueWords, LawUi.Rich(Valued(t, i)), inner).y);
                HudKit.PlaceTopLeft(valueWords.rectTransform, Pad, y, new Vector2(inner, high));
                y += high;
            }

            float hit = ScreenLayout.IsPortrait ? FingerHit : PlateHit;
            plates = UiFactory.Rect(into, "Plates").gameObject.AddComponent<LawPlates>();
            HudKit.PlaceTopLeft(plates.rectTransform, Pad, y, new Vector2(inner, hit));
            plates.Show(t.values.Length, t.start, PlateHigh, PlateGap, Turn);
            // under the ends of the row, clear of the notch: from here to there
            y += 0.5f * (hit + PlateHigh) + 5;
            TextMeshProUGUI least = Text("Least", t.values[0], 14, Quietly), largest = Text("Largest", t.values[t.values.Length - 1], 14, Quietly);
            largest.alignment = TextAlignmentOptions.TopRight;
            HudKit.PlaceTopLeft(least.rectTransform, Pad, y, new Vector2(0.5f * inner, 18));
            HudKit.PlaceTopLeft(largest.rectTransform, Pad + 0.5f * inner, y, new Vector2(0.5f * inner, 18));
            y += 22;

            saysWords = Text("Then", Sentence(t, 0), 16, Color.white);
            float most = 0;
            for (int i = 0; i < t.values.Length; i++) most = Mathf.Max(most, HudKit.Measure(saysWords, LawUi.Rich(Sentence(t, i)), inner).y);
            HudKit.PlaceTopLeft(saysWords.rectTransform, Pad, y, new Vector2(inner, most));
            y += most;
            turnFoot = y + 4;
            Told(t);
            return y + 16;
        }

        /// <summary>The words of an axis; where equal steps along it are ten times each, it says so.</summary>
        static string Axis(string words, string unit, bool tens) =>
            (string.IsNullOrEmpty(unit) || unit == "times" && (words.Contains("= 1") || words.Contains("times")) ? words : words + ", " + unit) + (tens ? ", in steps of ten" : "");

        /// <summary>The same shape in the other tiers: a click leads there.</summary>
        float Kin(Law l, float y, float inner)
        {
            if (l.Kin.Count == 0) return y;
            Bar(Pad, y - 8, inner, 2, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f));
            y += 4;
            TextMeshProUGUI head = Text("Same", Shapes(l), 15, Quietly);
            y += Para(head, Pad, y, inner) + 6;
            foreach (Law kin in l.Kin)
            {
                Law to = kin;
                Button row = LawUi.Bare(into, "Kin", () => Follow(to));
                RectTransform r = (RectTransform)row.transform;
                Image dot = UiFactory.Panel(r, "Dot", LawUi.White(kin.Grade), false);
                dot.pixelsPerUnitMultiplier = 3.6f;
                TextMeshProUGUI n = HudKit.Line(r, "Name", LawUi.Rich(kin.name), 16, Color.white);
                n.textWrappingMode = TextWrappingModes.Normal;
                float h = HudKit.Measure(n, n.text, inner - 24).y;
                HudKit.PlaceTopLeft(r, Pad - 6, y, new Vector2(inner + 12, h + 8));
                HudKit.PlaceTopLeft(dot.rectTransform, 6, 9, new Vector2(9, 9));
                HudKit.PlaceTopLeft(n.rectTransform, 24, 4, new Vector2(inner - 24, h));
                y += h + 10;
            }

            return y + 8;
        }

        /// <summary>
        /// "The same shape:" with its name; on a card one came to by those words the shape that led there is named first, then the
        /// law's own. A law that is itself called as its shape is does not say its name again: there it is the shape's sentence.
        /// </summary>
        string Shapes(Law l)
        {
            LawForm own = l.Forms.Count > 0 ? l.Forms[0] : null, led = null;
            Law before = back.Count > 0 ? back[back.Count - 1] : null;
            if (before != null && before.Kin.Contains(l)) led = l.Forms.Find(before.Forms.Contains);
            string named = led != null ? Called(led) : null;
            if (own != null && own != led) named = named == null ? Called(own) : named + ", " + Called(own);
            return named == null ? "The same shape:" : "The same shape: <color=#" + UiFactory.Hex(Plainly) + ">" + named + "</color>";

            string Called(LawForm f) => Lower(f.name == l.name ? f.says.TrimEnd('.') : f.name);
        }

        static string Lower(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>Signs, limits and sources, folded away until asked.</summary>
        float Rest(Law l, float y, float inner)
        {
            if (!unfolded) return y;

            if (l.signs.Length > 0)
            {
                float column = 0;
                List<TextMeshProUGUI> marks = new List<TextMeshProUGUI>(l.signs.Length);
                foreach (LawSign s in l.signs)
                {
                    TextMeshProUGUI mark = Text("Sign", s.sign, 16, Color.white);
                    marks.Add(mark);
                    column = Mathf.Max(column, HudKit.Measure(mark, mark.text).x);
                }

                column = Mathf.Min(column + 14, inner * 0.3f);
                for (int i = 0; i < l.signs.Length; i++)
                {
                    LawSign s = l.signs[i];
                    TextMeshProUGUI means = Text("Means", string.IsNullOrEmpty(s.unit) ? s.means : s.means + " <color=#" + UiFactory.Hex(Quietly) + ">(" + s.unit + ")</color>", 14, Plainly);
                    HudKit.PlaceTopLeft(marks[i].rectTransform, Pad, y - 1, new Vector2(column - 6, 22));
                    y += Para(means, Pad + column, y, inner - column) + 6;
                }

                y += 8;
            }

            y = Section("It foretells", l.foretells, y, inner);
            y = Section("It holds for", l.holds, y, inner);
            y = Section("It breaks", l.breaks, y, inner);
            y = Section("How far it sees", l.sees, y, inner);
            y = Section("What ends that", l.ends, y, inner);
            if (l.Grade != LawGrade.Fell) y = Section("How sure", l.why, y, inner);
            y = Section("Where it comes from", l.who, y, inner);
            if (l.check != null) y = Section(l.check.Estimate ? "Estimated by" : "Measured by", l.check.source, y, inner);
            if (l.curve != null && !string.IsNullOrEmpty(l.curve.source) && l.curve.source != l.check?.source) y = Section("The drawing", l.curve.source, y, inner);
            return y;
        }

        float Section(string head, string words, float y, float inner)
        {
            if (string.IsNullOrEmpty(words)) return y;
            TextMeshProUGUI h = Text(head, head, 14, Quietly);
            y += Para(h, Pad, y, inner) + 2;
            TextMeshProUGUI t = Text(head + " words", words, 14, Plainly);
            t.lineSpacing = 2;
            return y + Para(t, Pad, y, inner) + 10;
        }

        // ------------------------------------------------------------------ small things

        TextMeshProUGUI Text(string name, string words, float size, Color color) => UiFactory.Text(into, name, LawUi.Rich(words), size, color);

        /// <summary>A text placed at a height and wrapped within a width; returns how high it came out.</summary>
        static float Para(TextMeshProUGUI t, float x, float y, float wide)
        {
            float h = HudKit.Measure(t, t.text, wide).y;
            HudKit.PlaceTopLeft(t.rectTransform, x, y, new Vector2(wide, h));
            return h;
        }

        /// <summary>Words one can click; returns their height.</summary>
        float Link(string name, string words, float x, float y, float wide, float size, Color color, System.Action click)
        {
            words = LawUi.Rich(words);
            Button b = LawUi.Bare(into, name, click);
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.text = words;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.Fill(6, 0, 6, 0);
            Vector2 need = HudKit.Measure(t, words, wide);
            float h = need.y + 6;
            HudKit.PlaceTopLeft((RectTransform)b.transform, x - 6, y - 2, new Vector2(Mathf.Min(need.x, wide) + 14, h));
            LawUi.Hover(b.gameObject, on => t.color = on ? Color.white : color);
            return h;
        }

        void Bar(float x, float y, float w, float h, Color color)
        {
            Image bar = UiFactory.Rect(into, "Bar").gameObject.AddComponent<Image>();
            bar.color = color;
            bar.raycastTarget = false;
            HudKit.PlaceTopLeft(bar.rectTransform, x, y, new Vector2(w, h));
        }
    }
}
