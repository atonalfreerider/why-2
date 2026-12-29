using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// On a law's card: how it did when the clock was set back (Tools/laws/clock). One sentence, then the old clocks it spoke in, the nearest
    /// first, each with how far it missed where the best simple guess missed by a hundred, and each a way to that clock. Every word and number
    /// is written by Tools/laws/export.py.
    /// </summary>
    internal static class LawOldClocks
    {
        /// <summary>So many stand there before one asks for all; how long the track of a miss is, whose middle is the simple guess; the room of its number.</summary>
        const int Few = 3;

        const float Track = 84f, Number = 36f;

        static readonly Color Quietly = new Color(0.66f, 0.69f, 0.76f), Plainly = new Color(0.86f, 0.88f, 0.92f);
        static readonly Color Even = new Color(0.72f, 0.72f, 0.74f), Worse = new Color(0.52f, 0.52f, 0.54f);
        static readonly List<LawClock> shown = new List<LawClock>();

        /// <summary>Writes the section at this height of the card and returns the height under it. During the guided tour the rows only tell: a way
        /// to another place would end it.</summary>
        public static float Write(RectTransform card, Law law, float x, float y, float wide, bool all, Action more)
        {
            LawClocks c = law.clocks;
            if (c == null || c.rows.Length == 0) return y;
            Line(card, x, y - 8, wide, 2, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.28f));
            y += 4;
            y += Words(card, "Clocks", "With the clock set back", 15, Quietly, x, y, wide) + 5;
            y += Words(card, "Did", c.says, 16, Plainly, x, y, wide) + 9;

            shown.Clear();
            bool fold = c.rows.Length > Few;
            for (int i = 0; i < c.rows.Length; i++)
            {
                // the two nearest, and the one it missed by most
                if (all || !fold || i < Few - 1 || i == c.rows.Length - 1) shown.Add(c.rows[i]);
            }

            bool leads = GraphRoot.Instance == null || !GraphRoot.Instance.TourActive;
            float names = wide - Track - Number - 20;
            foreach (LawClock r in shown)
            {
                LawClock to = r;
                RectTransform row = leads ? (RectTransform)LawUi.Bare(card, "Clock", () => Open(to)).transform : UiFactory.Rect(card, "Clock");
                TextMeshProUGUI name = HudKit.Line(row, "Name", r.name, 15, Plainly);
                name.textWrappingMode = TextWrappingModes.Normal;
                float h = HudKit.Measure(name, r.name, names).y, middle = 4 + 0.5f * h;
                HudKit.PlaceTopLeft(row, x - 6, y, new Vector2(wide + 12, h + 8));
                HudKit.PlaceTopLeft(name.rectTransform, 6, 4, new Vector2(names, h));
                // nearer than the simple guess white, as near light grey, farther dark grey
                Color hue = r.how < 0 ? Color.white : r.how == 0 ? Even : Worse;
                float from = 6 + names + 10;
                Line(row, from, middle - 1, Track, 2, new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.30f));
                Line(row, from, middle - 2.5f, Mathf.Max(2, Track * Mathf.Min(r.miss, 200) / 200f), 5, hue);
                Line(row, from + 0.5f * Track - 1, middle - 7, 2, 14, Color.white);
                TextMeshProUGUI n = HudKit.Line(row, "Miss", r.miss.ToString(System.Globalization.CultureInfo.InvariantCulture), 15, hue, FontStyles.Normal, TextAlignmentOptions.TopRight);
                HudKit.PlaceTopLeft(n.rectTransform, 6 + wide - Number, middle - 9, new Vector2(Number, 18));
                if (leads) LawUi.Hover(row.gameObject, on => name.color = on ? Color.white : Plainly);
                y += h + 8;
            }

            y += 5;
            y += Words(card, "Reads", "How far it missed. The mark is the simple guess: 100.", 14, Quietly, x, y, wide) + 4;
            if (fold)
            {
                string words = all ? "Fewer" : "All " + c.rows.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " clocks\u00A0\u203A";
                Button b = LawUi.Bare(card, "All clocks", more);
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                t.text = words;
                t.fontSize = 15;
                t.color = Quietly;
                t.alignment = TextAlignmentOptions.Left;
                t.rectTransform.Fill(6, 0, 6, 0);
                Vector2 need = HudKit.Measure(t, words);
                HudKit.PlaceTopLeft((RectTransform)b.transform, x - 6, y - 2, new Vector2(need.x + 14, need.y + 6));
                LawUi.Hover(b.gameObject, on => t.color = on ? Color.white : Quietly);
                y += need.y + 6;
            }

            return y + 16;
        }

        /// <summary>To that old clock, from wherever one is.</summary>
        static void Open(LawClock r)
        {
            LawDesk.Show(null);
            // (a card that stood open as the tour began)
            if (GraphRoot.Instance != null && GraphRoot.Instance.TourActive) Director.DirectorMode.Current?.ExitTour();
            HudViews.Lead("clocks", () => LawDesk.OpenClock?.Invoke(r.clock));
        }

        static float Words(RectTransform card, string name, string words, float size, Color color, float x, float y, float wide)
        {
            TextMeshProUGUI t = UiFactory.Text(card, name, words, size, color);
            float h = HudKit.Measure(t, words, wide).y;
            HudKit.PlaceTopLeft(t.rectTransform, x, y, new Vector2(wide, h));
            return h;
        }

        static void Line(RectTransform on, float x, float y, float w, float h, Color color)
        {
            Image line = UiFactory.Rect(on, "Bar").gameObject.AddComponent<Image>();
            line.color = color;
            line.raycastTarget = false;
            HudKit.PlaceTopLeft(line.rectTransform, x, y, new Vector2(w, h));
        }
    }
}
