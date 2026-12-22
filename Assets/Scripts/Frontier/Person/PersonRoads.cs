using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The years ahead of one person as roads: paths they could take. The lanes of their lives (<see cref="PersonLives.Lane"/>) are gathered into
    /// at most four roads that a viewer can read: the broad one (about as much as today), one up (twice as much and more), a steep one up (five
    /// times and more, if there are enough of them) and one that sinks (less, or lost the work, or no longer alive). Nobody is left out: the rarest
    /// are joined to their neighbour. A road is as broad as the share of the lives that go there, up is money (one metre: ten times as much),
    /// ahead lie the years; to the side is only room. Where one road leaves another lies a larger plate, a place to choose. Every plate is laid
    /// out here (ends, breadths, how it is turned) and written into a small table; PnRoad.shader only puts the slabs where they are told. All places
    /// are metres from the start plate between the hands.
    /// </summary>
    public sealed class PersonRoads
    {
        public const int Main = 0, Up = 1, Steep = 2, Sinks = 3, Ways = 4;

        /// <summary>Plates of each road; after them one choice plate for every road (the broad one's is the first plate, between the hands).</summary>
        public const int Per = 32, Choices = Ways * Per, Columns = Choices + Ways, Rows = 5;

        /// <summary>All lives together, the narrowest road (a third of the figure that walks it), and how thick a plate of the broad one and of the others is.</summary>
        public const float Breadth = 0.56f, Narrowest = 0.115f, Thick = 0.024f, Thin = 0.014f;

        /// <summary>Where the start plate lies, metres from where they stand.</summary>
        public static readonly Vector3 Start = new Vector3(0, 0.02f, 0.55f);

        /// <summary>Lives a road needs to be drawn of its own; and the steep one, more: else it is joined to the one up.</summary>
        const int Least = 8, LeastSteep = 24;

        /// <summary>From which road each leaves, how far ahead, and how far to the side of it its far end lies (+x is the near side of the picture).</summary>
        static readonly int[] parent = { -1, Main, Main, Main };

        static readonly float[] fork = { 0, 0.82f, 0.82f, 0.40f }, aside = { 0, -0.24f, -0.42f, 0.66f };

        /// <summary>Metres ahead of the start at which a knot lies.</summary>
        public static float Ahead(int k) => PersonLaw.Ahead(PersonLives.KnotYear[k]) - PersonLaw.Ahead(0);

        /// <summary>The last knot: the twentieth year.</summary>
        public static float Far => Ahead(PersonLives.Knots - 1);

        /// <summary>
        /// The table the shader reads, a column for each plate: its near end and half breadth; its far end and half breadth; the way across at the
        /// near end and its thickness; the way across at the far end and what it is (0 nothing, 1 the broad road, 2 another, 3 a place to
        /// choose); gold, widely known, its road, how far ahead its middle lies.
        /// </summary>
        public readonly Vector4[] Table = new Vector4[Columns * Rows];

        /// <summary>The cut bars across the broad road at 5, 10 and 20 years: from where to where across, how far ahead, how high.</summary>
        public readonly Vector4[] Bars = new Vector4[3];

        static readonly int[] barKnot = { 4, TenthYear, 8 };

        /// <summary>The knot of the tenth year, at which the words count.</summary>
        const int TenthYear = 6;

        readonly float[][] share = New(), high = New(), gilt = New(), famous = New();

        readonly float[] top = new float[Ways];
        readonly bool[] there = new bool[Ways];
        PersonLives lives;

        static float[][] New()
        {
            float[][] a = new float[Ways][];
            for (int w = 0; w < Ways; w++) a[w] = new float[PersonLives.Knots];
            return a;
        }

        /// <summary>The road a lane belongs to.</summary>
        int WayOf(int lane)
        {
            if (lane == 3) return there[Up] ? Up : Main;
            if (lane == 4 || lane == 5) return there[Steep] ? Steep : there[Up] ? Up : Main;
            if (lane == 2) return Main;
            return there[Sinks] ? Sinks : Main;
        }

        /// <summary>Lays the roads of these lives into the table.</summary>
        public void Lay(PersonLives of)
        {
            lives = of;
            const int lanes = PersonLives.Lanes, knots = PersonLives.Knots;
            int End(int lane) => of.Count[(knots - 1) * lanes + lane];
            there[Main] = true;
            there[Up] = End(3) + End(4) + End(5) >= Least;
            there[Steep] = there[Up] && End(4) + End(5) >= LeastSteep && End(3) >= Least;
            there[Sinks] = End(0) + End(1) + End(PersonLives.Ended) >= Least;

            for (int w = 0; w < Ways; w++)
            {
                float lastHigh = 0, endSum = 0, endCount = 0;
                for (int k = 0; k < knots; k++)
                {
                    int n = 0, g = 0, f = 0, m = 0;
                    float sum = 0;
                    for (int lane = 0; lane < lanes; lane++)
                    {
                        if (WayOf(lane) != w) continue;
                        int at = k * lanes + lane;
                        n += of.Count[at];
                        g += of.Gilt[at];
                        f += of.Famous[at];
                        if (lane == PersonLives.Ended || of.Count[at] == 0) continue;
                        sum += of.Mid[at] * of.Count[at];
                        m += of.Count[at];
                    }

                    share[w][k] = (float)n / PersonLives.Lives;
                    gilt[w][k] = n > 0 ? (float)g / n : 0;
                    famous[w][k] = n > 0 ? (float)f / n : 0;
                    if (m > 0) lastHigh = sum / m;
                    high[w][k] = lastHigh;
                    if (k < TenthYear || m == 0) continue;
                    endSum += sum;
                    endCount += m;
                }

                top[w] = Mathf.Clamp(endCount > 0 ? endSum / endCount : lastHigh, -0.6f, 0.9f);
                Smooth(share[w]);
                Smooth(high[w]);
                Smooth(gilt[w]);
                Smooth(famous[w]);
            }

            // a road that leads up or down is seen to do so; but none so steep that nobody could walk it
            float level = Value(high[Main], Far);
            top[Up] = Mathf.Clamp(top[Up], level + 0.20f, level + 0.26f);
            top[Steep] = Mathf.Clamp(top[Steep], level + 0.46f, level + 0.54f);
            top[Sinks] = Mathf.Min(top[Sinks], level - 0.48f);

            Array.Clear(Table, 0, Table.Length);
            for (int w = 0; w < Ways; w++)
            {
                if (there[w]) Plates(w);
            }

            for (int w = 1; w < Ways; w++)
            {
                // both roads up leave at one place
                if (there[w] && !(w == Steep && there[Up])) Choice(w);
            }

            // the first plate, between the hands: everybody begins on it
            At(Main, 0, out _, out float first);
            At(Main, 0.02f, out Vector3 near, out _);
            Put(Choices, new Vector3(0, near.y + 0.004f, -0.09f), new Vector3(0, near.y + 0.004f, 0.095f), first + 0.035f, first + 0.02f, Vector3.right, Vector3.right, Thick * 1.3f, 3, Main, 0);

            for (int i = 0; i < 3; i++)
            {
                float z = Ahead(barKnot[i]) - (i == 2 ? 0.02f : 0);
                At(Main, z, out Vector3 p, out float half);
                // it stands out on the near side only, where its year is written: on both sides the road looked like a ladder
                Bars[i] = new Vector4(p.x, p.x + half + 0.085f, z, p.y - 0.040f);
            }
        }

        static void Smooth(float[] a)
        {
            float before = a[0];
            for (int k = 1; k < a.Length; k++)
            {
                float here = a[k], next = a[Mathf.Min(k + 1, a.Length - 1)];
                a[k] = 0.25f * before + 0.5f * here + 0.25f * next;
                before = here;
            }
        }

        static float Value(float[] a, float z)
        {
            int k = 0;
            while (k < PersonLives.Knots - 2 && z > Ahead(k + 1)) k++;
            return Mathf.Lerp(a[k], a[k + 1], Mathf.InverseLerp(Ahead(k), Ahead(k + 1), z));
        }

        /// <summary>A climb that begins round and then goes on evenly: a ramp.</summary>
        static float Ramp(float t)
        {
            const float a = 0.6f;
            t = Mathf.Clamp01(t);
            return (t < a ? t * t / (2 * a) : t - a / 2) / (1 - a / 2);
        }

        /// <summary>The middle of a road so far ahead, on top of its plates, and half its breadth.</summary>
        public void At(int w, float z, out Vector3 at, out float half)
        {
            half = 0.5f * Mathf.Max(Narrowest, Breadth * Value(share[w], Mathf.Max(z, Ahead(1) * 0.5f)));
            if (w == Main)
            {
                at = new Vector3(0, Value(high[Main], z), z);
                return;
            }

            int p = parent[w];
            At(p, z, out Vector3 on, out float broad);
            At(p, Far, out Vector3 end, out _);
            // the one that sinks keeps the body of a road: never under a third of the breadth of the one it leaves
            if (w == Sinks) half = Mathf.Max(half, broad / 3f);
            float t = Mathf.Clamp01((z - fork[w]) / (Far - fork[w])), side = Mathf.Sign(aside[w]);
            // it leaves from inside the edge of the one it comes from and goes out from there, without a corner
            float inside = side * Mathf.Max(0, broad - half), e = Mathf.SmoothStep(0, 1, t / 0.85f);
            at = new Vector3(on.x + Mathf.Lerp(inside, aside[w], e), on.y + (top[w] - end.y) * Ramp(t), z);
        }

        /// <summary>The way a road goes so far ahead.</summary>
        Vector3 Toward(int w, float z)
        {
            At(w, z - 0.015f, out Vector3 a, out _);
            At(w, z + 0.015f, out Vector3 b, out _);
            return (b - a).normalized;
        }

        static Vector3 Across(Vector3 way) => Vector3.Cross(Vector3.up, way).normalized;

        /// <summary>
        /// The plates of one road, one behind the other. The broad one is one road all the way: the joints are never more than a tenth of a plate,
        /// past the tenth year its plates tilt a little, and only the last two have fallen into loose shards. The others are whole.
        /// </summary>
        void Plates(int w)
        {
            float z = w == Main ? 0.105f : fork[w] + 0.06f;
            bool broad = w == Main;
            int laid = 0;
            float tenth = Ahead(TenthYear), end = broad ? Far - 2 * Last : Far;
            for (int n = 0; n < Per && z < end - 0.01f; n++)
            {
                // further off the plates are longer, so that they do not shrink into the rungs of a ladder
                float far = z / Far, long_ = broad ? Mathf.Lerp(0.20f, 0.29f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.75f, far))) : Mathf.Lerp(0.14f, 0.11f, far);
                // as long along the road itself, however steep it is
                float stretch = 1f / Mathf.Max(0.2f, Toward(w, z + 0.05f).z), z1 = z + long_ / stretch;
                if (end - z1 < 0.5f * long_ / stretch) z1 = end;
                z1 = Mathf.Min(z1, end);
                // the places to choose on it keep their room
                bool skip = false;
                for (int c = 1; c < Ways; c++)
                {
                    if (!there[c] || parent[c] != w) continue;
                    float a = fork[c] - 0.145f, b = fork[c] + 0.145f;
                    if (z >= b || z1 <= a) continue;
                    if (z < a - 0.035f) z1 = a;
                    else
                    {
                        z = b;
                        skip = true;
                    }
                }

                if (skip)
                {
                    n--;
                    continue;
                }

                float loose = broad ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tenth - 0.3f, Far, z)) : 0;
                float gap = broad ? long_ * Mathf.Lerp(0.055f, 0.095f, far) : w == Sinks ? 0.008f : 0.0016f;
                float g = 0.5f * gap / stretch;
                At(w, z + g, out Vector3 p0, out float h0);
                At(w, z1 - g, out Vector3 p1, out float h1);
                Vector3 s0 = Across(Toward(w, z + g)), s1 = Across(Toward(w, z1 - g));
                int col = w * Per + n;
                if (loose > 0)
                {
                    float roll = (PersonLaw.Chance(col, 41) - 0.5f) * 12 * loose, nod = (PersonLaw.Chance(col, 42) - 0.5f) * 0.022f * loose;
                    Vector3 off = new Vector3((PersonLaw.Chance(col, 43) - 0.5f) * 0.024f * loose, (PersonLaw.Chance(col, 44) - 0.5f) * 0.018f * loose, 0);
                    Quaternion q = Quaternion.AngleAxis(roll, (p1 - p0).normalized);
                    s0 = q * s0;
                    s1 = q * s1;
                    p0 += off + Vector3.down * nod;
                    p1 += off + Vector3.up * nod;
                }

                // the one that sinks is a road too, with a body: not a ribbon that hangs down
                Put(col, p0, p1, h0, h1, s0, s1, broad ? Thick * Mathf.Lerp(1, 0.8f, loose) : w == Sinks ? Thick * 1.5f : Thin, broad ? 1 : 2, w, 0.5f * (z + z1));
                z = z1;
                laid = n + 1;
            }

            if (!broad) return;
            // the two that close it, short ones, which then come apart
            for (int i = 0; i < 2; i++)
            {
                float a = end + i * Last + 0.006f, b = end + (i + 1) * Last - 0.006f;
                At(w, a, out Vector3 p0, out float h0);
                At(w, b, out Vector3 p1, out float h1);
                Put(w * Per + laid + i, p0, p1, h0, h1, Across(Toward(w, a)), Across(Toward(w, b)), Thick * 0.8f, 1, w, 0.5f * (a + b));
            }

            Shatter(laid + 2);
        }

        /// <summary>How long one of the last two plates of the broad road is.</summary>
        const float Last = 0.17f;

        /// <summary>
        /// The last two plates of the broad road have come apart: each into three shards that lie where the plate lay, a little turned, a little
        /// apart. The first piece takes the plate's column, the others the ones after the last plate. Each: from where to where along the plate,
        /// how far to the side its middle lies, half its breadth at both ends (all in parts of the plate), degrees turned about the upright and
        /// about its own length, metres lifted.
        /// </summary>
        void Shatter(int laid)
        {
            int next = laid;
            for (int i = 0; i < 2 && laid >= 3; i++)
            {
                int col = laid - 2 + i;
                Vector3 p0 = Table[col], p1 = Table[Columns + col], s0 = Table[2 * Columns + col], s1 = Table[3 * Columns + col];
                float h = 0.5f * (Table[col].w + Table[Columns + col].w), thick = Table[2 * Columns + col].w, mid = Table[4 * Columns + col].w;
                Vector3 way = p1 - p0, side = (s0 + s1).normalized, up = Vector3.Cross(way, side).normalized;
                Vector4 was = Table[4 * Columns + col];
                for (int k = 0; k < 3; k++)
                {
                    float[] c = shards[3 * i + k];
                    int to = k == 0 ? col : next++;
                    Vector3 middle = p0 + way * (0.5f * (c[0] + c[1])) + side * (c[2] * h) + up * c[7];
                    Quaternion q = Quaternion.AngleAxis(c[5], up) * Quaternion.AngleAxis(c[6], way.normalized);
                    Vector3 half = q * way * (0.5f * (c[1] - c[0])), across = q * side;
                    Put(to, middle - half, middle + half, h * c[3], h * c[4], across, across, thick, 1, Main, Mathf.Min(Far - 0.02f, mid + way.z * (0.5f * (c[0] + c[1]) - 0.5f)));
                    // pieces of one plate are of one stuff
                    Table[4 * Columns + to] = new Vector4(was.x, was.y, Table[4 * Columns + to].z, Table[4 * Columns + to].w);
                }
            }
        }

        // the second last has only cracked; the last lies in pieces
        static readonly float[][] shards =
        {
            new[] { 0.00f, 1.00f, -0.50f, 0.55f, 0.43f, 2f, -5f, 0.000f },
            new[] { 0.00f, 0.60f, 0.54f, 0.42f, 0.34f, -4f, 6f, -0.006f },
            new[] { 0.70f, 1.04f, 0.50f, 0.26f, 0.48f, 7f, -9f, 0.008f },
            new[] { 0.10f, 0.74f, -0.50f, 0.50f, 0.26f, 10f, 9f, 0.008f },
            new[] { 0.14f, 1.10f, 0.50f, 0.20f, 0.44f, -12f, -12f, -0.008f },
            new[] { 0.82f, 1.18f, -0.34f, 0.36f, 0.10f, 18f, 14f, 0.014f }
        };

        /// <summary>The place to choose where one road leaves another: a larger plate on the one, turned a little toward both.</summary>
        void Choice(int w)
        {
            int p = parent[w];
            float z = fork[w];
            At(p, z, out Vector3 on, out float half);
            Vector3 a = Toward(p, z);
            // toward both: it is turned to the side the new road goes, and reaches over to it
            Vector3 way = (a + Across(a) * (Mathf.Sign(aside[w]) * 0.22f)).normalized;
            way.y = a.y * 0.5f;
            way.Normalize();
            Vector3 middle = on + Across(a) * (Mathf.Sign(aside[w]) * 0.045f) + Vector3.up * 0.016f;
            float broad = Mathf.Max(0.14f, half + 0.035f);
            Vector3 side = Across(way);
            Put(Choices + w, middle - way * 0.155f, middle + way * 0.155f, broad, broad, side, side, Thick * 1.8f, 3, p, z);
        }

        void Put(int col, Vector3 p0, Vector3 p1, float h0, float h1, Vector3 s0, Vector3 s1, float thick, int kind, int way, float mid)
        {
            Table[col] = new Vector4(p0.x, p0.y, p0.z, h0);
            Table[Columns + col] = new Vector4(p1.x, p1.y, p1.z, h1);
            Table[2 * Columns + col] = new Vector4(s0.x, s0.y, s0.z, thick);
            Table[3 * Columns + col] = new Vector4(s1.x, s1.y, s1.z, kind);
            // beyond the line where nine of ten earn less, so many of its plates as there are of its lives; widely known ones have white edges
            // the broad road has so many gold plates as there is unusual wealth on it; a road at its side is of one stuff, gold where most on it have it
            float gold = (kind == 2 ? 0.5f : PersonLaw.Chance(col, 45)) < Value(gilt[way], kind == 2 ? Ahead(TenthYear) : mid) ? 1 : 0, known = PersonLaw.Chance(col, 46) < Value(famous[way], mid) ? 1 : 0;
            Table[4 * Columns + col] = new Vector4(gold, known, way, mid);
        }

        // ---------------------------------------------------------------- walking them

        /// <summary>How far a road to a side leans toward the places that grow, metres at this far ahead and this high.</summary>
        public static float Leans(float lean, float ahead, float high) => lean * ahead * Mathf.SmoothStep(0, 1, (high - 0.15f) / 0.5f);

        /// <summary>The roads the walked life takes, the first being the broad one.</summary>
        readonly int[] taken = new int[Ways];

        int takes;

        /// <summary>Of each road from how far to how far ahead it is walked (y not beyond x: not at all).</summary>
        public readonly Vector4[] Walked = new Vector4[Ways];

        /// <summary>Where on its way the walker stops to choose, how far ahead; and which way it then goes (-1 to the left, 1 to the right, 0 straight on).</summary>
        public readonly float[] Stops = new float[Ways];

        public readonly float[] Goes = new float[Ways];

        /// <summary>To which side the other road leaves at each stop.</summary>
        public readonly float[] Sides = new float[Ways];

        public int StopCount { get; private set; }

        /// <summary>The road the walked life ends on.</summary>
        public int Ends { get; private set; }

        /// <summary>The road a life ends up on by its tenth year.</summary>
        public int RoadOf(int life)
        {
            int lane = lives.Lane[life * PersonLives.Knots + TenthYear];
            if (lane == PersonLives.Ended) return there[Sinks] ? Sinks : Main;
            return WayOf(lane);
        }

        /// <summary>Takes the way of one life: to the road it ends on, past the places to choose. Gives how far ahead it leads.</summary>
        public float Follow(int life, int forced = -1)
        {
            int end = forced >= 0 && there[forced] ? forced : RoadOf(life);
            takes = 0;
            Ends = end;
            for (int w = end; w >= 0; w = parent[w]) taken[takes++] = w;
            Array.Reverse(taken, 0, takes);
            float far = Far - 0.05f;
            // whoever does not live so long stops where the life does
            for (int y = 1; y < PersonLives.Years && forced < 0; y++)
            {
                if (!lives.Dead(life, y)) continue;
                far = Mathf.Clamp(PersonLaw.Ahead(y) - PersonLaw.Ahead(0), 0.2f, far);
                break;
            }

            for (int w = 0; w < Ways; w++) Walked[w] = default;
            for (int i = 0; i < takes; i++)
            {
                int w = taken[i];
                Walked[w] = new Vector4(i == 0 ? -1 : fork[w], i + 1 < takes ? fork[taken[i + 1]] : far, 0, 0);
            }

            StopCount = 0;
            for (int i = 0; i < takes; i++)
            {
                for (int c = 1; c < Ways; c++)
                {
                    bool away = i + 1 < takes && taken[i + 1] == c;
                    if (!there[c] || parent[c] != taken[i] || fork[c] > far - 0.05f) continue;
                    // it can choose only while it is still on this road
                    if (i + 1 < takes && !away && fork[c] > fork[taken[i + 1]]) continue;
                    // one place, three ways: it stops there once
                    if (StopCount > 0 && Mathf.Approximately(Stops[StopCount - 1], fork[c]))
                    {
                        if (away) (Sides[StopCount - 1], Goes[StopCount - 1]) = (Mathf.Sign(aside[c]), Mathf.Sign(aside[c]));
                        continue;
                    }

                    int at = StopCount++;
                    while (at > 0 && Stops[at - 1] > fork[c])
                    {
                        Stops[at] = Stops[at - 1];
                        Goes[at] = Goes[at - 1];
                        Sides[at] = Sides[at - 1];
                        at--;
                    }

                    Stops[at] = fork[c];
                    Sides[at] = Mathf.Sign(aside[c]);
                    Goes[at] = away ? Sides[at] : 0;
                }
            }

            return far;
        }

        /// <summary>The place on the walked way so far ahead, on top of its plates; and half the breadth of the road there.</summary>
        public Vector3 On(float ahead, float lean, out float half)
        {
            At(Main, ahead, out Vector3 at, out half);
            for (int i = 1; i < takes; i++)
            {
                int w = taken[i];
                if (ahead <= fork[w]) break;
                At(w, ahead, out Vector3 to, out float broad);
                float t = Mathf.SmoothStep(0, 1, (ahead - fork[w]) / 0.28f);
                at = Vector3.Lerp(at, to, t);
                half = Mathf.Lerp(half, broad, t);
            }

            return new Vector3(at.x + Leans(lean, ahead, at.y), at.y + 0.008f, at.z);
        }

        /// <summary>The road walked so far ahead.</summary>
        int Under(float ahead)
        {
            int w = Main;
            for (int i = 1; i < takes; i++)
            {
                if (ahead > fork[taken[i]] + 0.06f) w = taken[i];
            }

            return w;
        }

        /// <summary>The plate of the walked road that lies so far ahead, or -1.</summary>
        public int PlateAt(float ahead)
        {
            int w = Under(ahead), best = -1;
            float near = 9;
            for (int n = 0; n < Per; n++)
            {
                int col = w * Per + n;
                if (Table[3 * Columns + col].w < 0.5f) continue;
                float d = Mathf.Abs(Table[4 * Columns + col].w - ahead);
                if (d < near) (best, near) = (col, d);
            }

            return best;
        }

        /// <summary>Which of the words a road leads to: 0 more, 1 about as much, 2 less.</summary>
        public static int Word(int road) => road == Up || road == Steep ? 0 : road == Sinks ? 2 : 1;

        /// <summary>The far end of the road that words stand beside: 0 the one up, 1 the broad one, 2 the one that sinks, 3 the steep one; false when there is no such road.</summary>
        public bool Place(int what, float lean, out Vector3 at)
        {
            at = default;
            int w = what == 0 ? Up : what == 1 ? Main : what == 2 ? Sinks : Steep;
            if (lives == null || !there[w]) return false;
            At(w, Far, out at, out _);
            at.x += Leans(lean, at.z, at.y);
            return true;
        }

        /// <summary>Where the mind looks when it looks along a road: the two edges of it a little way past where it parts from the broad one.</summary>
        public void Looks(int w, float lean, out Vector3 left, out Vector3 right)
        {
            float ahead = w == Main || !there[w] ? 0.62f : fork[w] + 0.42f;
            // it falls along the first slabs, from the near one to as far as the road that is looked along has left the rest, and never
            // narrow: it is a fan that lies on them, not a beam that points
            At(Main, -0.05f, out Vector3 near, out float first);
            At(there[w] ? w : Main, ahead, out Vector3 far, out float half);
            near.x += Leans(lean, near.z, near.y);
            far.x += Leans(lean, far.z, far.y);
            left = near + new Vector3(-Mathf.Max(0.12f, 0.8f * first), 0.012f, 0);
            right = far + new Vector3(Mathf.Max(0.12f, 0.8f * half), 0.012f, 0);
        }

        /// <summary>So far ahead a road lies to the side of nothing: for whoever points at it.</summary>
        public bool There(int w) => there[w];

        public static float Leaves(int w) => fork[w];

        /// <summary>Half the breadth, height and near end of the first plate: the small plates from the hands grow into it.</summary>
        public Vector4 Hold => new Vector4(Table[Choices].w, Table[Choices].y, Table[Choices].z, 0);

        // ---------------------------------------------------------------- the slabs, made once

        /// <summary>What a vertex belongs to (PnRoad.shader): a plate of a road; a bar across; the light under the walker and behind the flying shard; that shard; a small plate between a palm and the road; the walker.</summary>
        const int Plate = 0, Bar = 1, Trail = 4, Halo = 5, Shard = 6, Palm = 7, Walker = 10;

        /// <summary>Small plates from each open hand to the first plate.</summary>
        public const int Palms = 3;

        sealed class Cut
        {
            public readonly List<Vector3> at = new List<Vector3>(), corner = new List<Vector3>(), turns = new List<Vector3>();

            /// <summary>Of the walker only: where a corner is at four moments of a stride.</summary>
            public readonly List<Vector3>[] stride = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            public readonly List<Vector4> what = new List<Vector4>(), shift = new List<Vector4>();
            public readonly List<int> index = new List<int>();

            /// <summary>One facet; turn: the sides (opposite to each corner) where the form turns. shift: how it is cut at its corners and set in at its bevel.</summary>
            public void Tri(Vector4 w, Vector3 a, Vector3 b, Vector3 c, Vector3 turn, Vector4 sa = default, Vector4 sb = default, Vector4 sc = default)
            {
                int n = at.Count;
                at.Add(a);
                at.Add(b);
                at.Add(c);
                shift.Add(sa);
                shift.Add(sb);
                shift.Add(sc);
                for (int i = 0; i < 3; i++)
                {
                    what.Add(w);
                    turns.Add(turn);
                    index.Add(n + i);
                    foreach (List<Vector3> key in stride) key.Add(default);
                }

                corner.Add(new Vector3(1, 0, 0));
                corner.Add(new Vector3(0, 1, 0));
                corner.Add(new Vector3(0, 0, 1));
            }

            public void Quad(Vector4 w, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ab, float bc, float cd, float da, Vector4 sa = default, Vector4 sb = default, Vector4 sc = default, Vector4 sd = default)
            {
                Tri(w, a, b, c, new Vector3(bc, 0, ab), sa, sb, sc);
                Tri(w, a, c, d, new Vector3(cd, da, 0), sa, sc, sd);
            }

            public Mesh Mesh(string name)
            {
                Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(at);
                m.SetUVs(0, what);
                m.SetUVs(1, corner);
                m.SetUVs(2, turns);
                m.SetUVs(3, shift);
                for (int i = 0; i < 4; i++) m.SetUVs(4 + i, stride[i]);
                m.SetTriangles(index, 0, false);
                m.bounds = new Bounds(new Vector3(0, 0.5f, 1.5f), new Vector3(12, 12, 12));
                m.UploadMeshData(true);
                return m;
            }
        }

        /// <summary>
        /// A slab: a level top of three large faces, its edges cut down at a slant, a thin body underneath. A vertex: x across (-1, 1), y along (0
        /// near, 1 far), z the level (0 top, 1 the outer edge below the slant, 2 the underside); and in shift how far it is cut off at a corner
        /// (across, along) and set in from the edge (across, along), each in the shader's own lengths.
        /// </summary>
        static void Slab(Cut cut, Vector4 w, bool under)
        {
            // eight corners round, the corners of a rectangle cut off
            float[] u = { -1, 1, 1, 1, 1, -1, -1, -1 }, v = { 0, 0, 0, 1, 1, 1, 1, 0 };
            float[] cu = { 1, -1, 0, 0, -1, 1, 0, 0 }, cv = { 0, 0, 1, -1, 0, 0, -1, 1 };
            Vector3 P(int i, int level) => new Vector3(u[i], v[i], level);
            Vector4 S(int i, float inset) => new Vector4(cu[i], cv[i], -u[i] * inset, (v[i] < 0.5f ? 1 : -1) * inset);

            // the long sides turn and are lit; the ends less, the lines on the top barely
            const float side = 1, end = 0.42f, line = 0;
            void Top(float own, int a, int b, int c, float ta, float tb, float tc) =>
                cut.Tri(new Vector4(w.x, w.y, own, w.w), P(a, 0), P(b, 0), P(c, 0), new Vector3(ta, tb, tc), S(a, 1), S(b, 1), S(c, 1));
            // two large faces, parted by one slanting line
            Top(0.22f, 7, 0, 1, end, line, side);
            Top(0.22f, 7, 1, 2, side, line, line);
            Top(0.22f, 7, 2, 3, side, 0.06f, line);
            Top(0.82f, 7, 3, 4, end, line, 0.06f);
            Top(0.82f, 7, 4, 5, end, line, line);
            Top(0.82f, 7, 5, 6, side, side, line);
            float[] lit = { end, side, side, side, end, side, side, side };
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                float e = lit[i];
                // the slanted edge, and below it the thin body, drawn in toward the middle
                cut.Quad(new Vector4(w.x, w.y, 0.5f, w.w), P(i, 0), P(j, 0), P(j, 1), P(i, 1), e * 0.8f, 0, e * 0.55f, 0, S(i, 1), S(j, 1), S(j, 0), S(i, 0));
                cut.Quad(new Vector4(w.x, w.y, 0.1f, w.w), P(i, 1), P(j, 1), P(j, 2), P(i, 2), 0, 0, e * 0.25f, 0, S(i, 0), S(j, 0), S(j, 1.6f), S(i, 1.6f));
            }

            if (!under) return;
            for (int i = 1; i < 7; i++) cut.Tri(new Vector4(w.x, w.y, 0.1f, w.w), P(0, 2), P(i, 2), P(i + 1, 2), Vector3.zero, S(0, 1.6f), S(i, 1.6f), S(i + 1, 1.6f));
        }

        /// <summary>
        /// Everything solid: the plates of every road there could be, the shard, the small plates at the palms, the bars across and the figure that
        /// walks. bodies: the file of the cut bodies (Tools/frontier/person_bodies.py), whose small walking one it is.
        /// </summary>
        public static Mesh Solid(bool phone, byte[] bodies)
        {
            Cut cut = new Cut();
            for (int col = 0; col < Columns; col++) Slab(cut, new Vector4(col, 0, 0, Plate), !phone);
            Slab(cut, new Vector4(0, 0, 0, Shard), !phone);
            for (int i = 0; i < 3; i++) Slab(cut, new Vector4(i, 0, 0, Bar), false);
            for (int i = 0; i < 2 * Palms; i++) Slab(cut, new Vector4(i, 0, 0, Palm), !phone);
            if (bodies != null) Figure(cut, bodies);
            return cut.Mesh("PersonRoads");
        }

        sealed class Head
        {
            public float[][] box;
            public Dictionary<string, Part> arrays;
        }

        sealed class Part
        {
            public int[] shape;
            public int at;
        }

        /// <summary>
        /// The same person small, cut as they are (net 4 of the file): standing, and at four moments of a stride, between which the shader
        /// glides. A vertex: metres of a figure one metre high; in what: the facet's tier, 1 on the head, a chance of its own.
        /// </summary>
        static void Figure(Cut cut, byte[] file)
        {
            int length = BitConverter.ToInt32(file, 0), start = 4 + length;
            Head head = JsonConvert.DeserializeObject<Head>(System.Text.Encoding.UTF8.GetString(file, 4, length));
            if (!head.arrays.TryGetValue("cutPos4", out Part p)) return;
            Part t = head.arrays["cutTri4"], f = head.arrays["cutFacet4"], r = head.arrays["cutRidge4"];
            Vector3 low = new Vector3(head.box[0][0], head.box[0][1], head.box[0][2]), size = (new Vector3(head.box[1][0], head.box[1][1], head.box[1][2]) - low) / 65535f;
            const float high = 1.75f;
            Vector3 Point(int key, int corner)
            {
                int a = start + p.at + 6 * (key * p.shape[1] + corner);
                return new Vector3(low.x + size.x * BitConverter.ToUInt16(file, a), low.y + size.y * BitConverter.ToUInt16(file, a + 2), low.z + size.z * BitConverter.ToUInt16(file, a + 4)) / high;
            }

            for (int i = 0; i < t.shape[0]; i++)
            {
                int what = file[start + f.at + 2 * i];
                Vector3 turn = new Vector3(file[start + r.at + 3 * i], file[start + r.at + 3 * i + 1], file[start + r.at + 3 * i + 2]) / 255f;
                Vector4 w = new Vector4(what & 3, (what & 4) != 0 ? 1 : 0, PersonLaw.Chance(i, 48), Walker);
                int n = cut.at.Count;
                int a = BitConverter.ToUInt16(file, start + t.at + 6 * i), b = BitConverter.ToUInt16(file, start + t.at + 6 * i + 2), c = BitConverter.ToUInt16(file, start + t.at + 6 * i + 4);
                cut.Tri(w, Point(0, a), Point(0, b), Point(0, c), turn);
                for (int key = 0; key < 4; key++)
                {
                    cut.stride[key][n] = Point(key + 1, a);
                    cut.stride[key][n + 1] = Point(key + 1, b);
                    cut.stride[key][n + 2] = Point(key + 1, c);
                }
            }
        }

        /// <summary>Everything that is only light: the way the shard has come, and the light under the walker.</summary>
        public static Mesh Light()
        {
            Cut cut = new Cut();
            // the way the shard has come, a fading line of light from the brow
            const int pieces = 6;
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = (i + 1f) / pieces;
                cut.Quad(new Vector4(0, 0, 0, Trail), new Vector3(-1, a, 0), new Vector3(1, a, 0), new Vector3(1, b, 0), new Vector3(-1, b, 0), 0, 0, 0, 0);
            }

            cut.Quad(new Vector4(0, 0, 0, Halo), new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1), 0, 0, 0, 0);
            return cut.Mesh("PersonRoadLight");
        }
    }
}
