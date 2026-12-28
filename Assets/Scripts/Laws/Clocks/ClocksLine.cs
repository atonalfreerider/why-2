using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Laws
{
    public sealed partial class ClocksLayer
    {
        // A line. What was known runs in cut planks of its tier up to a curtain of steel: the clock stands there. Past it the paths of at most
        // five laws, loose, the nearest bright. Then time runs: what came grows on, solid, plank by plank, and a path that goes astray darkens
        // where it loses touch. At the end their names stand at the right with their misses. The window slides with the curtain: two reaches of
        // the paths before the clock and one after it, so that the paths always have a third of the width.

        const float PathsAt = 0.3f, PathsFor = 1.4f, CameAt = 2.4f, CameFor = 4.2f;

        /// <summary>A path whose plate lies this far from what came has lost touch (a share of the chart's height).</summary>
        const float Astray = 0.07f;

        /// <summary>The chart, and the part of time it shows.</summary>
        /// <summary>How near a word comes to the side of a screen held upright: 24 pixels of it, in canvas units.</summary>
        const float Edge = 12;
        float left, right, top, foot, from01, to01;

        float X(float t) => left + (t - from01) / Mathf.Max(1e-4f, to01 - from01) * (right - left);

        float Y(float v) => foot - v * (foot - top);

        Vector2 P(float[] p) => new Vector2(X(p[0]), Y(p[1]));

        /// <summary>The ends of the paths on the screen and their names, for the pointer.</summary>
        readonly List<Vector2> pathEnds = new List<Vector2>();

        /// <summary>Which paths end out of the window: -1 over its top, 1 under its foot, 0 within it.</summary>
        readonly List<int> pathOut = new List<int>();

        readonly List<ClockWords.Word> pathNames = new List<ClockWords.Word>();

        void ClearPaths()
        {
            pathEnds.Clear();
            pathOut.Clear();
            pathNames.Clear();
        }

        void Line(Vector2 size)
        {
            bool tall = ScreenLayout.IsPortrait;
            ClockRun r = Run;
            // a height stretched by factors has marks with their values at the left
            object[][] scale = r.scale ?? one.scale;
            string note = !string.IsNullOrEmpty(r.scale_note) ? r.scale_note : one.scale_note;
            if (tall) (left, right, top, foot) = (scale != null && scale.Length > 0 ? 80 : 46, size.x - 16, 300, size.y - 440 - lift);
            else (left, right, top, foot) = (170, size.x - 400, 212, size.y - 286);

            // the window
            float clock = slide < 1 ? sliding : Clock(r), far = r.came[r.came.Length - 1][0] - Clock(r);
            // where less is known than two reaches the window begins with it, and the paths are wider still
            (from01, to01) = one.steps || far <= 0 ? (0f, 1f) : (Mathf.Max(clock - 2 * far, Mathf.Min(clock - 0.7f * far, r.known.Length > 0 ? r.known[0][0] - 0.02f * far : 0)), clock + far);
            Timing(CameAt, CameFor, CameAt + CameFor + 0.4f, CameAt - 0.2f);

            float x0 = X(clock);
            int tier = one.Tier;
            float thick = tall ? 8 : 11;

            // what was known: it slides under the curtain
            ClockMesh.Style known = ClockMesh.Style.Of(tier, 0.82f);
            Trace(r.known, clock, known, thick * 0.9f, tall ? 24 : 34, 3, false);

            Curtain(x0, tall);
            string[] ends = r.axis?.v != null && r.axis.v.Length > 1 ? r.axis.v : one.axis?.v;
            if (ends != null && ends.Length > 1)
            {
                TextAlignmentOptions aligned = tall ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                // these words stand: they are there at once, also while the curtain moves
                oneWords.Say(ends[1], tall ? 13 : 15, Quietly, new Vector2(tall ? Edge : left - 16, top + 2), new Vector2(tall ? 0 : 1, 0.5f), tall ? 0 : 140, aligned).From = -1;
                oneWords.Say(ends[0], tall ? 13 : 15, Quietly, new Vector2(tall ? Edge : left - 16, foot - 2), new Vector2(tall ? 0 : 1, 0.5f), tall ? 0 : 140, aligned).From = -1;
            }

            Scale(scale, tall);
            string unit = Capital(one.unit);
            if (tall && !string.IsNullOrEmpty(note)) unit = string.IsNullOrEmpty(unit) ? note : unit + ". " + note;
            if (!string.IsNullOrEmpty(unit))
            {
                float room = tall ? Mathf.Max(130, x0 - 0.5f * curtainWide - 18) : Mathf.Max(230, x0 - 130);
                oneWords.Say(unit, tall ? 13 : 15, Quietly, new Vector2(tall ? Edge : 24, top - (tall ? 14 : 34)), new Vector2(0, tall ? 0 : 0.5f), room).From = -1;
            }

            // under the lowest value, where no year stands
            if (!tall && !string.IsNullOrEmpty(note)) oneWords.Say(note, 14, Quietly, new Vector2(24, foot + 40), new Vector2(0, 1), 132).From = -1;
            Years(r, clock, tall);
            // until the curtain has arrived only what was known is shown
            if (slide < 1) return;

            // what came, as points of the picture, to measure the paths against
            List<Vector2> came = new List<Vector2>();
            foreach (float[] p in r.came) came.Add(P(p));
            float ahead = Mathf.Max(1, came[came.Count - 1].x - x0);

            // the paths: the nearest bright and in front, the others dim behind it
            float tall01 = foot - top;
            for (int i = 0; i < r.paths.Length; i++)
            {
                ClockPath path = r.paths[i];
                bool nearest = path.law == r.nearest;
                List<Vector2> points = new List<Vector2>();
                foreach (float[] p in path.at) points.Add(P(p));
                ClockMesh.Style loose = ClockMesh.Style.Of(tier, nearest ? 1.12f : 0.62f);
                loose.Move = ClockMesh.Move.Loose;
                loose.Id = i;
                loose.Near = nearest ? 3 : -3 - i;
                loose.Lasts = 0.3f;
                float lost = 1e6f, width = nearest ? thick * 0.82f : thick * 0.66f;

                void Put(Vector2 a, Vector2 b)
                {
                    float mid = 0.5f * (a.x + b.x), share = Mathf.Clamp01((mid - x0) / ahead);
                    // the nearest stays bright to the end: it is the one to be seen
                    if (!nearest && lost > 1e5f && Mathf.Abs(0.5f * (a.y + b.y) - HeightAt(came, mid)) > Astray * tall01) lost = CameAt + CameFor * share;
                    loose.At = PathsAt + PathsFor * share;
                    loose.From = (a - b) * 0.6f;
                    loose.Dark = lost;
                    oneMesh.Plank(a, b, width, loose);
                }

                Vector2 last = points[0];
                int gone = 0;
                foreach ((List<Vector2> part, bool leaves) in Within(points, path.off))
                {
                    foreach ((Vector2 a, Vector2 b) in Planks(part, tall ? 17 : 26, tall ? 4 : 7)) Put(a, b);
                    last = part[part.Count - 1];
                    gone = 0;
                    if (!leaves) continue;
                    // out of the window: a head that points over its edge, and no line along it
                    float way = last.y < 0.5f * (top + foot) ? -1 : 1;
                    gone = (int)way;
                    Vector2 tip = last + new Vector2(0, way * (tall ? 14 : 21));
                    float wing = tall ? 9 : 13;
                    Put(tip + new Vector2(-wing, -way * wing), tip);
                    Put(tip + new Vector2(wing, -way * wing), tip);
                    last = tip;
                }

                pathEnds.Add(last);
                pathOut.Add(gone);
            }

            // what came: solid, plank by plank, with a white rim where it was measured
            ClockMesh.Style solidly = ClockMesh.Style.Of(tier, 1.3f);
            solidly.Move = ClockMesh.Move.Grow;
            solidly.Near = 8;
            solidly.Edge = 0.75f;
            foreach ((Vector2 a, Vector2 b) in Planks(came, tall ? 24 : 34, 3))
            {
                solidly.At = CameAt + CameFor * Mathf.Clamp01((a.x - x0) / ahead);
                solidly.Lasts = 0.25f;
                solidly.From = a - b;
                oneMesh.Plank(a, b, thick * 1.15f, solidly);
            }

            PathWords(r, came, tall);
        }

        /// <summary>The curtain: the clock stands here.</summary>
        float curtainWide;

        void Curtain(float x, bool tall)
        {
            ClockMesh.Style steel = ClockMesh.Style.Of(ClockMesh.Steel, 1.1f);
            steel.Move = ClockMesh.Move.Glint;
            steel.Near = -6;
            float from = top - (tall ? 14 : 22), to = foot + 8, each = tall ? 34 : 50;
            int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / each));
            each = (to - from) / n;
            for (int i = 0; i < n; i++) oneMesh.Slab(new Vector2(x, from + i * each + 2), new Vector2(x, from + (i + 1) * each - 2), tall ? 7 : 10, steel);
            curtainAt = x;
            curtainFrom = from;
            curtainTo = to;
            curtainWide = 0;
            if (Run == null) return;
            ClockWords.Word when = oneWords.Say(Run.clock, tall ? 16 : 20, Bright, new Vector2(x, from - (tall ? 4 : 6)), new Vector2(0.5f, 0));
            when.From = -1;
            curtainWide = when.Size.x;
        }

        /// <summary>Marks with their values beside a chart whose height is stretched: equal steps are equal factors.</summary>
        void Scale(object[][] scale, bool tall)
        {
            if (scale == null) return;
            foreach (object[] mark in scale)
            {
                float y = Y(Convert.ToSingle(mark[0], plain));
                // the two ends have their own words
                if (y < top + 30 || y > foot - 30) continue;
                ClockMesh.Style tick = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
                tick.Near = -7;
                oneMesh.Plank(new Vector2(left - (tall ? 4 : 10), y), new Vector2(left + 3, y), 4, tick);
                oneWords.Say((string)mark[1], tall ? 12 : 14, Quietly, new Vector2(left - (tall ? 7 : 16), y), new Vector2(1, 0.5f), tall ? left - 9 : 140,
                    TextAlignmentOptions.Right).From = -1;
            }
        }

        float curtainAt, curtainFrom, curtainTo;

        /// <summary>The moments along the foot: where the other clocks of the case stand, and the ends of all time shown, as far as they are
        /// within the window.</summary>
        void Years(ClockRun r, float clock, bool tall)
        {
            // the curtain reaches down among the years: none of them stands on it
            List<Rect> taken = new List<Rect> { new Rect(X(clock) - 8, foot + 10, 16, 30) };
            float size = tall ? 13 : 15, y = foot + (tall ? 22 : 26);

            void Mark(float t, string text)
            {
                float x = X(t);
                if (x < left - 2 || x > right + 2 || string.IsNullOrEmpty(text)) return;
                ClockWords.Word w = oneWords.Say(text, size, Quietly, new Vector2(x, y), new Vector2(0.5f, 0.5f));
                w.From = -1;
                // the letters stay on the screen where the mark is at its edge
                float edge = tall ? Edge : 4;
                w.At.x = Mathf.Clamp(w.At.x, 0.5f * w.Size.x + edge, UiFactory.CanvasSize.x - 0.5f * w.Size.x - edge);
                Rect box = ClockWords.Box(w);
                Rect wide = new Rect(box.x - 9, box.y, box.width + 18, box.height);
                if (taken.Exists(o => o.Overlaps(wide)))
                {
                    w.Alpha = 0;
                    return;
                }

                taken.Add(wide);
                ClockMesh.Style tick = ClockMesh.Style.Of(ClockMesh.Steel, 0.9f);
                oneMesh.Slab(new Vector2(x, foot + 6), new Vector2(x, foot + 15), 4, tick);
            }

            // first and always the moment at which the misses are counted, and where it is told the one at the left edge
            if (r.came.Length > 0) Mark(r.came[r.came.Length - 1][0], r.end);
            if (r.begin != null && r.begin.Length > 1) Mark(Convert.ToSingle(r.begin[0], plain), (string)r.begin[1]);

            if (one.steps && one.ticks != null)
            {
                for (int i = one.ticks.Length - 1; i >= 0; i--) Mark(Convert.ToSingle(one.ticks[i][0], plain), (string)one.ticks[i][1]);
                if (one.axis?.t != null && one.axis.t.Length > 0) Mark(0.02f, one.axis.t[0]);
                return;
            }

            if (one.own)
            {
                // each run has a line of its own: what is known of its years are the ends, and, where all runs count the same years, the
                // moments of the other clocks
                if (r.axis?.t == null || r.axis.t.Length < 2) return;
                if (Array.TrueForAll(one.runs, o => o.axis?.t != null && o.axis.t.Length > 1 && o.axis.t[0] == r.axis.t[0] && o.axis.t[1] == r.axis.t[1]))
                {
                    foreach (ClockRun other in one.runs) Mark(Clock(other), other.clock);
                }

                Mark(0, r.axis.t[0]);
                Mark(1, r.axis.t[1]);
                return;
            }

            foreach (ClockRun other in one.runs) Mark(Clock(other), other.clock);
            if (one.axis?.t != null && one.axis.t.Length > 1)
            {
                Mark(0, one.axis.t[0]);
                Mark(1, one.axis.t[1]);
                // where both ends are years, also every tenth year of the window that has room
                if (int.TryParse(one.axis.t[0], NumberStyles.None, plain, out int first) && int.TryParse(one.axis.t[1], NumberStyles.None, plain, out int last) && last - first >= 30)
                {
                    for (int year = first + (10 - first % 10) % 10; year <= last; year += 10) Mark((year - first) / (float)(last - first), year.ToString(plain));
                }
            }
        }

        /// <summary>The names of the paths at their ends, pushed apart, and their misses once time has run; and the word at what came.</summary>
        void PathWords(ClockRun r, List<Vector2> came, bool tall)
        {
            int n = r.paths.Length;
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Array.Sort(order, (a, b) => pathEnds[a].y != pathEnds[b].y ? pathEnds[a].y.CompareTo(pathEnds[b].y) : a - b);
            float[] y = new float[n];
            float apart = tall ? 29 : 52, low = tall ? foot + 74 + apart * (n - 1) : foot - 4, high = tall ? foot + 74 : top + 8;
            for (int k = 0; k < n; k++)
            {
                float wish = tall ? high + apart * k : Mathf.Clamp(pathEnds[order[k]].y, high, low);
                y[k] = k > 0 ? Mathf.Max(wish, y[k - 1] + apart) : wish;
            }

            // back up from the foot where they ran below it
            for (int k = n - 1; k >= 0; k--) y[k] = Mathf.Min(y[k], k == n - 1 ? low : y[k + 1] - apart);

            ClockMesh.Style lead = ClockMesh.Style.Of(one.Tier, 0.5f);
            lead.Move = ClockMesh.Move.Appear;
            lead.At = PathsAt + PathsFor;
            float end = right + (tall ? 0 : 50);
            for (int k = 0; k < n; k++)
            {
                int i = order[k];
                ClockPath path = r.paths[i];
                bool nearest = path.law == r.nearest;
                ClockWords.Word name, miss;
                // a sign at those that lead to a law's card
                string called = Behind(path.law) != null ? path.name + "\u00A0<color=#8F98AC>\u203A</color>" : path.name;
                if (!tall)
                {
                    name = oneWords.Say(called, nearest ? 20 : 18, nearest ? Bright : Quietly, new Vector2(end, y[k] - 1), new Vector2(0, 0), 0, TextAlignmentOptions.TopLeft, nearest);
                    miss = oneWords.Say(path.miss, 16, nearest ? Plainly : Quietly, new Vector2(end, y[k] + 1), new Vector2(0, 1));
                }
                else
                {
                    name = oneWords.Say(called, 15, nearest ? Bright : Quietly, new Vector2(34, y[k]), new Vector2(0, 0.5f), 0, TextAlignmentOptions.TopLeft, nearest);
                    miss = oneWords.Say(path.miss, 14, nearest ? Plainly : Quietly, new Vector2(UiFactory.CanvasSize.x - 14, y[k]), new Vector2(1, 0.5f));
                }

                name.Id = miss.Id = i;
                name.From = PathsAt + PathsFor;
                miss.From = CameAt + CameFor + 0.3f;
                pathNames.Add(name);
                // a small plate as bright as its path, and a leader from the end of the path to it
                lead.Id = i;
                lead.Bright = nearest ? 1.15f : 0.55f;
                if (pathOut[i] != 0)
                {
                    // no line runs to a path that has left: its head stands beside the name, pointing where it went
                    float way = pathOut[i];
                    Vector2 tip = new Vector2(tall ? 21 : end - 10, y[k] - (tall ? 0 : 2) + way * 6);
                    oneMesh.Plank(tip + new Vector2(-8, -way * 10), tip, 6, lead);
                    oneMesh.Plank(tip + new Vector2(8, -way * 10), tip, 6, lead);
                }
                else if (!tall)
                {
                    Vector2 a = pathEnds[i] + new Vector2(9, 0), b = new Vector2(end - 12, y[k] - 2);
                    for (float s = 0.1f; s < 0.85f; s += 0.2f) oneMesh.Plank(Vector2.Lerp(a, b, s), Vector2.Lerp(a, b, s + 0.09f), 3.5f, lead);
                    oneMesh.Plate(new Vector2(end - 9, y[k] - 2), 11, 9, lead);
                }
                else oneMesh.Plate(new Vector2(21, y[k]), 14, 10, lead);
            }

            // what the numbers beside the names are; on a phone also in which order the names stand
            if (n > 0 && !tall)
                oneWords.Say(r.ended, 15, Quietly, new Vector2(end, y[0] - 30), new Vector2(0, 0)).From = CameAt + CameFor + 0.3f;
            else if (n > 0)
            {
                oneWords.Say("From the top down, as they end", 13, Quietly, new Vector2(14, y[0] - 26), new Vector2(0, 0.5f)).From = PathsAt + PathsFor;
                oneWords.Say(r.ended, 13, Quietly, new Vector2(UiFactory.CanvasSize.x - 14, y[0] - 26), new Vector2(1, 0.5f)).From = CameAt + CameFor + 0.3f;
            }

            // "what came", above or below the middle of what came, clear of every line there
            if (came.Count < 2) return;
            List<List<Vector2>> lines = new List<List<Vector2>> { came };
            foreach (ClockPath path in r.paths)
            {
                List<Vector2> points = new List<Vector2>();
                foreach (float[] p in path.at) points.Add(P(p));
                lines.Add(points);
            }

            // close beside what came, where no line runs through the word: try along it, above and below. Its own line counts many times as much
            // as a path. It keeps off the curtain: where the time after the clock is narrow it reaches past the chart rather than back.
            List<Vector2> before = new List<Vector2>();
            foreach (float[] p in r.known) before.Add(P(p));
            if (before.Count > 1) lines.Add(before);
            ClockWords.Word word = oneWords.Say("what came", tall ? 14 : 17, Bright, Vector2.zero, new Vector2(0.5f, 0.5f));
            float half = 0.5f * word.Size.x + 3, x = came[0].x + half + 8, stands = top, clear = curtainAt + half + 8;
            int crossed = int.MaxValue;
            Vector2[] beside =
            {
                new Vector2(0, -21), new Vector2(0, 21), new Vector2(-58, -16), new Vector2(58, 16), new Vector2(-58, 16), new Vector2(58, -16),
                new Vector2(0, -38), new Vector2(0, 38), new Vector2(0, -58), new Vector2(0, 58)
            };
            foreach (float share in new[] { 0.62f, 0.72f, 0.52f, 0.82f, 0.42f, 0.9f, 0.32f, 0.22f, 1f })
            {
                float here = Mathf.Lerp(came[0].x, came[came.Count - 1].x, share), at = HeightAt(came, here);
                // above and below it, and, where it is steep, to the sides
                foreach (Vector2 off in beside)
                {
                    float there = Mathf.Clamp(here + off.x, clear, Mathf.Max(clear, right - half)), middle = at + off.y;
                    int through = 0;
                    for (int l = 0; l < lines.Count; l++)
                    {
                        List<Vector2> points = lines[l];
                        float from = points[0].x, to = points[points.Count - 1].x;
                        for (float dx = -half; dx <= half; dx += 7)
                        {
                            if (there + dx < from || there + dx > to) continue;
                            if (Mathf.Abs(HeightAt(points, there + dx) - middle) < 14) through += l == 0 ? 5 : 1;
                        }
                    }

                    // far from its line it names nothing
                    through = through * 8 + (int)(Mathf.Abs(off.y) / 8);
                    if (middle < top - 8 || middle > foot - 8 || through >= crossed) continue;
                    crossed = through;
                    x = there;
                    stands = middle;
                }
            }

            word.At = new Vector2(x, stands);
            word.At.x = Mathf.Clamp(word.At.x, 0.5f * word.Size.x + 4, UiFactory.CanvasSize.x - 0.5f * word.Size.x - 4);
            word.From = CameAt + CameFor * 0.62f;
        }

        /// <summary>The path whose name the pointer is on, -1 none.</summary>
        int PathAt(Vector2 screen)
        {
            float scale = UiFactory.CanvasScale;
            foreach (ClockWords.Word w in pathNames)
            {
                Rect box = oneWords.OnScreen(w, scale);
                if (screen.x >= box.xMin - 6 && screen.x <= box.xMax + 6 && screen.y >= box.yMin - 14 * scale && screen.y <= box.yMax + 4) return w.Id;
            }

            return -1;
        }

        static float HeightAt(List<Vector2> line, float x)
        {
            if (x <= line[0].x) return line[0].y;
            for (int i = 1; i < line.Count; i++)
            {
                if (x > line[i].x) continue;
                float w = line[i].x - line[i - 1].x;
                return w <= 1e-3f ? line[i].y : Mathf.Lerp(line[i - 1].y, line[i].y, (x - line[i - 1].x) / w);
            }

            return line[line.Count - 1].y;
        }

        /// <summary>The known line up to the clock, cut off where the window begins.</summary>
        void Trace(float[][] data, float clock, ClockMesh.Style style, float thick, float longest, float gap, bool loose)
        {
            List<Vector2> points = new List<Vector2>();
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i][0] > clock + 1e-4f) break;
                Vector2 p = P(data[i]);
                if (p.x < left)
                {
                    if (i + 1 < data.Length && P(data[i + 1]).x >= left)
                    {
                        Vector2 q = P(data[i + 1]);
                        points.Add(Vector2.Lerp(p, q, (left - p.x) / Mathf.Max(1e-3f, q.x - p.x)));
                    }

                    continue;
                }

                points.Add(p);
            }

            foreach ((Vector2 a, Vector2 b) in Planks(points, longest, gap)) oneMesh.Plank(a, b, thick, style);
        }

        /// <summary>The parts of a path that lie within the window. Each ends where it meets the edge, and says whether it leaves there.</summary>
        static List<(List<Vector2> part, bool leaves)> Within(List<Vector2> points, int[] off)
        {
            List<(List<Vector2>, bool)> parts = new List<(List<Vector2>, bool)>();
            List<Vector2> part = new List<Vector2>();
            for (int i = 0; i < points.Count; i++)
            {
                bool outside = off != null && Array.IndexOf(off, i) >= 0;
                if (!outside)
                {
                    // back in from the edge
                    if (part.Count == 0 && i > 0) part.Add(points[i - 1]);
                    part.Add(points[i]);
                }
                else if (part.Count > 0)
                {
                    part.Add(points[i]);
                    parts.Add((part, true));
                    part = new List<Vector2>();
                }
            }

            if (part.Count > 1) parts.Add((part, false));
            return parts;
        }

        /// <summary>A line cut into planks: short pieces are joined as long as the line stays within a few units of one plank, long ones are
        /// sawn in several; between two planks a gap. The shape is that of the numbers.</summary>
        static List<(Vector2 a, Vector2 b)> Planks(List<Vector2> line, float longest, float gap)
        {
            List<(Vector2, Vector2)> planks = new List<(Vector2, Vector2)>();
            if (line.Count < 2) return planks;
            int from = 0;
            while (from < line.Count - 1)
            {
                int to = from + 1;
                while (to + 1 < line.Count && Vector2.Distance(line[from], line[to + 1]) <= longest && Straight(line, from, to + 1, 3.5f)) to++;
                Vector2 a = line[from], b = line[to];
                float length = Vector2.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(length / longest));
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)n), q = Vector2.Lerp(a, b, (i + 1f) / n);
                    Vector2 cut = (q - p).normalized * Mathf.Min(0.5f * gap, 0.2f * Vector2.Distance(p, q));
                    planks.Add((p + cut, q - cut));
                }

                from = to;
            }

            return planks;
        }

        static bool Straight(List<Vector2> line, int from, int to, float within)
        {
            Vector2 a = line[from], along = line[to] - a;
            float length = along.magnitude;
            if (length < 1e-3f) return false;
            along /= length;
            for (int i = from + 1; i < to; i++)
            {
                Vector2 d = line[i] - a;
                float s = Vector2.Dot(d, along);
                if (s < -within || s > length + within || Mathf.Abs(d.x * along.y - d.y * along.x) > within) return false;
            }

            return true;
        }
    }
}
