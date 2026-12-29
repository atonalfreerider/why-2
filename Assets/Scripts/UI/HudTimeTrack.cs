using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.Director;

namespace Why.UI
{
    /// <summary>
    /// Time as the one control of the Why scene: a slim line along the bottom from the Big Bang to now, in the colour of the
    /// tier that begins there. Its scale is the path's own (<see cref="GraphWarp.BasePath"/>: the clock's arc, then the
    /// branch), so a stretch of the line is as long as the path it stands for. The stretch on screen is a brighter window on
    /// it, which moves as the view flies. Every view is a stop: five chapters are named under the line, the open chapter's
    /// other views above it, and past the line's end the frontier glows. A light runs along the line toward now.
    /// </summary>
    public sealed class HudTimeTrack
    {
        /// <summary>A word on the track: its place (centre, canvas units), how present and how bright it is.</summary>
        sealed class Word
        {
            public TextMeshProUGUI Text;
            public Image Plate;
            public float Width, X, Y, Shown = 1, Lit;

            public bool Holds(Vector2 p, float padX, float padY) =>
                Shown > 0.5f && Mathf.Abs(p.x - X) <= Width * 0.5f + padX && Mathf.Abs(p.y - Y) <= padY;
        }

        /// <summary>A view as a stop.</summary>
        sealed class Stop
        {
            public ViewPreset View;

            /// <summary>Its chapter, -1 for the whole of time.</summary>
            public int Chapter;

            /// <summary>The chapter's own view: the chapter's name is its word, and it needs no mark.</summary>
            public bool Main;

            /// <summary>Where it stands on the line, and the stretch it covers (0 the Big Bang .. 1 now).</summary>
            public float At, From, To;

            /// <summary>Its time, for the hover.</summary>
            public string When;

            public Word Word;
        }

        struct Hit
        {
            public Stop Stop;
            public string Scene;

            /// <summary>The bare line under the pointer: the moment there.</summary>
            public bool Moment;

            /// <summary>On the line (not on a word): a drag from here steps through the views.</summary>
            public bool OnLine;

            public float At;
            public bool Any => Stop != null || Scene != null;
        }

        /// <summary>
        /// The chapters, where each begins (years ago) and the view that opens it. Earth: 4.54 Ga (matter.json). Life: where the
        /// view of the early Earth ends. Humans: the first hominins, 7 Ma (life_clades.json). Civilizations: where the path
        /// leaves the clock.
        /// </summary>
        static readonly (string name, string view, double from)[] Chapters =
        {
            ("Cosmos", "cosmos", DeepTime.AgeU), ("Earth", "earth", 4.54e9), ("Life", "life", 3.5e9), ("Hominins", "hominins", 7e6),
            ("Civilizations", "civilizations", GraphWarp.BasePath.HandoffYearsAgo), ("The present", "frontier", 0)
        };

        const int NowChapter = 5;

        /// <summary>
        /// Each view's word, the moment its mark stands at (years ago: the event it is about, else one inside the stretch it
        /// covers, clear of its neighbours') and its time in words.
        /// </summary>
        static readonly Dictionary<string, (string name, double at, string when)> Known = new Dictionary<string, (string, double, string)>
        {
            { "overview", ("Everything", 0, "all 13.8 billion years") },
            { Laws.RootsFrame.View, ("The rules", DeepTime.AgeU, null) },
            { "cosmos", ("Cosmos", 1.03e10, "the first ten billion years") },
            { "stars", ("Stars", 4.8e9, "4.6 billion years ago") },
            { "earth", ("Early Earth", 4.0e9, "4.5 billion years ago") },
            { "life", ("Life", 2.0e9, "the last 4 billion years") },
            { "complex_life", ("Complex life", 1.0e9, "the last billion years") },
            { "permian_triassic", ("The Great Dying", 2.519e8, "252 million years ago") },
            { "mammals", ("Mammals", 1.4e8, "the last 250 million years") },
            { "kpg", ("The asteroid", 6.6e7, "66 million years ago") },
            { "hominins", ("Hominins", 2.0e6, "the last 7 million years") },
            { "prehistory", ("Prehistory", HumansBegin, "the last 300,000 years") },
            { "civilizations", ("Civilizations", 4000, "the last 5,000 years") },
            { "footprint", ("Human footprint", 1300, "the last 5,000 years") },
            { "modern", ("Modern era", 250, "the last 250 years") },
            { "smv", ("Women and men", 76, "United States, since 1950") },
            { "present", ("Lives today", 0, "the last 70 years") },
            { "frontier", ("The present", 0, "everyone alive today") },
        };

        /// <summary>What each view is called on the line, and the chapter it opens: by these words somebody looks for it.</summary>
        internal static IEnumerable<(string id, string name)> Words()
        {
            foreach ((string name, string view, double _) in Chapters) yield return (view, name);
            foreach (KeyValuePair<string, (string name, double at, string when)> k in Known) yield return (k.Key, k.Value.name);
        }

        /// <summary>Where the tiers begin: life with the last common ancestor, humans with Homo sapiens (life_clades.json).</summary>
        const double LifeBegins = 4.2e9, HumansBegin = 3e5;

        // rows, up from the track's bottom edge (the canvas's, or the safe area's); the scenes' words stand on the line's row,
        // in portrait on one of their own under the names. The moment under the pointer has the room between the views' names
        // and the key, whose words begin a little over the track's top
        const float LineY = 49, NamesY = 25, ViewsY = 73, MomentY = 94, TopY = 93;
        const float PortraitScenesY = 20, PortraitNamesY = 46, PortraitLineY = 69, PortraitViewsY = 92, PortraitMomentY = 112, PortraitTopY = 110;

        const float NameSize = 15f, ViewSize = 14f;
        const float WordGap = 16f, PortraitWordGap = 11f;

        /// <summary>Reach of the pointer around the line and its marks.</summary>
        const float LineReach = 13f, MarkReach = 8f;

        /// <summary>Half the dark gap between two chapters on the line.</summary>
        const float ChapterGap = 2f;

        /// <summary>A press that moves this far is a drag.</summary>
        const float DragSlop = 5f;

        /// <summary>Seconds the light takes from the Big Bang to now, and rests before the next.</summary>
        const float LightRun = 13f, LightRest = 3f;

        /// <summary>Moments sampled along the path to find the stretch on screen.</summary>
        const int Samples = 160;

        static readonly Color NameColor = new Color(0.70f, 0.71f, 0.75f), SceneColor = new Color(0.56f, 0.57f, 0.62f);
        static readonly Color NowColor = new Color(0.62f, 0.76f, 1f);

        readonly List<Stop> stops = new List<Stop>();
        readonly Word[] chapterWords = new Word[Chapters.Length];
        readonly List<Word> words = new List<Word>();
        readonly List<(string scene, Word word)> scenes = new List<(string, Word)>();
        readonly float[] bounds = new float[Chapters.Length];
        readonly TextMeshProUGUI moment;
        readonly TrackMesh line, light;
        readonly RectTransform shade, plates;
        readonly Image momentPlate;
        readonly Action<ViewPreset, float> go;
        readonly Action<string> openScene;

        readonly float[] arcs = new float[Samples + 1], seen = new float[Samples + 1];
        readonly List<Vector2> points = new List<Vector2>();
        readonly List<float> alphas = new List<float>();
        readonly List<float> bends = new List<float>(32);

        Vector2 pointer, press;
        Hit over, pressed;
        bool hovering, dragging, portrait, looked, lineDirty = true;
        float x0 = 150, x1 = 1575, nowX = 1625, lineY = LineY;
        float from, to = 1, wantFrom, wantTo = 1, grab, grabOffset, nextStep, toldAt = -1, momentWidth;

        /// <summary>How far the window has left the line for the sign of "The rules" (0..1): they hold before any time.</summary>
        float ruled;

        string told;
        Stop current, dragStop;
        readonly float lifeAt, humansAt; // where the two later tiers begin along the line
        double lightFrom; // when the light on its way left the Big Bang, on the clock that never stops
        int openChapter = -1, warpSeen = -1, camSeen = -1, screenSeen = -1;

        /// <summary>The track's block, the full width of the canvas along its bottom edge.</summary>
        public RectTransform Rect { get; }

        /// <summary>The moment nearest the middle of the screen (0 the Big Bang .. 1 now), and how much of the line is on it.</summary>
        public float Centre { get; private set; } = 0.5f;

        public float Covered => wantTo - wantFrom;

        /// <param name="go">Opens a view in so many seconds.</param>
        /// <param name="openScene">Opens another scene.</param>
        public HudTimeTrack(Transform parent, Action<ViewPreset, float> go, Action<string> openScene)
        {
            this.go = go;
            this.openScene = openScene;
            Rect = UiFactory.Rect(parent, "TimeTrack");
            Rect.Place(Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(UiFactory.LandscapeReference.x, TopY));
            shade = HudSoft.Shade(Rect, "Shade");
            plates = UiFactory.Rect(Rect, "Plates").Fill();
            lifeAt = Along(LifeBegins);
            humansAt = Along(HumansBegin);

            // the lines are redrawn while anything moves: on a canvas of their own, so the words are not laid out again with them
            RectTransform drawn = UiFactory.Rect(Rect, "Drawn").Fill();
            drawn.gameObject.AddComponent<Canvas>();
            line = TrackMesh.Add(drawn, "Line", DrawLine);
            light = TrackMesh.Add(drawn, "Light", DrawLight);

            for (int c = 0; c < Chapters.Length; c++)
            {
                bounds[c] = Along(Chapters[c].from);
                chapterWords[c] = AddWord(Chapters[c].name, NameSize, NameColor);
            }

            foreach (ViewPreset view in ViewPresets.All) AddStop(view);
            AddScene("Economy", GraphScene.Economy);
            AddScene("Your life", GraphScene.Personal);
            moment = HudKit.Line(Rect, "Moment", "", ViewSize, GraphStyle.Text, FontStyles.Normal, TextAlignmentOptions.Center);
            moment.alpha = 0;
            momentPlate = HudSoft.Under(plates, "Moment");
            HudSoft.Fade(momentPlate, 0);

            TrackTouch.Add(Rect, this);
            for (int i = 0; i <= Samples; i++) arcs[i] = ArcAt(i / (float)Samples);
        }

        void AddStop(ViewPreset view)
        {
            if (!Known.TryGetValue(view.Id, out (string name, double at, string when) known)) return;
            Stop stop = new Stop { View = view, When = known.when, At = Along(known.at), From = Along(view.YaOld), To = Along(view.YaNew) };
            // the rules stand before the beginning: a stub of their own, of no stretch of time
            if (view.Id == Laws.RootsFrame.View)
            {
                (stop.Chapter, stop.From, stop.To) = (-1, 0, 0);
            }
            else if (view.Id == "overview")
            {
                (stop.Chapter, stop.From, stop.To) = (-1, 0, 1);
            }
            else if (view.Id == Chapters[NowChapter].view)
            {
                stop.Chapter = NowChapter;
            }
            else
            {
                while (stop.Chapter < NowChapter - 1 && stop.At >= bounds[stop.Chapter + 1]) stop.Chapter++;
            }

            stop.Main = stop.Chapter >= 0 && view.Id == Chapters[stop.Chapter].view;
            // the tree of life is seen on the clock itself, without a window of its own
            if (view.Id == "life") (stop.From, stop.To) = (Along(LifeBegins), 1);
            stop.Word = stop.Main ? chapterWords[stop.Chapter] : AddWord(known.name, stop.Chapter < 0 ? NameSize : ViewSize, NameColor);
            if (!stop.Main && stop.Chapter >= 0)
            {
                stop.Word.Shown = stop.Word.Text.alpha = 0;
                HudSoft.Fade(stop.Word.Plate, 0);
            }

            stops.Add(stop);
        }

        void AddScene(string name, string scene) => scenes.Add((scene, AddWord(name, NameSize, SceneColor)));

        Word AddWord(string text, float size, Color color)
        {
            Word w = new Word { Text = HudKit.Line(Rect, text, text, size, color, FontStyles.Normal, TextAlignmentOptions.Center) };
            w.Width = HudKit.FitText(w.Text).x;
            w.Plate = HudSoft.Under(plates, text);
            words.Add(w);
            return w;
        }

        // ------------------------------------------------------------------ the scale

        /// <summary>Where a moment stands on the line: the share of the path from the Big Bang to it.</summary>
        static float Along(double yearsAgo)
        {
            double ya = Math.Min(Math.Max(yearsAgo, 0), DeepTime.AgeU);
            return Mathf.Clamp01(GraphWarp.BasePath.Sigma(DeepTime.Arc(ya), (float)ya) / GraphReveal.Length);
        }

        /// <summary>The moment (years ago) at a place on the line.</summary>
        static double YearsAgoAt(float at)
        {
            double sigma = Mathf.Clamp01(at) * GraphReveal.Length, turn = GraphWarp.BasePath.SigmaHandoff;
            if (sigma <= turn) return DeepTime.YearsAgo(1 - sigma / GraphWarp.BasePath.SigmaPerArc);
            double ln = GraphWarp.BasePath.LnHandoffC - (sigma - turn) / GraphWarp.BasePath.SigmaPerLn;
            return Math.Max(0, Math.Exp(ln) - GraphWarp.BasePath.BranchLogOffset);
        }

        static float ArcAt(float at)
        {
            float sigma = at * GraphReveal.Length;
            return sigma <= GraphWarp.BasePath.SigmaHandoff ? 1 - sigma / GraphWarp.BasePath.SigmaPerArc : DeepTime.Arc(YearsAgoAt(at));
        }

        float X(float at) => Mathf.LerpUnclamped(x0, x1, at);

        /// <summary>The tier whose rules hold at a place on the line, by its chapter: 0 matter, 1 life, 2 humans.</summary>
        public static int TierAt(float at) => at < Along(Chapters[2].from) ? 0 : at < Along(Chapters[3].from) ? 1 : 2;

        /// <summary>A view's time in words ("66 million years ago"), null for one that is no stop.</summary>
        public static string When(ViewPreset view) =>
            view?.Id != null && Known.TryGetValue(view.Id, out (string name, double at, string when) known) ? known.when : null;

        /// <summary>The same for the view now open (-1 where all of time is on screen); false when it is no stop of the track.</summary>
        public bool ViewTier(out int tier)
        {
            tier = current == null || current.Chapter < 0 ? -1 : current.Chapter < 2 ? 0 : current.Chapter == 2 ? 1 : 2;
            return current != null;
        }

        // ------------------------------------------------------------------ layout

        /// <summary>Lays the track out along the bottom of a canvas; returns its top (canvas units), where other blocks may start.</summary>
        public float Layout(Vector2 canvas, bool tall, float bottom)
        {
            portrait = tall;
            float margin = tall ? HudKit.PortraitMargin : HudKit.Margin, gap = tall ? PortraitWordGap : WordGap;
            float namesY = tall ? PortraitNamesY : NamesY, viewsY = tall ? PortraitViewsY : ViewsY, height = tall ? PortraitTopY : TopY;
            lineY = tall ? PortraitLineY : LineY;
            Rect.anchoredPosition = new Vector2(0, bottom);
            Rect.sizeDelta = new Vector2(canvas.x, height);
            shade.offsetMin = new Vector2(0, -bottom);
            shade.offsetMax = new Vector2(0, tall ? 70 : 62);

            // the ends: all of time on the left, the other scenes on the right, apart from the line
            Word now = chapterWords[NowChapter];
            SetText(now, tall ? "Now" : Chapters[NowChapter].name);
            Word everything = stops.Find(s => s.Chapter < 0)?.Word;
            float right = canvas.x - margin;
            for (int i = scenes.Count - 1; i >= 0; i--)
            {
                Word w = scenes[i].word;
                (w.X, w.Y) = (right - w.Width * 0.5f, tall ? PortraitScenesY : lineY);
                right -= w.Width + 24;
            }

            float left = margin;
            if (everything != null)
            {
                (everything.X, everything.Y) = (margin + everything.Width * 0.5f, tall ? PortraitScenesY : lineY);
                if (!tall) left += everything.Width + 28;
            }

            // room before the bar's beginning for the stub of the rules
            Word rules = stops.Find(s => s.View.Id == Laws.RootsFrame.View)?.Word;
            if (rules != null) left += StubLong;

            if (tall)
            {
                x0 = left + 2;
                nowX = canvas.x - margin - now.Width * 0.5f;
                x1 = nowX - 34;
            }
            else
            {
                x0 = left;
                nowX = right - 30 - now.Width * 0.5f;
                x1 = nowX - 52;
            }

            // the chapters under their stretches, the views of each over their marks
            List<Word> row = new List<Word>();
            if (rules != null) Place(rules, x0 - StubLong * 0.5f, namesY, row);
            for (int c = 0; c < NowChapter; c++) Place(chapterWords[c], X((bounds[c] + bounds[c + 1]) * 0.5f), namesY, row);
            Place(now, nowX, namesY, row);
            Spread(row, gap, margin, canvas.x - margin);
            for (int c = 0; c < Chapters.Length; c++)
            {
                row.Clear();
                foreach (Stop s in stops)
                {
                    if (s.Chapter == c && !s.Main) Place(s.Word, X(s.At), viewsY, row);
                }

                row.Sort((a, b) => a.X.CompareTo(b.X));
                Spread(row, gap, margin, canvas.x - margin);
            }

            foreach (Word w in words)
            {
                Vector2 at = new Vector2(Mathf.Round(w.X), Mathf.Round(w.Y));
                w.Text.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), at, new Vector2(w.Width, 22));
                HudSoft.Lay(w.Plate, at, w.Width);
            }

            looked = false;
            lineDirty = true;
            return bottom + height;
        }

        static void Place(Word word, float x, float y, List<Word> row)
        {
            word.X = x;
            word.Y = y;
            row.Add(word);
        }

        static void SetText(Word word, string text)
        {
            if (word.Text.text == text) return;
            word.Text.text = text;
            word.Width = HudKit.FitText(word.Text).x;
        }

        /// <summary>Moves the words of a row (in order) apart until none touch, each as near its place as the others allow.</summary>
        static void Spread(List<Word> row, float gap, float min, float max)
        {
            for (int pass = 0; pass < 60; pass++)
            {
                bool moved = false;
                for (int i = 1; i < row.Count; i++)
                {
                    Word a = row[i - 1], b = row[i];
                    float close = a.X + a.Width * 0.5f + gap - (b.X - b.Width * 0.5f);
                    if (close <= 0.05f) continue;
                    a.X -= close * 0.5f;
                    b.X += close * 0.5f;
                    moved = true;
                }

                foreach (Word w in row) w.X = Mathf.Clamp(w.X, min + w.Width * 0.5f, max - w.Width * 0.5f);
                if (!moved) return;
            }
        }

        // ------------------------------------------------------------------ per frame

        /// <summary>The view now open: its chapter opens with it.</summary>
        public void SetActive(ViewPreset view)
        {
            current = view == null ? null : stops.Find(s => s.View.Id == view.Id);
            lineDirty = true;
        }

        public void Tick(GraphRoot root, float dt)
        {
            Look(root);
            float ease = looked ? 1 - Mathf.Exp(-11f * dt) : 1;
            looked = true;
            Ease(ref from, wantFrom, ease);
            Ease(ref to, wantTo, ease);
            Ease(ref ruled, current?.View.Id == Laws.RootsFrame.View ? 1 : 0, ease);

            if (dragging && dragStop != null && dragStop != current && Time.unscaledTime >= nextStep)
            {
                nextStep = Time.unscaledTime + 0.35f;
                go(dragStop.View, 1.2f);
            }

            Stop named = dragging ? dragStop : hovering ? over.Stop : null;
            int open = named != null && named.Chapter >= 0 ? named.Chapter : current != null ? current.Chapter : -1;
            if (open != openChapter)
            {
                openChapter = open;
                lineDirty = true;
            }

            foreach (Stop s in stops)
            {
                bool shown = s.Main || s.Chapter < 0 || s.Chapter == openChapter;
                float lit = s == named || s == current ? 1 : 0;
                // a chapter's name also lights for the views in it
                if (s.Main && lit < 1 && current != null && current.Chapter == s.Chapter) lit = 0.55f;
                Light(s.Word, shown ? 1 : 0, lit, NameColor, dt);
            }

            foreach ((string scene, Word word) in scenes) Light(word, 1, hovering && over.Scene == scene ? 1 : 0, SceneColor, dt);
            TickMoment(dt);
            if (lineDirty) line.SetVerticesDirty();
            lineDirty = false;
            light.SetVerticesDirty();
        }

        void Ease(ref float value, float want, float share)
        {
            if (value == want) return;
            value = Mathf.Abs(want - value) < 2e-4f ? want : Mathf.Lerp(value, want, share);
            lineDirty = true;
        }

        void Light(Word word, float shown, float lit, Color rest, float dt)
        {
            if (word.Shown == shown && word.Lit == lit) return;
            word.Shown = Mathf.MoveTowards(word.Shown, shown, dt * 5);
            word.Lit = Mathf.MoveTowards(word.Lit, lit, dt * 7);
            Color c = Color.Lerp(rest, Color.white, word.Lit);
            c.a = word.Shown;
            word.Text.color = c;
            HudSoft.Fade(word.Plate, word.Shown);
            lineDirty = true;
        }

        /// <summary>The time of what the pointer is over, above it: a view's own, or the moment on the bare line.</summary>
        void TickMoment(float dt)
        {
            // "The rules" has no time of its own: no empty plate over it
            bool show = hovering && (over.Moment || !string.IsNullOrEmpty(over.Stop?.When)) || dragging && !string.IsNullOrEmpty(dragStop?.When);
            float alpha = Mathf.MoveTowards(moment.alpha, show ? 1 : 0, dt * 8);
            if (alpha != moment.alpha)
            {
                moment.alpha = alpha;
                HudSoft.Fade(momentPlate, alpha);
            }

            if (!show) return;
            if (!dragging && over.Moment && over.At != toldAt) told = Told(YearsAgoAt(toldAt = over.At));
            string text = (dragging ? dragStop?.When : over.Moment ? told : over.Stop.When) ?? "";
            if (moment.text != text)
            {
                moment.text = text;
                momentWidth = HudKit.Measure(moment, text).x;
            }

            float at = dragging ? grab : over.OnLine ? pointer.x : over.Stop.Word.X, margin = portrait ? HudKit.PortraitMargin : HudKit.Margin;
            at = Mathf.Clamp(at, margin + momentWidth * 0.5f, Rect.sizeDelta.x - margin - momentWidth * 0.5f);
            // (in "The rules" the key's second line hangs where these words would stand: over the key, then)
            bool above = !portrait && at - momentWidth * 0.5f < HudLegend.SecondEnds;
            Vector2 place = new Vector2(Mathf.Round(at), portrait ? PortraitMomentY : above ? Director.PanelPlacement.LegendTop + 19 : MomentY);
            moment.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), place, new Vector2(momentWidth, 22));
            HudSoft.Lay(momentPlate, place, momentWidth);
        }

        /// <summary>A moment in words: "2.4 billion years ago", "7,200 years ago", "1627".</summary>
        static string Told(double yearsAgo) => yearsAgo < 1 ? "now"
            : yearsAgo >= 5000 && yearsAgo < 1e4 ? (Math.Round(yearsAgo / 100) * 100).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " years ago"
            : DeepTime.FormatYearsAgo(yearsAgo, DeepTime.NowYear);

        /// <summary>
        /// Finds the stretch of time on screen whenever the camera or the warp moved: moments along the path, each as far
        /// inside the frame as its axis or its people stand (and gone where the lens fades it); the longest run of them.
        /// </summary>
        void Look(GraphRoot root)
        {
            CameraRig rig = root.Rig;
            if (warpSeen == GraphWarp.Version && camSeen == rig.Version && screenSeen == ScreenLayout.Version && !GraphReveal.On) return;
            warpSeen = GraphWarp.Version;
            camSeen = rig.Version;
            screenSeen = ScreenLayout.Version;
            Matrix4x4 view = rig.Cam.projectionMatrix * rig.Cam.worldToCameraMatrix;
            WarpState warp = GraphWarp.Current;
            // the strip under the track shows no moment
            float floor = 1 - 2 * lineY / Mathf.Max(UiFactory.CanvasSize.y, 1), best = float.MinValue;
            // zoomed into the unrolled streams the line of time is far off the frame: a moment also counts where it passes
            // the depth the camera looks at (round the clock that depth would draw all moments together)
            float depth = 0;
            if (warp.Unroll > 0.5f) GraphWarp.Inverse(rig.Pose.Target, out _, out depth);
            for (int i = 0; i <= Samples; i++)
            {
                Vector3 p = GraphWarp.ToWorld(arcs[i], GraphStyle.MatterY, 0);
                float inside = Inside(view, p, floor);
                p.y = GraphStyle.HumansY * warp.YScale;
                inside = Mathf.Max(inside, Inside(view, p, floor));
                if (depth > 0)
                {
                    p = GraphWarp.ToWorld(arcs[i], GraphStyle.MatterY, depth);
                    p.y = GraphStyle.HumansY * warp.YScale;
                    inside = Mathf.Max(inside, Inside(view, p, floor));
                }

                seen[i] = Mathf.Min(inside, 2 * (GraphWarp.FocusFade(arcs[i], warp) - 0.4f));
                if (seen[i] <= best) continue;
                best = seen[i];
                Centre = i / (float)Samples;
            }

            float longest = 0;
            for (int i = 0; i <= Samples; i++)
            {
                if (seen[i] <= 0) continue;
                int first = i;
                while (i < Samples && seen[i + 1] > 0) i++;
                float a = first == 0 ? 0 : first - seen[first] / (seen[first] - seen[first - 1]);
                float b = i == Samples ? Samples : i + seen[i] / (seen[i] - seen[i + 1]);
                if (b - a <= longest) continue;
                longest = b - a;
                wantFrom = a / Samples;
                wantTo = b / Samples;
            }

            if (best <= 0)
            {
                // zoomed in beside the line of time, no moment of it is on screen: the one the camera looks at
                GraphWarp.Inverse(rig.Pose.Target, out float u, out _);
                Centre = Along(DeepTime.YearsAgo(u));
                wantFrom = Mathf.Max(0, Centre - 0.5f / Samples);
                wantTo = Mathf.Min(1, Centre + 0.5f / Samples);
            }

            // while the graph grows from the Big Bang the window grows with it
            if (GraphReveal.On) wantTo = Mathf.Clamp(Grown, wantFrom, wantTo);
        }

        static readonly int RevealId = Shader.PropertyToID("_WhyReveal");

        /// <summary>How far the graph has grown along the line while it grows from the Big Bang (past 1: its outermost branches finish).</summary>
        static float Grown => Shader.GetGlobalVector(RevealId).x / GraphReveal.Length;

        /// <summary>How far a world point stands inside the frame: 1 at its middle, 0 at its edge, less outside.</summary>
        static float Inside(Matrix4x4 view, Vector3 p, float floor)
        {
            Vector4 c = view * new Vector4(p.x, p.y, p.z, 1);
            if (c.w <= 1e-4f) return -1;
            float x = c.x / c.w, y = c.y / c.w;
            return Mathf.Max(-1, Mathf.Min(1 - Mathf.Abs(x), Mathf.Min(1 - y, y + floor)));
        }

        // ------------------------------------------------------------------ the pointer

        Hit At(Vector2 p)
        {
            Hit hit = default;
            float padX = portrait ? 5 : 8, padY = 12;
            foreach ((string scene, Word word) in scenes)
            {
                if (!word.Holds(p, padX, padY)) continue;
                hit.Scene = scene;
                return hit;
            }

            foreach (Stop s in stops)
            {
                if (!s.Word.Holds(p, padX, padY)) continue;
                hit.Stop = s;
                return hit;
            }

            if (Mathf.Abs(p.y - lineY) <= LineReach && p.x >= x0 - StubLong && p.x < x0 - 6)
            {
                hit.Stop = stops.Find(s => s.View.Id == Laws.RootsFrame.View);
                if (hit.Stop != null) return hit;
            }

            if (Mathf.Abs(p.y - lineY) > LineReach || p.x < x0 - 6 || p.x > nowX + 16) return hit;
            hit.OnLine = true;
            hit.At = Mathf.Clamp01((p.x - x0) / (x1 - x0));
            if (p.x > (x1 + nowX) * 0.5f)
            {
                hit.Stop = stops.Find(s => s.Main && s.Chapter == NowChapter);
                return hit;
            }

            float near = MarkReach;
            foreach (Stop s in stops)
            {
                if (s.Main || s.Chapter < 0) continue;
                float d = Mathf.Abs(X(s.At) - p.x);
                if (d > near) continue;
                near = d;
                hit.Stop = s;
            }

            if (hit.Stop != null) return hit;
            hit.Moment = true;
            hit.Stop = Covering(hit.At);
            return hit;
        }

        /// <summary>The view with the closest look at a moment: the shortest stretch that covers it.</summary>
        Stop Covering(float at)
        {
            Stop best = null;
            foreach (Stop s in stops)
            {
                if (s.Chapter == NowChapter && s.Main || s.To <= 0 || at < s.From - 1e-4f || at > s.To + 1e-4f) continue;
                if (best == null || s.To - s.From < best.To - best.From - 1e-4f) best = s;
            }

            return best;
        }

        /// <summary>Where a stop is met when the window is dragged: at its mark, or for a chapter's own view before the next mark.</summary>
        float Station(Stop stop)
        {
            if (stop.Main && stop.Chapter == NowChapter) return nowX;
            if (!stop.Main) return X(stop.At);
            float next = bounds[stop.Chapter + 1];
            foreach (Stop s in stops)
            {
                if (s.Chapter == stop.Chapter && !s.Main) next = Mathf.Min(next, s.At);
            }

            return X((bounds[stop.Chapter] + next) * 0.5f);
        }

        internal bool Holds(Vector2 p) => At(p).Any;

        internal void Move(Vector2 p)
        {
            if (dragging) return;
            pointer = p;
            over = At(p);
            hovering = over.Any;
            lineDirty = true;
        }

        internal void Leave()
        {
            hovering = false;
            lineDirty = true;
        }

        internal void Press(Vector2 p)
        {
            Move(p);
            press = p;
            pressed = over;
            float a = X(from), b = X(to);
            // held inside the window, it keeps its place under the pointer; elsewhere on the line it comes to it
            grabOffset = p.x >= a && p.x <= b && to - from < 0.6f ? (a + b) * 0.5f - p.x : 0;
        }

        internal void Drag(Vector2 p)
        {
            if (!pressed.OnLine || (!dragging && Mathf.Abs(p.x - press.x) < DragSlop)) return;
            dragging = true;
            grab = Mathf.Clamp(p.x + grabOffset, x0, nowX);
            float near = float.MaxValue;
            Stop stop = null;
            foreach (Stop s in stops)
            {
                if (s.Chapter < 0) continue;
                // the stop in hand holds on a little, so a still hand does not flicker between two
                float d = Mathf.Abs(Station(s) - grab) - (s == dragStop ? 3 : 0);
                if (d >= near) continue;
                near = d;
                stop = s;
            }

            lineDirty = true;
            if (stop == dragStop) return;
            dragStop = stop;
            nextStep = Mathf.Max(nextStep, Time.unscaledTime + 0.1f);
        }

        internal void Release(Vector2 p)
        {
            bool dragged = dragging;
            Stop last = dragStop;
            dragging = false;
            dragStop = null;
            lineDirty = true;
            if (dragged)
            {
                if (last != null && last != current) go(last.View, 1.2f);
                Leave();
                return;
            }

            // a press that slid off what it began on is no click
            Hit hit = At(p);
            if (!hit.Any || hit.Scene != pressed.Scene || hit.OnLine != pressed.OnLine || !hit.OnLine && hit.Stop != pressed.Stop) return;
            if (hit.Scene != null) openScene(hit.Scene);
            else go(hit.Stop.View, 2.2f);
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>How far each tier's colour blends into the one before it, along the line.</summary>
        const float Blend = 0.0008f;

        Color Tier(float at)
        {
            Color c = Color.Lerp(GraphStyle.Matter, GraphStyle.Life, Mathf.InverseLerp(lifeAt - Blend, lifeAt + Blend, at));
            return Color.Lerp(c, GraphStyle.Humans, Mathf.InverseLerp(humansAt - Blend, humansAt + Blend, at));
        }

        /// <summary>
        /// Where the look of a stretch of the line changes, from left to right: its ends, the tiers' borders, and the window's
        /// edges, each easing over a reach. A column of vertices at each is enough: between them the line is even.
        /// </summary>
        void Bends(float xa, float xb, float left, float right, float reach)
        {
            bends.Clear();
            Bend(xa, xa, xb);
            Bend(xb, xa, xb);
            Bend(X(lifeAt - Blend), xa, xb);
            Bend(X(lifeAt + Blend), xa, xb);
            Bend(X(humansAt - Blend), xa, xb);
            Bend(X(humansAt + Blend), xa, xb);
            Bend((left + right) * 0.5f, xa, xb);
            for (int i = 0; i <= 5; i++)
            {
                Bend(left + reach * i / 5, xa, xb);
                Bend(right - reach * i / 5, xa, xb);
            }
        }

        void Bend(float x, float xa, float xb)
        {
            if (x < xa || x > xb) return;
            int i = bends.Count;
            while (i > 0 && bends[i - 1] > x) i--;
            if (i == 0 || x - bends[i - 1] > 0.01f) bends.Insert(i, x);
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        static Color Alpha(Color c, float a)
        {
            c.a = Mathf.Clamp01(a);
            return c;
        }

        void DrawLine(VertexHelper vh)
        {
            // the window, never narrower than a finger can find; with all of time in it, it has no edge and the line is calmer
            float a = X(from), b = X(to), widen = Mathf.Max(0, 16 - (b - a)) * 0.5f, part = Smooth((0.985f - (to - from)) / 0.08f);
            a = Mathf.Lerp(a - widen, SignX - SignRing + 7, ruled);
            b = Mathf.Lerp(b + widen, SignX + SignRing - 7, ruled);
            part = Mathf.Max(part, ruled);
            Halo(vh, a, b, Mathf.Lerp(0.5f, 1, part));
            for (int c = 0; c < NowChapter; c++)
            {
                float xa = X(bounds[c]) + (c > 0 ? ChapterGap : 0), xb = X(bounds[c + 1]) - (c < NowChapter - 1 ? ChapterGap : 0);
                Stretch(vh, xa, xb, a, b, Mathf.Lerp(1.4f, 1.8f, part));
            }

            Stub(vh);
            foreach (Stop s in stops)
            {
                if (s.Main || s.Chapter < 0) continue;
                float x = X(s.At), lit = s.Word.Lit;
                if (s.Word.Shown > 0.02f) Leader(vh, x, s.Word);
                Color dot = Color.Lerp(Color.Lerp(Tier(s.At), Color.white, 0.6f), Color.white, lit);
                UiStroke.Disc(vh, new Vector2(x, lineY), 4.2f + 2f * lit, new Color(0.01f, 0.012f, 0.02f, 0.9f), 12);
                UiStroke.Disc(vh, new Vector2(x, lineY), 2.1f + 2f * lit, dot, 12);
            }

            if (part > 0.01f) Capsule(vh, a - 7, b + 7, Mathf.Lerp(8.5f, SignRing, ruled), new Color(1, 1, 1, 0.42f * part));
            if (dragging) Capsule(vh, grab - 15, grab + 15, 8.5f, new Color(1, 1, 1, 0.85f));
            else if (hovering && over.Moment)
            {
                points.Clear();
                alphas.Clear();
                Add(new Vector2(pointer.x, lineY - 8), 1);
                Add(new Vector2(pointer.x, lineY + 8), 1);
                UiStroke.Polyline(vh, points, alphas, 0, 2, 0.7f, new Color(1, 1, 1, 0.9f));
            }
        }

        void Add(Vector2 p, float alpha)
        {
            points.Add(p);
            alphas.Add(alpha);
        }

        /// <summary>
        /// How a glow falls off, by the share of its reach: the interface is blended in linear light, where an even fall
        /// would read as a flat band with an edge.
        /// </summary>
        static readonly (float at, float alpha)[] Fall = { (0, 1), (0.14f, 0.62f), (0.32f, 0.29f), (0.56f, 0.075f), (1, 0) };

        /// <summary>The window's glow behind the line, one strip across the chapters.</summary>
        void Halo(VertexHelper vh, float a, float b, float strength)
        {
            const float reach = 12;
            float xa = Mathf.Max(x0 - 4, a - 8), xb = Mathf.Min(x1 + 4, b + 8);
            if (xb <= xa) return;
            int start = vh.currentVertCount, last = Fall.Length - 1;
            Bends(xa, xb, xa, xb, 16);
            foreach (float x in bends)
            {
                float lit = Smooth(Mathf.Min(x - xa, xb - x) / 16);
                Color tier = Tier((x - x0) / (x1 - x0));
                for (int lane = -last; lane <= last; lane++)
                {
                    (float at, float alpha) = Fall[Mathf.Abs(lane)];
                    Vert(vh, x, lineY + (lane < 0 ? -at : at) * reach, Alpha(tier, 0.42f * strength * lit * alpha));
                }
            }

            Join(vh, start, bends.Count - 1, 2 * last);
        }

        const float StubLong = 36;

        /// <summary>Where the sign of "The rules" stands before the line, and the ring that marks it while they are open.</summary>
        float SignX => x0 - StubLong + 13;

        const float SignRing = 16.5f;

        /// <summary>Before the beginning a small white E8, as it stands under the Big Bang, and a thread from it to the line: the first stop, "The
        /// rules".</summary>
        void Stub(VertexHelper vh)
        {
            Stop rules = stops.Find(s => s.View.Id == Laws.RootsFrame.View);
            if (rules == null) return;
            const int Points = 15;
            float lit = rules.Word.Lit, r = 13 + lit;
            Vector2 middle = new Vector2(SignX, lineY);
            Color thin = new Color(1, 1, 1, Mathf.Lerp(0.036f, 0.075f, lit)), dot = new Color(1, 1, 1, Mathf.Lerp(0.85f, 1, lit));
            Thread(vh, middle + new Vector2(r, 0), new Vector2(x0 - 7, lineY), 0.6f, dot);
            for (int i = 0; i < Points; i++)
            {
                for (int far = 5; far <= 7; far += 2) Thread(vh, On(i), On(i + far), 0.25f, thin);
                UiStroke.Disc(vh, On(i), 0.7f, dot, 6);
                UiStroke.Disc(vh, On(i + 0.5f, 0.68f), 0.45f, new Color(1, 1, 1, dot.a * 0.6f), 6);
            }

            Vector2 On(float i, float far = 1) => middle + new Vector2(Mathf.Sin(i * 2 * Mathf.PI / Points), Mathf.Cos(i * 2 * Mathf.PI / Points)) * (r * far);
        }

        void Thread(VertexHelper vh, Vector2 a, Vector2 b, float half, Color c)
        {
            points.Clear();
            alphas.Clear();
            Add(a, 1);
            Add(b, 1);
            UiStroke.Polyline(vh, points, alphas, 0, 2, half, c);
        }

        /// <summary>A stretch of the line in its tier's colour: thin and dim, thicker and bright inside the window.</summary>
        void Stretch(VertexHelper vh, float xa, float xb, float a, float b, float thick)
        {
            int start = vh.currentVertCount;
            Bends(xa, xb, a - 7, b + 7, 14);
            foreach (float x in bends)
            {
                float lit = Smooth(Mathf.Min(x - a, b - x) / 14f + 0.5f);
                Color tier = Tier((x - x0) / (x1 - x0)), core = Alpha(Color.Lerp(tier, Color.white, 0.22f * lit), Mathf.Lerp(0.5f, 1, lit));
                float half = Mathf.Lerp(0.9f, thick, lit);
                Vert(vh, x, lineY - half - UiStroke.Feather, Alpha(core, 0));
                Vert(vh, x, lineY - half, core);
                Vert(vh, x, lineY + half, core);
                Vert(vh, x, lineY + half + UiStroke.Feather, Alpha(core, 0));
            }

            Join(vh, start, bends.Count - 1, 3);
        }

        /// <summary>
        /// From a mark up to its word, at the end nearest the mark. On a portrait screen, where the names stand far from their
        /// marks, only from straight below: long flat lines read as a net, and the view's word and mark are both bright.
        /// </summary>
        void Leader(VertexHelper vh, float x, Word word)
        {
            float half = Mathf.Max(0, word.Width * 0.5f - 6), top = Mathf.Clamp(x, word.X - half, word.X + half);
            float show = portrait ? Smooth((18 - Mathf.Abs(top - x)) / 10) : 1;
            if (show <= 0) return;
            points.Clear();
            alphas.Clear();
            Add(new Vector2(x, lineY + 7), 0.35f);
            Add(new Vector2(top, word.Y - 9), 1);
            UiStroke.Polyline(vh, points, alphas, 0, 2, 0.35f, new Color(1, 1, 1, Mathf.Lerp(0.3f, 0.75f, word.Lit) * show * word.Shown));
        }

        /// <summary>A thin outline round a stretch of the line.</summary>
        void Capsule(VertexHelper vh, float xa, float xb, float r, Color color)
        {
            const int turn = 9;
            points.Clear();
            alphas.Clear();
            float ca = Mathf.Min(xa + r, (xa + xb) * 0.5f), cb = Mathf.Max(xb - r, (xa + xb) * 0.5f);
            Add(new Vector2((ca + cb) * 0.5f, lineY + r), 1);
            for (int side = 0; side < 2; side++)
            {
                for (int i = 0; i <= turn; i++)
                {
                    float angle = Mathf.PI * (0.5f + side + i / (float)turn);
                    Add(new Vector2((side == 0 ? ca : cb) + r * Mathf.Cos(angle), lineY + r * Mathf.Sin(angle)), 1);
                }
            }

            Add(points[0], 1);
            UiStroke.Polyline(vh, points, alphas, 0, points.Count, 0.5f, color);
        }

        /// <summary>What never stands still: the light on its way from the Big Bang, and now, which answers when it arrives.</summary>
        void DrawLight(VertexHelper vh)
        {
            // while the graph grows the light is its growing tip; from there it goes on by itself
            if (GraphReveal.On)
            {
                float grown = Grown, tip = grown < 1 ? X(grown) : Mathf.Lerp(x1, nowX, (grown - 1) * 8);
                lightFrom = FlowClock.Seconds - LightRun * Mathf.InverseLerp(x0, nowX, tip);
            }

            float t = (float)((FlowClock.Seconds - lightFrom) % (LightRun + LightRest)), run = t / LightRun;
            float answer = run > 1 ? Mathf.Exp(-1.6f * (t - LightRun)) : 0;
            if (run < 1)
            {
                float x = Mathf.Lerp(x0, nowX, run), tail = Mathf.Max(x0, x - 90), near = Smooth(run * 12) * Smooth((1 - run) * 30);
                int start = vh.currentVertCount;
                for (int i = 0; i <= 6; i++)
                {
                    float s = i / 6f, xs = Mathf.Lerp(tail, x, s), alpha = 0.5f * s * s * near;
                    Vert(vh, xs, lineY - 2.4f, Alpha(Color.white, 0));
                    Vert(vh, xs, lineY, Alpha(Color.white, alpha));
                    Vert(vh, xs, lineY + 2.4f, Alpha(Color.white, 0));
                }

                Join(vh, start, 6, 2);
                Glow(vh, new Vector2(x, lineY), 12, Color.white, 0.8f * near);
            }

            // the last steps from the line's end to now
            for (int i = 1; i <= 3; i++)
            {
                float x = Mathf.Lerp(x1, nowX, i * 0.22f), pass = Mathf.Exp(-0.02f * Mathf.Abs(Mathf.Lerp(x0, nowX, Mathf.Min(run, 1)) - x));
                UiStroke.Disc(vh, new Vector2(x, lineY), 1.1f, Alpha(NowColor, 0.45f + 0.5f * pass), 10);
            }

            float breath = 0.5f + 0.5f * Mathf.Sin((float)(FlowClock.Seconds % 5 / 5) * 2 * Mathf.PI);
            Word word = chapterWords[NowChapter];
            Vector2 now = new Vector2(nowX, lineY);
            Glow(vh, now, 27 + 8 * answer, NowColor, 0.55f + 0.2f * breath + 0.4f * answer + 0.2f * word.Lit);
            UiStroke.Disc(vh, now, 3.6f + 1.2f * answer + 0.8f * word.Lit, Color.white, 18);
        }

        /// <summary>A soft round light.</summary>
        static void Glow(VertexHelper vh, Vector2 centre, float radius, Color color, float alpha)
        {
            const int turn = 24;
            int start = vh.currentVertCount, rings = Fall.Length - 1;
            for (int i = 0; i <= turn; i++)
            {
                float angle = i * 2 * Mathf.PI / turn, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                foreach ((float at, float share) in Fall)
                    Vert(vh, centre.x + at * radius * cos, centre.y + at * radius * sin, Alpha(color, share * Mathf.Clamp01(alpha)));
            }

            Join(vh, start, turn, rings);
        }

        static void Vert(VertexHelper vh, float x, float y, Color color) => vh.AddVert(new Vector3(x, y), color, Vector4.zero);

        /// <summary>Joins n + 1 columns of lanes + 1 vertices, added since start.</summary>
        static void Join(VertexHelper vh, int start, int n, int lanes)
        {
            for (int i = 0; i < n; i++)
            {
                int p = start + i * (lanes + 1), q = p + lanes + 1;
                for (int lane = 0; lane < lanes; lane++)
                {
                    vh.AddTriangle(p + lane, p + lane + 1, q + lane + 1);
                    vh.AddTriangle(p + lane, q + lane + 1, q + lane);
                }
            }
        }
    }

    /// <summary>A mesh of the time track, drawn from its bottom-left corner in canvas units.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class TrackMesh : MaskableGraphic
    {
        Action<VertexHelper> draw;

        public static TrackMesh Add(RectTransform parent, string name, Action<VertexHelper> draw)
        {
            RectTransform rt = UiFactory.Rect(parent, name).Fill();
            rt.pivot = Vector2.zero;
            TrackMesh mesh = rt.gameObject.AddComponent<TrackMesh>();
            mesh.raycastTarget = false;
            mesh.draw = draw;
            return mesh;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            draw?.Invoke(vh);
        }
    }

    /// <summary>
    /// Where the time track takes the pointer: only on its words and close to its line, so the rest of the strip still belongs
    /// to the graph.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class TrackTouch : MaskableGraphic, ICanvasRaycastFilter, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        HudTimeTrack track;

        public static void Add(RectTransform parent, HudTimeTrack track)
        {
            RectTransform rt = UiFactory.Rect(parent, "Touch").Fill();
            rt.pivot = Vector2.zero;
            rt.gameObject.AddComponent<TrackTouch>().track = track;
        }

        bool Local(Vector2 screen, Camera cam, out Vector2 p) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, cam, out p);

        public bool IsRaycastLocationValid(Vector2 screen, Camera cam) => track != null && Local(screen, cam, out Vector2 p) && track.Holds(p);

        public void OnPointerEnter(PointerEventData e) => OnPointerMove(e);

        public void OnPointerMove(PointerEventData e)
        {
            if (Local(e.position, e.enterEventCamera, out Vector2 p)) track.Move(p);
        }

        public void OnPointerExit(PointerEventData e) => track.Leave();

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && Local(e.position, e.pressEventCamera, out Vector2 p)) track.Press(p);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && Local(e.position, e.pressEventCamera, out Vector2 p)) track.Drag(p);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && Local(e.position, e.pressEventCamera, out Vector2 p)) track.Release(p);
        }

        /// <summary>An unseen quad: a graphic without a mesh is skipped by the raycaster.</summary>
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Color32 none = new Color32(0, 0, 0, 0);
            vh.AddVert(new Vector3(r.xMin, r.yMin), none, Vector4.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), none, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax), none, Vector4.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMin), none, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }

    /// <summary>Darkness without an edge, for words that stand on the picture itself: a plate behind a few lines, a shade along the bottom.</summary>
    static class HudSoft
    {
        static readonly Color Dark = new Color(0.012f, 0.014f, 0.022f);

        const int Size = 96, Radius = 40;

        /// <summary>
        /// How far a plate reaches past a block, and past a single word: most of its softness lies outside the letters. Little
        /// over and under a block: the years of the graph's axis stand close over the key.
        /// </summary>
        public const float SpillX = 18f, SpillY = 8f;
        const float WordSpillX = 26f, WordSpillY = 17f;

        /// <summary>How much of the picture a plate hides: blended in linear light, less lets the graph's lines through the letters.</summary>
        const float Cover = 0.96f;

        static Sprite plateSprite, shadeSprite;

        /// <summary>A block for words with a soft plate under it.</summary>
        public static RectTransform Plate(Transform parent, string name)
        {
            RectTransform rt = UiFactory.Rect(parent, name);
            Under(rt, "Plate").rectTransform.Fill(-SpillX, -SpillY, -SpillX, -SpillY);
            return rt;
        }

        /// <summary>How long the corner's shade takes to fade out, and how far that reaches past its block to the right and below.</summary>
        const float CornerSoft = 72f, CornerRight = 46f, CornerBelow = 36f;

        /// <summary>
        /// A block for words in the upper left corner, on a shade that runs out of the picture there and fades slowly to the
        /// right and below: on the broad red fields a plate's short edge stood out as a box.
        /// </summary>
        public static RectTransform Corner(Transform parent, string name)
        {
            RectTransform rt = UiFactory.Rect(parent, name);
            Image plate = Under(rt, "Plate");
            plate.pixelsPerUnitMultiplier = Radius / CornerSoft;
            const float outside = CornerSoft + HudKit.Margin;
            plate.rectTransform.Fill(-outside, -CornerBelow, -CornerRight, -outside);
            return rt;
        }

        /// <summary>
        /// The part of a block its words fill, given how far inside its edge they stand: the graph's labels keep clear of that,
        /// not of the rim no one sees.
        /// </summary>
        public static RectTransform Words(RectTransform block, float padX, float padY) =>
            UiFactory.Rect(block, "Words").Fill(padX - 4, padY - 4, padX - 4, padY - 4);

        /// <summary>A soft plate, for the caller to lay under a word and fade with it.</summary>
        public static Image Under(Transform parent, string name)
        {
            Image image = UiFactory.Panel(parent, name, null, false);
            image.sprite = plateSprite != null ? plateSprite : plateSprite = Plate();
            Fade(image, 1);
            return image;
        }

        /// <summary>Lays a plate under a word of this width, centred here (from its parent's lower left).</summary>
        public static void Lay(Image plate, Vector2 at, float width) => plate.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), at,
            new Vector2(width + 2 * WordSpillX, 14 + 2 * WordSpillY));

        public static void Fade(Image plate, float shown) => plate.color = new Color(Dark.r, Dark.g, Dark.b, Cover * shown);

        /// <summary>A shade that rises from the bottom of its parent; the caller sets how high.</summary>
        public static RectTransform Shade(Transform parent, string name)
        {
            Image image = UiFactory.Panel(parent, name, new Color(Dark.r, Dark.g, Dark.b, 0.9f), false);
            image.sprite = shadeSprite != null ? shadeSprite : shadeSprite = Shade();
            image.type = Image.Type.Simple;
            return image.rectTransform.Fill();
        }

        /// <summary>
        /// The plates' sprite: full inside, and round its rim fading evenly to the eye. In linear light half a cover still lets
        /// three quarters of the brightness through, so a fade even in alpha drops off right beside the words.
        /// </summary>
        static Sprite Plate()
        {
            Texture2D tex = New("WhySoftPlate", Size, Size);
            Color32[] px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(Radius - x - 0.5f, x + 0.5f - (Size - Radius)));
                    float dy = Mathf.Max(0, Mathf.Max(Radius - y - 0.5f, y + 0.5f - (Size - Radius)));
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / Radius);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Mathf.Pow(d * d * (3 - 2 * d), 2.2f))));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(Radius, Radius, Radius, Radius));
        }

        static Sprite Shade()
        {
            const int height = 64;
            Texture2D tex = New("WhySoftShade", 1, height);
            Color32[] px = new Color32[height];
            for (int y = 0; y < height; y++)
            {
                float t = 1 - (y + 0.5f) / height;
                px[y] = new Color32(255, 255, 255, (byte)(255 * t * t * (3 - 2 * t)));
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 1, height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }

        static Texture2D New(string name, int width, int height) =>
            new Texture2D(width, height, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
    }
}
