using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// What stands round the pictures of "Your life": the way back to the clock, the picture's heading and sentence, the line of time where it
    /// has one, and the four words at the foot, one for each picture and one for the earlier drawing, which keeps its own old interface and only
    /// these four words. Words of a picture list: <c>date=0..10</c> (held at once), <c>card=1</c>.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class LifeFrame : GraphModule
    {
        /// <summary>On an upright screen: where the sheet of a card stands above the foot.</summary>
        public const float SheetFoot = 128;

        /// <summary>Where the frame's own words and lines lie, canvas units from the lower left: a picture's words keep off them.</summary>
        public static readonly List<Rect> Taken = new List<Rect>();

        /// <summary>Raised by one each time <see cref="Taken"/> is laid anew.</summary>
        public static int Laid { get; private set; }

        /// <summary>A card at the left begins this far under the top of the canvas: just under the heading and its sentences.</summary>
        public static float CardTop { get; private set; } = 160;

        /// <summary>Upright, the list of the ways begins this far above the foot of a canvas this high.</summary>
        public static float ListTop(Vector2 canvas) => canvas.y * 0.34f;

        static readonly string[] Names = { "Ways ahead", "Narrow places", "How you came here", "Earlier drawing" };

        const float Foot = 36;

        public override int Order => 80;

        GraphRoot root;
        Canvas canvas;
        readonly FrontierWord[] words = new FrontierWord[4];
        RectTransform underline, line, lived, knob, grab;
        Image[] ticks;
        TextMeshProUGUI[] dateWords;
        FrontierWord back;
        TextMeshProUGUI heading, sentence, small, sample, nothing, how;
        CanvasGroup above, timeGroup;
        bool loaded, dragging;
        int layout = -1, written = -1, seenCamera = -1;
        LifePicture shown = (LifePicture)(-1);
        float from, to, middle, lineY, knobAt = -1, underlineX, underlineWide;
        readonly float[] taken = new float[32];
        string[] dates;

        public override void Init(GraphRoot graphRoot)
        {
            Taken.Clear();
            CardTop = 160;
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Life frame", 39, transform);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            loaded = true;
            Transform t = canvas.transform;
            RectTransform upper = UiFactory.Rect(t, "Picture").Fill();
            above = upper.gameObject.AddComponent<CanvasGroup>();

            back = new FrontierWord(upper, "Back", "‹  Back to the clock", 15, FrontierUi.Quiet, () => GraphRoot.OpenScene(GraphScene.Why));
            back.Reach = 6;
            heading = FrontierUi.Bare(HudKit.Line(upper, "Heading", "", 30, Color.white));
            sentence = FrontierUi.Bare(UiFactory.Text(upper, "Sentence", "", 16, FrontierUi.Plain));
            small = FrontierUi.Bare(UiFactory.Text(upper, "Small", "", FrontierUi.Small, LifeBits.Steel));
            nothing = LifeBits.Words(upper, "Nothing", 20, Color.white, TextAlignmentOptions.Center);
            nothing.textWrappingMode = TextWrappingModes.Normal;
            how = LifeBits.Words(upper, "How", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.Center);
            how.textWrappingMode = TextWrappingModes.Normal;
            sample = LifeBits.Words(upper, "Sample", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.BottomRight);

            // the line of time: what is to come, loose; a small mark for every date
            RectTransform time = UiFactory.Rect(upper, "Time").Fill();
            timeGroup = time.gameObject.AddComponent<CanvasGroup>();
            line = Bar(time, "Line", new Color(0.55f, 0.66f, 0.9f, 0.40f));
            lived = Bar(time, "Passed", new Color(0.55f, 0.72f, 1f, 0.95f));
            grab = UiFactory.Rect(time, "Grab");
            grab.anchorMin = grab.anchorMax = Vector2.zero;
            var hit = grab.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var drag = grab.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Dragged;
            drag.Ended = Dropped;
            FrontierUi.Clickable(grab.gameObject);
            ticks = new Image[16];
            dateWords = new TextMeshProUGUI[16];
            for (int i = 0; i < ticks.Length; i++)
            {
                ticks[i] = FrontierUi.Picture(time, "Tick", FrontierMark.Disc, new Color(0.7f, 0.8f, 1f, 0.9f), 6);
                ticks[i].rectTransform.anchorMin = ticks[i].rectTransform.anchorMax = Vector2.zero;
                dateWords[i] = LifeBits.Words(time, "Date", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.Top);
            }

            Image k = FrontierUi.Picture(time, "Knob", FrontierMark.Disc, Color.white, 16);
            knob = k.rectTransform;
            knob.anchorMin = knob.anchorMax = Vector2.zero;

            for (int i = 0; i < words.Length; i++)
            {
                var which = (LifePicture)i;
                words[i] = new FrontierWord(t, Names[i], Names[i], 18, FrontierUi.Quiet, () => LifeDesk.Open(which));
                words[i].Reach = 8;
            }

            underline = Bar(t, "Chosen", Color.white);

            // the smoke test opens every view: an empty picture, or one that says two things, fails it
            SmokeChecks.Register("life", _ => Problems());

            FrontierShots.Setting("date", word =>
            {
                ILifeView view = LifeDesk.Now;
                if (view?.Dates == null || !float.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out float d)) return;
                view.Hold(d);
                (view as WayLayer)?.Jump();
            });
            // for a picture of what is seen while nothing is worked out for an own file
            FrontierShots.Setting("worked", word =>
            {
                if (word != "0") return;
                LifeDesk.Ahead = null;
                shown = (LifePicture)(-1);
            });
            // for pictures of what is said when an own file is there and cannot be read
            FrontierShots.Setting("unread", word =>
            {
                if (word == "profile") LifeDesk.Past.Unreadable = true;
                else
                {
                    LifeDesk.Ahead = null;
                    LifeDesk.AheadUnreadable = true;
                }

                shown = (LifePicture)(-1);
            });
            // for pictures of what is said where little is told: the made-up person with a name, a birth year and chapters without levels
            FrontierShots.Setting("told", word =>
            {
                if (word != "bare" || !PersonalProfile.Pictured || !LifeDesk.Past.IsSample) return;
                PersonalCausalityLayer.Instance?.SetProfile(LifeDesk.Past.Bare());
            });
            FrontierShots.Setting("card", word =>
            {
                if (!(LifeDesk.Now is ILifeCard c)) return;
                if (word == "1") c.OpenCard();
                else c.CloseCard();
            });
        }

        static RectTransform Bar(Transform parent, string name, Color color)
        {
            RectTransform r = UiFactory.Rect(parent, name);
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0, 0.5f);
            return r;
        }

        // ------------------------------------------------------------------ keys and the line of time

        void Update()
        {
            if (!loaded || root.TourActive) return;
            Keyboard kb = Keyboard.current;
            if (kb == null || HudKit.TypingInField()) return;
            LifePicture picture = LifeDesk.Picture;
            if (picture == LifePicture.Before) return;
            ILifeView view = LifeDesk.Now;
            if (view == null) return;
            // the arrow keys, the same everywhere: up and down to the next thing of the picture, left and right earlier and later in time
            int last = (view.Dates?.Length ?? 0) - 1;
            var card = view as ILifeCard;
            if (kb.upArrowKey.wasPressedThisFrame) card?.Step(1);
            if (kb.downArrowKey.wasPressedThisFrame) card?.Step(-1);
            if (kb.rightArrowKey.wasPressedThisFrame)
            {
                if (last > 0) view.Hold(Mathf.Min(last, Mathf.Floor(view.Aim + 1.001f)));
                else card?.Step(1);
            }

            if (kb.leftArrowKey.wasPressedThisFrame)
            {
                if (last > 0) view.Hold(Mathf.Max(0, Mathf.Ceil(view.Aim - 1.001f)));
                else card?.Step(-1);
            }
            // with the help open the same key only closes that
            if (!kb.escapeKey.wasPressedThisFrame || Hud.HelpOpen) return;
            if ((view as ILifeCard)?.CloseCard() == true) return;
            view.Let();
            root.Rig.FlyTo(view.Pose((float)Screen.width / Mathf.Max(1, Screen.height)), 1.2f);
        }

        void Dragged(Vector2 screen, Camera cam)
        {
            ILifeView view = LifeDesk.Now;
            if (view?.Dates == null || to <= from) return;
            dragging = true;
            float x = screen.x / Mathf.Max(1e-4f, canvas.scaleFactor);
            view.Hold(DateAt(x));
        }

        /// <summary>The date that stands at a place of the line; between two marks while it is pulled.</summary>
        float DateAt(float x)
        {
            int n = dates == null ? 0 : Mathf.Min(dates.Length, ticks.Length);
            for (int i = 0; i + 1 < n; i++)
            {
                float p = ticks[i].rectTransform.anchoredPosition.x, q = ticks[i + 1].rectTransform.anchoredPosition.x;
                if (x < q) return i + Mathf.Clamp01((x - p) / Mathf.Max(1, q - p));
            }

            return Mathf.Max(0, n - 1);
        }

        void Dropped()
        {
            dragging = false;
            ILifeView view = LifeDesk.Now;
            // let go of, it rests on the nearest date
            if (view?.Dates != null) view.Hold(Mathf.Round(Under()));
        }

        float Under()
        {
            float x = (PointerInput.Available ? PointerInput.Position.x : 0) / Mathf.Max(1e-4f, canvas.scaleFactor);
            return DateAt(x);
        }

        // ------------------------------------------------------------------ what stands there

        void LateUpdate()
        {
            if (!loaded) return;
            bool hidden = root.TourActive;
            if (canvas.enabled == hidden) canvas.enabled = !hidden;
            if (hidden) return;
            float dt = GraphTime.Delta;
            LifePicture picture = LifeDesk.Picture;
            ILifeView view = LifeDesk.Now;
            bool mine = picture != LifePicture.Before;
            bool ready = view != null && view.Ready;
            string[] now = ready ? view.Dates : null;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            if (picture != shown || layout != ScreenLayout.Version || now != dates || size.x != laidOutWide || whose != LifeDesk.Past || worked != LifeDesk.Ahead)
            {
                bool first = shown < 0 || layout != ScreenLayout.Version;
                // another picture: its heading and its line come up anew, the rest of the frame stays
                if (!first && picture != shown) fresh = 0;
                shown = picture;
                layout = ScreenLayout.Version;
                dates = now;
                whose = LifeDesk.Past;
                worked = LifeDesk.Ahead;
                Lay(size, view, mine, ready);
                if (first) underline.anchoredPosition = new Vector2(underlineX, underline.anchoredPosition.y);
            }

            fresh = Mathf.MoveTowards(fresh, 1, dt / 0.6f);
            float see = Mathf.MoveTowards(above.alpha, mine ? 1 : 0, dt * 3);
            if (see != above.alpha) above.alpha = see;
            if (heading.alpha != fresh) heading.alpha = sentence.alpha = small.alpha = nothing.alpha = how.alpha = fresh;

            back.Tick(dt);
            for (int i = 0; i < words.Length; i++) words[i].Tick(dt);
            // the line under the chosen word glides to it
            Vector2 at = underline.anchoredPosition;
            if (Mathf.Abs(at.x - underlineX) > 0.1f || Mathf.Abs(underline.sizeDelta.x - underlineWide) > 0.1f)
            {
                float t = 1 - Mathf.Exp(-12 * dt);
                underline.anchoredPosition = new Vector2(Mathf.Lerp(at.x, underlineX, t), at.y);
                underline.sizeDelta = new Vector2(Mathf.Lerp(underline.sizeDelta.x, underlineWide, t), 2);
            }

            if (!mine || dates == null) return;
            // under a picture whose own places it takes, the line waits until the camera has arrived
            float seen = Mathf.Min(fresh, Mathf.MoveTowards(timeGroup.alpha, root.Rig.Flying && view is ILifeLine ? 0 : 1, dt * 5));
            if (seen != timeGroup.alpha) timeGroup.alpha = seen;
            Line(view, size);
        }

        float laidOutWide, knobShown, fresh = 1;

        /// <summary>The life it was laid out for: with another one every word may be another.</summary>
        PersonalProfile whose;
        AheadBook worked;

        void Lay(Vector2 size, ILifeView view, bool mine, bool ready)
        {
            laidOutWide = size.x;
            bool upright = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float top);
            float foot = bottom + (upright ? 26 : Foot);

            // the four words, in one row; on an upright screen two rows where one is too narrow
            float margin = upright ? HudKit.PortraitMargin : HudKit.Margin, gap = upright ? 18 : 34;
            int font = upright ? 15 : 18;
            float total = -gap;
            for (int i = 0; i < words.Length; i++)
            {
                words[i].Text.fontSize = font;
                words[i].Rest = i == (int)LifeDesk.Picture ? Color.white : FrontierUi.Quiet;
                words[i].Text.color = words[i].Rest;
                total += words[i].Fit() + gap;
            }

            bool two = total > size.x - 2 * margin;
            float wordsY = foot;
            for (int i = 0; i < words.Length;)
            {
                int end = two && i < 2 ? 2 : words.Length;
                float wide = -gap;
                for (int j = i; j < end; j++) wide += words[j].Fit() + gap;
                float x = (size.x - wide) * 0.5f, y = wordsY + (two && i < 2 ? 28 : 0);
                for (; i < end; i++)
                {
                    words[i].Rect.anchorMin = words[i].Rect.anchorMax = Vector2.zero;
                    words[i].Rect.pivot = Vector2.zero;
                    float w = words[i].Fit();
                    words[i].Rect.anchoredPosition = new Vector2(Mathf.Round(x - 6), Mathf.Round(y - 13));
                    if (i == (int)LifeDesk.Picture)
                    {
                        underlineX = x;
                        underlineWide = w;
                        underline.anchoredPosition = new Vector2(underline.anchoredPosition.x, y - 13);
                        if (underline.sizeDelta.x <= 0) underline.sizeDelta = new Vector2(w, 2);
                    }

                    x += w + gap;
                }
            }

            above.blocksRaycasts = above.interactable = mine;
            Taken.Clear();
            Laid++;
            // over the earlier drawing the picture's own things fade where they stood
            if (!mine) return;

            float head = top + (upright ? 14 : 18);
            back.Rect.anchorMin = back.Rect.anchorMax = new Vector2(0, 1);
            back.Rect.pivot = new Vector2(0, 1);
            float wideBack = back.Fit();
            back.Rect.anchoredPosition = new Vector2(margin - 6, -head + 4);
            float extra = LifeBits.Extra;
            sentence.fontSize = (upright ? 14 : 16) + extra;
            small.fontSize = FrontierUi.Small + extra;
            sample.fontSize = FrontierUi.Small + extra;
            how.fontSize = FrontierUi.Small + extra;
            for (int i = 0; i < dateWords.Length; i++) dateWords[i].fontSize = FrontierUi.Small + extra;
            float y0 = head + 30;
            heading.fontSize = upright ? 24 : 30;
            heading.text = view?.Heading ?? "";
            Vector2 h = HudKit.Measure(heading, heading.text);
            HudKit.PlaceTopLeft(heading.rectTransform, margin, y0, h);
            y0 += h.y + 4;
            float room = upright ? size.x - 2 * margin : 430;
            sentence.text = view?.Sentence ?? "";
            Vector2 s = sentence.text.Length > 0 ? HudKit.Measure(sentence, sentence.text, room) : Vector2.zero;
            HudKit.PlaceTopLeft(sentence.rectTransform, margin, y0, s);
            y0 += s.y + 6;
            small.text = view?.Small ?? "";
            Vector2 sl = small.text.Length > 0 ? HudKit.Measure(small, small.text, room) : Vector2.zero;
            HudKit.PlaceTopLeft(small.rectTransform, margin, y0, sl);
            CardTop = y0 + sl.y + 14;
            float wideHead = upright ? size.x : margin + Mathf.Max(h.x, s.x, sl.x) + 16;
            Taken.Add(new Rect(0, size.y - CardTop, wideHead, CardTop));

            // where nothing is worked out, or an own file is there that cannot be read: one sentence in place of the roads
            nothing.text = LifeDesk.AheadUnreadable ? "Your ahead.json could not be read."
                : LifeDesk.Ahead != null && LifeDesk.Picture == LifePicture.Narrow ? "This file names no narrow places."
                : LifeDesk.Past != null && LifeDesk.Past.Typed ? "Nothing is worked out yet for this story." : "Nothing is worked out yet for this file.";
            how.text = "Tools/personal/README.md says how.";
            bool bare = !ready && (LifeDesk.Picture == LifePicture.Ways || LifeDesk.Picture == LifePicture.Narrow);
            nothing.enabled = how.enabled = bare;
            // beside the head of the ways, under the head of the narrow places, which stands in the middle
            bool under = LifeDesk.Picture == LifePicture.Narrow;
            float centre = upright || under ? size.x * 0.5f : size.x * 0.64f, width = upright ? size.x - 40 : 560;
            float ny = size.y * (under ? 0.32f : upright ? 0.56f : 0.52f);
            float high = HudKit.Measure(nothing, nothing.text, width).y;
            LifeBits.Put(nothing, new Vector2(0.5f, 0), new Vector2(centre, ny), new Vector2(width, high));
            LifeBits.Put(how, new Vector2(0.5f, 1), new Vector2(centre, ny - 8), new Vector2(width, 40));

            sample.text = Whose();
            Vector2 sm = HudKit.Measure(sample, sample.text);
            sample.alignment = upright ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;
            if (upright) LifeBits.Put(sample, new Vector2(1, 1), new Vector2(size.x - margin, size.y - head + 2), sm);
            else LifeBits.Put(sample, new Vector2(0, 0), new Vector2(margin, wordsY - 10), sm);
            Taken.Add(upright ? new Rect(size.x - margin - sm.x, size.y - head + 2 - sm.y, sm.x, sm.y) : new Rect(margin, wordsY - 10, sm.x, sm.y));

            bool timed = dates != null;
            line.gameObject.SetActive(timed);
            lived.gameObject.SetActive(timed);
            knob.gameObject.SetActive(timed);
            grab.gameObject.SetActive(timed);
            for (int i = 0; i < ticks.Length; i++)
            {
                bool on = timed && i < dates.Length;
                ticks[i].enabled = on;
                dateWords[i].enabled = on;
            }

            lineY = wordsY + (upright ? two ? 82 : 58 : 66);
            // the foot: the four words, and the line of time with its knob where there is one
            Taken.Add(new Rect(0, 0, size.x, timed ? lineY + 16 : wordsY + (two ? 56 : 28)));
            from = to = -1;
            knobAt = -1;
            written = -1;
            seenCamera = -1;
        }

        IEnumerable<string> Problems()
        {
            bool made = LifeDesk.Past != null && LifeDesk.Past.IsSample;
            if (LifeDesk.Picture != LifePicture.Before && sample.text.Contains("does not exist") != made)
                yield return made ? "the made-up person is not said to be made up" : "an own file is called made up";
            if (!(LifeDesk.Now is ILifeChecked picture)) yield break;
            foreach (string problem in picture.Problems()) yield return problem;
        }

        /// <summary>Whose life this is, small: said where it is nobody's, or not the one somebody would think.</summary>
        static string Whose()
        {
            PersonalProfile past = LifeDesk.Past;
            string text = "";
            if (past != null && past.IsSample)
            {
                string name = past.Identity.DisplayName.Replace(" (Sample)", "");
                text = past.Unreadable ? "Your profile.json could not be read.\n" + name + ", shown instead, does not exist." : name + " does not exist.";
            }

            return text;
        }

        /// <summary>The line of time: under the picture's own dates where it says where they stand.</summary>
        void Line(ILifeView view, Vector2 size)
        {
            int n = Mathf.Min(dates.Length, ticks.Length);
            float a = size.x * 0.28f, b = size.x * 0.72f;
            bool upright = ScreenLayout.IsPortrait;
            ILifeLine under = null;
            if (upright)
            {
                a = 34;
                b = size.x - 34;
            }
            else if (view is ILifeLine own)
            {
                float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
                float x0 = own.DateX(root.Rig.Cam, 0) / scale, x1 = own.DateX(root.Rig.Cam, n - 1) / scale;
                if (x1 - x0 > size.x * 0.25f)
                {
                    a = Mathf.Max(x0, HudKit.Margin + 200);
                    b = Mathf.Min(x1, size.x - HudKit.Margin - 40);
                    if (a == x0 && b == x1) under = own;
                }
            }

            // every date under its own place in the picture, which the eye sees at a slant; evenly spaced where the ends had to give way
            float Place(float day)
            {
                int k = Mathf.Clamp((int)day, 0, Mathf.Max(0, n - 2));
                if (under == null) return Mathf.Lerp(a, b, n > 1 ? day / (n - 1) : 0);
                float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
                return Mathf.Lerp(under.DateX(root.Rig.Cam, k), under.DateX(root.Rig.Cam, Mathf.Min(k + 1, n - 1)), day - k) / scale;
            }

            // the knob follows the date; where the date leaps (the walk begins anew) it glides back instead
            if (knobAt < 0 || dragging || Mathf.Abs(view.At - knobShown) < 0.3f) knobShown = view.At;
            else knobShown = Mathf.MoveTowards(knobShown, view.At, GraphTime.Delta * 14);
            float at = knobShown;
            float half = Place((n - 1) / 2);
            bool laid = Mathf.Abs(a - from) < 0.5f && Mathf.Abs(b - to) < 0.5f && Mathf.Abs(half - middle) < 0.5f;
            if (laid && Mathf.Abs(at - knobAt) < 0.001f) return;
            if (!laid)
            {
                from = a;
                to = b;
                middle = half;
                line.anchoredPosition = new Vector2(a, lineY);
                line.sizeDelta = new Vector2(b - a, 2);
                grab.pivot = new Vector2(0, 0.5f);
                grab.anchoredPosition = new Vector2(a - 14, lineY - 4);
                grab.sizeDelta = new Vector2(b - a + 28, 36);
                // ends first, then every second, then the rest: whatever finds room is written
                int count = 0;
                for (int i = 0; i < n; i++)
                {
                    ticks[i].rectTransform.anchoredPosition = new Vector2(Place(i), lineY);
                    dateWords[i].text = dates[i];
                    dateWords[i].enabled = false;
                }

                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        bool mine = pass == 0 ? i == 0 || i == n - 1 : pass == 1 ? i % 2 == 0 : true;
                        if (!mine || dateWords[i].enabled) continue;
                        float x = Place(i);
                        Vector2 box = HudKit.Measure(dateWords[i], dates[i]);
                        // 24 px of the screen from its sides (a phone's unit is a little over two of them)
                        float edge = size.y > size.x ? 12 : 24;
                        float centre = Mathf.Clamp(x, box.x * 0.5f + edge, size.x - box.x * 0.5f - edge);
                        float left = centre - box.x * 0.5f, right = centre + box.x * 0.5f;
                        bool free = true;
                        for (int k = 0; k < count; k++) free &= right + 12 < taken[2 * k] || left - 12 > taken[2 * k + 1];
                        if (!free) continue;
                        taken[2 * count] = left;
                        taken[2 * count + 1] = right;
                        count++;
                        dateWords[i].enabled = true;
                        // never off the screen
                        float within = centre;
                        LifeBits.Put(dateWords[i], new Vector2(0.5f, 1), new Vector2(within, lineY - 10), box);
                    }
                }
            }

            knobAt = at;
            float x2 = Place(at);
            knob.anchoredPosition = new Vector2(x2, lineY);
            lived.anchoredPosition = new Vector2(a, lineY);
            lived.sizeDelta = new Vector2(x2 - a, 3);
            int day = Mathf.RoundToInt(at);
            if (day != written)
            {
                written = day;
                for (int i = 0; i < n; i++) dateWords[i].color = i == day ? Color.white : LifeBits.Steel;
            }
        }
    }
}
