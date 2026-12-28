using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The viewer's hand in what shifts the field (<see cref="ChainShift"/>). Left alone, the tree has weather: now and then one of the
    /// twelve pushes of today goes through it and one line says which; whoever reaches for that line holds it. A word at the foot, or the
    /// key W, holds them one at a time, with their names in a column to choose from. In a year of the past that column says what moved the
    /// tree there from the year before, and in the present another word leads to the same. Under a picked thing stands what pushes it up
    /// and down.
    /// </summary>
    public sealed class ChainShiftPanel : GraphModule
    {
        /// <summary>Under the frontier's own interface.</summary>
        const int SortingOrder = 41;

        /// <summary>Seconds the tree is left alone until a first push goes by, and between two of them; and those the list of the way to today stays by itself.</summary>
        const float First = 25, Again = 40, ListStays = 20;

        /// <summary>The column at the lower right, over the word that opens it: how far it ends over the foot of the screen, one row, and the size of a name in it.</summary>
        const float ColumnFoot = 44, Step = 27, Name = 16;

        const int Whom = 3;

        public override int Order => 79;

        /// <summary>One push in the column.</summary>
        sealed class Row
        {
            public ChainField.Push Push;
            public RectTransform Mark;
            public FrontierWord Word;
            public UiFade Fade;
        }

        /// <summary>Those a push lifts, or sinks, in words one can click.</summary>
        sealed class Whose
        {
            public TextMeshProUGUI Head;
            public readonly FrontierWord[] Names = new FrontierWord[Whom];
        }

        GraphRoot root;
        ChainNet net;
        RectTransform canvas, foot, block, column, links, keep, shelf;
        UiFade footFade, blockFade, columnFade, linksFade;
        FrontierWord open, way, before, after, leave;

        /// <summary>How high from the foot of the canvas the words at the right reach on a wide screen, whether they stand there yet or not.</summary>
        internal static float FootTop { get; private set; }
        /// <summary>How far from the top of the canvas the rows of what pushes a picked thing reach, under its card; 0: none are shown.</summary>
        internal static float Rows { get; private set; }
        TextMeshProUGUI called, side, pace, moat, count, title, number;
        RectTransform sideMark;
        readonly RectTransform[] sides = new RectTransform[3];
        readonly Whose[] whose = { new Whose(), new Whose() };
        readonly List<Row> rows = new List<Row>();
        readonly List<TextMeshProUGUI> heads = new List<TextMeshProUGUI>();
        readonly List<ChainField.Push> listed = new List<ChainField.Push>(), present = new List<ChainField.Push>(), skipped = new List<ChainField.Push>();
        readonly List<ChainNet.Node> some = new List<ChainNet.Node>();
        readonly List<FrontierWord> pushed = new List<FrontierWord>();
        readonly List<TextMeshProUGUI> pushedHeads = new List<TextMeshProUGUI>();

        /// <summary>The years whose pushes one can go through now (0, 0: the twelve of today); those the column names, and whether as they come or side by side.</summary>
        (int from, int to) about;

        (int from, int to, bool coming) span = (-1, -1, false);

        /// <summary>The two years a step has led between last.</summary>
        (int from, int to) step;

        ChainField.Push told, spoken;
        Pushing why, spokenWhy;
        (int from, int to) said;
        ChainNet.Node linked;
        string sentence;

        /// <summary>Seconds the tree has been left alone, that nobody points at a name any more, that the list of the way to today still stays, and until one looks whether what is held can be seen.</summary>
        float still, left, lasts, looks;

        int next, laid = -1, version = -1, at = -1;
        bool test, been, upright, gives;
        Row pointed;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            test = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-frshots" || a.StartsWith("-smoke", StringComparison.Ordinal));
            Canvas made = UiFactory.CreateCanvas("Why, what pushes the field", SortingOrder, transform);
            canvas = (RectTransform)made.transform;
            keep = Hit(canvas, "Hold this");
            keep.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                if (ChainShift.Why == Pushing.Weather) Hold(ChainShift.Now);
            });
            foot = UiFactory.Rect(canvas, "Foot").Fill();
            open = new FrontierWord(foot, "Open", "", FrontierUi.Small, FrontierUi.Plain, Next) { Reach = 10 };
            way = new FrontierWord(foot, "Way", "", FrontierUi.Small, FrontierUi.Quiet, Way) { Reach = 4 };
            for (int i = 0; i < sides.Length; i++) Dress(sides[i] = UiFactory.Rect(foot, "Side " + i), i);
            block = UiFactory.Rect(canvas, "Told").Fill();
            called = Text(block, "Called", 25, FrontierUi.Bright);
            called.fontStyle = FontStyles.Bold;
            called.characterSpacing = -4;
            sideMark = UiFactory.Rect(block, "Mark");
            side = Text(block, "Side", FrontierUi.Small, FrontierUi.Quiet, TextAlignmentOptions.Left);
            pace = Text(block, "Pace", Name, FrontierUi.Plain);
            moat = Text(block, "Moat", FrontierUi.Small, FrontierUi.Quiet);
            for (int k = 0; k < whose.Length; k++)
            {
                whose[k].Head = Text(block, k == 0 ? "Lifts" : "Sinks", 15, FrontierUi.Quiet, TextAlignmentOptions.Left);
                for (int i = 0; i < Whom; i++) whose[k].Names[i] = new FrontierWord(block, (k == 0 ? "Lifts " : "Sinks ") + i, "", 15, k == 0 ? FrontierUi.Bright : FrontierUi.Plain, null) { Reach = 4 };
            }

            before = new FrontierWord(block, "Before", "‹", 22, FrontierUi.Plain, () => Go(-1)) { Reach = 10 };
            after = new FrontierWord(block, "After", "›", 22, FrontierUi.Plain, () => Go(1)) { Reach = 10 };
            count = Text(block, "Count", FrontierUi.Small, FrontierUi.Quiet, TextAlignmentOptions.Center);
            leave = new FrontierWord(block, "Leave", "Back to the tree", FrontierUi.Small, FrontierUi.Quiet, () => ChainScene.Leave()) { Reach = 8 };
            column = UiFactory.Rect(canvas, "Column");
            // the ground of the column takes a press that misses its rows
            Hit(column, "Ground").Fill(-6, -4, -6, -4);
            title = Text(column, "Title", FrontierUi.Small, FrontierUi.Quiet);
            number = Text(column, "Number", FrontierUi.Small, FrontierUi.Plain);
            foreach (TextMeshProUGUI t in new[] { called, pace, moat, number }) t.textWrappingMode = TextWrappingModes.Normal;
            links = UiFactory.Rect(canvas, "Links").Fill();
            // upright the Tree stands right behind these rows: its names keep off them
            shelf = UiFactory.Rect(links, "Rows");
            LabelSystem.KeepClear(shelf);
            footFade = new UiFade(foot.gameObject, 0, 4, true);
            blockFade = new UiFade(block.gameObject, 0, 5, true);
            columnFade = new UiFade(column.gameObject, 0, 4, true);
            linksFade = new UiFade(links.gameObject, 0, 4, true);
        }

        static TextMeshProUGUI Text(Transform parent, string name, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft) =>
            FrontierUi.Bare(HudKit.Line(parent, name, "", size, color, FontStyles.Normal, align));

        /// <summary>A place that takes the pointer and shows nothing.</summary>
        static RectTransform Hit(Transform parent, string name)
        {
            RectTransform place = UiFactory.Rect(parent, name);
            Image hit = place.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            return place;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            net = ChainState.Net;
            if (net == null || ChainField.Now == null || ChainShift.UnderWay.Count == 0)
            {
                net = null;
                return;
            }

            present.AddRange(ChainShift.UnderWay);
            present.Add(ChainShift.Year);
            at = net.Now;
            ChainWords.Before.Add(Sentence);
            ChainScene.Changed += (was, now) =>
            {
                if (was != Scene.Push || now == Scene.Push) return;
                // whoever leaves a push is back where it was held from; whoever goes on to something else is not
                gives = now == Scene.None && ChainShift.Why == Pushing.Held;
                if (!gives) ChainShift.Forget();
                if (ChainShift.Between.to == 0) ChainShift.Hush();
                if (net.Today) About((0, 0));
                lasts = 0;
            };
            ChainState.PickedChanged += () =>
            {
                if (ChainState.Picked != null) ChainScene.End(Scene.Push);
            };
            LabelSystem.KeepClear(column);
        }

        // ---- when the field may be pushed

        /// <summary>The tree, of any year, and nothing else going on.</summary>
        bool Free => FrontierHud.Shown && FrontierMode.Now == Mode.Why && FrontierState.Picked == null && ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null
                     && !ChainShift.Barred && (ChainScene.Now == Scene.None || ChainScene.Now == Scene.Push);

        static bool Touched()
        {
            Mouse m = Mouse.current;
            Keyboard k = Keyboard.current;
            return ChainShiftHand.Down || k != null && k.anyKey.wasPressedThisFrame
                   || m != null && (m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame || Mathf.Abs(m.scroll.ReadValue().y) > 0.01f);
        }

        /// <summary>Somebody points at something, or moves the pointer to find it.</summary>
        bool Points => ChainShiftHand.Moves || ChainShiftHand.Held || FrontierPicks.Hovered != null || root.Labels.Hovered != null || FrontierUi.Pointed > 0;

        static bool Over(RectTransform place) => place.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(place, ChainShiftHand.At);

        /// <summary>A press on the words of a push that goes by, or on one of its names; of a finger that is known only when it lets go.</summary>
        bool Reaches => Over(keep) || Over(open.Rect) || root.Labels.Hovered?.OnClick != null || ChainShiftHand.Down && ChainShiftHand.Touches
                        || Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame && ChainShift.TakesKey;

        void Update()
        {
            if (net == null || !ChainRoot.Ready) return;
            float dt = Mathf.Min(0.1f, GraphTime.Delta);
            ChainShift.Barred = root.TourActive || FrontierWalk.Running || ChainGuide.Running || FrontierState.Placing || ChainScene.Before;
            ChainShift.TakesKey = FrontierHud.Shown && FrontierMode.Now == Mode.Why;
            if (gives)
            {
                gives = false;
                ChainShift.GiveBack();
            }

            // another way of seeing, one's own place, the clock: whoever goes there has left the push. "Show me around" holds one itself.
            if (ChainShift.Why == Pushing.Held && (FrontierState.Lens != Lens.People || ChainShift.Barred && !FrontierWalk.Running || !ChainShift.TakesKey))
            {
                ChainShift.Forget();
                ChainScene.End(Scene.Push);
            }

            // a push that ended by itself leaves the tree to others
            if (ChainScene.Now == Scene.Push && ChainShift.Why == Pushing.None && ChainShift.Between.to == 0) ChainScene.End(Scene.Push);
            bool free = Free, there = ChainRoot.Shown > 0.97f && ChainState.Settled01 >= 1;
            Weather(dt, free, there);
            Hands();
            Point(dt, free && there);
            Closer(dt);
            Listen(dt, free, there);
            Lay();
        }

        /// <summary>Left alone, the tree has weather. Any touch ends it that does not reach for it, and none begins under a hand.</summary>
        void Weather(float dt, bool free, bool there)
        {
            bool calm = free && ChainScene.Resting && FrontierState.Lens == Lens.People && ChainFolkLayer.Forward < 0.1f, touched = Touched();
            if (ChainShift.Why == Pushing.Weather)
            {
                still = 0;
                if (!calm || touched && !Reaches || ChainShiftHand.Dragged && ChainShiftHand.Held || ChainShift.Since > ChainShift.Passes) ChainShift.Hush();
                been |= !touched;
                return;
            }

            if (!calm || !there || touched || Points || ChainShift.Why != Pushing.None)
            {
                still = 0;
                been &= !touched;
                return;
            }

            still += dt;
            if (test && !ChainShift.Soon || still < (ChainShift.Soon ? 2 : been ? Again : First)) return;
            still = 0;
            for (int k = 0; k < ChainShift.UnderWay.Count; k++)
            {
                // from near only what can be seen from there
                ChainField.Push push = ChainShift.UnderWay[(next + k) % ChainShift.UnderWay.Count];
                if (!Seen(push)) continue;
                next += k + 1;
                ChainShift.Show(push, Pushing.Weather);
                return;
            }
        }

        /// <summary>One of those a push lifts or sinks stands in the picture.</summary>
        bool Seen(ChainField.Push push)
        {
            for (int k = 0; k < 2; k++)
            {
                ChainShift.Named(push, k == 0, some);
                for (int i = 0; i < some.Count && i < Whom; i++)
                {
                    Vector3 p = root.Rig.Cam.WorldToViewportPoint(ChainRoot.ToWorld(ChainShift.Place(some[i]).at));
                    if (p.z > 0 && p.x > 0.04f && p.x < 0.96f && p.y > 0.12f && p.y < 0.9f) return true;
                }
            }

            return false;
        }

        /// <summary>Keys, and a click on nothing.</summary>
        void Hands()
        {
            Keyboard k = Keyboard.current;
            bool held = ChainShift.Why == Pushing.Held;
            if (k != null && ChainShift.TakesKey && !HudKit.TypingInField() && !ChainShift.Barred)
            {
                if (k.wKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.shiftKey.isPressed)
                {
                    if (ChainShift.Between.to != 0) ChainShift.Skip();
                    else Next();
                }
                else if (held && k.rightArrowKey.wasPressedThisFrame) Go(1);
                else if (held && k.leftArrowKey.wasPressedThisFrame) Go(-1);
            }

            if (!ChainShiftHand.Up || ChainShiftHand.Dragged) return;
            if (ChainShift.Between.to != 0)
            {
                // who clicks while the years are being pushed has seen enough
                if (ChainShift.Waits > 0.3f) ChainShift.Skip();
                return;
            }

            bool weather = ChainShift.Why == Pushing.Weather, finger = ChainShiftHand.Touches;
            if (!held && !(weather && finger) || OverUi()) return;
            // a finger on a name does what a click on it does
            if (finger ? root.Labels.ClickAt(ChainShiftHand.At) : FrontierPicks.Hovered != null || FrontierUi.Pointed > 0 || root.Labels.Hovered?.OnClick != null) return;
            if (held) ChainScene.Leave();
            else ChainShift.Hush();
        }

        static readonly List<RaycastResult> under = new List<RaycastResult>();

        static bool OverUi()
        {
            if (!ChainShiftHand.Touches) return HudKit.PointerOverUi();
            if (EventSystem.current == null) return false;
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = ChainShiftHand.At }, under);
            return under.Count > 0;
        }

        /// <summary>The next one, the first if none is held; comes from the word at the foot and from the key.</summary>
        void Next()
        {
            if (ChainShift.Why == Pushing.Held) Go(1);
            else if (ChainShift.Why == Pushing.Weather || ChainShift.Why == Pushing.Pointed) Hold(ChainShift.Now);
            else
            {
                About(net.Today ? (0, 0) : about);
                if (Pushes.Count > 0) Hold(Pushes[0]);
            }
        }

        /// <summary>In the present: what moved the tree to it from the year before.</summary>
        void Way()
        {
            About((Before(net.Now), net.Moments[net.Now].year));
            if (Pushes.Count > 0) Hold(Pushes[0]);
        }

        void Go(int by)
        {
            int at = -1;
            for (int i = 0; i < Pushes.Count; i++)
            {
                if (Pushes[i] == ChainShift.Now) at = i;
            }

            if (Pushes.Count > 0) Hold(Pushes[(at + by + Pushes.Count) % Pushes.Count]);
        }

        void Hold(ChainField.Push push)
        {
            ChainShift.Hold(push);
            looks = 0.3f;
        }

        /// <summary>From so near that none of those can be seen whom it moves, the way leads back to the whole tree.</summary>
        void Closer(float dt)
        {
            if (looks <= 0) return;
            looks -= dt;
            if (looks <= 0 && ChainShift.Why == Pushing.Held && ChainShift.Now != ChainShift.Year && !root.Rig.Flying && !Seen(ChainShift.Now) && ChainRoot.Distance < 0.93f * ChainRoot.Far) root.Rig.FlyTo(ChainRoot.Opening(), 1.4f);
        }

        /// <summary>Those one can hold now, in the order of the column.</summary>
        IReadOnlyList<ChainField.Push> Pushes => about.to == 0 ? present : listed;

        int Before(int moment) => moment > 0 ? net.Moments[moment - 1].year : 0;

        /// <summary>From here on one goes through what moved the tree between two years: from above, from below, by a state's hand; of each the largest first.</summary>
        void About((int from, int to) years, IReadOnlyList<ChainField.Push> only = null)
        {
            if (years == about && only == null) return;
            about = years;
            listed.Clear();
            if (years.to == 0 || years.from <= 0) return;
            if (only != null && only.Count > 0) listed.AddRange(only);
            else
            {
                foreach (ChainField.Push p in ChainField.Now.Pushes)
                {
                    if (p.from >= years.from && p.to <= years.to) listed.Add(p);
                }
            }

            Dictionary<ChainField.Push, float> large = new Dictionary<ChainField.Push, float>();
            foreach (ChainField.Push p in listed) large[p] = ChainShift.Weighs(p);
            listed.Sort((a, b) => ChainShift.Group(a) != ChainShift.Group(b) ? ChainShift.Group(a).CompareTo(ChainShift.Group(b)) : large[a] != large[b] ? large[b].CompareTo(large[a]) : string.CompareOrdinal(a.name, b.name));
        }

        /// <summary>In a list of the past: whom the pointer is over in the column goes through the tree at once.</summary>
        void Point(float dt, bool may)
        {
            Row over = null;
            foreach (Row r in rows)
            {
                if (r.Word.Hovered) over = r;
            }

            if (span.to == 0 || span.coming || !may || ChainShift.Why == Pushing.Held || ChainShift.Why == Pushing.Step)
            {
                if (pointed != null && ChainShift.Why == Pushing.Pointed) ChainShift.Hush();
                pointed = null;
                left = 0;
                return;
            }

            if (over != null)
            {
                left = 0.25f;
                if (lasts > 0) lasts = ListStays;
                if (over != pointed || ChainShift.Now == null) ChainShift.Show(over.Push, Pushing.Pointed);
                pointed = over;
            }
            else if (pointed != null && (left -= dt) <= 0)
            {
                pointed = null;
                if (ChainShift.Why == Pushing.Pointed) ChainShift.Hush();
            }
        }

        // ---- what is said

        /// <summary>The two lines at the top left. The same string as long as it says the same: between two years only the names under it change.</summary>
        string Sentence()
        {
            ChainField.Push now = ChainShift.Now;
            Pushing on = ChainShift.Why;
            (int from, int to) years = on == Pushing.Step ? ChainShift.Between : (0, 0);
            if (on == Pushing.None || on == Pushing.Pointed || now == null && on != Pushing.Step) sentence = null;
            else if (sentence == null || on != why || years != said || on != Pushing.Step && now != told)
            {
                sentence = on == Pushing.Weather ? ChainShiftWords.Weather(now) : on == Pushing.Step ? ChainShiftWords.Title(years.from, years.to) + ":<b></b>" : ChainShiftWords.Head(now);
            }

            (told, why, said) = (now, on, years);
            return sentence;
        }

        /// <summary>What is on the screen, and what it says.</summary>
        void Listen(float dt, bool free, bool there)
        {
            ChainField.Push now = ChainShift.Now;
            Pushing on = ChainShift.Why;
            bool tall = ScreenLayout.IsPortrait, held = on == Pushing.Held && now != null, steps = on == Pushing.Step, weather = on == Pushing.Weather;
            if (tall != upright || version != ScreenLayout.Version)
            {
                upright = tall;
                version = ScreenLayout.Version;
                laid = -1;
                sentence = null;
                spokenWhy = Pushing.None;
            }

            Arrive(dt, there, held);
            bool past = about.to != 0;
            (int, int, bool) wanted = steps ? (ChainShift.Between.from, ChainShift.Between.to, true) : (about.from, about.to, false);
            // the names there are must be gone before others come
            if (wanted != span && columnFade.Alpha < 0.02f) Build(wanted);
            bool lists = span.coming || held || (net.Today ? lasts > 0 : past && there);
            columnFade.Show(wanted == span && rows.Count > 0 && free && !upright && lists);
            ChainShiftLayer.Covered = columnFade.Shown ? (HudKit.Margin + ChainReasons.Column + 24) / UiFactory.CanvasSize.x : 0;
            blockFade.Show(free && (held || steps));
            bool rest = free && there && on == Pushing.None && ChainScene.Now == Scene.None && FrontierState.Lens == Lens.People && !(net.Today && columnFade.Alpha > 0.02f);
            footFade.Show(weather || rest && (net.Today || upright && net.Now > 0));
            if (footFade.Shown || laid < 0) Say(open, weather ? "Hold this ›" : net.Today ? $"{ChainShift.UnderWay.Count} forces push the economy now ›" : past ? ChainShiftWords.Title(about.from, about.to) + " ›" : "");
            way.Show(net.Today && !weather && net.Now > 0);
            if (footFade.Shown && net.Today) Say(way, ChainShiftWords.Title(Before(net.Now), net.Moments[net.Now].year) + " ›");
            if (keep.gameObject.activeSelf != weather) keep.gameObject.SetActive(weather);
            if (held || steps) Tell(now, on);
            foreach (Row r in rows)
            {
                // while the pushes come one after the other their names come with them
                bool lit = r.Push == now && !weather;
                r.Word.Rest = lit ? FrontierUi.Bright : FrontierUi.Quiet;
                if (lit || !span.coming) r.Fade.Show(true);
                r.Fade.Tick(dt);
                r.Word.Tick(dt);
            }

            string counts = span.to != 0 && pointed != null ? ChainShiftWords.Number(pointed.Push) : "";
            if (counts.Length > 0 && number.text != counts) number.text = counts;
            number.color = new Color(FrontierUi.Plain.r, FrontierUi.Plain.g, FrontierUi.Plain.b, Mathf.MoveTowards(number.color.a, counts.Length > 0 ? 1 : 0, 6 * dt));
            Pushed();
            footFade.Tick(dt);
            blockFade.Tick(dt);
            columnFade.Tick(dt);
            linksFade.Tick(dt);
            foreach (FrontierWord w in new[] { open, way, before, after, leave }) w.Tick(dt);
            foreach (Whose w in whose)
            {
                foreach (FrontierWord n in w.Names) n.Tick(dt);
            }

            foreach (FrontierWord w in pushed) w.Tick(dt);
        }

        /// <summary>In another year the list is another one: after a step over several years it keeps the years and the pushes that were told.</summary>
        void Arrive(float dt, bool there, bool held)
        {
            (int from, int to) between = ChainShift.Between;
            if (between.to != 0)
            {
                if (between == step) return;
                step = between;
                skipped.Clear();
                skipped.AddRange(ChainShift.Listing);
                return;
            }

            if (net.Now != at)
            {
                at = net.Now;
                int year = net.Moments[at].year;
                bool came = step.to == year;
                About(came ? step : net.Today ? (0, 0) : (Before(at), year), came ? skipped : null);
                lasts = came && net.Today ? ListStays : 0;
                step = default;
            }

            if (lasts <= 0 || held) return;
            // it goes by itself, and at any touch that is not for it
            if (there) lasts -= dt;
            if (Touched() && !Over(column)) lasts = 0;
            if (lasts <= 0) About((0, 0));
        }

        static void Say(FrontierWord word, string text)
        {
            if (word.Text.text != text) word.Text.text = text;
        }

        static void Say(TextMeshProUGUI line, string text)
        {
            if (line.text != text) line.text = text;
        }

        /// <summary>
        /// Under the sentence. Of a push that is held: from which side it comes and since when, how fast it goes, whom it lifts and sinks, and what
        /// a moat is worth. Between two years only what it was and its one number, and in the end what came of it.
        /// </summary>
        void Tell(ChainField.Push push, Pushing on)
        {
            if (spoken == push && spokenWhy == on) return;
            (spoken, spokenWhy) = (push, on);
            laid = -1;
            bool steps = on == Pushing.Step, ends = push == ChainShift.Outcome;
            (int from, int to) years = ChainShift.Between;
            Say(called, !steps ? "" : push == null ? ChainShiftWords.Widens(Before(net.Moments.Count - 1)) : ends ? ChainShiftWords.Outcome() : ChainShiftWords.Dated(push));
            Say(side, steps ? "" : ChainShiftWords.Side(push));
            sideMark.gameObject.SetActive(side.text.Length > 0);
            if (!steps) Dress(sideMark, ChainShift.Group(push));
            Say(pace, push == null || ends ? "" : steps ? ChainShiftWords.Number(push) : ChainShiftWords.Pace(push));
            int all = 0;
            for (int k = 0; k < whose.Length; k++)
            {
                some.Clear();
                if (!steps) ChainShift.Named(push, k == 0, some);
                all += some.Count;
                int put = 0;
                for (; put < some.Count && put < Whom; put++)
                {
                    ChainNet.Node n = some[put];
                    Say(whose[k].Names[put], ChainShift.NameOf(n, some));
                    whose[k].Names[put].Act = () => FrontierState.Picked = ChainLayer.PickOf(n);
                }

                // the past has things that never were a part of this tree
                string[] others = steps ? Array.Empty<string>() : k == 0 ? push.upNames : push.downNames;
                for (int i = 0; i < others.Length && put < Whom; i++, put++)
                {
                    Say(whose[k].Names[put], char.ToUpperInvariant(others[i][0]) + others[i].Substring(1));
                    whose[k].Names[put].Act = null;
                }

                Say(whose[k].Head, push == ChainShift.Year ? k == 0 ? "Won" : "Lost" : steps ? "" : Does(push, k == 0));
                whose[k].Head.gameObject.SetActive(put > 0);
                for (int i = 0; i < Whom; i++) whose[k].Names[i].Show(i < put);
            }

            bool nobody = !steps && all == 0;
            foreach (Whose w in whose)
            {
                if (!nobody) continue;
                w.Head.gameObject.SetActive(false);
                foreach (FrontierWord n in w.Names) n.Show(false);
            }

            Say(moat, ends ? ChainShiftWords.Uncounted(years.to) : steps ? "" : nobody ? ChainShiftWords.Nobody(push) : ChainShiftWords.Moat(push) ?? "");
            int place = 0;
            for (int i = 0; i < Pushes.Count; i++)
            {
                if (Pushes[i] == push) place = i + 1;
            }

            bool goes = !steps && Pushes.Count > 1;
            before.Show(goes);
            after.Show(goes);
            leave.Show(!steps);
            int many = about.to == 0 ? ChainShift.UnderWay.Count : Pushes.Count;
            Say(count, !goes ? "" : push == ChainShift.Year ? $"all {many}" : $"{place} of {many}");
        }

        /// <summary>What a push does to those it reaches: today it does it still, in the past it did.</summary>
        static string Does(ChainField.Push push, bool lifts)
        {
            bool now = push.since > 0;
            return lifts ? now ? "Lifts" : "Lifted" : ChainShift.HoldsBack(push) ? now ? "Holds back" : "Held back" : now ? "Sinks" : "Sank";
        }

        /// <summary>The colour of the side a push comes from: knowledge blue, the living ground green over red, a state steel.</summary>
        static void Dress(RectTransform mark, int group)
        {
            for (int i = mark.childCount - 1; i >= 0; i--) Destroy(mark.GetChild(i).gameObject);
            mark.sizeDelta = new Vector2(12, 12);
            if (group == 3) return;
            if (group == 1)
            {
                Image life = FrontierUi.Picture(mark, "Life", FrontierMark.Disc, GraphStyle.Life, 8), matter = FrontierUi.Picture(mark, "Matter", FrontierMark.Disc, GraphStyle.Matter, 8);
                life.rectTransform.anchoredPosition = new Vector2(0, 3);
                matter.rectTransform.anchoredPosition = new Vector2(0, -3);
            }
            else FrontierUi.Picture(mark, "Side", FrontierMark.Disc, group == 0 ? GraphStyle.Humans : Color.Lerp(FrontierLaw.State, Color.white, 0.25f), 11);
        }

        // ---- the column

        void Build((int from, int to, bool coming) of)
        {
            span = of;
            foreach (Row r in rows) Destroy(r.Word.Rect.parent.gameObject);
            foreach (TextMeshProUGUI h in heads) Destroy(h.gameObject);
            rows.Clear();
            heads.Clear();
            pointed = null;
            laid = -1;
            // letters can only be measured where they can be seen
            column.gameObject.SetActive(true);
            bool past = span.to != 0 && !span.coming;
            title.text = span.coming ? "" : past ? ChainShiftWords.Title(span.from, span.to) : "What pushes the economy now";
            int group = -1;
            foreach (ChainField.Push p in span.coming ? ChainShift.Telling : Pushes)
            {
                if (past && ChainShift.Group(p) != group)
                {
                    group = ChainShift.Group(p);
                    TextMeshProUGUI head = Text(column, "Side " + group, FrontierUi.Small, FrontierUi.Quiet);
                    head.text = group == 0 ? "From above" : group == 1 ? "From below" : "By a state's hand";
                    heads.Add(head);
                }

                RectTransform line = UiFactory.Rect(column, p.name), mark = UiFactory.Rect(line, "Mark");
                Dress(mark, ChainShift.Group(p));
                Row row = new Row
                {
                    Push = p, Mark = mark, Word = new FrontierWord(line, "Name", p.name, Name, FrontierUi.Quiet, span.coming ? null : () => Hold(p)) { Reach = 1 },
                    Fade = new UiFade(line.gameObject, span.coming ? 0 : 1, 4, true)
                };
                row.Word.Text.alignment = TextAlignmentOptions.Left;
                row.Word.Text.margin = new Vector4(6, 0, 0, 0);
                rows.Add(row);
            }
        }

        // ---- where it stands

        void Lay()
        {
            Vector2 at = FrontierWalk.RowAt, size = UiFactory.CanvasSize;
            int now = Hash(at, size);
            if (now == laid) return;
            laid = now;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float low, out float high);
            float m = upright ? HudKit.PortraitMargin : HudKit.Margin;
            LayFoot(size, m, low);
            HudKit.PlaceTopLeft(keep, at.x - 8, at.y - 86, new Vector2(upright ? size.x - m : 470, 84));
            if (upright) LayTall(at, size, m, low);
            else LayWide(at);
            LayColumn(size, m, low);
            LayLinks(m);
        }

        int Hash(Vector2 at, Vector2 size)
        {
            unchecked
            {
                int h = at.GetHashCode() * 31 + size.GetHashCode();
                h = h * 31 + (spoken != null ? spoken.name.GetHashCode() : 0);
                h = h * 31 + (int)spokenWhy + rows.Count * 7 + span.to + (span.coming ? 5000 : 0);
                h = h * 31 + open.Text.text.GetHashCode() + number.text.GetHashCode();
                h = h * 31 + way.Text.text.GetHashCode();
                h = h * 31 + (column.gameObject.activeSelf ? 2 : 0) + (links.gameObject.activeSelf ? 1 : 0);
                h = h * 31 + (linked != null ? linked.Index + 1 : 0) + Mathf.RoundToInt(ChainReasons.Foot);
                return h & 0x7fffffff;
            }
        }

        /// <summary>The three sides pushes come from, and the word that leads to them; over it the word that leads to those of the last years.</summary>
        void LayFoot(Vector2 size, float m, float low)
        {
            // the button "Place me" stands in the row at the foot, so far to the right of its middle
            const float Button = 411, Marks = 54;
            float x = upright ? m : size.x - m - open.Fit() - Marks, y = upright ? size.y - low - 224 : size.y - 68;
            if (!upright && x < 0.5f * size.x + Button + 16) y -= 38;
            for (int i = 0; i < sides.Length; i++) sides[i].Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x + 6 + 15 * i, -y), new Vector2(12, 12));
            open.Place(x + Marks, y);
            way.Place(upright ? m : size.x - m - way.Fit(), y - 27);
            FootTop = upright ? 0 : size.y - y + 27 + 14;
        }

        /// <summary>
        /// Beside each other, with room between, and how many lines that took: none if nobody fits, and then the heading stays away too.
        /// Who does not fit goes to a next line, so far below, where there may be more than one; else stays away.
        /// </summary>
        static int Along(Whose w, float x, float y, float end, float next = 0)
        {
            if (!w.Head.gameObject.activeSelf) return 0;
            float wide = Mathf.Max(42, HudKit.Measure(w.Head, w.Head.text).x);
            HudKit.PlaceTopLeft(w.Head.rectTransform, x, y - 13, new Vector2(wide + 2, 26));
            x += wide + 12;
            float from = x;
            int lines = 0;
            foreach (FrontierWord n in w.Names)
            {
                if (!n.Rect.gameObject.activeSelf) continue;
                n.Text.fontSize = 15;
                float to = n.Place(x, y);
                if (lines > 0 && to > end && next > 0)
                {
                    lines++;
                    y += next;
                    to = n.Place(from, y);
                }
                else if (lines == 0 && to > end)
                {
                    n.Text.fontSize = FrontierUi.Small;
                    to = n.Place(x, y);
                }

                if (to > end + (lines > 0 ? 0 : 10)) n.Show(false);
                else
                {
                    lines = Mathf.Max(lines, 1);
                    x = to + 20;
                }
            }

            if (lines == 0) w.Head.gameObject.SetActive(false);
            return lines;
        }

        void LayWide(Vector2 at)
        {
            float x = at.x, y = at.y + 12;
            if (called.text.Length > 0)
            {
                y = PlaceCalled(at, 460) + 9;
                pace.fontSize = 18;
            }
            else
            {
                pace.fontSize = Name;
                sideMark.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x + 6, -y), new Vector2(12, 12));
                HudKit.PlaceTopLeft(side.rectTransform, x + 20, y - 13, new Vector2(430, 26));
                y += side.text.Length > 0 ? 18 : -6;
            }

            Vector2 box = pace.text.Length > 0 ? FrontierUi.Balanced(pace, 440) : Vector2.zero;
            HudKit.PlaceTopLeft(pace.rectTransform, x, y, box);
            y += pace.text.Length > 0 ? box.y + 24 : 14;
            foreach (Whose w in whose)
            {
                if (Along(w, x, y, x + 520) > 0) y += 26;
            }

            // short lines: beside a long one the tree has no room
            if (moat.text.Length > 0)
            {
                box = FrontierUi.Balanced(moat, 300);
                HudKit.PlaceTopLeft(moat.rectTransform, x, y - (called.text.Length > 0 ? 12 : 6), box);
                y += box.y + 10;
            }

            leave.Place(x, y + 14);
            before.Rect.gameObject.SetActive(false);
            after.Rect.gameObject.SetActive(false);
            count.gameObject.SetActive(false);
        }

        /// <summary>
        /// Between two years: what it was, in the room the sentence leaves in its second line, the larger, the more it moved. Returns where
        /// its last line ends.
        /// </summary>
        float PlaceCalled(Vector2 at, float width)
        {
            bool push = spoken != null && spoken != ChainShift.Outcome;
            // the sentence's own second line
            float full = upright ? 20 : 25, size = push ? Mathf.Lerp(0.86f, 1.14f, ChainShift.Large) * full : 0.88f * full;
            called.fontSize = full;
            float line = HudKit.Measure(called, "Ag").y;
            called.fontSize = size;
            Vector2 box = HudKit.Measure(called, called.text, width);
            float top = at.y - 14 - line + 0.8f * (line - HudKit.Measure(called, "Ag").y);
            HudKit.PlaceTopLeft(called.rectTransform, at.x, top, new Vector2(width, box.y));
            return top + box.y;
        }

        /// <summary>On a phone the ring stands right under the sentence: what is left to say of a push that is held has the place of the key at the foot, close under the roots.</summary>
        void LayTall(Vector2 at, Vector2 size, float m, float low)
        {
            const float Line = 23;
            float y = size.y - low - 149, end = size.x - m;
            if (called.text.Length > 0)
            {
                // name and number together, right under the years
                y = PlaceCalled(at, end - m) + 3;
                pace.fontSize = Name;
                HudKit.PlaceTopLeft(pace.rectTransform, m, y, new Vector2(end - m, 24));
                HudKit.PlaceTopLeft(moat.rectTransform, m, y, new Vector2(end - m, 40));
                count.gameObject.SetActive(false);
                return;
            }

            // a year of the past stands large at the right, and under it whose it is
            bool past = !net.Today;
            float room = end - (past ? 142 : 0);
            count.gameObject.SetActive(true);
            pace.fontSize = Name;
            // the names end before the year or the world, which stand large at the right
            for (int k = whose.Length - 1; k >= 0; k--)
            {
                int lines = Along(whose[k], m, y, end - 142, Line);
                // once more, so much higher as it took further lines
                if (lines > 1) Along(whose[k], m, y - (lines - 1) * Line, end - 142, Line);
                y -= lines * Line;
            }

            y += 10;
            if (moat.text.Length > 0)
            {
                Vector2 lines = FrontierUi.Balanced(moat, room - m);
                y -= lines.y + 2;
                HudKit.PlaceTopLeft(moat.rectTransform, m, y, lines);
            }

            if (pace.text.Length > 0)
            {
                Vector2 lines = FrontierUi.Balanced(pace, room - m);
                y -= lines.y + 2;
                HudKit.PlaceTopLeft(pace.rectTransform, m, y, lines);
            }

            // and the row that leads on stands clear of it
            y = Mathf.Min(y - 12, past ? size.y - low - 226 : size.y);
            sideMark.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(m + 6, -y), new Vector2(12, 12));
            HudKit.PlaceTopLeft(side.rectTransform, m + 20, y - 13, new Vector2(320, 26));
            HudKit.PlaceTopLeft(count.rectTransform, end - 94, y - 13, new Vector2(64, 26));
            HudKit.PlaceTopLeft(before.Rect, end - 122, y - 15, new Vector2(34, 30));
            HudKit.PlaceTopLeft(after.Rect, end - 30, y - 15, new Vector2(34, 30));
            leave.Place(m, y - 30);
        }

        void LayColumn(Vector2 size, float m, float low)
        {
            if (!column.gameObject.activeSelf) return;
            const float Wide = ChainReasons.Column;
            float y = 0;
            HudKit.PlaceTopLeft(title.rectTransform, 0, y, new Vector2(Wide, 22));
            bool sides = span.to != 0 && !span.coming;
            y += sides ? 32 : span.coming ? 0 : 30;
            int head = 0, group = -1;
            foreach (Row r in rows)
            {
                if (sides && ChainShift.Group(r.Push) != group)
                {
                    if (group >= 0) y += 10;
                    group = ChainShift.Group(r.Push);
                    HudKit.PlaceTopLeft(heads[head++].rectTransform, 0, y, new Vector2(Wide, 20));
                    y += 22;
                }

                if (r.Push == ChainShift.Year) y += 12;
                HudKit.PlaceTopLeft((RectTransform)r.Word.Rect.parent, 0, y, new Vector2(Wide, Step));
                r.Mark.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6, 0), new Vector2(12, 12));
                // the whole of its row takes the press
                HudKit.PlaceTopLeft(r.Word.Rect, 14, 0, new Vector2(Wide - 14, Step));
                y += Step;
            }

            Vector2 box = HudKit.Measure(number, "A\nA", Wide);
            if (sides) HudKit.PlaceTopLeft(number.rectTransform, 0, y + 10, new Vector2(Wide, box.y));
            float tall = y + (sides ? 14 + box.y : 0);
            // and above the line about the rules at work, which stands at this foot too
            HudKit.PlaceTopLeft(column, size.x - m - Wide, size.y - Mathf.Max(low + ColumnFoot, Laws.LawColumn.TreeTop + 8) - tall, new Vector2(Wide, tall));
        }

        // ---- what pushes a picked thing

        void Pushed()
        {
            ChainNet.Node main = FrontierHud.Shown && FrontierMode.Now == Mode.Why && ChainState.Shock == null && ChainScene.Now == Scene.None && !ChainShift.Barred ? ChainState.Main : null;
            linksFade.Show(main != null && pushed.Count > 0 && linked == main && ChainReasons.Foot > 0);
            Rows = main != null && linked == main && pushedHeads.Count > 0 ? ChainReasons.Foot + Tall(pushedHeads.Count) : 0;
            if (main == null || main == linked) return;
            linked = main;
            links.gameObject.SetActive(true);
            foreach (FrontierWord w in pushed) Destroy(w.Rect.gameObject);
            foreach (TextMeshProUGUI h in pushedHeads) Destroy(h.gameObject);
            pushed.Clear();
            pushedHeads.Clear();
            for (int k = 0; k < 2; k++)
            {
                int many = 0;
                bool holds = true;
                TextMeshProUGUI head = null;
                foreach (ChainField.Push p in Of(net))
                {
                    if (many == 2 || !Moves(net, p, k == 0, main)) continue;
                    if (many++ == 0)
                    {
                        pushedHeads.Add(head = Text(links, k == 0 ? "Up" : "Down", FrontierUi.Small, FrontierUi.Quiet, TextAlignmentOptions.Left));
                        // no name of the tree runs through these rows
                        LabelSystem.KeepClear(head.rectTransform);
                    }

                    holds &= k == 1 && ChainShift.HoldsBack(p);
                    head.text = k == 0 ? "Pushed up by" : holds ? "Held back by" : "Pushed down by";
                    pushed.Add(new FrontierWord(links, k == 0 ? "Up" : "Down", ChainShiftWords.Call(p) + " ›", FrontierUi.Small, FrontierUi.Plain, () => Hold(p)) { Reach = 4 });
                    LabelSystem.KeepClear(pushed[pushed.Count - 1].Rect);
                }
            }

            laid = -1;
        }

        /// <summary>What may push something in the year shown.</summary>
        static IReadOnlyList<ChainField.Push> Of(ChainNet net) => net.Today ? ChainShift.UnderWay : ChainField.Now.Pushes;

        static readonly List<ChainNet.Node> whom = new List<ChainNet.Node>();

        /// <summary>It pushes this thing up, or down, in the year shown or on the way to it.</summary>
        static bool Moves(ChainNet net, ChainField.Push p, bool up, ChainNet.Node node)
        {
            int from = net.Now > 0 ? net.Moments[net.Now - 1].year : 0;
            if (!net.Today && (p.from < from || p.to > net.Moments[net.Now].year || from <= 0)) return false;
            ChainShift.Whom(p, up, whom);
            return whom.Contains(node);
        }

        static float Tall(int rows) => (ChainRoot.Upright ? 12 : 22) + 24 * rows - 11;

        /// <summary>How far under the words of its card the rows of what pushes this thing will reach, before they are written; 0: nothing does.</summary>
        internal static float Under(ChainNet.Node node)
        {
            ChainNet net = ChainState.Net;
            int rows = 0;
            for (int k = 0; k < 2 && ChainField.Now != null; k++)
            {
                foreach (ChainField.Push p in Of(net))
                {
                    if (!Moves(net, p, k == 0, node)) continue;
                    rows++;
                    break;
                }
            }

            return rows > 0 ? Tall(rows) : 0;
        }

        void LayLinks(float m)
        {
            if (!links.gameObject.activeSelf) return;
            float y = ChainReasons.Foot + (upright ? 12 : 22);
            foreach (TextMeshProUGUI head in pushedHeads)
            {
                float x = m + HudKit.Measure(head, head.text).x;
                HudKit.PlaceTopLeft(head.rectTransform, m, y - 13, new Vector2(140, 26));
                x += 12;
                foreach (FrontierWord w in pushed)
                {
                    if (w.Rect.name == head.name) x = w.Place(x, y) + 16;
                }

                y += 24;
            }

            float from = ChainReasons.Foot + 12 - 13;
            if (upright) HudKit.PlaceTopLeft(shelf, m, from, new Vector2(520, Mathf.Max(0, y - 11 - from)));
        }
    }
}
