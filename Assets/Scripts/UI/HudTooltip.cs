using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Why.UI
{
    /// <summary>
    /// A small panel that follows the mouse and explains what is under it: an anchor's label (bold), its
    /// level and time, and its blurb wrapped to at most <see cref="MaxWidth"/>. It takes no input, is kept fully
    /// on screen, and stands on that side of the cursor where it covers neither the thing nor its name.
    /// Held by a click or a tap (<see cref="Hold"/>) it stays beside the thing, with a word that leads there and a cross.
    /// </summary>
    public sealed class HudTooltip
    {
        const float MaxWidth = 360f;
        const float MinWidth = 140f;
        const float CursorOffset = 18f;
        const float LineGap = 4f;

        /// <summary>The word that leads there: its height, and how large the cross at the corner is to the finger.</summary>
        const float GoHigh = 30, CrossWide = 34;

        readonly RectTransform rect;
        readonly TextMeshProUGUI title, meta, body;
        readonly Image ground;
        readonly UiFade fade;
        object source;
        Button go, cross;
        Action goes, drops;
        int side = -1;

        /// <summary>It stays where a click put it, until it is let go.</summary>
        public bool Held { get; private set; }

        public HudTooltip(Transform parent)
        {
            // as dark as the card of an equation (RootsWords), and no more see-through: names behind it would run into its own words
            ground = UiFactory.Panel(parent, "Tooltip", new Color(0.03f, 0.03f, 0.034f, 1), false);
            ground.pixelsPerUnitMultiplier = HudKit.CornerScale;
            rect = ground.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;

            title = MakeText("Title", HudKit.SizeBody + 1, GraphStyle.Text, FontStyles.Bold);
            meta = MakeText("Meta", HudKit.SizeSmall - 0.5f, GraphStyle.TextDim, FontStyles.Normal);
            body = MakeText("Body", HudKit.SizeSmall, new Color(GraphStyle.Text.r, GraphStyle.Text.g, GraphStyle.Text.b, 0.82f),
                FontStyles.Normal);
            body.lineSpacing = 4;

            fade = new UiFade(rect.gameObject, 0, 9f, true);
        }

        TextMeshProUGUI MakeText(string name, float size, Color color, FontStyles style)
        {
            TextMeshProUGUI t = UiFactory.Text(rect, name, "", size, color, TextAlignmentOptions.TopLeft, style);
            t.richText = false; // anchor names and blurbs are data, never markup
            return t;
        }

        /// <summary>True while showing (or fading in) the content registered under this key.</summary>
        public bool IsShowing(object key) => ReferenceEquals(source, key) && fade.Shown;

        /// <summary>Show an anchor (label, level and time span, blurb) under a key (e.g. the hovered label).</summary>
        public void ShowAnchor(object key, Anchor anchor, string fallbackLabel)
        {
            if (IsShowing(key)) return;
            string label = string.IsNullOrEmpty(anchor.Label) ? fallbackLabel : anchor.Label;

            // "time:" and "now" anchors are moments on the axis, not things of a level
            bool moment = anchor.Key == "now" || anchor.Key.StartsWith("time:", StringComparison.Ordinal);
            string level = moment ? null : HudKit.LevelName(anchor.Level);
            string time = anchor.Key.StartsWith("figure:", StringComparison.Ordinal) ? "" : TimeSpan(anchor); // a person's title has the years
            if (string.Equals(time, label, StringComparison.OrdinalIgnoreCase)) time = "";
            string metaText = level == null ? time : time.Length == 0 ? level.ToUpperInvariant()
                : level.ToUpperInvariant() + "    " + time;
            Show(key, label, metaText, anchor.Blurb);
        }

        /// <summary>Show free text (e.g. a view preset's title and subtitle) under a key; <paramref name="powers"/>: its second line is the app's own and may raise a number.</summary>
        public void Show(object key, string heading, string metaText, string bodyText, bool powers = false)
        {
            if (IsShowing(key)) return;
            source = key;
            meta.richText = powers;
            fade.Show(true); // activates the panel before its text is measured
            title.text = heading ?? "";
            meta.text = metaText ?? "";
            Body(bodyText ?? "");
            Free();
            Layout();
        }

        /// <summary>The words are data, never markup; only a power of ten ("10^-12") is raised, as people write it.</summary>
        void Body(string words)
        {
            bool powers = words.Contains("10^");
            body.richText = powers;
            body.text = powers ? Power.Replace(words.Replace('<', '\u2039'), m => "10" + Matter.SpaceLod.Raised(m.Groups[1].Value)) : words;
        }

        static readonly System.Text.RegularExpressions.Regex Power = new System.Text.RegularExpressions.Regex(@"10\^(-?\d+)");

        /// <summary>The card of what is shown stays, takes clicks, and gets a word that leads there (null: none) and a cross.</summary>
        public void Hold(string there, Action onGo, Action onDrop)
        {
            if (cross == null)
            {
                go = HudKit.Button(rect, "Go", "", HudKit.SizeBody, () => goes?.Invoke());
                cross = HudKit.Button(rect, "Close", "\u00d7", HudKit.SizeTitle, () => drops?.Invoke());
                ((Image)cross.targetGraphic).color = Color.clear;
            }

            goes = onGo;
            drops = onDrop;
            Held = true;
            ground.raycastTarget = true;
            side = -1;
            go.gameObject.SetActive(there != null);
            cross.gameObject.SetActive(true);
            if (there != null) go.GetComponentInChildren<TextMeshProUGUI>(true).text = there;
            Layout();
        }

        void Free()
        {
            if (!Held) return;
            Held = false;
            ground.raycastTarget = false;
            go.gameObject.SetActive(false);
            cross.gameObject.SetActive(false);
        }

        /// <summary>Show free text that changes every frame (the scale probe): re-lays out while already showing.</summary>
        public void Update(object key, string heading, string metaText, string bodyText)
        {
            if (!IsShowing(key))
            {
                Show(key, heading, metaText, bodyText);
                return;
            }

            if (title.text != heading) title.text = heading ?? "";
            if (meta.text != metaText) meta.text = metaText ?? "";
            if (body.text != bodyText) body.text = bodyText ?? "";
            Layout();
        }

        public void Hide()
        {
            source = null;
            fade.Show(false);
        }

        /// <summary>Stand by the mouse (canvas units from the lower left), or, held, by the thing itself, and ease the fade.</summary>
        /// <param name="thing">What the thing and its name take of the screen: the card covers none of it if there is a side where it does not (no size: unknown).</param>
        public void Tick(Vector2 mouse, Vector2 canvasSize, float dt, Rect thing = default)
        {
            fade.Tick(dt);
            if (fade.Alpha <= 0 && !fade.Shown)
            {
                Free();
                return;
            }

            Vector2 size = rect.sizeDelta;
            Rect all = new Rect(HudKit.Gap, HudKit.Gap, Mathf.Max(size.x, canvasSize.x - 2 * HudKit.Gap), Mathf.Max(size.y, canvasSize.y - 2 * HudKit.Gap));
            bool known = thing.width > 0;
            // to the right and below, as a pointer hides it least; then the other corners, then beside the thing itself. Held, the side it took stays while it can
            int best = -1;
            float least = float.MaxValue;
            for (int i = Held && known ? 4 : 0; i < (known ? 8 : 4); i++)
            {
                float over = Over(i) - (i == side ? 1 : 0);
                if (over >= least) continue;
                least = over;
                best = i;
                if (over <= 0 && !Held) break;
            }

            side = best;
            Vector2 at = Into(At(best));
            rect.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));

            // the lower left corner at each side
            Vector2 At(int i) => i switch
            {
                0 => new Vector2(mouse.x + CursorOffset, mouse.y - CursorOffset - size.y),
                1 => new Vector2(mouse.x - CursorOffset - size.x, mouse.y - CursorOffset - size.y),
                2 => new Vector2(mouse.x + CursorOffset, mouse.y + CursorOffset),
                3 => new Vector2(mouse.x - CursorOffset - size.x, mouse.y + CursorOffset),
                4 => new Vector2(thing.xMax + HudKit.Gap, thing.center.y - 0.5f * size.y),
                5 => new Vector2(thing.xMin - HudKit.Gap - size.x, thing.center.y - 0.5f * size.y),
                6 => new Vector2(thing.center.x - 0.5f * size.x, thing.yMin - HudKit.Gap - size.y),
                _ => new Vector2(thing.center.x - 0.5f * size.x, thing.yMax + HudKit.Gap)
            };

            Vector2 Into(Vector2 p) => new Vector2(Mathf.Clamp(p.x, all.xMin, all.xMax - size.x), Mathf.Clamp(p.y, all.yMin, all.yMax - size.y));

            // how much is wrong with a side: what the screen's edge pushes it, and what of the thing it then covers
            float Over(int i)
            {
                Vector2 p = At(i), q = Into(p);
                float off = (p - q).sqrMagnitude > 1 ? 2 : 0;
                Rect r = new Rect(q, size);
                if (!known) return off + (r.Contains(mouse) ? 1e4f : 0);
                float w = Mathf.Min(r.xMax, thing.xMax) - Mathf.Max(r.xMin, thing.xMin), h = Mathf.Min(r.yMax, thing.yMax) - Mathf.Max(r.yMin, thing.yMin);
                return off + (w > 0 && h > 0 ? 10 + w * h : 0);
            }
        }

        void Layout()
        {
            bool hasMeta = meta.text.Length > 0, hasBody = body.text.Length > 0;
            meta.gameObject.SetActive(hasMeta);
            body.gameObject.SetActive(hasBody);

            float inner = MaxWidth - 2 * HudKit.Pad, corner = Held ? CrossWide - HudKit.Pad : 0;
            Vector2 t = HudKit.Measure(title, title.text, inner - corner);
            Vector2 m = hasMeta ? HudKit.Measure(meta, meta.text, inner) : Vector2.zero;
            Vector2 b = hasBody ? HudKit.Measure(body, body.text, inner) : Vector2.zero;
            float width = Mathf.Clamp(Mathf.Max(t.x + corner, Mathf.Max(m.x, b.x)), MinWidth - 2 * HudKit.Pad, inner);
            // (the word that leads there is never cut: the card is as wide as it)
            float goWide = 0;
            if (Held && go.gameObject.activeSelf)
            {
                TextMeshProUGUI word = go.GetComponentInChildren<TextMeshProUGUI>(true);
                goWide = HudKit.Measure(word, word.text).x + 26;
                width = Mathf.Max(width, goWide);
            }

            float y = HudKit.Pad - 2;
            y = Stack(title, t, width, y);
            if (hasMeta) y = Stack(meta, m, width, y + 1);
            if (hasBody) y = Stack(body, b, width, y + LineGap + 2);
            if (Held)
            {
                ((RectTransform)cross.transform).Place(Vector2.one, Vector2.one, Vector2.zero, Vector2.one * CrossWide);
                if (go.gameObject.activeSelf)
                {
                    HudKit.PlaceTopLeft((RectTransform)go.transform, HudKit.Pad, y + LineGap + 2, new Vector2(goWide, GoHigh));
                    y += LineGap + 2 + GoHigh + LineGap;
                }
            }

            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(width + 2 * HudKit.Pad, y - LineGap + HudKit.Pad);
        }

        static float Stack(TextMeshProUGUI t, Vector2 size, float width, float y)
        {
            HudKit.PlaceTopLeft(t.rectTransform, HudKit.Pad, y, new Vector2(width, size.y));
            return y + size.y + LineGap;
        }

        /// <summary>"66 million years ago - now", "1452 - 1519", or a single moment.</summary>
        static string TimeSpan(Anchor a)
        {
            double began = a.BeganYearsAgo > 0 ? a.BeganYearsAgo : a.YearsAgo;
            string start = a.When(began);
            double span = Math.Abs(began - a.EndYearsAgo);
            if (span <= Math.Max(0.5, 0.01 * began)) return start;
            string end = a.When(a.EndYearsAgo);
            if (end == start) return start;
            return start + " - " + (end.StartsWith(Anchor.About, StringComparison.Ordinal) ? end.Substring(Anchor.About.Length) : end);
        }
    }
}
