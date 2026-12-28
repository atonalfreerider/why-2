using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// Why is this one here? What stands beside the Tree while something on it is picked. At the top left who it is: its name,
    /// what it does, what stays of each $100, and the one button, what if it stops. At the right three to five reasons, each beside
    /// the limb it speaks of and tied to it by a hairline: pointing at one makes its limb the brightest, a click goes on to the other
    /// end of that limb, and the way one came stays as a path. At the height of the picked one a line: what stands on it is over the
    /// line, what it stands on is under it. On a screen held upright the reasons are one column under the Tree that a finger
    /// pushes up, and a first touch only points.
    /// </summary>
    public sealed class ChainReasons : GraphModule
    {
        /// <summary>Under the frontier's own interface: its search and its buttons lie over this.</summary>
        const int SortingOrder = 41;

        /// <summary>How wide the words at the left and the reasons at the right are on a wide screen, canvas units.</summary>
        internal const float Words = 440f, Column = 350f;

        /// <summary>Where the reasons begin and end on a wide screen, and the least between two. Where the column stands over the row of the interface it ends higher: so far to the right of the middle that row goes.</summary>
        const float ColumnTop = 92f, ColumnFoot = 70f, ColumnFootHigh = 118f, RowRight = 424f, Between = 24f;

        /// <summary>On a screen held upright: how far down the reasons begin, how high they can be pushed, and where they end, from the foot.</summary>
        internal const float SheetTall = 0.60f;

        const float PushedTall = 190f, FootTall = 146f;

        /// <summary>The way one came stands in the row of the interface's own way back: so far from the margin, with its middle at this height; the name under it.</summary>
        const float PathFrom = 148f, RulesWide = 76f, RowWide = 33f, RowTall = 103f, NameWide = 50f, NameTall = 119f;

        /// <summary>How near to the paid end of a stream a hairline ends: at its neck. Where it would strike out a name there it slides along the limb, no further than this.</summary>
        const float Neck = 0.8f, NeckHigh = 0.48f, NeckLow = 0.92f;

        /// <summary>How often the hairlines look for names in their way, seconds.</summary>
        const float Every = 0.2f;

        /// <summary>How much the names matter of what is picked: always there, before all others. And those of both ends of a reason: before all others that are lit.</summary>
        const float Called = ChainNames.Always + 500, Told = 0.5f * ChainNames.Always;

        const int Reasons = ChainWords.Most, Extras = 5, Crumbs = 7;

        /// <summary>Letters: almost white, white under the pointer. The button: dark glass, lighter under the pointer.</summary>
        static readonly Color Ink = new Color(0.925f, 0.937f, 0.965f), Glass = new Color(0.075f, 0.085f, 0.125f, 0.94f), GlassLit = new Color(0.17f, 0.19f, 0.27f, 0.97f);

        public override int Order => 77;

        /// <summary>The reasons stand at the right edge of a wide screen, or are coming.</summary>
        public static bool Open { get; private set; }

        /// <summary>What it is headed while it stands, else null.</summary>
        public static string Title { get; private set; }

        /// <summary>On a screen held upright: how high over its foot the large figure of a year of the past finds its place, beside the name.</summary>
        public static float Edge { get; private set; }

        static readonly List<Rect> kept = new List<Rect>(), passing = new List<Rect>();

        /// <summary>From the reasons at the side to their limbs, px from the lower left corner: no name stands on such a line if it can help it.</summary>
        internal static readonly List<(Vector2 a, Vector2 b)> Hairlines = new List<(Vector2, Vector2)>();

        /// <summary>Words of this part stand there now, px from the lower left corner: a name of the picture finds no room.</summary>
        public static bool Covers(Rect place) => Among(kept, place);

        /// <summary>
        /// The room of the button under the picked name, px: how broad it is, how far under the letters it reaches, and how low on the
        /// screen it may go; zero where it does not stand there. The names' layer finds the two one place.
        /// </summary>
        internal static Vector3 StopRoom { get; private set; }

        /// <summary>The two lines at the height of the picked one only come through there while the camera flies.</summary>
        internal static bool Passes(Rect place) => Among(passing, place);

        static bool Among(List<Rect> all, Rect place)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Overlaps(place)) return true;
            }

            return false;
        }

        /// <summary>What is picked is told of here: no card is needed.</summary>
        public static bool Tells => FrontierMode.Now == Mode.Why && ChainState.Net != null && (ChainState.Picked != null || ChainState.Land >= 0);

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect, content, shades, lines, column, who, sheet, view, inner, bar, stopRect, pointer;
        RectTransform[] blocks;
        readonly Vector3[] corners = new Vector3[4];
        UiFade fade, moreFade, pointerFade;
        Image ground, brow, grip, level, usual, gold, moreShade, stopRim, stopFill;
        TextMeshProUGUI title, does, stays, usualText, unknown, over, under, stopText, pointed;
        FrontierWord land, moat, more, ahead;
        readonly TextMeshProUGUI[] facts = new TextMeshProUGUI[2];
        readonly Reason[] reasons = new Reason[Reasons];
        readonly (TextMeshProUGUI head, TextMeshProUGUI text)[] extras = new (TextMeshProUGUI, TextMeshProUGUI)[Extras];
        readonly FrontierWord[] crumbs = new FrontierWord[Crumbs];
        readonly TextMeshProUGUI[] arrows = new TextMeshProUGUI[Crumbs - 1];

        /// <summary>The way one came: nodes, or lands, the one shown last.</summary>
        readonly List<(ChainNet.Node node, int land)> trail = new List<(ChainNet.Node, int)>(), before = new List<(ChainNet.Node, int)>();

        readonly List<ChainNet.Link> why = new List<ChainNet.Link>();
        readonly List<ChainNet.Node> own = new List<ChainNet.Node>();
        readonly List<(int node, float rank)> called = new List<(int, float)>();
        readonly List<(LabelSpec spec, Rect letters, float em)> names = new List<(LabelSpec, Rect, float)>(), shownNow = new List<(LabelSpec, Rect, float)>();
        readonly List<(string head, string text)> known = new List<(string, string)>();
        readonly List<Action> later = new List<Action>();

        bool stale, upright, unfolded, richer, stopOver, levelFits, resting;
        int layoutVersion = -1, shownMoment = -1;
        Vector2 laidOut;
        /// <summary>Where the words about the picked thing end, from the top: what others have to say of it goes there.</summary>
        internal static float Foot { get; private set; }

        /// <summary>Where the button waits in the column, and whether it has left it for the name of the picked one.</summary>
        float stopRow;
        bool stopUnder;

        /// <summary>Whose name the button waits for, where it stood under it, and for how long that name has not been seen.</summary>
        ChainNet.Node stopOf;
        Vector2 stopAt;
        bool stopStood;
        float stopLost, stopRested;

        /// <summary>So long all must have rested before it first comes, and so long it waits for a name that stays away, s.</summary>
        const float Comes = 0.4f, Patience = 2.5f;
        float whoFoot, sheetTop, moreAt, looks, end, endGoal, push, pushTo = -1, pushMost, glide, grabbed, share, filled, levelOn, columnX, stopLit;
        Reason held, last;

        // what the pointer is over, and the one that was picked when the button went down
        Pick hovered, armed, stopped;
        int hoveredIn = -1;
        float closer = -9;
        Vector2 pressed, pointerSize, rested;

        // ------------------------------------------------------------------ one reason

        /// <summary>"NVIDIA needs TSMC", because, and how long it would take to go round it; and the hairline to its limb.</summary>
        sealed class Reason
        {
            public readonly RectTransform Rect;
            readonly TextMeshProUGUI head, text, wait, on;
            readonly Image line, dot, hit, shade;
            readonly CanvasGroup group;
            public ChainNet.Link Link;
            public bool Over;
            public float Y, High;

            /// <summary>Where on its limb the hairline ends, and where it is about to.</summary>
            public float At, Goal;

            /// <summary>The neck of its limb when the column was laid, canvas units from the upper left corner.</summary>
            public Vector2 End;

            float came, lit, run;

            public Reason(Transform parent, Transform lines, Transform shades, Action<Reason> click)
            {
                shade = FrontierUi.Patch(shades);
                line = FrontierUi.Picture(lines, "Hairline", FrontierMark.Thread, FrontierUi.Plain, 5);
                dot = FrontierUi.Picture(lines, "Neck", FrontierMark.Disc, FrontierUi.Bright, 6);
                Rect = UiFactory.Rect(parent, "Reason");
                hit = Rect.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = true;
                group = Rect.gameObject.AddComponent<CanvasGroup>();
                head = FrontierUi.Bare(HudKit.Line(Rect, "Head", "", 17, Ink));
                text = FrontierUi.Bare(HudKit.Line(Rect, "Because", "", 15, FrontierUi.Quiet));
                wait = FrontierUi.Bare(HudKit.Line(Rect, "Wait", "", 14.5f, FrontierUi.Quiet));
                on = FrontierUi.Bare(HudKit.Line(Rect, "On", "", 14.5f, FrontierUi.Bright));
                head.textWrappingMode = text.textWrappingMode = TextWrappingModes.Normal;
                text.lineSpacing = 3;
                Button button = Rect.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    HudKit.ReleaseSelection();
                    if (Link != null) click(this);
                });
                FrontierUi.Clickable(Rect.gameObject, over => Over = over);
                Show(false);
            }

            void Show(bool show)
            {
                Rect.gameObject.SetActive(show);
                line.enabled = dot.enabled = shade.enabled = false;
            }

            /// <param name="told">One over it has given the same because.</param>
            public void Say(ChainNet.Link link, int land, bool told)
            {
                Link = link;
                came = lit = run = 0;
                At = Goal = Neck;
                Show(link != null);
                if (link == null) return;
                group.alpha = 0;
                head.text = ChainWords.Head(link, land);
                text.text = told ? "" : ChainWords.Because(link) ?? "";
                wait.text = ChainWords.Wait(link.months);
                on.text = "On to " + ChainWords.Call(Beyond(link)) + " \u203A";
            }

            /// <summary>One line under the other, so wide; <see cref="High"/> is how high it is then.</summary>
            public void Lay(float width, bool tall)
            {
                head.fontSize = tall ? 16 : 17;
                text.fontSize = tall ? 14 : 15;
                wait.fontSize = on.fontSize = 14;
                Vector2 h = FrontierUi.Balanced(head, width), t = text.text.Length == 0 ? Vector2.zero : FrontierUi.Balanced(text, tall ? width : 306), w = HudKit.Measure(wait, wait.text), o = HudKit.Measure(on, on.text);
                HudKit.PlaceTopLeft(head.rectTransform, 0, 0, h);
                float y = h.y + 1;
                text.gameObject.SetActive(t.y > 0);
                HudKit.PlaceTopLeft(text.rectTransform, 0, y, t);
                y += t.y > 0 ? t.y + 1 : 0;
                HudKit.PlaceTopLeft(wait.rectTransform, 0, y, w);
                // where both do not fit into one line the way on stands beside the head
                bool beside = w.x + 20 + o.x <= width;
                HudKit.PlaceTopLeft(on.rectTransform, beside && !tall ? w.x + 20 : width - o.x, beside ? y : 1, o);
                High = y + w.y;
                hit.raycastPadding = tall ? new Vector4(-6, -9, -6, -9) : new Vector4(-10, -8, 0, -8);
            }

            /// <summary>Its place on a wide screen, from the top left corner: there the ground may pass behind the letters, so a shade without an edge lies between.</summary>
            public void Stand(float x, float width)
            {
                HudKit.PlaceTopLeft(Rect, x, Y, new Vector2(width, High));
                HudKit.PlaceTopLeft(shade.rectTransform, x - 26, Y - 22, new Vector2(Mathf.Max(head.rectTransform.sizeDelta.x, text.rectTransform.sizeDelta.x) + 56, High + 42));
            }

            /// <param name="point">1: this one is pointed at, -1: another, 0: none.</param>
            /// <param name="wide">It stands beside the picture, not on the sheet under it.</param>
            /// <param name="from">Where the hairline begins, <paramref name="neck"/> where it ends; canvas units from the lower left corner.</param>
            public void Tick(float dt, int point, bool wide, bool drawn, Vector2 from, Vector2 neck)
            {
                came = Mathf.MoveTowards(came, ChainState.LinkGlow[Link.Index] > 0.2f ? 1 : 0, 3 * dt);
                lit = Mathf.MoveTowards(lit, point, 7 * dt);
                float bright = Mathf.Max(0, lit), dim = Mathf.Max(0, -lit);
                group.alpha = came * (1 - 0.5f * dim);
                Tint(head, Color.Lerp(Ink, FrontierUi.Bright, bright));
                Tint(text, Color.Lerp(FrontierUi.Quiet, FrontierUi.Plain, bright));
                if (on.alpha != bright) on.alpha = bright;
                run = drawn ? Mathf.MoveTowards(run, came, 3 * dt) : 0;
                bool seen = run > 0;
                if (shade.enabled != (wide && came > 0)) shade.enabled = wide && came > 0;
                if (shade.enabled) Tint(shade, Alpha(shade.color, 0.8f * came));
                if (line.enabled != seen) line.enabled = dot.enabled = seen;
                if (!seen) return;
                Vector2 way = neck - from;
                Tint(line, Alpha(FrontierUi.Plain, run * (0.30f + 0.6f * bright - 0.18f * dim)));
                Tint(dot, Alpha(FrontierUi.Bright, run * (0.75f + 0.25f * bright - 0.45f * dim)));
                line.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), from, new Vector2(Mathf.Max(0, way.magnitude * run - 4), 4));
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                dot.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), neck, new Vector2(6, 6) * (1 + 0.5f * bright));
            }
        }

        static void Tint(Graphic g, Color c)
        {
            if (g.color != c) g.color = c;
        }

        static Color Alpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        /// <summary>The end of a link that leads on: away from what is picked.</summary>
        static ChainNet.Node Beyond(ChainNet.Link l)
        {
            if (ChainState.Land >= 0) return l.To.Zone == ChainState.Land ? l.From : l.To;
            if (l.To == ChainState.Picked) return l.From;
            return l.From == ChainState.Picked || ChainState.Away[l.to] > ChainState.Away[l.from] ? l.To : l.From;
        }

        // ------------------------------------------------------------------ made once

        TextMeshProUGUI Text(Transform parent, string name, float size, Color color, bool wraps = true)
        {
            TextMeshProUGUI t = FrontierUi.Bare(HudKit.Line(parent, name, "", size, color));
            if (wraps) t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        static Image Bar(Transform parent, string name, Color color)
        {
            Image image = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            only = this;
            Open = false;
            kept.Clear();
            passing.Clear();
            Hairlines.Clear();
            StopRoom = default;
            Title = null;
            Edge = SheetTop = 0;
            canvas = UiFactory.CreateCanvas("Why is it here", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            content = UiFactory.Rect(canvasRect, "Content").Fill();

            // what follows the picture lies on a sheet of its own
            shades = UiFactory.Rect(content, "Shades").Fill();
            lines = FrontierUi.Sheet(content, "Lines");
            column = UiFactory.Rect(content, "Column");
            level = FrontierUi.Picture(lines, "Level", FrontierMark.Thread, FrontierUi.Plain, 4);
            over = Text(lines, "Over", 17, Ink, false);
            under = Text(lines, "Under", 17, Ink, false);

            sheet = UiFactory.Rect(content, "Sheet");
            ground = Bar(sheet, "Ground", GraphStyle.Background);
            ground.raycastTarget = true;
            brow = FrontierUi.FootShade(sheet);
            grip = UiFactory.Rect(sheet, "Grip").gameObject.AddComponent<Image>();
            grip.raycastTarget = false;
            grip.color = new Color(1, 1, 1, 0.05f);
            ChainPush pull = sheet.gameObject.AddComponent<ChainPush>();
            pull.Began = y =>
            {
                grabbed = push - y / canvas.scaleFactor;
                pushTo = -1;
            };
            pull.Moved = y =>
            {
                rested = PointerInput.Position;
                resting = true;
                float to = Mathf.Clamp(grabbed + y / canvas.scaleFactor, 0, pushMost);
                glide = Mathf.Lerp(glide, (to - push) / Mathf.Max(0.004f, Time.unscaledDeltaTime), 0.5f);
                push = to;
            };
            view = UiFactory.Rect(sheet, "View");
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 26);
            inner = UiFactory.Rect(view, "Inside");

            who = UiFactory.Rect(content, "Who");
            for (int i = 0; i < Crumbs; i++) crumbs[i] = new FrontierWord(who, "Crumb " + i, "", 15, FrontierUi.Quiet, null) { Shields = true };
            for (int i = 0; i < arrows.Length; i++) arrows[i] = FrontierUi.Bare(HudKit.Line(who, "Arrow " + i, "\u203A", 15, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.Center));
            title = Text(who, "Name", 34, FrontierUi.Bright);
            does = Text(who, "Does", 19, FrontierUi.Plain);
            does.lineSpacing = 2;
            land = new FrontierWord(who, "Land", "", 15, FrontierUi.Quiet, null);
            for (int i = 0; i < facts.Length; i++) facts[i] = Text(who, "Fact " + i, 15, FrontierUi.Quiet, false);
            unknown = Text(who, "Unknown", 15, FrontierUi.Quiet);
            stays = Text(who, "Kept", 17, FrontierUi.Plain);
            moat = new FrontierWord(who, "Moat", "", 17, FrontierUi.Plain, () => ChainScene.Begin(Scene.Moat)) { Reach = 5 };
            bar = UiFactory.Rect(who, "Bar");
            Bar(bar, "Whole", new Color(1, 1, 1, 0.045f)).rectTransform.Fill();
            usual = Bar(bar, "Usual", Color.Lerp(FrontierUi.Quiet, FrontierUi.Plain, 0.4f));
            gold = Bar(bar, "Gold", Gold);
            usualText = Text(who, "What is usual", 14, FrontierUi.Quiet, false);
            stopRect = HudKit.FramedPanel(who, "Stop", 0.92f, true);
            stopRim = stopRect.GetComponent<Image>();
            stopFill = stopRect.Find("Fill").GetComponent<Image>();
            stopText = HudKit.Line(stopRect, "Label", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center);
            stopText.rectTransform.Fill();
            Button stop = stopRect.gameObject.AddComponent<Button>();
            stop.transition = Selectable.Transition.None;
            stop.navigation = new Navigation { mode = Navigation.Mode.None };
            stop.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                Stop();
            });
            FrontierUi.Clickable(stop.gameObject, over => stopOver = over);
            more = new FrontierWord(who, "More", "more", 15, FrontierUi.Quiet, () => Unfold(!unfolded));
            ahead = new FrontierWord(who, "Ahead", "What may become of it? \u203A", 16, FrontierUi.Plain, () => ChainScene.Begin(Scene.Fate));
            RectTransform extra = UiFactory.Rect(who, "Extra");
            moreShade = FrontierUi.Patch(extra);
            for (int i = 0; i < Extras; i++)
            {
                extras[i] = (Text(extra, "Head " + i, 14, FrontierUi.Quiet), Text(extra, "Text " + i, 15, FrontierUi.Plain));
                extras[i].text.lineSpacing = 3;
            }

            moreFade = new UiFade(extra.gameObject, 0, 5, false);
            for (int i = 0; i < Reasons; i++) reasons[i] = new Reason(content, lines, shades, Walk);

            pointer = UiFactory.Rect(FrontierUi.Sheet(canvasRect, "Pointer"), "What it does");
            FrontierUi.Patch(pointer).rectTransform.Fill(-30, -16, -30, -44);
            pointed = Text(pointer, "Words", 15, FrontierUi.Plain);
            pointed.rectTransform.Fill();
            // not the button: under a name it is one with that name (StopRoom), at the left or in the card it lies within these
            blocks = new[] { who, sheet, column, over.rectTransform, under.rectTransform };
            foreach (RectTransform block in blocks) LabelSystem.KeepClear(block);
            pointerFade = new UiFade(pointer.gameObject, 0, 7, false);
            fade = new UiFade(content.gameObject, 0, 4, true);
        }

        /// <summary>What is kept beyond the usual, light enough to read as type.</summary>
        static readonly Color Gold = new Color(1f, 0.84f, 0.51f);

        public override void OnLoaded(GraphRoot graphRoot)
        {
            trail.Clear();
            called.Clear();
            stale = unfolded = false;
            layoutVersion = shownMoment = -1;
            hovered = armed = stopped = null;
            held = last = null;
            fade.Snap(0);
            if (ChainState.Net == null) return;
            ChainState.PickedChanged += Changed;
            ChainState.ShockChanged += Runs;
            // in the same line in which something is picked these wait until it is told of
            void Word(string word, Action<string> act) => FrontierShots.Setting(word, v =>
            {
                if (stale || !Tells) later.Add(() => act(v));
                else act(v);
            });
            later.Clear();
            Word("reason", v => held = int.TryParse(v, out int k) && k >= 0 && k < Reasons && reasons[k].Link != null ? reasons[k] : null);
            Word("walk", v =>
            {
                Reason r = reasons[int.Parse(v, CultureInfo.InvariantCulture)];
                if (r.Link != null) Go(Beyond(r.Link));
            });
            Word("more", v => Unfold(v != "0"));
            Word("pushed", v => push = pushMost * float.Parse(v, CultureInfo.InvariantCulture));
            FrontierShots.Setting("nearer", v => ChainView.Closer(v != "0")); // "closer" is the person's
        }

        // ------------------------------------------------------------------ hands

        /// <summary>Something else was picked, or the year changed under it.</summary>
        void Changed()
        {
            stale = true;
            Call();
            (ChainNet.Node, int) now = (ChainState.Picked, ChainState.Land);
            if (ChainState.Picked == null && ChainState.Land < 0)
            {
                trail.Clear();
                return;
            }

            int at = trail.IndexOf(now);
            if (at < 0) trail.Add(now);
            else trail.RemoveRange(at + 1, trail.Count - at - 1);
        }

        /// <summary>
        /// What is picked has its name beside it whatever else is lit, and so have those things of a land that are spoken of; both
        /// ends of each reason are named before all others as soon as they light up.
        /// </summary>
        void Call()
        {
            foreach ((int node, float rank) in called)
            {
                if (ChainNames.Ranks[node] == rank) ChainNames.Rank(node, float.NaN);
            }

            called.Clear();
            own.Clear();
            if (ChainState.Picked != null) own.Add(ChainState.Picked);
            else if (ChainState.Land >= 0) ChainWords.Spoken(ChainState.Land, own);
            for (int i = 0; i < own.Count; i++) Name(own[i], Called - i);
            for (int i = 0; i < Reasons && !stale; i++)
            {
                if (reasons[i].Link is not ChainNet.Link l) continue;
                Name(l.To, Told - 2 * i);
                Name(l.From, Told - 2 * i - 1);
            }
        }

        void Name(ChainNet.Node n, float rank)
        {
            if (ChainNames.Ranks[n.Index] >= rank) return; // NaN is not
            called.Add((n.Index, rank));
            ChainNames.Rank(n.Index, rank);
        }

        static void Go(ChainNet.Node to) => FrontierState.Picked = ChainLayer.PickOf(to);

        /// <summary>On to the other end of a link; a finger first only points at it.</summary>
        void Walk(Reason r)
        {
            if ((upright || SystemInfo.deviceType == DeviceType.Handheld) && held != r) held = r;
            else Go(Beyond(r.Link));
        }

        void Back(int step)
        {
            (ChainNet.Node node, int zone) = trail[step];
            if (node != null) Go(node);
            else FrontierState.Picked = FrontierPlaces.Land(zone);
        }

        void Stop()
        {
            stopped = FrontierState.Picked;
            before.Clear();
            before.AddRange(trail);
            if (ChainState.Picked != null) ChainState.Stop(ChainState.Picked);
            else if (ChainState.Land >= 0) ChainState.Stop(ChainState.Land, FrontierRoot.Land.Zones[ChainState.Land].name);
        }

        /// <summary>It runs again: whoever stopped it from here is back at it, on the way he had come.</summary>
        void Runs()
        {
            if (ChainState.Shock != null) return;
            Pick back = stopped;
            stopped = null;
            if (back == null || FrontierState.Picked != null || FrontierMode.Now != Mode.Why) return;
            trail.Clear();
            trail.AddRange(before);
            FrontierState.Picked = back;
        }

        /// <summary>What else is known, or no more of it. On the sheet of a screen held upright it lies below: the sheet comes up so that it is seen.</summary>
        void Unfold(bool unfold)
        {
            unfolded = unfold && known.Count > 0;
            Lay();
            if (upright && unfolded) pushTo = Mathf.Clamp(moreAt - 12 + SheetTall * laidOut.y - Mathf.Max(PushedTall, whoFoot + 12), push, pushMost);
        }

        /// <summary>A click on what is picked already goes down to the thing itself, another back to its chain; twice in a row is one.</summary>
        void Again()
        {
            if (PointerInput.PressedThisFrame)
            {
                armed = HudKit.PointerOverUi() ? null : FrontierState.Picked;
                pressed = PointerInput.Position;
            }

            if (!PointerInput.ReleasedThisFrame || armed == null) return;
            bool same = ReferenceEquals(armed, FrontierState.Picked) && ReferenceEquals(armed, FrontierPicks.Hovered);
            armed = null;
            if (!same || (PointerInput.Position - pressed).magnitude > 6f * LabelSystem.UiScale) return;
            ChainView.Closer(Time.unscaledTime - closer < 0.5f || !ChainView.Near);
            closer = Time.unscaledTime;
        }

        // ------------------------------------------------------------------ what it says

        void Say()
        {
            stale = false;
            shownMoment = ChainState.Net.Now;
            unfolded = false;
            held = last = null;
            push = glide = 0;
            pushTo = -1;
            rested = PointerInput.Position;
            resting = true;
            ChainNet.Node n = ChainState.Picked;
            int zone = ChainState.Land;
            ChainWords.Reasons(why);
            for (int i = 0; i < Reasons; i++)
            {
                ChainNet.Link link = i < why.Count ? why[i] : null;
                reasons[i].Say(link, zone, link != null && why.FindIndex(l => l.why == link.why) < i);
            }

            string income = null, people = null;
            if (n != null)
            {
                Title = ChainWords.Title(n);
                does.text = ChainWords.WhatItDoes(n) + ChainWords.Held(n);
                income = ChainWords.Income(n);
                people = ChainWords.People(n);
                stays.text = ChainWords.Kept(n, out share) ?? "";
                richer = n.gold > 0;
                over.text = ChainWords.Over(n);
                under.text = ChainWords.Under(n);
                ChainWords.More(n, known);
                bool at = n.Zone >= 0;
                land.Text.text = at ? FrontierRoot.Land.Zones[n.Zone].name : ChainWords.Lands(n);
                land.Act = at ? () => FrontierState.Picked = FrontierPlaces.Land(n.Zone) : (Action)null;
            }
            else
            {
                Title = FrontierRoot.Land.Zones[zone].name;
                does.text = (ReferenceEquals(FrontierState.Picked, FrontierPlaces.Called) && FrontierPlaces.CalledName != Title ? FrontierPlaces.CalledName + " is counted here. " : "") + ChainWords.Here(zone);
                stays.text = ChainWords.Kept(zone, out income, out share, out richer) ?? "";
                known.Clear();
                land.Text.text = "";
                land.Act = null;
            }

            title.text = Title;
            moat.Text.text = ChainMoat.Way(n);
            unknown.text = n != null && ChainState.Chain.Count == 0 ? ChainWords.Unknown(n) : "";
            facts[0].text = people ?? "";
            facts[1].text = income ?? "";
            stopText.text = ChainWords.Ask(n);
            // of a land of which this year's tree shows nothing nobody can ask what stops with it
            stopRect.gameObject.SetActive(n != null || ChainState.Shows(zone));
            filled = 0;
            Tint(stays, richer ? Gold : FrontierUi.Plain);
            for (int i = 0; i < Extras; i++)
            {
                if (i >= known.Count) continue;
                extras[i].head.text = known[i].head;
                extras[i].text.text = known[i].text;
            }

            Call();
            Lay();
            foreach (Action act in later) act();
            later.Clear();
        }

        /// <summary>The way one came, the one shown last; of a long way the first and the last ones, as many as there is room for in the row.</summary>
        void Path()
        {
            trail.RemoveAll(t => t.node != null && !t.node.Here);
            float room = (upright ? canvasRect.rect.width - 2 * HudKit.PortraitMargin : canvasRect.rect.width * 0.5f - 114 - HudKit.Margin) - PathFrom - (upright ? RulesWide : 0);
            for (int most = Crumbs - 1; most > 0; most--)
            {
                if (Steps(most) <= room) break;
            }
        }

        /// <summary>Writes down so many steps of the way and says how wide they are.</summary>
        float Steps(int most)
        {
            int n = 0, steps = trail.Count, last = steps <= most ? steps : most > 2 ? most - 2 : most;
            float wide = -22;
            void Add(string text, Action act, Color rest)
            {
                crumbs[n].Text.text = text;
                crumbs[n].Act = act;
                crumbs[n].Rest = rest;
                wide += crumbs[n].Fit() + 22;
                n++;
            }

            Add("All", FrontierReadout.World, FrontierUi.Quiet);
            for (int i = 0; i < steps; i++)
            {
                if (i < steps - last && !(i == 0 && most > 2))
                {
                    if (i == steps - last - 1) Add("\u2026", null, GraphStyle.TextDim);
                    continue;
                }

                int step = i;
                bool shown = i == steps - 1;
                Add(trail[i].node != null ? ChainWords.Title(trail[i].node) : FrontierRoot.Land.Zones[trail[i].land].name, shown ? null : () => Back(step), shown ? FrontierUi.Bright : FrontierUi.Quiet);
            }

            for (int i = 0; i < Crumbs; i++) crumbs[i].Show(i < n);
            for (int i = 0; i < arrows.Length; i++) arrows[i].gameObject.SetActive(i + 1 < n);
            return wide;
        }

        // ------------------------------------------------------------------ where it stands

        void Lay()
        {
            upright = ScreenLayout.IsPortrait;
            layoutVersion = ScreenLayout.Version;
            laidOut = canvasRect.rect.size;
            Vector2 size = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float safeFoot, out float safeTop);
            sheet.gameObject.SetActive(upright);
            foreach (Transform t in new Transform[] { land.Rect, facts[0].transform, facts[1].transform, unknown.transform, stays.transform, bar, usualText.transform, moat.Rect, stopRect, more.Rect, ahead.Rect, moreShade.transform.parent })
                t.SetParent(upright ? inner : who, false);
            foreach (Reason r in reasons) r.Rect.SetParent(upright ? inner : content, false);
            title.fontSize = TitleSize(Title, upright);
            does.fontSize = upright ? DoesTall : 19;
            over.fontSize = under.fontSize = upright ? 14.5f : 17;
            foreach (FrontierWord c in crumbs) c.Reach = upright ? 9 : 3;
            Path();
            CameraPose pose = ChainView.Lit();
            if (upright) Tall(size, safeTop, safeFoot);
            else Wide(size, pose);
            LayLevel(size, pose);
        }

        static float Put(TextMeshProUGUI t, float x, float y, float width)
        {
            bool on = t.text.Length > 0;
            t.gameObject.SetActive(on);
            if (!on) return 0;
            Vector2 s = t.textWrappingMode == TextWrappingModes.Normal ? FrontierUi.Balanced(t, width) : HudKit.Measure(t, t.text);
            HudKit.PlaceTopLeft(t.rectTransform, x, y, s);
            return s.y;
        }

        float LayPath(float x, float middle)
        {
            for (int i = 0; i < Crumbs && crumbs[i].Rect.gameObject.activeSelf; i++)
            {
                if (i > 0)
                {
                    HudKit.PlaceTopLeft(arrows[i - 1].rectTransform, x + 5, middle - 11, new Vector2(12, 20));
                    x += 22;
                }

                x = crumbs[i].Place(x, middle);
            }

            return x;
        }

        /// <summary>The bar: pale up to what is usual, gold beyond it.</summary>
        void LayBar(float x, float y, float width)
        {
            bool on = share > 0;
            bar.gameObject.SetActive(on);
            usualText.gameObject.SetActive(on && richer);
            if (!on) return;
            HudKit.PlaceTopLeft(bar, x, y, new Vector2(width, 4));
            if (richer) usualText.text = "usual \u2248 $10";
            if (richer) HudKit.PlaceTopLeft(usualText.rectTransform, x + width + 12, y - 9, HudKit.Measure(usualText, usualText.text));
        }

        /// <summary>Its land and how many people, then what comes in.</summary>
        float LayFacts(float x, float y, float width)
        {
            float at = x, line = y;
            bool where = land.Text.text.Length > 0;
            land.Show(where);
            if (where) at = land.Place(x, line + 9) + 18;
            foreach (TextMeshProUGUI f in facts)
            {
                f.gameObject.SetActive(f.text.Length > 0);
                if (f.text.Length == 0) continue;
                Vector2 s = HudKit.Measure(f, f.text);
                if (at > x && (f == facts[1] || at + s.x > x + width))
                {
                    at = x;
                    line += 22;
                }

                HudKit.PlaceTopLeft(f.rectTransform, at, line, s);
                at += s.x + 18;
            }

            return at > x ? line + 22 - y : 0;
        }

        float LayExtras(float x, float y, float width)
        {
            RectTransform extra = (RectTransform)moreShade.transform.parent;
            float at = 0;
            for (int i = 0; i < Extras; i++)
            {
                bool on = i < known.Count;
                extras[i].head.gameObject.SetActive(on);
                extras[i].text.gameObject.SetActive(on);
                if (!on) continue;
                at += Put(extras[i].head, 0, at, width) + 1;
                at += Put(extras[i].text, 0, at, width) + 12;
            }

            HudKit.PlaceTopLeft(extra, x, y, new Vector2(width, at));
            moreShade.rectTransform.Fill(-40, -26, -40, -20);
            return at;
        }

        /// <summary>How deep its moat is, a word that leads there, with its middle at this height; the room it takes.</summary>
        float LayMoat(float y)
        {
            bool known = moat.Text.text.Length > 0;
            moat.Show(known);
            if (known) moat.Place(0, y);
            return known ? 32 : 0;
        }

        void Wide(Vector2 size, CameraPose pose)
        {
            LayPath(PathFrom, RowWide - NameWide);
            float y = Put(title, 0, 0, Words) + 3;
            y += Put(does, 0, y, Words) + 11;
            y += LayFacts(0, y, Words);
            float k = Put(stays, 0, y, Words);
            y += k > 0 ? k + 8 : 0;
            LayBar(0, y, 200);
            y += share > 0 ? 12 : 0;
            float u = Put(unknown, 0, y, Words);
            y += u + LayMoat(y + u + 24) + 14;
            // of a picked thing the button stands under its name, once that is seen (LayStop); of a land here
            (stopRow, stopUnder) = (y, false);
            HudKit.PlaceTopLeft(stopRect, 0, y, new Vector2(HudKit.Measure(stopText, stopText.text).x + 34, 44));
            more.Show(known.Count > 0);
            // the button has left for the name, so the word says itself what it opens more about
            more.Text.text = unfolded ? "less" : ChainState.Picked != null ? "more about " + ChainWords.Call(ChainState.Picked) : "more";
            more.Reach = 5;
            bool asks = stopRect.gameObject.activeSelf;
            more.Place(asks ? stopRect.sizeDelta.x + 18 : 0, y + 22);
            y += asks || known.Count > 0 ? 44 : 0;
            ahead.Show(ChainFate.Known(ChainState.Picked));
            if (ChainFate.Known(ChainState.Picked)) ahead.Place(0, (y += 32) - 12);
            moreFade.Show(unfolded);
            if (unfolded) y += 22 + LayExtras(0, y + 22, 400);
            HudKit.PlaceTopLeft(who, HudKit.Margin, NameWide, new Vector2(Broad(), y));
            Foot = whoFoot = NameWide + y;
            Stack(size, pose);
        }

        /// <summary>
        /// The button stands under the name of the picked one. It waits unseen until the picture has come to rest with that name in it,
        /// stays where it is while the name is gone for a moment; only where the name stays away does it take its place in the
        /// column at the left, before "more".
        /// </summary>
        void LayStop(Vector2 size, float dt)
        {
            ChainNet.Node n = ChainState.Picked;
            StopRoom = default;
            if (upright || n == null)
            {
                stopOf = null;
                // another pick, or none, before the button had come: it does not flash in the column while the old words fade
                if (!stale) stopRect.localScale = Vector3.one;
                return;
            }

            LabelSpec name = ChainNamesLayer.PickedName;
            shownNow.Clear();
            root.Labels.Shown(shownNow);
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor), wide = stopRect.sizeDelta.x;
            if (stopRect.gameObject.activeInHierarchy) StopRoom = new Vector3(wide, 9 + 44, ColumnFootHigh) * scale;
            // at a new pick the names layer may still tell of the old one and the flight has not begun; and until all has come to rest a
            // name is on its way
            bool rests = n == stopOf && !root.Rig.Flying && ChainState.Settled01 >= 1, seen = false;
            if (n != stopOf) (stopOf, stopStood, stopLost) = (n, false, 0);
            stopRested = rests ? stopRested + dt : 0;
            foreach ((LabelSpec spec, Rect letters, float _) in shownNow)
            {
                if (spec != name || !stopStood && stopRested < Comes) continue;
                Vector2 top = new Vector2(letters.center.x, letters.yMin) / scale - new Vector2(0, 9);
                stopAt = new Vector2(Mathf.Round(Mathf.Clamp(top.x - 0.5f * wide, HudKit.Margin, size.x - HudKit.Margin - wide)),
                    Mathf.Round(Mathf.Clamp(size.y - top.y, ColumnTop, size.y - ColumnFootHigh - 44)));
                seen = stopStood = true;
            }

            // while things are still on their way the time counts for a quarter
            stopLost = seen ? 0 : stopLost + (stopStood || rests ? dt : 0.25f * dt);
            bool under = stopLost < Patience;
            if (under != stopUnder)
            {
                stopUnder = under;
                more.Place(under ? 0 : wide + 18, stopRow + 22);
                if (!under) HudKit.PlaceTopLeft(stopRect, 0, stopRow, stopRect.sizeDelta);
            }

            stopRect.localScale = under && !stopStood ? Vector3.zero : Vector3.one;
            if (under && stopStood) HudKit.PlaceTopLeft(stopRect, stopAt.x - who.anchoredPosition.x, stopAt.y + who.anchoredPosition.y, stopRect.sizeDelta);
        }

        /// <summary>How far to the right the words at the left run: beyond that there is room for the names of the picture.</summary>
        float Broad()
        {
            float broad = 0;
            foreach (Transform t in who)
            {
                if (t.gameObject.activeSelf && t is RectTransform r && r.anchoredPosition.y <= 0.5f && (unfolded || t != moreShade.transform.parent)) broad = Mathf.Max(broad, r.anchoredPosition.x + r.sizeDelta.x);
            }

            return Mathf.Min(Words, broad + 8);
        }

        /// <summary>Each reason at the height of its limb, as it will be seen from where the camera goes, and none over another.</summary>
        void Stack(Vector2 size, CameraPose pose)
        {
            columnX = size.x - HudKit.Margin - Column;
            // at the right foot stands the line about the rules at work: the list ends above it
            float foot = size.y - Mathf.Max(columnX < 0.5f * size.x + RowRight ? ColumnFootHigh : ColumnFoot, Laws.LawColumn.TreeTop + 8);
            int n = 0;
            while (n < Reasons && reasons[n].Link != null)
            {
                Reason r = reasons[n++];
                r.Lay(Column, false);
                if (!Drawn(r.Link)) continue;
                Vector2 neck = ChainRoot.OnScreen(On(r.Link, Neck), pose);
                r.End = new Vector2(0.5f * size.x + neck.x * size.y, size.y * (0.5f - neck.y));
                r.Y = r.End.y - 11;
            }

            Array.Sort(reasons, 0, n, Comparer<Reason>.Create((a, b) => a.Y.CompareTo(b.Y)));
            Part();
            // two whose hairlines would cross change places
            bool changed = false;
            for (int round = 0; round < n; round++)
            {
                for (int i = 0; i + 1 < n; i++)
                {
                    Reason a = reasons[i], b = reasons[i + 1];
                    if (!Drawn(a.Link) || !Drawn(b.Link) || !Cross(a, b)) continue;
                    (reasons[i], reasons[i + 1]) = (b, a);
                    (b.Y, a.Y) = (a.Y, a.Y + b.High + Between);
                    changed = true;
                }
            }

            if (changed) Part();

            void Part()
            {
                for (int round = 0; round < 60 && n > 0; round++)
                {
                    for (int i = 0; i + 1 < n; i++)
                    {
                        float more = reasons[i].Y + reasons[i].High + Between - reasons[i + 1].Y;
                        if (more <= 0.5f) continue;
                        reasons[i].Y -= 0.5f * more;
                        reasons[i + 1].Y += 0.5f * more;
                    }

                    reasons[0].Y = Mathf.Max(ColumnTop, reasons[0].Y);
                    reasons[n - 1].Y = Mathf.Min(foot - reasons[n - 1].High, reasons[n - 1].Y);
                }
            }

            // both begin at the column: at the end of the shorter one the longer one would have to be on its own side
            bool Cross(Reason a, Reason b)
            {
                float reach = columnX - Mathf.Max(a.End.x, b.End.x);
                if (reach <= 1) return false;
                float At(Reason r) => Mathf.Lerp(r.Y + 11, r.End.y, reach / Mathf.Max(1, columnX - r.End.x));
                return At(a) > At(b) + 1;
            }

            float least = ColumnTop;
            for (int i = 0; i < n; i++)
            {
                Reason r = reasons[i];
                r.Y = Mathf.Round(Mathf.Max(least, r.Y));
                least = r.Y + r.High + 10;
                r.Stand(columnX, Column);
            }

            // no name of the picture comes between them
            column.gameObject.SetActive(n > 0);
            if (n > 0) HudKit.PlaceTopLeft(column, columnX - 14, reasons[0].Y - 6, new Vector2(Column + 14, least - reasons[0].Y));
        }

        /// <summary>While the words fade out the picture may be in another year already: that one knows nothing of their limbs.</summary>
        static bool Drawn(ChainNet.Link l) => l.Moment == ChainState.Net.Now;

        static Vector3 On(ChainNet.Link l, float t)
        {
            Vector3[] way = ChainForm.Now.WayOf(l);
            if (way == null) return ChainForm.Now.Stand(l.From);
            float at = t * (way.Length - 1);
            int i = Mathf.Min((int)at, way.Length - 2);
            return Vector3.Lerp(way[i], way[i + 1], at - i);
        }

        /// <summary>Where a hairline will end when the camera has come to rest, canvas units from the lower left corner.</summary>
        Vector2 Then(Reason r, Vector2 size) => 0.5f * size + size.y * ChainRoot.OnScreen(On(r.Link, r.At), root.Rig.Goal);

        /// <summary>Where on its limb a hairline can end so that one sees it and it goes through no name, as near to the neck as it can; canvas units.</summary>
        float Free(Reason r, Vector2 from)
        {
            const float Step = 0.04f;
            Vector3 eye = ChainRoot.ToChain(root.Rig.Cam.transform.position);
            float best = float.PositiveInfinity, at = Neck, scale = canvas.scaleFactor;
            for (int k = 0; k < 17; k++)
            {
                float t = Neck + (k % 2 == 0 ? -1 : 1) * Step * ((k + 1) / 2), cost = Mathf.Abs(t - Neck) - (Mathf.Abs(t - r.Goal) < 0.5f * Step ? 0.03f : 0);
                if (t < NeckHigh || t > NeckLow || cost >= best) continue;
                Vector3 on = On(r.Link, t);
                Vector2 to = OnCanvas(on);
                for (int i = 0; i < names.Count; i++) cost += Through(from * scale, to * scale, names[i].letters, 3 * scale) ? 1 : 0;
                if (cost >= best) continue;
                best = cost;
                at = t;
            }

            return at;
        }

        /// <summary>A line runs through a box, or past it nearer than so much.</summary>
        internal static bool Through(Vector2 a, Vector2 b, Rect q, float air)
        {
            float from = 0, to = 1;
            for (int k = 0; k < 2; k++)
            {
                float way = b[k] - a[k], low = q.min[k] - air - a[k], high = q.max[k] + air - a[k];
                if (Mathf.Abs(way) < 1e-4f)
                {
                    if (low > 0 || high < 0) return false;
                    continue;
                }

                from = Mathf.Max(from, Mathf.Min(low / way, high / way));
                to = Mathf.Min(to, Mathf.Max(low / way, high / way));
            }

            return from < to;
        }

        void Tall(Vector2 size, float safeTop, float safeFoot)
        {
            const float m = HudKit.PortraitMargin;
            float width = TallWide(size), y;
            LayPath(PathFrom, RowTall - NameTall);
            y = Put(title, 0, 0, width) + 1;
            y += Put(does, 0, y, width);
            HudKit.PlaceTopLeft(who, m, NameTall + safeTop, new Vector2(width, y));
            Foot = whoFoot = NameTall + safeTop + y;
            Edge = size.y - NameTall - safeTop - 66;

            // what stays and the button, the reasons, the rest
            width = size.x - 2 * m;
            Vector2 stop = new Vector2(HudKit.Measure(stopText, stopText.text).x + 28, 40);
            float room = width - stop.x - 16;
            y = 14;
            HudKit.PlaceTopLeft(stopRect, width - stop.x, y, stop);
            stays.fontSize = 16;
            float left = y + (share > 0 ? -1 : 10);
            left += Put(stays, 0, left, room);
            LayBar(0, left + 8, Mathf.Min(150, room - 90));
            left += share > 0 ? 18 : 0;
            left += Put(unknown, 0, left, room);
            bool beside = share <= 0 && stays.text.Length == 0 && unknown.text.Length == 0;
            if (beside) left = y - 1 + LayFacts(0, y - 1, room);
            left += LayMoat(left + (beside ? 14 : 20));
            y = Mathf.Max(y + stop.y, left) + 18;
            foreach (Reason r in reasons)
            {
                if (r.Link == null) continue;
                r.Lay(width, true);
                HudKit.PlaceTopLeft(r.Rect, 0, y, new Vector2(width, r.High));
                y += r.High + 20;
            }

            if (!beside) y += LayFacts(0, y, width);
            more.Show(known.Count > 0);
            more.Text.text = unfolded ? "less" : "more";
            more.Reach = 10;
            if (known.Count > 0) more.Place(0, y + 14);
            ahead.Show(ChainFate.Known(ChainState.Picked));
            ahead.Reach = 10;
            ahead.Place(width - ahead.Fit(), y + 14);
            moreAt = y;
            y += known.Count > 0 || ChainFate.Known(ChainState.Picked) ? 34 : 0;
            moreFade.Show(unfolded);
            if (unfolded) y += LayExtras(0, y, width);
            HudKit.PlaceTopLeft(inner, m, 0, new Vector2(width, y + 10));
            float top = SheetTall * size.y, foot = size.y - FootTall - safeFoot;
            pushMost = Mathf.Max(0, y + 10 - (foot - top));
            push = Mathf.Clamp(push, 0, pushMost);
            LaySheet(size, safeFoot);
        }

        /// <summary>
        /// On a screen held upright: how far down from its top the words about a thing will reach, with the rows that others write under
        /// them, in heights of the screen. The camera asks before they are written.
        /// </summary>
        internal static float HeadOf(ChainNet.Node n)
        {
            if (only == null) return 0;
            Vector2 size = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out _, out float safeTop);
            string name = ChainWords.Title(n);
            // the words there now may be those of another thing, still fading
            (float a, float b) = (only.title.fontSize, only.does.fontSize);
            (only.title.fontSize, only.does.fontSize) = (TitleSize(name, true), DoesTall);
            float width = TallWide(size), y = HudKit.Measure(only.title, name, width).y + 1 + HudKit.Measure(only.does, ChainWords.WhatItDoes(n) + ChainWords.Held(n), width).y;
            (only.title.fontSize, only.does.fontSize) = (a, b);
            return (NameTall + safeTop + y + Mathf.Max(ChainShiftPanel.Under(n), PersonDoor.Lines(n))) / size.y;
        }

        static ChainReasons only;

        const float DoesTall = 16.5f;

        static float TitleSize(string name, bool upright) => name.Length > 22 ? upright ? 23 : 27 : upright ? 28 : 34;

        /// <summary>How wide the words about the picked thing may be on a screen held upright: in a year of the past its figure stands at the right.</summary>
        static float TallWide(Vector2 size) => size.x - 2 * HudKit.PortraitMargin - (ChainState.Net.Today ? 0 : 150);

        /// <summary>
        /// The two lines at the height of the picked one; on a narrow screen each in two short ones. They stand at the left edge only if
        /// nothing that lights up stands or falls there, seen from where the camera goes.
        /// </summary>
        void LayLevel(Vector2 size, CameraPose pose)
        {
            foreach (TextMeshProUGUI t in new[] { over, under })
            {
                t.textWrappingMode = upright ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                t.rectTransform.sizeDelta = upright ? FrontierUi.Balanced(t, 124) : HudKit.Measure(t, t.text);
            }

            ChainNet.Node n = ChainState.Picked;
            levelFits = n != null && ChainState.Chain.Count > 0 && ChainForm.Now != null;
            if (!levelFits) return;
            Vector2 On(Vector3 at) => ChainRoot.OnScreen(at, pose) * size.y + 0.5f * size;
            Vector3 Stand(ChainNet.Node of) => ChainForm.Now.Stand(of);
            float right = (upright ? HudKit.PortraitMargin : HudKit.Margin) + Mathf.Max(over.rectTransform.sizeDelta.x, under.rectTransform.sizeDelta.x) + 8;
            float middle = On(Stand(n)).y, top = middle + over.rectTransform.sizeDelta.y + 10, foot = middle - under.rectTransform.sizeDelta.y - 10;
            bool Covers(Vector2 p) => p.x < right && p.y < top && p.y > foot;
            foreach (ChainNet.Link l in ChainState.Chain)
            {
                foreach (ChainNet.Node end in new[] { l.From, l.To })
                {
                    if (end != n && Covers(On(Stand(end) - new Vector3(ChainForm.Now.Reach(end), 0, 0)))) levelFits = false;
                }

                Vector3[] way = ChainForm.Now.WayOf(l);
                for (int i = 0; way != null && i < way.Length; i += 3) levelFits &= !Covers(On(way[i]));
            }
        }

        /// <summary>The sheet as far as it is pushed up: first its edge climbs, then what is on it runs under that edge.</summary>
        void LaySheet(Vector2 size, float safeFoot)
        {
            float edge = SheetTall * size.y - push, top = Mathf.Max(edge, Mathf.Max(PushedTall, whoFoot + 12)), foot = size.y - FootTall - safeFoot;
            HudKit.PlaceTopLeft(sheet, 0, top, new Vector2(size.x, foot - top));
            HudKit.PlaceTopLeft(ground.rectTransform, 0, 0, new Vector2(size.x, foot - top + 200));
            HudKit.PlaceTopLeft(brow.rectTransform, 0, -46, new Vector2(size.x, 46));
            grip.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(34, 3));
            grip.enabled = pushMost > 4;
            HudKit.PlaceTopLeft(view, 0, 6, new Vector2(size.x, foot - top - 6));
            HudKit.PlaceTopLeft(inner, HudKit.PortraitMargin, edge - top, inner.sizeDelta);
            sheetTop = size.y - top;
            SheetTop = sheetTop * canvas.scaleFactor;
        }

        /// <summary>On a screen held upright: how high the card's edge stands over the foot of the screen, px; 0: there is no card.</summary>
        internal static float SheetTop { get; private set; }

        // ------------------------------------------------------------------ a frame

        bool Here => Tells && FrontierHud.Shown && ChainWords.Aside && ChainState.Shock == null && !FrontierWalk.Running && !(FrontierState.Placing && FrontierRoot.Presence > 0.5f) && !root.TourActive;

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            bool here = root != null && root.IsLoaded && ChainRoot.Ready && Here;
            fade.Speed = here && !stale ? 4 : 9;
            fade.Show(here && !stale);
            fade.Tick(dt);
            // they stand at the height of their limbs: first what is picked has to have grown round it
            if (here && stale && fade.Alpha <= 0 && !ChainForm.Now.Busy)
            {
                content.gameObject.SetActive(true);
                Say();
                fade.Show(true);
            }

            Open = here && !ScreenLayout.IsPortrait && reasons[0].Link != null;
            if (!here)
            {
                Title = null;
                if (last != null) Point(null);
            }
            else if (Title == null) stale = true;

            PointerLine(dt);
            if (fade.Alpha <= 0 && !fade.Shown)
            {
                Edge = SheetTop = 0;
                sheetAt = -1;
                kept.Clear();
                passing.Clear();
                Hairlines.Clear();
                StopRoom = default;
                return;
            }

            if (Title != null && (layoutVersion != ScreenLayout.Version || laidOut != canvasRect.rect.size)) Lay();
            if (here) Again();
            Pointing();
            Draw(dt);
        }

        /// <summary>What comes to lie under a pointer that does not move is not pointed at: after a click one sees the new chain whole.</summary>
        void Pointing()
        {
            Reason at = null;
            if (resting && (PointerInput.Position - rested).sqrMagnitude > 9 * LabelSystem.UiScale * LabelSystem.UiScale) resting = false;
            foreach (Reason r in reasons)
            {
                if (r.Link != null && r.Over && !resting) at = r;
            }

            at ??= held;
            if (at != last) Point(at);
        }

        void Point(Reason at)
        {
            last = at;
            ChainState.Pointed = at?.Link;
        }

        Vector3 OnCanvas(Vector3 chain)
        {
            Vector3 p = root.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(chain));
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            return new Vector3(p.x / scale, p.y / scale, p.z);
        }

        void Draw(float dt)
        {
            Vector2 size = laidOut;
            foreach (FrontierWord c in crumbs) c.Tick(dt);
            land.Tick(dt);
            moat.Tick(dt);
            more.Tick(dt);
            ahead.Tick(dt);
            moreFade.Tick(dt);
            stopLit = Mathf.MoveTowards(stopLit, stopOver ? 1 : 0, 8 * dt);
            Tint(stopFill, Color.Lerp(Glass, GlassLit, stopLit));
            Tint(stopRim, Alpha(FrontierUi.Bright, Mathf.Lerp(0.16f, 0.55f, stopLit)));
            Fill(dt);
            LayStop(size, dt);
            if (upright && Mathf.Abs(glide) > 1 && !PointerInput.Pressed)
            {
                push = Mathf.Clamp(push + glide * dt, 0, pushMost);
                glide *= Mathf.Exp(-5 * dt);
            }

            if (upright && pushTo >= 0)
            {
                push = Mathf.Lerp(push, pushTo, 1 - Mathf.Exp(-9 * dt));
                if (Mathf.Abs(push - pushTo) < 0.5f) pushTo = -1;
            }

            if (upright && Mathf.Abs(sheetAt - push) > 0.05f)
            {
                sheetAt = push;
                HudKit.SafeInsets(canvas.scaleFactor, out float safeFoot, out _);
                LaySheet(size, safeFoot);
            }

            bool look = (looks -= dt) <= 0;
            if (look)
            {
                looks = Every;
                names.Clear();
                root.Labels.Shown(names);
                kept.Clear();
                passing.Clear();
                float climb = Climb(size);
                foreach (RectTransform r in blocks)
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    r.GetWorldCorners(corners);
                    Rect at = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                    if (climb != 0 && (r == over.rectTransform || r == under.rectTransform))
                    {
                        passing.Add(new Rect(at.x, at.y + Mathf.Min(0, climb), at.width, at.height + Mathf.Abs(climb)));
                        at.y += climb;
                    }

                    kept.Add(at);
                }
            }

            Hairlines.Clear();
            foreach (Reason r in reasons)
            {
                if (r.Link == null) continue;
                bool grows = !upright && Drawn(r.Link);
                Vector2 from = new Vector2(columnX - 12, size.y - r.Y - 12);
                if (look && grows) r.Goal = Free(r, from);
                r.At = Mathf.MoveTowards(r.At, r.Goal, 0.5f * dt);
                Vector3 neck = grows ? OnCanvas(On(r.Link, r.At)) : Vector3.back;
                bool drawn = neck.z > 0 && neck.x > 40 && neck.x < columnX - 40 && neck.y > 60 && neck.y < size.y - 60;
                if (drawn) Hairlines.Add((from * canvas.scaleFactor, (root.Rig.Flying ? Then(r, size) : (Vector2)neck) * canvas.scaleFactor));
                // the wood it leads to has to have grown there
                r.Tick(dt, last == null ? 0 : last == r ? 1 : -1, !upright, drawn && ChainState.Settled01 > 0.8f, from, neck);
            }

            Level(dt, size, look);
        }

        /// <summary>How far the sheet stood pushed up when it was laid; how high the two lines at the height of the picked one stood last.</summary>
        float sheetAt = -1, levelAt;

        /// <summary>The bar fills once.</summary>
        void Fill(float dt)
        {
            if (share <= 0 || filled >= 1) return;
            filled = Mathf.MoveTowards(filled, 1, 1.6f * dt);
            float w = bar.sizeDelta.x, to = share * (1 - (1 - filled) * (1 - filled)), plain = richer ? Mathf.Min(to, ChainWords.Usual) : to;
            usual.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(w * plain, 4));
            gold.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(w * plain, 0), new Vector2(w * (to - plain), 4));
        }

        /// <summary>How far the two lines at the height of the picked one still climb until the camera has come to rest, screen px.</summary>
        float Climb(Vector2 size)
        {
            if (ChainState.Picked == null || ChainForm.Now == null || !root.Rig.Flying) return 0;
            return ((0.5f + ChainRoot.OnScreen(ChainForm.Now.Stand(ChainState.Picked), root.Rig.Goal).y) * size.y - levelAt) * canvas.scaleFactor;
        }

        /// <summary>The line at the height of the picked one: what is over it stands on it, and it stands on what is under.</summary>
        /// <param name="look">Now is the time to see what stands in its way.</param>
        void Level(float dt, Vector2 size, bool look)
        {
            ChainNet.Node n = ChainState.Picked;
            bool on = false, above = false, below = false;
            float x0 = 0, x1 = 0, y = 0;
            if (n != null && levelFits && ChainGpu.Now != null)
            {
                foreach (ChainNet.Link l in ChainState.Chain)
                {
                    above |= l.From == n;
                    below |= l.To == n;
                }

                Vector3 at = ChainGpu.Now.At[n.Index], p = OnCanvas(at);
                float reach = ChainGpu.Now.Reach[n.Index] * ChainRoot.PixelsAtOne / Mathf.Max(0.1f, p.z) / Mathf.Max(1e-4f, canvas.scaleFactor);
                y = levelAt = Mathf.Round(p.y);
                // where its words would lie on the line that says who works there, they begin under that line
                float door = size.y - PersonDoor.Foot;
                // upright that line runs from the left edge as this one does: there the rule itself keeps out from under it too
                float stands = !upright || above ? over.rectTransform.sizeDelta.y : 0;
                if (PersonDoor.Foot > 0 && y + 6 + stands > door && y - 7 - under.rectTransform.sizeDelta.y < door + 26) y = Mathf.Round(door - stands - 10);
                // it comes close to the thing itself; where a name stands at its height, <see cref="Ends"/> stops it before the name
                x1 = p.x - Mathf.Max(reach + 24, upright ? 50 : 60);
                float room = Mathf.Max(over.rectTransform.sizeDelta.x, under.rectTransform.sizeDelta.x);
                x0 = upright ? HudKit.PortraitMargin : HudKit.Margin;
                // beside the card and the rows under it, where the line runs at their height
                if (!upright && size.y - y < CardFoot + 44) x0 = Mathf.Max(HudKit.Margin + Words, PersonDoor.Right) + 24;
                if (look) endGoal = Ends(x0 + room, x1, y);
                end = levelOn <= 0 ? endGoal : Mathf.Lerp(end, endGoal, 1 - Mathf.Exp(-7 * dt));
                x1 = Mathf.Min(x1, end);
                on = p.z > 0 && x1 - x0 > (upright ? 0.75f * room : 160) && y > (upright ? sheetTop + 40 : 90) && y < size.y - (upright ? whoFoot + 40 : 80);
            }

            levelOn = Mathf.MoveTowards(levelOn, on && ChainState.Since > 0.2f ? 1 : 0, 3 * dt);
            bool drawn = levelOn > 0;
            if (level.enabled != drawn) level.enabled = drawn;
            // upright there is no room beside the card, and it may reach down to the line: the words over it give way
            bool a = drawn && above && (!upright || size.y - levelAt - 6 - over.rectTransform.sizeDelta.y >= CardFoot), b = drawn && below;
            if (over.gameObject.activeSelf != a) over.gameObject.SetActive(a);
            if (under.gameObject.activeSelf != b) under.gameObject.SetActive(b);
            if (!drawn) return;
            Tint(level, Alpha(FrontierUi.Plain, 0.42f * levelOn));
            if (!on) return;
            level.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), new Vector2(x0, y), new Vector2((x1 - x0) * levelOn, 4));
            over.alpha = under.alpha = levelOn;
            over.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(x0, y + 6), over.rectTransform.sizeDelta);
            under.rectTransform.Place(Vector2.zero, new Vector2(0, 1), new Vector2(x0, y - 7), under.rectTransform.sizeDelta);
        }

        /// <summary>How far down the card of the picked one reaches, with the rows that others write under it.</summary>
        float CardFoot => Mathf.Max(whoFoot, ChainShiftPanel.Rows, PersonDoor.Foot);

        /// <summary>How far to the right the line runs at this height until it comes to a name, or to something that is lit.</summary>
        float Ends(float from, float to, float y)
        {
            float scale = canvas.scaleFactor, least = to;
            for (int i = 0; i < names.Count; i++)
            {
                Rect q = names[i].letters;
                // nor does it run close under a name, like a stroke under a word
                if (q.yMin / scale - 14 < y && q.yMax / scale + 5 > y && q.xMax / scale > from) least = Mathf.Min(least, q.xMin / scale - 16);
            }

            ChainGpu now = ChainGpu.Now;
            for (int i = 0; i < now.At.Length; i++)
            {
                if (ChainState.Picked.Index == i || Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) <= 0) continue;
                Vector3 p = OnCanvas(now.At[i]);
                float reach = now.Reach[i] * ChainRoot.PixelsAtOne / Mathf.Max(0.1f, p.z) / scale;
                if (p.z > 0 && p.x + reach > from && Mathf.Abs(p.y - y) < 0.4f * reach + 4) least = Mathf.Min(least, p.x - reach - 16);
            }

            return Mathf.Max(from, least);
        }

        /// <summary>Under the name of what the pointer is over what that does: known without a click.</summary>
        void PointerLine(float dt)
        {
            Pick on = FrontierMode.Now == Mode.Why && FrontierHud.Shown && ChainState.Net != null && ChainState.Shock == null && !PointerInput.Pressed && !FrontierPointer.Mute ? FrontierPicks.Hovered : null;
            ChainNet.Node n = on != null && !ReferenceEquals(on, FrontierState.Picked) && on.Named?.Invoke() != true ? on.Data as ChainNet.Node : null;
            if (n != null && (!ReferenceEquals(on, hovered) || hoveredIn != ChainState.Net.Now))
            {
                hovered = on;
                hoveredIn = ChainState.Net.Now;
                pointed.text = ChainWords.WhatItDoes(n) + ChainFate.Unsaid(n);
                pointerSize = FrontierUi.Balanced(pointed, 300);
            }

            pointerFade.Show(n != null && pointed.text.Length > 0);
            FrontierPointerName.Under = n != null && pointed.text.Length > 0 ? pointerSize : default;
            pointerFade.Tick(dt);
            if (pointerFade.Alpha <= 0) return;
            // under the first letter of the name, wherever the interface puts that
            float right = canvasRect.rect.width - (Open ? Column + 2 * HudKit.Margin : 0) - HudKit.Gap, x = Mathf.Max(HudKit.Gap, Mathf.Min(FrontierPointerName.Left, right - pointerSize.x));
            pointer.Place(Vector2.zero, new Vector2(0, 1), new Vector2(Mathf.Round(x), FrontierPointerName.Foot), pointerSize);
        }
    }

    /// <summary>Tells how far a finger has pushed a piece of the interface up or down, wherever on it the finger came down.</summary>
    internal sealed class ChainPush : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public Action<float> Began, Moved;

        public void OnBeginDrag(PointerEventData e) => Began?.Invoke(e.position.y);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position.y);
    }
}
