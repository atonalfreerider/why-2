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
    /// with the formulas and their names. It comes up from a little below its place; a finger can push it down and away.
    /// </summary>
    sealed class LawSheet
    {
        /// <summary>The law's card has the same: the two are never there at once.</summary>
        const int SortingOrder = 46;

        const float Pad = 18f, HeadHigh = 56f, FormulaScale = 0.375f, FormulaHigh = 46f, Rise = 48f, PushAway = 60f, SwitchRow = 32f;

        readonly Canvas canvas;
        readonly RectTransform panel, window, content;
        readonly ScrollRect scroll;
        readonly TextMeshProUGUI head;
        readonly UiFade fade;
        readonly Action close;
        readonly Vector3[] corners = new Vector3[4];
        float rise, pushed, held, foot, seen, long_;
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
            push.Moved = y => pushed = Mathf.Min(0, (y - held) / Mathf.Max(canvas.scaleFactor, 1e-3f));
            push.Ended = () =>
            {
                if (pushed < -PushAway) close();
                else pushed = 0;
            };

            // what says that it can be pushed
            Image grip = UiFactory.Panel(panel, "Grip", new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.9f), false);
            grip.pixelsPerUnitMultiplier = 4f;
            grip.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(46, 5));
            head = HudKit.Line(panel, "Head", "What rules here", 18, Color.white);
            HudKit.PlaceTopLeft(head.rectTransform, Pad, 22, new Vector2(300, 24));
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
            thumb = UiFactory.Rect(panel, "Thumb").gameObject.AddComponent<Image>();
            thumb.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.8f);
            thumb.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => Thumb());
            LabelSystem.KeepClear(panel);
            fade = new UiFade(panel.gameObject, 0, 7f, true);
        }

        public Transform Root => canvas.transform;

        public bool Covers(Rect r)
        {
            if (!fade.Shown) return false;
            panel.GetWorldCorners(corners);
            return r.Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y));
        }

        /// <summary>Writes the sheet for these laws: its foot so far from the foot of the screen, at most so high.</summary>
        public void Fill(IReadOnlyList<Law> laws, float foot, float most, Action<Law, bool> point)
        {
            this.foot = foot;
            panel.gameObject.SetActive(true);
            float width = UiFactory.CanvasSize.x - 16, room = most - HeadHigh;
            float y = Rows(laws, width, 0, point);
            // where they do not all fit, they are set closer: first the gaps, and then the tall formulas are drawn smaller
            for (int tight = 1; tight <= 2 && y + 4 > room; tight++) y = Rows(laws, width, tight, point);

            seen = Mathf.Min(y + 8, room);
            // under the map's heading stands the ruler's switch: the sheet covers it whole or ends well below it
            if (FrontierHud.Shown && y + 4 <= seen && room - seen < SwitchRow) seen = room;
            // and where they still do not, the window ends between two rules, never through one
            if (y + 4 > seen)
            {
                for (int i = ends.Count - 1; i >= 0; i--)
                {
                    if (ends[i] + 2 > room) continue;
                    seen = ends[i] + 2;
                    break;
                }
            }

            long_ = y + 4;
            panel.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot), new Vector2(width, HeadHigh + seen));
            HudKit.PlaceTopLeft(window, 1, HeadHigh, new Vector2(width - 2, seen - 2));
            HudKit.PlaceTopLeft(content, 0, 0, new Vector2(width - 2, long_));
            // a list that fits does not scroll: then a push anywhere on the sheet pushes the sheet
            scroll.enabled = long_ > seen;
            content.anchoredPosition = Vector2.zero;
            scroll.velocity = Vector2.zero;
            Thumb();
        }

        void Thumb()
        {
            thumb.enabled = long_ > seen;
            if (!thumb.enabled) return;
            float over = seen - 2, high = Mathf.Max(24, over * over / long_), along = Mathf.Clamp01(content.anchoredPosition.y / (long_ - over));
            HudKit.PlaceTopLeft(thumb.rectTransform, panel.sizeDelta.x - 7, HeadHigh + along * (over - high), new Vector2(4, high));
        }

        /// <summary>The rules one under another; returns their height.</summary>
        float Rows(IReadOnlyList<Law> laws, float width, int tight, Action<Law, bool> point)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject old = content.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }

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

        public void Tick(float dt, bool shown)
        {
            fade.Show(shown);
            fade.Tick(dt);
            if (!fade.Shown) return;
            rise = Mathf.MoveTowards(rise, shown ? 1 : 0, dt * 4);
            float k = 1 - (1 - rise) * (1 - rise);
            panel.anchoredPosition = new Vector2(0, foot - (1 - k) * Rise + pushed);
        }

        /// <summary>It is asked for anew: it comes from below again, wherever a push had left it.</summary>
        public void Open() => rise = pushed = 0;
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
