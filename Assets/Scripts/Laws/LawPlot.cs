using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// A law drawn in its card: its line as a thick white strip cut into facets, lit from above, what was measured as cut grey
    /// stones, and between the two a darker shade where they part, the miss. Where two things belong together there is a second,
    /// thinner and greyer line, and both are named at their ends. Where one of the law's numbers is turned the line glides to its
    /// new place and the plain one stays behind it, thin and faint; a wave goes and comes instead, for halfway between two waves is
    /// none. Both axes run from 0 to 1 (<see cref="LawCurve"/>); the words round them are the card's.
    /// </summary>
    internal sealed class LawPlot : MaskableGraphic
    {
        /// <summary>A piece of the strip and the gap between two, and half its width (canvas units).</summary>
        const float Piece = 22f, Cut = 1.8f, Half = 3.4f, Thin = 1.1f;

        /// <summary>Half a stone, and the soft edge that keeps slanted sides from stepping.</summary>
        const float Stone = 5.6f, Soft = 0.9f;

        /// <summary>Two measurements further apart than this share of the width are not joined: each has its own bar of the miss.</summary>
        const float Joined = 0.16f, BarHalf = 4f;

        /// <summary>Room above and below the picture of two lines, so that each has a place for its name.</summary>
        public const float NameBand = 17f;

        /// <summary>Seconds the line takes to its new place.</summary>
        const float Glide = 0.25f;

        /// <summary>Places across on which two lines are laid while one turns into the other.</summary>
        const int Steps = 160;

        /// <summary>How far a name stands off its line, and the way along which it glides with it; over a longer one it goes and comes.</summary>
        const float NameOff = 5.5f, NameWay = 24f;

        /// <summary>A name is looked for a place in so many steps of a twentieth of the width back from the end of its line: near it, and in all.</summary>
        const int NameNear = 5, NameFar = 20;

        static readonly Color Line = new Color(0.95f, 0.96f, 0.98f), Shade = new Color(0.27f, 0.28f, 0.31f, 0.92f);

        /// <summary>One of the two lines: where it goes, and as it stands on the way.</summary>
        sealed class Trace
        {
            public float[][] to;

            /// <summary>It goes from a wave or to one.</summary>
            public bool wave;

            /// <summary>Its height and how much of it there is at each step: where it was, where it goes, as it stands.</summary>
            public readonly float[] fromY = new float[Steps + 1], fromA = new float[Steps + 1], toY = new float[Steps + 1], toA = new float[Steps + 1],
                nowY = new float[Steps + 1], nowA = new float[Steps + 1];

            public TextMeshProUGUI name;
            public Vector2 nameFrom, nameTo;

            /// <summary>How much of the name showed when it was sent on.</summary>
            public float nameLight = 1;
        }

        LawCurve curve;
        Trace first, second;
        int value;

        /// <summary>The book's own line is a wave: then it alone stays behind.</summary>
        bool waves;

        /// <summary>How far the line has gone to its new place (1: there), and the seconds it takes.</summary>
        float gone = 1, glide = Glide;

        /// <summary>How much of the plain line shows behind, and how much the line has left the book's own case (stones and shade).</summary>
        float behind, away, behindFrom, awayFrom;

        readonly List<Vector3> way = new List<Vector3>(192);
        readonly List<float[]> stones = new List<float[]>(32);

        public void Show(LawCurve c, int at)
        {
            curve = c;
            raycastTarget = false;
            value = c.turn == null ? 0 : Mathf.Clamp(at, 0, c.turn.values.Length - 1);
            first = new Trace();
            second = c.second != null && c.second.Length > 1 ? new Trace() : null;
            waves = Waves(c.line);
            stones.Clear();
            foreach (float[] p in c.points)
            {
                if (p != null && p.Length > 1) stones.Add(p);
            }

            stones.Sort((a, b) => a[0].CompareTo(b[0]));
            Aim();
            Arrive();
            if (second != null && c.names != null && c.names.Length > 1)
            {
                first.name = Name(c.names[0], Line);
                second.name = Name(c.names[1], Lit(Line, 0.68f));
                Place(true);
            }

            SetVerticesDirty();
        }

        /// <summary>Glides to the line of another value.</summary>
        public void Turn(int to, float seconds = Glide)
        {
            if (curve?.turn == null || to == value) return;
            value = to;
            glide = seconds;
            Hold(first);
            if (second != null) Hold(second);
            behindFrom = behind;
            awayFrom = away;
            gone = 0;
            Aim();
            if (first.name != null) Place(false);
        }

        void Update()
        {
            if (curve == null || gone >= 1) return;
            gone = Mathf.Min(1, gone + GraphTime.Delta / glide);
            float s = gone * gone * (3 - 2 * gone);
            Blend(first, s);
            if (second != null) Blend(second, s);
            bool turned = value != curve.turn.start;
            behind = Mathf.Lerp(behindFrom, turned ? 1 : 0, s);
            away = Mathf.Lerp(awayFrom, turned && !curve.turn.seek ? 1 : 0, s);
            if (first.name != null)
            {
                Follow(first, s);
                Follow(second, s);
            }

            SetVerticesDirty();
        }

        /// <summary>A name goes along with its line; a longer way it does not cross the picture, it goes and comes at the new place.</summary>
        static void Follow(Trace t, float k)
        {
            bool near = (t.nameTo - t.nameFrom).sqrMagnitude <= NameWay * NameWay;
            t.name.rectTransform.anchoredPosition = near ? Vector2.Lerp(t.nameFrom, t.nameTo, k) : k < 0.5f ? t.nameFrom : t.nameTo;
            t.name.alpha = near ? Mathf.Lerp(t.nameLight, 1, k) : k < 0.5f ? t.nameLight * (1 - 2 * k) : 2 * k - 1;
        }

        // ------------------------------------------------------------------ the lines

        /// <summary>The line of a value: the book's own for its own case, so that it is the one drawn there to the last figure.</summary>
        float[][] Of(bool other, int at)
        {
            LawTurn t = curve.turn;
            float[][] plain = other ? curve.second : curve.line;
            if (t == null || at == t.start) return plain;
            float[][][] all = other ? t.seconds : t.lines;
            return all != null && at < all.Length ? all[at] : plain;
        }

        void Aim()
        {
            To(first, Of(false, value));
            if (second != null) To(second, Of(true, value));
        }

        /// <summary>It stands where it was sent.</summary>
        void Arrive()
        {
            gone = 1;
            Blend(first, 1);
            if (second != null) Blend(second, 1);
            bool turned = curve.turn != null && value != curve.turn.start;
            behind = turned ? 1 : 0;
            away = turned && !curve.turn.seek ? 1 : 0;
        }

        static void To(Trace t, float[][] line)
        {
            t.wave = t.to != null && (Waves(t.to) || Waves(line));
            t.to = line;
            for (int i = 0; i <= Steps; i++) t.toA[i] = Read(line, i / (float)Steps, out t.toY[i]) ? 1 : 0;
        }

        /// <summary>A line that turns back three times or more, each time by a twentieth of the height at least.</summary>
        static bool Waves(float[][] line)
        {
            const float least = 0.05f;
            float far = line[0][1];
            int way = 0, turns = 0;
            foreach (float[] p in line)
            {
                float off = p[1] - far;
                if (way != 0 && off * way > 0 || way == 0 && Mathf.Abs(off) > least)
                {
                    if (way == 0) way = off > 0 ? 1 : -1;
                    far = p[1];
                }
                else if (way != 0 && off * way < -least)
                {
                    way = -way;
                    far = p[1];
                    turns++;
                }
            }

            return turns > 2;
        }

        /// <summary>What stands now is where it starts from.</summary>
        static void Hold(Trace t)
        {
            System.Array.Copy(t.nowY, t.fromY, Steps + 1);
            System.Array.Copy(t.nowA, t.fromA, Steps + 1);
        }

        static void Blend(Trace t, float k)
        {
            if (t.wave && k < 1)
            {
                float there = Mathf.Abs(2 * k - 1);
                for (int i = 0; i <= Steps; i++)
                {
                    t.nowY[i] = k < 0.5f ? t.fromY[i] : t.toY[i];
                    t.nowA[i] = there * (k < 0.5f ? t.fromA[i] : t.toA[i]);
                }

                return;
            }

            // the stretch on which both lines are
            int from = 0, to = Steps;
            while (from <= Steps && (t.fromA[from] <= 0 || t.toA[from] <= 0)) from++;
            while (to > from && (t.fromA[to] <= 0 || t.toA[to] <= 0)) to--;
            for (int i = 0; i <= Steps; i++)
            {
                float a = t.fromA[i], b = t.toA[i], y = t.toY[i];
                if (k < 1 && a > 0 && b > 0) y = Mathf.Lerp(t.fromY[i], y, k);
                else if (k < 1)
                {
                    // beyond it one of them only comes or fades: it moves with the end of that stretch, so that the line stays one
                    int end = Mathf.Clamp(i, from, to);
                    float move = from <= Steps && t.fromA[end] > 0 && t.toA[end] > 0 ? t.toY[end] - t.fromY[end] : 0;
                    y = a > 0 ? t.fromY[i] + k * move : y - (1 - k) * move;
                }

                t.nowY[i] = y;
                // what has left the picture does not creep along its edge
                t.nowA[i] = y < -0.02f || y > 1.02f ? 0 : Mathf.Lerp(a, b, k);
            }
        }

        /// <summary>Where a line stands at so far from the left; false beyond its ends.</summary>
        static bool Read(float[][] line, float x, out float y)
        {
            float[] before = null;
            y = 0;
            if (line == null) return false;
            foreach (float[] p in line)
            {
                if (p == null || p.Length < 2) continue;
                if (p[0] >= x - 0.001f)
                {
                    if (before == null)
                    {
                        y = p[1];
                        return p[0] <= x + 0.004f;
                    }

                    y = p[0] <= before[0] ? p[1] : before[1] + (p[1] - before[1]) * Mathf.Clamp01((x - before[0]) / (p[0] - before[0]));
                    return true;
                }

                before = p;
            }

            if (before == null) return false;
            y = before[1];
            return x <= before[0] + 0.004f;
        }

        /// <summary>The first line as it stands, at so far from the left: only there can something measured miss it.</summary>
        bool Now(float x, out float y)
        {
            if (gone >= 1)
            {
                // all but at an end of the line it still counts
                return Read(first.to, x, out y) || Read(first.to, x + 0.02f, out y) || Read(first.to, x - 0.02f, out y);
            }

            float at = Mathf.Clamp01(x) * Steps;
            int i = Mathf.Min((int)at, Steps - 1);
            y = Mathf.Lerp(first.nowY[i], first.nowY[i + 1], at - i);
            return first.nowA[i] + first.nowA[i + 1] > 1;
        }

        Rect Area()
        {
            Rect r = GetPixelAdjustedRect();
            float band = second != null ? NameBand : 0;
            // the stones at the ends stand wholly inside
            return Rect.MinMaxRect(r.xMin + Stone, r.yMin + Stone + band, r.xMax - Stone, r.yMax - Stone - band);
        }

        // ------------------------------------------------------------------ drawing

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (curve == null) return;
            Rect r = Area();

            // the floor the values stand on: a steel plank, not a hair; under the names, where there are two lines
            float floor = GetPixelAdjustedRect().yMin;
            Quad(vh, new Vector2(r.xMin - Stone, floor - 2), new Vector2(r.xMax + Stone, floor - 2),
                new Vector2(r.xMax + Stone, floor + 0.5f), new Vector2(r.xMin - Stone, floor + 0.5f), Alpha(LawUi.Steel, 0.55f));

            if (behind > 0.001f)
            {
                Behind(vh, r, curve.line, (waves ? 0.2f : 0.34f) * behind);
                if (second != null && !waves) Behind(vh, r, curve.second, 0.24f * behind);
            }

            if (away < 0.999f) Miss(vh, r, 1 - away);
            if (second != null) Drawn(vh, r, second, Half * 0.5f + 0.2f, 0.64f);
            Drawn(vh, r, first, Half, 1);
            float stone = Mathf.Lerp(1, 0.25f, away);
            foreach (float[] p in stones) Diamond(vh, At(r, p), stone);
        }

        /// <summary>A line as it stands; on its way it is cut where for a stretch there is none of it.</summary>
        void Drawn(VertexHelper vh, Rect r, Trace t, float half, float bright)
        {
            way.Clear();
            if (gone >= 1)
            {
                foreach (float[] p in t.to) Add(p[0], p[1], 1);
                Strip(vh, way, half, bright);
                return;
            }

            for (int i = 0; i <= Steps; i++)
            {
                if (t.nowA[i] > 0.01f) Add(i / (float)Steps, t.nowY[i], t.nowA[i]);
                if (t.nowA[i] > 0.01f && i < Steps) continue;
                Strip(vh, way, half, bright);
                way.Clear();
            }

            // (the third number is how much of it there is)
            void Add(float x, float y, float there)
            {
                Vector2 at = At(r, x, y);
                way.Add(new Vector3(at.x, at.y, there));
            }
        }

        /// <summary>The plain line, thin and faint, behind the turned one.</summary>
        void Behind(VertexHelper vh, Rect r, float[][] line, float light)
        {
            Color c = Alpha(Own(Line), light);
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = At(r, line[i - 1]), b = At(r, line[i]), d = (b - a).normalized, n = new Vector2(-d.y, d.x) * Thin;
                Quad(vh, a + n, b + n, b - n, a - n, c);
            }
        }

        /// <summary>The darker shade between the line and what was measured: across to the next stone near by, else a bar of its own.</summary>
        void Miss(VertexHelper vh, Rect r, float there)
        {
            Color shade = Own(Shade);
            shade.a *= there;
            for (int i = 0; i < stones.Count; i++)
            {
                float[] p = stones[i];
                if (!Now(p[0], out float here)) continue; // where the law has no line it says nothing, and misses nothing
                bool before = i > 0 && p[0] - stones[i - 1][0] <= Joined && Now(stones[i - 1][0], out _);
                bool after = i + 1 < stones.Count && stones[i + 1][0] - p[0] <= Joined && Now(stones[i + 1][0], out _);
                if (after)
                {
                    float[] q = stones[i + 1];
                    const int slats = 4;
                    Vector2 stone = At(r, p), line = At(r, p[0], here);
                    for (int s = 1; s <= slats; s++)
                    {
                        float k = s / (float)slats, x = Mathf.Lerp(p[0], q[0], k);
                        Now(x, out float y);
                        Vector2 next = Vector2.Lerp(At(r, p), At(r, q), k), on = At(r, x, y);
                        Quad(vh, line, on, next, stone, shade);
                        stone = next;
                        line = on;
                    }
                }
                else if (!before && Mathf.Abs(p[1] - here) > LawCurve.SeenMiss)
                {
                    Vector2 stone = At(r, p), line = At(r, p[0], here), half = new Vector2(BarHalf, 0);
                    Quad(vh, line - half, line + half, stone + half, stone - half, shade);
                }
            }
        }

        static Vector2 At(Rect r, float x, float y) => new Vector2(r.xMin + Mathf.Clamp01(x) * r.width, r.yMin + Mathf.Clamp01(y) * r.height);

        static Vector2 At(Rect r, float[] p) => At(r, p[0], p[1]);

        /// <summary>The line in pieces of one length: each two facets, the upper one lit, with a narrow cut to the next.</summary>
        void Strip(VertexHelper vh, List<Vector3> line, float half, float bright)
        {
            if (line.Count < 2) return;
            float whole = 0;
            for (int i = 1; i < line.Count; i++) whole += Vector2.Distance(line[i - 1], line[i]);
            if (whole < 1) return;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(whole / Piece));
            float step = whole / pieces;
            for (int k = 0; k < pieces; k++)
            {
                float from = k * step + (k > 0 ? Cut * 0.5f : 0), to = (k + 1) * step - (k < pieces - 1 ? Cut * 0.5f : 0);
                // within a piece the line may bend: it follows in a few slats
                const int slats = 3;
                Vector3 before = Along(line, from);
                Vector2 a0 = default, b0 = default;
                for (int s = 1; s <= slats; s++)
                {
                    Vector3 here = Along(line, Mathf.Lerp(from, to, s / (float)slats));
                    Vector2 was = before, now = here, d = (now - was).normalized, n = new Vector2(-d.y, d.x);
                    if (n.y < 0) n = -n;
                    if (s == 1)
                    {
                        a0 = was + n * half;
                        b0 = was - n * half;
                    }

                    Vector2 a1 = now + n * half, b1 = now - n * half;
                    float light = (k % 2 == 0 ? 1f : 0.86f) * bright;
                    Color top = Lit(Line, 1.05f * light), foot = Lit(Line, 0.64f * light);
                    top.a = foot.a = Mathf.Min(before.z, here.z);
                    Quad(vh, a0, a1, now, was, Own(top));
                    Quad(vh, was, now, b1, b0, Own(foot));
                    Fringe(vh, a0, a1, n, top);
                    Fringe(vh, b0, b1, -n, foot);
                    a0 = a1;
                    b0 = b1;
                    before = here;
                }
            }
        }

        /// <summary>The point of the line so far along it.</summary>
        static Vector3 Along(List<Vector3> line, float at)
        {
            for (int i = 1; i < line.Count; i++)
            {
                float d = Vector2.Distance(line[i - 1], line[i]);
                if (at <= d || i == line.Count - 1) return Vector3.LerpUnclamped(line[i - 1], line[i], d > 1e-4f ? Mathf.Clamp01(at / d) : 0);
                at -= d;
            }

            return line[0];
        }

        /// <summary>One measurement: a stone of four facets on a dark rim, so that it stands on the line and not in it.</summary>
        static void Diamond(VertexHelper vh, Vector2 c, float there)
        {
            Color rim = new Color(0.02f, 0.022f, 0.03f, 0.95f * there);
            float o = Stone + 2.2f;
            Quad(vh, c + new Vector2(0, o), c + new Vector2(o, 0), c + new Vector2(0, -o), c + new Vector2(-o, 0), rim);
            Vector2 up = c + new Vector2(0, Stone), right = c + new Vector2(Stone, 0), down = c - new Vector2(0, Stone), left = c - new Vector2(Stone, 0);
            Tri(vh, c, left, up, new Color(0.72f, 0.73f, 0.75f, there));
            Tri(vh, c, up, right, new Color(0.62f, 0.63f, 0.66f, there));
            Tri(vh, c, down, left, new Color(0.52f, 0.53f, 0.56f, there));
            Tri(vh, c, right, down, new Color(0.42f, 0.43f, 0.46f, there));
        }

        static Color Lit(Color c, float by) => new Color(Mathf.Min(1, c.r * by), Mathf.Min(1, c.g * by), Mathf.Min(1, c.b * by), 1);

        static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Fringe(VertexHelper vh, Vector2 a, Vector2 b, Vector2 outward, Color c)
        {
            Color clear = Alpha(c, 0);
            int i = vh.currentVertCount;
            Color32 mine = Own(c), none = Own(clear);
            vh.AddVert(a, mine, default);
            vh.AddVert(b, mine, default);
            vh.AddVert(b + outward * Soft, none, default);
            vh.AddVert(a + outward * Soft, none, default);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        Color Own(Color c) => c * color;

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            int i = vh.currentVertCount;
            Color32 k = colour;
            vh.AddVert(a, k, default);
            vh.AddVert(b, k, default);
            vh.AddVert(c, k, default);
            vh.AddVert(d, k, default);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        static void Tri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color colour)
        {
            int i = vh.currentVertCount;
            Color32 k = colour;
            vh.AddVert(a, k, default);
            vh.AddVert(b, k, default);
            vh.AddVert(c, k, default);
            vh.AddTriangle(i, i + 1, i + 2);
        }

        // ------------------------------------------------------------------ the two names

        TextMeshProUGUI Name(string words, Color colour)
        {
            TextMeshProUGUI t = HudKit.Line(rectTransform, "Line name", LawUi.Rich(words), 14, colour);
            Vector2 size = HudKit.Measure(t, t.text);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(size.x) + 2, 16);
            return t;
        }

        /// <summary>
        /// Gives each name its place at the end of its own line, close above or below it: on no line, no stone and not on the other name.
        /// </summary>
        void Place(bool at)
        {
            Rect r = Area(), whole = GetPixelAdjustedRect();
            // the higher end first: it takes the upper side
            Trace upper = End(first).y >= End(second).y ? first : second, lower = upper == first ? second : first;
            Rect taken = Seat(upper, r, whole, default, 1);
            Stand(upper, taken);
            Stand(lower, Seat(lower, r, whole, taken, -1));

            void Stand(Trace t, Rect seat)
            {
                t.nameTo = seat.position - whole.position;
                t.nameFrom = at ? t.nameTo : t.name.rectTransform.anchoredPosition;
                t.nameLight = t.name.alpha;
                if (at) t.name.rectTransform.anchoredPosition = t.nameTo;
            }
        }

        static Vector2 End(Trace t) => new Vector2(t.to[t.to.Length - 1][0], t.to[t.to.Length - 1][1]);

        Rect Seat(Trace t, Rect r, Rect whole, Rect other, int side)
        {
            Vector2 size = t.name.rectTransform.sizeDelta;
            // near the end of its line; there even over the faint line behind; and only then further back along it
            for (int pass = 0; pass < 4; pass++)
            {
                for (int step = 0; step < (pass < 2 ? NameNear : NameFar); step++)
                {
                    float x = End(t).x - step * 0.05f;
                    if (!Read(t.to, x, out _)) continue;
                    float right = Mathf.Min(At(r, x, 0).x + 4, whole.xMax), left = right - size.x;
                    if (left < whole.xMin) break;
                    Span(t.to, (left - r.xMin) / r.width, (right - r.xMin) / r.width, out float low, out float high);
                    for (int k = 0; k < 2; k++)
                    {
                        bool above = k == 0 == side > 0;
                        Rect seat = new Rect(left, above ? At(r, 0, high).y + NameOff : At(r, 0, low).y - NameOff - size.y, size.x, size.y);
                        if (Free(seat, r, whole, other, pass % 2 == 1)) return seat;
                    }
                }
            }

            // the corner nearest that end which the other name leaves free; at the foot the tails of its letters keep off the floor
            Rect found = default;
            float least = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                Rect seat = new Rect(k < 2 ? whole.xMax - size.x : whole.xMin, k % 2 == 0 ? whole.yMax - size.y : whole.yMin + 2, size.x, size.y);
                float far = (seat.center - At(r, End(t).x, End(t).y)).sqrMagnitude;
                if (far < least && !Beside(seat, other)) (found, least) = (seat, far);
            }

            return found;
        }

        /// <summary>How low and how high a line runs over a stretch of its width.</summary>
        static void Span(float[][] line, float from, float to, out float low, out float high)
        {
            const int looks = 16;
            low = float.MaxValue;
            high = float.MinValue;
            float begins = line[0][0], ends = line[line.Length - 1][0];
            for (int i = 0; i <= looks; i++)
            {
                if (!Read(line, Mathf.Clamp(Mathf.Lerp(from, to, i / (float)looks), begins, ends), out float y)) continue;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
        }

        /// <summary>Two names touch, or stand so close that they read as one.</summary>
        static bool Beside(Rect seat, Rect other) => other.width > 0 && seat.Overlaps(new Rect(other.x - 8, other.y, other.width + 16, other.height));

        /// <param name="over">It may lie over the faint line behind.</param>
        bool Free(Rect seat, Rect r, Rect whole, Rect other, bool over)
        {
            if (seat.xMin < whole.xMin || seat.xMax > whole.xMax + 0.5f || seat.yMin < whole.yMin - 0.5f || seat.yMax > whole.yMax + 0.5f) return false;
            if (Beside(seat, other)) return false;
            foreach (float[] p in stones)
            {
                Vector2 s = At(r, p);
                if (seat.Overlaps(new Rect(s.x - Stone - 3, s.y - Stone - 3, 2 * Stone + 6, 2 * Stone + 6))) return false;
            }

            if (Crosses(seat, r, first.to, Half + 1.5f) || Crosses(seat, r, second.to, Half + 1.5f)) return false;
            bool turned = curve.turn != null && value != curve.turn.start;
            return over || !turned || !Crosses(seat, r, curve.line, Thin + 1) && (waves || !Crosses(seat, r, curve.second, Thin + 1));
        }

        static bool Crosses(Rect seat, Rect r, float[][] line, float wide)
        {
            Rect fat = new Rect(seat.x - wide, seat.y - wide, seat.width + 2 * wide, seat.height + 2 * wide);
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = At(r, line[i - 1]), b = At(r, line[i]);
                int parts = 1 + (int)(Vector2.Distance(a, b) / 4);
                for (int k = 0; k <= parts; k++)
                {
                    if (fat.Contains(Vector2.Lerp(a, b, k / (float)parts))) return true;
                }
            }

            return false;
        }
    }
}
