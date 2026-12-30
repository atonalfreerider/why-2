using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The few calls a card is written with. A small form that the frame's card (CgScreen, order S41) can answer: it hands its page to
    /// <see cref="CgStreamCards.Good"/> and <see cref="CgStreamCards.Proposal"/>. Every word is plain text, never markup: it may come from an own file.
    /// </summary>
    public interface ICgPage
    {
        /// <summary>The name at the head of the card.</summary>
        void Title(string text);

        void Text(string text, bool small = false, bool gold = false);

        /// <summary>A label and what stands beside it; with no right side it is the heading of a part, or with a press a line to click.</summary>
        void Row(string left, string right = null, Action press = null);

        /// <summary>A bar from <paramref name="from"/> to <paramref name="to"/> (0..1) with a mark, and what it says beside its name.</summary>
        void Bars(string name, float from, float mark, float to, string value, bool gold = false);

        void Link(string words, string url);

        /// <summary>Short lines, numbered.</summary>
        void List(IReadOnlyList<string> items);
    }

    /// <summary>What stands on the card of a good and of a proposal. (Order S43, part C.)</summary>
    public static class CgStreamCards
    {
        static readonly CultureInfo En = CultureInfo.InvariantCulture;

        static string Judged(float share) => share > 0 && share < 0.005f ? "≈ under 1 of 100" : "≈ " + Mathf.RoundToInt(share * 100).ToString(En) + " of 100";

        static string Money(double d) => "$" + Math.Round(d).ToString("N0", En);

        static void Share(ICgPage page, string name, float share, bool gold = false) => page.Bars(name, 0, share, share, Judged(share), gold);

        public static void Good(CgBook book, CgNode n, ICgPage page)
        {
            page.Title(n.name);
            page.Text(n.says);
            Share(page, "Few can supply it", n.few);
            Share(page, "The need is open", n.open);
            Share(page, "A giant may give it away", n.giant);
            Share(page, "Room left", n.room, true);

            bool headed = false;
            foreach (CgNode other in book.nodes)
            {
                CgProposal q = CgProposals.Of(other);
                if (q == null || "good:" + q.stream != n.id) continue;
                if (!headed) page.Row(CgProposals.IsExample ? "Proposals at this throat (examples)" : "Proposals at this throat");
                headed = true;
                int at = other.Index;
                page.Row(q.name + "  ›", null, () => CgState.Choose(at));
            }

            page.Row("What is paid");
            if (n.pay.Length > 0) page.Text(n.pay);
            if (n.number.Length > 0) page.Text(n.number, true);
            if (n.url.Length > 0) page.Link(n.source.Length > 0 ? n.source : "Source", n.url);

            if (n.sellers.Length > 0) page.Row("Who stands here today");
            foreach (CgSeller s in n.sellers)
            {
                Named(s.name, s.url);
                if (s.price.Length > 0) page.Text(s.price, true);
                if (s.income.Length > 0) page.Text(s.income, true);
            }

            if (n.past.Length > 0) page.Row("Who stood in such a place before");
            foreach (CgPast p in n.past)
            {
                Named(p.since > 0 ? p.name + ", since " + p.since.ToString(En) : p.name, p.url);
                page.Text(p.broke.Length > 0 ? "Broken by: " + p.broke : "Still standing", true);
            }

            // the rules of the book that work in this throat: the bright lines that reach it from below
            bool ruled = false;
            foreach (int k in n.Below)
            {
                CgLink l = book.links[k];
                if (l.Kind != CgLinkKind.Works) continue;
                if (!ruled) page.Row("Rules at work here");
                ruled = true;
                int at = l.A;
                page.Row(LawUi.Plain(book.nodes[at].name) + "  ›", null, () => CgState.Choose(at));
            }

            // the name is itself the way to its source
            void Named(string name, string url)
            {
                if (url.Length > 0) page.Link(name, url);
                else page.Text(name);
            }
        }

        public static void Proposal(CgBook book, CgNode n, ICgPage page)
        {
            CgProposal p = CgProposals.Of(n);
            if (p == null) return;
            page.Title(p.name);
            if (CgProposals.IsExample) page.Text("An example", true, true);
            page.Text(p.line);

            CgNode good = book.Of("good:" + p.stream);
            if (good != null)
            {
                int at = good.Index;
                page.Row("Stream", good.name + "  ›", () => CgState.Choose(at));
            }

            if (p.throat.Length > 0 || Array.Exists(p.pushed_by, s => book.Of(s.drive) != null)) page.Row("In the throat");
            if (p.throat.Length > 0) page.Text(p.throat);
            foreach (CgShare s in p.pushed_by)
            {
                CgNode drive = book.Of(s.drive);
                if (drive != null) page.Bars(drive.name, 0, s.share / 100, s.share / 100, "≈ " + Mathf.RoundToInt(s.share).ToString(En) + " of 100");
            }

            Pair("Sells", p.sells);
            Pair("Buyer", p.buyer);
            Pair("Price", p.price);

            CgIncome m = p.income;
            if (m != null && m.high > 0)
            {
                page.Row("What it could bring in a year");
                float high = (float)m.high;
                page.Bars("≈ " + Money(m.middle), (float)m.low / high, (float)m.middle / high, 1, "≈ " + Money(m.low) + " to " + Money(m.high), true);
                if (!string.IsNullOrEmpty(m.why)) page.Text(m.why, true);
            }

            Part("What holds it", p.holds);
            Part("What kills it", p.killed_by);
            if (p.first_30_days.Length > 0)
            {
                page.Row("First 30 days");
                page.List(p.first_30_days);
            }

            Part("A cheap test", p.cheap_test);
            Pair("To start", p.start_cost);
            Pair("Found by", p.found_by);
            Pair("Swarm does", p.run_by_swarm);
            Pair("Law", p.law);

            if (p.marks.Length > 0) page.Row("Marks");
            foreach (CgMark k in p.marks) Share(page, k.name, Mathf.Clamp01(k.of100 / 100));

            if (p.sources.Length > 0) page.Row("Sources");
            foreach (CgSource s in p.sources)
                if (!string.IsNullOrEmpty(s.url)) page.Link(string.IsNullOrEmpty(s.name) ? "Source" : s.name, s.url);
                else if (!string.IsNullOrEmpty(s.name)) page.Text(s.name, true);

            void Pair(string left, string right)
            {
                if (!string.IsNullOrEmpty(right)) page.Row(left, right);
            }

            void Part(string head, string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                page.Row(head);
                page.Text(text);
            }
        }
    }

    /// <summary>
    /// A plain panel that shows these two cards until the frame's own card does: at the right, or from below on a phone. When the two are joined,
    /// set <see cref="On"/> to false and give <see cref="CgStreamCards"/> the frame's page.
    /// </summary>
    public sealed class CgStandInCard : ICgPage
    {
        public static bool On = true;

        public const float Wide = 400, TallShare = 0.52f;

        static readonly Color Way = new Color(0.55f, 0.72f, 1f), Quiet = new Color(0.62f, 0.65f, 0.72f), Gold = new Color(1f, 0.78f, 0.36f), Bed = new Color(1f, 1f, 1f, 0.09f);

        readonly Canvas canvas;
        readonly RectTransform panel, content;
        float y, width;
        int shown = -1;
        bool tall;

        public CgStandInCard(Transform parent)
        {
            canvas = UiFactory.CreateCanvas("GraphStreamCard", 46, parent);
            panel = UiFactory.Panel(canvas.transform, "Card", new Color(0.028f, 0.03f, 0.04f, 1f), true).rectTransform;
            var view = UiFactory.Panel(panel, "View", new Color(0, 0, 0, 0), true).rectTransform;
            view.Fill(16, 12, 16, 12);
            view.gameObject.AddComponent<RectMask2D>();
            content = UiFactory.Rect(view, "Content");
            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            panel.gameObject.SetActive(false);
            LabelSystem.KeepClear(panel);
        }

        /// <summary>Shows the card of a body, or nothing (-1). Built anew only when the body or the shape of the screen changes.</summary>
        public void Show(CgBook book, int node)
        {
            if (node == shown && tall == ScreenLayout.IsPortrait) return;
            (shown, tall) = (node, ScreenLayout.IsPortrait);
            panel.gameObject.SetActive(node >= 0);
            if (node < 0) return;
            for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            Vector2 all = UiFactory.CanvasSize;
            if (tall)
            {
                panel.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(all.x - 16, all.y * TallShare - 16));
                width = all.x - 48;
            }
            else
            {
                panel.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -76), new Vector2(Wide, all.y - 76 - 102));
                width = Wide - 32;
            }

            y = 0;
            CgNode n = book.nodes[node];
            if (n.Kind == CgKind.Good) CgStreamCards.Good(book, n, this);
            else CgStreamCards.Proposal(book, n, this);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            content.sizeDelta = new Vector2(width, y + 8);
            content.anchoredPosition = Vector2.zero;
        }

        TextMeshProUGUI Put(string text, float size, Color color, float x, float wide, FontStyles style = FontStyles.Normal)
        {
            TextMeshProUGUI t = UiFactory.Text(content, "Line", "", size, color, TextAlignmentOptions.TopLeft, style);
            t.richText = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.text = text;
            float high = Mathf.Ceil(t.GetPreferredValues(text, wide, 0).y);
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(wide, high));
            return t;
        }

        float High(TMP_Text t) => t.rectTransform.sizeDelta.y;

        public void Title(string text) => y += High(Put(text, 22, GraphStyle.Text, 0, width - 28, FontStyles.Bold)) + 8;

        public void Text(string text, bool small = false, bool gold = false) =>
            y += High(Put(text, small ? 14 : 16, gold ? Gold : small ? Quiet : GraphStyle.Text, 0, width)) + (small ? 4 : 6);

        public void Row(string left, string right = null, Action press = null)
        {
            if (right == null && press != null)
            {
                TextMeshProUGUI link = Put(left, 15, Way, 0, width);
                Click(link, press);
                y += High(link) + 6;
                return;
            }

            if (right == null)
            {
                y += 10;
                y += High(Put(left, 14, Quiet, 0, width, FontStyles.Bold)) + 5;
                return;
            }

            const float column = 96;
            TextMeshProUGUI a = Put(left, 14, Quiet, 0, column - 8), b = Put(right, 15, press != null ? Way : GraphStyle.Text, column, width - column);
            float high = Mathf.Max(High(a), High(b));
            if (press != null) Click(b, press);
            y += high + 6;
        }

        static void Click(TextMeshProUGUI t, Action press)
        {
            t.raycastTarget = true;
            Button button = t.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = t;
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                press();
            });
        }

        public void Bars(string name, float from, float mark, float to, string value, bool gold = false)
        {
            TextMeshProUGUI a = Put(name, 14, GraphStyle.Text, 0, width * 0.6f), b = Put(value, 14, gold ? Gold : Quiet, width * 0.4f, width * 0.6f);
            b.alignment = TextAlignmentOptions.TopRight;
            y += Mathf.Max(High(a), High(b)) + 3;
            Block(0, width, Bed);
            Color fill = gold ? Gold : new Color(0.55f, 0.62f, 0.78f);
            Block(width * from, Mathf.Max(2, width * (to - from)), new Color(fill.r, fill.g, fill.b, from > 0 || mark < to ? 0.45f : 1));
            if (mark < to) Block(width * mark - 2, 4, fill);
            y += 14;

            void Block(float x, float wide, Color c) =>
                UiFactory.Panel(content, "Bar", c, false).rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(wide, 6));
        }

        public void Link(string words, string url)
        {
            TextMeshProUGUI t = Put(words + "  ↗", 15, Way, 0, width);
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Click(t, () => Application.OpenURL(url));
            y += High(t) + 6;
        }

        public void List(IReadOnlyList<string> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Put((i + 1).ToString(CultureInfo.InvariantCulture), 15, Quiet, 0, 20);
                y += High(Put(items[i], 15, GraphStyle.Text, 24, width - 24)) + 3;
            }
        }

        /// <summary>The cross at the upper right.</summary>
        public void Cross(Action close)
        {
            Button b = HudKit.Button(panel, "Close", "×", 20, close);
            ((RectTransform)b.transform).Place(Vector2.one, Vector2.one, new Vector2(-8, -8), new Vector2(30, 30));
        }

        public void Drop()
        {
            if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        }
    }
}
