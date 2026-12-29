using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    /// <summary>What the pictures of "Six months" draw alike: a counted road of cut plates, the time since the last count, the loose shards of what may come, hairlines, words.</summary>
    public sealed partial class MonthsLayer
    {
        /// <summary>From a value to its height: on a scale of tens or a plain one, in canvas units from the top.</summary>
        internal struct Scale
        {
            public bool Tens;
            public float Low, High, Top, Foot;

            public static float Of(bool tens, float v) => tens ? Mathf.Log10(Mathf.Max(v, 1e-30f)) : v;

            public float Y(float v) => Foot + (Of(Tens, v) - Low) / (High - Low) * (Top - Foot);

            /// <summary>So that these values fill the room.</summary>
            public static Scale Fill(bool tens, List<float> values, float top, float foot)
            {
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                foreach (float v in values)
                {
                    if (float.IsNaN(v) || tens && v <= 0) continue;
                    float x = Of(tens, v);
                    low = Mathf.Min(low, x);
                    high = Mathf.Max(high, x);
                }

                // a line that has not moved at all still lies in the middle of its room
                float least = tens ? 0.004f : Mathf.Max(0.05f, 0.004f * Mathf.Abs(high));
                if (high - low < least) (low, high) = (0.5f * (low + high) - 0.5f * least, 0.5f * (low + high) + 0.5f * least);
                return new Scale { Tens = tens, Low = low, High = high, Top = top, Foot = foot };
            }
        }

        /// <summary>The seconds a picture takes to come: the counted from left to right, then what may come out of today.</summary>
        const float RoadComes = 0.5f, AheadComes = 0.45f;

        /// <summary>From this many years between two counts on, what lies between them is not drawn as if it had been counted.</summary>
        const float LongUncounted = 0.8f;

        /// <summary>The same for what is only counted: those counts are yearly.</summary>
        const float YearlyUncounted = 1.2f;

        /// <summary>The road laid last has thin plates, where nothing was counted.</summary>
        bool thins;

        static ClockMesh.Style Solid(Road r, float bright = 1) => ClockMesh.Style.Of(r.Tier, bright * (r.Tier == ClockMesh.White ? 0.66f : r.Tier == ClockMesh.Mind ? 1.18f : 1.1f));

        /// <summary>
        /// The counted road from a year to today: a plate for each step of the count, with a small gap between them; steps too short to be
        /// seen lie together in one plate. After the last count thin plates lead on to today: nothing was counted there, it stands as it stood.
        /// Thin plates lead also from one count to the next where most of a year lies between them; the two counts themselves stay solid.
        /// </summary>
        /// <param name="aside">How far the road is moved up or down at a year, or null.</param>
        /// <param name="slim">How much of its breadth the road keeps at a year, or null: all.</param>
        /// <param name="steps">A record lies level until the day it was broken, and a thin plate stands where it rose.</param>
        void Counted(Road r, Scale y, float start, float left, float right, float thick, float near, Func<float, float> aside = null, Func<float, float> slim = null, bool steps = false)
        {
            float today = Book.today;
            float X(float t) => Mathf.LerpUnclamped(left, right, (t - start) / (today - start));
            Vector2 At(float t, float v) => new Vector2(X(t), y.Y(v) + (aside?.Invoke(t) ?? 0));
            float[][] p = r.Data.points;
            float first = Mathf.Max(start, p[0][0]), last = Mathf.Min(p[p.Length - 1][0], today), shortest = 1.5f * thick, gap = Mathf.Clamp(0.42f * thick, 1.1f, 3.2f);
            ClockMesh.Style s = Solid(r);
            s.Id = r.Index;
            s.Near = near;
            s.Move = ClockMesh.Move.Grow;
            s.Lasts = 0.35f;

            Vector2 a = At(first, MonthsBook.At(r.Data, first));
            r.Way.Add(a);
            float before = p[0][0];
            thins = last < today;
            // counted once a year: only then may more than a year lie between two counts of a solid road
            bool yearly = r.Data.counted;
            for (int i = 1; yearly && i < p.Length; i++) yearly = p[i][0] - p[i - 1][0] > 0.9f;
            foreach (float[] c in p)
            {
                float since = c[0] - before;
                before = c[0];
                if (c[0] <= first) continue;
                Vector2 b = At(c[0], c[1]);
                if (steps)
                {
                    Vector2 broken = new Vector2(b.x, a.y);
                    Piece(a, broken);
                    Piece(broken + new Vector2(0, Mathf.Sign(b.y - a.y) * 0.5f * thick), b, 0.45f);
                    r.Way.Add(broken);
                    r.Way.Add(b);
                    a = b;
                    continue;
                }

                if ((b - a).magnitude < shortest && c[0] < last) continue;
                if (since > (yearly ? YearlyUncounted : LongUncounted)) Over(a, b, c[0] - since >= first);
                else Piece(a, b);
                r.Way.Add(b);
                a = b;
            }

            // since the last count
            if (last < today)
            {
                Vector2 end = At(today, r.Data.now);
                int n = Mathf.Max(1, Mathf.RoundToInt((end.x - a.x) / (2.7f * thick)));
                ClockMesh.Style thin = s;
                thin.Bright *= 0.80f;
                thin.At = 0.05f + RoadComes;
                thin.From = new Vector2(-10, 0);
                for (int i = 0; i < n; i++)
                {
                    float t = Mathf.Lerp(last, today, i / (float)n), to = Mathf.Lerp(last, today, (i + 1f) / n);
                    Vector2 q = At(t, r.Data.now), e = At(to, r.Data.now), way = (e - q).normalized;
                    float broad = 0.46f * thick * (slim?.Invoke(t) ?? 1);
                    mesh.Plank(q + way * (0.5f * gap), e - way * (0.7f * gap), broad, thin);
                }

                r.Way.Add(end);
            }

            // from one count to the next over a long time without any: both ends solid, thin plates between them
            void Over(Vector2 from, Vector2 to, bool counted)
            {
                Vector2 way = to - from;
                float long_ = way.magnitude, mark = Mathf.Min(2.4f * thick, 0.2f * long_);
                way /= long_;
                thins = true;
                if (counted) Piece(from, from + way * mark);
                Piece(to - way * mark, to);
                from += way * (counted ? mark : 0);
                to -= way * mark;
                int n = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / (2.7f * thick)));
                ClockMesh.Style thin = s;
                thin.Bright *= 0.80f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 q = Vector2.Lerp(from, to, i / (float)n), e = Vector2.Lerp(from, to, (i + 1f) / n);
                    if (q.y < y.Top || e.y < y.Top || q.y > y.Foot || e.y > y.Foot) continue;
                    thin.At = 0.05f + RoadComes * Mathf.InverseLerp(left, right, q.x);
                    thin.From = new Vector2(-10, 0);
                    mesh.Plank(q + way * (0.5f * gap), e - way * (0.7f * gap), 0.46f * thick * (slim?.Invoke(Mathf.Lerp(start, today, Mathf.InverseLerp(left, right, q.x))) ?? 1), thin);
                }
            }

            void Piece(Vector2 from, Vector2 to, float part = 1)
            {
                // what comes from over the picture, or from under its ground, begins at its edge
                if (from.y < y.Top && to.y < y.Top || from.y > y.Foot && to.y > y.Foot) return;
                Vector2 a0 = from, b0 = to;
                if (a0.y < y.Top || a0.y > y.Foot) from = Vector2.Lerp(a0, b0, (Mathf.Clamp(a0.y, y.Top, y.Foot) - a0.y) / (b0.y - a0.y));
                if (b0.y < y.Top || b0.y > y.Foot) to = Vector2.Lerp(b0, a0, (Mathf.Clamp(b0.y, y.Top, y.Foot) - b0.y) / (a0.y - b0.y));
                Vector2 way = to - from;
                float long_ = way.magnitude;
                if (long_ < 0.6f) return;
                way /= long_;
                // a step of a quarter or longer is cut where it would be a bar
                int n = Mathf.Max(1, Mathf.RoundToInt(long_ / (14 * thick)));
                for (int i = 0; i < n; i++)
                {
                    Vector2 q = Vector2.Lerp(from, to, i / (float)n), e = Vector2.Lerp(from, to, (i + 1f) / n);
                    s.At = 0.05f + RoadComes * Mathf.InverseLerp(left, right, q.x);
                    s.From = new Vector2(-14, 0);
                    mesh.Plank(q + way * (0.5f * gap), e - way * (0.5f * gap), part * thick * (slim?.Invoke(Mathf.Lerp(start, today, Mathf.InverseLerp(left, right, 0.5f * (q.x + e.x)))) ?? 1), s);
                }
            }
        }

        /// <summary>How many shards a future has: a loose road along its middle, those of the inner half, those out to the ends of the range; and how large they are.</summary>
        struct Grain
        {
            public int Along, Inner, Outer;
            public float Long, Thick;
        }

        /// <summary>
        /// What may come, out of today to the last day: thick and near where half of it lies, thin and small out to the ends of the range.
        /// Every shard lies along its own way there; the ways part fast at first and slower later, as what one does not know grows.
        /// </summary>
        /// <param name="aside">How far from its height today the way begins, and how far from its height on the last day it ends.</param>
        void Ahead(Road r, Scale y, float left, float right, Grain g, float aside, float near, float ends = 0)
        {
            MonthsBook.Line l = r.Data;
            if (l.half.Length < 2 || l.eighty.Length < 2) return;
            float y0 = y.Y(l.now), middle = y.Y(l.middle), wide = right - left;
            float[] heights = { y.Y(l.eighty[0]), y.Y(l.half[0]), middle, y.Y(l.half[1]), y.Y(l.eighty[1]) };
            // q: -1 and 1 are the ends of the range, -0.5 and 0.5 those of the inner half
            float End(float q)
            {
                float k = Mathf.Clamp(2 * q + 2, 0, 3.999f);
                return Mathf.Lerp(heights[(int)k], heights[(int)k + 1], k - (int)k);
            }

            Vector2 At(float s, float end) => new Vector2(left + wide * s, y0 + aside * (1 - s) * (1 - s) + (middle - y0 + ends) * s + (end - middle) * Mathf.Pow(s, 0.62f));
            void Lay(float s, float q, float size, float thick, float bright, float close)
            {
                float end = End(q);
                Vector2 c = At(s, end);
                if (c.y < y.Top - 2 || c.y > y.Foot + 2) return;
                Vector2 way = (At(Mathf.Min(1.02f, s + 0.02f), end) - At(Mathf.Max(0.001f, s - 0.02f), end)).normalized;
                ClockMesh.Style style = Solid(r, bright);
                style.Move = ClockMesh.Move.Loose;
                style.Id = r.Index;
                style.Near = near + close;
                style.At = 0.05f + RoadComes + AheadComes * s;
                style.Lasts = 0.7f;
                style.From = 0.4f * (new Vector2(left, y0) - c);
                mesh.Shard(c, way, size, thick, style);
                r.Loose.Add(c);
            }

            const float A = 0.7548777f, B = 0.5698403f;
            float shift = Mathf.Repeat(r.Index * 0.618034f, 1);
            // far ones first, small and dim
            for (int i = 0; i < g.Outer; i++)
            {
                float s = 0.10f + 0.90f * Mathf.Sqrt(Mathf.Repeat(shift + i * A, 1)), u = Mathf.Repeat(0.5f + shift + i * B, 1);
                float q = (u < 0.5f ? -1 : 1) * (0.5f + 0.5f * Mathf.Abs(2 * u - 1));
                float far = 2 * Mathf.Abs(q) - 1;
                Lay(s, q, g.Long * Mathf.Lerp(0.62f, 0.34f, far), g.Thick * Mathf.Lerp(0.55f, 0.30f, far), Mathf.Lerp(0.72f, 0.42f, far), -3);
            }

            for (int i = 0; i < g.Inner; i++)
            {
                float s = 0.05f + 0.95f * Mathf.Sqrt(Mathf.Repeat(shift + i * A, 1)), q = Mathf.Repeat(0.3f + shift + i * B, 1) - 0.5f;
                Lay(s, q, g.Long * (0.92f - 0.5f * Mathf.Abs(q)), g.Thick * (0.88f - 0.4f * Mathf.Abs(q)), 0.92f, 2);
            }

            for (int i = 0; i < g.Along; i++)
            {
                float s = (i + 0.55f + 0.25f * (Mathf.Repeat(shift + i * A, 1) - 0.5f)) / g.Along, q = 0.10f * (Mathf.Repeat(shift + i * B, 1) - 0.5f);
                Lay(Mathf.Min(s, 0.995f), q, 1.35f * g.Long, 1.15f * g.Thick, 1.12f, 5);
            }
        }

        /// <summary>A hairline.</summary>
        void Hair(Vector2 a, Vector2 b, float bright, int id = -1, float at = 0.9f, float near = -4, int tier = ClockMesh.White, float thick = 1.1f)
        {
            Vector2 way = b - a;
            if (way.sqrMagnitude < 1) return;
            Vector2 up = new Vector2(way.y, -way.x).normalized * (0.5f * thick * (ScreenLayout.IsPortrait ? 0.55f : 1));
            ClockMesh.Style s = ClockMesh.Style.Of(tier, bright);
            s.Id = id;
            s.Near = near;
            s.Move = ClockMesh.Move.Appear;
            s.At = at;
            mesh.Quad(a + up, 0, b + up, 0, b - up, 0, a - up, 0, true, false, true, false, s);
        }

        /// <summary>The thin blade of today, in pieces.</summary>
        void Blade(float x, float top, float foot, float wide)
        {
            ClockMesh.Style s = ClockMesh.Style.Of(ClockMesh.Steel, 1.7f);
            s.Move = ClockMesh.Move.Glint;
            int n = Mathf.Max(1, Mathf.RoundToInt((foot - top) / 110));
            for (int i = 0; i < n; i++) mesh.Slab(new Vector2(x, Mathf.Lerp(top, foot, i / (float)n)), new Vector2(x, Mathf.Lerp(top, foot, (i + 0.985f) / n)), wide, s, 2);
        }

        static readonly Vector2 FromLeft = new Vector2(0, 0.5f), FromRight = new Vector2(1, 0.5f), Centred = new Vector2(0.5f, 0.5f), Under = new Vector2(0.5f, 1), Hanging = new Vector2(0, 1);

        /// <summary>A word of the picture; what else is to be said of it the caller changes in the list.</summary>
        void Word(string text, float size, Color tone, Vector2 at, Vector2 pivot, int id = -1, int when = 0, Action act = null, float wrap = 0)
        {
            Says.Add(new Say
            {
                Text = text, Size = size, Tone = tone, At = at, Pivot = pivot, Id = id, When = when, Act = act, Wrap = wrap,
                Align = pivot.x > 0.9f ? TextAlignmentOptions.TopRight : pivot.x > 0.1f ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft
            });
        }

        /// <summary>Pushes things apart that stand in one column in this order, each at least so far below the one before, moving them as little as can be.</summary>
        public static void Apart(float[] at, float gap, float top, float foot)
        {
            int n = at.Length;
            if (n == 0) return;
            // those that would touch become one block that stands in the middle of where its members would
            List<(float sum, int many)> blocks = new List<(float, int)>();
            for (int i = 0; i < n; i++)
            {
                blocks.Add((at[i] - i * gap, 1));
                while (blocks.Count > 1 && blocks[blocks.Count - 2].sum / blocks[blocks.Count - 2].many > blocks[blocks.Count - 1].sum / blocks[blocks.Count - 1].many)
                {
                    (float sum, int many) last = blocks[blocks.Count - 1];
                    blocks.RemoveAt(blocks.Count - 1);
                    blocks[blocks.Count - 1] = (blocks[blocks.Count - 1].sum + last.sum, blocks[blocks.Count - 1].many + last.many);
                }
            }

            int k = 0;
            foreach ((float sum, int many) in blocks)
                for (int i = 0; i < many; i++, k++) at[k] = Mathf.Max(top, Mathf.Min(foot - (n - 1) * gap, sum / many)) + k * gap;
        }
    }
}
