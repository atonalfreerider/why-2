using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// A card of one of the pictures of "Your life": a few paragraphs on dark glass, at the left under the heading or, on an upright screen, as a
    /// sheet at its foot; a cross closes it. It is laid out when its words change, and never in between. The card of a narrow place
    /// (<see cref="NarrowCard"/>), which also unfolds, looks and stands the same.
    /// </summary>
    public sealed class LifeCard
    {
        public const float Pad = 20, Wide = 380, TitleSize = 22, TextSize = 16;

        public readonly RectTransform Panel;
        readonly UiFade fade;
        readonly FrontierWord close;
        readonly RectTransform inner, accent;
        readonly List<TextMeshProUGUI> lines = new List<TextMeshProUGUI>();
        readonly List<float> above = new List<float>();
        int used;

        public LifeCard(Transform parent, Action onClose)
        {
            Panel = FrontierUi.Glass(parent, "Card");
            inner = UiFactory.Rect(Panel, "Lines").Fill(Pad, Pad, Pad, Pad);
            close = new FrontierWord(Panel, "Close", "\u00D7", 22, FrontierUi.Quiet, onClose);
            accent = Accent(Panel, new Color(0.30f, 0.56f, 1f));
            fade = new UiFade(Panel.gameObject, 0, 6, true);
        }

        public bool Open => fade.Shown;

        /// <summary>The short line of the tier's colour at the top of a card.</summary>
        public static RectTransform Accent(Transform panel, Color color)
        {
            RectTransform r = UiFactory.Rect(panel, "Accent");
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            HudKit.PlaceTopLeft(r, Pad, 0, new Vector2(34, 3));
            return r;
        }

        /// <summary>Begins anew: what was on it is gone.</summary>
        public void Clear() => used = 0;

        /// <summary>One paragraph, so far under the one before.</summary>
        public void Add(string words, float size, Color color, float gap = 8)
        {
            if (string.IsNullOrEmpty(words)) return;
            if (used == lines.Count)
            {
                TextMeshProUGUI made = UiFactory.Text(inner, "Line", "", size, color);
                made.richText = false;
                lines.Add(made);
                above.Add(0);
            }

            TextMeshProUGUI t = lines[used];
            t.gameObject.SetActive(true);
            t.text = words;
            t.fontSize = size;
            t.color = color;
            above[used] = gap;
            used++;
        }

        /// <summary>Lays it out where the cards of these pictures stand, and shows it.</summary>
        public void Show()
        {
            bool upright = ScreenLayout.IsPortrait;
            float width = upright ? UiFactory.CanvasSize.x - 2 * HudKit.PortraitMargin : Wide;
            // words are measured only while they are there
            Panel.gameObject.SetActive(true);
            float y = 0, room = width - 2 * Pad;
            for (int i = 0; i < lines.Count; i++)
            {
                if (i >= used)
                {
                    lines[i].gameObject.SetActive(false);
                    continue;
                }

                TextMeshProUGUI t = lines[i];
                // the first line leaves room for the word that closes it
                float wide = i == 0 ? room - 26 : room;
                float high = HudKit.Measure(t, t.text, wide).y;
                y += i == 0 ? 0 : above[i];
                HudKit.PlaceTopLeft(t.rectTransform, 0, y, new Vector2(wide, high));
                y += high;
            }

            Vector2 corner = upright ? new Vector2(0.5f, 0) : new Vector2(0, 1);
            Vector2 place = upright ? new Vector2(0, LifeFrame.SheetFoot) : new Vector2(HudKit.Margin, -LifeFrame.CardTop);
            Panel.Place(corner, corner, place, new Vector2(width, y + 2 * Pad));
            // on a phone it lies over other words, and white type shines through any glass
            FrontierUi.Solid(Panel, upright);
            close.Fit();
            close.Rect.Place(Vector2.one, Vector2.one, new Vector2(-8, -9), new Vector2(32, 32));
            fade.Show(true);
        }

        public void Hide() => fade.Show(false);

        /// <summary>Gone at once, where nothing of its picture is drawn any more.</summary>
        public void Drop() => fade.Snap(0);

        public void Tick(float dt)
        {
            fade.Tick(dt);
            if (fade.Alpha <= 0) return;
            close.Tick(dt);
            // under the heading, which may be laid a frame after the card
            Vector2 at = Panel.anchoredPosition;
            if (!ScreenLayout.IsPortrait && Mathf.Abs(at.y + LifeFrame.CardTop) > 0.5f) Panel.anchoredPosition = new Vector2(at.x, -LifeFrame.CardTop);
        }
    }
}
