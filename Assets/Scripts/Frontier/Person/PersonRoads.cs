using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The years ahead of one person as roads: every lane of their lives (<see cref="PersonLives.Lane"/>) is a road from year to year, every
    /// change of lane with at least 2 of 100 lives a narrower one that crosses. A road is as broad as the share of the lives that go there; up is
    /// money (one metre: ten times as much, level with the start: as much as today); ahead lie the years; to the side is only room, the higher
    /// lanes toward the left. The plates themselves are made once and placed by PnRoad.shader from the small table written here. One road at a
    /// time is walked, chosen as often as it is likely. All places are metres from the start plate between the hands.
    /// </summary>
    public sealed class PersonRoads
    {
        public const int Intervals = PersonLives.Knots - 1, From = PersonLives.Lanes - 1, Slots = Intervals * From * PersonLives.Lanes, Rows = 3;

        /// <summary>All lives together, the narrowest road, and how thick a plate is.</summary>
        public const float Breadth = 0.62f, Narrowest = 0.025f, Thick = 0.016f;

        /// <summary>How steeply a crossing road climbs or falls at most, metres a metre, where there is room.</summary>
        const float Steepest = 0.75f;

        /// <summary>Lives a road needs to be drawn: a lane, and a change of lane.</summary>
        const int LeastStay = 4, LeastCross = 16;

        /// <summary>Where the start plate lies, metres from where they stand.</summary>
        public static readonly Vector3 Start = new Vector3(0, 0.02f, 0.55f);

        /// <summary>Lanes spread like a hand of cards: to the right of the start at each lane, and how far the fan has opened at each knot.</summary>
        static readonly float[] Side = { 0.44f, 0.30f, 0.04f, -0.12f, -0.22f, -0.32f }, Fan = { 0, 0.55f, 0.78f, 0.90f, 1.0f, 1.07f, 1.13f, 1.21f, 1.30f };

        /// <summary>
        /// Where a road may fork: after the first year, between the third and fifth, and between the tenth and fourteenth.
        /// Whoever changes lane in a year between goes over at the next fork: a ramp for every year would stand as close as the strings of a harp.
        /// </summary>
        static readonly bool[] Forks = { true, false, false, true, false, false, true, false };

        /// <summary>Lives that cross from a lane to another in each interval, gathered at the forks.</summary>
        readonly int[] goes = new int[Intervals * From * From];

        public static int Slot(int k, int a, int b) => (k * From + a) * PersonLives.Lanes + b;

        /// <summary>Metres ahead of the start at which a knot lies.</summary>
        public static float Ahead(int k) => PersonLaw.Ahead(PersonLives.KnotYear[k]) - PersonLaw.Ahead(0);

        /// <summary>The last knot: the twentieth year.</summary>
        public static float Far => Ahead(Intervals);

        /// <summary>The table the shader reads, a column for each slot: from and to (x, y); breadth, kind (1 stays, 2 crosses, 3 ends), gold at both ends; widely known at both ends, ahead at both ends.</summary>
        public readonly Vector4[] Table = new Vector4[Slots * Rows];

        /// <summary>The road that is walked now, one slot for each interval, -1 beyond its end.</summary>
        public readonly float[] Path = new float[Intervals];

        readonly Vector3[] node = new Vector3[PersonLives.Knots * PersonLives.Lanes];
        readonly float[] wide = new float[Slots], total = new float[PersonLives.Knots * PersonLives.Lanes];
        readonly bool[] drawn = new bool[Slots];
        PersonLives lives;

        /// <summary>The cut bars across the roads at 5, 10 and 20 years: from where to where across, and how far ahead.</summary>
        public readonly Vector4[] Bars = new Vector4[3];

        static readonly int[] barKnot = { 4, TenthYear, 8 };

        /// <summary>The knot of the tenth year, at whose plates the words stand.</summary>
        const int TenthYear = 6;

        /// <summary>The slots that had a road before these: they are drawn until the new ones have taken over.</summary>
        readonly bool[] was = new bool[Slots];

        /// <summary>Lays the roads of these lives into the table.</summary>
        public void Lay(PersonLives of)
        {
            for (int s = 0; s < Slots; s++) was[s] = wide[s] > 0;
            lives = of;
            const int lanes = PersonLives.Lanes;
            for (int k = 0; k < PersonLives.Knots; k++)
            {
                for (int a = 0; a < From; a++)
                {
                    int at = k * lanes + a;
                    // where nobody is, the lane lies where it parts from the next: only an edge of a road passes there
                    float high = of.Count[at] > 0 ? of.Mid[at] : a == 0 ? -0.7f : a == 1 ? -0.3f : a == 2 ? 0 : a == 3 ? 0.45f : a == 4 ? 0.95f : 1.6f;
                    node[at] = new Vector3(Fan[k] * Side[a], Mathf.Clamp(high, -0.85f, 1.75f), Ahead(k));
                }
            }

            // the middle of a few lives jumps from year to year: a road runs through it evenly
            for (int a = 0; a < From; a++)
            {
                float before = node[a].y;
                for (int k = 1; k < PersonLives.Knots; k++)
                {
                    float here = node[k * lanes + a].y, next = node[Mathf.Min(k + 1, Intervals) * lanes + a].y;
                    node[k * lanes + a].y = 0.25f * before + 0.5f * here + 0.25f * next;
                    before = here;
                }
            }

            Array.Clear(goes, 0, goes.Length);
            for (int a = 0; a < From; a++)
            {
                for (int b = 0; b < From; b++)
                {
                    for (int k = 0, held = 0; k < Intervals; k++)
                    {
                        held += of.Flow[(k * lanes + a) * lanes + b];
                        if (!Forks[k]) continue;
                        goes[(k * From + a) * From + b] = held;
                        held = 0;
                    }
                }
            }

            Array.Clear(drawn, 0, Slots);
            for (int k = 0; k < Intervals; k++)
            {
                for (int a = 0; a < From; a++)
                {
                    for (int b = 0; b < From; b++) drawn[Slot(k, a, b)] = a == b ? of.Flow[(k * lanes + a) * lanes + b] >= LeastStay : goes[(k * From + a) * From + b] >= LeastCross;
                    drawn[Slot(k, a, PersonLives.Ended)] = of.Flow[(k * lanes + a) * lanes + PersonLives.Ended] >= LeastCross;
                }
            }

            // no road begins in the air: whoever leads on, or many are at, has a way there; from the far end back, so that a whole chain is made
            for (int k = Intervals; k >= 1; k--)
            {
                for (int b = 0; b < From; b++)
                {
                    bool wants = of.Count[k * lanes + b] >= LeastCross;
                    if (k < Intervals)
                    {
                        for (int c = 0; c < lanes; c++) wants |= drawn[Slot(k, b, c)];
                    }

                    if (!wants) continue;
                    bool comes = false;
                    int best = -1, most = 0;
                    for (int a = 0; a < From; a++)
                    {
                        comes |= drawn[Slot(k - 1, a, b)];
                        int n = of.Flow[((k - 1) * lanes + a) * lanes + b];
                        if (n > most) (best, most) = (a, n);
                    }

                    if (!comes && best >= 0) drawn[Slot(k - 1, best, b)] = true;
                }
            }

            Array.Clear(Table, 0, Table.Length);
            Array.Clear(wide, 0, Slots);
            Array.Clear(total, 0, total.Length);
            for (int k = 0; k < Intervals; k++)
            {
                for (int a = 0; a < From; a++)
                {
                    for (int b = 0; b < lanes; b++)
                    {
                        int s = Slot(k, a, b);
                        if (!drawn[s]) continue;
                        int n = a != b && b != PersonLives.Ended ? Mathf.Max(goes[(k * From + a) * From + b], of.Flow[(k * lanes + a) * lanes + b]) : of.Flow[(k * lanes + a) * lanes + b];
                        wide[s] = Mathf.Max(Narrowest, Breadth * n / PersonLives.Lives);
                    }
                }
            }

            for (int k = 0; k < Intervals; k++)
            {
                // those who leave a lane stand side by side on it, the ones who go up on the left; and so they arrive
                for (int a = 0; a < From; a++)
                {
                    float all = 0;
                    for (int b = 0; b < From; b++) all += wide[Slot(k, a, b)];
                    total[k * lanes + a] = all;
                    float x = -all / 2;
                    for (int b = From - 1; b >= 0; b--)
                    {
                        int s = Slot(k, a, b);
                        if (wide[s] <= 0) continue;
                        Table[s] = new Vector4(node[k * lanes + a].x + x + wide[s] / 2, node[k * lanes + a].y, 0, 0);
                        x += wide[s];
                    }

                    // whoever is gone steps off at the outer edge, down, and stops
                    int e = Slot(k, a, PersonLives.Ended);
                    if (wide[e] > 0)
                    {
                        float from = node[k * lanes + a].x + all / 2;
                        Table[e] = new Vector4(from - wide[e] / 2, node[k * lanes + a].y, from + 0.05f, node[k * lanes + a].y - 0.20f);
                    }
                }

                for (int b = 0; b < From; b++)
                {
                    float all = 0;
                    for (int a = 0; a < From; a++) all += wide[Slot(k, a, b)];
                    if (k == Intervals - 1) total[(k + 1) * lanes + b] = all;
                    float x = -all / 2;
                    for (int a = From - 1; a >= 0; a--)
                    {
                        int s = Slot(k, a, b);
                        if (wide[s] <= 0) continue;
                        Table[s].z = node[(k + 1) * lanes + b].x + x + wide[s] / 2;
                        Table[s].w = node[(k + 1) * lanes + b].y;
                        x += wide[s];
                    }
                }

                for (int a = 0; a < From; a++)
                {
                    for (int b = 0; b < lanes; b++)
                    {
                        int s = Slot(k, a, b), from = k * lanes + a, to = b == PersonLives.Ended ? from : (k + 1) * lanes + b;
                        if (wide[s] <= 0) continue;
                        float z0 = Ahead(k), z1 = Ahead(k + 1);
                        if (b == PersonLives.Ended) z1 = z0 + Mathf.Max(0.12f, 0.8f * (z1 - z0));
                        Table[Slots + s] = new Vector4(wide[s], b == PersonLives.Ended ? 3 : a == b ? 1 : 2, Part(of.Gilt, of.Count, from), Part(of.Gilt, of.Count, to));
                        Table[2 * Slots + s] = new Vector4(Part(of.Famous, of.Count, from), Part(of.Famous, of.Count, to), z0, z1);
                    }
                }
            }

            // a road that crosses would stand like a wall where the years lie close: it leaves its lane earlier and arrives in the other later
            for (int k = 0; k < Intervals; k++)
            {
                for (int a = 0; a < From; a++)
                {
                    for (int b = 0; b < From; b++)
                    {
                        int s = Slot(k, a, b);
                        if (a == b || wide[s] <= 0) continue;
                        Vector4 way = Table[s];
                        float z0 = Ahead(k), z1 = Ahead(k + 1), more = Mathf.Abs(way.w - way.y) / Steepest - (z1 - z0);
                        if (more <= 0) continue;
                        // half to each side, but never further than the lane leads there
                        float early = Mathf.Min(0.6f * more, z0 - Leads(a, k, -1)), late = Mathf.Min(more - early, Leads(b, k + 1, 1) - z1);
                        if (early > 0)
                        {
                            Vector2 on = LaneAt(a, z0 - early), end = LaneAt(a, z0);
                            way.x += on.x - end.x;
                            way.y += on.y - end.y;
                        }

                        if (late > 0)
                        {
                            Vector2 on = LaneAt(b, z1 + late), begin = LaneAt(b, z1);
                            way.z += on.x - begin.x;
                            way.w += on.y - begin.y;
                        }

                        Table[s] = way;
                        Table[2 * Slots + s].z = z0 - Mathf.Max(0, early);
                        Table[2 * Slots + s].w = z1 + Mathf.Max(0, late);
                    }
                }
            }

            for (int i = 0; i < 3; i++)
            {
                int k = barKnot[i];
                float low = 0, high = 0;
                for (int a = 0; a < From; a++)
                {
                    float half = total[k * lanes + a] / 2;
                    if (half <= 0) continue;
                    low = Mathf.Min(low, node[k * lanes + a].x - half);
                    high = Mathf.Max(high, node[k * lanes + a].x + half);
                }

                Bars[i] = new Vector4(low - 0.02f, high + 0.15f, Ahead(k), 1);
            }
        }

        /// <summary>The place of a road so far ahead, to the side and up.</summary>
        Vector2 Along(int s, float ahead)
        {
            Vector4 way = Table[s];
            float z0 = Table[2 * Slots + s].z, z1 = Table[2 * Slots + s].w, t = Mathf.Clamp01((ahead - z0) / Mathf.Max(1e-4f, z1 - z0)), e = t * t * (3 - 2 * t);
            return new Vector2(Mathf.Lerp(way.x, way.z, e), Mathf.Lerp(way.y, way.w, e));
        }

        /// <summary>How far a lane's own road leads from a knot, back (-1) or on (1), at most two intervals and not quite to the end of the last.</summary>
        float Leads(int a, int knot, int way)
        {
            float to = Ahead(knot);
            for (int i = 0; i < 2; i++)
            {
                int k = way < 0 ? knot - 1 - i : knot + i;
                if (k < 0 || k >= Intervals || wide[Slot(k, a, a)] <= 0) break;
                to = Mathf.Lerp(to, Ahead(way < 0 ? k : k + 1), i == 0 ? 0.95f : 0.7f);
            }

            return to;
        }

        /// <summary>The place of a lane's own road so far ahead.</summary>
        Vector2 LaneAt(int a, float ahead)
        {
            int k = 0;
            while (k < Intervals - 1 && ahead > Ahead(k + 1)) k++;
            // at a knot the road on either side will do
            if (wide[Slot(k, a, a)] <= 0 && k < Intervals - 1) k++;
            if (wide[Slot(k, a, a)] <= 0 && k > 1) k -= 2;
            return wide[Slot(k, a, a)] > 0 ? Along(Slot(k, a, a), ahead) : Vector2.zero;
        }

        static float Part(int[] some, int[] of, int at) => of[at] > 0 ? (float)some[at] / of[at] : 0;

        // ---------------------------------------------------------------- walking them

        /// <summary>How far a road to a side leans toward the places that grow, metres at this far ahead and this high.</summary>
        public static float Leans(float lean, float ahead, float high) => lean * ahead * Mathf.SmoothStep(0, 1, (high - 0.15f) / 0.5f);

        /// <summary>The road of one life: from lane to lane as it goes, on the roads that are drawn. Gives how far ahead it leads.</summary>
        public float Follow(int life)
        {
            const int lanes = PersonLives.Lanes;
            for (int k = 0; k < Intervals; k++) Path[k] = -1;
            float far = 0;
            int a = lives.Lane[life * PersonLives.Knots];
            for (int k = 0; k < Intervals && a != PersonLives.Ended; k++)
            {
                // whoever changed lane between two forks goes over at this one
                int b = lives.Lane[life * PersonLives.Knots + k + 1];
                if (wide[Slot(k, a, b)] <= 0) b = a;
                if (wide[Slot(k, a, b)] <= 0)
                {
                    float most = 0;
                    for (int c = 0; c < lanes; c++)
                    {
                        if (wide[Slot(k, a, c)] > most) (b, most) = (c, wide[Slot(k, a, c)]);
                    }

                    if (most <= 0) break;
                }

                int s = Slot(k, a, b);
                Path[k] = s;
                far = Table[2 * Slots + s].w;
                a = b;
            }

            return far;
        }

        /// <summary>The place on the road that is walked, so far ahead: on top of its plates. The way from one road onto the next is rounded off.</summary>
        public Vector3 On(float ahead, float lean, out float broad)
        {
            Vector2 sum = Vector2.zero;
            for (int i = -2; i <= 2; i++) sum += Walked(Mathf.Max(0, ahead + 0.045f * i), out _);
            sum /= 5;
            Walked(ahead, out broad);
            return new Vector3(sum.x + Leans(lean, ahead, sum.y), sum.y + 0.006f, ahead);
        }

        /// <summary>The walked road so far ahead, to the side and up: a crossing where one leads there, the last one that began; else the lane.</summary>
        Vector2 Walked(float ahead, out float broad)
        {
            int k = 0;
            while (k < Intervals - 1 && Path[k + 1] >= 0 && ahead >= Ahead(k + 1)) k++;
            int s = (int)Path[k];
            broad = 0;
            if (s < 0) return Vector2.zero;
            // between two crossings the lane is the one the first leads to, whatever the knot says
            for (int j = 0; j < Intervals; j++)
            {
                int c = (int)Path[j];
                if (c >= 0 && Crosses(c) && ahead >= Table[2 * Slots + c].z && ahead < Table[2 * Slots + c].w) s = c;
            }

            broad = Table[Slots + s].x;
            return Along(s, ahead);
        }

        bool Crosses(int s) => Table[Slots + s].y == 2;

        /// <summary>Which of the words a life's road leads to in its tenth year: 0 more, 1 about as much, 2 less, 3 no longer alive.</summary>
        public int Class(int life)
        {
            int a = lives.Lane[life * PersonLives.Knots + TenthYear];
            if (a == PersonLives.Ended) return lives.Gone > 0 && lives.Dead(life, 10) ? 3 : 2;
            return a >= 3 ? 0 : a == 2 ? 1 : 2;
        }

        /// <summary>Where the broadest road of a class is in the tenth year; false when there is none.</summary>
        public bool Place(int what, float lean, out Vector3 at)
        {
            at = default;
            int lo = what == 0 ? 3 : what == 1 ? 2 : 0, hi = what == 0 ? 5 : what == 1 ? 2 : 1, best = -1;
            if (lives == null || what > 2) return false;
            for (int a = lo; a <= hi; a++)
            {
                int i = TenthYear * PersonLives.Lanes + a;
                if (total[i] > 0 && (best < 0 || lives.Count[i] > lives.Count[best])) best = i;
            }

            if (best < 0) return false;
            at = node[best];
            at.x += Leans(lean, at.z, at.y);
            return true;
        }

        // ---------------------------------------------------------------- the plates, made once

        /// <summary>What a vertex belongs to (PnRoad.shader): plates of a road; the bars across; the start plate; struts from the hands; the beam from the mind; the light under the walker; from 10 on the parts of the walker.</summary>
        const int Plate = 0, Bar = 1, First = 2, Strut = 3, Beam = 4, Halo = 5, Walker = 10;

        sealed class Cut
        {
            public readonly List<Vector3> at = new List<Vector3>();
            public readonly List<Vector4> what = new List<Vector4>();
            public readonly List<Vector3> corner = new List<Vector3>(), turns = new List<Vector3>();
            public readonly List<int> index = new List<int>();

            /// <summary>One facet; turns: the sides (opposite to each corner) where the form turns.</summary>
            public void Tri(Vector4 w, Vector3 a, Vector3 b, Vector3 c, float ta, float tb, float tc)
            {
                int n = at.Count;
                at.Add(a);
                at.Add(b);
                at.Add(c);
                for (int i = 0; i < 3; i++)
                {
                    what.Add(w);
                    turns.Add(new Vector3(ta, tb, tc));
                    index.Add(n + i);
                }

                corner.Add(new Vector3(1, 0, 0));
                corner.Add(new Vector3(0, 1, 0));
                corner.Add(new Vector3(0, 0, 1));
            }

            /// <summary>Four corners in a row, two triangles; turns: the sides ab, bc, cd, da.</summary>
            public void Quad(Vector4 w, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ab, float bc, float cd, float da)
            {
                Tri(w, a, b, c, bc, 0, ab);
                Tri(w, a, c, d, cd, da, 0);
            }

            public Mesh Mesh(string name, bool trimmed)
            {
                Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(at);
                m.SetUVs(0, what);
                m.SetUVs(1, corner);
                m.SetUVs(2, turns);
                m.SetTriangles(index, 0, false);
                m.bounds = new Bounds(new Vector3(0, 0.5f, 1.5f), new Vector3(12, 12, 12));
                // what is trimmed again and again stays readable
                m.UploadMeshData(!trimmed);
                return m;
            }
        }

        /// <summary>
        /// A closed cut slab pointed toward the years, with a notch behind: x across and z along as parts of the half breadth and length, y 0 on
        /// top, 1 on the ridge, -1 below. A long side is where a road turns, so it is lit; the ends only faintly.
        /// </summary>
        static void Slab(Cut cut, Vector4 w, bool whole)
        {
            Vector3 a = new Vector3(-1, 0, -1), b = new Vector3(0, 1, -0.50f), c = new Vector3(1, 0, -1), d = new Vector3(1, 0, 0.50f), e = new Vector3(0, 1, 1), f = new Vector3(-1, 0, 0.50f);
            const float end = 0.45f, side = 1;
            // four facets on top, two to each side of the ridge
            // the quarter tells the shader which side of the ridge a facet lies on
            Vector4 left = w + new Vector4(0, 0, 0, 0.25f), right = w - new Vector4(0, 0, 0, 0.25f);
            cut.Tri(left, a, b, f, 0.1f, side, end);
            cut.Tri(left, b, e, f, end, 0.1f, 0.1f);
            cut.Tri(right, b, c, d, side, 0.1f, end);
            cut.Tri(right, b, d, e, end, 0.1f, 0.1f);
            Vector3[] round = { a, b, c, d, e, f };
            float[] lit = { end, end, side, end, end, side };
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = round[i], q = round[(i + 1) % 6], under = new Vector3(p.x, -1, p.z), next = new Vector3(q.x, -1, q.z);
                cut.Quad(w, p, q, next, under, lit[i] * 0.55f, 0, 0, 0);
            }

            if (!whole) return;
            Vector3 Low(Vector3 p) => new Vector3(p.x, -1, p.z);
            cut.Tri(w, Low(a), Low(f), Low(b), 0, 0, 0);
            cut.Tri(w, Low(b), Low(f), Low(e), 0, 0, 0);
            cut.Tri(w, Low(b), Low(d), Low(c), 0, 0, 0);
            cut.Tri(w, Low(b), Low(e), Low(d), 0, 0, 0);
        }

        // where in all the triangles those of each slot lie, and from where those begin that are always drawn
        static int[] all, drawnOf;
        static readonly int[] begins = new int[Slots], ends = new int[Slots];
        static int always;

        /// <summary>Draws of all the plates only those of the roads that are there now or were a moment ago: a tenth of them.</summary>
        public void Trim(Mesh m)
        {
            int n = 0;
            for (int s = 0; s < Slots; s++)
            {
                if (wide[s] <= 0 && !was[s]) continue;
                Array.Copy(all, begins[s], drawnOf, n, ends[s] - begins[s]);
                n += ends[s] - begins[s];
            }

            Array.Copy(all, always, drawnOf, n, all.Length - always);
            n += all.Length - always;
            m.SetIndices(drawnOf, 0, n, MeshTopology.Triangles, 0, false);
        }

        /// <summary>Everything solid: the plates of every road there could be, the start plate, the bars across and the figure that walks.</summary>
        public static Mesh Solid(bool phone)
        {
            Cut cut = new Cut();
            Array.Clear(begins, 0, Slots);
            Array.Clear(ends, 0, Slots);
            for (int k = 0; k < Intervals; k++)
            {
                for (int a = 0; a < From; a++)
                {
                    // everybody begins in one lane
                    if (k == 0 && a != 2) continue;
                    for (int b = 0; b < PersonLives.Lanes; b++)
                    {
                        int most = b == PersonLives.Ended ? 3 : k == 0 ? (phone ? 8 : 12) : a == b ? 3 : Mathf.Min(phone ? 10 : 18, 6 + 4 * Mathf.Abs(a - b));
                        begins[Slot(k, a, b)] = cut.index.Count;
                        for (int i = 0; i < most; i++) Slab(cut, new Vector4(Slot(k, a, b), i, most, Plate), !phone);
                        ends[Slot(k, a, b)] = cut.index.Count;
                    }
                }
            }

            always = cut.index.Count;
            Slab(cut, new Vector4(0, 0, 1, First), !phone);
            for (int i = 0; i < 3; i++) Slab(cut, new Vector4(i, 0, 1, Bar), !phone);
            Figure(cut);
            all = cut.index.ToArray();
            drawnOf = new int[all.Length];
            return cut.Mesh("PersonRoads", true);
        }

        /// <summary>A prism of a few flat sides between two rings, closed at both ends.</summary>
        static void Prism(Cut cut, int part, int sides, float turned, float y0, Vector2 r0, float y1, Vector2 r1)
        {
            Vector4 w = new Vector4(0, 0, 1, Walker + part);
            for (int i = 0; i < sides; i++)
            {
                float a = (i + turned) * Mathf.PI * 2 / sides, b = (i + 1 + turned) * Mathf.PI * 2 / sides;
                Vector3 p = new Vector3(Mathf.Sin(a) * r0.x, y0, Mathf.Cos(a) * r0.y), q = new Vector3(Mathf.Sin(b) * r0.x, y0, Mathf.Cos(b) * r0.y);
                Vector3 s = new Vector3(Mathf.Sin(b) * r1.x, y1, Mathf.Cos(b) * r1.y), t = new Vector3(Mathf.Sin(a) * r1.x, y1, Mathf.Cos(a) * r1.y);
                cut.Quad(w, p, q, s, t, 0.4f, 0.1f, 0.6f, 0.1f);
                cut.Tri(w, new Vector3(0, y0, 0), q, p, 0, 0, 0);
                cut.Tri(w, new Vector3(0, y1, 0), t, s, 0, 0, 0);
            }
        }

        /// <summary>The same person small: legs of matter, a body of life, a head of mind. Metres at a height of one; each part turns about its own joint.</summary>
        static void Figure(Cut cut)
        {
            // 0 body, 1 head, 2 and 3 the legs, 4 and 5 the arms
            Prism(cut, 0, 6, 0, 0.46f, new Vector2(0.085f, 0.060f), 0.60f, new Vector2(0.075f, 0.052f));
            Prism(cut, 0, 6, 0, 0.60f, new Vector2(0.075f, 0.052f), 0.81f, new Vector2(0.130f, 0.072f));
            Prism(cut, 1, 6, 0.5f, 0.825f, new Vector2(0.042f, 0.042f), 0.895f, new Vector2(0.078f, 0.084f));
            Prism(cut, 1, 6, 0.5f, 0.895f, new Vector2(0.078f, 0.084f), 1.0f, new Vector2(0.030f, 0.036f));
            for (int side = 0; side < 2; side++)
            {
                Prism(cut, 2 + side, 5, 0.5f, -0.47f, new Vector2(0.026f, 0.032f), -0.23f, new Vector2(0.040f, 0.042f));
                Prism(cut, 2 + side, 5, 0.5f, -0.23f, new Vector2(0.040f, 0.042f), 0.02f, new Vector2(0.056f, 0.058f));
                Prism(cut, 4 + side, 4, 0.5f, -0.34f, new Vector2(0.022f, 0.022f), 0.01f, new Vector2(0.038f, 0.038f));
            }
        }

        /// <summary>Everything that is only light: the struts from the palms to the start plate, the beam from the mind, the light under the walker.</summary>
        public static Mesh Light()
        {
            Cut cut = new Cut();
            const int pieces = 7;
            for (int strut = 0; strut < 6; strut++)
            {
                for (int i = 0; i < pieces; i++)
                {
                    float a = i / (float)pieces, b = (i + 0.86f) / pieces;
                    cut.Quad(new Vector4(strut, i, pieces, Strut), new Vector3(-1, a, 0), new Vector3(1, a, 0), new Vector3(1, b, 0), new Vector3(-1, b, 0), 0, 0, 0, 0);
                }
            }

            // four faces from the head (y 1) to the corners of a stretch of road (y 0)
            Vector3[] round = { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) };
            for (int i = 0; i < 4; i++) cut.Tri(new Vector4(i, 0, 1, Beam), new Vector3(0, 1, 0), round[i], round[(i + 1) % 4], 0, 1, 1);
            cut.Quad(new Vector4(0, 0, 1, Halo), round[0], round[1], round[2], round[3], 0, 0, 0, 0);
            return cut.Mesh("PersonRoadLight", false);
        }
    }
}
