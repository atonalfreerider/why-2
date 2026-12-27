using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // All clocks at once. Above a bar of steel, the best simple guess ("as before"); below a bar of white, what came. Each clock is a
        // plate of its tier between them: on the white bar where the best law missed nothing, on the steel one where it was no nearer than the
        // guess, over it where it was farther out. They lie on the steel bar when the picture opens, and fall: matter, then life, then people.

        /// <summary>The clocks that are named at first sight; the others say their names to the pointer.</summary>
        static readonly string[] Named = { "comet", "tides", "warming", "bacteria", "yeast", "lynx", "chips", "leaders", "empires", "prices" };

        /// <summary>When the first plate of a tier falls, how long a plate takes, and how long after its neighbour it goes.</summary>
        static readonly float[] Falls = { 1.3f, 2.8f, 4.3f };

        const float FallSeconds = 1f, FallAfter = 0.06f, FallEnd = 7.2f, SentenceAt = 6.2f;

        /// <summary>Where each plate of the overview comes to lie, and how large it is (by its place in the order).</summary>
        readonly List<Vector2> plates = new List<Vector2>(), restsAt = new List<Vector2>();

        Vector2 plateSize;

        Vector2 PlateEnd(int i) => i >= 0 && i < plates.Count ? plates[i] : Vector2.zero;

        /// <summary>One band of the overview: the two bars, and across which part of the picture they reach.</summary>
        struct Band
        {
            public float Left, Right, Steel, White, Over;
        }

        /// <summary>A plate's height in a band for a clock's ratio: on the white bar at 0, on the steel bar at 1, and above 1 hanging over it,
        /// drawn together the farther out, so that the farthest stays on the screen.</summary>
        static float HeightOf(in Band b, float ratio, float half) => ratio <= 1
            ? b.White - half - (b.White - b.Steel) * Mathf.Max(0, ratio)
            : b.Steel - half - b.Over * (1 - Mathf.Exp(-(ratio - 1) / 0.35f));

        void BuildAll()
        {
            dirtyAll = false;
            Vector2 size = UiFactory.CanvasSize;
            float wide = size.x, high = size.y;
            bool tall = ScreenLayout.IsPortrait;
            allMesh.Begin(size, StageHigh);
            allWords.Clear();
            plates.Clear();
            restsAt.Clear();

            int[] count = new int[3];
            foreach (ClockCase c in book.Sorted) count[c.Tier]++;
            Band[] bands = new Band[3];
            float pitch;
            if (!tall)
            {
                // all three side by side between the same two bars
                float left = 150, right = wide - 190, steel = high * 0.285f, white = high * 0.735f;
                pitch = (right - left) / (book.Sorted.Count + 2 * 1.2f);
                float x = left;
                for (int t = 0; t < 3; t++)
                {
                    bands[t] = new Band { Left = x, Right = x + count[t] * pitch, Steel = steel, White = white, Over = high * 0.125f };
                    x = bands[t].Right + 1.2f * pitch;
                }

                plateSize = new Vector2(Mathf.Min(34, pitch * 0.86f), Mathf.Min(23, pitch * 0.58f));
                Bar(left - 6, right + 6, steel, ClockMesh.Steel, 1.05f);
                Bar(left - 6, right + 6, white, ClockMesh.White, 1.5f);
                allWords.Say("as before", 17, Plainly, new Vector2(right + 26, steel + 4), new Vector2(0, 0.5f));
                allWords.Say("what came", 17, Plainly, new Vector2(right + 26, white + 4), new Vector2(0, 0.5f));
            }
            else
            {
                // a phone: one band for each tier, under each other; in a walk under its words and its buttons, down to where the tabs would be
                float top = walked ? 288 : 212, foot = high - (walked ? 64 : 108), each = (foot - top) / 3;
                pitch = (wide - 90) / 16f;
                for (int t = 0; t < 3; t++)
                {
                    float y = top + t * each;
                    bands[t] = new Band { Left = 14, Right = 14 + count[t] * pitch, Steel = y + each * 0.36f, White = y + each * 0.90f, Over = each * 0.20f };
                    Bar(10, wide - 76, bands[t].Steel, ClockMesh.Steel, 1.05f);
                    Bar(10, wide - 76, bands[t].White, ClockMesh.White, 1.5f);
                }

                plateSize = new Vector2(pitch * 0.86f, pitch * 0.62f);
                allWords.Say("as before", 13, Plainly, new Vector2(wide - 8, bands[0].Steel + 3), new Vector2(1, 0.5f));
                allWords.Say("what came", 13, Plainly, new Vector2(wide - 8, bands[0].White + 3), new Vector2(1, 0.5f));
            }

            int[] nth = new int[3];
            float half = 0.5f * plateSize.y;
            for (int i = 0; i < book.Sorted.Count; i++)
            {
                ClockCase c = book.Sorted[i];
                Band b = bands[c.Tier];
                int k = nth[c.Tier]++;
                float x = b.Left + (k + 0.5f) * pitch, y = HeightOf(b, c.ratio, half + 2), start = b.Steel - half - 2, when = Falls[c.Tier] + FallAfter * k;
                plates.Add(new Vector2(x, y));
                restsAt.Add(new Vector2(x, start));
                ClockMesh.Style plate = ClockMesh.Style.Of(c.Tier, c.verdict == "better" ? 1.15f : c.verdict == "draw" ? 0.95f : 0.85f);
                plate.Move = ClockMesh.Move.Fall;
                plate.At = when;
                plate.Lasts = FallSeconds;
                plate.From = new Vector2(0, start - y);
                plate.Id = i;
                plate.Near = 6;
                allMesh.Plate(new Vector2(x, y), plateSize.x, plateSize.y, plate);

            }

            // under each tier: its name and how often the law won
            for (int t = 0; t < 3; t++)
            {
                string key = t == 0 ? "matter" : t == 1 ? "life" : "mind", name = t == 0 ? "Matter" : t == 1 ? "Life" : "People";
                if (!book.tiers.TryGetValue(key, out ClockTier tier)) continue;
                string beat = tier.better.ToString(plain) + " of " + tier.of.ToString(plain) + " laws beat “as before”";
                if (!tall)
                {
                    float x = 0.5f * (bands[t].Left + bands[t].Right);
                    allWords.Say(name, 26, TierInk[t], new Vector2(x, bands[t].White + 70), new Vector2(0.5f, 0.5f)).From = Falls[t];
                    allWords.Say(beat, 17, Plainly, new Vector2(x, bands[t].White + 102), new Vector2(0.5f, 0.5f)).From = Falls[t] + 1.3f;
                }
                else
                {
                    float y = bands[t].Steel - (bands[t].White - bands[t].Steel) * 0.62f;
                    allWords.Say(name, 19, TierInk[t], new Vector2(14, y), new Vector2(0, 0.5f));
                    allWords.Say(beat, 13, Plainly, new Vector2(wide - 14, y), new Vector2(1, 0.5f)).From = Falls[t] + 1.3f;
                }
            }

            List<Rect> named = Names(bands, tall);
            Marks(bands, named);

            // the thought of it, in the room that the people's plates leave free
            Band people = bands[2];
            float middle = tall ? 0.5f * (people.Steel + people.White) + 10 : 0.5f * (people.Steel + people.White) + 36;
            float across = tall ? 0.5f * wide + 30 : Mathf.Min(0.5f * (people.Left + people.Right), wide - 250);
            allWords.Say("The nearer to us,\nthe less a law helps.", tall ? 22 : 40, Bright, new Vector2(across, middle), new Vector2(0.5f, 0.5f), 0,
                TextAlignmentOptions.Center).From = SentenceAt;

            allMesh.Write(allCut);
            laid = false;
            if (!inside) Tip();
        }

        /// <summary>Loose marks of steel from the bar of the guess down to every plate that got away from it; they leave the names clear.</summary>
        void Marks(Band[] bands, List<Rect> named)
        {
            for (int i = 0; i < book.Sorted.Count; i++)
            {
                ClockCase c = book.Sorted[i];
                Vector2 p = plates[i];
                float start = restsAt[i].y, half = 0.5f * plateSize.y, when = Falls[c.Tier] + FallAfter * IndexInTier(i);
                if (c.verdict != "better" || p.y <= start) continue;
                ClockMesh.Style mark = ClockMesh.Style.Of(ClockMesh.Steel, 1.15f);
                mark.Move = ClockMesh.Move.Loose;
                mark.Lasts = 0.25f;
                mark.Id = i;
                mark.Near = -4;
                for (float at = bands[c.Tier].Steel + 20; at < p.y - half - 9; at += 21)
                {
                    Rect dash = new Rect(p.x - 3, at - 7, 6, 14);
                    if (named.Exists(r => r.Overlaps(dash))) continue;
                    // as the plate passes it
                    mark.At = when + FallSeconds * Mathf.Sqrt(Mathf.Clamp01((at - start) / Mathf.Max(1, p.y - start)));
                    allMesh.Plank(new Vector2(p.x, at - 6), new Vector2(p.x, at + 6), 6, mark);
                }
            }
        }

        /// <summary>A bar of cut planks that glint.</summary>
        void Bar(float from, float to, float y, int tier, float bright)
        {
            ClockMesh.Style s = ClockMesh.Style.Of(tier, bright);
            s.Move = ClockMesh.Move.Glint;
            int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 66));
            float each = (to - from) / n;
            for (int i = 0; i < n; i++) allMesh.Plank(new Vector2(from + i * each + 2, y + 4), new Vector2(from + (i + 1) * each - 2, y + 4), 10, s);
        }

        /// <summary>The names of those that are named: each below its plate, or else where there is room.</summary>
        List<Rect> Names(Band[] bands, bool tall)
        {
            List<Rect> named = new List<Rect>();
            List<Rect> taken = new List<Rect>();
            float w = plateSize.x, h = plateSize.y;
            foreach (Vector2 p in plates) taken.Add(new Rect(p.x - 0.5f * w, p.y - 0.5f * h, w, h));
            for (int i = 0; i < allWords.Count; i++) taken.Add(ClockWords.Box(allWords[i]));
            float across = UiFactory.CanvasSize.x;
            foreach (Band b in bands)
            {
                taken.Add(new Rect(0, b.Steel - 2, across, 11));
                taken.Add(new Rect(0, b.White - 2, across, 11));
            }
            float size = tall ? 13 : 15;
            foreach (string id in Named)
            {
                int at = book.Sorted.FindIndex(c => c.id == id);
                if (at < 0) continue;
                ClockCase c = book.Sorted[at];
                Vector2 p = plates[at];
                ClockWords.Word word = allWords.Say(c.name, size, Plainly, p, new Vector2(0.5f, 1), tall ? 146 : 160, TextAlignmentOptions.Center);
                float down = 0.5f * h + 3, side = 0.5f * w + 5;
                (Vector2 off, Vector2 pivot)[] places =
                {
                    (new Vector2(0, down), new Vector2(0.5f, 1)), (new Vector2(side, 0), new Vector2(0, 0.5f)), (new Vector2(-side, 0), new Vector2(1, 0.5f)),
                    (new Vector2(0, -down), new Vector2(0.5f, 0)), (new Vector2(0, down + 30), new Vector2(0.5f, 1)), (new Vector2(0, -down - 30), new Vector2(0.5f, 0)),
                    (new Vector2(side, 24), new Vector2(0, 0.5f)), (new Vector2(-side, 24), new Vector2(1, 0.5f)), (new Vector2(0, down + 58), new Vector2(0.5f, 1)),
                    // farther off, where a narrow screen leaves no room near by
                    (new Vector2(70, down), new Vector2(0.5f, 1)), (new Vector2(84, down + 20), new Vector2(0.5f, 1)), (new Vector2(side + 44, -14), new Vector2(0, 0.5f))
                };
                bool placed = false;
                foreach ((Vector2 off, Vector2 pivot) in places)
                {
                    word.At = p + off;
                    word.Pivot = pivot;
                    Rect box = ClockWords.Box(word);
                    if (box.xMin < 6 || box.xMax > UiFactory.CanvasSize.x - 6 || taken.Exists(t => t.Overlaps(box))) continue;
                    placed = true;
                    taken.Add(box);
                    named.Add(box);
                    break;
                }

                word.Text.rectTransform.pivot = word.Pivot;
                word.Id = at;
                word.From = Falls[c.Tier] + FallAfter * IndexInTier(at) + FallSeconds;
                if (!placed) word.Alpha = 0;
            }

            return named;
        }

        int IndexInTier(int at)
        {
            int k = 0;
            for (int i = 0; i < at; i++)
            {
                if (book.Sorted[i].Tier == book.Sorted[at].Tier) k++;
            }

            return k;
        }

        /// <summary>Where a plate is now, in the picture: on its way down, or where it came to lie.</summary>
        Vector2 PlateNow(int i, float time)
        {
            ClockCase c = book.Sorted[i];
            float e = Mathf.Clamp01((time - Falls[c.Tier] - FallAfter * IndexInTier(i)) / FallSeconds);
            return Vector2.Lerp(restsAt[i], plates[i], e * e);
        }

        /// <summary>The plate under the pointer, -1 none.</summary>
        int PlateAt(Camera cam, Vector2 screen, float time)
        {
            int best = -1;
            float reach = Mathf.Max(plateSize.x, plateSize.y) * 0.75f * UiFactory.CanvasScale, least = reach * reach;
            for (int i = 0; i < plates.Count; i++)
            {
                Vector2 p = PlateNow(i, time);
                Vector2 s = cam.WorldToScreenPoint(allRoot.TransformPoint(allMesh.Place(p.x, p.y)));
                float d = (s - screen).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = i;
            }

            return best;
        }

        /// <summary>The pointer is on a plate: its name, and how far the best law missed beside the best simple guess, on a pane of glass of
        /// their own; the names that would show through it give way.</summary>
        void Tip()
        {
            tipWords.Clear();
            for (int i = 0; i < allWords.Count; i++)
            {
                if (allWords[i].Id >= 0) allWords[i].Until = 1e9f;
                allWords[i].Shown = -1;
            }

            laid = false;
            if (hot < 0 || hot >= plates.Count || inside) return;
            ClockCase c = book.Sorted[hot];
            Vector2 p = float.IsNaN(held) ? plates[hot] : PlateNow(hot, held * FallEnd);
            string miss = c.best_law != null && c.best_simple != null
                ? "“" + c.best_law.name + "” missed " + c.ratio.ToString("0.00", plain) + " times as far as “" + c.best_simple.name + "”."
                : "";
            float wide = UiFactory.CanvasSize.x;
            bool above = p.y > UiFactory.CanvasSize.y * 0.3f;
            float way = above ? -1 : 1;
            float x = Mathf.Clamp(p.x, 210, wide - 210);
            ClockWords.Word under = tipWords.Say(miss, 15, Plainly, new Vector2(x, p.y + way * (0.5f * plateSize.y + 16)), new Vector2(0.5f, above ? 0 : 1), 370,
                TextAlignmentOptions.Center);
            ClockWords.Word name = tipWords.Say(c.name, 18, Bright, new Vector2(x, under.At.y + way * (under.Size.y + 2)), new Vector2(0.5f, above ? 0 : 1), 370,
                TextAlignmentOptions.Center);
            Rect a = ClockWords.Box(under), b = ClockWords.Box(name);
            Rect glass = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin) - 14, Mathf.Min(a.yMin, b.yMin) - 9, Mathf.Max(a.xMax, b.xMax) + 14, Mathf.Max(a.yMax, b.yMax) + 9);
            for (int i = 0; i < allWords.Count; i++)
            {
                if (allWords[i].Id >= 0 && (allWords[i].Id == hot || ClockWords.Box(allWords[i]).Overlaps(glass))) allWords[i].Until = -1;
            }
        }

        /// <summary>The pane lies under the pointed words, wherever they were laid.</summary>
        void BehindPointed()
        {
            if (tipWords.Count < 2) return;
            Vector2 min = new Vector2(1e6f, 1e6f), max = new Vector2(-1e6f, -1e6f);
            for (int i = 0; i < tipWords.Count; i++)
            {
                ClockWords.Word w = tipWords[i];
                Vector2 low = w.Text.rectTransform.anchoredPosition - Vector2.Scale(w.Pivot, w.Size);
                min = Vector2.Min(min, low);
                max = Vector2.Max(max, low + w.Size);
            }

            tipGlass.anchoredPosition = min - new Vector2(14, 9);
            tipGlass.sizeDelta = max - min + new Vector2(28, 18);
        }
    }
}
