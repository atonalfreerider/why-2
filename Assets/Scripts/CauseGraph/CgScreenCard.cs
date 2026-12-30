using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The card of the chosen body: at the right, or on a phone a sheet from below. Its name stays at the top, what it says scrolls, its buttons
    /// stand at its foot. The list of proposals is a second one of the same make.
    /// </summary>
    internal sealed class CgScreenCard
    {
        public const float Wide = 380f, TopRoom = 70f;
        const float Pad = 16f, ButtonHigh = 34f;

        /// <summary>The share of an upright screen a sheet takes at most.</summary>
        public const float SheetShare = 0.46f;

        public readonly RectTransform Rect;
        public readonly UiFade Fade;
        readonly RectTransform head, window, content, foot;
        readonly ScrollRect scroll;
        readonly Image thumb;
        float headHigh, seenHigh, bodyHigh;

        public CgScreenCard(Transform parent, string name, Action shut)
        {
            // wholly dark, as the law's card: in linear colour even a hundredth of a bright world shows through
            Rect = HudKit.FramedPanel(parent, name, 1f, true);
            head = UiFactory.Rect(Rect, "Head");
            window = UiFactory.Rect(Rect, "Window");
            window.gameObject.AddComponent<RectMask2D>();
            window.gameObject.AddComponent<Image>().color = Color.clear; // the wheel and a finger move the page between its lines too
            content = UiFactory.Rect(window, "Content");
            foot = UiFactory.Rect(Rect, "Foot");
            scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            thumb = UiFactory.Rect(Rect, "Thumb").gameObject.AddComponent<Image>();
            thumb.color = new Color(LawUi.Steel.r, LawUi.Steel.g, LawUi.Steel.b, 0.8f);
            thumb.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => Thumb());
            Button close = HudKit.Button(Rect, "Close", "\u00D7", 18, () => shut());
            ((RectTransform)close.transform).Place(Vector2.one, Vector2.one, new Vector2(-10, -10), new Vector2(28, 28));
            LabelSystem.KeepClear(Rect);
            Fade = new UiFade(Rect.gameObject, 0, 6f, true);
        }

        /// <summary>Writes the page of a body and places the card. <paramref name="low"/>: how high over the screen's foot it ends.</summary>
        public void Write(CgNode node, CgBook book, Action<CgNode, CgPage> fill, Action<CgPage> after, float low, bool fromTop)
        {
            Fade.Show(true);
            bool portrait = ScreenLayout.IsPortrait;
            Vector2 screen = UiFactory.CanvasSize;
            float width = portrait ? screen.x - 16 : Wide, inner = width - 2 * Pad - 2;
            float held = content.anchoredPosition.y;
            Clear(head);
            Clear(content);
            Clear(foot);

            var page = new CgPage(node, book, head, content, Pad, inner);
            fill(node, page);
            after?.Invoke(page);
            headHigh = Mathf.Ceil(page.HeadHigh) + Pad;
            foreach (RectTransform t in head) t.anchoredPosition += new Vector2(0, -(Pad - 2));
            bodyHigh = Mathf.Ceil(page.BodyHigh) + 4;

            // the buttons: side by side where they fit, else one under another
            var buttons = page.Buttons;
            float under = 0;
            if (buttons.Count > 0)
            {
                var made = new List<Button>();
                float x = Pad, y = 10, gap = 8;
                float each = Mathf.Floor((inner - gap * (buttons.Count - 1)) / buttons.Count);
                foreach ((string words, Action press, bool on) in buttons)
                {
                    Action act = press;
                    Button b = HudKit.Button(foot, "Button", words, 14.5f, () => act());
                    // dark enough for white words; brighter while what it did stands
                    var ground = (Image)b.targetGraphic;
                    ground.color = on ? new Color(0.20f, 0.24f, 0.34f, 1) : new Color(0.12f, 0.14f, 0.21f, 1);
                    ColorBlock tint = b.colors;
                    tint.colorMultiplier = 1;
                    tint.highlightedColor = new Color(1.5f, 1.5f, 1.5f, 1);
                    b.colors = tint;
                    b.GetComponentInChildren<TMPro.TextMeshProUGUI>().color = Color.white;
                    HudKit.PlaceTopLeft((RectTransform)b.transform, x, y, new Vector2(each, ButtonHigh));
                    x += each + gap;
                }

                under = y + ButtonHigh + 12;
                Image line = UiFactory.Panel(foot, "Rule", new Color(0.46f, 0.54f, 0.66f, 0.30f), false);
                HudKit.PlaceTopLeft(line.rectTransform, Pad, 0, new Vector2(inner, 1.5f));
            }
            else under = 12;

            float most = portrait ? Mathf.Floor(screen.y * SheetShare) : screen.y - low - TopRoom;
            seenHigh = Mathf.Min(bodyHigh, Mathf.Max(60, most - headHigh - under));
            float high = headHigh + seenHigh + under;
            Rect.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(portrait ? -8 : -HudKit.Margin, low), new Vector2(width, high + 2));
            HudKit.PlaceTopLeft(head, 1, 1, new Vector2(width - 2, headHigh));
            HudKit.PlaceTopLeft(window, 1, 1 + headHigh, new Vector2(width - 2, seenHigh));
            HudKit.PlaceTopLeft(content, 0, 0, new Vector2(width - 2, bodyHigh));
            HudKit.PlaceTopLeft(foot, 1, 1 + headHigh + seenHigh, new Vector2(width - 2, under));
            scroll.vertical = bodyHigh > seenHigh + 1;
            content.anchoredPosition = new Vector2(0, fromTop ? 0 : Mathf.Clamp(held, 0, Mathf.Max(0, bodyHigh - seenHigh)));
            scroll.velocity = Vector2.zero;
            Thumb();
        }

        /// <summary>Brings this height of the page to the top of what is seen.</summary>
        public void ScrollTo(float y)
        {
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(y - 4, 0, Mathf.Max(0, bodyHigh - seenHigh)));
            Thumb();
        }

        /// <summary>For pictures: 0 the top of the page, 1 its end.</summary>
        public void Scroll(float along)
        {
            content.anchoredPosition = new Vector2(0, Mathf.Clamp01(along) * Mathf.Max(0, bodyHigh - seenHigh));
            Thumb();
        }

        void Thumb()
        {
            bool longer = bodyHigh > seenHigh + 1;
            thumb.enabled = longer;
            if (!longer) return;
            float high = Mathf.Max(24, seenHigh * seenHigh / bodyHigh), along = Mathf.Clamp01(content.anchoredPosition.y / (bodyHigh - seenHigh));
            HudKit.PlaceTopLeft(thumb.rectTransform, Rect.sizeDelta.x - 7, 1 + headHigh + along * (seenHigh - high), new Vector2(4, high));
        }

        static void Clear(RectTransform of)
        {
            for (int i = of.childCount - 1; i >= 0; i--)
            {
                GameObject old = of.GetChild(i).gameObject;
                old.SetActive(false);
                UnityEngine.Object.Destroy(old);
            }
        }
    }
}
