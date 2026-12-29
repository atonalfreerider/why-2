using System;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// What stands on the card of an idea of "What holds" under its name and its claim: how well it is tested, with its tests; the best case
    /// against it; what one would do by it; when it holds; what the present change does to it; what to watch. Or, of somebody who foretells,
    /// every count of the record and what they say about the next half-year. What does not fit is reached with the wheel or a finger.
    /// </summary>
    internal sealed class WinsCard : CardSheet
    {
        /// <summary>On a small window every letter has fewer points: there those of the card are larger, and it says less at first.</summary>
        static float Larger => Mathf.Clamp(0.8f / Mathf.Max(0.1f, UiFactory.CanvasScale), 1, 1.16f);

        static float Usual => 15.5f * Larger;
        static float Small => 14 * Larger;
        static float Large => 17.5f * Larger;

        const float Aside = 20;

        /// <summary>So many tests are shown at first, the newest ones, and so many counts of a record.</summary>
        const int Newest = 3;

        static int Counted => Larger > 1 ? 2 : 3;

        /// <summary>So many statements of a forecaster stand on the card at first, the nearest in time: some hold forty.</summary>
        static int Sayings => Larger > 1 ? 4 : 6;

        /// <summary>As light as a plate in the picture is that speaks for an idea, a mixed one, and one against it.</summary>
        static readonly Color White = new Color(0.93f, 0.95f, 1), Half = new Color(0.50f, 0.52f, 0.57f), Dark = new Color(0.23f, 0.24f, 0.28f);

        WinsBook book;
        WinsBook.Idea idea;
        WinsBook.Voice voice;
        bool all;
        RectTransform window;
        ScrollRect scroll;
        Image thumb;
        float body, seen, wide;

        public Card Of(WinsBook of, WinsBook.Idea i)
        {
            if (i != idea) Fresh();
            (book, idea, voice) = (of, i, null);
            float light = i.tests.Length > 0 ? 0.35f + 0.65f * i.For / i.tests.Length : 0.35f;
            string known = i.known.Length > 0 ? "\nKnown as " + string.Join(", ", i.known) : "";
            return new Card { Title = i.name, Subtitle = i.who + ", " + i.year + known, Text = i.claim, Accent = new Color(light, light, light), Whole = true, Part = this };
        }

        public Card Of(WinsBook of, WinsBook.Voice v)
        {
            if (v != voice) Fresh();
            (book, idea, voice) = (of, null, v);
            float light = v.grade == of.Records[0] ? 1 : 0.6f;
            return new Card { Title = v.name, Subtitle = v.field, Text = v.line, Accent = new Color(light, light, light), Whole = true, Part = this };
        }

        void Fresh()
        {
            all = false;
            if (scroll != null) scroll.content.anchoredPosition = Vector2.zero;
        }

        /// <summary>How far down it is read, 0 to 1 (for a list of pictures).</summary>
        public void Scroll(float share)
        {
            if (scroll == null) return;
            scroll.content.anchoredPosition = new Vector2(0, Mathf.Clamp01(share) * Mathf.Max(0, body - seen));
            Thumb();
        }

        // ------------------------------------------------------------------ laid out

        public override float Build(RectTransform card, float x, float y, float width)
        {
            if (window == null)
            {
                window = UiFactory.Rect(card, "What holds");
                window.gameObject.AddComponent<RectMask2D>();
                window.gameObject.AddComponent<Image>().color = Color.clear; // so that wheel and finger move it between its lines too
                RectTransform content = UiFactory.Rect(window, "Content");
                scroll = window.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = window;
                scroll.content = content;
                scroll.horizontal = false;
                scroll.scrollSensitivity = 30;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.onValueChanged.AddListener(_ => Thumb());
                thumb = SaidRail.Block(card, "Thumb", new Color(0.62f, 0.72f, 0.88f, 0.8f));
            }

            if (window.parent != card) window.SetParent(card, false);
            if (thumb.transform.parent != card) thumb.transform.SetParent(card, false);
            window.gameObject.SetActive(true);
            Begin(scroll.content, "Words");
            body = idea != null ? OfIdea(width) : voice != null ? OfVoice(width) : 0;
            // as high as the screen leaves room for: over the row at the foot, upright under what the card speaks of
            bool tall = ScreenLayout.IsPortrait;
            float canvas = UiFactory.CanvasSize.y, most = tall ? 0.37f * canvas - y : canvas - 90 - y - 158;
            seen = Mathf.Min(body, Mathf.Max(120, most));
            wide = width;
            HudKit.PlaceTopLeft(window, x, y, new Vector2(width, seen));
            Vector2 at = scroll.content.anchoredPosition;
            HudKit.PlaceTopLeft(scroll.content, 0, 0, new Vector2(width, body));
            scroll.content.anchoredPosition = new Vector2(0, Mathf.Clamp(at.y, 0, Mathf.Max(0, body - seen)));
            HudKit.PlaceTopLeft(box, 0, 0, new Vector2(width, body));
            Thumb();
            return seen;
        }

        /// <summary>The narrow mark beside what is longer than the card: where one is in it.</summary>
        void Thumb()
        {
            bool on = body > seen + 1;
            if (thumb.gameObject.activeSelf != on) thumb.gameObject.SetActive(on);
            if (!on) return;
            float high = Mathf.Max(24, seen * seen / body), along = Mathf.Clamp01(scroll.content.anchoredPosition.y / (body - seen));
            RectTransform of = window;
            HudKit.PlaceTopLeft(thumb.rectTransform, of.anchoredPosition.x + wide + 9, -of.anchoredPosition.y + along * (seen - high), new Vector2(3, high));
        }

        /// <summary>A quiet head and what it is about; nothing where there is nothing to say.</summary>
        float Part(string head, string says, float h, float width, float size = 0, Color? tone = null)
        {
            if (string.IsNullOrEmpty(says)) return h;
            h = Put(head, Small, FrontierUi.Quiet, h, width) + 2;
            return Put(says, size > 0 ? size : Usual, tone ?? FrontierUi.Plain, h, width) + 15;
        }

        float OfIdea(float width)
        {
            float h = Put("How well tested", Small, FrontierUi.Quiet, 0, width) + 2;
            h = Put(WinsLayer.Tally(idea), Large, FrontierUi.Bright, h, width) + 8;
            // all its tests in one road, the oldest first, as in the rows of the picture; below it the newest come first, so the road says its years
            int n = idea.tests.Length;
            if (n > 0)
            {
                bool years = n > 1 && idea.tests[0].year > 0;
                float own = years ? 2.7f * Small : 0, step = Mathf.Min(34, (width - 2 * own + 4) / n), high = 1.2f * Small;
                if (years)
                {
                    Put(idea.tests[0].year.ToString(), Small, FrontierUi.Quiet, h, width);
                    if (idea.tests[n - 1].year != idea.tests[0].year) Put(idea.tests[n - 1].year.ToString(), Small, FrontierUi.Quiet, h, width, own + n * step + 2);
                }

                for (int i = 0; i < n; i++) Bar(own + i * step, h + 0.5f * high - 4.5f, step - 4, 9, Tone(idea.tests[i]));
                h += high + 6;
            }

            // the tests are counted; the grade weighs them
            h = Put("Judged from them all: " + book.grades[idea.grade], Usual, FrontierUi.Plain, h, width) + 11;

            int first = all ? 0 : Mathf.Max(0, n - Newest - (n == Newest + 1 ? 1 : 0));
            for (int i = n - 1; i >= first; i--)
            {
                WinsBook.Test t = idea.tests[i];
                Bar(0, h + 2, 10, 13, Tone(t));
                string who = "<color=#FFFFFF>" + Begun(t.who) + ", " + t.year + "</color>" + (t.cases.Length > 0 ? "  " + t.cases : "");
                h = Link(who + (t.url.Length > 0 ? " \u203A" : ""), Small, FrontierUi.Quiet, h, width, Opens(t.url), Aside) + 1;
                h = Put(t.result, Usual, FrontierUi.Plain, h, width, Aside) + 10;
            }

            if (n > Newest + 1) h = More(first, " older tests \u203A", h, width);
            h += 11;
            h = Part("The best case against it", idea.against, h, width);
            h = Part("What one would do by it", idea.deed, h, width, Large, FrontierUi.Bright);
            h = Part("When it holds", idea.when.Length > 0 ? "\u2248 " + idea.when : "", h, width);
            h = Part("What the present change does to it", idea.now, h, width);
            h = Part("What to watch", idea.watch, h, width);
            if (idea.url.Length > 0) h = Link("Source \u203A", Usual, FrontierUi.Plain, h, width, Opens(idea.url)) + 6;
            return h;
        }

        /// <summary>The way to what the card does not show at first, and back.</summary>
        float More(int many, string of, float h, float width) => Link(all ? "less" : many + of, Usual, FrontierUi.Bright, h, width, () =>
        {
            all = !all;
            FrontierCards.AskAgain();
        }, Aside) + 4;

        /// <summary>What we counted ourselves, at the head of a line; names keep their first letter as it is.</summary>
        static string Begun(string who) => who.StartsWith("our ", StringComparison.Ordinal) ? "O" + who.Substring(1) : who;

        static Color Tone(WinsBook.Test t) => t.speaks > 0 ? White : t.speaks < 0 ? Dark : Half;

        static Action Opens(string url) => string.IsNullOrEmpty(url) ? (Action)null : () => Application.OpenURL(url);

        float OfVoice(float width)
        {
            // where nothing was counted, why there is no record
            float h = Put(voice.counts.Length > 0 ? "What was counted" : voice.why, voice.counts.Length > 0 ? Small : Usual, voice.counts.Length > 0 ? FrontierUi.Quiet : FrontierUi.Plain, 0, width) + 4;
            int shown = all || voice.counts.Length <= Counted + 1 ? voice.counts.Length : Counted;
            for (int i = 0; i < shown; i++)
            {
                WinsBook.Count c = voice.counts[i];
                // solid where others counted, hollow where they counted themselves
                Bar(0, h + 5, 13, 10, voice.grade == book.Records[0] ? White : Half);
                if (c.home) Bar(2, h + 7, 9, 6, new Color(0.075f, 0.075f, 0.082f));
                h = Put(c.saysWhat.Length > 0 ? c.result + "  <color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + c.saysWhat + "</color>" : c.result, Usual, FrontierUi.Bright, h, width, Aside) + 1;
                h = Put(c.what, Small, FrontierUi.Quiet, h, width, Aside) + 1;
                if (c.against.Length > 0) h = Put("Beside it: " + c.against, Small, FrontierUi.Quiet, h, width, Aside) + 1;
                string by = c.Ours ? Begun(c.by) : (c.home ? "Counted at home: " : "Counted by others: ") + c.by;
                h = Link(by + (c.url.Length > 0 ? " \u203A" : ""), Small, FrontierUi.Quiet, h, width, Opens(c.url), Aside) + 13;
            }

            if (voice.counts.Length > Counted + 1) h = More(voice.counts.Length - Counted, " more counts \u203A", h, width);
            if (voice.says.Length == 0) return h - 6;
            h = Put("What they say, up to the end of 2027", Small, FrontierUi.Quiet, h + 4, width) + 4;
            int said = all || voice.says.Length <= Sayings + 1 ? voice.says.Length : Sayings;
            for (int i = 0; i < said; i++)
            {
                WinsBook.Said s = voice.says[i];
                string number = s.number.Length > 0 ? "<color=#FFFFFF>" + s.number + "</color>  " : "";
                h = Put(number + MonthsNumbers.Raised(s.text), Usual, FrontierUi.Plain, h, width) + 1;
                h = Link("by " + MonthsNumbers.Day(s.until) + ", said on " + MonthsNumbers.Day(s.said) + (s.url.Length > 0 ? " \u203A" : ""), Small, FrontierUi.Quiet, h, width, Opens(s.url)) + 11;
            }

            if (voice.says.Length > Sayings + 1) h = More(voice.says.Length - Sayings, " more statements \u203A", h, width);
            return h;
        }

        public override void Hide()
        {
            base.Hide();
            if (window != null) window.gameObject.SetActive(false);
            if (thumb != null) thumb.gameObject.SetActive(false);
        }
    }
}
