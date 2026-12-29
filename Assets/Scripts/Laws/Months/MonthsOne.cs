using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// One line of "Six months" alone, large: its road with every count, today, what may come, and a frame at the last day round the half in
    /// which it is most likely to lie. Hollow marks stand where the same law would have pointed at the clocks before; a hairline joins each to
    /// what came, so that one sees how good it has been.
    /// </summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>What answers to the pointer on the road: where it stands and what is said of it.</summary>
        readonly List<(Vector2 at, string says)> marks = new List<(Vector2, string)>();

        int marked = -1;

        /// <summary>The room for what is said at a mark: from the scale to the blade of today, from the upper edge to the ground, and past the end of the unit that stands over the scale.</summary>
        float begins, blade, roof, floor, clear;

        void One(Vector2 canvas, bool tall, float top, float foot)
        {
            Road r = one;
            MonthsBook.Line l = r.Data;
            marks.Clear();
            marked = -1;
            float ground = foot - (tall ? 38 : 26), right = tall ? canvas.x - 24 : canvas.x - 24 - card.Wide - 62;
            bool only = l.counted;
            float start = l.points[0][0];
            foreach (float[] p in l.past) start = Mathf.Min(start, p[1] - 0.05f);
            start = Mathf.Min(start, Book.today - 0.75f);
            List<float> values = new List<float> { l.now };
            if (!only) values.Add(l.middle);
            values.AddRange(l.eighty);
            foreach (float[] p in l.points) values.Add(p[1]);
            foreach (float[] p in l.past)
            {
                values.Add(p[2]);
                values.Add(p[3]);
            }

            Scale y = Scale.Fill(l.Tens, values, top + (tall ? 14 : 16), ground - (tall ? 14 : 30));
            r.Stands = true;

            // the scale: a few round numbers, their unit once over them; the picture begins where the longest of them ends
            float word = tall ? 14 : 15, before = float.PositiveInfinity, by = MonthsNumbers.Unit(l).by;
            string unit = MonthsNumbers.Over(l);
            List<(float at, string says)> rungs = new List<(float, string)>();
            int letters = 0;
            foreach (float v in Rounds(l, y))
            {
                float at = y.Y(v * by);
                if (before - at < 1.5f * word) continue;
                before = at;
                string says = unit == MonthsNumbers.Unit(l).word.TrimStart(',', ' ') ? MonthsNumbers.Digits(v, 4) : MonthsNumbers.Told(l, v * by);
                letters = Mathf.Max(letters, MonthsNumbers.Letters(says));
                rungs.Add((at, says));
            }

            // nothing of what may come: today stands at the right edge
            float left = tall ? Mathf.Max(66, 24 + 7.2f * letters) : 132, now = only ? right - (tall ? 12 : 30) : Mathf.Lerp(left, right, 0.70f), thick = tall ? 4.4f : 11, today = Book.today;
            float X(float t) => t <= today ? Mathf.Lerp(left, now, (t - start) / (today - start)) : Mathf.Lerp(now, right, (t - today) / (Book.end - today));
            foreach ((float at, string says) in rungs)
            {
                Hair(new Vector2(left, at), new Vector2(right, at), 0.16f, -1, 0, -6);
                Word(says, word, FrontierUi.Quiet, new Vector2(left - (tall ? 6 : 14), at), FromRight);
            }

            if (unit.Length > 0) Word(unit, word, FrontierUi.Quiet, new Vector2(tall ? 14 : HudKit.Margin, top - (tall ? 1 : 5)), FromLeft);

            Counted(r, y, start, left, now, thick, 0, null, null, l.record);
            if (!only) Ahead(r, y, now + (tall ? 6 : 14), right, tall ? new Grain { Along = 12, Inner = 46, Outer = 44, Long = 11, Thick = 3.4f } : new Grain { Along = 17, Inner = 84, Outer = 84, Long = 26, Thick = 8 }, 0, 4);
            (begins, blade, roof, floor, clear) = (left, now, top, ground, unit.Length > 0 ? (tall ? 14 : HudKit.Margin) + 0.43f * word * MonthsNumbers.Letters(unit) + 8 : 0);
            Blade(now, top + (tall ? 0 : 4), ground, tall ? 3 : 6);
            foreach (float[] p in l.points)
            {
                if (p[0] >= start) marks.Add((new Vector2(X(p[0]), y.Y(p[1])), MonthsNumbers.Day(p[0]) + "\n<b>" + MonthsNumbers.Told(l, p[1]) + "</b>"));
            }

            // the frame round the inner half on the last day
            if (l.half.Length > 1)
            {
                float a = y.Y(l.half[1]), b = y.Y(l.half[0]), least = tall ? 14 : 30;
                if (b - a < least) (a, b) = (0.5f * (a + b - least), 0.5f * (a + b + least));
                Frame(r, right - (tall ? 24 : 58), right + (tall ? 5 : 10), a - (tall ? 3 : 7), b + (tall ? 3 : 7), tall ? 2.6f : 6);
            }

            // where the same law pointed before
            float size = tall ? 3.6f : 7;
            foreach (float[] p in l.past)
            {
                // one that spoke of these days stands beside the blade of today, not in it
                Vector2 said = new Vector2(Mathf.Min(X(p[1]), now - size - (tall ? 3 : 7)), y.Y(p[2])), came = new Vector2(said.x, y.Y(p[3]));
                Hair(said, came, 0.5f, -1, 0.8f, 5);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 u = Corner(i), v = Corner(i + 1);
                    Hair(said + size * u, said + size * v, 1.35f, -1, 0.8f, 6, ClockMesh.White, tall ? 2.4f : 2.2f);
                }

                marks.Add((said, "On " + MonthsNumbers.Day(p[0]) + "\nit would have pointed at <b>" + MonthsNumbers.Told(l, p[2]) + "</b>\nWhat came: <b>" + MonthsNumbers.Told(l, p[3]) + "</b>"));
            }

            // the ground, each new year, today and the last day
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            float under = ground + (tall ? 13 : 21), from = left;
            // a road of less than two years has its months below it, else one could not tell over what time it ran
            bool months = today - start < 2;
            if (months) from = Months(start, today, X, left, now, ground, under, word, tall);
            for (int year = Mathf.CeilToInt(start + 0.02f); !months && year < today - 0.2f; year++)
            {
                mesh.Plank(new Vector2(from + 1.5f, ground), new Vector2(X(year) - 1.5f, ground), tall ? 2.4f : 5, line);
                // of a long axis every second year is named, and none beside "today"
                if ((today - start < 6 || year % 2 == 1) && now - X(year) > (tall ? 42 : 66))
                    Word(year.ToString(System.Globalization.CultureInfo.InvariantCulture), word, FrontierUi.Quiet, new Vector2(X(year), under), Centred);
                from = X(year);
            }

            mesh.Plank(new Vector2(from + 1.5f, ground), new Vector2(now - 1.5f, ground), tall ? 2.4f : 5, line);
            if (!only) mesh.Plank(new Vector2(now + 1.5f, ground), new Vector2(right, ground), tall ? 2.4f : 5, line);
            Word("today", word, FrontierUi.Bright, new Vector2(now, under), Centred);
            if (!only) Word(MonthsNumbers.Day(Book.until), word, FrontierUi.Quiet, new Vector2(tall ? canvas.x - 14 : right, under), tall ? FromRight : Centred);
            // what the thin plates and the hollow marks are; upright in the shortest words
            string key = l.past.Length == 0 || only ? "" : tall && thins ? "Hollow: where our rule pointed before." : "Hollow: where our rule would have pointed, three to six months before.";
            if (thins) key = "Thin: not counted. " + key;
            if (key.Length > 0) Word(key, word, FrontierUi.Quiet, new Vector2(tall ? 14 : left, under + (tall ? 18 : 25)), FromLeft);
        }

        /// <summary>The ground of a short road, a plank for each month, and under it their names, the year at each January and at the first that is named.</summary>
        float Months(float start, float today, Func<float, float> x, float left, float now, float ground, float under, float word, bool tall)
        {
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            DateTime m = MonthsNumbers.Date(start);
            m = new DateTime(m.Year, m.Month, 1).AddMonths(1);
            float from = left, free = left - 1;
            bool first = true;
            for (; (m.Year + (m.Month - 1) / 12f) < today - 0.02f; m = m.AddMonths(1))
            {
                float at = x(m.Year + (m.Month - 1) / 12f);
                if (at <= from + 3) continue;
                mesh.Plank(new Vector2(from + 1.5f, ground), new Vector2(at - 1.5f, ground), tall ? 2.4f : 5, line);
                from = at;
                string says = m.ToString(first || m.Month == 1 ? "MMM yyyy" : "MMM", CultureInfo.InvariantCulture);
                float half = 0.3f * word * says.Length;
                // none on another, and none beside "today"
                float end = now - (tall ? 24 : 30);
                if (at - half < free || at + half > end) continue;
                // nor one so near before a January that the year would find no room
                float year = x(m.Year + 1), wide = 0.3f * word * 8;
                if (m.Month > 1 && m.Year + 1 < today - 0.02f && year + wide <= end && at + half + 8 > year - wide) continue;
                free = at + half + 8;
                first = false;
                Word(says, word, FrontierUi.Quiet, new Vector2(at, under), Centred);
            }

            return from;
        }

        static Vector2 Corner(int i) => (i & 3) == 0 ? new Vector2(0, -1) : (i & 3) == 1 ? new Vector2(1, 0) : (i & 3) == 2 ? new Vector2(0, 1) : new Vector2(-1, 0);

        /// <summary>A frame of cut planks, open to the shards that lie in it.</summary>
        void Frame(Road r, float left, float right, float top, float foot, float thick)
        {
            ClockMesh.Style s = Solid(r, 0.95f);
            s.Move = ClockMesh.Move.Appear;
            s.At = 0.05f + RoadComes + 0.8f * AheadComes;
            s.Near = 12;
            mesh.Plank(new Vector2(left - 0.5f * thick, top), new Vector2(right + 0.5f * thick, top), thick, s);
            mesh.Plank(new Vector2(left - 0.5f * thick, foot), new Vector2(right + 0.5f * thick, foot), thick, s);
            float high = Mathf.Min(0.5f * (foot - top) - thick, 3.2f * thick);
            foreach (float x in new[] { left, right })
            {
                mesh.Plank(new Vector2(x, top + thick), new Vector2(x, top + thick + high), thick, s);
                mesh.Plank(new Vector2(x, foot - thick - high), new Vector2(x, foot - thick), thick, s);
            }
        }

        /// <summary>Three round numbers or more on a scale, in the unit the line is written in.</summary>
        static List<float> Rounds(MonthsBook.Line l, Scale y)
        {
            float by = MonthsNumbers.Unit(l).by;
            List<float> found = new List<float>();
            if (l.Tens)
            {
                float low = y.Low - Mathf.Log10(by), high = y.High - Mathf.Log10(by);
                // tens where there are enough of them, else ones, twos and fives, else as on a plain scale
                foreach (float[] steps in new[] { new[] { 1f }, new[] { 1f, 3f }, new[] { 1f, 2f, 5f } })
                {
                    found.Clear();
                    for (int e = Mathf.FloorToInt(low); e <= Mathf.CeilToInt(high); e++)
                    {
                        foreach (float s in steps)
                        {
                            float at = e + Mathf.Log10(s);
                            if (at >= low && at <= high) found.Add(s * Mathf.Pow(10, e));
                        }
                    }

                    if (found.Count >= 3) return found;
                }

                return Even(Mathf.Pow(10, low), Mathf.Pow(10, high));
            }

            return Even(y.Low / by, y.High / by);
        }

        static List<float> Even(float low, float high)
        {
            // the widest step that still gives three
            double ten = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(high - low, 1e-9)))), step = ten;
            foreach (double s in new[] { 5.0, 2.0, 1.0, 0.5, 0.2, 0.1 })
            {
                step = s * ten;
                if (Math.Floor(high / step) - Math.Ceiling(low / step) >= 2) break;
            }

            List<float> found = new List<float>();
            for (double v = Math.Ceiling(low / step) * step; v <= high + 1e-6 * step; v += step) found.Add((float)v);
            return found;
        }

        /// <summary>Each count of the road and each hollow mark answers to the pointer.</summary>
        void PointOf()
        {
            Vector2 p = Pointer();
            int best = -1;
            float reach = ScreenLayout.IsPortrait ? 12 : 22, least = reach * reach;
            if (UnityEngine.InputSystem.Pointer.current != null && !HudKit.PointerOverUi())
            {
                // the last that is as near: the hollow marks come after the counts
                for (int i = 0; i < marks.Count; i++)
                {
                    float d = (marks[i].at - p).sqrMagnitude;
                    if (d <= least) (least, best) = (d, i);
                }
            }

            if (best == marked) return;
            marked = best;
            if (best < 0)
            {
                Tell(default);
                return;
            }

            // over the place, at the side to which the road falls away from it
            bool tall = ScreenLayout.IsPortrait;
            Vector2 at = marks[best].at;
            float aside = tall ? 40 : 80, before = Height(at.x - aside), after = Height(at.x + aside), steep = tall ? 8 : 16;
            float side = after < at.y - steep && before > after ? 1 : before < at.y - steep ? 0 : 0.5f;
            string[] rows = marks[best].says.Split('\n');
            float size = tall ? 14 : 16, wide = 0;
            foreach (string row in rows) wide = Mathf.Max(wide, size * Ems(row));
            (at, side) = Place(at, side, wide, 1.12f * size * rows.Length, tall);
            Tell(new Say
            {
                Text = marks[best].says, Size = size, Tone = FrontierUi.Bright, Id = -1, At = at, Pivot = new Vector2(side, 0),
                Align = side > 0.9f ? TMPro.TextAlignmentOptions.TopRight : side < 0.1f ? TMPro.TextAlignmentOptions.TopLeft : TMPro.TextAlignmentOptions.Top
            });
        }

        /// <summary>How high the road of the line that stands alone lies at a place of the picture, from the top.</summary>
        float Height(float x)
        {
            List<Vector2> way = one.Way;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                if (x <= way[i + 1].x) return Mathf.Lerp(way[i].y, way[i + 1].y, Mathf.InverseLerp(way[i].x, way[i + 1].x, x));
            }

            return way.Count > 0 ? way[way.Count - 1].y : 0;
        }

        /// <summary>The place nearest to a mark where what is said of it lies free: its foot, and the side at which it is held.</summary>
        (Vector2 at, float side) Place(Vector2 mark, float side, float wide, float high, bool tall)
        {
            float aside = tall ? 6 : 12, step = tall ? 5 : 9, gap = tall ? 5 : 10;
            float first = mark.y - (tall ? 11 : 18);
            // over the mark, else a little higher, a little lower, and so on, as long as one sees what it belongs to
            for (int k = 0; k < 23; k++)
            {
                float y = first + ((k & 1) == 1 ? -step : step) * ((k + 1) / 2);
                if (y - high < roof - (tall ? 10 : 58) || y > floor - gap) continue;
                foreach (float s in new[] { side, 0, 1, 0.5f })
                {
                    float x = mark.x + (2 * s - 1) * aside;
                    if (s == 0) x = Mathf.Max(x, y - high < roof + 9 ? clear : begins);
                    if (s == 1) x = Mathf.Min(x, blade - gap);
                    if (Free(new Rect(x - s * wide, y - high, wide, high), mark, gap)) return (new Vector2(x, y), s);
                }
            }

            // nowhere: over the mark all the same, only not beyond the blade
            if (mark.x + (1 - side) * wide > blade) side = 1;
            return (new Vector2(mark.x + (2 * side - 1) * aside, first), side);
        }

        /// <summary>How wide a row of a tip is, about, in the size of its letters; what stands in angle brackets is not seen.</summary>
        static float Ems(string row)
        {
            float wide = 0;
            bool seen = true;
            foreach (char c in row)
            {
                if (c == '<') seen = false;
                else if (c == '>') seen = true;
                else if (seen) wide += char.IsDigit(c) || char.IsUpper(c) ? 0.62f : 0.45f;
            }

            return wide;
        }

        /// <summary>Whether a piece of the picture holds neither the road nor the mark itself, neither the scale and its unit nor the blade of today.</summary>
        bool Free(Rect r, Vector2 mark, float gap)
        {
            if (r.xMin < begins || r.xMax > blade - gap || r.yMin < roof + 9 && r.xMin < clear) return false;
            Rect wider = new Rect(r.x - gap, r.y - gap, r.width + 2 * gap, r.height + 2 * gap);
            if (wider.Contains(mark)) return false;
            List<Vector2> way = one.Way;
            for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector2 a = way[i], b = way[i + 1];
                if (b.x < r.xMin || a.x > r.xMax) continue;
                // the part of the road that lies over or under the piece; an upright step wholly
                bool upright = b.x - a.x < 0.01f;
                float from = upright ? a.y : Mathf.Lerp(a.y, b.y, (r.xMin - a.x) / (b.x - a.x)), to = upright ? b.y : Mathf.Lerp(a.y, b.y, (r.xMax - a.x) / (b.x - a.x));
                if (Mathf.Min(from, to) < wider.yMax && Mathf.Max(from, to) > wider.yMin) return false;
            }

            return true;
        }
    }
}
