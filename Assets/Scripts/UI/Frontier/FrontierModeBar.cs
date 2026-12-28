using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// Three words at the top: the ways to see the present. Where everyone stands, why it is so, what comes next. The chosen one
    /// is white and underlined; the pointer over another says what that one shows. Space goes on to the next.
    /// </summary>
    internal sealed class FrontierModeBar
    {
        const float WordSize = 21f, TallSize = 18f, Gap = 40f, Height = 34f;

        internal static readonly (string word, string shows)[] Modes =
        {
            ("Where", "The map: who stands where, and how high"),
            ("Why", "The tree: what stands on what, and who is paid"),
            ("What next", "The forecast: turn time back, predict, and see what happened")
        };

        readonly RectTransform bar, underline;
        readonly Image line;
        readonly FrontierWord[] words = new FrontierWord[3];
        readonly TextMeshProUGUI hint;
        float lineX, lineW, hinted, across;
        int hinting = -1;

        public FrontierModeBar(RectTransform parent)
        {
            bar = UiFactory.Rect(parent, "Ways to see");
            for (int i = 0; i < words.Length; i++)
            {
                Mode mode = (Mode)i;
                words[i] = new FrontierWord(bar, Modes[i].word, Modes[i].word, WordSize, FrontierUi.Quiet, () =>
                {
                    if (FrontierMode.Now != mode) FrontierMode.Now = mode;
                    else
                    {
                        FrontierPlaces.Take(); // a flight like any other: what a card moved aside is no longer to be taken back
                        GraphRoot.Instance.Focus(FrontierRoot.View, 1.8f); // pressed again: from the start
                    }
                }) { Reach = 6 };
            }

            line = UiFactory.Rect(bar, "Chosen").gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            line.color = FrontierUi.Bright;
            underline = line.rectTransform;
            hint = FrontierUi.Bare(HudKit.Line(bar, "Shows", "", FrontierUi.Small + 1, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Center));
            hint.alpha = 0;
            LabelSystem.KeepClear(bar);
        }

        /// <summary>Whatever plays, the years or the months since something stopped, and what pauses it or lets it go on; false: nothing does.</summary>
        internal static Func<bool> Plays, Years;

        /// <summary>Space: what plays pauses, and goes on; else the next way to see, round and round.</summary>
        public void Keys(Keyboard kb)
        {
            if (!kb.spaceKey.wasPressedThisFrame || FrontierWalk.Running || Plays?.Invoke() == true || Years?.Invoke() == true) return;
            for (int k = 1; k < 3; k++)
            {
                Mode next = (Mode)(((int)FrontierMode.Now + k) % 3);
                if (!FrontierMode.Has(next)) continue;
                FrontierMode.Now = next;
                return;
            }
        }

        public void Layout(Vector2 size, bool portrait, float safeTop)
        {
            float x = 0, gap = portrait ? 26 : Gap;
            int ways = 0;
            for (int i = 0; i < words.Length; i++)
            {
                bool there = FrontierMode.Has((Mode)i);
                words[i].Show(there);
                if (!there) continue;
                ways++;
                words[i].Text.fontSize = portrait ? TallSize : WordSize;
                words[i].Fit();
                x = words[i].Place(x, Height * 0.5f) + gap;
            }

            // one word alone is no choice
            bar.gameObject.SetActive(ways > 1);
            float width = Mathf.Max(0, x - gap);
            // on a phone it stands under the search box, over the sentence
            if (portrait) HudKit.PlaceTopLeft(bar, HudKit.PortraitMargin, HudKit.PortraitMargin + safeTop + 38, new Vector2(width, Height));
            else bar.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-FrontierSearch.Lack(size.x), -18), new Vector2(width, Height));
            across = portrait ? 0 : size.x;
            hint.gameObject.SetActive(!portrait);
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(520, 22));
            lineW = 0;
        }

        public void Tick(float dt)
        {
            // the buttons at the right change their words, and with them the room for the search box
            float aside = across > 0 ? -FrontierSearch.Lack(across) : 0;
            if (across > 0 && bar.anchoredPosition.x != aside) bar.anchoredPosition = new Vector2(aside, bar.anchoredPosition.y);
            int chosen = (int)FrontierMode.Now, over = -1;
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Hovered && i != chosen) over = i;
                words[i].Rest = i == chosen ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            if (over >= 0 && over != hinting)
            {
                hinting = over;
                hint.text = Modes[over].shows;
            }

            hinted = Mathf.MoveTowards(hinted, over >= 0 ? 1 : 0, dt * 5);
            if (hint.alpha != hinted) hint.alpha = hinted;

            // the line glides to the chosen word and lies still once it is there
            float x = words[chosen].Rect.anchoredPosition.x + 6, w = words[chosen].Rect.sizeDelta.x - 12, k = 1 - Mathf.Exp(-12 * dt);
            if (lineW > 0 && Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.05f) return;
            bool there = lineW <= 0 || Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.3f;
            lineX = there ? x : Mathf.Lerp(lineX, x, k);
            lineW = there ? w : Mathf.Lerp(lineW, w, k);
            HudKit.PlaceTopLeft(underline, lineX, Height - 3, new Vector2(lineW, 2));
        }
    }
}
