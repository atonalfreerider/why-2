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
    /// lights the stretch of the curve where it works, a click opens its card. In the present it takes only room where nothing is written, at the
    /// right or else at the left; where the column finds none, the line opens the list of all laws of the time, which stands over the picture as a
    /// card does. Closed when the app starts, and nothing of it while a tour, a walk or a film runs.
    /// On an upright screen it unfolds as a sheet from below (<see cref="LawSheet"/>), and in the present the line, "5 rules ›", stands
    /// at the right end of the row of "Back to the clock". The sheet is about what one sees: with another picture it goes.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class LawColumn : GraphModule
    {
        const int SortingOrder = 43;

        const float Wide = 330f, Pad = 14f, FormulaHigh = 40f, FormulaScale = 0.3125f, LineHigh = 30f;

        static readonly Color Framed = new Color(0.8f, 0.83f, 0.9f);

        /// <summary>
        /// Seconds the view must stand before room is looked for; longer in the pictures of what next, whose end values come last
        /// and would be pushed away by a panel that stood there before them.
        /// </summary>
        const float Settle = 0.6f, SettleNext = 2.4f;

        /// <summary>Where no room was found it is looked for again after so long, so many times.</summary>
        const float LookAgain = 1.5f;

        const int Retries = 5;

        /// <summary>No formula is drawn with letters smaller than this (canvas units): where it does not fit, the card has it.</summary>
        const float LeastEm = 14f;

        /// <summary>The widest the column grows on the clock for a long formula; how far it stays from the strands of the next year.</summary>
        const float WidestClock = 430f, FromStrands = 18f;

        public static LawColumn Current { get; private set; }

        GraphRoot root;
        Canvas canvas;
        RectTransform line, column;
        TextMeshProUGUI lineWords;
        UiFade lineFade, columnFade;
        /// <summary>The line's frame: the line in the present's top row has none, it is a word like the one beside it.</summary>
        Image rim, fill, press;
        LawSheet sheet, whole;
        /// <summary>The list of all laws of a time is open; it waits behind a card opened from it. What it was written for.</summary>
        bool all;
        int allShape, allStood;
        float allTop;
        string allKey;
        List<(LawEra era, List<Law> laws)> times = new List<(LawEra, List<Law>)>();
        Color lineColor = Framed, rimColor;
        bool lineHovered, pressedBeside;
        Vector2 pressedAt;
        /// <summary>What was looked at when the sheet came, and the shape of the screen.</summary>
        int stood, shape, turned, closeAt = -1;
        readonly EscapeShield escape = new EscapeShield();
        CausesLayer causes;
        /// <summary>What a sheet let go of as it came, to be given back if one only looked; and whether a rule was followed.</summary>
        Pick heldPick;
        bool heldPlacing, followed;
        /// <summary>How often room is still looked for where none was found, and the shape of the screen the line was placed on.</summary>
        int tries, placedOn;

        readonly List<(RectTransform row, Image ground)> rows = new List<(RectTransform, Image)>();
        readonly List<Rect> taken = new List<Rect>(256), pictured = new List<Rect>(64);
        IReadOnlyList<Law> here;
        string key;
        bool open, forced, wasQuiet, lineLeft, hidPeople, sought, fromTheStart;
        /// <summary>The line has a place, and the column has room.</summary>
        bool placed, roomy;
        CameraPose last;
        string seen;
        Canvas people;
        int signature;
        CameraPose laid;
        float due = -1;
        Vector2 lineSize;
        Law pointed;

        public override int Order => 63;

        /// <summary>The column stands unfolded.</summary>
        public bool Open => open;

        /// <summary>Something of it still stands or is on its way out: a law's card, which takes its place, waits for that.</summary>
        internal bool Leaves => columnFade != null && columnFade.Alpha > 0 || sheet != null && sheet.Light > 0 || whole != null && whole.Light > 0;

        /// <summary>A list of pictures asked for the list of all: it opens as soon as this view's laws are known.</summary>
        bool wanted;

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("What rules here", SortingOrder, transform);

            line = HudKit.FramedPanel(canvas.transform, "Line", 0.93f, true);
            rim = line.GetComponent<Image>();
            rimColor = rim.color;
            fill = line.GetChild(0).GetComponent<Image>();
            Button unfold = LawUi.Bare(line, "Unfold", () => Show(!open || !ScreenLayout.IsPortrait));
            ((RectTransform)unfold.transform).Fill();
            lineWords = unfold.GetComponentInChildren<TextMeshProUGUI>();
            press = (Image)unfold.targetGraphic;
            LawUi.Hover(unfold.gameObject, on => lineHovered = on);
            lineFade = new UiFade(line.gameObject, 0, 4f, true);

            column = HudKit.FramedPanel(canvas.transform, "Column", 1f, true);
            // names in the picture make way for them
            LabelSystem.KeepClear(line);
            LabelSystem.KeepClear(column);
            columnFade = new UiFade(column.gameObject, 0, 6f, true);
            FrontierState.PickedChanged += OnPicked;

            // "rulelist=1": unfolded, as the key does; "rulelist=0": folded
            FrontierShots.Setting("rulelist", v =>
            {
                forced = true;
                Show(v != "0");
            });
            // "lawall=1": the list of all laws of this time; "lawall=0": closed
            FrontierShots.Setting("lawall", v =>
            {
                forced = true;
                wanted = v != "0";
                if (!wanted) All(false);
            });
        }

        public override void OnLoaded(GraphRoot graphRoot) => causes = CausesLayer.Current;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            escape.Drop();
            FrontierState.PickedChanged -= OnPicked;
        }

        /// <summary>Something was chosen beside the list of all or under the upright sheet: its card takes the place.</summary>
        void OnPicked(Pick p)
        {
            if (p == null) return;
            if (open && ScreenLayout.IsPortrait) Show(false);
            if (all) All(false);
        }

        /// <summary>Whether a rect on screen (pixels) meets the line, the column or the sheet as they stand.</summary>
        public bool Covers(Rect r) => Meets(line, lineFade, r) || Meets(column, columnFade, r) || sheet != null && sheet.Covers(r) || whole != null && whole.Covers(r);

        readonly Vector3[] corners = new Vector3[4];

        bool Meets(RectTransform t, UiFade fade, Rect r)
        {
            if (!fade.Shown) return false;
            t.GetWorldCorners(corners);
            return r.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }

        void Show(bool wanted)
        {
            // the column, or the sheet, takes the place of the list of all
            if (wanted && all) All(false);
            if (open == wanted) return;
            open = wanted;
            if (!open)
            {
                Unpoint();
                GiveBack();
            }
            // unfolding: what stands there now is what counts, not what stood when the line was placed
            else if (here != null && here.Count > 0 && root.IsLoaded)
            {
                if (ScreenLayout.IsPortrait) Unroll();
                else
                {
                    due = -1;
                    laid = root.Rig.Pose;
                    Lay();
                    if (!roomy)
                    {
                        open = false;
                        All(true);
                    }
                }
            }

            shape = ScreenLayout.Version;
            turned = ScreenLayout.OrientationVersion;
            closeAt = -1;
            pressedBeside = false;
            HudKit.ReleaseSelection();
        }

        /// <summary>Opens or closes the list of all laws of this time, where the view has times of its own.</summary>
        /// <param name="fromStart">With the laws from before time in front.</param>
        void All(bool opened, bool fromStart = false)
        {
            if (!opened)
            {
                // nothing to close: whoever is typing keeps the keys
                if (!all) return;
                all = false;
                Unpoint();
                GiveBack();
                HudKit.ReleaseSelection();
                // what it lay on counts again for the place of the line
                if (due < 0) due = GraphTime.Now + Settle;
                return;
            }

            times = fromStart ? LawDesk.Book.TimesFromTheStart(key) : LawDesk.Book.Times(key);
            if (times.Count == 0) return;
            fromTheStart = fromStart;
            if (open && ScreenLayout.IsPortrait)
            {
                // it takes the sheet's place: what the sheet let go of comes back when this closes, not under it
                Pick pick = heldPick;
                bool placing = heldPlacing;
                heldPick = null;
                heldPlacing = false;
                Show(false);
                heldPick = pick;
                heldPlacing = placing;
            }
            else
            {
                Show(false);
                LetGo();
            }

            all = true;
            allKey = key;
            allStood = Standing();
            Written();
            whole.ToTop();
            whole.Open();
        }

        void Written()
        {
            allShape = ScreenLayout.Version;
            allTop = Director.PanelPlacement.LegendTop;
            float foot = 0, most = 0;
            if (ScreenLayout.IsPortrait) Room(out foot, out most);
            // made when first asked for, as the sheet is
            whole ??= new LawSheet(transform, () => All(false));
            whole.FillAll(Heading(), times, here, foot, most, Pointing, law => LawDesk.Show(law));
        }

        /// <summary>"All 47 rules of this time"; behind the way "Under it all" what rules under the time is told apart from its own.</summary>
        string Heading()
        {
            int count = 0, under = 0;
            foreach ((LawEra era, List<Law> laws) in times)
            {
                count += laws.Count;
                if (era.id == LawBook.BeforeTime) under = laws.Count;
            }

            // (where before time is one of the view's own times they are rules of it as well)
            if (!fromTheStart || under == 0 || LawDesk.Book.Times(key).Exists(t => t.era.id == LawBook.BeforeTime)) return "All " + count + " rules of this time";
            return under == count ? "The " + under + " rules under it all" : under + " rules under it all, " + (count - under) + " of this time";
        }

        /// <summary>Pointing at a law of a list lights where it works.</summary>
        void Pointing(Law law, bool on)
        {
            if (on)
            {
                pointed = law;
                LawDesk.Point(law);
            }
            else if (pointed == law) Unpoint();
        }

        /// <summary>Where the upright sheet stands and how high it may be.</summary>
        void Room(out float foot, out float most)
        {
            foot = LawCard.SheetFoot(Director.PanelPlacement.LegendTop);
            most = LawCard.SheetMost(foot, out float words);
            // in the present it stops under the whole heading
            if (words > 0) most = Mathf.Min(most, UiFactory.CanvasSize.y - foot - words);
        }

        /// <summary>"all 57 rules of this time ›", the way on from the few to the list; nothing where the view has no times.</summary>
        string AllWords()
        {
            int n = 0;
            foreach ((LawEra _, List<Law> laws) in LawDesk.Book.Times(key)) n += laws.Count;
            return n == 0 ? null : "all " + n + " rules of this time\u00A0\u203A";
        }

        /// <summary>One only looked at the rules: what was chosen or asked as the sheet came stands again.</summary>
        void GiveBack()
        {
            Pick pick = heldPick;
            bool placing = heldPlacing;
            heldPick = null;
            heldPlacing = false;
            // not where a rule was followed, another picture stands, or something else was chosen or asked meanwhile
            if (followed || LawUi.Quiet || Standing() != stood || FrontierState.Picked != null || FrontierState.Placing) return;
            if (placing) FrontierState.Placing = true;
            else if (pick != null) FrontierState.Picked = pick;
        }

        /// <summary>A sheet comes over what stands there: as for a law's card, what was chosen or asked is let go of, and held.</summary>
        void LetGo()
        {
            followed = false;
            if (FrontierHud.Shown)
            {
                if (FrontierMode.Now != Mode.Why)
                {
                    heldPick = FrontierState.Picked;
                    FrontierState.Picked = null;
                }

                heldPlacing = FrontierState.Placing;
                FrontierState.Placing = false;
            }

            stood = Standing();
        }

        /// <summary>The upright sheet comes, written for what one sees.</summary>
        void Unroll()
        {
            LetGo();
            Room(out float foot, out float most);
            // made when first asked for: a wide screen never has it, and no screen has it at the start
            sheet ??= new LawSheet(transform, () => Show(false));
            sheet.Fill(here, foot, most, Pointing, (AllWords(), () => All(true)), key != RootsFrame.View ? () => All(true, true) : (System.Action)null);
            sheet.Open();
        }

        /// <summary>Which picture stands, in one number: the view of the clock, or the present's mode, lens, tab, scene and person.</summary>
        int Standing()
        {
            if (!FrontierHud.Shown) return root.CurrentPreset?.Id.GetHashCode() ?? 0;
            int s = 1 + (int)FrontierMode.Now;
            s = s * 31 + (int)ChainScene.Now;
            s = s * 31 + (int)FrontierState.Lens;
            s = s * 31 + (int)NextState.Picture;
            s = s * 31 + (NextState.Chosen?.GetHashCode() ?? 0);
            return s * 31 + (PersonState.Self?.GetHashCode() ?? 0);
        }

        /// <summary>Where the middle of the row of "Back to the clock" lies, from the foot, in canvas units.</summary>
        bool RowMiddle(out float y)
        {
            RectTransform back = FrontierReadout.BackRow;
            y = 0;
            if (back == null || !back.gameObject.activeInHierarchy) return false;
            back.GetWorldCorners(corners);
            y = 0.5f * (corners[0].y + corners[2].y) / Mathf.Max(canvas.scaleFactor, 1e-3f);
            return true;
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
                // all years side by side: no one year's rules
                if (ChainScene.Now == Scene.Years) return null;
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
                            case NextPicture.Said: return null;
                            case NextPicture.Months: return null;
                            case NextPicture.Holds: return null;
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
            // on an upright screen the line stands over the key to the colours, which grows and shrinks
            if (ScreenLayout.IsPortrait && !FrontierHud.Shown)
                s = (s * 31 + Mathf.RoundToInt(Director.PanelPlacement.LegendTop)) * 31 + Mathf.RoundToInt(Director.PanelPlacement.LegendRow.x);
            if (!FrontierHud.Shown) return s;
            s = s * 31 + (int)FrontierState.Lens;
            s = s * 31 + FrontierState.YearOf(FrontierState.Year);
            s = s * 31 + (int)ChainScene.Now;
            s = s * 31 + (int)NextState.Picture;
            s = s * 31 + (FrontierState.Picked?.GetHashCode() ?? 0);
            s = s * 31 + (PersonState.Self?.GetHashCode() ?? 0);
            return s;
        }

        static bool Apart(CameraPose a, CameraPose b, float share, float degrees)
        {
            float near = share * b.Distance;
            return (a.Target - b.Target).sqrMagnitude > near * near || Mathf.Abs(a.Distance - b.Distance) > near
                || Mathf.Abs(Mathf.DeltaAngle(a.Yaw, b.Yaw)) > degrees || Mathf.Abs(Mathf.DeltaAngle(a.Pitch, b.Pitch)) > degrees;
        }

        /// <summary>Whether the camera is elsewhere than where room was looked for last; the gentle drift of a picture is not.</summary>
        bool Moved() => Apart(root.Rig.Pose, laid, 0.05f, 3);

        /// <summary>A card stands: the line and the column wait behind it.</summary>
        bool Card() => LawCard.Current != null && LawCard.Current.Open || causes != null && causes.Selected != null;

        void Update()
        {
            if (root == null || !root.IsLoaded || LawDesk.Book == null) return;
            float dt = GraphTime.Delta;
            bool quiet = LawUi.Quiet;
            if (quiet && !wasQuiet) Show(false);
            wasQuiet = quiet;

            // what a list of pictures asked to see in spite of a tour holds for the view it was asked in, no further
            string at = root.CurrentPreset?.Id;
            if (at != seen)
            {
                if (seen != null) forced = false;
                seen = at;
            }

            // (over the graph of causes the clock's rules say nothing, nor beside its card)
            string now = quiet && !forced || CauseGraph.CgState.Blend > 0.5f || CauseGraph.CgState.Chosen >= 0 ? null : View();
            int sign = now == null ? 0 : Signature();
            if (sign != signature || now != key)
            {
                // another picture: what stood there may not stand here
                signature = sign;
                if (now != key)
                {
                    All(false);
                    key = now;
                    here = now == null ? null : LawDesk.Book.In(now);
                    Unpoint();
                    // under an open sheet the line stays: it is what closes it
                    placed &= open && ScreenLayout.IsPortrait;
                }

                // while the list is the same the line stays where it is, until it has been looked for anew
                if (ScreenLayout.Version != placedOn) placed = false;
                tries = Retries;
                // in the row at the top it waits for nobody
                due = GraphTime.Now + (InRow ? 0 : FrontierHud.Shown && FrontierMode.Now != Mode.Where && PersonState.Self == null ? SettleNext : Settle);
            }

            // where it must mind what stands there, and the picture has moved enough: looked at again once it has had time to stand
            if (due < 0 && !InRow && (FrontierHud.Shown || ScreenLayout.IsPortrait) && Moved())
            {
                tries = Retries;
                due = GraphTime.Now + Settle;
            }

            // while the camera is on its way nothing is measured
            if (due >= 0 && !InRow && Apart(root.Rig.Pose, last, 0.002f, 0.1f)) due = Mathf.Max(due, GraphTime.Now + 0.3f);
            last = root.Rig.Pose;

            bool any = here != null && here.Count > 0;
            if (any && due >= 0 && GraphTime.Now >= due)
            {
                due = -1;
                laid = root.Rig.Pose;
                Lay();
                placedOn = ScreenLayout.Version;
                // an open column that lost its room folds up into its line
                if (open && !roomy) Show(false);
                // what stood in the way may be on its way out: a few more looks
                if (!(placed && roomy) && tries > 0)
                {
                    tries--;
                    due = GraphTime.Now + LookAgain;
                }
            }

            followed |= (open || all) && LawDesk.Shown != null;

            bool card = Card(), upright = ScreenLayout.IsPortrait;
            // another picture, another shape of the screen, a turning point chosen: the sheet goes, and so does a column that was turned
            // the list of all goes with its view; it is written anew for another shape of the screen, and where the key under it has grown
            if (all && (key != allKey || Standing() != allStood && !card || !any || FrontierState.Placing)) All(false);
            else if (all && (ScreenLayout.Version != allShape || upright && Mathf.Abs(Director.PanelPlacement.LegendTop - allTop) > 1)) Written();
            // once the picture stands: on the way there the view may still change its laws
            if (wanted && any && due < 0)
            {
                wanted = false;
                All(true);
            }

            if (open && (upright && (ScreenLayout.Version != shape || Standing() != stood || !any || causes != null && causes.Selected != null)
                    || ScreenLayout.OrientationVersion != turned))
                Show(false);

            // upright the line stays while the sheet is up: it is the way back too
            // the search's list of hits comes down over the row, and upright over its place: there the line steps aside
            lineFade.Show(any && placed && (upright || !open && !all) && !card && !(upright && FrontierSearch.Listing));
            columnFade.Show(!upright && any && placed && roomy && open && !card);
            lineFade.Tick(dt);
            // what comes back to where a law's card stood waits until that has gone
            float back = LawCard.Current != null && LawCard.Current.Leaves ? 0 : dt;
            columnFade.Tick(back);
            bool stands = any && open && !card && (upright || placed && roomy);
            sheet?.Tick(back, upright && stands);
            bool listed = all && any && !card && !quiet;
            if (all && quiet && !forced) All(false);
            whole?.Tick(back, listed);
            Color ink = lineHovered || upright && open ? Color.white : lineColor;
            if (lineWords.color != ink) lineWords.color = ink;
            People(stands || listed, card);
            if (upright) Beside(stands || listed);

            escape.Stand((stands || listed) && !HudKit.TypingInField() && !Hud.SheetUp);
            if (escape.Pressed)
            {
                if (listed) All(false);
                else Show(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            // in the present's "Why" the same key tells the laws of survival
            if (any && placed && !card && !quiet && kb != null && !HudKit.TypingInField() && kb.lKey.wasPressedThisFrame && !(FrontierHud.Shown && FrontierMode.Now == Mode.Why)
                && root.CurrentPreset?.Id != "lens")
            {
                // (where the column has no room the key opened the list, and closes it)
                if (all && !upright && !roomy) All(false);
                else Show(!open);
            }
        }

        /// <summary>A click beside the upright sheet closes it: not a drag, and not one that opens a card.</summary>
        void Beside(bool stands)
        {
            if (!stands || !PointerInput.Available)
            {
                pressedBeside = false;
                closeAt = -1;
                return;
            }

            if (PointerInput.PressedThisFrame)
            {
                pressedBeside = !HudKit.PointerOverUi();
                pressedAt = PointerInput.Position;
            }

            if (PointerInput.ReleasedThisFrame && pressedBeside)
            {
                pressedBeside = false;
                float slop = 6f * ScreenLayout.UiScale;
                if ((PointerInput.Position - pressedAt).sqrMagnitude <= slop * slop && !HudKit.PointerOverUi()) closeAt = Time.frameCount + 2;
            }

            // two frames on: whatever the click opened has spoken by now
            if (closeAt >= 0 && Time.frameCount >= closeAt)
            {
                closeAt = -1;
                if (LawDesk.Shown == null)
                {
                    Show(false);
                    All(false);
                }
            }
        }

        /// <summary>The list of the people alive stands at the same edge: it steps aside while the column is open.</summary>
        void People(bool aside, bool card)
        {
            if (aside == hidPeople) return;
            if (people == null && !sought)
            {
                sought = true;
                foreach (Canvas c in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (c.name == "FigureTracker") people = c;
                }
            }

            hidPeople = aside;
            // a card that has taken the column's place keeps the list away itself
            if (people != null && (aside || !card)) people.enabled = !aside;
        }

        // ------------------------------------------------------------------ what it says and where it stands

        /// <summary>
        /// How the column can be laid: rows one under another, two beside each other, or all side by side; tight where room is
        /// short; at the last bare, the names and how sure they are without their formulas.
        /// </summary>
        static readonly (int across, bool tight, bool bare)[] Shapes =
            { (1, false, false), (2, false, false), (0, false, false), (1, true, false), (2, true, false), (0, true, false), (1, true, true) };

        /// <summary>Where the tree of what next fills the rest and its head stands over the foot at the left: the small one first.</summary>
        static readonly (int across, bool tight, bool bare)[] SmallFirst = { (1, true, false), (1, false, false), (1, true, true) };

        /// <summary>Where the heads of who stays fill the picture: the small one, and only under them at the foot.</summary>
        static readonly (int across, bool tight, bool bare)[] Small = { (1, true, false), (1, true, true) };

        /// <summary>Upright in the present the line is a word at the right end of the row of "Back to the clock": names make way for it.</summary>
        static bool InRow => FrontierHud.Shown && ScreenLayout.IsPortrait;

        /// <summary>Writes the line and the column for this view, and looks for room for them.</summary>
        void Lay()
        {
            int n = here.Count;
            // words are measured only while they are there to see; the fade puts away what is not to show
            line.gameObject.SetActive(true);
            bool present = FrontierHud.Shown, portrait = ScreenLayout.IsPortrait;
            bool inRow = InRow;
            rim.color = inRow ? Color.clear : rimColor;
            fill.enabled = !inRow;
            // (all but clear: in linear light the least white over black is seen as a grey box)
            press.color = new Color(1, 1, 1, inRow ? 0 : 0.004f);
            lineColor = inRow ? FrontierUi.Quiet : Framed;
            lineWords.fontSize = inRow ? FrontierUi.Small : 15;
            roomy = true;
            if (inRow)
            {
                placed = RowMiddle(out float row);
                if (!placed) return;
                lineWords.text = n + (n == 1 ? " rule \u203A" : " rules \u203A");
                Vector2 need = new Vector2(Mathf.Ceil(HudKit.Measure(lineWords, lineWords.text).x) + 12, LineHigh);
                Place(line, UiFactory.CanvasSize.x - HudKit.PortraitMargin - need.x + 6, row - 0.5f * LineHigh, need);
                return;
            }

            string words = n + (n == 1 ? " rule at work here \u203A" : " rules at work here \u203A");
            bool keyed = !ScreenLayout.IsPortrait && SystemInfo.deviceType != DeviceType.Handheld && !(FrontierHud.Shown && FrontierMode.Now == Mode.Why);
            lineWords.text = keyed ? words + "  <color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">(L)</color>" : words;
            lineSize = new Vector2(Mathf.Ceil(HudKit.Measure(lineWords, lineWords.text).x) + 24, LineHigh);

            Vector2 screen = UiFactory.CanvasSize;
            // on the clock names make way for a panel, but on an upright screen there is no room to make: there it asks, as in the present
            if (present || portrait) Gather();

            // a phone shows less: the first few
            int most = SystemInfo.deviceType == DeviceType.Handheld ? Mathf.Min(n, 4) : n;
            // upright, the key to the colours stands over the bar of views: the line stays over both
            // in the Tree's picture words come at the right foot, some a little later than this line: it stands over their place from the start
            float low = !portrait ? present && FrontierMode.Now == Mode.Why && PersonState.Self == null ? TreeTop - LineHigh : 100 : Mathf.Max(176f, Director.PanelPlacement.LegendTop + 10);
            bool next = present && (key == "next" || key == "next-year") && PersonState.Self == null;
            bool leftFirst = present && (next || key == "stays");

            // the line: upright beside the key to the colours, where that leaves it room, and so on nothing of the picture; else at the right over the bar, a little higher where words
            // stand there, else at the left
            bool lineFound = portrait && !present && BesideKey() || Stand(leftFirst) || Stand(!leftFirst);
            // on the clock it always stands somewhere
            if (!lineFound && !present)
            {
                Place(line, screen.x - HudKit.Margin - lineSize.x, low, lineSize);
                lineFound = true;
                lineLeft = false;
            }

            // upright there is the sheet, and no column
            if (portrait)
            {
                placed = lineFound;
                return;
            }

            column.gameObject.SetActive(true);
            // the column: the first shape and place that lies on nothing, on the side where the line stands
            bool found = false, there = lineLeft;
            // the heads of who stays are no words to mind, yet they are the picture
            bool heads = present && key == "stays";
            (int across, bool tight, bool bare)[] shapes = heads ? Small : next ? SmallFirst : Shapes;
            // the last line, what holds under all of it, stands at the foot of the column; where that leaves it no room (on the map), it goes
            // into the head's row, and where there is none for it there either, the column does without it
            for (int pass = 0; pass < 2 && !found; pass++)
            {
                for (int i = 0; i < shapes.Length && !found; i++)
                {
                    (int across, bool tight, bool bare) = shapes[i];
                    int columns = across == 0 ? most : across;
                    float wide = across == 0 ? 250f : Wide;
                    if (columns > 1 && (most < 3 && across != 0 || columns * wide > screen.x - 2 * HudKit.Margin)) continue;
                    if (columns == 1 && across == 0) continue;
                    // without the present's words to mind, the column is what it is, and as wide as its longest formula asks
                    if (!present && i > 0) break;
                    if (!present) wide = Widest(most);
                    // beside the year's strands, which begin close by
                    else if (next) wide = Wide - FromStrands;
                    Vector2 size = Fill(most, columns, wide, tight, bare, pass == 0);
                    for (int side = 0; side < 2 && !found; side++)
                    {
                        bool left = side == 0 ? lineFound && lineLeft : !(lineFound && lineLeft);
                        // under the year's head there is room down to the foot
                        bool head = present && key == "next-year" && left;
                        float from = heads ? 6f : next && left ? 12f : low;
                        for (int up = 0; up < (heads ? 1 : 10) && !found; up++)
                        {
                            float y = from + up * (head ? 4f : 20f);
                            if (y + size.y > screen.y - 80) break;
                            // under the head that looks along the tree
                            if (head && y + size.y > 0.31f * screen.y) break;
                            Place(column, left ? HudKit.Margin : screen.x - HudKit.Margin - size.x, y, size);
                            found = !present || Under(column) == 0;
                            there = left;
                        }
                    }
                }
            }

            // it unfolds where one clicked: the line stands on the side on which the column has found its room, if it is free there
            if (found && lineFound && there != lineLeft && !Stand(there)) Stand(!there);
            // where the column has none the line leads to the list of all, which stands over the picture; without a list there is no line
            roomy = found;
            placed = lineFound && (found || AllWords() != null);

            bool BesideKey()
            {
                // (a little over the middle of the key's first row: what is written under that may be longer)
                const float over = 7, off = 16;
                Vector2 row = Director.PanelPlacement.LegendRow;
                float x = screen.x - HudKit.Margin - lineSize.x;
                if (row.x <= 0 || row.x + off > x) return false;
                Place(line, x, row.y - 0.5f * LineHigh + over, lineSize);
                lineLeft = false;
                // (the names of the picture make way for it)
                return Under(line, false) == 0;
            }

            bool Stand(bool left)
            {
                for (int up = 0; up < 9; up++)
                {
                    Place(line, left ? HudKit.Margin : screen.x - HudKit.Margin - lineSize.x, low + up * 18f, lineSize);
                    if ((present || portrait) && Under(line) > 0) continue;
                    lineLeft = left;
                    return true;
                }

                return false;
            }
        }

        /// <summary>A width in which every formula of this view keeps its letters large enough.</summary>
        float Widest(int count)
        {
            float wide = Wide;
            for (int i = 0; i < count; i++) wide = Mathf.Max(wide, here[i].formula.w * LeastEm / LawFormula.Letter + 2 * Pad - 8);
            return Mathf.Min(Mathf.Ceil(wide), WidestClock);
        }

        /// <summary>How high the line stands on the Tree of a wide screen, from the foot to its top: lists at the right end above it.</summary>
        internal static float TreeTop => Mathf.Max(100, ChainShiftPanel.FootTop + 8) + LineHigh;

        /// <summary>Puts a panel so far from the left and from the foot (canvas units).</summary>
        static void Place(RectTransform t, float x, float y, Vector2 size) => t.Place(Vector2.zero, Vector2.zero, new Vector2(x, y), size);

        static readonly Color Quietly = new Color(0.66f, 0.69f, 0.76f);

        /// <summary>
        /// The column's rows in so many columns; returns its size. In each: how sure the law is, its formula, its name; bare the name and under
        /// it how sure it is. The way on to all rules stands at the foot, with several columns in the row of the head: there every line counts.
        /// </summary>
        Vector2 Fill(int count, int columns, float wide, bool tight, bool bare, bool atFoot)
        {
            rows.Clear();
            for (int i = column.childCount - 1; i >= 1; i--)
            {
                GameObject old = column.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            float total = wide * columns, top = tight ? 32 : 42;
            TextMeshProUGUI head = HudKit.Line(column, "Head", "What rules here", tight ? 15 : 17, Color.white);
            HudKit.PlaceTopLeft(head.rectTransform, Pad, tight ? 6 : 10, new Vector2(total - 2 * Pad - 34, 24));
            Button close = HudKit.Button(column, "Close", "\u00D7", 18, () => Show(false));
            ((RectTransform)close.transform).Place(Vector2.one, Vector2.one, new Vector2(-6, tight ? -4 : -8), new Vector2(28, 28));
            string every = AllWords();
            float taken = 46;
            if (every != null && columns > 1)
            {
                RectTransform on = Every(every, tight, out float need);
                HudKit.PlaceTopLeft(on, total - 46 - need, tight ? 5 : 9, new Vector2(need, 26));
                taken += need + 8;
            }

            // (the view "The rules" is what holds under all of it)
            bool underIt = key != RootsFrame.View;
            if (underIt && !atFoot)
            {
                float from = Pad + HudKit.Measure(head, head.text).x + 16, room = total - from - taken;
                Button under = LawUi.UnderItAll(column, tight ? 13 : 14, () => All(true, true), out TextMeshProUGUI words);
                if (HudKit.Measure(words, words.text).x + 18 <= room) HudKit.PlaceTopLeft((RectTransform)under.transform, from, tight ? 5 : 9, new Vector2(room, 26));
                else under.gameObject.SetActive(false);
            }

            int per = (count + columns - 1) / columns;
            float tall = top, y = top;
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
                float inner = wide - 2 * Pad, under = tight ? 2 : 5;

                TextMeshProUGUI grade = HudKit.Line(r, "Grade", law.GradeWords, 14, Quietly);
                if (!bare)
                {
                    HudKit.PlaceTopLeft(grade.rectTransform, Pad - 8, under, new Vector2(inner + 8, 18));
                    under += 17;
                }

                // as large as asked and as fits, never with letters too small to read: then it is left to the card
                float room = inner + 8, least = LeastEm / LawFormula.Letter;
                float s = Mathf.Max(least, Mathf.Min(tight ? 0.25f : FormulaScale, room / Mathf.Max(law.formula.w, 1), (tight ? 28f : FormulaHigh) / Mathf.Max(law.formula.h, 1)));
                if (!bare && s * law.formula.w <= room + 0.5f)
                {
                    RawImage formula = LawUi.Formula(r, "Formula");
                    LawUi.Write(formula, law);
                    Vector2 size = new Vector2(law.formula.w * s, law.formula.h * s);
                    HudKit.PlaceTopLeft(formula.rectTransform, Pad - 8, under, size);
                    under += size.y + (tight ? 0 : 4);
                }

                Image dot = UiFactory.Panel(r, "Dot", LawUi.White(law.Grade), false);
                dot.pixelsPerUnitMultiplier = 3.6f;
                TextMeshProUGUI name = HudKit.Line(r, "Name", LawUi.Rich(law.name), tight ? 14 : 15, new Color(0.9f, 0.92f, 0.96f));
                name.textWrappingMode = TextWrappingModes.Normal;
                float h = HudKit.Measure(name, name.text, inner - 8).y;
                HudKit.PlaceTopLeft(dot.rectTransform, Pad - 8, under + 5, new Vector2(9, 9));
                HudKit.PlaceTopLeft(name.rectTransform, Pad + 8, under, new Vector2(inner - 8, h));
                if (bare)
                {
                    HudKit.PlaceTopLeft(grade.rectTransform, Pad + 8, under + h - 1, new Vector2(inner - 8, 18));
                    h += 17;
                }

                float high = under + h + (tight ? 2 : 6);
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
                y += high + (tight ? 0 : 3);
                tall = Mathf.Max(tall, y);
            }

            if (every != null && columns == 1)
            {
                Image bar = UiFactory.Rect(column, "Bar").gameObject.AddComponent<Image>();
                bar.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f);
                bar.raycastTarget = false;
                HudKit.PlaceTopLeft(bar.rectTransform, Pad, tall, new Vector2(total - 2 * Pad, 1.5f));
                float high = tight ? 26 : 32;
                HudKit.PlaceTopLeft(Every(every, tight, out _), 4, tall + 3, new Vector2(total - 8, high));
                tall += high + 3;
            }

            // under everything: what has held since the first instant
            if (underIt && atFoot)
            {
                Image bar = UiFactory.Rect(column, "Bar").gameObject.AddComponent<Image>();
                bar.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f);
                bar.raycastTarget = false;
                HudKit.PlaceTopLeft(bar.rectTransform, Pad, tall + 2, new Vector2(total - 2 * Pad, 1.5f));
                Button under = LawUi.UnderItAll(column, tight ? 13 : 14, () => All(true, true), out TextMeshProUGUI words);
                float high = Mathf.Ceil(HudKit.Measure(words, words.text, total - 24).y) + (tight ? 4 : 10);
                HudKit.PlaceTopLeft((RectTransform)under.transform, 4, tall + 6, new Vector2(total - 8, high));
                tall += high + 6;
            }

            return new Vector2(total, tall + (tight ? 4 : 8));
        }

        /// <summary>The words that lead on to the list of all, and the width they need.</summary>
        RectTransform Every(string says, bool tight, out float wide)
        {
            Button b = LawUi.Bare(column, "All", () => All(true));
            TextMeshProUGUI words = b.GetComponentInChildren<TextMeshProUGUI>();
            words.text = says;
            words.fontSize = tight ? 14 : 15;
            words.color = Framed;
            wide = Mathf.Ceil(HudKit.Measure(words, says).x) + 20;
            return (RectTransform)b.transform;
        }

        // ------------------------------------------------------------------ what is written there already

        /// <summary>Where words stand on screen that are not this module's (pixels): asked when the picture has changed.</summary>
        void Gather()
        {
            taken.Clear();
            pictured.Clear();
            Camera cam = root.Rig.Cam;
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude))
            {
                if (!t.enabled || t.alpha < 0.05f || string.IsNullOrWhiteSpace(t.text) || t.transform.IsChildOf(transform)) continue;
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

                (world ? pictured : taken).Add(Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y)));
            }
        }

        /// <summary>How many of those words, and of the names in the picture, a panel would lie on; or only of the words of the panels.</summary>
        int Under(RectTransform t, bool names = true)
        {
            t.GetWorldCorners(corners);
            float off = 4 * Mathf.Min(1, UiFactory.CanvasScale);
            Rect r = Rect.MinMaxRect(corners[0].x - off, corners[0].y - off, corners[2].x + off, corners[2].y + off);
            int n = 0;
            foreach (Rect word in taken) n += word.Overlaps(r) ? 1 : 0;
            if (!names) return n;
            n += root.Labels.Meets(r) ? 1 : 0;
            foreach (Rect word in pictured) n += word.Overlaps(r) ? 1 : 0;
            return n;
        }
    }
}
