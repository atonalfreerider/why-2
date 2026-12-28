using System;
using System.Collections.Generic;
using System.Linq;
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
        /// drawn together the farther out, so that the farthest stays on the screen. At 1 its middle is at <paramref name="on"/>.</summary>
        static float HeightOf(in Band b, float ratio, float half, float on) => ratio <= 1
            ? Mathf.Lerp(b.White - half, on, ratio)
            : Mathf.Lerp(on, b.Steel - half - b.Over, 1 - Mathf.Exp(-(ratio - 1) / 0.35f));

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
                pitch = (wide - 94) / 16f;
                for (int t = 0; t < 3; t++)
                {
                    float y = top + t * each;
                    bands[t] = new Band { Left = 14, Right = 14 + count[t] * pitch, Steel = y + each * 0.36f, White = y + each * 0.90f, Over = each * 0.20f };
                    Bar(10, wide - 80, bands[t].Steel, ClockMesh.Steel, 1.05f);
                    Bar(10, wide - 80, bands[t].White, ClockMesh.White, 1.5f);
                }

                plateSize = new Vector2(pitch * 0.86f, pitch * 0.62f);
                allWords.Say("as before", 13, Plainly, new Vector2(wide - 12, bands[0].Steel + 3), new Vector2(1, 0.5f));
                allWords.Say("what came", 13, Plainly, new Vector2(wide - 12, bands[0].White + 3), new Vector2(1, 0.5f));
            }

            int[] nth = new int[3];
            float half = 0.5f * plateSize.y;
            for (int i = 0; i < book.Sorted.Count; i++)
            {
                ClockCase c = book.Sorted[i];
                Band b = bands[c.Tier];
                int k = nth[c.Tier]++;
                float x = b.Left + (k + 0.5f) * pitch, y = HeightOf(b, c.ratio, half + 2, tall ? b.Steel : b.Steel - half - 2), start = b.Steel - half - 2, when = Falls[c.Tier] + FallAfter * k;
                plates.Add(new Vector2(x, y));
                restsAt.Add(new Vector2(x, start));
                // bright: it beat "as before", and so many are counted under its tier; dim: it did not
                ClockMesh.Style plate = ClockMesh.Style.Of(c.Tier, c.verdict == "better" ? 1.2f : 0.5f);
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
                // (what is counted are clocks, in each of which several laws speak)
                string beat = "In " + tier.better.ToString(plain) + " of " + tier.of.ToString(plain) + " a law beat “as before”";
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

            // the thought of it, in the room that the people's plates leave free; said before the names, so that they keep clear of it
            Band people = bands[2];
            float middle = tall ? 0.5f * (people.Steel + people.White) + 2 : 0.5f * (people.Steel + people.White) + 36;
            float across = tall ? 0.5f * wide : Mathf.Min(0.5f * (people.Left + people.Right), wide - 250);
            ClockWords.Word thought = allWords.Say("The nearer to us,\nthe less our laws help.", tall ? 22 : 40, Bright, new Vector2(across, middle), new Vector2(0.5f, 0.5f), 0,
                TextAlignmentOptions.Center);
            thought.From = SentenceAt;

            // what "beat" means, and so what the bright plates are
            if (!tall) allWords.Say(book.beat, 15, Quietly, new Vector2(0.5f * wide, people.White + 138), new Vector2(0.5f, 0.5f)).From = SentenceAt;
            else
                // (one line: with two the second would lie on the people's bar in a low window)
                allWords.Say(book.beat, 11, Quietly, new Vector2(0.5f * wide, ClockWords.Box(thought).yMax + 2), new Vector2(0.5f, 1), wide - 40,
                    TextAlignmentOptions.Top).From = SentenceAt;

            List<Rect> named = Names(bands, tall);
            Marks(bands, named);

            allMesh.Write(allCut);
            laid = false;
            if (!inside) Tip();
        }

        /// <summary>How far below the steel bar a plate that got away begins: the room for its marks.</summary>
        (float from, float to) Way(Band[] bands, int i) => (bands[book.Sorted[i].Tier].Steel + 11, plates[i].y - 0.5f * plateSize.y - 2);

        /// <summary>Loose marks of steel from the bar of the guess down to every plate that got away from it; they leave the names clear. Where a
        /// plate got only a little way, its one mark is as short as the way is.</summary>
        void Marks(Band[] bands, List<Rect> named)
        {
            for (int i = 0; i < book.Sorted.Count; i++)
            {
                ClockCase c = book.Sorted[i];
                Vector2 p = plates[i];
                float start = restsAt[i].y, when = Falls[c.Tier] + FallAfter * IndexInTier(i);
                (float from, float to) = Way(bands, i);
                // (on a phone the smallest ways are shorter than any mark: the plate's brightness says it)
                if (c.verdict != "better" || to - from < 3) continue;
                ClockMesh.Style mark = ClockMesh.Style.Of(ClockMesh.Steel, 1.15f);
                mark.Move = ClockMesh.Move.Loose;
                mark.Lasts = 0.25f;
                mark.Id = i;
                mark.Near = -4;
                float length = Mathf.Min(12, to - from);
                for (float at = from; at + length <= to + 0.5f; at += 21)
                {
                    Rect dash = new Rect(p.x - 3, at, 6, length);
                    if (at > from && named.Exists(r => r.Overlaps(dash))) continue;
                    // as the plate passes it
                    mark.At = when + FallSeconds * Mathf.Sqrt(Mathf.Clamp01((at - start) / Mathf.Max(1, p.y - start)));
                    allMesh.Plank(new Vector2(p.x, at), new Vector2(p.x, at + length), 6, mark);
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

        static float Apart(Rect r, Vector2 p) =>
            Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax)));

        /// <summary>The names of those that are named. Each stands plainly beside its own plate, nearer to it than to any other; where there is no
        /// such room, farther off with a line of steel from the plate to it.</summary>
        List<Rect> Names(Band[] bands, bool tall)
        {
            List<Rect> named = new List<Rect>();
            List<Rect> taken = new List<Rect>(), said = new List<Rect>();
            float w = plateSize.x, h = plateSize.y;
            foreach (Vector2 p in plates) taken.Add(new Rect(p.x - 0.5f * w, p.y - 0.5f * h, w, h));
            for (int i = 0; i < allWords.Count; i++) said.Add(ClockWords.Box(allWords[i]));
            taken.AddRange(said);
            float across = UiFactory.CanvasSize.x;
            foreach (Band b in bands)
            {
                taken.Add(new Rect(0, b.Steel - 2, across, 11));
                taken.Add(new Rect(0, b.White - 2, across, 11));
            }
            // and the first mark below each plate that got away
            for (int i = 0; i < plates.Count; i++)
            {
                (float from, float to) = Way(bands, i);
                if (book.Sorted[i].verdict == "better" && to - from >= 3) taken.Add(new Rect(plates[i].x - 3, from, 6, Mathf.Min(12, to - from)));
            }

            float size = tall ? 13 : 15;
            List<(Vector2 a, Vector2 b)> ties = new List<(Vector2 a, Vector2 b)>();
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
                    (new Vector2(70, down), new Vector2(0.5f, 1)), (new Vector2(84, down + 20), new Vector2(0.5f, 1)), (new Vector2(side + 44, -14), new Vector2(0, 0.5f)),
                    (new Vector2(side + 30, 34), new Vector2(0, 0.5f)), (new Vector2(-side - 30, 34), new Vector2(1, 0.5f)), (new Vector2(0, down + 44), new Vector2(0.5f, 1)),
                    (new Vector2(0, -down - 56), new Vector2(0.5f, 0)), (new Vector2(-70, down + 28), new Vector2(0.5f, 1)), (new Vector2(56, -down - 34), new Vector2(0.5f, 0)),
                    (new Vector2(-56, -down - 34), new Vector2(0.5f, 0))
                };
                bool placed = false;
                for (int pass = 0; pass < 2 && !placed; pass++)
                {
                    foreach ((Vector2 off, Vector2 pivot) in places)
                    {
                        word.At = p + off;
                        word.Pivot = pivot;
                        Rect box = ClockWords.Box(word);
                        // two names keep a little air between them
                        float gap = tall ? 0 : 3;
                        Rect wider = new Rect(box.x - 5, box.y - gap, box.width + 10, box.height + 2 * gap);
                        if (box.xMin < 6 || box.xMax > across - 6 || taken.Exists(t => t.Overlaps(wider))) continue;
                        // on a phone the three fields stand under one another: a name stays in its own
                        if (tall && (box.yMin < bands[c.Tier].Steel - 0.66f * (bands[c.Tier].White - bands[c.Tier].Steel) || box.yMax > bands[c.Tier].White)) continue;
                        // nor does it stand on the line to another name
                        if (ties.Exists(t => Enumerable.Range(0, 21).Any(s => wider.Contains(Vector2.Lerp(t.a, t.b, s / 20f))))) continue;
                        float own = Apart(box, p), other = float.MaxValue;
                        for (int k = 0; k < plates.Count; k++)
                        {
                            if (k != at) other = Mathf.Min(other, Apart(box, plates[k]));
                        }

                        Vector2 end = new Vector2(Mathf.Clamp(p.x, box.xMin + 4, box.xMax - 4), Mathf.Clamp(p.y, box.yMin, box.yMax));
                        if (pass == 0)
                        {
                            if (own > 0.5f * Mathf.Max(w, h) + 9 || own >= other - 2) continue;
                        }
                        else
                        {
                            // the line to it runs through no other plate, no name and no other words
                            bool clear = true;
                            for (int s = 1; s < 20 && clear; s++)
                            {
                                Vector2 q = Vector2.Lerp(p, end, s / 20f);
                                if (Mathf.Abs(q.x - p.x) <= 0.5f * w && Mathf.Abs(q.y - p.y) <= 0.5f * h) continue;
                                clear = !named.Exists(r => r.Contains(q)) && !said.Exists(r => r.Contains(q));
                                for (int k = 0; k < plates.Count && clear; k++)
                                    clear = k == at || Mathf.Abs(q.x - plates[k].x) > 0.5f * w || Mathf.Abs(q.y - plates[k].y) > 0.5f * h;
                            }

                            // and crosses no other such line
                            if (!clear || ties.Exists(t => Cross(t.a, t.b, p, end))) continue;
                            Tie(p, end, Falls[c.Tier] + FallAfter * IndexInTier(at) + FallSeconds);
                            ties.Add((p, end));
                        }

                        placed = true;
                        taken.Add(box);
                        named.Add(box);
                        break;
                    }
                }

                word.Text.rectTransform.pivot = word.Pivot;
                word.Id = at;
                word.From = Falls[c.Tier] + FallAfter * IndexInTier(at) + FallSeconds;
                if (!placed) word.Alpha = 0;
            }

            return named;
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 from, Vector2 to, Vector2 p) => (to.x - from.x) * (p.y - from.y) - (to.y - from.y) * (p.x - from.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        /// <summary>A line of small steel pieces from a plate to its name, which had to stand farther off.</summary>
        void Tie(Vector2 plate, Vector2 name, float when)
        {
            Vector2 way = name - plate;
            float length = way.magnitude;
            if (length < 1) return;
            way /= length;
            // from just outside the plate to just before the letters
            float from = Mathf.Min(Mathf.Abs(way.x) > 1e-3f ? 0.5f * plateSize.x / Mathf.Abs(way.x) : length, Mathf.Abs(way.y) > 1e-3f ? 0.5f * plateSize.y / Mathf.Abs(way.y) : length) + 2;
            ClockMesh.Style s = ClockMesh.Style.Of(ClockMesh.Steel, 1.4f);
            s.Move = ClockMesh.Move.Appear;
            s.At = when;
            s.Near = -3;
            // beside its plate a name needs none: a stub would read as a stroke before the word
            if (length - from < 13) return;
            for (float at = from; at < length - 3; at += 9) allMesh.Plank(plate + way * at, plate + way * Mathf.Min(length - 2, at + 6), 3, s);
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
            // the law and the best simple guess, each with how far off it was, in the data's own words
            string Said(ClockName of)
            {
                foreach (ClockSpoke s in c.laws)
                {
                    if (of != null && s.id == of.id) return s.name + ": " + s.miss;
                }

                return "";
            }

            string miss = Said(c.best_law) + "\n" + Said(c.best_simple);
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
