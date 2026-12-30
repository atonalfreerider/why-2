using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The page of a card, filled from the top down. Whoever fills it (see <see cref="CgScreen.Fill"/>) calls only these: <see cref="Title"/> and
    /// <see cref="Who"/> stay at the top of the card, everything else scrolls under them, and the <see cref="Button"/>s stand at its foot.
    /// Words are plain text or TextMeshPro's tags (names of laws carry &lt;sup&gt; and &lt;sub&gt;: pass them through, the page raises them). A body to go
    /// to is chosen with <see cref="Go"/>.
    /// </summary>
    public sealed class CgPage
    {
        public static readonly Color Bright = new Color(0.95f, 0.96f, 0.98f), Plain = new Color(0.84f, 0.86f, 0.90f), Quiet = new Color(0.64f, 0.67f, 0.74f);

        /// <summary>Only for wealth: the room in a stream, what a proposal could bring.</summary>
        public static readonly Color Gold = new Color(1f, 0.78f, 0.36f);

        public const float Gap = 10f;

        public CgNode Node { get; }
        public CgBook Book { get; }

        /// <summary>How wide a line of the page is (canvas units).</summary>
        public float Width => width;

        readonly RectTransform head, body;
        readonly List<(string words, Action press, bool on)> buttons;
        readonly float left, width;

        /// <summary>How far down the head and the body are filled; a column has its own.</summary>
        float headY, y;

        internal float HeadHigh => headY;
        internal float BodyHigh => y;
        internal IReadOnlyList<(string words, Action press, bool on)> Buttons => buttons;

        internal CgPage(CgNode node, CgBook book, RectTransform head, RectTransform body, float left, float width)
        {
            Node = node;
            Book = book;
            (this.head, this.body, this.left, this.width) = (head, body, left, width);
            buttons = new List<(string, Action, bool)>();
        }

        CgPage(CgPage of, float left, float width, float y)
        {
            (Node, Book, head, body, buttons) = (of.Node, of.Book, of.head, of.body, of.buttons);
            (this.left, this.width, this.y) = (left, width, y);
        }

        /// <summary>Choose a body: the card goes to it.</summary>
        public static void Go(int node) => CgState.Choose(node);

        public static string Rich(string s) => LawUi.Rich(s);

        // ------------------------------------------------------------------ words

        TextMeshProUGUI Write(RectTransform into, ref float at, float x, float wide, string words, float size, Color colour, float after,
            FontStyles style = FontStyles.Normal)
        {
            TextMeshProUGUI t = UiFactory.Text(into, "Words", Rich(words), size, colour, TextAlignmentOptions.TopLeft, style);
            float high = HudKit.Measure(t, t.text, wide).y;
            HudKit.PlaceTopLeft(t.rectTransform, x, at, new Vector2(wide, high));
            at += high + after;
            return t;
        }

        /// <summary>The name, large, at the top of the card.</summary>
        public void Title(string name) => Write(head, ref headY, left, width - 28, name, 23, Color.white, 4);

        /// <summary>A grey line under the name: whose, what kind.</summary>
        public void Who(string words)
        {
            if (!string.IsNullOrEmpty(words)) Write(head, ref headY, left, width - 28, words, 14, Quiet, 4);
        }

        /// <summary>Bright words under the name, always in sight.</summary>
        internal void Notice(string words) => Write(head, ref headY, left, width - 4, words, 14.5f, Color.white, 4);

        public void Text(string words, float size = 15f)
        {
            if (string.IsNullOrEmpty(words)) return;
            TextMeshProUGUI t = Write(body, ref y, left, width, words, size, Plain, Gap);
            t.lineSpacing = 3;
        }

        /// <summary>Small grey words.</summary>
        public void Small(string words)
        {
            if (!string.IsNullOrEmpty(words)) Write(body, ref y, left, width, words, 14, Quiet, Gap - 2);
        }

        /// <summary>The heading of a part of the page.</summary>
        public void Head(string words)
        {
            y += 6;
            Image line = UiFactory.Panel(body, "Rule", new Color(0.46f, 0.54f, 0.66f, 0.30f), false);
            HudKit.PlaceTopLeft(line.rectTransform, left, y, new Vector2(width, 1.5f));
            y += 9;
            Write(body, ref y, left, width, words, 14, Quiet, 6, FontStyles.Bold);
        }

        public void Gaps(float high = Gap) => y += high;

        // ------------------------------------------------------------------ things to press

        /// <summary>A button without a box over what has been written since <paramref name="from"/>: a press on it does something. With
        /// <paramref name="over"/> the pointer's coming and going is told there and the ground is not lit here.</summary>
        Image Press(float from, Action press, Action<bool> over = null)
        {
            Button b = LawUi.Bare(body, "Press", () => press());
            b.transition = Selectable.Transition.None;
            var ground = (Image)b.targetGraphic;
            ground.color = new Color(1, 1, 1, 0.002f);
            // (faint, or the grey words go under in it)
            LawUi.Hover(b.gameObject, over ?? (on => ground.color = new Color(1, 1, 1, on ? 0.02f : 0.002f)));
            HudKit.PlaceTopLeft((RectTransform)b.transform, left - 6, from - 3, new Vector2(width + 12, y - from + 2));
            b.transform.SetAsFirstSibling();
            return ground;
        }

        /// <summary>
        /// A row of the list of proposals: the rank in gold, the name, at the right what a share says, a thin gold bar of it, and what stream it
        /// stands in. A share below 0: neither words nor bar. Returns what lights the row.
        /// </summary>
        public Action<bool> Ranked(int rank, string name, string value, float share, string note, Action press, Action<bool> over)
        {
            const float column = 28;
            float from = y, taken = 0;
            TextMeshProUGUI r = UiFactory.Text(body, "Rank", rank.ToString(), 15, Gold, TextAlignmentOptions.TopLeft);
            HudKit.PlaceTopLeft(r.rectTransform, left, y, new Vector2(column, 20));
            if (share >= 0)
            {
                TextMeshProUGUI v = UiFactory.Text(body, "Value", value, 14, Quiet, TextAlignmentOptions.TopRight);
                taken = HudKit.Measure(v, value).x + 6;
                HudKit.PlaceTopLeft(v.rectTransform, left + width - taken, y + 1, new Vector2(taken, 20));
            }

            Write(body, ref y, left + column, width - column - taken, name, 15, Color.white, 3);
            if (share >= 0)
            {
                Image track = UiFactory.Panel(body, "Track", new Color(1, 1, 1, 0.10f), false);
                track.pixelsPerUnitMultiplier = 8;
                HudKit.PlaceTopLeft(track.rectTransform, left + column, y, new Vector2(width - column, 4));
                if (share > 0)
                {
                    Image fill = UiFactory.Panel(body, "Fill", Gold, false);
                    fill.pixelsPerUnitMultiplier = 8;
                    HudKit.PlaceTopLeft(fill.rectTransform, left + column, y, new Vector2(Mathf.Max(4, (width - column) * Mathf.Clamp01(share)), 4));
                }

                y += 7;
            }

            if (!string.IsNullOrEmpty(note)) Write(body, ref y, left + column, width - column, note, 14, Quiet, 2);
            Image ground = Press(from, press, over);
            y += 9;
            ground.color = Color.clear;
            return lit => ground.color = new Color(1, 1, 1, lit ? 0.022f : 0);
        }

        /// <summary>One line of a list: a name and under it, in grey, why or what. With a press it leads there.</summary>
        public void Row(string name, string note = null, Action press = null, bool gold = false)
        {
            float from = y;
            Write(body, ref y, left, width - (press != null ? 18 : 0), name, 15, gold ? Gold : Bright, 2);
            if (press != null)
            {
                TextMeshProUGUI go = UiFactory.Text(body, "Go", "\u203A", 17, Quiet, TextAlignmentOptions.TopRight);
                HudKit.PlaceTopLeft(go.rectTransform, left + width - 18, from - 2, new Vector2(18, 22));
            }

            if (!string.IsNullOrEmpty(note)) Write(body, ref y, left, width, note, 14, Quiet, 2);
            if (press != null) Press(from, press);
            y += 7;
        }

        /// <summary>A row that leads to a body.</summary>
        public void Row(CgNode to, string note = null)
        {
            if (to != null) Row(to.name, note, () => Go(to.Index));
        }

        /// <summary>A small grey label at the left, and what belongs to it beside it.</summary>
        public void Pair(string label, string words, float column = 82)
        {
            if (string.IsNullOrEmpty(words)) return;
            float a = y, b = y;
            Write(body, ref a, left, column - 6, label, 14, Quiet, 6);
            Write(body, ref b, left + column, width - column, words, 15, Plain, 6);
            y = Mathf.Max(a, b);
        }

        /// <summary>A line with a coloured dot before it.</summary>
        public void Dotted(Color dot, string words)
        {
            Dot(left, y + 5, 9, dot);
            Write(body, ref y, left + 16, width - 16, words, 14, Plain, 1);
        }

        /// <summary>A hundred dots in ten rows: so many of each colour, the first kind first.</summary>
        public void Hundred(int[] many, Color[] colours)
        {
            const int row = 10;
            float step = Mathf.Min(15, Mathf.Floor(width / row));
            int kind = 0, left_ = many.Length > 0 ? many[0] : 0;
            for (int i = 0; i < 100; i++)
            {
                while (left_ <= 0 && kind < many.Length - 1) left_ = many[++kind];
                left_--;
                Dot(left + i % row * step, y + i / row * step, step - 4, colours[Mathf.Min(kind, colours.Length - 1)]);
            }

            y += row * step + 6;
        }

        void Dot(float x, float from, float size, Color colour)
        {
            Image dot = UiFactory.Panel(body, "Dot", colour, false);
            dot.pixelsPerUnitMultiplier = 5;
            HudKit.PlaceTopLeft(dot.rectTransform, x, from, new Vector2(size, size));
        }

        /// <summary>A name, a number at its right, and a short bar of this share (0..1) under it. Hollow: a rim only (a fear).</summary>
        public void Bars(string label, float share, string value = null, Action press = null, bool hollow = false, bool gold = false)
        {
            float from = y, wide = width;
            float taken = 0;
            if (!string.IsNullOrEmpty(value))
            {
                TextMeshProUGUI v = UiFactory.Text(body, "Value", value, 14, Quiet, TextAlignmentOptions.TopRight);
                taken = HudKit.Measure(v, value).x + 6;
                HudKit.PlaceTopLeft(v.rectTransform, left + width - taken, y, new Vector2(taken, 20));
            }

            Write(body, ref y, left, width - taken, label, 14.5f, Bright, 3);
            Track(Mathf.Clamp01(share), hollow, wide, gold);
            if (press != null) Press(from, press);
            y += 8;
        }

        void Track(float share, bool hollow, float wide, bool gold = false)
        {
            Image track = UiFactory.Panel(body, "Track", new Color(1, 1, 1, 0.10f), false);
            track.pixelsPerUnitMultiplier = 6;
            HudKit.PlaceTopLeft(track.rectTransform, left, y, new Vector2(wide, 6));
            float high = Mathf.Max(4, wide * share);
            Image fill = UiFactory.Panel(body, "Fill", hollow ? new Color(0.92f, 0.94f, 0.98f, 0.95f) : gold ? Gold : new Color(0.86f, 0.88f, 0.92f, 0.95f), false);
            fill.pixelsPerUnitMultiplier = 6;
            HudKit.PlaceTopLeft(fill.rectTransform, left, y, new Vector2(high, 6));
            if (hollow && high > 5)
            {
                Image inside = UiFactory.Panel(body, "Inside", new Color(0.03f, 0.035f, 0.05f, 1), false);
                inside.pixelsPerUnitMultiplier = 8;
                HudKit.PlaceTopLeft(inside.rectTransform, left + 1.5f, y + 1.5f, new Vector2(high - 3, 3));
            }

            y += 6;
        }

        /// <summary>What could come: a bar from <paramref name="low"/> over <paramref name="middle"/> to <paramref name="high"/>, on a scale whose full
        /// width is <paramref name="most"/>, with the words for it under.</summary>
        public void Range(string label, float low, float middle, float high, float most, string value, bool gold = false)
        {
            if (!string.IsNullOrEmpty(label)) Write(body, ref y, left, width, label, 14.5f, Bright, 4);
            float k = width / Mathf.Max(most, 1e-6f);
            Image track = UiFactory.Panel(body, "Track", new Color(1, 1, 1, 0.10f), false);
            track.pixelsPerUnitMultiplier = 6;
            HudKit.PlaceTopLeft(track.rectTransform, left, y + 3, new Vector2(width, 6));
            Image span = UiFactory.Panel(body, "Span", gold ? new Color(0.62f, 0.49f, 0.24f, 0.95f) : new Color(0.6f, 0.64f, 0.72f, 0.9f), false);
            span.pixelsPerUnitMultiplier = 6;
            HudKit.PlaceTopLeft(span.rectTransform, left + Mathf.Clamp(low * k, 0, width), y + 3, new Vector2(Mathf.Max(4, Mathf.Min(high, most) * k - low * k), 6));
            Image mid = UiFactory.Panel(body, "Middle", gold ? Gold : Color.white, false);
            mid.pixelsPerUnitMultiplier = 8;
            HudKit.PlaceTopLeft(mid.rectTransform, left + Mathf.Clamp(middle * k, 1, width - 1) - 1.5f, y, new Vector2(3, 12));
            y += 16;
            if (!string.IsNullOrEmpty(value)) Write(body, ref y, left, width, value, 14, Quiet, 8);
        }

        /// <summary>Two columns side by side; the page goes on under the longer.</summary>
        public void Columns(Action<CgPage> one, Action<CgPage> other)
        {
            float half = Mathf.Floor((width - 16) / 2);
            var a = new CgPage(this, left, half, y);
            var b = new CgPage(this, left + half + 16, half, y);
            one(a);
            other(b);
            y = Mathf.Max(a.y, b.y);
        }

        /// <summary>A way out to a source: it opens in the browser.</summary>
        public void Link(string words, string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                Small(words);
                return;
            }

            float from = y;
            string said = string.IsNullOrEmpty(words) ? "Source" : words;
            Write(body, ref y, left, width, said + "\u00A0\u203A", 14, Quiet, 2, FontStyles.Underline);
            Press(from, () => Application.OpenURL(url));
            y += 6;
        }

        /// <summary>A law of the book written out, in white.</summary>
        public void Formula(Law law)
        {
            if (law?.formula == null) return;
            Vector2 size = LawUi.Sized(law.formula, width, 80, 30f / LawFormula.Letter);
            RawImage image = LawUi.Formula(body, "Formula");
            LawUi.Write(image, law);
            HudKit.PlaceTopLeft(image.rectTransform, left + Mathf.Round(0.5f * (width - size.x)), y + 2, size);
            y += size.y + Gap + 6;
        }

        /// <summary>A button at the foot of the card.</summary>
        public void Button(string words, Action press, bool on = false) => buttons.Add((words, press, on));
    }
}
