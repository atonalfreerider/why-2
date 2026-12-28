using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The first glance: fourteen lines, each measured by where it stands today, on one scale of tens. The roads of what was counted run
    /// into the back of a head, side by side where they would lie on one another; out of its forehead come the futures, loose, and at the
    /// right stand their names from the highest to the lowest.
    /// </summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>The place of the head in its own metres that stands at the height of today; and how it is turned to the viewer, degrees.</summary>
        static readonly Vector3 HeadAt = new Vector3(0, 0.163f, 0.007f);

        const float HeadTurn = 22;

        Head head;

        void MakeHead() => head = new Head(picture, "sapiens", PeoplesData.Blue, 3100, "Six months head") { Bright = 1.1f, Lives = false };

        void DrawHead(bool on, float shown)
        {
            if (head?.Shape == null) return;
            if (head.Shown != on) head.Shown = on;
            if (!on) return;
            head.Alpha = shown;
            head.Tick();
        }

        /// <summary>Puts the head so that its forehead stands at a place of the picture; tells where on the picture its back and its forehead lie.</summary>
        (float back, float front) Stand(Vector2 at, float high)
        {
            // from the neck to the crown it is so many metres
            float metre = high / 0.294f, a = HeadTurn * Mathf.Deg2Rad;
            if (head?.Shape == null) return (at.x - 0.33f * high, at.x + 0.33f * high);
            Quaternion look = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)), Vector3.up);
            float size = metre * Unit;
            head.Place(mesh.Place(at.x, at.y) - look * (HeadAt * size), look, size);
            return (at.x - (0.100f + HeadAt.z) * Mathf.Cos(a) * metre, at.x + (0.100f - HeadAt.z) * Mathf.Cos(a) * metre);
        }

        void Glance(Vector2 canvas, bool tall, float top, float foot)
        {
            List<Road> shown = new List<Road>();
            foreach (Road r in roads)
            {
                if (r.Data.glance > 0 && r.Data.now > 0) shown.Add(r);
            }

            if (shown.Count == 0) return;
            float today = Book.today, start = today - 2;
            // the row of names decides what is left for the picture
            float names = tall ? canvas.x - 207 : canvas.x - 24 - Mathf.Clamp(0.225f * canvas.x, 420, 470), right = names - (tall ? 19 : 62), left = tall ? 74 : 132;
            float ground = foot - (tall ? 20 : 26), high = tall ? 80 : canvas.y / 6, middle = tall ? canvas.x * 0.345f : Mathf.Lerp(left, right, 0.60f);

            // one scale for all: ten times and a hundredth are always on it, and what has grown faster still
            float up = 1.12f, down = tall ? -2.2f : -2.06f;
            foreach (Road r in shown)
            {
                if (r.Data.eighty.Length < 2) continue;
                up = Mathf.Max(up, Mathf.Log10(r.Data.eighty[1] / r.Data.now) + 0.04f);
                foreach (float[] p in r.Data.points)
                {
                    if (p[0] >= start) down = Mathf.Min(down, Mathf.Log10(p[1] / r.Data.now) - 0.04f);
                }
            }

            up = Mathf.Min(up, 1.5f);
            down = Mathf.Max(down, -2.6f);
            Scale Of(Road r) => new Scale { Tens = true, Low = down + Mathf.Log10(r.Data.now), High = up + Mathf.Log10(r.Data.now), Top = top, Foot = ground - 8 };
            float level = Of(shown[0]).Y(shown[0].Data.now);
            (float back, float front) = Stand(new Vector2(middle, level), high);

            // the scale: four hairlines far behind, and their words outside the roads
            float word = tall ? 14 : 15;
            foreach ((float power, string text) in new[] { (1f, "ten times"), (0f, "today"), (-1f, "a tenth"), (-2f, "a hundredth") })
            {
                float y = Mathf.Lerp(ground - 8, top, (power - down) / (up - down));
                Hair(new Vector2(left, y), new Vector2(right, y), 0.16f, -1, 0, -6);
                Word(text, word, FrontierUi.Quiet, new Vector2(tall ? 14 : HudKit.Margin, tall && power == -2 ? y + 9 : y), FromLeft);
            }

            // near today the roads would all lie on one another: there they run side by side, in the order in which they come
            List<Road> order = new List<Road>(shown);
            float Before(Road r)
            {
                float sum = 0;
                for (int i = 0; i < 4; i++)
                {
                    float v = MonthsBook.At(r.Data, today - 0.2f - 0.14f * i);
                    sum += Of(r).Y(float.IsNaN(v) ? r.Data.now : v);
                }

                return sum;
            }

            order.Sort((a, b) => Before(a).CompareTo(Before(b)));
            const int Columns = 60;
            float thick = tall ? 3.4f : 8, pitch = tall ? 2.0f : 4.3f, together = today - 0.8f;
            float[,] moved = new float[roads.Length, Columns + 1];
            for (int c = 0; c <= Columns; c++)
            {
                float t = Mathf.Lerp(together, today, c / (float)Columns), much = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(together, today - 0.25f, t));
                float[] at = new float[order.Count], own = new float[order.Count];
                for (int i = 0; i < order.Count; i++)
                {
                    float v = MonthsBook.At(order[i].Data, t);
                    at[i] = own[i] = Of(order[i]).Y(float.IsNaN(v) ? order[i].Data.now : v);
                }

                Apart(at, pitch, -1e6f, 1e6f);
                for (int i = 0; i < order.Count; i++) moved[order[i].Index, c] = much * (at[i] - own[i]);
            }

            float Aside(Road r, float t)
            {
                float c = Mathf.InverseLerp(together, today, t) * Columns;
                int i = Mathf.Min(Columns - 1, (int)c);
                return t <= together ? 0 : Mathf.Lerp(moved[r.Index, i], moved[r.Index, i + 1], c - i);
            }

            // and grow thinner, so that all of them find room at the head
            float Slim(float t) => Mathf.Lerp(1, 0.56f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(together, today - 0.12f, t)));

            for (int i = 0; i < order.Count; i++)
            {
                Road r = order[i];
                r.Stands = true;
                Counted(r, Of(r), start, left, back + 0.06f * high, thick, i, t => Aside(r, t), Slim);
            }

            // the futures, and their names at the right in the order of their middles
            shown.Sort((a, b) => (b.Data.middle / b.Data.now).CompareTo(a.Data.middle / a.Data.now));
            float[] rows = new float[shown.Count], tips = new float[shown.Count];
            // what stands still has few shards, or all of them would lie in one heap
            Grain Few(Road r)
            {
                Scale y = Of(r);
                float wide = Mathf.InverseLerp(tall ? 10 : 20, tall ? 70 : 150, Mathf.Abs(y.Y(r.Data.eighty[0]) - y.Y(r.Data.eighty[1])));
                int inner = Mathf.RoundToInt(Mathf.Lerp(0.45f, 1, wide) * (tall ? 22 : 36)), outer = Mathf.RoundToInt(Mathf.Lerp(0.2f, 1, wide) * (tall ? 24 : 44));
                return tall ? new Grain { Along = 8, Inner = inner, Outer = outer, Long = 7, Thick = 2.4f } : new Grain { Along = 14, Inner = inner, Outer = outer, Long = 18, Thick = 5.4f };
            }

            for (int i = 0; i < shown.Count; i++) rows[i] = tips[i] = Mathf.Clamp(Of(shown[i]).Y(shown[i].Data.middle), top, ground);
            // what stands still ends where it began: there too they lie side by side, so that one can follow each to its name
            Apart(tips, tall ? 4.2f : 9, top, ground);
            for (int i = 0; i < shown.Count; i++)
                Ahead(shown[i], Of(shown[i]), front, right, Few(shown[i]), (i - 0.5f * (shown.Count - 1)) * 0.86f * pitch, shown.Count - i, tips[i] - rows[i]);

            float row = tall ? Mathf.Min(37, (foot + 22 - top) / shown.Count) : 31;
            Apart(rows, row, top + (tall ? 8 : 10), tall ? foot + 8 : ground - 10);
            float letters = tall ? 14 : 16.5f;
            string by = " by " + MonthsNumbers.DayAlone(Book.until);
            for (int i = 0; i < shown.Count; i++)
            {
                Road r = shown[i];
                (string factor, string range) = MonthsNumbers.Factor(r.Data);
                Action open = () => FrontierState.Picked = r.Pick;
                Hair(new Vector2(right + (tall ? 1 : 6), tips[i]), new Vector2(names - (tall ? 2 : 8), rows[i]), 0.42f, r.Index, 1.0f);
                if (tall)
                {
                    // on two lines; a long name runs on into the second
                    string name = r.Data.name, more = "";
                    int cut = name.Length > 31 ? name.LastIndexOf(' ', 28) : -1;
                    if (cut > 0) (name, more) = (name.Substring(0, cut), "<color=#" + UiFactory.Hex(FrontierUi.Bright) + ">" + name.Substring(cut + 1) + "</color>  ");
                    Vector2 second = new Vector2(names, rows[i] + 0.46f * row);
                    Word(name, letters, FrontierUi.Bright, new Vector2(names, rows[i]), FromLeft, r.Index, 0, open);
                    Word(more + factor + "  " + range, letters, FrontierUi.Quiet, second, FromLeft, r.Index, 2, open);
                    Word(more + MonthsNumbers.Middle(r.Data, false) + by, letters, FrontierUi.Bright, second, FromLeft, r.Index, 1, open);
                    continue;
                }

                string quiet = "  <color=#" + UiFactory.Hex(FrontierUi.Quiet) + ">" + factor + "  <size=88%>" + range + "</size></color>";
                Word(r.Data.name + quiet, letters, FrontierUi.Bright, new Vector2(names, rows[i]), FromLeft, r.Index, 2, open);
                // its unit stands under the head, at what it counts today
                Word(r.Data.name + "  <color=#FFFFFF>" + MonthsNumbers.Middle(r.Data, false) + by + "</color>", letters, FrontierUi.Bright, new Vector2(names, rows[i]), FromLeft, r.Index, 1, open);
            }

            // today stands under the head, and what the one pointed at counts today
            float under = level + (HeadAt.y + 0.07f) / 0.294f * high;
            Word("today", tall ? 14 : 17, FrontierUi.Bright, new Vector2(middle, under + (tall ? 10 : 16)), Centred);
            foreach (Road r in shown)
            {
                // upright it begins under "today", or it would lie over the roads that come up from below
                if (tall) Word(MonthsNumbers.Now(r.Data), 14, FrontierUi.Bright, new Vector2(middle - 17, under + 19), Hanging, r.Index, 1, null, 132);
                else Word(MonthsNumbers.Now(r.Data), 18, FrontierUi.Bright, new Vector2(middle, under + 29), Under, r.Index, 1, null, 300);
            }

            Ground(left, back, front, right, ground, foot, tall, middle);
        }

        /// <summary>The ground, and under it the years.</summary>
        void Ground(float left, float back, float front, float right, float ground, float foot, bool tall, float now)
        {
            ClockMesh.Style line = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
            line.Move = ClockMesh.Move.Glint;
            float half = Mathf.Lerp(left, back, 0.5f), thick = tall ? 2.4f : 5;
            foreach ((float a, float b) in new[] { (left, half), (half, now), (now, right) }) mesh.Plank(new Vector2(a + 1.5f, ground), new Vector2(b - 1.5f, ground), thick, line);
            float size = tall ? 14 : 15, y = ground + (tall ? 13 : 21);
            Word(MonthsNumbers.Month(Book.today - 2), size, FrontierUi.Quiet, new Vector2(tall ? 14 : left, y), FromLeft);
            if (!tall) Word(MonthsNumbers.Month(Book.today - 1), size, FrontierUi.Quiet, new Vector2(half, y), Centred);
            Word("today", size, FrontierUi.Quiet, new Vector2(now, y), Centred);
            Word(MonthsNumbers.Month(Book.end), size, FrontierUi.Quiet, new Vector2(right, y), tall ? FromRight : Centred);
        }
    }
}
