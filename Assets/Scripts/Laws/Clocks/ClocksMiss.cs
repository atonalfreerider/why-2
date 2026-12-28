using System;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // Misses only, where the numbers themselves may not be passed on: one row for each law, and for each distance a plank as high as its
        // miss. They climb with the distance; the lowest at each distance is lit.

        void Miss(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            int tier = one.Tier, rows = one.rows.Length, steps = 0;
            foreach (ClockRow r in one.rows) steps = Mathf.Max(steps, r.at?.Length ?? 0);
            if (steps == 0) return;
            const float begins = 1.0f, each = 0.55f, rise = 0.5f;
            Timing(begins, each * steps, begins + each * steps + 0.4f, begins - 0.3f);

            float head = tall ? 310 : 210, foot = tall ? size.y - 250 : size.y - 290;
            float names = tall ? 0 : 420, row = (foot - head) / rows;
            float a = tall ? 14 : names + 40, b = tall ? size.x - 14 : size.x - 220, column = (b - a) / steps;
            float high = row - (tall ? 40 : 34);

            for (int k = 0; k < steps; k++)
            {
                object[] cell = one.rows[0].at.Length > k ? one.rows[0].at[k] : null;
                if (cell != null)
                    oneWords.Say((k == 0 && !tall ? "after " : "") + (string)cell[0], tall ? 14 : 19, Bright, new Vector2(a + (k + 0.5f) * column, head - (tall ? 4 : 10)), new Vector2(0.5f, 0));
            }

            for (int i = 0; i < rows; i++)
            {
                ClockRow r = one.rows[i];
                bool won = one.won != null && r.law == one.won.id;
                float ground = head + (i + 1) * row - (tall ? 18 : 24);
                ClockMesh.Style rail = ClockMesh.Style.Of(ClockMesh.Steel, 0.6f);
                rail.Near = -8;
                for (int k = 0; k < steps; k++) oneMesh.Plank(new Vector2(a + k * column + 6, ground + 3), new Vector2(a + (k + 1) * column - 6, ground + 3), 5, rail);

                if (!tall)
                {
                    oneWords.Say(r.name, won ? 22 : 20, won ? Bright : Plainly, new Vector2(a - 34, ground - 6), new Vector2(1, 0), 360,
                        TextAlignmentOptions.BottomRight, won);
                }
                else
                {
                    oneWords.Say(r.name, 15, won ? Bright : Plainly, new Vector2(14, head + i * row + 4), new Vector2(0, 1), 0, TextAlignmentOptions.TopLeft, won);
                }

                for (int k = 0; k < steps && r.at != null && k < r.at.Length; k++)
                {
                    float miss = Convert.ToSingle(r.at[k][2], plain), least = 2;
                    foreach (ClockRow other in one.rows)
                    {
                        if (other.at != null && k < other.at.Length) least = Mathf.Min(least, Convert.ToSingle(other.at[k][2], plain));
                    }

                    bool best = miss <= least + 1e-5f;
                    float x = a + (k + 0.5f) * column, up = Mathf.Max(5, miss * (high - 20)), wide = Mathf.Min(tall ? 30 : 64, column * 0.42f);
                    ClockMesh.Style plank = ClockMesh.Style.Of(tier, best ? 1.25f : 0.6f);
                    plank.Move = ClockMesh.Move.Grow;
                    plank.At = begins + each * k + 0.05f * i;
                    plank.Lasts = rise;
                    // it rises out of its rail
                    plank.From = new Vector2(0, up - 1);
                    plank.Foot = ground;
                    plank.Hidden = true;
                    // flat to the eye, or the rows above and below the middle would seem to stand off their rails
                    // its foot lies in the rail, so that no gap is seen under its cut corners
                    oneMesh.Slab(new Vector2(x, ground - up), new Vector2(x, ground + 2), wide, plank, 4, 7);
                    ClockWords.Word said = oneWords.Say((string)r.at[k][1], tall ? 13 : 16, best ? Bright : Quietly, new Vector2(x, ground - up - 4), new Vector2(0.5f, 0),
                        tall ? column : 0, TextAlignmentOptions.Bottom);
                    said.From = plank.At + rise * 0.6f;
                }
            }

            oneWords.Say("The shorter the plank, the nearer the law came." + (string.IsNullOrEmpty(one.unit) ? "" : " " + Capital(one.unit) + "."), tall ? 13 : 16, Quietly,
                new Vector2(0.5f * size.x, head - (tall ? 40 : 56)), new Vector2(0.5f, 0.5f), tall ? size.x - 20 : 0, TextAlignmentOptions.Center);
        }
    }
}
