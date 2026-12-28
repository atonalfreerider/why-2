using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// Under "Who holds power?": by what. A quiet row of the seven levers, each of which the lands can be as large as alone, and at its end the
    /// map of old, on which every head counts the same. Leaving the question lays the lands out by power again.
    /// </summary>
    internal sealed class FrontierLeverRow
    {
        /// <summary>How much of the page's foot the row takes, by which the question above it is lifted.</summary>
        public const float High = 28;

        const float Size = 15, Gap = 17, Part = 34;

        /// <summary>On a phone, the button beside the question with the air before it.</summary>
        const float Button = 114, Raised = 8;

        readonly RectTransform row, underline;
        readonly Image line;
        readonly FrontierWord[] words = new FrontierWord[PowerShares.Count + 1];
        readonly UiFade fade;
        int chosen = -1;
        bool open;

        /// <summary>How far the row has come up, 0 to 1.</summary>
        public static float Up { get; private set; }

        /// <summary>By how much the rest of a phone's page makes room for it.</summary>
        public float Takes => open && ScreenLayout.IsPortrait ? 20 + Raised : 0;

        public FrontierLeverRow(RectTransform parent)
        {
            row = UiFactory.Rect(parent, "Levers");
            PowerShares shares = FrontierRoot.Land?.Shares;
            string[] called = { "All", "Makes", "Arms", "Bombs", "Currency", "Knows", "Owns", "Sells", "Size by people" };
            for (int i = 0; i < words.Length; i++)
            {
                Measure m = i < PowerShares.Count ? (Measure)i : Measure.People;
                if (shares != null && i < PowerShares.Count) called[i] = shares.measures[i].button;
                words[i] = new FrontierWord(row, called[i], called[i], Size, FrontierUi.Quiet, () => FrontierRoot.Measure = m);
            }

            line = UiFactory.Rect(row, "Chosen").gameObject.AddComponent<Image>();
            line.raycastTarget = false;
            line.color = FrontierLaw.State;
            underline = line.rectTransform;
            fade = new UiFade(row.gameObject, 0, 5, true);
            LabelSystem.KeepClear(row);
        }

        public void Layout(Vector2 size, bool portrait, float safeBottom)
        {
            const int All = PowerShares.Count;
            float gap = portrait ? 9 : Gap, x = 0, y = 13;
            foreach (FrontierWord w in words) w.Reach = portrait ? 4 : 2;
            for (int i = 0; i < All; i++) x = words[i].Place(x, 13) + gap;
            float wide = x - gap;
            x = wide + Part;
            if (portrait)
            {
                // on a phone it stands in the question's row, up against the button
                // (the shares stand a little higher, clear of the button below them)
                y += High + Raised;
                x = size.x - 2 * HudKit.PortraitMargin - Button - words[All].Fit();
            }

            x = words[All].Place(x, y);
            Vector2 box = new Vector2(Mathf.Max(wide, x), y + 13);
            // where the question stood, from where the questions begin; on a phone over the row it shares with the button
            if (portrait) row.Place(Vector2.zero, Vector2.zero, new Vector2(HudKit.PortraitMargin, safeBottom + 116 - 13), box);
            else row.Place(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-0.5f * FrontierLensBar.Wide, 48 + 66 - 25), box);
            chosen = -1;
        }

        public void Tick(float dt)
        {
            bool here = FrontierMode.Now == Mode.Where && FrontierState.Lens == Lens.Power && !FrontierWalk.Running;
            if (open && !here) FrontierRoot.Measure = Measure.Power;
            open = here;
            fade.Show(here);
            fade.Tick(dt);
            Up = fade.Alpha;
            if (Up <= 0) return;
            int now = (int)FrontierRoot.Measure;
            for (int i = 0; i < words.Length; i++)
            {
                bool on = i == now;
                words[i].Rest = on ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            if (now == chosen) return;
            chosen = now;
            RectTransform word = words[now].Rect;
            HudKit.PlaceTopLeft(underline, word.anchoredPosition.x + 6, 25 - word.anchoredPosition.y, new Vector2(word.sizeDelta.x - 12, 1.5f));
        }
    }
}
