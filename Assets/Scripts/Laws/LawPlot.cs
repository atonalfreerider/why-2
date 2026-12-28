using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Why.Laws
{
    /// <summary>
    /// A law drawn in its card: its line as a thick white strip cut into facets, lit from above, what was measured as cut grey
    /// stones, and between the two a darker shade where they part, the miss. Both axes run from 0 to 1 (<see cref="LawCurve"/>);
    /// the words round them are the card's.
    /// </summary>
    internal sealed class LawPlot : MaskableGraphic
    {
        /// <summary>A piece of the strip and the gap between two, and half its width (canvas units).</summary>
        const float Piece = 22f, Cut = 1.8f, Half = 3.4f;

        /// <summary>Half a stone, and the soft edge that keeps slanted sides from stepping.</summary>
        const float Stone = 5.6f, Soft = 0.9f;

        /// <summary>Two measurements further apart than this share of the width are not joined: each has its own bar of the miss.</summary>
        const float Joined = 0.16f, BarHalf = 4f;

        static readonly Color Line = new Color(0.95f, 0.96f, 0.98f), Shade = new Color(0.27f, 0.28f, 0.31f, 0.92f);

        LawCurve curve;
        readonly List<Vector2> way = new List<Vector2>(64);
        readonly List<float[]> stones = new List<float[]>(32);

        public void Show(LawCurve c)
        {
            curve = c;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (curve == null) return;
            Rect r = GetPixelAdjustedRect();
            // the stones at the ends stand wholly inside
            r = Rect.MinMaxRect(r.xMin + Stone, r.yMin + Stone, r.xMax - Stone, r.yMax - Stone);

            // the floor the values stand on: a steel plank, not a hair
            Quad(vh, new Vector2(r.xMin - Stone, r.yMin - Stone - 2), new Vector2(r.xMax + Stone, r.yMin - Stone - 2),
                new Vector2(r.xMax + Stone, r.yMin - Stone + 0.5f), new Vector2(r.xMin - Stone, r.yMin - Stone + 0.5f), Alpha(LawUi.Steel, 0.55f));

            way.Clear();
            foreach (float[] p in curve.line)
            {
                if (p != null && p.Length > 1) way.Add(At(r, p));
            }

            stones.Clear();
            foreach (float[] p in curve.points)
            {
                if (p != null && p.Length > 1) stones.Add(p);
            }

            stones.Sort((a, b) => a[0].CompareTo(b[0]));
            Miss(vh, r);
            Strip(vh);
            foreach (float[] p in stones) Diamond(vh, At(r, p));
        }

        /// <summary>The darker shade between the line and what was measured: across to the next stone near by, else a bar of its own.</summary>
        void Miss(VertexHelper vh, Rect r)
        {
            for (int i = 0; i < stones.Count; i++)
            {
                float[] p = stones[i];
                if (!curve.Reaches(p[0])) continue; // where the law has no line it says nothing, and misses nothing
                bool before = i > 0 && curve.Reaches(stones[i - 1][0]) && p[0] - stones[i - 1][0] <= Joined;
                bool after = i + 1 < stones.Count && curve.Reaches(stones[i + 1][0]) && stones[i + 1][0] - p[0] <= Joined;
                if (after)
                {
                    float[] q = stones[i + 1];
                    const int slats = 4;
                    Vector2 stone = At(r, p), line = OnLine(r, p[0]);
                    for (int s = 1; s <= slats; s++)
                    {
                        float k = s / (float)slats, x = Mathf.Lerp(p[0], q[0], k);
                        Vector2 next = Vector2.Lerp(At(r, p), At(r, q), k), on = OnLine(r, x);
                        Quad(vh, line, on, next, stone, Own(Shade));
                        stone = next;
                        line = on;
                    }
                }
                else if (!before && Mathf.Abs(p[1] - curve.At(p[0])) > LawCurve.SeenMiss)
                {
                    Vector2 stone = At(r, p), line = OnLine(r, p[0]), half = new Vector2(BarHalf, 0);
                    Quad(vh, line - half, line + half, stone + half, stone - half, Own(Shade));
                }
            }
        }

        Vector2 OnLine(Rect r, float x) => At(r, x, curve.At(x));

        static Vector2 At(Rect r, float x, float y) => new Vector2(r.xMin + Mathf.Clamp01(x) * r.width, r.yMin + Mathf.Clamp01(y) * r.height);

        static Vector2 At(Rect r, float[] p) => At(r, p[0], p[1]);

        /// <summary>The line in pieces of one length: each two facets, the upper one lit, with a narrow cut to the next.</summary>
        void Strip(VertexHelper vh)
        {
            if (way.Count < 2) return;
            float whole = 0;
            for (int i = 1; i < way.Count; i++) whole += Vector2.Distance(way[i - 1], way[i]);
            if (whole < 1) return;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(whole / Piece));
            float step = whole / pieces;
            for (int k = 0; k < pieces; k++)
            {
                float from = k * step + (k > 0 ? Cut * 0.5f : 0), to = (k + 1) * step - (k < pieces - 1 ? Cut * 0.5f : 0);
                // within a piece the line may bend: it follows in two or three slats
                const int slats = 3;
                Vector2 before = Along(from), a0 = default, b0 = default;
                for (int s = 1; s <= slats; s++)
                {
                    Vector2 here = Along(Mathf.Lerp(from, to, s / (float)slats));
                    Vector2 d = (here - before).normalized, n = new Vector2(-d.y, d.x);
                    if (n.y < 0) n = -n;
                    if (s == 1)
                    {
                        a0 = before + n * Half;
                        b0 = before - n * Half;
                    }

                    Vector2 a1 = here + n * Half, b1 = here - n * Half;
                    float light = k % 2 == 0 ? 1f : 0.86f;
                    Color top = Lit(Line, 1.05f * light), foot = Lit(Line, 0.64f * light);
                    Quad(vh, a0, a1, here, before, top);
                    Quad(vh, before, here, b1, b0, foot);
                    Fringe(vh, a0, a1, n, top);
                    Fringe(vh, b0, b1, -n, foot);
                    a0 = a1;
                    b0 = b1;
                    before = here;
                }
            }
        }

        /// <summary>The point of the line so far along it.</summary>
        Vector2 Along(float at)
        {
            for (int i = 1; i < way.Count; i++)
            {
                float d = Vector2.Distance(way[i - 1], way[i]);
                if (at <= d || i == way.Count - 1) return Vector2.LerpUnclamped(way[i - 1], way[i], d > 1e-4f ? Mathf.Clamp01(at / d) : 0);
                at -= d;
            }

            return way[0];
        }

        /// <summary>One measurement: a stone of four facets on a dark rim, so that it stands on the line and not in it.</summary>
        static void Diamond(VertexHelper vh, Vector2 c)
        {
            Color rim = new Color(0.02f, 0.022f, 0.03f, 0.95f);
            float o = Stone + 2.2f;
            Quad(vh, c + new Vector2(0, o), c + new Vector2(o, 0), c + new Vector2(0, -o), c + new Vector2(-o, 0), rim);
            Vector2 up = c + new Vector2(0, Stone), right = c + new Vector2(Stone, 0), down = c - new Vector2(0, Stone), left = c - new Vector2(Stone, 0);
            Tri(vh, c, left, up, new Color(0.72f, 0.73f, 0.75f));
            Tri(vh, c, up, right, new Color(0.62f, 0.63f, 0.66f));
            Tri(vh, c, down, left, new Color(0.52f, 0.53f, 0.56f));
            Tri(vh, c, right, down, new Color(0.42f, 0.43f, 0.46f));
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

        Color32 Own(Color c) => c * color;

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
    }
}
