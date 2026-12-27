using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// The words of "Ways ahead": each way's name at the far end of its road with how many of a hundred pay their own way (on an upright screen
    /// a list below the roads), the names of the lines of height, the date and the count over the light that goes with the hundred, and the card
    /// of the chosen way. Placed anew only when the camera or the ways move.
    /// </summary>
    public sealed partial class WayLayer
    {
        sealed class Tag
        {
            public RectTransform Rect;
            public TextMeshProUGUI Text, Share;
            public RectTransform Lead, Mark;
            public Vector2 End, Place;
            public float Height;
        }

        Canvas canvas;
        CanvasGroup arrived;
        Tag[] tags;
        TextMeshProUGUI[] heights;
        TextMeshProUGUI dateWord, countWord;
        LifeCard card;
        readonly List<int> order = new List<int>();
        int labelHover = -1, writtenDate = -1, writtenWay = -1, seenCamera = -1;
        bool wordsDirty = true;
        Vector2 dateBox, countBox;
        float aside;

        void BuildWords()
        {
            canvas = UiFactory.CreateCanvas("Ways words", 38, transform);
            arrived = canvas.gameObject.AddComponent<CanvasGroup>();
            Transform root = canvas.transform;
            heights = new TextMeshProUGUI[book.heights.Length];
            for (int i = 0; i < heights.Length; i++)
            {
                heights[i] = LifeBits.Words(root, "Height", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.BottomLeft);
                heights[i].text = book.heights[i].text;
            }

            tags = new Tag[book.ways.Length];
            for (int w = 0; w < tags.Length; w++) tags[w] = MakeTag(root, w);
            dateWord = LifeBits.Words(root, "Date", 19, Color.white, TextAlignmentOptions.Bottom);
            countWord = LifeBits.Words(root, "Count", 15, FrontierUi.Plain, TextAlignmentOptions.Bottom);
            card = new LifeCard(root, () => CloseCard());
        }

        Tag MakeTag(Transform root, int w)
        {
            var tag = new Tag();
            tag.Lead = UiFactory.Rect(root, "Lead");
            var line = tag.Lead.gameObject.AddComponent<Image>();
            line.color = new Color(0.55f, 0.66f, 0.9f, 0.45f);
            line.raycastTarget = false;
            tag.Rect = UiFactory.Rect(root, "Way");
            tag.Rect.anchorMin = tag.Rect.anchorMax = Vector2.zero;
            var hit = tag.Rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            Button button = tag.Rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                Press(w);
            });
            FrontierUi.Clickable(tag.Rect.gameObject, on =>
            {
                labelHover = on ? w : -1;
                hover = labelHover;
                roadsDirty = 1;
                wordsDirty = true;
            });
            tag.Text = FrontierUi.Bare(HudKit.Line(tag.Rect, "Name", book.ways[w].id, 15, FrontierUi.Plain));
            tag.Share = FrontierUi.Bare(HudKit.Line(tag.Rect, "Share", "", 14, FrontierUi.Quiet));
            tag.Mark = UiFactory.Rect(tag.Rect, "Mark");
            var mark = tag.Mark.gameObject.AddComponent<Image>();
            mark.color = Color.white;
            mark.raycastTarget = false;
            return tag;
        }

        static string Short(AheadBook.Way way) => string.IsNullOrEmpty(way.@short) ? way.name : way.@short;

        int ShareAtEnd(int w) => Mathf.RoundToInt(100 * book.ways[w].feet[book.dates.Length - 1]);

        /// <summary>What each tag says and how large: anew when another way is chosen or a hand points.</summary>
        void LayWords()
        {
            bool upright = map.Upright;
            for (int w = 0; w < tags.Length; w++)
            {
                Tag tag = tags[w];
                bool mine = w == chosen, pointedAt = w == hover;
                string share = ShareAtEnd(w).ToString(CultureInfo.InvariantCulture) + " of 100";
                tag.Text.text = Short(book.ways[w]);
                tag.Text.fontSize = (mine ? upright ? 17 : 18 : 15) + LifeBits.Extra;
                tag.Text.color = mine || pointedAt ? Color.white : FrontierUi.Plain;
                tag.Share.text = mine && !upright ? share + " pay their own way" : share;
                tag.Share.fontSize = (mine && !upright ? 15 : 14) + LifeBits.Extra;
                tag.Share.color = mine ? Color.white : pointedAt ? FrontierUi.Plain : LifeBits.Steel;
                Vector2 name = HudKit.Measure(tag.Text, tag.Text.text), count = HudKit.Measure(tag.Share, tag.Share.text);
                tag.Mark.gameObject.SetActive(mine && upright);
                if (upright)
                {
                    float wide = UiFactory.CanvasSize.x - 2 * HudKit.PortraitMargin - 8;
                    tag.Height = 25;
                    tag.Rect.pivot = new Vector2(0, 0.5f);
                    tag.Rect.sizeDelta = new Vector2(wide, tag.Height);
                    HudKit.PlaceTopLeft(tag.Text.rectTransform, 10, (tag.Height - name.y) * 0.5f, name);
                    HudKit.PlaceTopLeft(tag.Share.rectTransform, wide - count.x, (tag.Height - count.y) * 0.5f, count);
                    tag.Mark.anchorMin = tag.Mark.anchorMax = new Vector2(0, 0.5f);
                    tag.Mark.pivot = new Vector2(0, 0.5f);
                    tag.Mark.anchoredPosition = new Vector2(0, 0);
                    tag.Mark.sizeDelta = new Vector2(3, 17);
                }
                else
                {
                    tag.Height = name.y + count.y - 2;
                    tag.Rect.pivot = new Vector2(0, 0.5f);
                    tag.Rect.sizeDelta = new Vector2(Mathf.Max(name.x, count.x), tag.Height);
                    HudKit.PlaceTopLeft(tag.Text.rectTransform, 0, 0, name);
                    HudKit.PlaceTopLeft(tag.Share.rectTransform, 0, name.y - 2, count);
                }
            }

            writtenDate = -1;
            dateWord.fontSize = (upright ? 16 : 19) + LifeBits.Extra;
            countWord.fontSize = (upright ? 14 : 15) + LifeBits.Extra;
            for (int i = 0; i < heights.Length; i++) heights[i].fontSize = FrontierUi.Small + LifeBits.Extra;
            wordsDirty = true;
        }

        void Words(CameraRig rig, float dt)
        {
            Camera cam = rig.Cam;
            card.Tick(dt);
            // while the camera is on its way the words would slide over one another
            float seen = Mathf.MoveTowards(arrived.alpha, rig.Flying ? 0 : 1, dt * 5);
            if (seen != arrived.alpha) arrived.alpha = seen;
            if (wordsDirty || rig.Version != seenCamera)
            {
                if (wordsDirty) LayWordsQuietly();
                seenCamera = rig.Version;
                wordsDirty = false;
                PlaceWords(cam);
            }

            PlaceLight(cam);
        }

        /// <summary>The words only, without marking them to be placed again.</summary>
        void LayWordsQuietly()
        {
            LayWords();
            wordsDirty = false;
        }

        float LabelsLeft { get; set; }

        void PlaceWords(Camera cam)
        {
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            float from = map.Upright ? map.X0 + 2 : 9;
            for (int i = 0; i < heights.Length; i++)
            {
                float y = map.Y(book.heights[i].money);
                Vector2 box = HudKit.Measure(heights[i], heights[i].text);
                // at the left end of its line; where a road lies over that, a little farther along
                Vector2 p = LifeBits.OnCanvas(cam, canvas, new Vector3(from, y, 0));
                for (int k = 0; k < 24; k++)
                {
                    Vector2 here = LifeBits.OnCanvas(cam, canvas, new Vector3(from + 1.3f * k, y, 0));
                    if (here.x + box.x > size.x - 10) break;
                    if (!Free(cam, new Rect(here.x - 6, here.y - 5, box.x + 12, box.y + 10))) continue;
                    p = here;
                    break;
                }

                LifeBits.Put(heights[i], Vector2.zero, p + new Vector2(2, 1), box);
                heights[i].enabled = p.y > 0 && p.y < size.y - 24;
            }

            int end = book.dates.Length - 1;
            if (map.Upright)
            {
                // a list below the roads, the way with most kept first
                order.Clear();
                for (int w = 0; w < tags.Length; w++) order.Add(w);
                order.Sort((a, b) => book.ways[b].money[end][2].CompareTo(book.ways[a].money[end][2]));
                float y = LifeFrame.ListTop(size);
                foreach (int w in order)
                {
                    Tag tag = tags[w];
                    tag.Rect.anchoredPosition = new Vector2(HudKit.PortraitMargin, y - tag.Height * 0.5f);
                    y -= tag.Height + 1;
                    tag.Lead.gameObject.SetActive(false);
                    // the sheet of the card takes the list's place
                    tag.Rect.gameObject.SetActive(!card.Open);
                }

                LabelsLeft = size.x;
                return;
            }

            order.Clear();
            float widest = 0;
            LabelsLeft = size.x;
            for (int w = 0; w < tags.Length; w++)
            {
                Tag tag = tags[w];
                tag.Rect.gameObject.SetActive(true);
                tag.End = LifeBits.OnCanvas(cam, canvas, RoadAt(w, end));
                Vector3 side = new Vector3(0, 0, 1);
                Vector2 outer = LifeBits.OnCanvas(cam, canvas, RoadAt(w, end) + side * map.Half(book.ways[w].feet[end]));
                tag.End.x = Mathf.Max(tag.End.x, outer.x);
                tag.Place = new Vector2(tag.End.x + 22, tag.End.y);
                widest = Mathf.Max(widest, tag.Rect.sizeDelta.x);
                order.Add(w);
            }

            // never over each other: pushed apart from the top down, then back up from the foot
            order.Sort((a, b) => tags[b].Place.y.CompareTo(tags[a].Place.y));
            float ceiling = size.y - 64, floor = 150;
            foreach (int w in order)
            {
                Tag tag = tags[w];
                tag.Place.y = Mathf.Min(tag.Place.y, ceiling - tag.Height * 0.5f);
                ceiling = tag.Place.y - tag.Height * 0.5f - 6;
            }

            for (int i = order.Count - 1; i >= 0; i--)
            {
                Tag tag = tags[order[i]];
                tag.Place.y = Mathf.Max(tag.Place.y, floor + tag.Height * 0.5f);
                floor = tag.Place.y + tag.Height * 0.5f + 6;
            }

            for (int w = 0; w < tags.Length; w++)
            {
                Tag tag = tags[w];
                float x = Mathf.Min(tag.Place.x, size.x - tag.Rect.sizeDelta.x - 14);
                tag.Rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(tag.Place.y));
                LabelsLeft = Mathf.Min(LabelsLeft, x);
                bool lead = Mathf.Abs(tag.Place.y - tag.End.y) > 7;
                tag.Lead.gameObject.SetActive(true);
                // from the road's end to the name; level where the name stands level with it
                LifeBits.Line(tag.Lead, tag.End + new Vector2(2, 0), new Vector2(x - 4, lead ? tag.Place.y : tag.End.y), 1.5f);
            }
        }

        /// <summary>No road lies over this part of the canvas.</summary>
        bool Free(Camera cam, Rect part)
        {
            float end = book.dates.Length - 1;
            for (int i = 0; map.Upright && i <= 40; i++)
            {
                Vector3 middle = TrunkAt(brow, RoadAt(chosen, 0), i / 40f), side = new Vector3(1.25f, 0, 0);
                Vector2 a = LifeBits.OnCanvas(cam, canvas, middle - side), b = LifeBits.OnCanvas(cam, canvas, middle + side);
                if (part.Contains(a) || part.Contains(b) || part.Contains((a + b) * 0.5f)) return false;
            }

            for (int w = 0; w < book.ways.Length; w++)
            {
                for (float day = 0; day <= end; day += 0.2f)
                {
                    Vector3 middle = RoadAt(w, day);
                    Vector3 side = new Vector3(0, 0, map.Half(Share(book.ways[w], day)));
                    Vector2 a = LifeBits.OnCanvas(cam, canvas, middle - side), b = LifeBits.OnCanvas(cam, canvas, middle + side);
                    if (part.Contains(a) || part.Contains(b) || part.Contains((a + b) * 0.5f)) return false;
                }
            }

            return true;
        }

        void PlaceLight(Camera cam)
        {
            int day = Mathf.Clamp(Mathf.RoundToInt(date), 0, book.dates.Length - 1);
            if (day != writtenDate || chosen != writtenWay)
            {
                writtenDate = day;
                writtenWay = chosen;
                dateWord.text = book.dates[day];
                countWord.text = Mathf.RoundToInt(100 * book.ways[chosen].feet[day]).ToString(CultureInfo.InvariantCulture) + " of 100 pay their own way";
                dateBox = HudKit.Measure(dateWord, dateWord.text);
                countBox = HudKit.Measure(countWord, countWord.text);
            }

            bool shown = !going && reveal > 0.6f && !(card.Open && map.Upright);
            float alpha = shown ? 1 : Mathf.Max(0, 1 - gone * 2);
            if (highest == float.MinValue) alpha = 0;
            dateWord.alpha = alpha;
            countWord.alpha = alpha;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            Vector2 p = LifeBits.OnCanvas(cam, canvas, new Vector3(Mathf.Max(LightX, map.X(map.Upright ? 0 : 1.6f)), BeamHigh, 0));
            Vector2 a = dateBox, b = countBox;
            float half = Mathf.Max(a.x, b.x) * 0.5f, highestUp = size.y - (map.Upright ? 150 : 70);
            // where one of the hundred climbs to the top of the screen, the words stand aside to the left of them all
            if (!map.Upright) p.x -= (half + 130) * LifeBits.Smooth((p.y - highestUp + 40) / 60);
            // left of the names at the far ends, never off the screen
            p.x = Mathf.Clamp(Mathf.Min(p.x, LabelsLeft - half - 14), half + 8, size.x - half - 8);
            p.y = Mathf.Min(p.y, highestUp);
            // on an upright screen they stand clear of the way that comes down from the head
            for (int i = 0; map.Upright && i <= 40; i++)
            {
                Vector2 t = LifeBits.OnCanvas(cam, canvas, TrunkAt(brow, RoadAt(chosen, 0), i / 40f));
                if (t.y > p.y - 24 && t.y < p.y + a.y + b.y + 24) p.x = Mathf.Max(p.x, t.x + half + 22);
            }

            // no line of height runs through them: they stand just over the one that would, or under it where there is no room
            float tall = a.y + b.y - 2, wanted = 0;
            for (int i = 0; i < heights.Length; i++)
            {
                float up = map.Y(book.heights[i].money);
                Vector2 from = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X0, up, 0)), to = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X1, up, 0));
                float line = Mathf.LerpUnclamped(from.y, to.y, (p.x - from.x) / Mathf.Max(1, to.x - from.x));
                if (line < p.y - 3 || line > p.y + tall + 3) continue;
                wanted = (line + 5 + tall < size.y - (map.Upright ? 120 : 14) ? line + 5 : line - tall - 5) - p.y;
                break;
            }

            aside = Mathf.Lerp(aside, wanted, 1 - Mathf.Exp(-9 * GraphTime.Delta));
            p.y += aside;

            LifeBits.Put(countWord, new Vector2(0.5f, 0), p, b);
            LifeBits.Put(dateWord, new Vector2(0.5f, 0), p + new Vector2(0, b.y - 2), a);
            // a line's name makes way for them as they pass
            var over = new Rect(p.x - half - 6, p.y - 4, 2 * half + 12, a.y + b.y + 6);
            for (int i = 0; i < heights.Length; i++)
            {
                RectTransform r = heights[i].rectTransform;
                heights[i].alpha = alpha > 0 && over.Overlaps(new Rect(r.anchoredPosition, r.sizeDelta)) ? 0 : 1;
            }
        }

        void ShowCard()
        {
            AheadBook.Way way = book.ways[chosen];
            card.Clear();
            float extra = LifeBits.Extra;
            card.Add(way.name, LifeCard.TitleSize, Color.white, 0);
            wordsDirty = true;
            card.Add(way.what, LifeCard.TextSize + extra, FrontierUi.Plain, 6);
            for (int i = 0; i < way.lines.Length; i++) card.Add(way.lines[i], FrontierUi.Small + 1 + extra, i == 0 ? FrontierUi.Plain : LifeBits.Steel, i == 0 ? 12 : 7);
            card.Show();
        }
    }
}
