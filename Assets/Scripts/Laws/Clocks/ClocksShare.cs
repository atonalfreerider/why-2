using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // Shares: a block of a hundred plates for each group. Those said to fall (to leave office, to die out, to lose votes) are loose; then
        // time runs and those that did fall drop out of the block and lie dark below it.

        /// <summary>How wide the heap beside a block is: ten plates a row, lying over each other.</summary>
        const float HeapWide = 96;

        void Share(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            int tier = one.Tier, groups = one.groups.Length;
            // at elections the number said is how many would lose, not how many would stay
            bool losing = one.points != null;
            const float begins = 2.2f, spread = 1.4f, drop = 0.9f;
            Timing(begins, spread + drop, begins + spread + drop + 0.5f, begins - 0.3f);

            // one group alone on a phone has the whole width, and stands as on a wide screen
            bool beside = tall && groups > 1;
            // one or two groups on a phone begin higher up, and their blocks are larger
            float head = !tall ? 188 : groups < 3 ? 252 : 290, step = beside ? 7 : !tall ? 15 : 11;
            // on a phone the blocks are as large as the words under them leave room for
            float foot = size.y - 215 - lift - 8, each = beside ? Mathf.Min(232, (foot - head - 14) / groups) : Mathf.Min(520, (size.x - (tall ? 20 : 160)) / groups);
            float cell = !tall ? 30 : groups == 1 ? 28 : groups == 2 ? 20 : 14;
            if (beside) cell = Mathf.Min(cell, (each - 12) / 10);
            // one group alone on a phone: the words over its block, what fell out of it in a heap beside it
            else if (tall) cell = Mathf.Min(cell, (foot - head - 96 - (one.points != null ? 56 : 32)) / 10);

            float plate = cell * 0.8f, block = 10 * cell;
            for (int g = 0; g < groups; g++)
            {
                ClockGroup group = one.groups[g];
                float x, y;
                if (!beside)
                {
                    x = 0.5f * size.x + (g - 0.5f * (groups - 1)) * each - 0.5f * block;
                    // (on a phone the heap beside it shares the width)
                    if (tall) x -= 0.5f * (14 + HeapWide);
                    y = head + (tall ? 96 : 112);
                }
                else
                {
                    x = 16;
                    y = head + 14 + g * each;
                }

                int gone = losing ? group.came : 100 - group.came, expected = losing ? group.said : 100 - group.said;
                gone = Mathf.Clamp(gone, 0, 100);
                expected = Mathf.Clamp(expected, 0, 100);
                // which are said to go, and which go: the same order of chance, so that they are the same as far as the numbers allow
                int[] order = new int[100];
                for (int i = 0; i < 100; i++) order[i] = i;
                System.Random dice = new System.Random(31 + g);
                for (int i = 99; i > 0; i--)
                {
                    int j = dice.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                for (int k = 0; k < 100; k++)
                {
                    int i = order[k];
                    Vector2 at = new Vector2(x + (i % 10 + 0.5f) * cell, y + (i / 10 + 0.5f) * cell);
                    bool loose = k < expected, falls = k < gone;
                    ClockMesh.Style s = ClockMesh.Style.Of(tier, loose ? 0.95f : 1.05f);
                    s.Id = -1;
                    float w = plate, h = plate * 0.78f;
                    if (loose)
                    {
                        at += new Vector2((float)dice.NextDouble() - 0.5f, (float)dice.NextDouble() - 0.5f) * cell * 0.34f;
                        w *= 0.78f;
                        h *= 0.78f;
                        s.Move = ClockMesh.Move.Loose;
                        s.Lasts = 0.5f;
                        s.At = 0.2f + 0.5f * (float)dice.NextDouble();
                    }
                    else
                    {
                        s.Move = ClockMesh.Move.Appear;
                        s.At = 0.1f + 0.04f * (i / 10);
                    }

                    if (falls)
                    {
                        // into a heap under the block
                        // stacked from the foot up, ten to a row as in the block
                        float hx = x + (k % 10 + 0.5f) * cell, hy = y + block + 30 + step * (10 - k / 10);
                        if (tall) (hx, hy) = (x + block + 14 + (k % 10 + 0.5f) * 8f, y + block - 6 - step * (k / 10));
                        s.Move = ClockMesh.Move.Drop;
                        s.At = begins + spread * (float)dice.NextDouble();
                        s.Lasts = drop;
                        s.From = new Vector2(hx, hy) - at;
                        s.Near = 2 + 0.05f * k;
                    }

                    oneMesh.Plate(at, w, h, s);
                }

                string said = "said " + group.said.ToString(plain), came = "came " + group.came.ToString(plain);
                // over the block what is counted and the two numbers, so that nothing falls across them
                if (!beside)
                {
                    float middle = tall ? 0.5f * size.x : x + 0.5f * block;
                    oneWords.Say(group.name, tall ? 17 : 20, Bright, new Vector2(middle, y - 68), new Vector2(0.5f, 0), tall ? size.x - 24 : 420, TextAlignmentOptions.Bottom);
                    oneWords.Say(one.counted, tall ? 14 : 16, Quietly, new Vector2(middle, y - 52), new Vector2(0.5f, 0.5f)).From = 0.6f;
                    ClockWords.Word first = oneWords.Say(said, tall ? 24 : 30, TierInk[tier], new Vector2(middle - 10, y - 24), new Vector2(1, 0.5f));
                    oneWords.Say(came, tall ? 24 : 30, Bright, new Vector2(middle + 10, y - 24), new Vector2(0, 0.5f)).From = begins + spread + drop * 0.7f;
                    first.From = 0.6f;
                    oneWords.Say("counted from " + group.n.ToString("N0", plain), tall ? 14 : 15, Quietly, new Vector2(middle, y + block + (tall ? 8 : 38 + step * 10)), new Vector2(0.5f, 1));
                }
                else
                {
                    float column = x + block + 110, close = Mathf.Min(1, (each - 8) / 128);
                    oneWords.Say(group.name, 15 * close, Bright, new Vector2(column, y + 2), new Vector2(0, 1), size.x - column - 8);
                    oneWords.Say(one.counted, 13 * close, Quietly, new Vector2(column, y + 48 * close), new Vector2(0, 0.5f)).From = 0.6f;
                    oneWords.Say(said, 20 * close, TierInk[tier], new Vector2(column, y + 72 * close), new Vector2(0, 0.5f)).From = 0.6f;
                    oneWords.Say(came, 20 * close, Bright, new Vector2(column, y + 97 * close), new Vector2(0, 0.5f)).From = begins + spread + drop * 0.7f;
                    oneWords.Say("counted from " + group.n.ToString("N0", plain), 13 * close, Quietly, new Vector2(column, y + 121 * close), new Vector2(0, 0.5f));
                }
            }

            // what the plates are
            // the law says how many of them, never which one
            string key = losing ? "Of each hundred. Loose: said to lose. Fallen: did lose. How many, not which."
                : "Of each hundred. Loose: said to go. Fallen: gone. How many, not which.";
            string when = string.IsNullOrEmpty(one.after) ? "" : Capital(one.after) + ". ";
            oneWords.Say(when + key, tall ? 13 : 17, Plainly, new Vector2(0.5f * size.x, head - (tall ? 24 : 18)), new Vector2(0.5f, 0.5f), tall ? size.x - 20 : 0,
                TextAlignmentOptions.Center);
            if (one.points != null)
                oneWords.Say(Capital("said " + one.points.said + ", came " + one.points.came), tall ? 13 : 17, Quietly,
                    new Vector2(0.5f * size.x, head + (tall ? 96 + 39 : 112 + 70 + step * 10) + block), new Vector2(0.5f, 0.5f)).From = begins + spread + drop;
        }
    }
}
