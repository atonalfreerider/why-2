using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The rail on the card of a forecast of "What we said", with three marks: our range as loose grain, the simple guess as
    /// one thin line, what came as a solid stone (none while nothing has). Under it the three are named with their numbers,
    /// and after them what a language model said. One rail for all cards: made once, laid out for the plate it shows.
    /// </summary>
    internal sealed class SaidRail : ICardPart
    {
        const int Grains = 34;
        const float RailHigh = 34, KeyIndent = 20, KeySize = 15, QuietSize = 13.5f;

        /// <summary>Its width on a wide screen's card.</summary>
        public float Wide => 420;

        SaidBook.Plate plate;
        RectTransform box, rail;
        Image line, simple, stone, stoneHole;
        readonly Image[] grains = new Image[Grains];
        TextMeshProUGUI left, right, nearer;
        readonly TextMeshProUGUI[] keys = new TextMeshProUGUI[3];
        RectTransform grainMark, lineMark, stoneMark;
        TextMeshProUGUI model, judged;

        /// <summary>The colour of a tier as it can be read on the dark: matter, life, mind, the steel of states.</summary>
        public static Color Ink(int tier) => tier == 0 ? new Color(1f, 0.40f, 0.32f) : tier == 1 ? new Color(0.34f, 0.84f, 0.42f) : tier == 2 ? new Color(0.45f, 0.62f, 1f)
            : new Color(0.62f, 0.72f, 0.88f);

        public void Show(SaidBook.Plate p) => plate = p;

        internal static Image Block(Transform parent, string name, Color color)
        {
            Image image = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Words(Transform parent, string name, float size, Color color)
        {
            TextMeshProUGUI t = FrontierUi.Bare(HudKit.Line(parent, name, "", size, color, FontStyles.Normal, TextAlignmentOptions.TopLeft));
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>A square stood on its corner: the stones of the rail.</summary>
        internal static Image Diamond(Transform parent, string name, Color color)
        {
            Image image = Block(parent, name, color);
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            return image;
        }

        void Make(RectTransform card)
        {
            box = UiFactory.Rect(card, "Rail");
            rail = UiFactory.Rect(box, "Marks");
            line = Block(rail, "Line", new Color(0.62f, 0.64f, 0.70f, 0.35f));
            for (int i = 0; i < Grains; i++) grains[i] = Diamond(rail, "Grain", Color.white);
            simple = Block(rail, "Simple", Color.white);
            stone = Diamond(rail, "Came", Color.white);
            left = Words(rail, "Left", QuietSize, FrontierUi.Quiet);
            right = Words(rail, "Right", QuietSize, FrontierUi.Quiet);
            right.alignment = TextAlignmentOptions.TopRight;
            grainMark = UiFactory.Rect(box, "Ours");
            for (int i = 0; i < 4; i++) Diamond(grainMark, "Grain", Color.white);
            lineMark = Block(box, "Simple guess", Color.white).rectTransform;
            stoneMark = Diamond(box, "What came", Color.white).rectTransform;
            stoneHole = Block(stoneMark, "Hole", new Color(0.075f, 0.075f, 0.082f));
            stoneHole.rectTransform.Fill(2, 2, 2, 2);
            for (int i = 0; i < keys.Length; i++) keys[i] = Words(box, "Key", KeySize, FrontierUi.Plain);
            nearer = Words(box, "Nearer", KeySize, FrontierUi.Bright);
            model = Words(box, "Model", QuietSize, FrontierUi.Quiet);
            judged = Words(box, "Judged", QuietSize, FrontierUi.Quiet);
        }

        public float Build(RectTransform card, float x, float y, float width)
        {
            if (box == null) Make(card);
            if (box.parent != card) box.SetParent(card, false);
            box.gameObject.SetActive(true);
            SaidBook.Plate p = plate;
            SaidBook.Rail r = p.rail;
            Color ink = Ink(p.tier);

            // the rail: a hairline with the grain of our range on it
            const float Inset = 8;
            float run = width - 2 * Inset, mid = 0.5f * RailHigh;
            float At(float share) => Inset + share * run;
            HudKit.PlaceTopLeft(line.rectTransform, Inset, mid - 1, new Vector2(run, 2));
            float ours = r.mid ?? 0.5f;
            for (int i = 0; i < Grains; i++)
            {
                // grains over the range, closer together in its middle half; a chance has no range and gathers its grain at its own place
                float share = (i + 0.5f) / Grains, u;
                if (r.lo.HasValue)
                {
                    float a = r.lo.Value, b = r.q1 ?? Mathf.Lerp(a, ours, 0.55f), c = r.q3 ?? Mathf.Lerp(ours, r.hi.Value, 0.45f), d = r.hi.Value;
                    u = share < 0.2f ? Mathf.Lerp(a, b, share / 0.2f) : share < 0.8f ? Mathf.Lerp(b, c, (share - 0.2f) / 0.6f) : Mathf.Lerp(c, d, (share - 0.8f) / 0.2f);
                }
                else
                {
                    float s = 2 * share - 1;
                    u = Mathf.Clamp01(ours + 0.012f * s);
                }

                // loose: a little up and down, each tilted its own way
                float jump = Mathf.Repeat(i * 0.6180339f, 1) - 0.5f, turn = Mathf.Repeat(i * 0.4142135f, 1), side = r.lo.HasValue ? 5.5f : 4.5f;
                RectTransform g = grains[i].rectTransform;
                g.anchorMin = g.anchorMax = new Vector2(0, 1);
                g.pivot = new Vector2(0.5f, 0.5f);
                g.anchoredPosition = new Vector2(At(u), -(mid + 13 * jump));
                g.sizeDelta = new Vector2(side, side);
                g.localRotation = Quaternion.Euler(0, 0, 20 + 50 * turn);
                grains[i].color = Color.Lerp(ink, Color.white, 0.25f * turn);
            }

            simple.gameObject.SetActive(r.simple.HasValue);
            if (r.simple.HasValue) HudKit.PlaceTopLeft(simple.rectTransform, At(Mathf.Clamp01(r.simple.Value)) - 1, mid - 15, new Vector2(2, 30));
            stone.gameObject.SetActive(r.came.HasValue);
            if (r.came.HasValue)
            {
                RectTransform s = stone.rectTransform;
                s.anchorMin = s.anchorMax = new Vector2(0, 1);
                s.pivot = new Vector2(0.5f, 0.5f);
                s.anchoredPosition = new Vector2(At(Mathf.Clamp01(r.came.Value)), -mid);
                s.sizeDelta = new Vector2(15, 15);
            }

            // the numbers at the rail's ends: of a range its ends, of a chance 0 and 100
            float h = RailHigh;
            left.text = r.left;
            right.text = r.right;
            Vector2 la = HudKit.Measure(left, r.left), ra = HudKit.Measure(right, r.right);
            float lx = r.lo.HasValue ? Mathf.Clamp(At(r.lo.Value) - 0.5f * la.x, 0, width - la.x - ra.x - 12) : 0;
            float rx = r.hi.HasValue ? Mathf.Clamp(At(r.hi.Value) - 0.5f * ra.x, lx + la.x + 12, width - ra.x) : width - ra.x;
            HudKit.PlaceTopLeft(left.rectTransform, lx, h, la);
            HudKit.PlaceTopLeft(right.rectTransform, rx, h, ra);
            h += la.y + 10;
            HudKit.PlaceTopLeft(rail, 0, 0, new Vector2(width, h));

            // which mark is which, with its number
            string was = p.came ?? "not read yet";
            keys[0].text = "Ours: " + p.ours + ".";
            keys[1].text = "Simple guess: " + p.simple + ".";
            keys[2].text = "What came: " + (p.came == null ? was + "." : was);
            for (int i = 0; i < 3; i++)
            {
                Vector2 size = FrontierUi.Balanced(keys[i], width - KeyIndent);
                HudKit.PlaceTopLeft(keys[i].rectTransform, KeyIndent, h, size);
                Mark(i, h + 10);
                h += size.y + 6;
            }

            string verdict = p.came == null ? "" : p.nearer == null ? "Neither was nearer than the other." : p.nearer == true ? "We were nearer than the simple guess." : "We were not nearer than the simple guess.";
            h += Line(nearer, verdict, h);
            float Line(TextMeshProUGUI t, string text, float at)
            {
                t.gameObject.SetActive(text.Length > 0);
                if (text.Length == 0) return 0;
                t.text = text;
                Vector2 size = FrontierUi.Balanced(t, width);
                HudKit.PlaceTopLeft(t.rectTransform, 0, at + 2, size);
                return size.y + 8;
            }

            h += Line(model, p.model, h);
            h += Line(judged, p.judged, h);
            HudKit.PlaceTopLeft(box, x, y, new Vector2(width, h));
            return h;
        }

        /// <summary>The small sign before a key line: a few grains, a thin line, a stone (hollow while nothing came).</summary>
        void Mark(int i, float y)
        {
            Color ink = Ink(plate.tier);
            if (i == 0)
            {
                HudKit.PlaceTopLeft(grainMark, 0, y - 7, new Vector2(14, 14));
                for (int k = 0; k < grainMark.childCount; k++)
                {
                    RectTransform g = (RectTransform)grainMark.GetChild(k);
                    g.anchorMin = g.anchorMax = new Vector2(0, 1);
                    g.pivot = new Vector2(0.5f, 0.5f);
                    g.anchoredPosition = new Vector2(2.5f + k * 3.5f, -(7 + (k % 2 == 0 ? -2.5f : 2.5f)));
                    g.sizeDelta = new Vector2(4, 4);
                    g.GetComponent<Image>().color = ink;
                }
            }
            else if (i == 1) HudKit.PlaceTopLeft(lineMark, 6, y - 8, new Vector2(2, 16));
            else
            {
                stoneMark.anchorMin = stoneMark.anchorMax = new Vector2(0, 1);
                stoneMark.pivot = new Vector2(0.5f, 0.5f);
                stoneMark.anchoredPosition = new Vector2(7, -y);
                stoneMark.sizeDelta = new Vector2(10, 10);
                stoneMark.GetComponent<Image>().color = plate.came == null ? new Color(1, 1, 1, 0.6f) : Color.white;
                // empty until something has come
                stoneHole.enabled = plate.came == null;
            }
        }

        public void Hide()
        {
            if (box != null) box.gameObject.SetActive(false);
        }

        public void Tick(float dt) { }
    }
}
