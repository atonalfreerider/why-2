using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Economy.Land;
using Why.Economy.Layers;

namespace Why.Economy.UI
{
    /// <summary>
    /// The strategy view's readout ("Companies spend too", <see cref="HillStrategyLayer"/>): the focused firm's year of
    /// money in words (what it ran the business on and who that paid, what it invested and how much of it Jev judged
    /// defensive, with Jev's confidence, its owners, taxes and lobbying, which way Jev judged its money moves it, and what it
    /// says it is doing), its trail in numbers (each year 2015-2025: investment and research, owners, defensive and AI
    /// shares, the way its money moved it), buttons to step through the firms from the largest spender down, and the US
    /// totals they stand against. Text in screen space, so it reads at any distance; the 3D view keeps only names, arrows
    /// and the trail's turns. The three blocks stack by their measured heights. Upright it stands above the key and shows the
    /// firm's lines alone, so that the picture stays open; a button unfolds the rest. Shown in the strategy view.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class StrategyPanel : GraphModule
    {
        GraphRoot root;
        RectTransform canvasRect, panel, noteRect, moreButton;
        TextMeshProUGUI firm, history, totals, moreLabel;
        readonly RectTransform[] steps = new RectTransform[3];
        HudBlocks hud;
        /// <summary>Upright: whether the rest is unfolded.</summary>
        bool more, restack;
        float content;
        string shownFocus, shownHistory, shownTotals;
        bool shownPortrait;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Canvas canvas = UiFactory.CreateCanvas("Companies spend too", 47, transform);
            canvasRect = (RectTransform)canvas.transform;
            panel = UiFactory.Panel(canvas.transform, "Strategy", new Color(.02f, .03f, .05f, 1)).rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1);
            panel.anchoredPosition = new Vector2(-18, -176); panel.sizeDelta = new Vector2(420, 640);
            var title = Text("Title", 15, 12, 10, 396, 22); title.text = "<b>COMPANIES SPEND TOO</b>";
            var note = Text("Note", 10.5f, 12, 32, 396, 30); note.textWrappingMode = TextWrappingModes.Normal; note.color = new Color(.7f, .76f, .84f);
            // "defensive" is Jev's judgment of a firm's investment, not the year readout's model fear share of household
            // spending; the firm's lines give Jev's confidence in it, at most one half for every firm
            note.text = "Latest fiscal year, from audited filings. Defensive: the share invested so as not to fall behind, as Jev (an AI model) judged it.";
            var previous = UiFactory.Button(panel, "Previous", "‹ larger", 11, () => Step(-1)); steps[0] = (RectTransform)previous.transform;
            var next = UiFactory.Button(panel, "Next", "smaller ›", 11, () => Step(1)); steps[1] = (RectTransform)next.transform;
            var free = UiFactory.Button(panel, "Follow", "largest investor", 11, () => HillStrategyLayer.Pinned = -1); steps[2] = (RectTransform)free.transform;
            firm = Text("Firm", 12, 12, 98, 396, 330); firm.textWrappingMode = TextWrappingModes.Normal; firm.overflowMode = TextOverflowModes.Overflow;
            history = Text("History", 10.5f, 12, 432, 396, 180); history.textWrappingMode = TextWrappingModes.Normal; history.overflowMode = TextOverflowModes.Overflow;
            totals = Text("Totals", 11, 12, 616, 396, 200); totals.textWrappingMode = TextWrappingModes.Normal; totals.overflowMode = TextOverflowModes.Overflow;
            totals.color = new Color(.78f, .83f, .9f);
            noteRect = note.rectTransform;
            var all = UiFactory.Button(panel, "More", "", 10.5f, () => { more = !more; restack = true; });
            moreButton = (RectTransform)all.transform; moreLabel = all.GetComponentInChildren<TextMeshProUGUI>();
            restack = true;
        }

        /// <summary>Pins the next larger (-1) or smaller (+1) spender after the focused firm.</summary>
        static void Step(int d)
        {
            var ranked = HillStrategyLayer.Ranked; if (ranked.Count == 0) return;
            int k = ranked.IndexOf(HillStrategyLayer.Focused);
            HillStrategyLayer.Pinned = ranked[k < 0 ? 0 : (k + d + ranked.Count) % ranked.Count];
        }

        void Update()
        {
            if (!root || !root.IsLoaded) return;
            bool show = LandView.PresetId == "strategy";   // also during the tour: the firm's numbers are the stop's evidence
            // upright a chosen household's card or the tour's takes the foot of the screen: this panel waits
            if (ScreenLayout.IsPortrait && (root.TourActive || EconomyState.SelectedPlayer >= 0 || EconomyState.Person >= 0)) show = false;
            panel.gameObject.SetActive(show);
            if (!show) return;
            Vector2 canvas = UiFactory.CanvasSize;
            bool portrait = ScreenLayout.IsPortrait;
            firm.fontSize = portrait ? 9.5f : 12; history.fontSize = portrait ? 8.5f : 10.5f; totals.fontSize = portrait ? 9 : 11;
            bool changed = portrait != shownPortrait || restack; shownPortrait = portrait; restack = false;
            if (shownFocus != HillStrategyLayer.FocusText) { shownFocus = HillStrategyLayer.FocusText; changed = true; }
            if (shownHistory != HillStrategyLayer.HistoryText) { shownHistory = HillStrategyLayer.HistoryText; history.text = shownHistory; changed = true; }
            if (shownTotals != HillStrategyLayer.ReadoutText) { shownTotals = HillStrategyLayer.ReadoutText; totals.text = shownTotals; changed = true; }
            float width = portrait ? Mathf.Min(440, canvas.x - 16) : 420, inner = width - 24;
            if (changed) Stack(inner, portrait);
            if (portrait)
            {
                float bottom = 8;
                if (!more)
                {
                    // above the key and the bar, so that the picture and the way on stay open
                    hud ??= new HudBlocks(root);
                    HudFrame f = hud.Measure(canvasRect, canvas);
                    if (!f.Legend.IsEmpty) bottom = Mathf.Max(bottom, f.Canvas.y - f.Legend.Y + f.Gap);
                }
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 0); panel.anchoredPosition = new Vector2(0, bottom);
                panel.sizeDelta = new Vector2(width, Mathf.Min(content, canvas.y * .8f));
                // unfolded it lies over the key and the bar, which must not show through
                panel.GetComponent<Image>().color = new Color(.02f, .03f, .05f, more ? 1 : .94f);
            }
            else { float top = EconomyUiLayout.SideColumnTop; panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1, 1); panel.anchoredPosition = new Vector2(-18, -top); panel.sizeDelta = new Vector2(width, Mathf.Min(content, canvas.y - top - 20)); }
        }

        /// <summary>Stacks the firm's text, its trail's rows and the totals under the buttons by their measured heights.
        /// Folded (upright, until asked) there is no note and only the firm's own lines, without what it says of itself,
        /// and the button that unfolds.</summary>
        void Stack(float width, bool portrait)
        {
            bool small = portrait && !more;
            float lift = small ? 32 : 0, y = 98 - lift;
            noteRect.gameObject.SetActive(!small);
            Place(steps[0], 12, 66 - lift, 120, 24); Place(steps[1], width + 12 - 120, 66 - lift, 120, 24); Place(steps[2], 12 + (width - 120) * .5f, 66 - lift, 120, 24);
            int says = shownFocus == null ? -1 : shownFocus.IndexOf("\n\n", System.StringComparison.Ordinal);
            // no firm in the year shown: nothing to step through
            bool any = HillStrategyLayer.Ranked.Count > 0;
            foreach (var step in steps) step.gameObject.SetActive(any);
            firm.text = !any ? "Firms' accounts are drawn from 2024 on." : string.IsNullOrEmpty(shownFocus) ? "Point at a stone or step through the firms."
                : small && says > 0 ? shownFocus.Substring(0, says) : shownFocus;
            history.gameObject.SetActive(!small); totals.gameObject.SetActive(!small);
            foreach (var t in new[] { firm, history, totals })
            {
                if (!t.gameObject.activeSelf) continue;
                float h = string.IsNullOrEmpty(t.text) ? 0 : t.GetPreferredValues(t.text, width, 10000).y;
                Place(t.rectTransform, 12, y, width, h);
                if (h > 0) y += h + 10;
            }
            moreButton.gameObject.SetActive(portrait);
            if (portrait)
            {
                moreLabel.text = more ? "Show less" : "Show all the numbers";
                Place(moreButton, 12, y, width, 22);
                y += 30;
            }
            content = y + 2;
        }

        TextMeshProUGUI Text(string name, float size, float x, float y, float w, float h)
        {
            var t = UiFactory.Text(panel, name, "", size, GraphStyle.Text); Place(t.rectTransform, x, y, w, h); return t;
        }

        static void Place(RectTransform r, float x, float y, float width, float height)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(width, height);
        }
    }
}
