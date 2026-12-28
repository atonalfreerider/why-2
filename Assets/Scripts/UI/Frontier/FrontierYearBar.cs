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
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// The year: a thin line under the five words, from 1980 to 2050 or as far as the way of seeing knows
    /// (<see cref="FrontierMode.Span"/>). What was measured is a solid line, what has not happened is loose dots that thin out;
    /// between them stands today. Drag it or let it run. The year is written large only while it is not today, and a projection
    /// says that it is one. A way of seeing that knows a few years only (<see cref="ModeWords.Stops"/>) gets a row of them: the
    /// line runs from one to the next, and each is a word to click.
    /// </summary>
    internal sealed class FrontierYearBar
    {
        const float Today = FrontierState.Today;
        const int Dots = 26;

        /// <summary>Years a second while it runs, how long it stops at today on its way, and how near today a drag lands on it.</summary>
        const float Pace = 5f, Rest = 1.1f, Snap = 0.9f;

        /// <summary>Seconds it stays at each of a few years while it runs: they take three to come.</summary>
        const float Stay = 6.5f;

        /// <summary>Seconds the running years rest where the Soviet Union ends, for one sees it fall.</summary>
        const float Break = 1.5f;

        readonly RectTransform bar, track, knob, large;
        readonly Image hit, past, lived, tick, knobImage, playImage;
        readonly Image[] dots = new Image[Dots];
        readonly FrontierWord play, today, first, last, all;
        readonly TextMeshProUGUI figure, note, small, place;
        readonly UiFade figureFade, barFade;
        float First = FrontierState.First, Last = FrontierState.Last, width = 460, foot, resting, stir;
        Vector2 screen;
        float safe;
        int shownYear = -1;
        bool playing, dragging, sent;
        float held = float.NaN;
        int[] stops;
        readonly List<FrontierWord> stopWords = new List<FrontierWord>();
        readonly List<Image> stopMarks = new List<Image>();

        public FrontierYearBar(RectTransform parent)
        {
            bar = UiFactory.Rect(parent, "Year");
            play = new FrontierWord(bar, "Play", " ", 14, FrontierUi.Quiet, Toggle);
            playImage = FrontierUi.Picture(play.Rect, "Mark", FrontierMark.Play, FrontierUi.Plain, 14);
            FrontierModeBar.Years = Space;
            first = new FrontierWord(bar, "First", "1980", FrontierUi.Small, FrontierUi.Quiet, () => Go(First));
            last = new FrontierWord(bar, "Last", "2050", FrontierUi.Small, FrontierUi.Quiet, () => Go(Last));
            all = new FrontierWord(bar, "All years", "All years", FrontierUi.Small, FrontierUi.Quiet, () =>
            {
                playing = false;
                ChainYearsLayer.Toggle();
            });

            track = UiFactory.Rect(bar, "Track");
            hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            FrontierDrag drag = track.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            drag.Ended = () => dragging = false;

            past = Bar("Past", new Color(0.62f, 0.64f, 0.70f, 0.55f));
            lived = Bar("Lived", FrontierUi.Bright);
            for (int i = 0; i < Dots; i++) dots[i] = FrontierUi.Picture(track, "Dot", FrontierMark.Disc, Color.white, 5);
            tick = Bar("Today", FrontierUi.Plain);
            knobImage = FrontierUi.Picture(track, "Knob", FrontierMark.Disc, FrontierUi.Bright, 16);
            knob = knobImage.rectTransform;
            today = new FrontierWord(bar, "Today", "Today", FrontierUi.Small, FrontierUi.Quiet, () => Go(Today));
            // where a card has the large figure's place, on a phone
            small = FrontierUi.Bare(HudKit.Line(track, "Year at the knob", "", 18, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center));

            large = UiFactory.Rect(parent, "Year shown");
            figure = FrontierUi.Bare(HudKit.Line(large, "Figure", "2026", 38, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Right));
            note = FrontierUi.Bare(HudKit.Line(large, "Note", "projection \u2248", FrontierUi.Small + 1, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Right));
            // whom the year speaks of, as large as the year (ModeWords.YearPlace)
            place = FrontierUi.Bare(HudKit.Line(large, "Place", "", 38, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Right));
            figureFade = new UiFade(large.gameObject, 0, 3.5f, false);
            barFade = new UiFade(bar.gameObject, 1, 4, true);
            LabelSystem.KeepClear(bar);
            LabelSystem.KeepClear(large);
        }

        Image Bar(string name, Color color)
        {
            Image image = UiFactory.Rect(track, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Where a year lies on the line: to scale, or, among a few years, in a row at equal distances.</summary>
        float X(float year)
        {
            if (stops == null || stops.Length < 2) return (year - First) / (Last - First) * width;
            int i = 1;
            while (i < stops.Length - 1 && stops[i] < year) i++;
            return (i - 1 + Mathf.InverseLerp(stops[i - 1], stops[i], year)) / (stops.Length - 1) * width;
        }

        void Go(float year)
        {
            (playing, held) = (false, float.NaN);
            // from the row of all years a year is gone to, also the one already shown
            ChainScene.End(Scene.Years);
            FrontierState.Year = year;
        }

        /// <summary>The space key: years that run stop where they are, and go on from there; false: none run.</summary>
        bool Space()
        {
            if (!playing && FrontierState.Year != held) return false;
            playing = !playing;
            held = playing ? float.NaN : FrontierState.Year;
            return true;
        }

        void Toggle()
        {
            held = float.NaN;
            playing = !playing;
            if (!playing) return;
            resting = 0;
            // under the Future lens the run starts from today; under the others it tells how it came to this first
            float now = FrontierState.Year;
            if (stops != null)
            {
                // from the end it begins with the first year, which first comes and stays; from any other the next one soon
                bool anew = now >= Last - 0.5f;
                if (anew) FrontierState.Year = First;
                resting = anew ? Stay : 0.5f;
                return;
            }

            if (now >= Last - 0.5f || Mathf.Abs(now - Today) < 0.6f && FrontierState.Lens != Lens.Future) FrontierState.Year = First;
        }

        void Drag(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            playing = false;
            dragging = true;
            float along = Mathf.Clamp01((at.x - track.rect.xMin) / width);
            if (stops != null)
            {
                FrontierState.Year = stops[Mathf.RoundToInt(along * (stops.Length - 1))];
                return;
            }

            float year = Mathf.Lerp(First, Last, along);
            FrontierState.Year = Mathf.Abs(year - Today) < Snap ? Today : Mathf.Round(year);
        }

        public void Layout(Vector2 size, bool portrait, float safeBottom)
        {
            screen = size;
            safe = safeBottom;
            first.Text.text = First.ToString("0", CultureInfo.InvariantCulture);
            last.Text.text = Last.ToString("0", CultureInfo.InvariantCulture);
            first.Reach = last.Reach = portrait ? 8 : 3;
            // on a phone the row runs from margin to margin
            // where years can be stood side by side, the word for that takes the line's end
            width = portrait ? size.x - 2 * HudKit.PortraitMargin - 118 - (stops != null ? 52 : 0) : 440;
            float bottom = portrait ? safeBottom + 6 : 8;
            bar.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(portrait ? -3 : 0, bottom), new Vector2(width + 128, 40));
            const float y = 12;
            HudKit.PlaceTopLeft(play.Rect, 0, y - 15, new Vector2(30, 30));
            playImage.rectTransform.anchoredPosition = Vector2.zero;
            first.Place(60 - first.Fit(), y);
            HudKit.PlaceTopLeft(track, 72, y - 14, new Vector2(width, 28));
            hit.raycastPadding = portrait ? new Vector4(0, -4, 0, -4) : Vector4.zero;
            last.Place(72 + width + 12, y);
            float t = Mathf.Clamp(X(Today), 0, width);
            Line(past, 0, t, 2);
            Line(tick, t - 1, 2, 12);
            for (int i = 0; i < Dots; i++)
            {
                float k = (i + 1f) / Dots;
                // loose: a little off the line, and fainter the further ahead
                dots[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Lerp(t, width, k), (FrontierLand.Hash(i, 7, 3) - 0.5f) * 15f * k), Vector2.one * Mathf.Lerp(4.5f, 3.5f, k));
            }

            LayStops(y, portrait);
            float w = today.Fit();
            HudKit.PlaceTopLeft(today.Rect, 72 + t - w * 0.5f - 6, y + 2, today.Rect.sizeDelta);
            // left of the five words, over the start of the line; on a phone over the legend's side
            foot = safeBottom + 146;
            if (portrait) large.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-HudKit.PortraitMargin, foot), new Vector2(150, 60));
            else large.Place(new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-316, 38), new Vector2(150, 64));
            figure.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(150, 42));
            note.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -42), new Vector2(150, 20));
            // on a phone both are smaller, for the line about the leaf stands beside them
            figure.fontSize = place.fontSize = portrait ? 28 : 38;
            place.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, portrait ? -32 : -41), new Vector2(portrait ? 150 : 300, 42));
            shownYear = -1;
        }

        /// <summary>The few years there are, each a mark on the line and a word under it; today's word is the last of them.</summary>
        void LayStops(float y, bool portrait)
        {
            bool few = stops != null;
            int n = few ? stops.Length - 1 : 0;
            while (stopWords.Count < n)
            {
                int i = stopWords.Count;
                stopWords.Add(new FrontierWord(bar, "Stop", " ", FrontierUi.Small, FrontierUi.Quiet, () =>
                {
                    playing = false;
                    ChainScene.End(Scene.Years);
                    FrontierState.Year = stops[i];
                }));
                stopMarks.Add(FrontierUi.Picture(track, "Mark", FrontierMark.Disc, FrontierUi.Bright, 6));
            }

            for (int i = 0; i < stopWords.Count; i++)
            {
                stopWords[i].Rect.gameObject.SetActive(i < n);
                stopMarks[i].gameObject.SetActive(i < n);
                if (i >= n) continue;
                FrontierWord word = stopWords[i];
                word.Text.text = stops[i].ToString(CultureInfo.InvariantCulture);
                float w = word.Fit();
                HudKit.PlaceTopLeft(word.Rect, 72 + X(stops[i]) - w * 0.5f - 6, y + 2, word.Rect.sizeDelta);
                word.Reach = portrait ? 6 : 0;
                stopMarks[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(X(stops[i]), 0), new Vector2(6, 6));
            }

            // past today's word: every year's Tree at once
            all.Fit();
            HudKit.PlaceTopLeft(all.Rect, 72 + width + 28, y + 2, all.Rect.sizeDelta);
            all.Reach = portrait ? 6 : 2;
            first.Rect.gameObject.SetActive(!few);
            last.Rect.gameObject.SetActive(!few);
            foreach (Image d in dots) d.gameObject.SetActive(!few);
            knob.SetAsLastSibling();
        }

        static void Line(Image image, float x, float w, float h) =>
            image.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(Mathf.Max(0, w), h));

        /// <summary>A way of seeing with other years lays the line out anew; one without years sends it away.</summary>
        bool Fits()
        {
            (int first, int last) = FrontierMode.Span;
            bool aside = FrontierMode.Words[(int)FrontierMode.Now]?.Aside?.Invoke() ?? false;
            sent = aside;
            barFade.Show(first < last && !aside);
            if (aside) (playing, held) = (false, float.NaN);
            if (first < last && (first != First || last != Last || stops != FrontierMode.Stops))
            {
                stops = FrontierMode.Stops;
                First = first;
                Last = last;
                (playing, held) = (false, float.NaN);
                if (screen.x > 0) Layout(screen, ScreenLayout.IsPortrait, safe);
            }

            return first < last;
        }

        /// <param name="covered">How high a card reaches from the foot of a phone's screen: the year stands at the line's knob then.</param>
        public void Tick(float dt, float covered)
        {
            bool fits = Fits();
            barFade.Tick(dt);
            if (fits) Run(dt);
            else playing = false;
            bool low = ScreenLayout.IsPortrait && covered > foot;
            float year = FrontierState.Year, x = X(year), t = X(Today);
            if (stops != null)
            {
                // it glides from one to the next while the picture does
                x = Mathf.MoveTowards(knob.anchoredPosition.x, x, Mathf.Max(60, 2.2f * Mathf.Abs(x - knob.anchoredPosition.x)) * dt);
                for (int i = 0; i < stops.Length - 1; i++)
                {
                    stopWords[i].Rest = Mathf.Abs(stops[i] - year) < 0.5f ? FrontierUi.Bright : FrontierUi.Quiet;
                    stopWords[i].Tick(dt);
                }
            }

            knob.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), knob.sizeDelta);
            Line(lived, 0, Mathf.Min(x, t), 2);
            for (int i = 0; i < Dots; i++)
            {
                float k = (i + 1f) / Dots;
                Color c = Color.white;
                c.a = Mathf.Lerp(t, width, k) <= x ? 1 : Mathf.Lerp(0.62f, 0.28f, k);
                if (dots[i].color != c) dots[i].color = c;
            }

            playImage.sprite = FrontierUi.Mark(playing ? FrontierMark.Pause : FrontierMark.Play);
            play.Tick(dt);
            playImage.color = play.Text.color;
            bool now = Mathf.Abs(year - Today) < 0.6f;
            today.Rest = now ? FrontierUi.Quiet : FrontierUi.Bright;
            today.Tick(dt);
            first.Tick(dt);
            last.Tick(dt);
            bool rows = stops != null && ChainYearsLayer.Offered;
            if (all.Rect.gameObject.activeSelf != rows) all.Rect.gameObject.SetActive(rows);
            all.Rest = ChainYearsLayer.Open ? FrontierUi.Bright : FrontierUi.Quiet;
            all.Tick(dt);

            stir = dragging || playing ? 0.8f : Mathf.Max(0, stir - dt);
            // while the line is sent away (a law plays) the words of what plays have this corner
            string where = sent ? "" : FrontierMode.Words[(int)FrontierMode.Now]?.YearPlace?.Invoke() ?? "";
            if (ScreenLayout.IsPortrait && where == "United States") where = "U.S.";
            if (place.text != where) place.text = where;
            // a line under the name (a new land) needs room on a phone, or it would lie on the button below
            // (and it goes up over the levers of power with the question, or its note would lie on their last word)
            if (ScreenLayout.IsPortrait) large.anchoredPosition = new Vector2(large.anchoredPosition.x, foot + FrontierLeverRow.High * Mathf.SmoothStep(0, 1, FrontierLeverRow.Up) + (where.IndexOf('\n') >= 0 ? 24 : 0));
            // today the year is not written over it: the row's own word says it, and a law's way in stands there
            figure.enabled = note.enabled = !now || where.Length == 0;
            // with all years side by side no one year is written large
            figureFade.Show(fits && FrontierMode.Now != Mode.Next && !low && !ChainYearsLayer.Open && (!now || stir > 0 || where.Length > 0));
            figureFade.Tick(dt);
            bool near = fits && low && (!now || stir > 0);
            if (small.gameObject.activeSelf != near) small.gameObject.SetActive(near);
            if (near) small.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0), new Vector2(Mathf.Max(x, 14), 11), new Vector2(60, 22));
            int whole = FrontierState.YearOf(year);
            string said = FrontierMode.Words[(int)FrontierMode.Now]?.YearNote?.Invoke() ?? (whole > Today ? "projection \u2248" : "");
            if (note.text != said && (said.Length > 0 || !now)) note.text = said; // back at today it fades out as it was
            if (whole == shownYear) return;
            shownYear = whole;
            figure.text = small.text = whole.ToString(CultureInfo.InvariantCulture);
        }

        void Run(float dt)
        {
            if (!playing) return;
            if (resting > 0)
            {
                resting -= dt;
                return;
            }

            if (stops != null)
            {
                int at = Array.FindIndex(stops, s => s > FrontierState.Year + 0.5f);
                if (at >= 0) FrontierState.Year = stops[at];
                resting = Stay;
                playing = at >= 0 && at < stops.Length - 1;
                return;
            }

            float own = FrontierMode.Words[(int)FrontierMode.Now]?.Pace?.Invoke() ?? 0;
            float year = FrontierState.Year, next = year + (own > 0 ? own : Pace) * dt;
            // the land is still on its way back to the start
            if (FrontierRoot.Year > Mathf.Clamp(year, FrontierState.First, FrontierState.Last) + 1.5f) return;
            float end = FrontierRoot.Land.Until;
            if (year < end && next >= end)
            {
                next = end + 0.005f;
                resting = Break;
            }
            else if (year < Today && next >= Today)
            {
                next = Today;
                resting = Rest;
            }

            FrontierState.Year = next;
            if (next >= Last) playing = false;
        }
    }

    /// <summary>Tells where the pointer goes while it is held on a piece of the interface.</summary>
    internal sealed class FrontierDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IEndDragHandler
    {
        public Action<Vector2, Camera> Moved;
        public Action Ended;

        public void OnPointerDown(PointerEventData e) => Moved?.Invoke(e.position, e.pressEventCamera);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position, e.pressEventCamera);
        public void OnPointerUp(PointerEventData e) => Ended?.Invoke();

        // a pull that began on a button lying here (a date's word) ends with no other message than this one: whoever listens to Ended
        // must not mind hearing it twice
        public void OnEndDrag(PointerEventData e) => Ended?.Invoke();
    }
}
