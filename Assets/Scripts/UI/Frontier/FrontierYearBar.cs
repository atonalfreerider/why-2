using System;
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
    /// says that it is one.
    /// </summary>
    internal sealed class FrontierYearBar
    {
        const float Today = FrontierState.Today;
        const int Dots = 26;

        /// <summary>Years a second while it runs, how long it stops at today on its way, and how near today a drag lands on it.</summary>
        const float Pace = 5f, Rest = 1.1f, Snap = 0.9f;

        readonly RectTransform bar, track, knob, large;
        readonly Image hit, past, lived, tick, knobImage, playImage;
        readonly Image[] dots = new Image[Dots];
        readonly FrontierWord play, today;
        readonly TextMeshProUGUI first, last, figure, note;
        readonly UiFade figureFade, barFade;
        float First = FrontierState.First, Last = FrontierState.Last, width = 460, foot, resting, stir;
        Vector2 screen;
        float safe;
        int shownYear = -1;
        bool playing, dragging;

        public FrontierYearBar(RectTransform parent)
        {
            bar = UiFactory.Rect(parent, "Year");
            play = new FrontierWord(bar, "Play", " ", 14, FrontierUi.Quiet, Toggle);
            playImage = FrontierUi.Picture(play.Rect, "Mark", FrontierMark.Play, FrontierUi.Plain, 14);
            first = FrontierUi.Bare(HudKit.Line(bar, "First", "1980", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Right));
            last = FrontierUi.Bare(HudKit.Line(bar, "Last", "2050", FrontierUi.Small, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));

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
            today = new FrontierWord(bar, "Today", "Today", FrontierUi.Small, FrontierUi.Quiet, () =>
            {
                playing = false;
                FrontierState.Year = Today;
            });

            large = UiFactory.Rect(parent, "Year shown");
            figure = FrontierUi.Bare(HudKit.Line(large, "Figure", "2026", 38, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Right));
            note = FrontierUi.Bare(HudKit.Line(large, "Note", "projection \u2248", FrontierUi.Small + 1, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Right));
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

        float X(float year) => (year - First) / (Last - First) * width;

        void Toggle()
        {
            playing = !playing;
            if (!playing) return;
            resting = 0;
            // under the Future lens the run starts from today; under the others it tells how it came to this first
            float now = FrontierState.Year;
            if (now >= Last - 0.5f || Mathf.Abs(now - Today) < 0.6f && FrontierState.Lens != Lens.Future) FrontierState.Year = First;
        }

        void Drag(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            playing = false;
            dragging = true;
            float year = Mathf.Clamp(First + (at.x - track.rect.xMin) / width * (Last - First), First, Last);
            FrontierState.Year = Mathf.Abs(year - Today) < Snap ? Today : Mathf.Round(year);
        }

        public void Layout(Vector2 size, bool portrait, float safeBottom)
        {
            screen = size;
            safe = safeBottom;
            first.text = First.ToString("0", CultureInfo.InvariantCulture);
            last.text = Last.ToString("0", CultureInfo.InvariantCulture);
            // on a phone the row runs from margin to margin
            width = portrait ? size.x - 2 * HudKit.PortraitMargin - 118 : 440;
            float bottom = portrait ? safeBottom + 6 : 8;
            bar.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(portrait ? -3 : 0, bottom), new Vector2(width + 128, 40));
            const float y = 12;
            HudKit.PlaceTopLeft(play.Rect, 0, y - 15, new Vector2(30, 30));
            playImage.rectTransform.anchoredPosition = Vector2.zero;
            HudKit.PlaceTopLeft(first.rectTransform, 26, y - 10, new Vector2(34, 20));
            HudKit.PlaceTopLeft(track, 72, y - 14, new Vector2(width, 28));
            hit.raycastPadding = portrait ? new Vector4(0, -4, 0, -4) : Vector4.zero;
            HudKit.PlaceTopLeft(last.rectTransform, 72 + width + 12, y - 10, new Vector2(40, 20));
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

            float w = today.Fit();
            HudKit.PlaceTopLeft(today.Rect, 72 + t - w * 0.5f - 6, y + 2, today.Rect.sizeDelta);
            // left of the five words, over the start of the line; on a phone over the legend's side
            foot = safeBottom + 146;
            if (portrait) large.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-HudKit.PortraitMargin, foot), new Vector2(150, 60));
            else large.Place(new Vector2(0.5f, 0), new Vector2(1, 0), new Vector2(-316, 38), new Vector2(150, 64));
            figure.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(150, 42));
            note.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -42), new Vector2(150, 20));
            shownYear = -1;
        }

        static void Line(Image image, float x, float w, float h) =>
            image.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(Mathf.Max(0, w), h));

        /// <summary>A way of seeing with other years lays the line out anew; one without years sends it away.</summary>
        bool Fits()
        {
            (int first, int last) = FrontierMode.Span;
            barFade.Show(first < last);
            if (first < last && (first != First || last != Last))
            {
                First = first;
                Last = last;
                playing = false;
                if (screen.x > 0) Layout(screen, ScreenLayout.IsPortrait, safe);
            }

            return first < last;
        }

        /// <param name="covered">How high a card reaches from the foot of a phone's screen: the figure stands on its edge then.</param>
        public void Tick(float dt, float covered)
        {
            bool fits = Fits();
            barFade.Tick(dt);
            if (fits) Run(dt);
            else playing = false;
            if (ScreenLayout.IsPortrait) large.anchoredPosition = new Vector2(large.anchoredPosition.x, Mathf.Max(foot, covered + 8));
            float year = FrontierState.Year, x = X(year), t = X(Today);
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

            stir = dragging || playing ? 0.8f : Mathf.Max(0, stir - dt);
            figureFade.Show(fits && (!now || stir > 0));
            figureFade.Tick(dt);
            int whole = Mathf.RoundToInt(year);
            if (whole == shownYear) return;
            shownYear = whole;
            figure.text = whole.ToString(CultureInfo.InvariantCulture);
            note.text = whole > Today ? "projection \u2248" : "";
        }

        void Run(float dt)
        {
            if (!playing) return;
            if (resting > 0)
            {
                resting -= dt;
                return;
            }

            float year = FrontierState.Year, next = year + Pace * dt;
            // the land is still on its way back to the start
            if (FrontierRoot.Year > Mathf.Clamp(year, FrontierState.First, FrontierState.Last) + 1.5f) return;
            if (year < Today && next >= Today)
            {
                next = Today;
                resting = Rest;
            }

            FrontierState.Year = next;
            if (next >= Last) playing = false;
        }
    }

    /// <summary>Tells where the pointer goes while it is held on a piece of the interface.</summary>
    internal sealed class FrontierDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<Vector2, Camera> Moved;
        public Action Ended;

        public void OnPointerDown(PointerEventData e) => Moved?.Invoke(e.position, e.pressEventCamera);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position, e.pressEventCamera);
        public void OnPointerUp(PointerEventData e) => Ended?.Invoke();
    }
}
