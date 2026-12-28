using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The drawing in a card of what was forecast and locked: planks and sentences from the top down. What has been measured is a closed
    /// plank; what may come is the same plank in pieces that stand apart and move by a hair. All sentences come ready from the data.
    /// </summary>
    internal abstract class ComingPart : ICardPart
    {
        public abstract float Wide { get; }

        /// <summary>Upright the card may only be so tall that the map stays above it: then it has two sides, and this is the one that shows.</summary>
        public int Side;

        /// <summary>Whether it was laid out for an upright screen.</summary>
        protected bool Upright { get; private set; }

        protected static readonly Color Plain = FrontierUi.Plain, Quiet = FrontierUi.Quiet, Bright = FrontierUi.Bright;

        RectTransform root;
        readonly List<TextMeshProUGUI> texts = new List<TextMeshProUGUI>(24);
        int used;
        string drawn;
        float height, clock;

        /// <summary>What has been measured and the ground it stands on; what may come, in three lots that move apart; the middles, over all.</summary>
        protected ComingFacets Solid, Front;

        protected readonly ComingFacets[] Loose = new ComingFacets[3];

        // ranges that grow out of something that stands: each starts so far beside its place, on what it came from
        readonly ComingFacets[] columns = new ComingFacets[3];
        readonly float[] from = new float[3];
        float grown = 1;
        string subject;

        /// <summary>Seconds the ranges take to come out.</summary>
        const float Growing = 0.55f;

        /// <summary>Whose card it is: when that changes its ranges grow anew.</summary>
        protected abstract string Subject { get; }

        /// <summary>The sheet of the <paramref name="k"/>-th range, which comes from <paramref name="beside"/> (canvas units, across).</summary>
        protected ComingFacets Column(int k, float beside)
        {
            from[k] = beside;
            return columns[k];
        }

        /// <summary>What it now shows, as one word: it is drawn anew only when this changes.</summary>
        protected abstract string Key { get; }

        /// <summary>Draws all of it, so wide; returns how high it got.</summary>
        protected abstract float Draw(float width);

        public float Build(RectTransform card, float left, float y, float width)
        {
            if (root == null)
            {
                root = UiFactory.Rect(card, "Coming");
                Solid = ComingFacets.New(root, "Solid");
                for (int i = 0; i < Loose.Length; i++) Loose[i] = ComingFacets.New(root, "Loose " + i);
                for (int i = 0; i < columns.Length; i++) columns[i] = ComingFacets.New(root, "Range " + i);
                Front = ComingFacets.New(root, "Middles");
                // what drifts is batched apart from the card
                root.gameObject.AddComponent<Canvas>();
            }

            root.gameObject.SetActive(true);
            HudKit.PlaceTopLeft(root, left, y, new Vector2(width, height));
            // turned the other way, it has other sides and other buttons: the card is written anew. This is seen here, for the old card is
            // laid out on the turned screen before any Tick
            if (drawn != null && Upright != ScreenLayout.IsPortrait) FrontierCards.AskAgain();
            Upright = ScreenLayout.IsPortrait;
            string key = Key + "|" + width + (Upright ? "|" + Side : "");
            if (key != drawn)
            {
                drawn = key;
                Solid.Clear();
                foreach (ComingFacets f in Loose) f.Clear();
                foreach (ComingFacets f in columns) f.Clear();
                Front.Clear();
                used = 0;
                height = Draw(width);
                for (int i = used; i < texts.Count; i++) texts[i].gameObject.SetActive(false);
                root.sizeDelta = new Vector2(width, height);
            }

            if (subject != Subject)
            {
                subject = Subject;
                grown = 0;
                Drift();
            }

            return height;
        }

        public void Hide()
        {
            subject = null;
            if (root != null) root.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (root == null) return;
            clock += dt;
            grown = Mathf.MoveTowards(grown, 1, dt / Growing);
            Drift();
        }

        /// <summary>What is loose moves by a hair, and a range that is still coming out stands that much nearer to what it came from.</summary>
        void Drift()
        {
            float left = 1 - Mathf.SmoothStep(0, 1, grown);
            for (int i = 0; i < Loose.Length; i++)
            {
                float a = 0.9f * clock + 2.1f * i;
                Vector2 by = new Vector2(1.4f * Mathf.Sin(a), 0.8f * Mathf.Sin(0.7f * a + i));
                Loose[i].rectTransform.anchoredPosition = by;
                columns[i].rectTransform.anchoredPosition = new Vector2(from[i] * left + by.x, by.y);
            }
        }

        // ---------------------------------------------------------------- words

        TextMeshProUGUI Next(float size, Color color, TextAlignmentOptions align)
        {
            if (used == texts.Count) texts.Add(UiFactory.Text(root, "Words " + used, "", size, color));
            TextMeshProUGUI t = texts[used++];
            t.gameObject.SetActive(true);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            return t;
        }

        /// <summary>A paragraph at (x, y), no wider than given; returns its height.</summary>
        protected float Say(string words, float x, float y, float width, float size, Color color)
        {
            if (string.IsNullOrEmpty(words)) return 0;
            TextMeshProUGUI t = Next(size, color, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.text = words;
            Vector2 box = FrontierUi.Balanced(t, width);
            HudKit.PlaceTopLeft(t.rectTransform, x, y, box);
            return box.y;
        }

        /// <summary>One short word or number in one line; <paramref name="at"/>: 0 it starts at x, 0.5 it is centred there, 1 it ends there.</summary>
        protected TextMeshProUGUI Mark(string word, float x, float y, float at, float size, Color color)
        {
            TextMeshProUGUI t = Next(size, color, TextAlignmentOptions.TopLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.text = word;
            Vector2 box = HudKit.Measure(t, word);
            HudKit.PlaceTopLeft(t.rectTransform, Mathf.Round(Mathf.Clamp(x - at * box.x, 0, Mathf.Max(0, root.sizeDelta.x - box.x))), Mathf.Round(y), box);
            return t;
        }

        /// <summary>Moves a word along its line so that it lies wholly left of <paramref name="right"/> or right of <paramref name="left"/>.</summary>
        protected void Clear(TextMeshProUGUI word, float left, float right)
        {
            RectTransform r = word.rectTransform;
            Vector2 at = r.anchoredPosition;
            at.x = Mathf.Round(Mathf.Clamp(Mathf.Min(Mathf.Max(at.x, left), right - r.sizeDelta.x), 0, Mathf.Max(0, root.sizeDelta.x - r.sizeDelta.x)));
            r.anchoredPosition = at;
        }

        protected void Room(float width) => root.sizeDelta = new Vector2(width, root.sizeDelta.y);

        // ---------------------------------------------------------------- shapes

        protected static float Chance(int i, int j, uint seed) => FrontierLand.Hash(i, j, seed);

        /// <summary>
        /// A hundred small facets in ten rows, as many in their places as the chance in a hundred, counted from the left top; the others are
        /// loose beside their places. Returns the side of the block.
        /// </summary>
        protected float Hundred(float x, float y, float chance, Color tier, int seed, float cell = 6)
        {
            int sit = chance <= 0 ? 0 : chance >= 1 ? 100 : Mathf.Clamp(Mathf.RoundToInt(100 * chance), 1, 99);
            for (int i = 0; i < 100; i++)
            {
                Vector2 at = new Vector2(x + (i % 10 + 0.5f) * cell, y + (i / 10 + 0.5f) * cell);
                if (i < sit)
                {
                    Solid.Plank(at, cell - 0.9f, cell - 0.9f, 0, 0, tier, 1.22f + 0.2f * (Chance(i, seed, 43u) - 0.5f));
                    continue;
                }

                Vector2 off = new Vector2(Chance(i, seed, 45u) - 0.5f, Chance(i, seed, 47u) - 0.5f) * 0.55f * cell;
                Loose[i % 3].Plank(at + off, 0.52f * cell, 0.52f * cell, 0, 90 * Chance(i, seed, 49u), tier, 0.62f);
            }

            return 10 * cell;
        }
    }
}
