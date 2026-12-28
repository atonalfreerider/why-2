using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What one can do in "What next". On the curtain itself: its year, and a grip to drag it by. At the foot: the rivers there
    /// are, and the one white button, always the next step: back to a year that can be tested, "What happened?", once more; and marks
    /// on the year line where a forecast was made. At the top left, under the sentence: how honest this forecast is, a few tests of
    /// the past, and the stops it was tried on.
    /// </summary>
    public sealed class NextBar : GraphModule
    {
        /// <summary>Under the frontier's own interface: its cards and its search lie over this.</summary>
        const int SortingOrder = 41;

        const float WordSize = 18f, Gap = 30f, RowHeight = 27f, Column = 440f;

        /// <summary>Over the lanes of the next year each of the two lines under the heading has room for itself.</summary>
        const float YearColumn = 700f;

        /// <summary>How wide the grip is that a pointer, or a finger, takes the curtain by.</summary>
        const float Grip = 72f, GripFinger = 88f;

        /// <summary>Tests shown at first, and when all are asked for.</summary>
        const int Few = 3, Many = 10;

        public override int Order => 76;

        /// <summary>What the white button does.</summary>
        enum Step
        {
            Test,
            Ask,
            Running,
            Again
        }

        static readonly string[] Steps = { "Test it on the past", "What happened?", "What happened?", "Play it again" };

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect, head, grab, row, underline, pill, column, tray;
        UiFade fade, headFade, noteFade, trayFade;
        TextMeshProUGUI year, known, possible, pillText;
        Image left, right, lineImage, pillFill, shade, behind;
        TextLine small;
        /// <summary>The white line of the tab "Next year": what nobody could have known. A press says where it comes from.</summary>
        TextMeshProUGUI unforeseen;
        FrontierWord hide, tests, stops, more;

        /// <summary>The words of the pictures that are no rivers (<see cref="NextPictures"/>), those before the rivers and those after them.</summary>
        readonly List<(NextPicture which, FrontierWord word)> before = new List<(NextPicture, FrontierWord)>(), after = new List<(NextPicture, FrontierWord)>();
        FrontierWord[] rivers = Array.Empty<FrontierWord>();
        readonly FrontierWord[] rows = new FrontierWord[Many];
        readonly TextMeshProUGUI[] rowYears = new TextMeshProUGUI[Many];
        readonly List<(int year, string title, object what)> list = new List<(int, string, object)>();
        Transform figure;
        RectTransform line;
        readonly List<Image> marks = new List<Image>();
        float looked = -9, markedWide;
        int markedVersion = -1, chosenVersion = -1, chosenAt = -1;
        bool marked;
        string note = "", honest = "", told = "";
        Vector2 laidOut;
        int layoutVersion = -1, version = -1, shownYear = -1, page;
        float columnTop = -1, trayEnd, lineX, lineW, lit, nudge, waited;
        bool pillHovered, showStops, showAll, dragged, grabbing, open, atFoot, carded;
        float grabbed;
        bool widely;
        Step step = (Step)(-1);
        NextBook.Group listed;
        NextBook.Example shownExample;

        /// <summary>A block of text that is changed out of sight.</summary>
        sealed class TextLine
        {
            public readonly TextMeshProUGUI Text;
            string shown = "";
            float alpha;

            public TextLine(TextMeshProUGUI text) => Text = text;

            /// <summary>The words at once: where the years play, one a second, a fade would never end.</summary>
            public bool Set(string wanted)
            {
                if (alpha < 1) Text.alpha = alpha = 1;
                if (wanted == shown) return false;
                Text.text = shown = wanted;
                return true;
            }

            /// <summary>True on the frame its words changed.</summary>
            public bool Tick(string wanted, float dt)
            {
                bool same = wanted == shown;
                alpha = Mathf.MoveTowards(alpha, same ? 1 : 0, dt * (same ? 3 : 8));
                if (Text.alpha != alpha) Text.alpha = alpha;
                if (same || alpha > 0) return false;
                Text.text = shown = wanted;
                return true;
            }
        }

        /// <summary>
        /// By how much the row of words stands higher than one line does: upright, more words than the screen holds inside its
        /// margins go on two lines, and what lies over the row moves up by this.
        /// </summary>
        internal static float RowExtra { get; private set; }

        /// <summary>From one line of the row to the next.</summary>
        const float RowStep = 28f;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("What next", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            RectTransform content = UiFactory.Rect(canvasRect, "Content").Fill();

            shade = FrontierUi.FootShade(content);

            // the curtain's grip and its year move with it: on a sheet of their own
            RectTransform moving = FrontierUi.Sheet(content, "Curtain");
            moving.gameObject.AddComponent<GraphicRaycaster>();
            grab = UiFactory.Rect(moving, "Grip");
            Image hit = grab.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            FrontierUi.Clickable(grab.gameObject, on => NextLayer.Pointed = on);
            FrontierDrag drag = grab.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            drag.Ended = () => grabbing = NextState.Held = false;
            head = UiFactory.Rect(moving, "Year");
            FrontierUi.Patch(head).rectTransform.Fill(-60, -14, -60, -14);
            year = FrontierUi.Bare(HudKit.Line(head, "Figure", "", 32, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center));
            known = FrontierUi.Bare(HudKit.Line(head, "Known", "known", FrontierUi.Small + 1, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Right));
            possible = FrontierUi.Bare(HudKit.Line(head, "Possible", "possible", FrontierUi.Small + 1, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            left = FrontierUi.Picture(head, "Back", FrontierMark.Play, FrontierUi.Bright, 11);
            right = FrontierUi.Picture(head, "On", FrontierMark.Play, FrontierUi.Bright, 11);
            left.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            headFade = new UiFade(moving.gameObject, 0, 4, true);

            row = UiFactory.Rect(content, "Rivers");
            lineImage = UiFactory.Rect(row, "Chosen").gameObject.AddComponent<Image>();
            lineImage.raycastTarget = false;
            lineImage.color = FrontierUi.Bright;
            underline = lineImage.rectTransform;

            Button button = HudKit.Button(content, "Next step", Steps[1], 17, Press);
            pill = (RectTransform)button.transform;
            pillFill = (Image)button.targetGraphic;
            pillFill.pixelsPerUnitMultiplier = 0.75f;
            button.transition = Selectable.Transition.None;
            pillText = button.GetComponentInChildren<TextMeshProUGUI>();
            pillText.fontStyle = FontStyles.Bold;
            pillText.characterSpacing = -4;
            FrontierUi.Clickable(button.gameObject, on => pillHovered = on);
            hide = new FrontierWord(content, "Hide", "Only the forecast", FrontierUi.Small + 1, FrontierUi.Quiet, () =>
            {
                if (NextState.Stop != null) NextState.Tell(null);
                else NextState.Hide();
            });

            column = UiFactory.Rect(content, "Under the sentence");
            tray = UiFactory.Rect(content, "Tests");
            tray.SetSiblingIndex(shade.transform.GetSiblingIndex() + 1); // its dark ground lies under the rivers and the button
            behind = FrontierUi.Patch(tray);
            small = new TextLine(FrontierUi.Bare(HudKit.Line(column, "Honest", "", 15, FrontierUi.Quiet)));
            small.Text.textWrappingMode = TextWrappingModes.Normal;
            small.Text.alignment = TextAlignmentOptions.TopLeft;
            small.Text.lineSpacing = 4;
            unforeseen = FrontierUi.Bare(HudKit.Line(content, "Not foreseen", "", 15, FrontierUi.Bright));
            unforeseen.textWrappingMode = TextWrappingModes.Normal;
            unforeseen.raycastTarget = true;
            Button source = unforeseen.gameObject.AddComponent<Button>();
            source.transition = Selectable.Transition.None;
            source.navigation = new Navigation { mode = Navigation.Mode.None };
            source.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                NextYear.OpenSource();
            });
            FrontierUi.Clickable(unforeseen.gameObject, on => unforeseen.fontStyle = on ? FontStyles.Underline : FontStyles.Normal);
            unforeseen.gameObject.SetActive(false);
            tests = new FrontierWord(tray, "Tests", "Tests of the past", FrontierUi.Small, FrontierUi.Quiet, () => List(false));
            stops = new FrontierWord(tray, "Stops", "What if it stopped?", FrontierUi.Small, FrontierUi.Quiet, () => List(true));
            for (int i = 0; i < Many; i++)
            {
                int k = i;
                rows[i] = new FrontierWord(tray, "Test " + i, "", 16, FrontierUi.Plain, () => Take(k));
                rowYears[i] = FrontierUi.Bare(HudKit.Line(tray, "Year " + i, "", 16, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            }

            more = new FrontierWord(tray, "More", "More", FrontierUi.Small, FrontierUi.Quiet, More);
            noteFade = new UiFade(column.gameObject, 0, 4, false);
            trayFade = new UiFade(tray.gameObject, 0, 4, true);
            LabelSystem.KeepClear(row);
            LabelSystem.KeepClear(pill);
            LabelSystem.KeepClear(column);
            LabelSystem.KeepClear(unforeseen.rectTransform);
            LabelSystem.KeepClear(tray);
            LabelSystem.KeepClear(head);
            fade = new UiFade(content.gameObject, 0, 2.6f, true);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            foreach (FrontierWord w in rivers) Destroy(w.Rect.gameObject);
            foreach ((NextPicture _, FrontierWord w) in before) Destroy(w.Rect.gameObject);
            foreach ((NextPicture _, FrontierWord w) in after) Destroy(w.Rect.gameObject);
            before.Clear();
            after.Clear();
            rivers = Array.Empty<FrontierWord>();
            version = shownYear = layoutVersion = -1;
            listed = null;
            showStops = showAll = dragged = grabbing = open = NextWords.Covered = false;
            shownExample = null;
            if (NextState.Group == null) return;
            fade.Snap(1);
            // the next six months and the next year stand before the rivers
            Add(NextPictures.Before, before);
            List<NextBook.Group> groups = NextState.Book.Row;
            rivers = new FrontierWord[groups.Count];
            for (int i = 0; i < rivers.Length; i++)
            {
                int k = i;
                rivers[i] = new FrontierWord(row, groups[i].Word, groups[i].Word, WordSize, FrontierUi.Quiet, () => Choose(k));
            }

            Add(NextPictures.After, after);

            fade.Snap(0);
            looked = -9;
            markedVersion = chosenVersion = -1;
        }

        void Add(NextPicture[] which, List<(NextPicture, FrontierWord)> to)
        {
            foreach (NextPicture p in which)
            {
                if (!NextPictures.Ready(p)) continue;
                string word = NextPictures.Of(p).Word;
                to.Add((p, new FrontierWord(row, word, word, WordSize, FrontierUi.Quiet, () => NextState.OpenPicture(p))));
            }
        }

        /// <summary>The word of the picture that is open; null while a river is.</summary>
        FrontierWord Open()
        {
            if (!NextState.Away) return null;
            foreach ((NextPicture which, FrontierWord word) in before)
            {
                if (which == NextState.Picture) return word;
            }

            foreach ((NextPicture which, FrontierWord word) in after)
            {
                if (which == NextState.Picture) return word;
            }

            return null;
        }

        /// <summary>The forecasts have the screen: not beside the clock, not under a walk.</summary>
        static bool Here => NextState.Group != null && FrontierHud.Shown && FrontierRoot.Here && FrontierMode.Now == Mode.Next && !FrontierWalk.Running;

        // ------------------------------------------------------------------ hands

        /// <summary>The curtain follows the hand over the plane it stands in, and keeps the place it was taken by.</summary>
        void Drag(Vector2 screen, Camera _)
        {
            Camera cam = root.Rig.Cam;
            Vector2 bed = NextStage.Bed(NextLayer.Gpu.Curtain);
            Plane plane = new Plane(NextStage.Transform.forward, NextStage.ToWorld(new Vector3(0, 0, bed.y)));
            Ray ray = cam.ScreenPointToRay(screen);
            if (!plane.Raycast(ray, out float far)) return;
            float x = NextStage.Transform.InverseTransformPoint(ray.GetPoint(far)).x;
            if (!grabbing)
            {
                grabbing = true;
                grabbed = NextLayer.Gpu.Curtain - x;
                if (NextState.Stop != null) NextState.Tell(null);
            }

            dragged = true;
            NextState.Held = true;
            FrontierState.Year = NextStage.YearAt(NextState.Group, x + grabbed);
        }

        /// <summary>A river of the row; the one that is there is counted in its next way, if it has another.</summary>
        static void Choose(int i)
        {
            NextBook.Group g = NextState.Book.Row[i];
            bool same = g.Ways.Contains(NextState.Chosen);
            // only a press on the river that is on the screen turns it; picked again from elsewhere it comes back counted as it was
            if (same && !NextState.Away && NextState.Stop == null) NextState.Turn();
            else NextState.Choose(same ? NextState.Chosen : g);
        }

        /// <summary>The place in the row of the river that is there: its own, or that of the word it would stand under; -1 where it has none.</summary>
        int Chosen()
        {
            if (chosenVersion == NextState.Version) return chosenAt;
            chosenVersion = NextState.Version;
            NextBook.Group g = NextState.Chosen;
            List<NextBook.Group> all = NextState.Book.Row;
            chosenAt = -1;
            for (int i = 0; i < all.Count && chosenAt < 0; i++)
            {
                if (all[i].Ways.Contains(g)) chosenAt = i;
            }

            for (int i = 0; i < all.Count && chosenAt < 0; i++)
            {
                if (all[i].Word == g.Word) chosenAt = i;
            }

            return chosenAt;
        }

        /// <summary>The newest forecast that can be seen through to its end: the best one to be tested by.</summary>
        static int Tested()
        {
            NextBook.Group g = NextState.Group;
            int best = g.Casts[0];
            foreach (int from in g.Casts)
            {
                if (from + g.Told <= g.Last) best = from;
            }

            if (best == g.Casts[0] && g.Casts.Length > 2) best = g.Casts[g.Casts.Length / 2];
            return best;
        }

        static Step Next()
        {
            if (NextState.Stop != null) return Step.Again;
            if (NextState.Open) return Step.Test;
            return !NextState.Happened ? Step.Ask : NextState.Running ? Step.Running : Step.Again;
        }

        void Press()
        {
            switch (Next())
            {
                case Step.Test:
                    NextState.Hide();
                    FrontierState.Year = Tested();
                    dragged = true;
                    break;
                case Step.Again when NextState.Stop != null:
                    NextState.Again();
                    break;
                default:
                    NextState.Play();
                    break;
            }
        }

        void Take(int i)
        {
            i += page * Many;
            if (i >= list.Count) return;
            if (list[i].what is NextBook.Example e) NextState.Show(e);
            else if (list[i].what is NextBook.Stop s) NextState.Tell(s);
            open = showAll = false;
            page = 0;
            listed = null;
        }

        void List(bool ofStops)
        {
            // on a phone the list lies over the picture: it is there only while one chooses
            open = !ScreenLayout.IsPortrait || !open || showStops != ofStops;
            if (showStops != ofStops) page = 0;
            if (showStops != ofStops) showAll = false;
            showStops = ofStops;
            if (!ofStops && NextState.Stop != null) NextState.Tell(null);
            listed = null;
        }

        void More()
        {
            if (!showAll) showAll = true;
            else if ((page + 1) * Many < list.Count) page++;
            else
            {
                page = 0;
                showAll = false;
            }

            listed = null;
        }

        void Update()
        {
            Keyboard kb = Keyboard.current;
            if (!Here || kb == null || HudKit.TypingInField()) return;
            if (!NextState.Away && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Press();
            // the pointer lets go of a pick by itself; with no card open the same key ends what is told
            if (kb.escapeKey.wasPressedThisFrame && !carded)
            {
                if (NextState.Stop != null) NextState.Tell(null);
                else if (NextState.Example != null) NextState.Show(null);
            }

            // in the order of the row: the next six months, the next year, the rivers, what stands after them
            for (int i = 0, all = before.Count + rivers.Length + after.Count; i < all && i < 9; i++)
            {
                if (!kb[Key.Digit1 + i].wasPressedThisFrame) continue;
                if (i < before.Count) NextState.OpenPicture(before[i].which);
                else if (i < before.Count + rivers.Length) Choose(i - before.Count);
                else NextState.OpenPicture(after[i - before.Count - rivers.Length].which);
            }
        }

        // ------------------------------------------------------------------ a frame

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            bool here = Here;
            carded = FrontierState.Picked != null;
            // the words of the other way of seeing go first; these go at once
            waited = here ? waited + dt : 0;
            fade.Speed = here ? 2.6f : 9;
            fade.Show(here && waited > 0.4f);
            fade.Tick(dt);
            Figure(here || FrontierMode.Now == Mode.Why && NextStage.Shown > 0.002f);
            Marks(here && NextState.Stop == null && !NextState.Away);
            if (!here && grabbing) grabbing = NextState.Held = false;
            if (fade.Alpha <= 0 && !fade.Shown)
            {
                if (noteFade.Alpha > 0) noteFade.Snap(0);
                if (trayFade.Alpha > 0) trayFade.Snap(0);
                return;
            }

            Vector2 size = canvasRect.rect.size;
            if (layoutVersion != ScreenLayout.Version) size = UiFactory.CanvasSize;
            if (layoutVersion != ScreenLayout.Version || size != laidOut) Layout(size);
            Curtain(dt);
            Foot(dt);
            Under(dt);
        }

        /// <summary>The year line writes a year that is not today large at the foot: here the curtain carries it.</summary>
        void Figure(bool here)
        {
            if (figure == null)
            {
                if (Time.unscaledTime - looked < 1) return;
                looked = Time.unscaledTime;
                figure = GameObject.Find("Year shown")?.transform;
                line = figure != null ? figure.parent.Find("Year/Track") as RectTransform : null;
            }

            if (figure == null) return;
            float scale = here ? 0 : 1;
            if (figure.localScale.x != scale) figure.localScale = Vector3.one * scale;
        }

        /// <summary>Short strokes under the year line, one for every year a forecast was made in: there the light can stand.</summary>
        void Marks(bool there)
        {
            if (line == null) return;
            float wide = line.rect.width;
            if (there == marked && (!there || markedVersion == NextState.Version && markedWide == wide)) return;
            marked = there;
            markedVersion = NextState.Version;
            markedWide = wide;
            NextBook.Group g = NextState.Group;
            (int first, int last) = FrontierMode.Span;
            int n = there && last > first ? g.Casts.Length : 0;
            while (marks.Count < n)
            {
                Image mark = UiFactory.Rect(line, "Forecast").gameObject.AddComponent<Image>();
                mark.raycastTarget = false;
                marks.Add(mark);
            }

            for (int i = 0; i < marks.Count; i++)
            {
                bool on = i < n;
                if (marks[i].gameObject.activeSelf != on) marks[i].gameObject.SetActive(on);
                if (!on) continue;
                Color c = FrontierUi.Bright;
                c.a = i == NextState.Cast ? 1 : 0.5f;
                marks[i].color = c;
                marks[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round((g.Casts[i] - first) / (float)(last - first) * wide), -7), new Vector2(1.5f, 6));
            }
        }

        void Layout(Vector2 size)
        {
            laidOut = size;
            layoutVersion = ScreenLayout.Version;
            bool portrait = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            float gap = Gap, letters = 0;
            List<FrontierWord> words = new List<FrontierWord>(rivers);
            words.InsertRange(0, before.ConvertAll(b => b.word));
            words.AddRange(after.ConvertAll(a => a.word));
            foreach (FrontierWord w in words)
            {
                w.Text.fontSize = portrait ? words.Count > rivers.Length ? 14 : 16 : WordSize;
                w.Reach = portrait ? 9 : 4;
                letters += w.Fit();
            }

            row.gameObject.SetActive(words.Count > 1);
            float room = size.x - 2 * HudKit.PortraitMargin;
            if (portrait) gap = Mathf.Clamp((room - letters) / Mathf.Max(1, words.Count - 1), 6, Gap);
            float width = words.Count > 1 ? letters + gap * (words.Count - 1) : 0, foot = portrait ? bottom + 56 : 48;
            const float height = 66;
            // more words than a narrow screen holds, even close together: two lines, so that none is cut or drawn smaller
            bool two = portrait && words.Count > 1 && width > room + 0.5f;
            RowExtra = two ? RowStep : 0;
            if (two)
            {
                int first = 0;
                float above = 0;
                while (first < words.Count - 1 && above < 0.5f * letters) above += words[first++].Fit();
                float Wide(float of, int n) => of + Mathf.Clamp((room - of) / Mathf.Max(1, n - 1), 6, Gap) * (n - 1);
                float upper = Wide(above, first), lower = Wide(letters - above, words.Count - first);
                width = Mathf.Max(upper, lower);
                float at = 0.5f * (width - upper), between = (upper - above) / Mathf.Max(1, first - 1);
                for (int i = 0; i < first; i++) at = words[i].Place(at, 46 - RowStep) + between;
                at = 0.5f * (width - lower);
                between = (lower - letters + above) / Mathf.Max(1, words.Count - first - 1);
                for (int i = first; i < words.Count; i++) at = words[i].Place(at, 46) + between;
            }

            row.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot), new Vector2(width, height));
            float x = 0;
            if (!two) foreach (FrontierWord w in words) x = w.Place(x, 46) + gap;
            shade.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(size.x, portrait ? 260 : 170));
            lineW = 0;
            Pill();
            columnTop = -1;
        }

        /// <summary>The button is as wide as its words; right of the rivers, on a phone over them.</summary>
        void Pill()
        {
            bool portrait = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            Vector2 size = new Vector2(HudKit.Measure(pillText, pillText.text).x + (portrait ? 30 : 40), portrait ? 38 : 38);
            float off = hide.Fit();
            if (portrait)
            {
                // right under the card's foot
                float y = bottom + 100 + RowExtra;
                pill.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-HudKit.PortraitMargin, y), size);
                hide.Rect.Place(new Vector2(1, 0), new Vector2(1, 0.5f), new Vector2(-HudKit.PortraitMargin + 6, y + 38 + 16), hide.Rect.sizeDelta);
                return;
            }

            float at = rivers.Length > 1 ? row.sizeDelta.x * 0.5f + 44 : -0.5f * size.x;
            pill.Place(new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(at, 68), size);
            hide.Rect.Place(new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(at + size.x + 16, 68), hide.Rect.sizeDelta);
        }

        /// <summary>The year over the curtain, and the grip along it.</summary>
        void Curtain(float dt)
        {
            if (!Here || NextState.Away) NextStage.Footed = false;
            NextGpu gpu = NextLayer.Gpu;
            Camera cam = root.Rig.Cam;
            NextBook.Stop stop = NextState.Stop;
            bool portrait = ScreenLayout.IsPortrait;
            // on a phone the picture may reach up under the words: there it goes dark
            NextStage.Under = portrait ? 1 - 2 * Mathf.Max(columnTop + column.sizeDelta.y, FrontierWalk.RowAt.y + Path) / laidOut.y : 9;
            if (cam == null) return;
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor), x = gpu.Hangs, z = NextStage.Bed(x).y;
            Vector3 top = cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(x, 0.955f * NextStage.Height, z))) / scale;
            // where its head would lie over the words at the top left the year stands at the curtain's foot
            bool under = !portrait && top.x < Column + 120;
            headFade.Speed = Here ? 4 : 9;
            headFade.Show(Here && !NextState.Away && NextStage.Shown > 0.6f && under == atFoot && (stop != null || NextState.Come > 0.75f && NextState.Gone <= 0));
            headFade.Tick(dt);
            if (headFade.Alpha <= 0)
            {
                atFoot = NextStage.Footed = under;
                return;
            }

            Vector3 low = cam.WorldToScreenPoint(NextStage.ToWorld(new Vector3(x, 0.055f * NextStage.Height, z))) / scale;
            bool finger = portrait || SystemInfo.deviceType == DeviceType.Handheld;
            // it stays under the words at the top, wherever the camera goes
            float wide = finger ? GripFinger : Grip, high = Mathf.Min(top.y, laidOut.y - (portrait ? columnTop + column.sizeDelta.y + 48 : 96));
            Vector2 stand = atFoot ? new Vector2(low.x, Mathf.Max(150, low.y - 44)) : new Vector2(top.x, high);
            head.Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(Mathf.Round(stand.x), Mathf.Round(stand.y)), new Vector2(120, 34));
            // the grip reaches as high as the light shines, down to its foot or the year there; words that stand before it take a click first
            float from = atFoot ? top.y : high + 40, to = atFoot ? stand.y - 8 : low.y;
            Vector2 along = new Vector2(low.x - top.x, low.y - top.y);
            grab.Place(Vector2.zero, new Vector2(0.5f, 1), new Vector2(Mathf.LerpUnclamped(low.x, top.x, (from - low.y) / Mathf.Max(1, -along.y)), from), new Vector2(wide, (from - to) * along.magnitude / Mathf.Max(1, -along.y)));
            grab.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.x, -along.y) * Mathf.Rad2Deg);

            // always the year of the forecast that is shown
            int now = stop != null ? stop.year : NextState.From;
            if (now != shownYear)
            {
                shownYear = now;
                year.text = now.ToString(CultureInfo.InvariantCulture);
            }

            // until it was dragged once the grip shows which way
            nudge += dt;
            float call = dragged ? 0 : Mathf.Max(0, Mathf.Sin(nudge * 2.2f)), here = 1 - NextState.Aside, lit = here * (NextState.Held || NextLayer.Pointed ? 1 : 0.55f + 0.45f * call);
            // at the edge of a phone one of the words has no room
            known.alpha = stand.x > 136 ? here : 0;
            possible.alpha = stand.x < laidOut.x - 150 ? here : 0;
            float first = NextState.Group.Casts[0], last = NextState.LastCast;
            year.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 38));
            Mark(left, -54 - 5 * call, NextState.Turned > first + 0.5f ? lit : 0.15f * here);
            Mark(right, 54, NextState.Turned < last - 0.5f ? 0.6f * lit : 0.15f * here);
            known.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(-72, -1), new Vector2(120, 22));
            possible.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(72, -1), new Vector2(120, 22));
        }

        static void Mark(Image mark, float x, float alpha)
        {
            mark.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), mark.rectTransform.sizeDelta);
            Color c = FrontierUi.Bright;
            c.a = alpha;
            if (mark.color != c) mark.color = c;
        }

        /// <summary>The rivers and the next step.</summary>
        void Foot(float dt)
        {
            int chosen = Chosen();
            FrontierWord other = Open();
            bool away = other != null;
            if (pill.gameObject.activeSelf == away) pill.gameObject.SetActive(!away);
            foreach ((NextPicture _, FrontierWord w) in before)
            {
                w.Rest = w == other ? FrontierUi.Bright : FrontierUi.Quiet;
                w.Tick(dt);
            }

            foreach ((NextPicture _, FrontierWord w) in after)
            {
                w.Rest = w == other ? FrontierUi.Bright : FrontierUi.Quiet;
                w.Tick(dt);
            }

            // a stop is none of the rivers
            bool among = away || NextState.Stop == null && chosen >= 0;
            for (int i = 0; i < rivers.Length; i++)
            {
                rivers[i].Rest = among && !away && i == chosen ? FrontierUi.Bright : FrontierUi.Quiet;
                rivers[i].Tick(dt);
            }

            if (rivers.Length > 1)
            {
                Color c = FrontierUi.Bright;
                c.a = Mathf.MoveTowards(lineImage.color.a, among ? c.a : 0, dt * 4);
                if (lineImage.color != c) lineImage.color = c;
                RectTransform under = away ? other.Rect : rivers[Mathf.Max(0, chosen)].Rect;
                float x = under.anchoredPosition.x + 6, w = under.sizeDelta.x - 12, k = 1 - Mathf.Exp(-14 * dt);
                bool there = lineW <= 0 || Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.2f;
                lineX = there ? x : Mathf.Lerp(lineX, x, k);
                lineW = there ? w : Mathf.Lerp(lineW, w, k);
                // under its word, on whichever line that stands
                HudKit.PlaceTopLeft(underline, lineX, 28 - under.anchoredPosition.y, new Vector2(lineW, 2));
            }

            Step now = Next();
            string back = NextState.Stop != null ? "Back to the forecast" : "Only the forecast";
            if (now != step || back != hide.Text.text)
            {
                step = now;
                hide.Text.text = back;
                pillText.text = Steps[(int)now];
                Pill();
            }

            hide.Show(!away && (NextState.Stop != null || NextState.Happened && !NextState.Running && !NextState.Open));
            hide.Tick(dt);
            lit = Mathf.MoveTowards(lit, step == Step.Running ? 0 : pillHovered ? 1 : 0.86f, dt * 5);
            pillFill.color = Color.Lerp(new Color(1, 1, 1, 0.14f), Color.white, lit);
            pillText.color = Color.Lerp(FrontierUi.Plain, GraphStyle.Background, Mathf.InverseLerp(0.3f, 0.6f, lit));
        }

        /// <summary>What stands under the sentence: how honest it is, then the tests.</summary>
        void Under(float dt)
        {
            // the map has its ruler in this place, on a phone right under the sentence: these wait until that has gone
            bool alone = NextStage.Alone;
            noteFade.Show(alone || !ScreenLayout.IsPortrait);
            noteFade.Tick(dt);
            trayFade.Show(alone && !NextState.Away && !Passage.OverLanes);
            shade.enabled = !NextState.Away; // the next year's lanes reach the foot: a shade there only dims them
            trayFade.Tick(dt);
            string says = NextWords.Note(), off = NextWords.Honest();
            if (says != note || off != honest)
            {
                note = says;
                honest = off;
                told = note.Length > 0 && honest.Length > 0 ? note + "\n" + honest : note + honest;
            }

            bool changed = NextState.Away ? small.Set(told) : small.Tick(told, dt);
            string missed = NextState.Yearly && (alone || !ScreenLayout.IsPortrait) ? NextYear.NotForeseen : "";
            if (unforeseen.text != missed)
            {
                unforeseen.text = missed;
                changed = true;
            }

            if (unforeseen.gameObject.activeSelf != missed.Length > 0) unforeseen.gameObject.SetActive(missed.Length > 0);
            if (unforeseen.alpha != noteFade.Alpha) unforeseen.alpha = noteFade.Alpha;
            if (widely != NextState.Away)
            {
                widely = NextState.Away;
                changed = true;
            }
            if (version != NextState.Version)
            {
                version = NextState.Version;
                if (NextState.Stop != null) showStops = true;
                else if (NextState.Example != shownExample && NextState.Example != null) showStops = false;
                shownExample = NextState.Example;
                listed = null;
            }

            if (listed != NextState.Chosen)
            {
                Fill();
                changed = true;
            }

            if (changed || columnTop != Top) Stack();
            tests.Rest = showStops ? FrontierUi.Quiet : FrontierUi.Plain;
            stops.Rest = showStops ? FrontierUi.Plain : FrontierUi.Quiet;
            tests.Tick(dt);
            stops.Tick(dt);
            more.Tick(dt);
            for (int i = 0; i < Many; i++)
            {
                if (!rows[i].Rect.gameObject.activeSelf) continue;
                object what = list[i + page * Many].what;
                bool on = what == NextState.Example || what == NextState.Stop;
                rows[i].Rest = on ? FrontierUi.Bright : NextState.Example != null || NextState.Stop != null ? FrontierUi.Quiet : FrontierUi.Plain;
                rows[i].Tick(dt);
            }
        }

        /// <summary>The line of the path the interface writes under the sentence while something is picked.</summary>
        static float Path => FrontierState.Picked != null ? 28 : 0;

        /// <summary>Under the sentence and the path; where there is nothing to say on a phone the picture takes that room.</summary>
        float Top => FrontierWalk.RowAt.y + (!ScreenLayout.IsPortrait || small.Text.text.Length > 0 ? Path : 0);

        /// <summary>The tests, or the stops.</summary>
        void Fill()
        {
            listed = NextState.Chosen;
            list.Clear();
            NextBook book = NextState.Book;
            if (showStops && book.Stops.Count == 0) showStops = false;
            if (showStops)
            {
                // the one that is told first, then those that came after it
                int at = Mathf.Max(0, book.Stops.IndexOf(NextState.Stop)), n = book.Stops.Count;
                for (int i = 0; i < n; i++)
                {
                    NextBook.Stop s = book.Stops[(at + i) % n];
                    list.Add((s.year, s.title, s));
                }
            }
            else
            {
                // the plainest first, whatever river they are of
                foreach (NextBook.Example e in book.Examples) list.Add((e.year, e.title, e));

                // the one that is told stays in sight
                int at = list.FindIndex(x => x.what == NextState.Example);
                if (at >= Few)
                {
                    list.Insert(0, list[at]);
                    list.RemoveAt(at + 1);
                }
            }

            if (page * Many >= list.Count) page = 0;
        }

        /// <summary>One under the other, from the sentence down. On a phone the tests have their words at the foot, and the list unfolds upward from there.</summary>
        void Stack()
        {
            bool portrait = ScreenLayout.IsPortrait;
            columnTop = Top;
            float width = portrait ? laidOut.x - 2 * HudKit.PortraitMargin : NextState.Away ? Mathf.Min(YearColumn, laidOut.x - 2 * FrontierWalk.RowAt.x) : Column;
            Vector2 s = small.Text.text.Length > 0 ? FrontierUi.Balanced(small.Text, width) : Vector2.zero;
            if (unforeseen.text.Length > 0)
                HudKit.PlaceTopLeft(unforeseen.rectTransform, FrontierWalk.RowAt.x, columnTop + (s.y > 0 ? s.y + 5 : 0), FrontierUi.Balanced(unforeseen, width));
            HudKit.PlaceTopLeft(small.Text.rectTransform, 0, 0, s);
            HudKit.PlaceTopLeft(column, FrontierWalk.RowAt.x, columnTop, s); // no wider than its words: names keep out of it

            // while one asks about an arm its causes have the sky over the river to themselves
            bool asked = NextState.Picked != null, any = !asked && NextState.Book.Examples.Count > 0, stopped = !asked && NextState.Book.Stops.Count > 0, shut = asked || portrait && !open;
            int most = shut ? 0 : showAll ? Many : Few, n = Mathf.Min(most, list.Count - page * Many);
            bool rest = !shut && list.Count > Few;
            float high = (n + (rest ? 1 : 0)) * RowHeight, tabs = portrait && n > 0 ? high + 6 : 0, y = portrait ? 0 : 30, x = 0, longest = 0;
            tests.Show(any);
            stops.Show(stopped);
            if (any) x = (longest = tests.Place(x, tabs + 10)) + 22;
            if (stopped) longest = stops.Place(x, tabs + 10);
            for (int i = 0; i < Many; i++)
            {
                bool on = i < n;
                rows[i].Show(on);
                if (rowYears[i].gameObject.activeSelf != on) rowYears[i].gameObject.SetActive(on);
                if (!on) continue;
                (int from, string title, object _) = list[i + page * Many];
                rowYears[i].text = from.ToString(CultureInfo.InvariantCulture);
                HudKit.PlaceTopLeft(rowYears[i].rectTransform, 0, y + i * RowHeight, new Vector2(44, 22));
                rows[i].Text.text = title;
                longest = Mathf.Max(longest, rows[i].Place(50, y + i * RowHeight + 11));
            }

            more.Show(rest);
            if (rest)
            {
                more.Text.text = !showAll || (page + 1) * Many < list.Count ? "More" : "Fewer";
                more.Place(50, y + n * RowHeight + 11);
            }

            // its ground is as wide as its words: what stands beside it stays bright
            Vector2 size = new Vector2(Mathf.Min(width, longest + 6), any || stopped ? 30 + (portrait ? tabs : high) : 0);
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            if (portrait) tray.Place(Vector2.zero, Vector2.zero, new Vector2(HudKit.PortraitMargin, bottom + 99 + RowExtra), size);
            else HudKit.PlaceTopLeft(tray, FrontierWalk.RowAt.x, columnTop + (s.y > 0 ? s.y + 22 : 0), size);
            trayEnd = columnTop + (s.y > 0 ? s.y + 22 : 0) + size.y;
            // where it lies over the picture it has a dark ground
            bool over = n > 0 && (portrait || showAll || NextState.Stop != null && laidOut.x < 1.6f * laidOut.y);
            NextWords.Covered = portrait && n > 0;
            if (behind.gameObject.activeSelf != over) behind.gameObject.SetActive(over);
            float soft = portrait ? 40 : 70; // how far its edge fades
            behind.pixelsPerUnitMultiplier = 30 / soft; // the border of the shared patch has 30 pixels
            behind.rectTransform.Fill(-1.3f * soft, -soft, -0.9f * soft, -soft);
        }
    }
}
