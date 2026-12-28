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
            // one thing alone on a tall screen: its rail stands upright and has the whole height
            if (tall && n == 1)
            {
                Post(size, first, falls);
                return;
            }

            float head = tall ? 300 : 206, tail = tall ? size.y - 250 : size.y - 290;
            // where the rows are on different measures, each measure has its name over its rows
            int groups = 0;
            foreach (ClockRow r in one.rows) groups += string.IsNullOrEmpty(r.head) ? 0 : 1;
            float headRoom = tall ? 24 : 30;
            float row = Mathf.Min(tall ? 92 : 150, (tail - head - headRoom * groups) / n), start = head + 0.5f * (tail - head - row * n - headRoom * groups);
            float plate = Mathf.Min(tall ? 22 : 40, row * (tall ? 0.34f : 0.46f));
            // one thing alone has its numbers at its plates, not in columns
            bool alone = n == 1;
            // on a narrower screen the columns close up, or nothing would be left for the rails
            float apart = Mathf.Clamp((size.x - 1200) / 4, 122, 175);
            float[] columns = { size.x - 160 - 2 * apart, size.x - 160 - apart, size.x - 160 };
            float a = tall ? 28 : alone ? Mathf.Min(480, 0.3f * size.x) : size.x < 1700 ? 450 : 580;
            float b = tall ? size.x - 28 : alone ? size.x - 300 : columns[0] - 115;
            // the law that won over all forecasts has the bright column and plates, the law itself or the simple guess
            bool guessed = one.won != null && one.best_simple != null && one.won.id == one.best_simple.id;
            // (in a light steel: white is only for what was measured)
            Color saidInk = guessed ? Color.Lerp(TierInk[tier], Color.black, 0.3f) : TierInk[tier], guessInk = guessed ? new Color(0.76f, 0.85f, 1f) : Quietly;
            int below = 0;

            for (int i = 0; i < n; i++)
            {
                ClockRow r = one.rows[i];
                if (!string.IsNullOrEmpty(r.head))
                {
                    below++;
                    float at = start + i * row + below * headRoom - 0.5f * headRoom;
                    oneWords.Say(r.head, tall ? 13 : 16, Plainly, new Vector2(tall ? 14 : Mathf.Max(24, a - 350), at), new Vector2(0, 0.5f), 0, TextAlignmentOptions.TopLeft, true);
                }

                float middle = start + (i + 0.5f) * row + below * headRoom, y = tall ? middle + Mathf.Min(9, 0.24f * row) : middle;
                // the last row of those on one measure: the values of the rail's marks stand under it
                bool closes = i == n - 1 || !string.IsNullOrEmpty(one.rows[i + 1].head);
                // nought, where the rail has one; on a stretched rail the marks it is stretched by
                void Mark(float share, string text)
                {
                    float at = Mathf.Lerp(a, b, share);
                    ClockMesh.Style tick = ClockMesh.Style.Of(ClockMesh.Steel, 1.25f);
                    tick.Near = -7;
                    oneMesh.Slab(new Vector2(at, y - plate * 0.56f), new Vector2(at, y + plate * 0.56f), 4, tick);
                    // on a phone the rows are too close for it between two measures: once, under all
                    if (closes && (!tall || i == n - 1)) oneWords.Say(text, tall ? 12 : 14, Quietly, new Vector2(at, y + plate * 0.6f + 2), new Vector2(0.5f, 1));
                }

                if (r.z.HasValue) Mark(r.z.Value, "0");
                if (one.ticks != null)
                {
                    foreach (object[] t in one.ticks) Mark(System.Convert.ToSingle(t[0], plain), (string)t[1]);
                }
                // the rail
                ClockMesh.Style rail = ClockMesh.Style.Of(ClockMesh.Steel, 0.55f);
                rail.Near = -8;
                int parts = Mathf.Max(1, Mathf.RoundToInt((b - a) / 90));
                for (int k = 0; k < parts; k++)
                    oneMesh.Plank(new Vector2(Mathf.Lerp(a - plate, b + plate, k / (float)parts) + 2, y), new Vector2(Mathf.Lerp(a - plate, b + plate, (k + 1f) / parts) - 2, y), 4, rail);

                float when = 0.25f + 0.07f * i;
                if (r.g.HasValue)
                {
                    ClockMesh.Style guess = ClockMesh.Style.Of(ClockMesh.Steel, guessed ? 1.45f : 0.85f);
                    guess.Move = ClockMesh.Move.Loose;
                    guess.At = when;
                    guess.Lasts = 0.4f;
                    guess.Near = -2;
                    oneMesh.Plate(new Vector2(Mathf.Lerp(a, b, r.g.Value), y), plate * 0.82f, plate * 0.62f, guess);
                }

                if (r.s.HasValue)
                {
                    ClockMesh.Style said = ClockMesh.Style.Of(tier, guessed ? 0.7f : 1.2f);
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
                    float step = plate * 0.95f + 18, reach = UiFactory.CanvasSize.x;
                    oneWords.Say(r.name, 24, Plainly, new Vector2(a - plate - 22, y), new Vector2(1, 0.5f), 380, TextAlignmentOptions.Right);
                    void At(float share, float dy, string text, Color colour, float from)
                    {
                        ClockWords.Word w = oneWords.Say(text, 19, colour, new Vector2(Mathf.Lerp(a, b, share), y + dy), new Vector2(0.5f, 0.5f));
                        w.At.x = Mathf.Clamp(w.At.x, 0.5f * w.Size.x + 8, reach - 0.5f * w.Size.x - 8);
                        w.From = from;
                    }

                    if (r.m.HasValue) At(r.m.Value, -step, "measured: " + r.measured, Bright, came);
                    if (r.s.HasValue) At(r.s.Value, step, one.said_name + ": " + r.said, TierInk[tier], when);
                    if (r.g.HasValue) At(r.g.Value, step, one.guess_name + ": " + r.guess, Quietly, when);
                }
                else if (!tall)
                {
                    oneWords.Say(r.name, 17, Plainly, new Vector2(a - plate - 22, y), new Vector2(1, 0.5f), Mathf.Min(420, a - plate - 34), TextAlignmentOptions.Right);
                    oneWords.Say(r.measured, 18, Bright, new Vector2(columns[0], y), new Vector2(0.5f, 0.5f)).From = came;
                    oneWords.Say(r.said, 18, saidInk, new Vector2(columns[1], y), new Vector2(0.5f, 0.5f)).From = when;
                    oneWords.Say(r.guess, 18, guessInk, new Vector2(columns[2], y), new Vector2(0.5f, 0.5f)).From = when;
                }
                else
                {
                    // (where the rows are close the words are small enough to stay clear of the plates of the row above)
                    float up = middle - 0.24f * row - (row > 40 ? 3 : 0), small = Mathf.Min(n > 8 ? 12 : 15, 0.45f * row);
                    oneWords.Say(r.name, small, Plainly, new Vector2(14, up), new Vector2(0, 0.5f));
                    // the three numbers in the order of the key: measured, the law, the simple guess
                    ClockWords.Word guessWord = oneWords.Say(r.guess, small, guessInk, new Vector2(size.x - 10, up), new Vector2(1, 0.5f));
                    guessWord.From = when;
                    float to = size.x - 18 - guessWord.Size.x;
                    ClockWords.Word saidWord = oneWords.Say(r.said, small, saidInk, new Vector2(to, up), new Vector2(1, 0.5f));
                    saidWord.From = when;
                    oneWords.Say(r.measured, small, Bright, new Vector2(to - 8 - saidWord.Size.x, up), new Vector2(1, 0.5f)).From = came;
                }
            }

            // the three columns, or their key
            string theirs = one.said_name, simple = one.guess_name;
            if (alone) { }
            else if (!tall)
            {
                float y = start - 28, width = apart - 8;
                oneWords.Say("measured", 17, Bright, new Vector2(columns[0], y), new Vector2(0.5f, 0), width, TextAlignmentOptions.Bottom);
                oneWords.Say(theirs, 17, saidInk, new Vector2(columns[1], y), new Vector2(0.5f, 0), width, TextAlignmentOptions.Bottom);
                oneWords.Say(simple, 17, guessInk, new Vector2(columns[2], y), new Vector2(0.5f, 0), width, TextAlignmentOptions.Bottom);
            }
            else Key(tier, new Vector2(14, start - 16), theirs, simple);

            // what is counted, once, over the names
            string unit = Capital(one.unit);
            if (!string.IsNullOrEmpty(unit))
            {
                // one thing alone has it under its plates, where its name and numbers leave room
                if (alone) oneWords.Say(unit, 15, Quietly, new Vector2(0.5f * size.x, start + 0.5f * row + 100), new Vector2(0.5f, 0.5f), 0, TextAlignmentOptions.Center);
                else if (tall) oneWords.Say(unit, 13, Quietly, new Vector2(14, start - 36), new Vector2(0, 0), size.x - 28);
                else oneWords.Say(unit, 15, Quietly, new Vector2(a - plate - 22, start - 28), new Vector2(1, 0), Mathf.Min(420, a - plate - 34), TextAlignmentOptions.BottomRight);
            }

            string beneath = one.of > n ? n.ToString(plain) + " of " + one.of.ToString("N0", plain) + ", from the best hit to the worst" : "";
            if (!string.IsNullOrEmpty(one.scale_note)) beneath += (beneath.Length > 0 ? ". " : "") + one.scale_note;
            if (beneath.Length > 0)
                oneWords.Say(beneath, tall ? 13 : 15, Quietly, new Vector2(0.5f * size.x, start + n * row + headRoom * groups + (tall ? 8 : 18)), new Vector2(0.5f, 1),
                    tall ? size.x - 24 : 0, TextAlignmentOptions.Center);
        }

        /// <summary>One thing alone on a tall screen: its rail stands upright from the foot of the picture to its head. What was measured comes
        /// down it, at the left; what the law said and, dim, the simple guess stand at its right, each with its number beside it.</summary>
        void Post(Vector2 size, float falls_at, float falls)
        {
            ClockRow r = one.rows[0];
            int tier = one.Tier;
            const float when = 0.25f, plate = 52, beside = 190;
            // the law that won over all forecasts has the bright plate, the law itself or the simple guess
            bool guessed = one.won != null && one.best_simple != null && one.won.id == one.best_simple.id;
            Color saidInk = guessed ? Color.Lerp(TierInk[tier], Color.black, 0.3f) : TierInk[tier], guessInk = guessed ? new Color(0.76f, 0.85f, 1f) : Quietly;
            float x = 0.5f * size.x, foot = size.y - 215 - lift - 66, head = 324;
            float Height(float share) => Mathf.Lerp(foot, head, share);

            oneWords.Say(r.name, 22, Bright, new Vector2(x, head - 54), new Vector2(0.5f, 0.5f), size.x - 24, TextAlignmentOptions.Center);

            // the rail
            ClockMesh.Style rail = ClockMesh.Style.Of(ClockMesh.Steel, 0.6f);
            rail.Near = -8;
            float from = foot + 0.5f * plate, to = head - 0.5f * plate;
            int parts = Mathf.Max(1, Mathf.RoundToInt((from - to) / 80));
            for (int k = 0; k < parts; k++)
                oneMesh.Plank(new Vector2(x, Mathf.Lerp(from, to, k / (float)parts) - 2), new Vector2(x, Mathf.Lerp(from, to, (k + 1f) / parts) + 2), 9, rail);

            void Mark(float share, string text)
            {
                float y = Height(share);
                ClockMesh.Style tick = ClockMesh.Style.Of(ClockMesh.Steel, 1.25f);
                tick.Near = -7;
                oneMesh.Slab(new Vector2(x - 0.6f * plate, y), new Vector2(x + 0.6f * plate, y), 5, tick);
                oneWords.Say(text, 16, Quietly, new Vector2(x - 0.6f * plate - 8, y), new Vector2(1, 0.5f), 0, TextAlignmentOptions.Right);
            }

            if (r.z.HasValue) Mark(r.z.Value, "0");
            if (one.ticks != null)
            {
                foreach (object[] t in one.ticks) Mark(Convert.ToSingle(t[0], plain), (string)t[1]);
            }

            // whose it is, small, and the number, large: beside the plate, at the left or at the right of the rail
            void Name(float y, bool right, string whose, string number, Color ink, float comes)
            {
                Vector2 pivot = new Vector2(right ? 0 : 1, 0.5f);
                float at = x + (right ? 1 : -1) * (0.9f * plate + 10);
                TextAlignmentOptions aligned = right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                ClockWords.Word upper = oneWords.Say(whose, 16, ink, Vector2.zero, pivot, beside, aligned);
                ClockWords.Word lower = oneWords.Say(number, 22, ink, Vector2.zero, pivot, beside, aligned);
                upper.At = new Vector2(at, y - 0.5f * lower.Size.y - 1);
                lower.At = new Vector2(at, y + 0.5f * upper.Size.y + 1);
                upper.From = lower.From = comes;
            }

            ClockMesh.Style Loose(int colour, float bright, float from_)
            {
                ClockMesh.Style s = ClockMesh.Style.Of(colour, bright);
                s.Move = ClockMesh.Move.Loose;
                s.At = from_;
                s.Lasts = 0.4f;
                return s;
            }

            float saidAt = r.s.HasValue ? Height(r.s.Value) : -1000;
            if (r.g.HasValue)
            {
                ClockMesh.Style guess = Loose(ClockMesh.Steel, guessed ? 1.45f : 0.85f, when);
                guess.Near = -2;
                float y = Height(r.g.Value);
                oneMesh.Plate(new Vector2(x, y), plate * 0.82f, plate * 0.62f, guess);
                // the two names at the right stand apart, also where the numbers are nearly the same
                if (Mathf.Abs(y - saidAt) < 56) y = saidAt + (y < saidAt ? -56 : 56);
                Name(y, true, one.guess_name, r.guess, guessInk, when);
            }

            if (r.s.HasValue)
            {
                ClockMesh.Style said = Loose(tier, guessed ? 0.7f : 1.2f, when + 0.15f);
                said.Near = 4;
                oneMesh.Plate(new Vector2(x + 0.36f * plate, saidAt), plate, plate * 0.7f, said);
                Name(saidAt, true, one.said_name, r.said, saidInk, when);
            }

            if (r.m.HasValue)
            {
                ClockMesh.Style measured = ClockMesh.Style.Of(ClockMesh.White, 1.05f);
                // it comes from above; before its time it is not there
                measured.Move = ClockMesh.Move.Fall;
                measured.At = falls_at;
                measured.Lasts = falls;
                measured.Near = 8;
                measured.Edge = 1;
                measured.From = new Vector2(0, -130);
                measured.Hidden = true;
                float y = Height(r.m.Value);
                oneMesh.Plate(new Vector2(x - 0.36f * plate, y), plate, plate * 0.7f, measured);
                Name(y, false, "measured", r.measured, Bright, falls_at + falls * 0.7f);
            }

            string unit = Capital(one.unit);
            if (!string.IsNullOrEmpty(one.scale_note)) unit = string.IsNullOrEmpty(unit) ? one.scale_note : unit + ". " + one.scale_note;
            if (!string.IsNullOrEmpty(unit))
                oneWords.Say(unit, 14, Quietly, new Vector2(x, foot + 48), new Vector2(0.5f, 0.5f), size.x - 28, TextAlignmentOptions.Center);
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
