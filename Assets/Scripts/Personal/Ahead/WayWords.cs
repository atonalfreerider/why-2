using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// The words of "Ways ahead": each way's name at the far end of its road with how many of a hundred stand on their own feet there (on an upright
    /// screen a list below the roads, tied to the road ends by numbers), the names of the lines of height, the date and the count over the
    /// light that goes with the hundred, and the card of the chosen way. Placed anew only when the camera or the ways move.
    /// </summary>
    public sealed partial class WayLayer
    {
        sealed class Tag
        {
            public RectTransform Rect;
            public TextMeshProUGUI Text, Share, Number, End_;
            public RectTransform Lead;
            public Vector2 End, Place;
            public float Height;
        }

        Canvas canvas;
        CanvasGroup arrived;
        Tag[] tags;
        TextMeshProUGUI[] heights;
        TextMeshProUGUI dateWord, countWord, endWord;
        string atEnd;
        RectTransform dateLead;
        LifeCard card;
        readonly List<int> order = new List<int>();
        int labelHover = -1, writtenDate = -1, writtenWay = -1, seenCamera = -1;
        Rect headBox;
        bool wordsDirty = true;
        Vector2 dateBox, countBox;
        float aside, lifted;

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
            // what the counts at the far ends are counts of, and of which day
            endWord = LifeBits.Words(root, "At the end", FrontierUi.Small, LifeBits.Steel, TextAlignmentOptions.BottomLeft);
            string last = book.dates[book.dates.Length - 1];
            atEnd = "at the " + char.ToLower(last[0], CultureInfo.InvariantCulture) + last.Substring(1);
            dateLead = UiFactory.Rect(root, "Light line");
            var thread = dateLead.gameObject.AddComponent<Image>();
            thread.color = new Color(0.55f, 0.66f, 0.9f, 0.45f);
            thread.raycastTarget = false;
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
            tag.Number = FrontierUi.Bare(HudKit.Line(tag.Rect, "Number", "", 14, LifeBits.Steel));
            tag.End_ = LifeBits.Words(root, "End", 14, LifeBits.Steel, TextAlignmentOptions.Left);
            return tag;
        }

        static string Short(AheadBook.Way way) => string.IsNullOrEmpty(way.@short) ? way.name : way.@short;

        int ShareAtEnd(int w) => book.ways[w].Said(book.dates.Length - 1);

        /// <summary>What the names at the far ends need to the right of the roads.</summary>
        float NamesRoom()
        {
            float wide = 0;
            for (int w = 0; w < tags.Length; w++)
            {
                tags[w].Text.fontSize = 18 + LifeBits.Extra;
                wide = Mathf.Max(wide, HudKit.Measure(tags[w].Text, Short(book.ways[w])).x);
            }

            return wide + 22 + 14 + 12;
        }

        /// <summary>What each tag says and how large: anew when another way is chosen or a hand points.</summary>
        void LayWords()
        {
            bool upright = map.Upright;
            for (int w = 0; w < tags.Length; w++)
            {
                Tag tag = tags[w];
                bool mine = w == chosen, pointedAt = w == hover;
                string share = "≈" + ShareAtEnd(w).ToString(CultureInfo.InvariantCulture) + " of 100";
                tag.Text.text = Short(book.ways[w]);
                tag.Text.fontSize = (mine ? upright ? 17 : 18 : 15) + LifeBits.Extra;
                tag.Text.color = mine || pointedAt ? Color.white : FrontierUi.Plain;
                tag.Share.text = share;
                tag.Share.fontSize = (mine && !upright ? 15 : 14) + LifeBits.Extra;
                tag.Share.color = mine ? Color.white : pointedAt ? FrontierUi.Plain : LifeBits.Steel;
                Vector2 name = HudKit.Measure(tag.Text, tag.Text.text), count = HudKit.Measure(tag.Share, tag.Share.text);
                tag.Number.gameObject.SetActive(upright);
                tag.Number.fontSize = tag.End_.fontSize = 14 + LifeBits.Extra;
                tag.Number.color = tag.End_.color = mine || pointedAt ? Color.white : LifeBits.Steel;
                tag.End_.enabled = upright;
                if (upright)
                {
                    float wide = UiFactory.CanvasSize.x - 2 * HudKit.PortraitMargin - 8;
                    tag.Height = 25;
                    tag.Rect.pivot = new Vector2(0, 0.5f);
                    tag.Rect.sizeDelta = new Vector2(wide, tag.Height);
                    HudKit.PlaceTopLeft(tag.Number.rectTransform, 0, (tag.Height - name.y) * 0.5f + 1, new Vector2(16, name.y));
                    HudKit.PlaceTopLeft(tag.Text.rectTransform, 20, (tag.Height - name.y) * 0.5f, name);
                    HudKit.PlaceTopLeft(tag.Share.rectTransform, wide - count.x, (tag.Height - count.y) * 0.5f, count);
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
            endWord.fontSize = FrontierUi.Small + LifeBits.Extra;
            // wide on two lines: on one it reached from the screen's edge back across the beam and the last plates
            endWord.text = "On their own feet" + (upright ? " " : "\n") + atEnd;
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

        void PlaceWords(Camera cam)
        {
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            int end = book.dates.Length - 1;
            headBox = HeadBox(cam);
            PlaceHeights(cam, size);
            Vector2 header = HudKit.Measure(endWord, endWord.text);
            order.Clear();
            for (int w = 0; w < tags.Length; w++) order.Add(w);
            if (map.Upright)
            {
                // a list below the roads, the way with most kept first, and the same number at each road's end
                order.Sort((a, b) => book.ways[b].money[end][2].CompareTo(book.ways[a].money[end][2]));
                float y = LifeFrame.ListTop(size);
                LifeBits.Put(endWord, new Vector2(1, 0), new Vector2(size.x - HudKit.PortraitMargin - 8, y + 1), header);
                float above = size.y;
                for (int r = 0; r < order.Count; r++)
                {
                    int w = order[r];
                    Tag tag = tags[w];
                    tag.Rect.anchoredPosition = new Vector2(HudKit.PortraitMargin, y - tag.Height * 0.5f);
                    y -= tag.Height + 1;
                    tag.Lead.gameObject.SetActive(false);
                    // the sheet of the card takes the list's place
                    tag.Rect.gameObject.SetActive(!card.Open);
                    tag.Number.text = tag.End_.text = (r + 1).ToString(CultureInfo.InvariantCulture);
                    Vector2 at = LifeBits.OnCanvas(cam, canvas, RoadAt(w, end));
                    float high = Mathf.Min(at.y, above - 15);
                    above = high;
                    Vector2 box = HudKit.Measure(tag.End_, tag.End_.text);
                    // right of the beam as it stands at the last date
                    float beside = Mathf.Max(at.x + 7, BeamAt(cam, high) + 6);
                    LifeBits.Put(tag.End_, new Vector2(0, 0.5f), new Vector2(Mathf.Min(beside, size.x - box.x - 3), high), box);
                    tag.End_.enabled = !card.Open;
                }

                endWord.enabled = !card.Open;
                return;
            }

            // 24 px of the screen from the right edge, also on a small one
            float inset = Mathf.Max(HudKit.Margin, 24 / Mathf.Max(0.01f, UiFactory.CanvasScale)), widest = 0;
            for (int w = 0; w < tags.Length; w++)
            {
                Tag tag = tags[w];
                tag.Rect.gameObject.SetActive(true);
                tag.End = LifeBits.OnCanvas(cam, canvas, RoadAt(w, end));
                Vector3 edge = Edge(w, end);
                float side = Mathf.Max(LifeBits.OnCanvas(cam, canvas, RoadAt(w, end) + edge).x, LifeBits.OnCanvas(cam, canvas, RoadAt(w, end) - edge).x);
                tag.End.x = Mathf.Max(tag.End.x, side);
                tag.Place = new Vector2(tag.End.x + 22, tag.End.y);
                widest = Mathf.Max(widest, tag.Rect.sizeDelta.x);
            }

            // never over each other: pushed apart from the top down, then back up from the foot
            order.Sort((a, b) => tags[b].Place.y.CompareTo(tags[a].Place.y));
            float ceiling = size.y - 64 - header.y, floor = 150;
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
                float x = Mathf.Min(tag.Place.x, size.x - tag.Rect.sizeDelta.x - inset);
                tag.Rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(tag.Place.y));
                // a line from the road's end only where the name was pushed away from it: beside a level name it reads as a dash, and
                // where the road ends under the name it would strike it through
                bool lead = x - tag.End.x > 12 && (Mathf.Abs(tag.Place.y - tag.End.y) > 7 || x - tag.End.x > 40);
                tag.Lead.gameObject.SetActive(lead);
                if (lead) LifeBits.Line(tag.Lead, tag.End + new Vector2(2, 0), new Vector2(x - 4, tag.Place.y), 1.5f);
            }

            Tag first = tags[order[0]];
            endWord.enabled = true;
            LifeBits.Put(endWord, Vector2.zero,
                new Vector2(Mathf.Min(first.Rect.anchoredPosition.x, size.x - header.x - inset), first.Place.y + first.Height * 0.5f + 8), header);
        }

        /// <summary>How far to the right the beam stands, at this height of the canvas, once it has reached the last date.</summary>
        float BeamAt(Camera cam, float y)
        {
            float x = map.X(book.dates.Length - 1);
            Vector2 low = LifeBits.OnCanvas(cam, canvas, new Vector3(x, 0, 0)), high = LifeBits.OnCanvas(cam, canvas, new Vector3(x, BeamHigh, 0));
            return Mathf.LerpUnclamped(low.x, high.x, (y - low.y) / Mathf.Max(1, high.y - low.y));
        }

        /// <summary>Where the one head lies on the screen.</summary>
        Rect HeadBox(Camera cam)
        {
            Head head = LifeDesk.Head;
            if (head?.Shape?.Mesh == null) return default;
            Bounds b = head.Shape.Mesh.bounds;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector2 p = LifeBits.OnCanvas(cam, canvas, head.Root.TransformPoint(corner));
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// The names of the lines of height: at the left end of each line, or the nearest place along it where no road, not the head and not the
        /// cloud of the hundred as they set out lies; on an upright screen at the screen's left edge, or else at its right.
        /// </summary>
        void PlaceHeights(Camera cam, Vector2 size)
        {
            for (int i = 0; i < heights.Length; i++)
            {
                float y = map.Y(book.heights[i].money);
                Vector2 box = HudKit.Measure(heights[i], heights[i].text);
                Vector2 line = LifeBits.OnCanvas(cam, canvas, new Vector3(map.Upright ? map.X0 : 9, y, 0));
                Vector2 p = line;
                if (map.Upright)
                {
                    // at the right edge they stand left of the beam as it comes to rest
                    float left = HudKit.PortraitMargin, right = Mathf.Min(size.x - box.x - 12, BeamAt(cam, line.y) - box.x - 8);
                    var tries = new Vector2(left, line.y);
                    for (int k = 0; k < 4; k++)
                    {
                        tries = new Vector2(k < 2 ? left : right, k % 2 == 0 ? line.y : line.y - box.y - 3);
                        if (Free(cam, new Rect(tries.x - 4, tries.y - 2, box.x + 8, box.y + 4))) break;
                    }

                    p = tries;
                }
                else
                {
                    for (int k = 0; k < 24; k++)
                    {
                        Vector2 here = LifeBits.OnCanvas(cam, canvas, new Vector3(9 + 1.3f * k, y, 0));
                        if (here.x + box.x > size.x - 10) break;
                        if (!Free(cam, new Rect(here.x - 6, here.y - 5, box.x + 12, box.y + 10))) continue;
                        p = here;
                        break;
                    }
                }

                LifeBits.Put(heights[i], Vector2.zero, p + new Vector2(2, 1), box);
                heights[i].enabled = p.y > 0 && p.y < size.y - 24;
            }
        }

        /// <summary>No road, not the head and not the hundred as they set out lie over this part of the canvas.</summary>
        bool Free(Camera cam, Rect part)
        {
            if (part.Overlaps(headBox)) return false;
            Vector2 low = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X0 - 3.6f, map.Y(book.ways[chosen].money[0][2]) - 2.6f, 0));
            Vector2 high = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X(1), map.Y(book.ways[chosen].money[0][2]) + 2.6f, 0));
            if (part.Overlaps(Rect.MinMaxRect(low.x, low.y, high.x, high.y))) return false;
            float end = book.dates.Length - 1;
            for (int w = 0; w < book.ways.Length; w++)
            {
                for (float day = 0; day <= end; day += 0.2f)
                {
                    Vector3 middle = RoadAt(w, day);
                    Vector3 side = Edge(w, day);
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
                countWord.text = "≈" + book.ways[chosen].Said(day).ToString(CultureInfo.InvariantCulture) + " of 100 on their own feet";
                dateBox = HudKit.Measure(dateWord, dateWord.text);
                countBox = HudKit.Measure(countWord, countWord.text);
            }

            bool shown = !going && reveal > 0.6f && !(card.Open && map.Upright);
            float alpha = shown ? 1 : Mathf.Max(0, 1 - gone * 2);
            if (highest == float.MinValue) alpha = 0;
            dateWord.alpha = alpha;
            countWord.alpha = alpha;
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            // over their light
            Vector2 top = LifeBits.OnCanvas(cam, canvas, new Vector3(LightX, BeamHigh, 0));
            Vector2 p = top, a = dateBox, b = countBox;
            float half = Mathf.Max(a.x, b.x) * 0.5f, tall = a.y + b.y - 2;
            // upright the heading and its sentences reach from side to side: the words stay a line under them
            float highestUp = size.y - (map.Upright ? Mathf.Max(150, LifeFrame.CardTop + tall + 6) : 70);
            if (p.y > highestUp)
            {
                // where one of the hundred climbs to the top of the screen, the words stand just beside those they would cover
                p.y = highestUp;
                float left = float.MaxValue;
                for (int i = 0; i < Hundred; i++)
                {
                    if (at[i].w <= 0) continue;
                    Vector2 q = LifeBits.OnCanvas(cam, canvas, new Vector3(at[i].x, at[i].y, at[i].z));
                    if (q.y > p.y - 12 && q.y < p.y + tall + 12 && q.x > p.x - half - 12 && q.x < p.x + half + 60) left = Mathf.Min(left, q.x);
                }

                if (left < float.MaxValue) p.x = Mathf.Min(p.x, left - half - 14);
            }

            // upright the roads climb just beside the brow: the words stand over those that would run through them
            if (map.Upright)
            {
                float roof = RoofUnder(cam, p, half, tall);
                lifted = Mathf.Lerp(lifted, roof - p.y, 1 - Mathf.Exp(-9 * GraphTime.Delta));
                p.y = Mathf.Min(p.y + lifted, highestUp);
            }

            // left of a name at a far end that stands as high
            for (int w = 0; !map.Upright && w < tags.Length; w++)
            {
                Tag tag = tags[w];
                float middle = tag.Rect.anchoredPosition.y;
                if (p.y < middle + tag.Height * 0.5f + 4 && p.y + tall > middle - tag.Height * 0.5f - 4) p.x = Mathf.Min(p.x, tag.Rect.anchoredPosition.x - half - 14);
            }

            RectTransform over_ = endWord.rectTransform;
            if (endWord.enabled && p.y < over_.anchoredPosition.y + over_.sizeDelta.y + 4 && p.y + tall > over_.anchoredPosition.y - 4)
                p.x = Mathf.Min(p.x, over_.anchoredPosition.x - over_.pivot.x * over_.sizeDelta.x - half - 14);
            p.x = Mathf.Clamp(p.x, half + (map.Upright ? 12 : 8), size.x - half - (map.Upright ? 12 : 8));
            // upright at the far end there is no room to stand over the light: left of the beam then, with a short line to it
            if (map.Upright && top.x + half + 12 > size.x && p.x + half > top.x - 8) p.x = top.x - half - 14;

            // no line of height runs through them: they stand just over the one that would, or under it where there is no room
            float wanted = 0;
            for (int i = 0; i < heights.Length; i++)
            {
                float up = map.Y(book.heights[i].money);
                Vector2 from = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X0, up, 0)), to = LifeBits.OnCanvas(cam, canvas, new Vector3(map.X1, up, 0));
                float line = Mathf.LerpUnclamped(from.y, to.y, (p.x - from.x) / Mathf.Max(1, to.x - from.x));
                if (line < p.y - 3 || line > p.y + tall + 3) continue;
                wanted = (line + 5 + tall < size.y - (map.Upright ? LifeFrame.CardTop : 14) ? line + 5 : line - tall - 5) - p.y;
                break;
            }

            aside = Mathf.Lerp(aside, wanted, 1 - Mathf.Exp(-9 * GraphTime.Delta));
            p.y += aside;

            // where they could not stay over it, a thin line leads to the light
            bool apart = alpha > 0 && Mathf.Abs(p.x - top.x) > half + 10;
            if (dateLead.gameObject.activeSelf != apart) dateLead.gameObject.SetActive(apart);
            if (apart) LifeBits.Line(dateLead, new Vector2(p.x + Mathf.Sign(top.x - p.x) * (half + 6), p.y + b.y - 1), new Vector2(top.x, p.y + b.y - 1), 1.5f);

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

        /// <summary>The lowest height at or over <paramref name="p"/> where words so broad and tall clear the roads and the lines' names.</summary>
        float RoofUnder(Camera cam, Vector2 p, float half, float tall)
        {
            float roof = p.y, end = book.dates.Length - 1;
            for (float day = 0; day <= end; day += 0.25f)
            {
                for (int w = 0; w < book.ways.Length; w++)
                {
                    Vector3 middle = RoadAt(w, day), side = Edge(w, day);
                    Vector2 a = LifeBits.OnCanvas(cam, canvas, middle + side), b = LifeBits.OnCanvas(cam, canvas, middle - side);
                    float high = Mathf.Max(a.y, b.y) + 8;
                    if (Mathf.Max(a.x, b.x) < p.x - half || Mathf.Min(a.x, b.x) > p.x + half || high < roof || Mathf.Min(a.y, b.y) > roof + tall) continue;
                    roof = high;
                }
            }

            // from the lowest line up: a name they move off may lift them onto the next
            for (int i = 0; i < heights.Length; i++)
            {
                RectTransform r = heights[i].rectTransform;
                Vector2 from = r.anchoredPosition, box = r.sizeDelta;
                if (from.x + box.x < p.x - half || from.x > p.x + half || from.y + box.y + 6 < roof || from.y > roof + tall) continue;
                roof = from.y + box.y + 6;
            }

            return roof;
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
