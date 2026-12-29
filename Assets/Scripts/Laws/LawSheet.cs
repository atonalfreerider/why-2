using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// "What rules here" on an upright screen, on the clock and in the present alike: a sheet from below, over what a card would lie over,
    /// with the formulas and their names. It comes up from a little below its place; a finger can push it down and away. A second one
    /// holds all laws of a time, one line each under the plain names of their times; on a wide screen that one is a glass sheet at the
    /// right edge, where a law's card stands.
    /// </summary>
    sealed class LawSheet
    {
        /// <summary>The law's card has the same: the two are never there at once.</summary>
        const int SortingOrder = 46;

        const float Pad = 18f, HeadHigh = 56f, FormulaScale = 0.375f, FormulaHigh = 46f, Rise = 48f, PushAway = 60f, SwitchRow = 32f, WayHigh = 52f;

        /// <summary>
        /// A line of the list of all, and one with the equation under the name; the soft end above and below it; a heading; its head with the
        /// words that tell how to read it; how wide a wide one is, so that most names stand on one line with their equation, and what it leaves
        /// at the foot and at the top.
        /// </summary>
        const float LineHigh = 40f, TwoHigh = 50f, Soft = 22f, TimeHigh = 34f, ListHead = 72f, ListWide = 500f, WideFoot = 102f, TopRoom = 70f;

        /// <summary>The letters of an equation in the list, and how small they may get where that lets it stand beside its name; in a small window
        /// they are larger, since a minus thinner than a pixel is not drawn.</summary>
        const float Letters = 13f, Small = 12f, LeastPixels = 11f;

        readonly Canvas canvas;
        readonly RectTransform panel, window, content, grip, way;
        readonly Button underWay;
        readonly TextMeshProUGUI underWords;
        Action onUnder;
        readonly LawFade upper, lower;
        readonly ScrollRect scroll;
        readonly TextMeshProUGUI head, reads, wayWords;
        readonly Image wayBar;
        readonly UiFade fade;
        readonly Action close;
        readonly Vector3[] corners = new Vector3[4];
        float rise, pushed, held, foot, aside, seen, long_, headHigh = HeadHigh;
        bool wide;
        /// <summary>To all rules of the time, from the foot of the short list.</summary>
        Action onward;
        /// <summary>Where one is in a list that is longer than its window.</summary>
        readonly Image thumb;
        /// <summary>Where each rule ends, from the head of the list.</summary>
        readonly List<float> ends = new List<float>(8);

        public LawSheet(Transform parent, Action close)
        {
            this.close = close;
            canvas = UiFactory.CreateCanvas("What rules here, upright", SortingOrder, parent);
            panel = HudKit.FramedPanel(canvas.transform, "Sheet", 1f, true);
            LawPush push = panel.gameObject.AddComponent<LawPush>();
            push.Began = y => held = y;
            // (at the edge of a wide screen there is nowhere to push it to)
            push.Moved = y => pushed = wide ? 0 : Mathf.Min(0, (y - held) / Mathf.Max(canvas.scaleFactor, 1e-3f));
            push.Ended = () =>
            {
                if (pushed < -PushAway) close();
                else pushed = 0;
            };

            // what says that it can be pushed
            Image handle = UiFactory.Panel(panel, "Grip", new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.9f), false);
            handle.pixelsPerUnitMultiplier = 4f;
            grip = handle.rectTransform;
            grip.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(46, 5));
            head = HudKit.Line(panel, "Head", "What rules here", 18, Color.white);
            HudKit.PlaceTopLeft(head.rectTransform, Pad, 22, new Vector2(300, 24));
            reads = HudKit.Line(panel, "How to read it", "The whiter, the better proven. A stroke marks what rules here.", 14, new Color(0.66f, 0.69f, 0.76f));
            HudKit.PlaceTopLeft(reads.rectTransform, Pad, 47, new Vector2(420, 19));
            Button x = HudKit.Button(panel, "Close", "\u00D7", 20, close);
            ((RectTransform)x.transform).Place(Vector2.one, Vector2.one, new Vector2(-10, -12), new Vector2(34, 34));

            window = UiFactory.Rect(panel, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move it between its rows too
            content = UiFactory.Rect(window, "Content");
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            upper = Fade("Soft above", true);
            lower = Fade("Soft below", false);
            thumb = UiFactory.Rect(panel, "Thumb").gameObject.AddComponent<Image>();
            thumb.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.8f);
            thumb.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => Ends());

            // the way on to all rules of the time: at the foot, whatever is scrolled over it
            wayBar = UiFactory.Rect(panel, "Bar").gameObject.AddComponent<Image>();
            wayBar.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.45f);
            wayBar.raycastTarget = false;
            Button all = LawUi.Bare(panel, "All", () => onward?.Invoke());
            way = (RectTransform)all.transform;
            underWay = LawUi.UnderItAll(panel, 15, () => onUnder?.Invoke(), out underWords);
            wayWords = all.GetComponentInChildren<TextMeshProUGUI>();
            wayWords.fontSize = 16;
            wayWords.color = new Color(0.8f, 0.83f, 0.9f);
            LabelSystem.KeepClear(panel);
            fade = new UiFade(panel.gameObject, 0, 7f, true);
        }

        /// <summary>How much of it is there to see.</summary>
        public float Light => fade.Alpha;

        /// <summary>A soft end: what scrolls goes out into the sheet's own dark.</summary>
        LawFade Fade(string name, bool top)
        {
            LawFade f = UiFactory.Rect(panel, name).gameObject.AddComponent<LawFade>();
            f.Top = top;
            f.color = panel.GetChild(0).GetComponent<Image>().color;
            f.raycastTarget = false;
            return f;
        }

        public bool Covers(Rect r)
        {
            if (!fade.Shown) return false;
            panel.GetWorldCorners(corners);
            return r.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }

        /// <summary>
        /// Writes the sheet for these laws: its foot so far from the foot of the screen, at most so high; at its foot the way on, if there is one.
        /// </summary>
        public void Fill(IReadOnlyList<Law> laws, float foot, float most, Action<Law, bool> point, (string words, Action open) more = default, Action underAll = null)
        {
            this.foot = foot;
            wide = false;
            aside = 0;
            headHigh = HeadHigh;
            grip.gameObject.SetActive(true);
            head.text = "What rules here";
            onward = more.open;
            float ways = more.words != null ? WayHigh : 0, width = UiFactory.CanvasSize.x - 16;
            onUnder = underAll;
            underWay.gameObject.SetActive(underAll != null);
            float last = underAll != null ? Mathf.Ceil(HudKit.Measure(underWords, underWords.text, width - 2 * Pad - 16).y) + 18 : 0, room = most - HeadHigh - ways - last;
            float y = Rows(laws, width, 0, point);
            // where they do not all fit, they are set closer: first the gaps, and then the tall formulas are drawn smaller
            for (int tight = 1; tight <= 2 && y + 4 > room; tight++) y = Rows(laws, width, tight, point);

            seen = Mathf.Min(y + 8, room);
            // under the map's heading stands the ruler's switch: the sheet covers it whole or ends well below it
            if (FrontierHud.Shown && y + 4 <= seen && room - seen < SwitchRow) seen = room;
            // and where they still do not, the window ends a little under a rule: what follows goes out in the dark and says that there is more
            if (y + 4 > seen)
            {
                for (int i = ends.Count - 1; i >= 0; i--)
                {
                    if (ends[i] + Soft > room) continue;
                    seen = ends[i] + Soft;
                    break;
                }
            }

            long_ = y + 4;
            Stand(0.5f, width, ways + last);
            if (last > 0) HudKit.PlaceTopLeft((RectTransform)underWay.transform, Pad - 8, HeadHigh + seen + ways + 4, new Vector2(width - 2 * Pad + 16, last - 8));
            wayBar.gameObject.SetActive(ways > 0);
            way.gameObject.SetActive(ways > 0);
            if (ways > 0)
            {
                wayWords.text = more.words;
                HudKit.PlaceTopLeft(wayBar.rectTransform, Pad, HeadHigh + seen, new Vector2(width - 2 * Pad, 1.5f));
                HudKit.PlaceTopLeft(way, Pad, HeadHigh + seen + 4, new Vector2(width - 2 * Pad, 44));
            }

            content.anchoredPosition = Vector2.zero;
            Ends();
        }

        /// <summary>Puts the panel, its window and what the window moves over in their places, with so much more under the window.</summary>
        void Stand(float x, float width, float under)
        {
            reads.gameObject.SetActive(headHigh > HeadHigh);
            panel.Place(new Vector2(x, 0), new Vector2(x, 0), new Vector2(aside, foot), new Vector2(width, headHigh + seen + under));
            HudKit.PlaceTopLeft(window, 1, headHigh, new Vector2(width - 2, seen - 2));
            HudKit.PlaceTopLeft(content, 0, 0, new Vector2(width - 2, long_));
            HudKit.PlaceTopLeft(upper.rectTransform, 1, headHigh, new Vector2(width - 2, Soft));
            HudKit.PlaceTopLeft(lower.rectTransform, 1, headHigh + seen - 2 - Soft, new Vector2(width - 2, Soft));
            // a list that fits does not scroll: then a push anywhere on the sheet pushes the sheet
            scroll.enabled = long_ > seen;
            scroll.velocity = Vector2.zero;
        }

        /// <summary>A soft end where there is more, and where one is in it.</summary>
        void Ends()
        {
            float over = seen - 2, at = content.anchoredPosition.y, left = long_ - over - at;
            bool longer = long_ > seen;
            upper.enabled = longer && at > 1;
            lower.enabled = longer && left > 1;
            thumb.enabled = longer;
            if (!longer) return;
            float high = Mathf.Max(24, over * over / long_);
            HudKit.PlaceTopLeft(thumb.rectTransform, panel.sizeDelta.x - 7, headHigh + Mathf.Clamp01(at / (long_ - over)) * (over - high), new Vector2(4, high));
        }

        /// <summary>The rules one under another; returns their height.</summary>
        float Rows(IReadOnlyList<Law> laws, float width, int tight, Action<Law, bool> point)
        {
            Empty();
            ends.Clear();
            float inner = width - 2 * Pad, y = 0;
            foreach (Law l in laws)
            {
                Law law = l;
                Image bar = UiFactory.Rect(content, "Bar").gameObject.AddComponent<Image>();
                bar.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f);
                bar.raycastTarget = false;
                HudKit.PlaceTopLeft(bar.rectTransform, Pad, y, new Vector2(inner, 1.5f));

                Button row = LawUi.Bare(content, "Rule", () => LawDesk.Show(law));
                row.transition = Selectable.Transition.None;
                Image ground = (Image)row.targetGraphic;
                RectTransform r = (RectTransform)row.transform;
                Image dot = UiFactory.Panel(r, "Dot", LawUi.White(law.Grade), false);
                dot.pixelsPerUnitMultiplier = 3.4f;
                TextMeshProUGUI name = HudKit.Line(r, "Name", LawUi.Rich(law.name) + "\u00A0\u203A", 17, new Color(0.93f, 0.94f, 0.97f));
                name.textWrappingMode = TextWrappingModes.Normal;
                float h = HudKit.Measure(name, name.text, inner - 18).y, under = tight > 0 ? 5 : 10;
                HudKit.PlaceTopLeft(dot.rectTransform, 8, under + 6, new Vector2(10, 10));
                HudKit.PlaceTopLeft(name.rectTransform, 26, under, new Vector2(inner - 18, h));
                under += h + (tight > 0 ? 3 : 8);

                RawImage formula = LawUi.Formula(r, "Formula");
                LawUi.Write(formula, law);
                Vector2 size = LawUi.Sized(law.formula, inner - 18, tight > 1 ? 38 : FormulaHigh, FormulaScale);
                HudKit.PlaceTopLeft(formula.rectTransform, 26, under, size);
                under += size.y + (tight > 0 ? 2 : 6);

                TextMeshProUGUI grade = HudKit.Line(r, "Grade", law.GradeWords, 14, new Color(0.66f, 0.69f, 0.76f));
                HudKit.PlaceTopLeft(grade.rectTransform, 26, under, new Vector2(inner - 18, 19));
                under += 19 + (tight > 0 ? 3 : 8);
                HudKit.PlaceTopLeft(r, Pad - 8, y + 2, new Vector2(inner + 16, under));
                LawUi.Hover(r.gameObject, on =>
                {
                    ground.color = new Color(1, 1, 1, on ? 0.035f : 0.004f);
                    point(law, on);
                });
                y += under + (tight > 0 ? 2 : 4);
                ends.Add(y);
            }

            return y;
        }

        void Empty()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject old = content.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }

            panel.gameObject.SetActive(true);
        }

        /// <summary>
        /// Writes all laws of the times of a view: under each time's plain name one line for each law, its name at the left, its short
        /// equation at the right, as white as it is proven; those of the view's own list have a small cut mark. Wide, it stands at
        /// the right edge from under the buttons down to the line of time; upright its foot and height are given.
        /// </summary>
        public void FillAll(List<(LawEra era, List<Law> laws)> times, IReadOnlyList<Law> own, float under, float most, Action<Law, bool> point, Action<Law> open)
        {
            wide = !ScreenLayout.IsPortrait;
            Vector2 screen = UiFactory.CanvasSize;
            foot = wide ? WideFoot : under;
            aside = wide ? -HudKit.Margin : 0;
            headHigh = ListHead;
            float kept = content.anchoredPosition.y;
            Empty();
            int count = 0;
            foreach ((LawEra _, List<Law> laws) in times) count += laws.Count;
            head.text = "All " + count + " rules of this time";
            float width = wide ? ListWide : screen.x - 16, inner = width - 2 * Pad, y = Soft - 14;
            foreach ((LawEra era, List<Law> laws) in times)
            {
                TextMeshProUGUI time = HudKit.Line(content, "Time", era.name, 17, Color.white);
                time.overflowMode = TextOverflowModes.Ellipsis;
                HudKit.PlaceTopLeft(time.rectTransform, Pad, y + 6, new Vector2(inner, 22));
                Image bar = UiFactory.Rect(content, "Bar").gameObject.AddComponent<Image>();
                bar.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.45f);
                bar.raycastTarget = false;
                HudKit.PlaceTopLeft(bar.rectTransform, Pad, y + TimeHigh - 3, new Vector2(inner, 1.5f));
                y += TimeHigh;
                foreach (Law l in laws)
                {
                    bool ours = false;
                    for (int i = 0; i < own.Count && !ours; i++) ours = own[i] == l;
                    y += Line(l, ours, y, inner, point, open);
                }

                y += 12;
            }

            y += Soft;
            // in the present a row of small words stands right under the heading: a list that scrolls anyway leaves it free
            float high = wide ? screen.y - WideFoot - TopRoom : FrontierHud.Shown ? most - SwitchRow : most;
            seen = wide ? high - ListHead : Mathf.Min(y, high - ListHead);
            long_ = y;
            grip.gameObject.SetActive(!wide);
            wayBar.gameObject.SetActive(false);
            way.gameObject.SetActive(false);
            underWay.gameObject.SetActive(false);
            Stand(wide ? 1 : 0.5f, width, 0);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(kept, 0, Mathf.Max(0, y - seen + 2)));
            Ends();
        }

        /// <summary>One law in one line, its equation beside its name where there is room for it whole, else under it: wide while it is pointed at,
        /// upright, where nothing can be pointed at, always, with air before the next name; returns its height.</summary>
        float Line(Law law, bool ours, float y, float inner, Action<Law, bool> point, Action<Law> open)
        {
            Button row = LawUi.Bare(content, "Law", () => open(law));
            row.transition = Selectable.Transition.None;
            Image ground = (Image)row.targetGraphic;
            // all but clear until it is pointed at: a list, not a stack of cards
            ground.color = new Color(1, 1, 1, 0);
            RectTransform r = (RectTransform)row.transform;
            if (ours)
            {
                Image mark = UiFactory.Rect(r, "Mark").gameObject.AddComponent<Image>();
                mark.color = Color.white;
                mark.raycastTarget = false;
                mark.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3, 0), new Vector2(3.5f, 18));
                mark.rectTransform.localRotation = Quaternion.Euler(0, 0, -18);
            }

            Color ink = LawUi.Ink(law.Grade);
            TextMeshProUGUI name = HudKit.Line(r, "Name", LawUi.Rich(law.name), 15, ink);
            name.overflowMode = TextOverflowModes.Ellipsis;
            // on the name's own line of writing, whether it has raised signs or not, and in a room high enough for them: a lower one would cut it short
            float letters = Mathf.Max(Letters, LeastPixels / UiFactory.CanvasScale);
            TextMeshProUGUI short_ = HudKit.Line(r, "Equation", LawUi.Rich(law.line), letters, ink, FontStyles.Normal, TextAlignmentOptions.BaselineLeft);
            short_.overflowMode = TextOverflowModes.Ellipsis;
            float room = inner - 6, named = Mathf.Min(HudKit.Measure(name, name.text).x + 2, room), written = HudKit.Measure(short_, short_.text).x + 2;
            // where a unit is more than a pixel, one that is a little too long is written a little smaller (3 and 4: what measuring rounds up)
            float fit = letters * (room - 14 - named - 4) / (written - 3);
            if (fit < letters && fit >= Mathf.Max(Small, Letters / UiFactory.CanvasScale))
            {
                short_.fontSize = fit;
                written = HudKit.Measure(short_, short_.text).x + 2;
            }

            bool beside = named + written + 14 <= room, under = !beside && !wide;
            float high = under ? TwoHigh : LineHigh;
            written = Mathf.Min(written, room);
            HudKit.PlaceTopLeft(r, Pad - 8, y, new Vector2(inner + 16, high));
            HudKit.PlaceTopLeft(name.rectTransform, 12, under ? 6 : 10, new Vector2(named, 20));
            HudKit.PlaceTopLeft(short_.rectTransform, beside ? 8 + inner - written : 12, beside ? 4 : under ? 17 : 13, new Vector2(written, LineHigh));
            short_.enabled = beside || under;

            LawUi.Hover(r.gameObject, on =>
            {
                ground.color = new Color(1, 1, 1, on ? 0.1f : 0);
                name.color = short_.color = on ? Color.white : ink;
                if (!beside && !under)
                {
                    short_.enabled = on;
                    name.rectTransform.anchoredPosition = new Vector2(12, on ? -1 : -10);
                }

                point(law, on);
            });
            return high;
        }

        public void Tick(float dt, bool shown)
        {
            fade.Show(shown);
            fade.Tick(dt);
            if (!fade.Shown) return;
            rise = Mathf.MoveTowards(rise, shown ? 1 : 0, dt * 4);
            float k = 1 - (1 - rise) * (1 - rise);
            panel.anchoredPosition = new Vector2(aside, foot - (1 - k) * Rise + pushed);
        }

        /// <summary>It is asked for anew: it comes from below again, wherever a push had left it.</summary>
        public void Open() => rise = pushed = 0;

        /// <summary>To the top of what it holds.</summary>
        public void ToTop() => content.anchoredPosition = Vector2.zero;
    }

    /// <summary>A soft end of a list: the sheet's dark, whole at the edge and gone a little inside it.</summary>
    sealed class LawFade : MaskableGraphic
    {
        public bool Top;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Color32 full = color, gone = new Color(color.r, color.g, color.b, 0);
            vh.AddVert(new Vector2(r.xMin, r.yMin), Top ? gone : full, default);
            vh.AddVert(new Vector2(r.xMin, r.yMax), Top ? full : gone, default);
            vh.AddVert(new Vector2(r.xMax, r.yMax), Top ? full : gone, default);
            vh.AddVert(new Vector2(r.xMax, r.yMin), Top ? gone : full, default);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }

    /// <summary>Tells how far a finger pushes the sheet, wherever on it the finger came down, and when it lets go.</summary>
    sealed class LawPush : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<float> Began, Moved;
        public Action Ended;

        public void OnBeginDrag(PointerEventData e) => Began?.Invoke(e.pressPosition.y);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position.y);
        public void OnEndDrag(PointerEventData e) => Ended?.Invoke();
    }
}
