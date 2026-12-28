using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// A group of "Six months": its lines in lanes, one under the other, each on a scale of its own that its road and its range fill. At the
    /// left the name and what it counts today, at the right the middle and the range; the thin blade of today runs through all of them.
    /// </summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>So many lanes stand on one sheet.</summary>
        const int LanesWide = 12, LanesUpright = 7;

        void Lanes(Vector2 canvas, bool tall, float top, float foot)
        {
            string group = Groups[Chosen];
            List<Road> all = new List<Road>();
            foreach (Road r in roads)
            {
                if (r.Data.group == group) all.Add(r);
            }

            int most = tall ? LanesUpright : LanesWide, sheets = Mathf.Max(1, (all.Count + most - 1) / most);
            sheet = shownSheet = Mathf.Clamp(sheet, 0, sheets - 1);
            int from = sheet * most, many = Mathf.Min(most, all.Count - from);
            if (many <= 0) return;

            float ground = foot - (tall ? 20 : 26), lane = Mathf.Min((ground - 6 - top) / many, tall ? 92 : 100);
            ground = Mathf.Min(ground, top + many * lane + 6);
            float left = tall ? 14 : 24 + Mathf.Clamp(0.172f * canvas.x, 300, 380), words = tall ? canvas.x - 112 : canvas.x - Mathf.Clamp(0.19f * canvas.x, 330, 390);
            float right = words - (tall ? 10 : 34), now = Mathf.Lerp(left, right, tall ? 0.70f : 0.72f), start = Book.today - 2, thick = tall ? 3.2f : 6.6f;
            Grain grain = tall ? new Grain { Along = 7, Inner = 14, Outer = 16, Long = 7.5f, Thick = 2.3f } : new Grain { Along = 11, Inner = 24, Outer = 26, Long = 15, Thick = 4.6f };
            float letters = tall ? 14 : 16.5f, small = tall ? 14 : 15;
            List<float> values = new List<float>();
            for (int i = 0; i < many; i++)
            {
                Road r = all[from + i];
                MonthsBook.Line l = r.Data;
                float high = top + i * lane, middle = high + 0.5f * lane, begin = high + 0.03f * lane, end = high + 0.97f * lane;
                Action open = () => FrontierState.Picked = r.Pick;
                string counts = MonthsNumbers.Now(l);
                if (tall)
                {
                    // the name over the road, with as much of the unit as goes on one line
                    counts = MonthsNumbers.Now(l, 73 - l.name.Length);
                    Word(l.name + "  <color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + counts + "</color>", letters, FrontierUi.Bright, new Vector2(left, high), Hanging, r.Index, 0, open);
                    begin = high + 21;
                    end = high + lane - 4;
                }
                else
                {
                    Word(l.name, letters, FrontierUi.Bright, new Vector2(HudKit.Margin, middle - 10), FromLeft, r.Index, 0, open);
                    Word(counts, small, FrontierUi.Quiet, new Vector2(HudKit.Margin, middle + 11), FromLeft, r.Index);
                }

                values.Clear();
                float early = MonthsBook.At(l, start);
                if (!float.IsNaN(early)) values.Add(early);
                foreach (float[] p in l.points)
                {
                    if (p[0] >= start) values.Add(p[1]);
                }

                values.Add(l.now);
                values.Add(l.middle);
                values.AddRange(l.eighty);
                Scale y = Scale.Fill(l.Tens, values, begin + 0.6f * thick, end - 0.6f * thick);
                r.Stands = true;
                Counted(r, y, start, left, now, thick, 0);
                Ahead(r, y, now + (tall ? 4 : 8), right, grain, 0, 4);

                (string low, string far) = MonthsNumbers.Range(l);
                string range = low + " to " + far;
                float at = tall ? 0.5f * (begin + end) : middle;
                Word(tall ? MonthsNumbers.Middle(l, false) : MonthsNumbers.Middle(l, Mathf.FloorToInt((canvas.x - HudKit.Margin - words) / 8)), letters, FrontierUi.Bright, new Vector2(words, at - (tall ? 8 : 10)), FromLeft, r.Index);
                Word(range, small, FrontierUi.Quiet, new Vector2(words, at + (tall ? 9 : 11)), FromLeft, r.Index);
                Blade(now, begin, end, tall ? 2.6f : 5);
            }

            Ground(left, now, now, right, ground, foot, tall, now);
            if (sheets < 2) return;
            bool last = sheet == sheets - 1;
            string turns = (from + many) + " of " + all.Count + " \u00B7 " + (last ? "from the first \u203A" : "more \u203A");
            Word(turns, tall ? 14 : 16, FrontierUi.Plain, tall ? new Vector2(canvas.x - 14, ground + 31) : new Vector2(HudKit.Margin, ground + 21), tall ? FromRight : FromLeft, -1, 0, () => sheet = last ? 0 : sheet + 1);
        }
    }
}
