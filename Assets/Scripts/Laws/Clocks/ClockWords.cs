using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The words of one picture of the old clocks. Each has a place in the picture, in canvas units from its top left, and comes at a moment
    /// of the picture's clock. They are laid on the screen over the places they name, so they keep their size however near the view is.
    /// Built when a picture is built; a frame in which nothing moves changes nothing here.
    /// </summary>
    sealed class ClockWords
    {
        public sealed class Word
        {
            public TextMeshProUGUI Text;

            /// <summary>Fades the word whole: a sign from a second font is drawn by a child of its own, which the word's alpha would miss.</summary>
            public CanvasGroup Whole;
            public Vector2 At, Pivot, Size;

            /// <summary>Stands on the screen where it is said, not over a place of the picture.</summary>
            public bool Fixed;

            /// <summary>Comes at this second of the picture's clock and goes at that; the least it is seen is Floor.</summary>
            public float From, Until = 1e9f, Alpha = 1, Floor;

            public int Id = -1;
            public float Shown = -1;
        }

        readonly RectTransform sheet;
        readonly List<Word> words = new List<Word>();
        int used;

        public ClockWords(Transform parent, string name)
        {
            sheet = UiFactory.Rect(parent, name).Fill();
        }

        public int Count => used;

        public Word this[int i] => words[i];

        public void Clear()
        {
            used = 0;
            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].Text.gameObject.activeSelf) words[i].Text.gameObject.SetActive(false);
            }
        }

        /// <summary>A word, or a few lines where wrap says how wide they may be. pivot: which point of its box lies at the place (0 0 its
        /// lower left, 0.5 0.5 its middle).</summary>
        public Word Say(string text, float size, Color color, Vector2 at, Vector2 pivot, float wrap = 0, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool bold = false)
        {
            if (used == words.Count)
            {
                TextMeshProUGUI made = FrontierUi.Bare(HudKit.Line(sheet, "Word", "", size, color, FontStyles.Normal, align));
                words.Add(new Word { Text = made, Whole = made.gameObject.AddComponent<CanvasGroup>() });
            }

            Word w = words[used++];
            TextMeshProUGUI t = w.Text;
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            t.textWrappingMode = wrap > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.lineSpacing = -4;
            // before it is measured: bold is wider
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.text = text;
            w.Size = wrap > 0 ? FrontierUi.Balanced(t, wrap) : HudKit.Measure(t, text);
            // evening out the lines must not make them narrower than a word, or the word is broken in two
            if (wrap > 0 && w.Size.x < wrap)
                foreach (string one in text.Split(' ', '\n'))
                    w.Size.x = Mathf.Max(w.Size.x, Mathf.Min(wrap, Mathf.Ceil(HudKit.Measure(t, one).x) + 2));
            w.At = at;
            w.Pivot = pivot;
            w.Fixed = false;
            w.From = 0;
            w.Until = 1e9f;
            w.Alpha = 1;
            w.Floor = 0;
            w.Id = -1;
            w.Shown = -1;
            RectTransform r = t.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = pivot;
            r.sizeDelta = w.Size;
            return w;
        }

        /// <summary>How large the letters stand that belong to the picture.</summary>
        float size = 1;

        /// <summary>The box a word takes on the screen, in pixels from the lower left.</summary>
        public Rect OnScreen(Word w, float scale)
        {
            Vector2 whole = (w.Fixed ? 1 : size) * w.Size;
            return new Rect((w.Text.rectTransform.anchoredPosition - Vector2.Scale(w.Pivot, whole)) * scale, whole * scale);
        }

        /// <summary>The box a word takes in the picture, from the top left.</summary>
        public static Rect Box(Word w) => new Rect(w.At.x - w.Pivot.x * w.Size.x, w.At.y - (1 - w.Pivot.y) * w.Size.y, w.Size.x, w.Size.y);

        /// <summary>Lays the words over their places: a place of the picture through the picture's own transform and the camera.</summary>
        /// <param name="drawn">How far those that stand on the screen itself move to the left.</param>
        /// <param name="letters">How large the letters of the picture are: smaller where the picture has made room for a card, or its rows would touch.</param>
        public void Place(Camera cam, Transform picture, ClockMesh mesh, float scale, float canvasHigh, float drawn = 0, float letters = 1)
        {
            size = letters;
            for (int i = 0; i < used; i++)
            {
                Word w = words[i];
                Vector2 p;
                if (w.Fixed || cam == null) p = new Vector2(w.At.x - (w.Fixed ? drawn : 0), canvasHigh - w.At.y);
                else
                {
                    Vector3 s = cam.WorldToScreenPoint(picture.TransformPoint(mesh.Place(w.At.x, w.At.y)));
                    p = s.z > 0 ? new Vector2(s.x / scale, s.y / scale) : new Vector2(-4000, -4000);
                }

                float grown = w.Fixed ? 1 : letters;
                if (w.Text.rectTransform.localScale.x != grown) w.Text.rectTransform.localScale = new Vector3(grown, grown, 1);
                // whole pixels, or the letters swim
                w.Text.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x * scale) / scale, Mathf.Round(p.y * scale) / scale);
            }
        }

        /// <summary>Each word as strong as its moment says.</summary>
        /// <param name="under">Where on the screen something lies over the picture, from the lower left; nothing when it has no width.</param>
        public void Fade(float time, float show, int hot, Rect under = default)
        {
            for (int i = 0; i < used; i++)
            {
                Word w = words[i];
                float a = Mathf.Clamp01((time - w.From) / 0.45f);
                if (time > w.Until) a = Mathf.Clamp01(1 - (time - w.Until) / 0.3f);
                a = Mathf.Max(a, w.Floor) * w.Alpha;
                if (hot >= 0 && w.Id >= 0 && w.Id != hot) a *= 0.45f;
                bool covered = under.width > 0 && (w.Fixed || new Rect(w.Text.rectTransform.anchoredPosition - size * Vector2.Scale(w.Pivot, w.Size), size * w.Size).Overlaps(under));
                a *= covered ? 0 : show;
                if (Mathf.Abs(a - w.Shown) < 0.004f && !(a <= 0 && w.Shown > 0)) continue;
                w.Shown = a;
                w.Whole.alpha = a;
            }
        }
    }
}
