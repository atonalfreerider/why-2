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

        void Share(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            int tier = one.Tier, groups = one.groups.Length;
            // at elections the number said is how many would lose, not how many would stay
            bool losing = one.points != null;
            const float begins = 2.2f, spread = 1.4f, drop = 0.9f;
            Timing(begins, spread + drop, begins + spread + drop + 0.5f, begins - 0.3f);

            float cell = tall ? 14 : 30, plate = tall ? 11 : 24, block = 10 * cell;
            float head = tall ? 290 : 188;
            for (int g = 0; g < groups; g++)
            {
                ClockGroup group = one.groups[g];
                float x, y;
                if (!tall)
                {
                    float each = Mathf.Min(520, (size.x - 160) / groups);
                    x = 0.5f * size.x + (g - 0.5f * (groups - 1)) * each - 0.5f * block;
                    y = head + 72;
                }
                else
                {
                    float each = Mathf.Min(208, (size.y - 510) / groups);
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
                        float hx = x + (k % 10 + 0.5f) * cell, hy = y + block + 216 - 15f * (k / 10);
                        if (tall) (hx, hy) = (x + block + 12 + (k % 10 + 0.5f) * 8f, y + block - 6 - 7f * (k / 10));
                        s.Move = ClockMesh.Move.Drop;
                        s.At = begins + spread * (float)dice.NextDouble();
                        s.Lasts = drop;
                        s.From = new Vector2(hx, hy) - at;
                        s.Near = 2 + 0.05f * k;
                    }

                    oneMesh.Plate(at, w, h, s);
                }

                string said = "said " + group.said.ToString(plain), came = "came " + group.came.ToString(plain);
                if (!tall)
                {
                    float middle = x + 0.5f * block;
                    oneWords.Say(group.name, 20, Bright, new Vector2(middle, y - 14), new Vector2(0.5f, 0), 420, TextAlignmentOptions.Bottom);
                    ClockWords.Word first = oneWords.Say(said, 30, TierInk[tier], new Vector2(middle - 10, y + block + 30), new Vector2(1, 0.5f));
                    oneWords.Say(came, 30, Bright, new Vector2(middle + 10, y + block + 30), new Vector2(0, 0.5f)).From = begins + spread + drop * 0.7f;
                    first.From = 0.6f;
                    oneWords.Say("counted from " + group.n.ToString("N0", plain), 15, Quietly, new Vector2(middle, y + block + 232), new Vector2(0.5f, 1));
                }
                else
                {
                    float column = x + block + 110;
                    oneWords.Say(group.name, 15, Bright, new Vector2(column, y + 2), new Vector2(0, 1), size.x - column - 8);
                    oneWords.Say(said, 20, TierInk[tier], new Vector2(column, y + 54), new Vector2(0, 0.5f)).From = 0.6f;
                    oneWords.Say(came, 20, Bright, new Vector2(column, y + 80), new Vector2(0, 0.5f)).From = begins + spread + drop * 0.7f;
                    oneWords.Say("counted from " + group.n.ToString("N0", plain), 13, Quietly, new Vector2(column, y + 104), new Vector2(0, 0.5f));
                }
            }

            // what the plates are
            string key = losing ? "Of each hundred. Loose: said to lose. Fallen: did lose." : "Of each hundred. Loose: said to go. Fallen: gone.";
            string when = string.IsNullOrEmpty(one.after) ? "" : Capital(one.after) + ". ";
            oneWords.Say(when + key, tall ? 13 : 17, Plainly, new Vector2(0.5f * size.x, head - (tall ? 24 : 18)), new Vector2(0.5f, 0.5f), tall ? size.x - 20 : 0,
                TextAlignmentOptions.Center);
            if (one.points != null)
                oneWords.Say(Capital("said " + one.points.said + ", came " + one.points.came), tall ? 13 : 17, Quietly,
                    new Vector2(0.5f * size.x, tall ? size.y - 232 : head + 72 + block + 268), new Vector2(0.5f, 0.5f)).From = begins + spread + drop;
        }
    }
}
