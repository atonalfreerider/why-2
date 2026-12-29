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

        static int Most => ScreenLayout.IsPortrait ? LanesUpright : LanesWide;

        void Lanes(Vector2 canvas, bool tall, float top, float foot)
        {
            string group = Groups[Chosen];
            List<Road> all = new List<Road>();
            foreach (Road r in roads)
            {
                if (r.Data.group == group) all.Add(r);
            }

            // one or two more than a sheet holds do not get a sheet of their own
            int most = all.Count <= Most + 1 ? Most + 1 : Most, sheets = Mathf.Max(1, (all.Count + most - 1) / most);
            sheet = shownSheet = Mathf.Clamp(sheet, 0, sheets - 1);
            int from = sheet * most, many = Mathf.Min(most, all.Count - from);
            if (many <= 0) return;
            // the two grey lines of a page's answer may reach down to where the columns are named
            if (!tall) top += 40;

            float ground = foot - (tall ? 20 : 26), lane = Mathf.Min((ground - 6 - top) / many, tall ? 92 : 100);
            // a page of what is only counted stands on one long axis, and right of today is no room for what may come: only how much it grew
            bool long_ = all.TrueForAll(r => r.Data.counted);
            ground = Mathf.Min(ground, top + many * lane + 6);
            // upright the roads end where the longest range of the sheet needs the room
            int longest = 0;
            for (int i = 0; tall && i < many; i++) longest = Mathf.Max(longest, MonthsNumbers.Letters(all[from + i].Data.counted ? "nothing foretold" : Reach(all[from + i].Data)));
            float left = tall ? 14 : 24 + Mathf.Clamp(0.172f * canvas.x, 300, 380), words = canvas.x - (tall ? Mathf.Clamp(6.7f * longest + 12, 112, 168) : Mathf.Clamp(0.19f * canvas.x, 330, 390));
            float right = words - (tall ? 10 : 34), now = long_ ? right : Mathf.Lerp(left, right, tall ? 0.70f : 0.72f), start = Book.today - 2, thick = tall ? 3.2f : 6.6f;
            if (long_)
            {
                float first = Book.today;
                foreach (Road r in all) first = Mathf.Min(first, r.Data.points[0][0]);
                // the count at the end of 2014 stands where 2015 begins
                start = Mathf.Floor(first + 0.01f) - 0.02f;
            }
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
                    // the name over the road, and behind it what is counted; under it where the unit is too long for one line
                    bool two = l.name.Length + MonthsNumbers.Letters(counts) > 71;
                    Word(l.name + (two ? "\n" : "  ") + "<color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + counts + "</color>", letters, FrontierUi.Bright, new Vector2(left, high), Hanging, r.Index, 0, open);
                    begin = high + (two ? 37 : 21);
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
                if (!l.counted) values.Add(l.middle);
                values.AddRange(l.eighty);
                Scale y = Scale.Fill(l.Tens, values, begin + 0.6f * thick, end - 0.6f * thick);
                r.Stands = true;
                Counted(r, y, start, left, now, thick, 0, null, null, l.record);
                if (l.counted)
                {
                    float stands = tall ? high + 0.5f * (lane + 17) : middle;
                    string yearly = MonthsNumbers.Yearly(l);
                    if (yearly != null) Word(yearly, letters, FrontierUi.Bright, new Vector2(words, stands - (tall ? 8 : 10)), FromLeft, r.Index);
                    Word("nothing foretold", small, FrontierUi.Quiet, new Vector2(words, stands + (yearly == null ? 0 : tall ? 9 : 11)), FromLeft, r.Index);
                    Blade(now, begin, end, tall ? 1.6f : 2.6f);
                    continue;
                }

                Ahead(r, y, now + (tall ? 4 : 8), right, grain, 0, 4);

                float at = tall ? high + 0.5f * (lane + 17) : middle;
                Word(tall ? MonthsNumbers.Middle(l, false) : MonthsNumbers.Middle(l, Mathf.FloorToInt((canvas.x - HudKit.Margin - words) / 8)), letters, FrontierUi.Bright, new Vector2(words, at - (tall ? 8 : 10)), FromLeft, r.Index);
                Word(Reach(l), small, FrontierUi.Quiet, new Vector2(words, at + (tall ? 9 : 11)), FromLeft, r.Index);
                Blade(now, begin, end, tall ? 2.6f : 5);
            }

            // what the two columns of numbers are; upright the years under the roads must do
            if (!tall && !long_)
            {
                Word("today", small, FrontierUi.Quiet, new Vector2(HudKit.Margin, top - 12), FromLeft);
                Word("by " + MonthsNumbers.Day(Book.until), small, FrontierUi.Quiet, new Vector2(words, top - 12), FromLeft);
            }

            if (long_) Years(start, left, now, ground, tall);
            else Ground(left, now, now, right, ground, foot, tall, now);
            // what the thin lines and the loose pieces are, for who comes straight here
            Word(long_ ? "Thin: not counted." : "Thin: not counted. Loose: what may come.", 14, FrontierUi.Quiet,
                tall ? new Vector2(14, ground + 31) : new Vector2(HudKit.Margin, ground + (sheets < 2 ? 21 : 43)), FromLeft);
            if (sheets < 2) return;
            bool last = sheet == sheets - 1;
            string turns = (from + many) + " of " + all.Count + " \u00B7 " + (last ? "from the first \u203A" : "more \u203A");
            Word(turns, tall ? 14 : 16, FrontierUi.Plain, tall ? new Vector2(canvas.x - 14, ground + 31) : new Vector2(HudKit.Margin, ground + 21), tall ? FromRight : FromLeft, -1, 0, () => sheet = last ? 0 : sheet + 1);
        }

        /// <summary>The ground of a long axis and under it its years, every second one, and today.</summary>
        void Years(float start, float left, float now, float ground, bool tall)
        {
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            float today = Book.today, size = tall ? 14 : 15, under = ground + (tall ? 13 : 21), from = left;
            for (int year = Mathf.CeilToInt(start); year <= today; year++)
            {
                float x = Mathf.Lerp(left, now, (year - start) / (today - start));
                if (x > from + 3) mesh.Plank(new Vector2(from + 1.5f, ground), new Vector2(x - 1.5f, ground), tall ? 2.4f : 5, line);
                from = x;
                // the first may stand so near the edge that its middle cannot lie on its tick
                bool edge = x - left < 22;
                if (year % 2 == 1 && now - x > (tall ? 42 : 66)) Word(year.ToString(System.Globalization.CultureInfo.InvariantCulture), size, FrontierUi.Quiet, new Vector2(edge ? left : x, under), edge ? FromLeft : Centred);
            }

            mesh.Plank(new Vector2(from + 1.5f, ground), new Vector2(now - 1.5f, ground), tall ? 2.4f : 5, line);
            Word("today", size, FrontierUi.Bright, new Vector2(now, under), Centred);
        }

        /// <summary>Between what it lies eight times of ten: "76 to 180".</summary>
        static string Reach(MonthsBook.Line l)
        {
            (string low, string high) = MonthsNumbers.Range(l);
            return low + " to " + high;
        }
    }
}
