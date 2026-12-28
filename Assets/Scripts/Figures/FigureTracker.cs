using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Humans;
using Why.Humans.Bands;
using Why.Humans.Lives;
using Why.UI;

namespace Why.Figures
{
    /// <summary>
    /// Follows famous people through their lives. A click on a famous name, or on a row of the panel of the people alive at the
    /// moment under the camera (F), opens the lens on that life: all of it stands in the part of the screen the card leaves free,
    /// a light lives it from birth to death (<see cref="FollowedLife"/>), and threads run to those who shaped them and whom they
    /// shaped (<see cref="FigureLinksLayer"/>), each of whom can be followed in turn. Esc or the card's button leads back; another
    /// view, or the tour, lets go.
    /// <para>In landscape both panels stand at the right edge; on a portrait screen they are a sheet under the title. The panel
    /// starts hidden there and in the views that lead up to the present, where it would cover Now. A person's state is named as
    /// it was in the year shown: in the rows the year under the camera, on the card the year the light has reached (Stalin's
    /// Russia, then his Soviet Union). Where a stream does not name the state a person lived in, their own stands in
    /// (<see cref="OwnStates"/>: Freud in Austria-Hungary in 1914, not Germany).</para>
    /// </summary>
    public sealed class FigureTracker : GraphModule
    {
        const int MaxRows = 8, PortraitRows = 6;
        const float PanelWidth = 330, CardWidth = 380, EdgeMargin = 24, Pad = 18;

        /// <summary>Beyond this camera distance names are too small to be worth listing (as the landscape view frames it).</summary>
        const float MaxListDistance = 16f;

        /// <summary>
        /// Portrait: top of the sheet, below the HUD's title block (16 + up to about 100 with a three-line subtitle) and the F3
        /// stats panel (to 128), and the height (normalized device y) above which a followed life stays clear of the legend.
        /// </summary>
        const float PortraitTop = 132f, PortraitFoot = -0.38f;

        // canvas units
        const float PortraitMargin = HudKit.PortraitMargin, HeaderHeight = 46f, RowHeight = 44f, RowPitch = 46f, LinkHeight = 28f, LinkHeader = 26f;
        const float ButtonWidth = 92f, ButtonHeight = 26f, MarkSize = 15f;
        const float TextSize = 14f, SentenceSize = 15f, NameSize = 24f;

        /// <summary>The time around a followed life that the lens shows on each side: a share of the life, and at least so many years.</summary>
        const double AroundShare = 0.32, AroundYears = 14;

        /// <summary>
        /// The offset of the lens on a life: large enough that its years stand evenly, small enough that single precision still
        /// tells the days apart.
        /// </summary>
        const double LensYears = 3000;

        /// <summary>The length of the lens (world units), and room beside the followed life for its years and those linked to it (canvas units).</summary>
        const float WideLength = 10f, TallLength = 5f, WideBefore = 330f, WideAfter = 116f, TallBeside = 62f;

        static readonly Color Dim = new Color(0.66f, 0.69f, 0.76f), RowColor = new Color(1, 1, 1, 0.008f);

        /// <summary>Landscape views that open without the people panel: it sits over the present edge they lead up to.</summary>
        static readonly HashSet<string> QuietViews = new HashSet<string> { "civilizations", "modern", "present", "smv", "footprint" };

        /// <summary>
        /// Figures whose stream does not name the state they lived in: the Holy Roman Empire / Germany stream also carries
        /// the Habsburg lands, where Vienna and Brno would otherwise read "German states" or "Germany". The states they
        /// lived in by period, each from the year it begins (a null name hands back to the stream's, as for Hitler in
        /// Munich from 1913); the stream's own names cover the years before the first. Freud's Austria ended with the
        /// annexation of 1938, the year he left for London; Meitner left Berlin for Stockholm the same year. Augustine's
        /// Hippo lay in the western half of the empire, which the Romans' stream does not call Byzantium.
        /// </summary>
        static readonly Dictionary<string, (double start, string name)[]> OwnStates = new Dictionary<string, (double, string)[]>
        {
            ["augustine_of_hippo"] = new[] { (354.0, "Romans") },
            ["maria_theresa"] = new[] { (1717.0, "Habsburg Austria") },
            ["beethoven"] = new[] { (1806.0, "Austrian Empire") },
            ["gregor_mendel"] = new[] { (1822.0, "Austrian Empire"), (1867.0, "Austria-Hungary") },
            ["sigmund_freud"] = new[] { (1856.0, "Austrian Empire"), (1867.0, "Austria-Hungary"), (1918.0, "Austria"), (1938.0, "Britain") },
            ["lise_meitner"] = new[] { (1878.0, "Austria-Hungary"), (1907.0, (string)null), (1938.0, "Sweden"), (1960.0, "Britain") },
            ["adolf_hitler"] = new[] { (1889.0, "Austria-Hungary"), (1913.0, (string)null) },
        };

        /// <summary>A person on a panel: the shape of their role, their name, and what a click on it does.</summary>
        sealed class Row
        {
            public Button Button;
            public TextMeshProUGUI Label;
            public RoleMark Mark;
            public Figure Figure;
        }

        /// <summary>Tells while the pointer is on a row: once it has moved there, not when a row appears under a resting pointer.</summary>
        sealed class Pointed : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler
        {
            public Action<bool> Changed;

            public void OnPointerMove(PointerEventData _) => Changed?.Invoke(true);

            public void OnPointerExit(PointerEventData _) => Changed?.Invoke(false);
        }

        GraphRoot root;
        List<Figure> figures = new List<Figure>();
        HumanWorld world;
        Dictionary<string, FamousLife> lives = new Dictionary<string, FamousLife>();
        FollowedLife followed;

        Canvas canvas;
        CanvasGroup panelGroup, cardGroup;
        RectTransform panelRect, cardRect;
        TextMeshProUGUI panelTitle, cardName, cardMeta, cardSentence, cardHeight;
        RoleMark cardMark;
        Button panelClose, cardClose;
        readonly List<Row> rows = new List<Row>(), links = new List<Row>();
        readonly List<GameObject> linkHeaders = new List<GameObject>();

        /// <summary>The state the card names now, and the one sentence on it: about the person, or about the link under the pointer.</summary>
        string cardState, sentence;

        // F toggles the people panel of the current orientation; portrait starts without it, and so do the quiet views
        bool panelEnabled = true, portraitPanelEnabled, portraitLayout;
        string panelView;
        float nextSample;
        double yearUnderCamera = double.NaN;
        int layoutVersion = -1;
        Figure following;
        ViewPreset returnPreset, followPreset;

        /// <summary>The one that follows lives, and whose lives it can follow: what the search finds them by.</summary>
        public static FigureTracker Current { get; private set; }

        public IReadOnlyList<Figure> Drawn => figures;

        /// <summary>The figure whose life is followed; null while none is.</summary>
        public Figure Following => following;

        public override int Order => 20;

        public override void Init(GraphRoot graphRoot)
        {
            Current = this;
            root = graphRoot;
            root.FocusChanged += OnFocusChanged;
            root.OrientationChanged += OnOrientationChanged;
            BuildUi();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (root == null) return;
            root.FocusChanged -= OnFocusChanged;
            root.OrientationChanged -= OnOrientationChanged;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            GraphContext ctx = graphRoot.Context;
            world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            FamousLives drawn = ctx.Shared<FamousLives>(FamousLives.DrawnKey);
            List<FamousLife> famous = ctx.Shared<List<FamousLife>>(FamousLives.SharedKey);
            if (drawn == null || famous == null || graphRoot.Labels == null) return;
            foreach (FamousLife life in famous) lives[life.Id] = life;
            followed = new FollowedLife(canvas.transform, graphRoot.Labels, drawn, transform);
            // only the people whose lives are drawn can be followed
            figures = (ctx.Shared<List<Figure>>(FigureLinksLayer.SharedKey) ?? new List<Figure>()).Where(f => lives.ContainsKey(f.id)).ToList();
            Frontier.FrontierShots.Setting("figure", id =>
            {
                if (figures.Find(f => f.id == id) is { } one) Follow(one);
                else StopFollowing();
            });
        }

        void BuildUi()
        {
            canvas = UiFactory.CreateCanvas("FigureTracker", 30, transform);

            panelRect = Block("PeoplePanel", out panelGroup);
            panelTitle = HudKit.Line(panelRect, "Title", "", HudKit.SizeTitle, GraphStyle.Text, FontStyles.Bold);
            panelClose = HudKit.Button(panelRect, "Hide", "Hide  <color=#" + UiFactory.Hex(Dim) + ">(F)</color>", TextSize, TogglePanel);
            for (int i = 0; i < MaxRows; i++) rows.Add(AddRow(panelRect));

            cardRect = Block("FigureCard", out cardGroup);
            cardClose = HudKit.Button(cardRect, "Back", "Back  <color=#" + UiFactory.Hex(Dim) + ">(Esc)</color>", TextSize, StopFollowing);
            cardMark = RoleMark.Create(cardRect);
            cardName = HudKit.Line(cardRect, "Name", "", NameSize, Color.white, FontStyles.Bold);
            cardMeta = HudKit.Line(cardRect, "Meta", "", TextSize, Dim);
            cardSentence = UiFactory.Text(cardRect, "Sentence", "", SentenceSize, GraphStyle.Text);
            cardHeight = UiFactory.Text(cardRect, "Height", "", TextSize, Dim);
            LabelSystem.KeepClear(panelRect);
            LabelSystem.KeepClear(cardRect);
            Layout();
        }

        RectTransform Block(string name, out CanvasGroup group)
        {
            RectTransform panel = HudKit.FramedPanel(canvas.transform, name, 0.99f, true);
            group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            panel.gameObject.SetActive(false);
            return panel;
        }

        Row AddRow(Transform parent)
        {
            Row row = new Row();
            row.Button = HudKit.Button(parent, "Row", "", SentenceSize, () => Follow(row.Figure));
            ((Image)row.Button.targetGraphic).color = RowColor;
            row.Label = row.Button.GetComponentInChildren<TextMeshProUGUI>();
            row.Label.alignment = TextAlignmentOptions.MidlineLeft;
            row.Label.overflowMode = TextOverflowModes.Ellipsis;
            row.Label.rectTransform.Fill(34, 0, 6, 0);
            row.Mark = RoleMark.Create(row.Button.transform);
            return row;
        }

        /// <summary>Places both panels for the current orientation (see the class summary).</summary>
        void Layout()
        {
            layoutVersion = ScreenLayout.OrientationVersion;
            portraitLayout = ScreenLayout.IsPortrait;
            for (int i = 0; i < rows.Count; i++)
            {
                if (portraitLayout) Place(rows[i].Button, i % 2 * 0.5f, 0.5f, HeaderHeight + i / 2 * RowPitch, RowHeight);
                else Place(rows[i].Button, 0, 1, HeaderHeight + i * RowPitch, RowHeight);
                rows[i].Mark.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(18, -14), Vector2.one * MarkSize);
            }

            panelTitle.rectTransform.Fill(Pad, 0, Pad, 12);
            ToCorner(panelClose);
            ToCorner(cardClose);
            if (following != null)
            {
                FillCard();
                Frame(followPreset, lives[following.id]);
            }

            nextSample = 0; // lists the people again, as many as this layout shows
        }

        static void ToCorner(Button b) =>
            ((RectTransform)b.transform).Place(Vector2.one, Vector2.one, new Vector2(-10, -10), new Vector2(ButtonWidth, ButtonHeight));

        /// <summary>A block of this height at the right edge, or in portrait as a full-width sheet under the HUD's title.</summary>
        void PlaceBlock(RectTransform rt, float width, float height)
        {
            if (portraitLayout) rt.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -PortraitTop), new Vector2(UiFactory.CanvasSize.x - 2 * PortraitMargin, height));
            else rt.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-EdgeMargin, 0), new Vector2(width, height));
        }

        /// <summary>A row across a share of its panel's width, this far under its top.</summary>
        static void Place(Button b, float from, float share, float down, float height)
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(from, 1);
            rt.anchorMax = new Vector2(from + share, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -down);
            rt.sizeDelta = new Vector2(-12, height);
        }

        void Update()
        {
            if (root == null) return;
            if (layoutVersion != ScreenLayout.OrientationVersion) Layout();
            if (!root.IsLoaded) return;
            // each view opens with its own default; F then toggles it until the view changes
            string view = root.CurrentPreset != null ? root.CurrentPreset.Id : null;
            if (view != panelView && view != StreamViews.Follow)
            {
                panelView = view;
                panelEnabled = view == null || !QuietViews.Contains(view);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && !HudKit.TypingInField())
            {
                if (kb.fKey.wasPressedThisFrame) TogglePanel();
                if (kb.escapeKey.wasPressedThisFrame && following != null) StopFollowing();
            }

            if (root.TourActive) LetGo();
            followed?.Tick(root.Rig);
            if (GraphTime.Now >= nextSample)
            {
                nextSample = GraphTime.Now + 0.25f;
                if (following == null) SampleTime();
                else FollowState();
            }

            bool wanted = portraitLayout ? portraitPanelEnabled : panelEnabled;
            Fade(panelGroup, wanted && following == null && !root.TourActive && !GraphReveal.On && !double.IsNaN(yearUnderCamera) && rows[0].Figure != null);
            Fade(cardGroup, following != null);
        }

        void TogglePanel()
        {
            if (portraitLayout) portraitPanelEnabled = !portraitPanelEnabled;
            else panelEnabled = !panelEnabled;
        }

        static void Fade(CanvasGroup g, bool on)
        {
            if (!on && g.alpha <= 0) return;
            g.alpha = Mathf.MoveTowards(g.alpha, on ? 1 : 0, GraphTime.Delta * 4);
            g.interactable = g.blocksRaycasts = g.alpha > 0.5f;
            if (g.gameObject.activeSelf != g.alpha > 0) g.gameObject.SetActive(g.alpha > 0);
        }

        /// <summary>Which moment of the human era is under the camera, and who was alive then.</summary>
        void SampleTime()
        {
            // the frontier lies beyond the branch's end: the people there are on the ground, not in this list
            if (Frontier.FrontierRoot.Here || root.CurrentPreset != null && root.CurrentPreset.Id == "frontier" || root.Rig.Ground != null && Frontier.FrontierRoot.Ready &&
                Frontier.FrontierRoot.ToFrontier(root.Rig.Pose.Target).z < 3.6f)
            {
                yearUnderCamera = double.NaN;
                return;
            }

            GraphWarp.Inverse(root.Rig.Pose.Target, out float u, out float _);
            double ya = DeepTime.YearsAgo(u);
            double year = DeepTime.NowYear - ya;
            // only on the human branch and close enough to read names; a portrait view frames its subject from its
            // own distance, so the limit follows the current preset's portrait / landscape distance ratio
            float maxDistance = MaxListDistance;
            ViewPreset preset = root.CurrentPreset;
            if (portraitLayout && preset != null)
            {
                maxDistance *= preset.Pose().Distance / Mathf.Max(preset.Distance, 1e-3f);
            }

            if (year < -3500 || root.Rig.Pose.Distance > maxDistance)
            {
                yearUnderCamera = double.NaN;
                return;
            }

            double now = DeepTime.NowYear;
            // "Lives today" aims at the middle of the lives it shows, years ago: until one goes elsewhere in it, its people are today's
            bool today = false;
            if (preset != null && preset.Id == "present")
            {
                GraphWarp.Inverse(preset.Pose().Target, out float aim, out float _);
                today = Math.Abs(year - (DeepTime.NowYear - DeepTime.YearsAgo(aim))) < 3;
            }

            if (today) year = now;
            yearUnderCamera = year;
            List<Figure> alive = figures.Where(f => f.AliveIn(year, now)).OrderByDescending(f => f.prominence).Take(portraitLayout ? PortraitRows : MaxRows).ToList();
            panelTitle.text = today ? "Alive today" : "Alive in " + FormatYear(year);
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                row.Figure = i < alive.Count ? alive[i] : null;
                row.Button.gameObject.SetActive(row.Figure != null);
                if (row.Figure == null) continue;
                Figure f = row.Figure;
                row.Mark.Show(f.role);
                string age = portraitLayout ? "" : ", age " + f.AgeIn(year); // two people side by side leave no room for it
                row.Label.text = $"{f.name}\n<size={TextSize}><color=#{UiFactory.Hex(Dim)}>{Roles.Word(f.role, f.id)}, {StateAt(f, year)}{age}</color></size>";
            }

            PlaceBlock(panelRect, PanelWidth, HeaderHeight + (portraitLayout ? (alive.Count + 1) / 2 : alive.Count) * RowPitch + 6);
        }

        /// <summary>The bright lines round the followed life, in straight pieces (world space), and the names of the lives linked to it: all names keep clear of them.</summary>
        public void KeepClearOf(List<(Vector3 a, Vector3 b)> pieces, List<(LabelSpec name, int life, float along)> names) => followed?.KeepClearOf(pieces, names, cardRect);

        /// <summary>Opens the lens on a person's lifetime.</summary>
        public void Follow(Figure f)
        {
            if (f == null || followed == null || !lives.TryGetValue(f.id, out FamousLife life)) return;
            if (following == null) returnPreset = root.CurrentPreset;
            following = f;
            double now = DeepTime.NowYear, around = Math.Max(AroundYears, (life.End - life.Born) * AroundShare);
            followPreset = new ViewPreset
            {
                Id = StreamViews.Follow, Title = f.name, Subtitle = Roles.Word(f.role, f.id) + ", " + f.Years, YaOld = now - (life.Born - around),
                YaNew = Math.Max(0, now - (life.End + around)), LogOffset = LensYears, RhoScale = 1.5f, YScale = 2.4f, StrataEmphasis = 0.12f, Pitch = 42
            };
            followed.Begin(life, !f.died.HasValue);
            cardRect.gameObject.SetActive(true); // its texts can be measured only then
            FillCard(); // before the framing, which keeps clear of it
            Frame(followPreset, life);
            root.Focus(followPreset, 2.2f);

            List<IdRange> ids = new List<IdRange> { IdRange.Single(life.HighlightId) };
            foreach (Figure other in f.Influencers.Concat(f.Influenced))
            {
                if (lives.TryGetValue(other.id, out FamousLife linked)) ids.Add(IdRange.Single(linked.HighlightId));
            }

            Highlighter.Set(ids.Take(8), GraphStyle.HighlightGlow, 0.65f);
        }

        /// <summary>
        /// Frames a life from its birth to its end across the part of the screen that the card leaves free, in the middle of that
        /// part's height: exact at the height and place of the life's middle.
        /// </summary>
        void Frame(ViewPreset p, FamousLife life)
        {
            Vector2 size = UiFactory.CanvasSize;
            float left, right, y;
            if (portraitLayout)
            {
                left = right = PortraitMargin + TallBeside;
                y = 0.5f * (1 - 2 * (PortraitTop + cardRect.sizeDelta.y) / size.y + PortraitFoot);
            }
            else
            {
                left = Mathf.Min(WideBefore, 0.2f * size.x);
                right = EdgeMargin + CardWidth + WideAfter;
                y = 0;
            }

            p.Length = portraitLayout ? TallLength : WideLength;
            p.FixedTarget = null;
            WarpState w = p.Warp();
            Vector3 outward = GraphWarp.NormalAt(DeepTime.Arc(w.FocusYearsAgo), w); // past on the left on a tall screen too
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            Vector3 a = life.Points[0], b = life.Points[life.Points.Length - 1];
            a = GraphWarp.ToWorld(a.x, a.y, a.z, w);
            b = GraphWarp.ToWorld(b.x, b.y, b.z, w);
            Quaternion turn = Quaternion.Euler(0, yaw, 0);
            Vector3 across = turn * Vector3.right, ahead = turn * Vector3.forward;

            // a point r to the right and q ahead of the target shows at x = r / (depth tan aspect), y = q sin / (depth tan), its depth being distance + q cos
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), wide = tan * size.x / size.y;
            float sin = Mathf.Sin(p.Pitch * Mathf.Deg2Rad), cos = Mathf.Cos(p.Pitch * Mathf.Deg2Rad), q = y * tan / (sin - y * tan * cos);
            float depth = Vector3.Dot(b - a, across) * size.x / (2 * (size.x - left - right) * wide);
            p.Distance = depth / (1 + q * cos);
            p.FixedTarget = 0.5f * (a + b) - across * ((left - right) / size.x * wide * depth) - ahead * (q * p.Distance);
            p.FixedYaw = yaw;
            p.PortraitWidth = 0;
        }

        /// <summary>
        /// The state a figure lived in in a year: their own where their stream does not name it (<see cref="OwnStates"/>),
        /// else the stream's name at the time.
        /// </summary>
        string StateAt(Figure f, double year)
        {
            string own = null;
            if (f.id != null && OwnStates.TryGetValue(f.id, out (double start, string name)[] periods))
            {
                foreach ((double start, string name) in periods)
                {
                    if (year >= start) own = name;
                }
            }

            if (own != null) return own;
            return world != null && world.ById.TryGetValue(f.civ, out Civ c) ? StreamNames.NameIn(c, year, DeepTime.NowYear) : f.civ;
        }

        /// <summary>Among whom somebody lived, in the middle of their life ("Romans"), and their stream by its whole name ("Amorites (Babylon)").</summary>
        internal string[] Home(Figure f)
        {
            string then = StateAt(f, 0.5 * (f.born + f.End(DeepTime.NowYear)));
            return world != null && world.ById.TryGetValue(f.civ, out Civ c) && c.Name != then ? new[] { then, c.Name } : new[] { then };
        }

        /// <summary>The card's line under the name: the years, the role and the state of the year the light has reached.</summary>
        string Meta() => following.Years + "  ·  " + Roles.Word(following.role, following.id) + "  ·  " + cardState;

        void FollowState()
        {
            string state = StateAt(following, followed.Moment);
            if (state == cardState) return;
            cardState = state;
            cardMeta.text = Meta();
        }

        /// <summary>Fills the card and sizes it to what it holds: who they are, one sentence, and the people they are linked to.</summary>
        void FillCard()
        {
            Figure f = following;
            cardState = StateAt(f, followed.Moment);
            cardMark.Show(f.role);
            cardName.text = f.name;
            cardMeta.text = Meta();
            sentence = f.blurb ?? "";
            cardSentence.text = sentence;

            float width = portraitLayout ? UiFactory.CanvasSize.x - 2 * PortraitMargin : CardWidth, inner = width - 2 * Pad, y = 14;
            float nameWidth = HudKit.Measure(cardName, f.name).x;
            if (nameWidth + 26 + ButtonWidth > inner + 6) y += ButtonHeight + 4; // the button stands over a long name
            HudKit.PlaceTopLeft(cardMark.rectTransform, Pad, y + 6, Vector2.one * (MarkSize + 3));
            HudKit.PlaceTopLeft(cardName.rectTransform, Pad + 27, y, new Vector2(nameWidth, 30));
            y += 36;
            HudKit.PlaceTopLeft(cardMeta.rectTransform, Pad, y, new Vector2(inner, 20));
            y += 28;

            // while the pointer is on a linked person, the sentence says what one gave the other: room for the longest of them
            float height = HudKit.Measure(cardSentence, sentence, inner).y;
            foreach (Figure other in f.Influencers) height = Mathf.Max(height, HudKit.Measure(cardSentence, f.Note(other) ?? "", inner).y);
            foreach (Figure other in f.Influenced) height = Mathf.Max(height, HudKit.Measure(cardSentence, other.Note(f) ?? "", inner).y);
            HudKit.PlaceTopLeft(cardSentence.rectTransform, Pad, y, new Vector2(inner, height));
            y += height + 8;

            // the line stands highest in the person's own years (FigureLines)
            cardHeight.text = f.height == null ? "Nobody has looked up when this life was at its height" : "At the height: " + f.height.Words(f.died, DeepTime.NowYear);
            height = HudKit.Measure(cardHeight, cardHeight.text, inner).y;
            HudKit.PlaceTopLeft(cardHeight.rectTransform, Pad, y, new Vector2(inner, height));
            y += height + 12;

            foreach (Row link in links) Destroy(link.Button.gameObject);
            foreach (GameObject header in linkHeaders) Destroy(header);
            links.Clear();
            linkHeaders.Clear();
            float by = AddLinks("Shaped by", f.Influencers, other => f.Note(other), 0, y);
            float of = AddLinks("Shaped", f.Influenced, other => other.Note(f), portraitLayout && f.Influencers.Count > 0 ? 0.5f : 0, portraitLayout || f.Influencers.Count == 0 ? y : by + 6);
            PlaceBlock(cardRect, CardWidth, Mathf.Max(by, of) + 10);
        }

        /// <summary>The people on one side of the links, under each other (in portrait in one half of the card); returns where they end.</summary>
        float AddLinks(string header, List<Figure> people, Func<Figure, string> note, float from, float y)
        {
            if (people.Count == 0) return y;
            float width = portraitLayout ? UiFactory.CanvasSize.x - 2 * PortraitMargin : CardWidth, share = portraitLayout ? 0.5f : 1;
            TextMeshProUGUI title = HudKit.Line(cardRect, "Header", header, TextSize, Dim);
            HudKit.PlaceTopLeft(title.rectTransform, from * width + Pad, y, new Vector2(share * width, LinkHeader));
            linkHeaders.Add(title.gameObject);
            y += LinkHeader - 4;
            foreach (Figure other in people)
            {
                Row link = AddRow(cardRect);
                link.Figure = other;
                link.Label.text = other.name;
                link.Mark.Show(other.role);
                link.Mark.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), Vector2.one * MarkSize);
                Place(link.Button, from, share, y, LinkHeight);
                string said = note(other);
                if (!string.IsNullOrEmpty(said)) link.Button.gameObject.AddComponent<Pointed>().Changed = on => cardSentence.text = on ? said : sentence;
                links.Add(link);
                y += LinkHeight + 2;
            }

            return y;
        }

        /// <summary>The screen flipped and the root has framed the view as it was: the life is framed again for the new shape.</summary>
        void OnOrientationChanged()
        {
            if (following == null) return;
            Layout();
            GraphWarp.AnimateTo(followPreset.Warp(), GraphRoot.ReframeSeconds);
            root.Rig.FlyTo(followPreset.Pose(), GraphRoot.ReframeSeconds);
        }

        /// <summary>Another view was chosen: the life is let go where it is.</summary>
        void OnFocusChanged(ViewPreset preset)
        {
            if (following != null && preset != followPreset) LetGo();
        }

        void LetGo()
        {
            if (following == null) return;
            following = null;
            followed.End();
            Highlighter.Clear();
        }

        void StopFollowing()
        {
            LetGo();
            if (returnPreset != null) root.Focus(returnPreset, 2f);
        }

        static string FormatYear(double year)
        {
            double y = Math.Round(year);
            return y < 1 ? Math.Max(1, -y).ToString("0") + " BCE" : y.ToString("0");
        }
    }
}
