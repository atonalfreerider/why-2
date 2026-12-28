using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The pieces a card of "Six months" or of "What holds" is laid out with: text, words that lead on, stones and bars. They are made when they
    /// are first needed and used again for the next one that is shown.
    /// </summary>
    internal abstract class CardSheet : ICardPart
    {
        // what is thin lies under the stones
        protected RectTransform box, thin, thick;
        readonly List<TextMeshProUGUI> texts = new List<TextMeshProUGUI>();
        readonly List<FrontierWord> links = new List<FrontierWord>();
        readonly List<Image> stones = new List<Image>(), bars = new List<Image>();
        int text, link, stone, bar;

        /// <summary>Its width on a wide screen's card.</summary>
        public virtual float Wide => 420;

        public abstract float Build(RectTransform card, float x, float y, float width);

        /// <summary>An empty sheet on this card.</summary>
        protected void Begin(RectTransform on, string name)
        {
            if (box == null)
            {
                box = UiFactory.Rect(on, name);
                thin = UiFactory.Rect(box, "Thin").Fill();
                thick = UiFactory.Rect(box, "Stones").Fill();
            }

            if (box.parent != on) box.SetParent(on, false);
            box.gameObject.SetActive(true);
            text = link = stone = bar = 0;
            foreach (TextMeshProUGUI t in texts) t.gameObject.SetActive(false);
            foreach (FrontierWord w in links) w.Rect.gameObject.SetActive(false);
            foreach (Image i in stones) i.gameObject.SetActive(false);
            foreach (Image i in bars) i.gameObject.SetActive(false);
        }

        protected TextMeshProUGUI Text(string says, float size, Color color, bool bold = false)
        {
            if (text == texts.Count) texts.Add(SaidRail.Words(box, "Text", size, color));
            TextMeshProUGUI t = texts[text++];
            t.gameObject.SetActive(true);
            t.fontSize = size;
            t.color = color;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.text = says;
            return t;
        }

        /// <summary>A line or a few of text; returns how far down it reaches.</summary>
        protected float Put(string says, float size, Color color, float y, float width, float x = 0, bool bold = false)
        {
            if (string.IsNullOrEmpty(says)) return y;
            TextMeshProUGUI t = Text(says, size, color, bold);
            Vector2 whole = FrontierUi.Balanced(t, width - x);
            HudKit.PlaceTopLeft(t.rectTransform, x, y, whole);
            return y + whole.y;
        }

        /// <summary>Words that lead on.</summary>
        protected float Link(string says, float size, Color color, float y, float width, Action act, float x = 0)
        {
            if (link == links.Count)
            {
                FrontierWord made = new FrontierWord(box, "Link", "Link", size, color, null);
                FrontierUi.Bare(made.Text);
                links.Add(made);
            }

            FrontierWord w = links[link++];
            w.Rect.gameObject.SetActive(true);
            w.Text.textWrappingMode = TextWrappingModes.Normal;
            w.Text.alignment = TextAlignmentOptions.TopLeft;
            w.Text.fontSize = size;
            w.Text.text = says;
            w.Text.color = w.Rest = color;
            w.Act = act;
            w.Reach = 2;
            Vector2 whole = FrontierUi.Balanced(w.Text, width - x);
            HudKit.PlaceTopLeft(w.Rect, x, y, whole);
            return y + whole.y;
        }

        /// <summary>A square on its corner, with its middle there.</summary>
        protected void Stone(float x, float y, float size, Color color, float turn = 45, bool hollow = false)
        {
            if (stone == stones.Count) stones.Add(SaidRail.Diamond(thick, "Stone", color));
            Image i = stones[stone++];
            i.gameObject.SetActive(true);
            i.color = color;
            RectTransform r = i.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(size, size);
            r.localRotation = Quaternion.Euler(0, 0, turn);
            if (hollow) Stone(x, y, size - 4.5f, new Color(0.075f, 0.075f, 0.082f));
        }

        protected void Bar(float x, float y, float wide, float high, Color color)
        {
            if (bar == bars.Count) bars.Add(SaidRail.Block(thin, "Bar", color));
            Image i = bars[bar++];
            i.gameObject.SetActive(true);
            i.color = color;
            HudKit.PlaceTopLeft(i.rectTransform, x, y, new Vector2(wide, high));
        }

        public virtual void Hide()
        {
            if (box != null) box.gameObject.SetActive(false);
        }

        public virtual void Tick(float dt)
        {
            for (int i = 0; i < link; i++) links[i].Tick(dt);
        }
    }
}
