using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// The row at the foot while something has stopped, in the place of the years: three years of months, those at which it lingers as
    /// marks, a knob to drag, play and pause, and the word that lets everything run again. Before anything has stopped, where one asks
    /// what is to come, the right foot offers what might stop (<see cref="ChainOffer"/>), one under the other: the years ahead have the
    /// middle. A screen held upright has no room for that; there, as everywhere, a thing is stopped at the button on its card.
    /// Whoever looks at the map meanwhile finds one line there: what is stopped, and the word that lets it run again.
    /// </summary>
    public sealed class ChainStopBar : GraphModule
    {
        /// <summary>Under the interface: its cards and its search lie over this.</summary>
        const int SortingOrder = 41;

        const float Whole = ChainShock.Months, OfferSize = 16f, Row = 27;

        /// <summary>On a screen no wider than this, canvas units, the offers stand over the row of questions, so high.</summary>
        const float Narrow = 1300, OverRow = 142, OverBeside = 238;

        /// <summary>How near to a rest a drag lands on it, in months.</summary>
        const float Snap = 0.7f;

        static readonly Color Faint = new Color(0.62f, 0.64f, 0.70f, 0.45f);

        public override int Order => 77;

        Canvas canvas;
        RectTransform canvasRect, months, track, knob, offers, still;
        Image hit, whole, passed, playImage, ground;
        readonly Image[] cross = new Image[2], marks = new Image[5];
        readonly FrontierWord[] words = new FrontierWord[5];

        /// <summary>Where the word of each mark stands along the track (canvas units), and whether there is room for it beside the others.</summary>
        readonly Vector2[] spans = new Vector2[5];
        readonly bool[] roomy = new bool[5];

        /// <summary>The month under the knob while it is at no mark, and which one is written there.</summary>
        FrontierWord hand;
        int told = -1;
        FrontierWord play, close;
        RectTransform end;
        FrontierWord[] tries = Array.Empty<FrontierWord>();
        IReadOnlyList<ChainOffer> listed;
        TextMeshProUGUI question, stands;
        UiFade monthsFade, offersFade, stillFade;
        Pick clicked;
        ModeWords said;
        float width = 440;
        int layoutVersion = -1, offered;
        ChainStory marked;
        bool carded, begins;

        static bool Here => ChainState.Net != null && FrontierHud.Shown && FrontierMode.Now == Mode.Why && !FrontierWalk.Running && !ChainScene.Before;

        /// <summary>Something has stopped, or is still on its way back: the row of months stands where else the years are, and no press there reaches those.</summary>
        static bool Held => ChainState.Shock != null;

        /// <summary>Nothing has stopped and nothing is picked, and what is to come is what is asked. Upright only of today's tree: under an old one there is no room.</summary>
        static bool Asks => ChainState.Net != null && ChainState.Shock == null && FrontierState.Lens == Lens.Future && FrontierState.Picked == null && (!ScreenLayout.IsPortrait || ChainState.Net.Today) && ChainOffer.All.Count > 0;

        public override void Init(GraphRoot root)
        {
            canvas = UiFactory.CreateCanvas("What if it stops", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            months = UiFactory.Rect(canvasRect, "Months");
            play = new FrontierWord(months, "Play", " ", 14, FrontierUi.Quiet, Toggle);
            playImage = FrontierUi.Picture(play.Rect, "Mark", FrontierMark.Play, FrontierUi.Plain, 14);
            track = UiFactory.Rect(months, "Track");
            hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            FrontierUi.Clickable(track.gameObject);
            FrontierDrag drag = track.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            whole = Bar("Whole", new Color(0.62f, 0.64f, 0.70f, 0.55f));
            passed = Bar("Passed", FrontierUi.Bright);
            for (int i = 0; i < marks.Length; i++)
            {
                int mark = i;
                marks[i] = FrontierUi.Picture(track, "Mark", FrontierMark.Disc, FrontierUi.Bright, 6);
                words[i] = new FrontierWord(months, "Month", " ", FrontierUi.Small, FrontierUi.Quiet, () => Hold(MonthOf(mark)));
                // whoever comes down on a word may drag from there too
                words[i].Rect.gameObject.AddComponent<FrontierDrag>().Moved = Drag;
            }

            hand = new FrontierWord(months, "Now", " ", FrontierUi.Small, FrontierUi.Bright, () => { });
            hand.Rect.gameObject.AddComponent<FrontierDrag>().Moved = Drag;
            knob = FrontierUi.Picture(track, "Knob", FrontierMark.Disc, FrontierUi.Bright, 16).rectTransform;
            Button again = HudKit.Button(months, "End", "Let it run again", FrontierUi.Small + 1, ChainState.LetGo);
            end = (RectTransform)again.transform;
            close = new FrontierWord(months, "Close", " ", 14, FrontierUi.Quiet, ChainState.LetGo);
            for (int i = 0; i < 2; i++)
            {
                cross[i] = UiFactory.Rect(close.Rect, "Cross").gameObject.AddComponent<Image>();
                cross[i].raycastTarget = false;
                cross[i].rectTransform.sizeDelta = new Vector2(15, 1.8f);
                cross[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45 : -45);
            }

            offers = UiFactory.Rect(canvasRect, "Offers");
            // on a short screen the row lies over the lowest root tips: they go dark under it
            ground = FrontierUi.Patch(offers);
            ground.rectTransform.Fill(-30, -12, -30, -12);
            question = FrontierUi.Bare(HudKit.Line(offers, "Question", "What if it stops?", FrontierUi.Small + 1, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left));
            still = HudKit.FramedPanel(canvasRect, "Still", 0.92f, true);
            stands = HudKit.Line(still, "What", " ", FrontierUi.Small + 2, FrontierUi.Bright);
            HudKit.Button(still, "Again", "Let it run again", FrontierUi.Small + 1, ChainState.LetGo);
            LabelSystem.KeepClear(months);
            LabelSystem.KeepClear(offers);
            LabelSystem.KeepClear(still);
            stillFade = new UiFade(still.gameObject, 0, 4, true);
            monthsFade = new UiFade(months.gameObject, 0, 4, true);
            offersFade = new UiFade(offers.gameObject, 0, 4, true);
        }

        /// <summary>The month of a mark: when it stopped, those that matter for what has stopped, and the last one; below 0 there is none.</summary>
        static float MonthOf(int mark)
        {
            List<float> matter = ChainState.Story?.Marks;
            if (mark == 0 || matter == null) return mark == 0 ? 0 : -1;
            return mark <= matter.Count ? matter[mark - 1] : mark == matter.Count + 1 ? Whole : -1;
        }

        static string Named(float month) => month % 12 == 0 ? month == 12 ? "1 year" : $"{month / 12} years" : $"{month} months";

        Image Bar(string name, Color color)
        {
            Image image = UiFactory.Rect(track, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public override void OnLoaded(GraphRoot root)
        {
            layoutVersion = -1;
            listed = null;
            clicked = null;
            said = FrontierMode.Words[(int)Mode.Why];
            if (ChainState.Net == null || said == null) return;
            // the row of years makes room, and the line about the leaves says what one of those on the ground was
            Func<bool> aside = said.Aside;
            said.Aside = () => Held || aside != null && aside();
            Func<string> light = said.Light;
            said.Light = () => ChainWords.Fallen() ?? ChainWords.Ringed() ?? light?.Invoke();
            // the space key pauses what plays, and lets it go on
            FrontierModeBar.Plays = () =>
            {
                if (!Here || !Held) return false;
                Toggle();
                return true;
            };
            // when something stops one sees that, and not the card it was asked from
            ChainState.ShockChanged += () => begins = ChainState.Shock != null;
            FrontierState.PickedChanged += p => clicked = p != null && p.Kind == "zone" && p.Zone >= 0 && FrontierState.Lens == Lens.Future && ChainFateOthers.Land(p.Zone) == null && Here ? p : null;
        }

        // ---- hands

        void Toggle()
        {
            if (ChainState.Running) ChainState.Running = false;
            else ChainState.PlayStop();
        }

        static void Hold(float month)
        {
            if (ChainState.Shock == null || ChainState.Returning) return;
            ChainState.Running = false;
            ChainState.Months = month;
        }

        void Drag(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            float month = Whole * Mathf.Clamp01((at.x - track.rect.xMin) / width);
            for (int i = 0; i < marks.Length; i++) month = MonthOf(i) >= 0 && Mathf.Abs(month - MonthOf(i)) < Snap ? MonthOf(i) : month;
            Hold(month);
        }

        void Update()
        {
            if (begins)
            {
                begins = false;
                clicked = null;
                if (FrontierState.Picked != null) FrontierState.Picked = null;
            }

            // what becomes of a thing its own picture tells; of a land one asks what falls without it: one sees that, not its card
            if (clicked != null)
            {
                int zone = clicked.Zone;
                clicked = null;
                FrontierState.Picked = null;
                if (ChainState.Shows(zone)) ChainState.Stop(zone, FrontierRoot.Land.Zones[zone].name);
            }

            // the pointer lets go of a pick by itself; with nothing picked the same key lets everything run again
            Keyboard kb = Keyboard.current;
            if (kb != null && Here && !carded && ChainState.Shock != null && !HudKit.TypingInField() && kb.escapeKey.wasPressedThisFrame) ChainState.LetGo();
            carded = FrontierState.Picked != null;
        }

        // ---- a frame

        void Layout()
        {
            layoutVersion = ScreenLayout.Version;
            Vector2 size = UiFactory.CanvasSize;
            bool portrait = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(canvas.scaleFactor, out float bottom, out _);
            // in a small window the letters of the months are larger (below), and the track is longer by as much
            float readable = 13 / Mathf.Max(0.1f, UiFactory.CanvasScale);
            width = portrait ? size.x - 2 * HudKit.PortraitMargin - 118 : readable > FrontierUi.Small ? 560 : 440;
            float foot = portrait ? bottom + 6 : 8;
            const float y = 12, x = 72;
            months.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(portrait ? -3 : 0, foot), new Vector2(width + 128, 40));
            HudKit.PlaceTopLeft(play.Rect, 0, y - 15, new Vector2(30, 30));
            play.Reach = portrait ? 8 : 0;
            playImage.rectTransform.anchoredPosition = Vector2.zero;
            HudKit.PlaceTopLeft(track, x, y - 14, new Vector2(width, 28));
            hit.raycastPadding = portrait ? new Vector4(-8, -4, -8, -10) : new Vector4(-8, 0, -8, 0);
            Line(whole, 0, width, 2);
            marked = ChainState.Story;
            float free = float.PositiveInfinity, last = 0;
            // from the last back to the first: where two words would touch the earlier one is a mark without a word, but the first keeps its own
            for (int i = marks.Length - 1; i >= 0; i--)
            {
                float month = MonthOf(i), at = width * month / Whole;
                marks[i].gameObject.SetActive(month >= 0);
                words[i].Show(month > 0);
                roomy[i] = false;
                if (month < 0) continue;
                marks[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(at, 0), new Vector2(6, 6));
                if (month == 0) continue;
                words[i].Text.text = Named(month);
                // in a small window too the months can be read: not under 13 px
                words[i].Text.fontSize = Mathf.Max(FrontierUi.Small, readable);
                float w = words[i].Fit(), first = i > 1 ? width * MonthOf(1) / Whole + 0.5f * w + 8 : 0;
                if (i == marks.Length - 1) last = 0.5f * w;
                bool room = at + 0.5f * w < free && (i == 1 || at - 0.5f * w > first);
                words[i].Show(roomy[i] = room);
                // upright the cross stands close behind the track: the last word ends before it
                float left = portrait ? Mathf.Min(at - 0.5f * w - 6, width + 8 - w) : at - 0.5f * w - 6;
                HudKit.PlaceTopLeft(words[i].Rect, x + left, y + 2, words[i].Rect.sizeDelta);
                words[i].Reach = portrait ? 6 : 0;
                spans[i] = new Vector2(left + 6, left + 6 + w);
                if (room) free = at - 0.5f * w - 8;
            }

            // a word where there is room for one, else a cross
            end.gameObject.SetActive(!portrait);
            close.Show(portrait);
            TextMeshProUGUI again = end.GetComponentInChildren<TextMeshProUGUI>(true);
            // clear of the last word, which stands half beyond the end of the track
            HudKit.PlaceTopLeft(end, x + width + Mathf.Max(34, last + 14), 9, new Vector2(HudKit.Measure(again, again.text).x + 26, 26));
            HudKit.PlaceTopLeft(close.Rect, x + width + 14, y - 15, new Vector2(34, 30));
            close.Reach = 8;
            foreach (Image c in cross) c.rectTransform.anchoredPosition = Vector2.zero;
            LayStill(portrait);
            listed = null;
            // a word can only be measured where it is shown
            if (Asks) LayOffers(portrait ? bottom + OverBeside : size.x < Narrow ? OverRow : foot + 6);
        }

        /// <summary>On the map: what is stopped, and the word that lets it run again, over all rows at the foot.</summary>
        void LayStill(bool portrait)
        {
            const float High = 44, Edge = 14, Rows = 124;
            if (ChainState.Shock == null) return;
            stands.text = ChainState.Story.Stands();
            Vector2 a = HudKit.Measure(stands, stands.text);
            RectTransform again = (RectTransform)still.Find("Again");
            TextMeshProUGUI word = again.GetComponentInChildren<TextMeshProUGUI>(true);
            float wide = HudKit.Measure(word, word.text).x + 26, tall = portrait ? 36 : 28;
            HudKit.PlaceTopLeft(stands.rectTransform, Edge, 0.5f * (High - a.y), a);
            HudKit.PlaceTopLeft(again, Edge + a.x + 16, 0.5f * (High - tall), new Vector2(wide, tall));
            still.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, portrait ? Mathf.Round(ChainRoot.Free.yMin * UiFactory.CanvasSize.y) : Rows), new Vector2(2 * Edge + a.x + 16 + wide - 6, High));
        }

        void LayOffers(float foot)
        {
            listed = ChainOffer.All;
            offered = listed.Count == 0 ? 0 : listed[0].GetHashCode();
            foreach (FrontierWord w in tries) Destroy(w.Rect.gameObject);
            bool upright = ScreenLayout.IsPortrait;
            ground.enabled = upright;
            tries = new FrontierWord[Tried(listed)];
            float wide = HudKit.Measure(question, question.text).x, down = Row + 1;
            if (upright)
            {
                LayOffersUpright(foot, wide);
                return;
            }

            HudKit.PlaceTopLeft(question.rectTransform, 6, 0, new Vector2(wide + 4, 22));
            for (int i = 0; i < tries.Length; i++, down += Row)
            {
                ChainOffer o = listed[i];
                tries[i] = new FrontierWord(offers, o.Name, o.Name, OfferSize, FrontierUi.Plain, o.Run) { Reach = 2 };
                wide = Mathf.Max(wide, tries[i].Place(6, down + 11) - 6);
            }

            // each of them can be pressed as far as the longest reaches
            foreach (FrontierWord w in tries)
            {
                w.Rect.sizeDelta = new Vector2(wide + 12, w.Rect.sizeDelta.y);
                w.Text.alignment = TextAlignmentOptions.Left;
                w.Text.rectTransform.Fill(6);
            }

            offers.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-HudKit.Margin, foot), new Vector2(wide + 12, down));
        }

        /// <summary>So many of them are offered: on a screen held upright, where they stand in one row, two.</summary>
        static int Tried(IReadOnlyList<ChainOffer> all) => ScreenLayout.IsPortrait ? Mathf.Min(2, all.Count) : all.Count;

        /// <summary>One row over "Look at one": the question and two of them beside it.</summary>
        void LayOffersUpright(float foot, float wide)
        {
            const float High = 30, Gap = 18;
            HudKit.PlaceTopLeft(question.rectTransform, 0, 0.5f * High - 11, new Vector2(wide + 4, 22));
            float x = wide + Gap;
            for (int i = 0; i < tries.Length; i++)
            {
                ChainOffer o = listed[i];
                tries[i] = new FrontierWord(offers, o.Name, o.Name, OfferSize, FrontierUi.Plain, o.Run) { Reach = 6 };
                x = tries[i].Place(x, 0.5f * High) + Gap;
            }

            offers.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot), new Vector2(x - Gap, High));
        }

        static void Line(Image image, float x, float w, float h) =>
            image.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(Mathf.Max(0, w), h));

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            bool stops = Here && Held, asks = Here && Asks;
            monthsFade.Show(stops);
            monthsFade.Tick(dt);
            offersFade.Show(asks);
            offersFade.Tick(dt);
            // the row on the tree and the line on the map are never there together
            // (what stopped the tree changes nothing in what is foretold: there the line would only lie over other words)
            bool away = ChainState.Net != null && Held && !ChainState.Returning && FrontierHud.Shown && FrontierMode.Now == Mode.Where && !FrontierWalk.Running && !GraphRoot.Instance.TourActive;
            stillFade.Show(away);
            stillFade.Tick(dt);
            if (!asks) ChainOffer.Pointed = null;
            if (away && (layoutVersion != ScreenLayout.Version || marked != ChainState.Story)) Layout();
            if (!stops && !asks) return;
            if (layoutVersion != ScreenLayout.Version || stops && marked != ChainState.Story || asks && (listed != ChainOffer.All || tries.Length != Tried(listed) || offered != listed[0].GetHashCode())) Layout();
            if (asks)
            {
                ChainOffer pointed = null;
                for (int i = 0; i < tries.Length; i++)
                {
                    tries[i].Tick(dt);
                    if (tries[i].Hovered) pointed = listed[i];
                }

                ChainOffer.Pointed = pointed;
                return;
            }

            float month = ChainState.Months, x = width * month / Whole;
            knob.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), knob.sizeDelta);
            Line(passed, 0, x, 2);
            int near = 0;
            for (int i = 0; i < marks.Length; i++)
            {
                if (MonthOf(i) >= 0 && month >= MonthOf(i) - 0.01f) near = i;
            }

            // between two marks the month itself stands under the knob, as the heading counts it
            int whole = Mathf.FloorToInt(month + 0.01f);
            bool between = whole >= 1 && month < Whole && Mathf.Abs(whole - MonthOf(near)) > 0.5f;
            Vector2 span = default;
            if (between)
            {
                if (whole != told)
                {
                    told = whole;
                    hand.Text.text = Named(whole);
                }

                hand.Text.fontSize = words[1].Text.fontSize;
                float w = hand.Fit(), left = Mathf.Min(x - 0.5f * w - 6, ScreenLayout.IsPortrait ? width + 8 - w : float.MaxValue);
                HudKit.PlaceTopLeft(hand.Rect, 72 + left, 14, hand.Rect.sizeDelta);
                span = new Vector2(left + 6, left + 6 + w);
            }

            hand.Show(between);
            hand.Tick(dt);

            // where nothing changes any more it stops by itself: the marks beyond are only for whoever drags on
            float ends = ChainState.Story.Ends;
            for (int i = 0; i < marks.Length; i++)
            {
                bool beyond = MonthOf(i) > ends + 0.01f;
                // the word of the month that is reached is there in any case: one that it would touch gives way to it
                if (!between) span = MonthOf(near) > 0 ? spans[near] : new Vector2(-1000, -1000);
                words[i].Show(MonthOf(i) > 0 && (!between && i == near || roomy[i] && !(spans[i].x < span.y + 8 && span.x < spans[i].y + 8)));
                words[i].Rest = !between && i == near ? FrontierUi.Bright : beyond ? Faint : FrontierUi.Quiet;
                words[i].Tick(dt);
                marks[i].color = beyond && i != near ? Faint : FrontierUi.Bright;
            }

            // on its way back it can be played once more, and no more be let go
            end.gameObject.SetActive(!ScreenLayout.IsPortrait && !ChainState.Returning);
            close.Show(ScreenLayout.IsPortrait && !ChainState.Returning);

            playImage.sprite = FrontierUi.Mark(ChainState.Running ? FrontierMark.Pause : FrontierMark.Play);
            play.Tick(dt);
            playImage.color = play.Text.color;
            close.Tick(dt);
            foreach (Image c in cross) c.color = close.Text.color;
        }
    }
}
