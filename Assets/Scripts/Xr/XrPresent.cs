using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Xr
{
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// What the hand menu offers while the present has the view, in place of the tour's chapters: the sentence of what one is looking at, the
    /// three ways to see it, the questions each of them answers, the year, the walk with its stops, and the laws. It presses the same switches as
    /// the screen's own rows.
    /// </summary>
    internal sealed class XrPresent
    {
        const float Row = 46f, Gap = 8f;

        // what is chosen is a light plate with dark words, as "Place me" on a screen
        static readonly Color Chosen = new Color(0.93f, 0.94f, 0.96f, 0.96f);

        readonly List<(Image back, TextMeshProUGUI word, Func<bool> on)> lit = new List<(Image, TextMeshProUGUI, Func<bool>)>();
        readonly List<(TextMeshProUGUI text, Func<string> says)> texts = new List<(TextMeshProUGUI, Func<string>)>();

        /// <summary>The present has the view, and no long tour speaks.</summary>
        public static bool Here => FrontierRoot.Ready && FrontierRoot.Here && GraphRoot.Instance != null && !GraphRoot.Instance.TourActive;

        /// <summary>What the rows hang on: when it changes they are built anew.</summary>
        public static int Key => !Here ? 0 : 1 + (int)FrontierMode.Now + (FrontierWalk.Running ? 4 : 0) + (FrontierLensBar.Asks(0) != null ? 8 : 0) + (NextState.Book != null ? 16 : 0);

        /// <summary>Puts the rows on the panel from y down and says where they end.</summary>
        public float Build(RectTransform panel, float y, float pad, float width)
        {
            lit.Clear();
            texts.Clear();
            float wide = width - 2 * pad;
            TextMeshProUGUI sentence = UiFactory.Text(panel, "Sentence", "", 19f, GraphStyle.TextDim, TextAlignmentOptions.TopLeft);
            sentence.textWrappingMode = TextWrappingModes.Normal;
            sentence.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad, y), new Vector2(wide, 74));
            texts.Add((sentence, () => FrontierReadout.Saying));
            y -= 74 + Gap;

            if (FrontierWalk.Running)
            {
                FrontierWalk walk = FrontierWalk.Current;
                y = Cells(panel, y, pad, wide, ("Back", walk.Back, null), ("Next", walk.Next, null), ("Leave", walk.Leave, null));
                return y;
            }

            // the ways to see it
            List<(string, Action, Func<bool>)> ways = new List<(string, Action, Func<bool>)>();
            for (int i = 0; i < FrontierModeBar.Modes.Length; i++)
            {
                Mode mode = (Mode)i;
                if (!FrontierMode.Has(mode)) continue;
                string label = mode == Mode.Why ? "Industry tree" : mode == Mode.Where ? "World map" : FrontierModeBar.Modes[i].word;
                ways.Add((label, () => FrontierMode.Now = mode, () => FrontierMode.Now == mode));
            }

            if (ways.Count > 1) y = Cells(panel, y, pad, wide, ways.ToArray()) - 6;

            // the questions of this one
            if (FrontierLensBar.Asks(0) != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    Lens lens = (Lens)i;
                    int asked = i;
                    y = Cells(panel, y, pad, wide, (FrontierLensBar.Asks(i), () => FrontierState.Ask(lens), () => (int)FrontierState.Lens == asked));
                }
            }
            else if (FrontierMode.Now == Mode.Next && NextState.Book != null)
            {
                List<(string, Action, Func<bool>)> first = new List<(string, Action, Func<bool>)> { ("Next year", NextState.OpenYear, () => NextState.Yearly) };
                if (NextPictures.Ready(NextPicture.Holds)) first.Insert(0, ("What holds", () => NextState.OpenPicture(NextPicture.Holds), () => NextState.Picture == NextPicture.Holds));
                if (NextPictures.Ready(NextPicture.Months)) first.Insert(0, ("Six months", () => NextState.OpenPicture(NextPicture.Months), () => NextState.Picture == NextPicture.Months));
                y = Cells(panel, y, pad, wide, first.ToArray());
                List<NextBook.Group> rivers = NextState.Book.Row;
                for (int i = 0; i < rivers.Count; i += 4)
                {
                    List<(string, Action, Func<bool>)> cells = new List<(string, Action, Func<bool>)>();
                    foreach (NextBook.Group g in rivers.GetRange(i, Mathf.Min(4, rivers.Count - i))) cells.Add((g.brief ?? g.name, () => NextState.Choose(g), () => !NextState.Away && NextState.Chosen == g));
                    y = Cells(panel, y, pad, wide, cells.ToArray());
                }

                y = Cells(panel, y, pad, wide, ("What happened?", NextState.Play, () => NextState.Happened), ("Only the forecast", NextState.Hide, () => !NextState.Happened));
            }

            y -= 6;
            // the year, one step back and one on
            TextMeshProUGUI year = null;
            y = Cells(panel, y, pad, wide, out Button[] made, ("Earlier", () => Turn(-1), null), ("", () => FrontierState.Year = FrontierState.Today, null), ("Later", () => Turn(1), null));
            year = made[1].GetComponentInChildren<TextMeshProUGUI>();
            texts.Add((year, () => Mathf.RoundToInt(FrontierState.Year).ToString(CultureInfo.InvariantCulture)));

            // what else there is
            List<(string, Action, Func<bool>)> last = new List<(string, Action, Func<bool>)> { ("Show me around", () => FrontierWalk.Current?.Begin(), null) };
            if (FrontierMode.Now == Mode.Why && ChainLaws.All.Count > 0) last.Add(("The laws", Law, () => ChainLaws.Law != null));
            last.Add(("From the start", () => FrontierMode.Open(), null));
            return Cells(panel, y, pad, wide, last.ToArray());
        }

        /// <summary>A law after the other; after the last one the tree has its place back.</summary>
        static void Law()
        {
            if (ChainLaws.Law == null) ChainLaws.Open(0);
            else if (ChainLaws.Now + 1 < ChainLaws.All.Count) ChainLaws.Go(1);
            else ChainLaws.Close();
        }

        /// <summary>To the next year this way of seeing knows; where it knows every one, five at a time.</summary>
        static void Turn(int by)
        {
            int year = Mathf.RoundToInt(FrontierState.Year);
            int[] stops = FrontierMode.Stops;
            if (stops == null)
            {
                int to = by > 0 ? (year / 5 + 1) * 5 : (year - 1) / 5 * 5, today = Mathf.RoundToInt(FrontierState.Today);
                if (year < today && to > today || year > today && to < today) to = today;
                FrontierState.Year = to;
                return;
            }

            int at = 0;
            for (int i = 0; i < stops.Length; i++)
            {
                if (Mathf.Abs(stops[i] - year) < Mathf.Abs(stops[at] - year)) at = i;
            }

            FrontierState.Year = stops[Mathf.Clamp(at + by, 0, stops.Length - 1)];
        }

        float Cells(RectTransform panel, float y, float pad, float wide, params (string word, Action act, Func<bool> on)[] cells) => Cells(panel, y, pad, wide, out _, cells);

        float Cells(RectTransform panel, float y, float pad, float wide, out Button[] made, params (string word, Action act, Func<bool> on)[] cells)
        {
            float w = (wide - Gap * (cells.Length - 1)) / cells.Length;
            made = new Button[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                Button b = made[i] = UiFactory.Button(panel, "Button " + cells[i].word, cells[i].word, 18f, cells[i].act);
                ((RectTransform)b.transform).Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(pad + i * (w + Gap), y), new Vector2(w, Row));
                if (cells[i].on != null) lit.Add((b.GetComponent<Image>(), b.GetComponentInChildren<TextMeshProUGUI>(), cells[i].on));
            }

            return y - Row - Gap;
        }

        public void Refresh()
        {
            foreach ((Image back, TextMeshProUGUI word, Func<bool> on) in lit)
            {
                bool chosen = on();
                Color c = chosen ? Chosen : UiFactory.ButtonColor;
                if (back.color == c) continue;
                back.color = c;
                word.color = chosen ? GraphStyle.Background : GraphStyle.Text;
            }

            foreach ((TextMeshProUGUI text, Func<string> says) in texts)
            {
                string now = says() ?? "";
                if (text.text != now) text.text = now;
            }
        }
    }

    /// <summary>
    /// The sentence of what one is looking at, for a while whenever it changes: in a headset the screen's own words are gone, and the hand menu is
    /// not always up. Nothing to press.
    /// </summary>
    internal sealed class XrWords : MonoBehaviour
    {
        const float Stays = 9f;

        TextMeshProUGUI text;
        XrMenu menu;
        string said;
        float since = Stays, light;

        void Start()
        {
            menu = GetComponent<XrMenu>();
            Canvas canvas = UiFactory.CreateCanvas("XR Words", 45, transform);
            text = UiFactory.Text(canvas.transform, "Sentence", "", 30f, GraphStyle.Text, TextAlignmentOptions.Bottom);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(900, 130));
            text.alpha = 0;
        }

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            string now = XrPresent.Here ? FrontierReadout.Saying : null;
            if (string.IsNullOrEmpty(now)) now = null;
            if (now != said && light <= 0)
            {
                said = now;
                since = 0;
                text.text = said ?? "";
            }

            since += dt;
            // the menu says the same while it is up
            bool on = said != null && now == said && (since < Stays || FrontierWalk.Running) && (menu == null || menu.Hidden);
            light = Mathf.MoveTowards(light, on ? 1 : 0, dt * (on ? 1.6f : 3f));
            if (!Mathf.Approximately(text.alpha, light)) text.alpha = light;
        }
    }
}
