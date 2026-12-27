using System;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // Pairs: things side by side, each on a rail of its own. What the law said stands there in the tier's colour and, dim, what the best
        // simple guess said. Then time runs and what was measured comes down, white. The shorter the gap, the better.

        void Pairs(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            int tier = one.Tier, n = one.rows.Length;
            const float first = 2.2f, after = 0.22f, falls = 0.6f;
            float last = first + after * (n - 1) + falls;
            Timing(first - 0.1f, last - first + 0.1f, last + 0.3f, first - 0.3f);

            float head = tall ? 300 : 206, tail = tall ? size.y - 250 : size.y - 290;
            float row = Mathf.Min(tall ? 92 : 150, (tail - head) / n), start = head + 0.5f * (tail - head - row * n);
            float plate = Mathf.Min(tall ? 22 : 40, row * (tall ? 0.34f : 0.46f));
            // one thing alone has its numbers at its plates, not in columns
            bool alone = n == 1;
            float a = tall ? 28 : alone ? 480 : 580, b = tall ? size.x - 28 : alone ? size.x - 300 : size.x - 640;
            float[] columns = { size.x - 520, size.x - 345, size.x - 160 };

            for (int i = 0; i < n; i++)
            {
                ClockRow r = one.rows[i];
                float middle = start + (i + 0.5f) * row, y = tall ? middle + 9 : middle;
                // the rail
                ClockMesh.Style rail = ClockMesh.Style.Of(ClockMesh.Steel, 0.55f);
                rail.Near = -8;
                int parts = Mathf.Max(1, Mathf.RoundToInt((b - a) / 90));
                for (int k = 0; k < parts; k++)
                    oneMesh.Plank(new Vector2(Mathf.Lerp(a - plate, b + plate, k / (float)parts) + 2, y), new Vector2(Mathf.Lerp(a - plate, b + plate, (k + 1f) / parts) - 2, y), 4, rail);

                float when = 0.25f + 0.07f * i;
                if (r.g.HasValue)
                {
                    ClockMesh.Style guess = ClockMesh.Style.Of(ClockMesh.Steel, 0.85f);
                    guess.Move = ClockMesh.Move.Loose;
                    guess.At = when;
                    guess.Lasts = 0.4f;
                    guess.Near = -2;
                    oneMesh.Plate(new Vector2(Mathf.Lerp(a, b, r.g.Value), y), plate * 0.82f, plate * 0.62f, guess);
                }

                if (r.s.HasValue)
                {
                    ClockMesh.Style said = ClockMesh.Style.Of(tier, 1.2f);
                    said.Move = ClockMesh.Move.Loose;
                    said.At = when + 0.15f;
                    said.Lasts = 0.4f;
                    said.Near = 4;
                    oneMesh.Plate(new Vector2(Mathf.Lerp(a, b, r.s.Value), y + plate * 0.36f), plate, plate * 0.7f, said);
                }

                if (r.m.HasValue)
                {
                    ClockMesh.Style measured = ClockMesh.Style.Of(ClockMesh.White, 1.05f);
                    measured.Move = ClockMesh.Move.Fall;
                    measured.At = first + after * i;
                    measured.Lasts = falls;
                    measured.Near = 8;
                    measured.Edge = 1;
                    float x = Mathf.Lerp(a, b, r.m.Value);
                    // it comes from above; before its time it is not there
                    measured.From = new Vector2(0, -46);
                    measured.Hidden = true;
                    oneMesh.Plate(new Vector2(x, y - plate * 0.36f), plate, plate * 0.7f, measured);
                    if (r.s.HasValue)
                    {
                        // the gap between said and measured
                        float to = Mathf.Lerp(a, b, r.s.Value);
                        if (Mathf.Abs(to - x) > plate * 0.6f)
                        {
                            ClockMesh.Style gap = ClockMesh.Style.Of(ClockMesh.White, 0.75f);
                            gap.Move = ClockMesh.Move.Appear;
                            gap.At = first + after * i + falls;
                            gap.Near = 2;
                            oneMesh.Plank(new Vector2(x + Mathf.Sign(to - x) * plate * 0.5f, y), new Vector2(to - Mathf.Sign(to - x) * plate * 0.5f, y), 5, gap);
                        }
                    }
                }

                // words
                float came = first + after * i + falls * 0.7f;
                if (alone)
                {
                    float near = tall ? 13 : 19, step = plate * 0.95f + (tall ? 12 : 18), reach = UiFactory.CanvasSize.x;
                    if (!tall) oneWords.Say(r.name, 24, Plainly, new Vector2(a - plate - 22, y), new Vector2(1, 0.5f), 380, TextAlignmentOptions.Right);
                    else oneWords.Say(r.name, 17, Plainly, new Vector2(0.5f * reach, y - step - 52), new Vector2(0.5f, 0.5f));
                    void At(float share, float dy, string text, Color colour, float from)
                    {
                        ClockWords.Word w = oneWords.Say(text, near, colour, new Vector2(Mathf.Lerp(a, b, share), y + dy), new Vector2(0.5f, 0.5f));
                        w.At.x = Mathf.Clamp(w.At.x, 0.5f * w.Size.x + 8, reach - 0.5f * w.Size.x - 8);
                        w.From = from;
                    }

                    if (r.m.HasValue) At(r.m.Value, -step, "measured: " + r.measured, Bright, came);
                    if (r.s.HasValue) At(r.s.Value, step, one.said_name + ": " + r.said, TierInk[tier], when);
                    if (r.g.HasValue) At(r.g.Value, tall ? step + 20 : step, one.guess_name + ": " + r.guess, Quietly, when);
                }
                else if (!tall)
                {
                    oneWords.Say(r.name, 17, Plainly, new Vector2(a - plate - 22, y), new Vector2(1, 0.5f), 420, TextAlignmentOptions.Right);
                    oneWords.Say(r.measured, 18, Bright, new Vector2(columns[0], y), new Vector2(0.5f, 0.5f)).From = came;
                    oneWords.Say(r.said, 18, TierInk[tier], new Vector2(columns[1], y), new Vector2(0.5f, 0.5f)).From = when;
                    oneWords.Say(r.guess, 18, Quietly, new Vector2(columns[2], y), new Vector2(0.5f, 0.5f)).From = when;
                }
                else
                {
                    float up = middle - 0.24f * row - 3;
                    oneWords.Say(r.name, n > 8 ? 13 : 15, Plainly, new Vector2(14, up), new Vector2(0, 0.5f));
                    ClockWords.Word measured = oneWords.Say(r.measured, n > 8 ? 13 : 15, Bright, new Vector2(size.x - 12, up), new Vector2(1, 0.5f));
                    measured.From = came;
                    // what was said, before it in the tier's colour
                    oneWords.Say(r.said, n > 8 ? 13 : 15, TierInk[tier], new Vector2(size.x - 22 - measured.Size.x, up), new Vector2(1, 0.5f)).From = when;
                }
            }

            // the three columns, or their key
            string theirs = one.said_name, simple = one.guess_name;
            if (alone) { }
            else if (!tall)
            {
                float y = start - 28;
                oneWords.Say("measured", 17, Bright, new Vector2(columns[0], y), new Vector2(0.5f, 0), 165, TextAlignmentOptions.Bottom);
                oneWords.Say(theirs, 17, TierInk[tier], new Vector2(columns[1], y), new Vector2(0.5f, 0), 165, TextAlignmentOptions.Bottom);
                oneWords.Say(simple, 17, Quietly, new Vector2(columns[2], y), new Vector2(0.5f, 0), 165, TextAlignmentOptions.Bottom);
            }
            else Key(tier, new Vector2(14, start - 16), theirs, simple);

            if (one.of > n)
                oneWords.Say(n.ToString(plain) + " of " + one.of.ToString("N0", plain) + ", spread from the nearest to the farthest", tall ? 13 : 15, Quietly,
                    new Vector2(0.5f * size.x, start + n * row + (tall ? 6 : 10)), new Vector2(0.5f, 1));
        }

        /// <summary>What the three kinds of plate are, on a phone, which has no room for columns.</summary>
        void Key(int tier, Vector2 at, string said, string guess)
        {
            float x = at.x, y = at.y - 6, text = 13;

            void One(int colour, float bright, float edge, string word, Color ink)
            {
                ClockMesh.Style s = ClockMesh.Style.Of(colour, bright);
                s.Edge = edge;
                oneMesh.Plate(new Vector2(x + 8, y), 15, 11, s);
                ClockWords.Word w = oneWords.Say(word, text, ink, new Vector2(x + 21, y), new Vector2(0, 0.5f));
                x += 21 + w.Size.x + 12;
            }

            One(ClockMesh.White, 1, 1, "measured", Bright);
            if (x + 21 + 7 * said.Length > UiFactory.CanvasSize.x - 10) (x, y) = (at.x, y + 17);
            One(tier, 1.2f, 0, said, TierInk[tier]);
            if (x + 21 + 7 * guess.Length > UiFactory.CanvasSize.x - 10) (x, y) = (at.x, y + 17);
            One(ClockMesh.Steel, 0.85f, 0, guess, Quietly);
        }
    }
}
