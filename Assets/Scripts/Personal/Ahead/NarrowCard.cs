using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// The card of one narrow place, in the look and at the place of the other cards of these pictures (<see cref="LifeCard"/>): its name, how
    /// long it stays narrow, what it is, what it is worth, then the test in three rows; "More" unfolds the rest, and it scrolls where it must.
    /// </summary>
    sealed class NarrowCard
    {
        const float Wide = LifeCard.Wide, Pad = LifeCard.Pad, Column = 76;

        readonly RectTransform panel, view, inside;
        readonly ScrollRect scroll;
        readonly CanvasGroup group;
        readonly Image accent, below;
        readonly TextMeshProUGUI title, word, text, worth, rows;
        readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3], values = new TextMeshProUGUI[3];
        readonly FrontierWord more, close;
        AheadBook.Place place;
        bool reach, open, unfolded;
        float shown, height, high, top;
        Vector2 canvas;
        readonly Action resized;

        /// <param name="shut">Its cross was pressed.</param>
        /// <param name="resized">It takes more or less room than before: the names round it look for their places again.</param>
        public NarrowCard(RectTransform parent, Action shut, Action resized)
        {
            this.resized = resized;
            panel = FrontierUi.Glass(parent, "Card");
            group = panel.gameObject.AddComponent<CanvasGroup>();
            view = UiFactory.Rect(panel, "View").Fill(1, 1, 1, 1);
            view.gameObject.AddComponent<RectMask2D>();
            inside = UiFactory.Rect(view, "Inside");
            inside.anchorMin = new Vector2(0, 1);
            inside.anchorMax = new Vector2(1, 1);
            inside.pivot = new Vector2(0, 1);
            scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = inside;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40;
            scroll.inertia = false;
            accent = UiFactory.Rect(inside, "Accent").gameObject.AddComponent<Image>();
            accent.raycastTarget = false;
            title = Text("Title", LifeCard.TitleSize, FrontierUi.Bright);
            word = Text("Word", FrontierUi.Small + 1, FrontierUi.Quiet);
            text = Text("Text", 16, FrontierUi.Plain);
            worth = Text("Worth", 16, new Color(0.62f, 0.78f, 1f));
            string[] heads = { "Test", "Costs", "Stop if" };
            for (int i = 0; i < 3; i++)
            {
                labels[i] = Text(heads[i], FrontierUi.Small + 1, FrontierUi.Quiet);
                labels[i].text = heads[i];
                values[i] = Text(heads[i] + " value", 16, FrontierUi.Bright);
            }

            more = new FrontierWord(inside, "More", "More", 16, FrontierUi.Quiet, () => Unfold(!unfolded));
            rows = Text("Rows", 15, FrontierUi.Plain);
            rows.lineSpacing = 4;
            close = new FrontierWord(panel, "Close", "\u00D7", 22, FrontierUi.Quiet, shut);
            Image shade = FrontierUi.FootShade(panel);
            below = shade;
            below.rectTransform.anchorMin = Vector2.zero;
            below.rectTransform.anchorMax = new Vector2(1, 0);
            below.rectTransform.pivot = new Vector2(0.5f, 0);
            below.rectTransform.offsetMin = new Vector2(2, 2);
            below.rectTransform.offsetMax = new Vector2(-2, 56);
            below.color = new Color(0.02f, 0.022f, 0.03f, 1);
            panel.gameObject.SetActive(false);
        }

        TextMeshProUGUI Text(string name, float size, Color color) => UiFactory.Text(inside, name, "", size, color);

        public bool Shows => open;

        public void Open(AheadBook.Place p, bool within)
        {
            place = p;
            reach = within;
            open = true;
            unfolded = false;
            panel.gameObject.SetActive(true);
            group.alpha = shown;
            canvas = Vector2.zero;
        }

        public void Close()
        {
            open = false;
        }

        /// <summary>Gone at once, with its picture.</summary>
        public void Drop()
        {
            open = false;
            shown = 0;
            panel.gameObject.SetActive(false);
        }

        public void Unfold(bool on)
        {
            unfolded = on;
            canvas = Vector2.zero;
            resized();
        }

        /// <summary>The room it takes, canvas units from the lower left: no word of the picture stands there.</summary>
        public Rect Covers(Vector2 size)
        {
            if (size != canvas) Build(size);
            Vector2 at = Stands(size);
            return new Rect(at.x, at.y, Width(size), height);
        }

        static float Width(Vector2 size) => size.y > size.x ? size.x - 2 * HudKit.PortraitMargin : Wide;

        Vector2 Stands(Vector2 size) =>
            size.y > size.x ? new Vector2(HudKit.PortraitMargin, LifeFrame.SheetFoot) : new Vector2(HudKit.Margin, size.y - LifeFrame.CardTop - height);

        float Put(TextMeshProUGUI t, string s, float x, float y, float width)
        {
            bool on = !string.IsNullOrEmpty(s);
            t.gameObject.SetActive(on);
            if (!on) return 0;
            t.text = s;
            float h = Mathf.Ceil(t.GetPreferredValues(s, width, 0).y);
            HudKit.PlaceTopLeft(t.rectTransform, x, y, new Vector2(width, h));
            return h;
        }

        void Build(Vector2 size)
        {
            canvas = size;
            top = LifeFrame.CardTop;
            if (place == null) return;
            float extra = LifeBits.Extra;
            word.fontSize = FrontierUi.Small + 1 + extra;
            text.fontSize = worth.fontSize = LifeCard.TextSize + extra;
            rows.fontSize = FrontierUi.Small + 1 + extra;
            for (int i = 0; i < 3; i++)
            {
                labels[i].fontSize = FrontierUi.Small + 1 + extra;
                values[i].fontSize = LifeCard.TextSize + extra;
            }
            bool tall = size.y > size.x;
            float width = Width(size), inner = width - 2 * Pad;
            float y = Pad - 2;
            accent.color = reach ? new Color(0.30f, 0.56f, 1f) : new Color(0.55f, 0.66f, 0.85f);
            HudKit.PlaceTopLeft(accent.rectTransform, Pad, 0, new Vector2(34, 3));
            y += Put(title, place.name, Pad, y, inner - 26) + 2;
            // a place that others hold says who holds it
            y += Put(word, reach || string.IsNullOrEmpty(place.how) ? place.word : place.word + " · " + place.how, Pad, y, inner) + 10;
            y += Put(text, place.text, Pad, y, inner);
            if (!string.IsNullOrEmpty(place.worth)) y += 10 + Put(worth, place.worth, Pad, y + 10, inner);
            else worth.gameObject.SetActive(false);

            AheadBook.Test test = place.test;
            y += test != null ? 16 : 0;
            for (int i = 0; i < 3; i++)
            {
                string s = test == null ? "" : i == 0 ? test.what : i == 1 ? test.cost : test.stop;
                bool on = !string.IsNullOrEmpty(s);
                labels[i].gameObject.SetActive(on);
                if (on) HudKit.PlaceTopLeft(labels[i].rectTransform, Pad, y + 1, new Vector2(Column + extra * 3 - 6, 22 + extra));
                float h = Put(values[i], s, Pad + Column + extra * 3, y, inner - Column - extra * 3);
                if (on) y += h + 6;
            }

            bool has = place.rows != null && place.rows.Length > 0;
            more.Rect.gameObject.SetActive(has);
            if (has)
            {
                more.Text.text = unfolded ? "Less" : "More";
                float wide = more.Fit();
                more.Rect.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(Pad - 6, -(y + 8)), new Vector2(wide + 12, 28));
                y += 36;
            }

            string all = "";
            if (has && unfolded)
            {
                var list = new List<string>();
                string quiet = "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + "><size=14>";
                foreach (AheadBook.Row r in place.rows) list.Add(quiet + r.k + "</size></color>\n" + string.Join("\n", r.v));
                all = string.Join("\n<size=8>\n</size>", list);
            }

            y += has && unfolded ? 4 : 0;
            y += Put(rows, all, Pad, y, inner);
            y += Pad;
            high = y;
            float most = tall ? size.y * 0.44f : size.y - top - 150;
            height = Mathf.Min(high, most);
            inside.sizeDelta = new Vector2(0, high);
            if (!unfolded) inside.anchoredPosition = Vector2.zero;
            close.Fit();
            close.Rect.Place(Vector2.one, Vector2.one, new Vector2(-8, -9), new Vector2(32, 32));
            below.transform.SetAsLastSibling();
            close.Rect.SetAsLastSibling();
        }

        public void Tick(float dt, Vector2 size)
        {
            float to = open ? 1 : 0;
            if (!open && shown <= 0) return;
            if (size != canvas || top != LifeFrame.CardTop) Build(size);
            shown = Mathf.MoveTowards(shown, to, dt * 6);
            if (shown <= 0)
            {
                panel.gameObject.SetActive(false);
                return;
            }

            group.alpha = shown;
            group.blocksRaycasts = group.interactable = open;
            Vector2 at = Stands(size);
            panel.Place(Vector2.zero, Vector2.zero, at, new Vector2(Width(size), height));
            more.Tick(dt);
            close.Tick(dt);
            bool further = high > height + 1 && inside.anchoredPosition.y < high - height - 4;
            if (below.enabled != further) below.enabled = further;
        }
    }
}
