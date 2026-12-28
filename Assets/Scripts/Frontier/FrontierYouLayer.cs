using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What the viewer says of themselves: four numbers anyone knows, and what follows from them until they say otherwise. Stays on this
    /// computer; nothing is saved. Main thread.
    /// </summary>
    public static class FrontierYou
    {
        public static int Zone = -1;
        public static float Age = 35;

        /// <summary>Dollars owned less owed, and people who follow them.</summary>
        public static double Wealth = 40000, Followers = 300;

        /// <summary>Dollars a year before taxes, the share of take-home pay that stays, and the share of the rest that answers a fear; null until given.</summary>
        public static double? Income, Stays, Fear;

        /// <summary>Temper, 0 to 1.</summary>
        public static float Ahead = 0.5f, Bold = 0.35f, Guard = 0.4f;

        /// <summary>The way up they look at.</summary>
        public static Way Way;

        /// <summary>Raised by every change.</summary>
        public static int Version { get; private set; }

        public static void Touch() => Version++;

        internal static void Reset()
        {
            Zone = -1;
            Age = 35;
            Wealth = 40000;
            Followers = 300;
            Income = Stays = Fear = null;
            Ahead = 0.5f;
            Bold = 0.35f;
            Guard = 0.4f;
            Way = Way.None;
            Version++;
        }

        /// <summary>
        /// Amounts of money in a land against the United States, where the rates were measured. Incomes per person are in dollars that buy the same
        /// everywhere; things cost less in poorer lands, so an amount shrinks a little faster than the income (assumed).
        /// </summary>
        public static double Scale(FrontierLand land, int zone) =>
            Math.Pow(land.Zones[zone].gdpPerPerson / land.Zones[land.ZoneOf("USA")].gdpPerPerson, 1.25);

        /// <summary>The share of a zone's people who own less than an amount, today.</summary>
        public static double Above(FrontierLand land, int zone, double dollars, float year) => 1 - Math.Pow(10, -Rank(land, zone, dollars, year));

        /// <summary>The rank an amount has in a year (<see cref="FrontierLand.RankOf"/> for any year).</summary>
        public static float Rank(FrontierLand land, int zone, double dollars, float year)
        {
            double scale = land.Income(zone, year);
            float lo = 0, hi = FrontierLand.RankEnd;
            for (int i = 0; i < 24; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (land.WealthAt(zone, mid, scale) < dollars) lo = mid;
                else hi = mid;
            }

            return lo;
        }

        /// <summary>The share of the world's grown people who own less.</summary>
        public static double AboveWorld(FrontierLand land, double dollars, float year)
        {
            double all = 0, less = 0;
            foreach (FrontierLand.ZoneFacts z in land.Zones)
            {
                all += z.adults;
                less += z.adults * Above(land, z.Index, dollars, year);
            }

            return less / all;
        }

        /// <summary>What someone of this age who owns this much earns, as a rule (the people of the ground follow the same: <see cref="FrontierPerson"/>).</summary>
        public static double UsualIncome(FrontierLand land)
        {
            double us = 0.62 * land.Zones[land.ZoneOf("USA")].gdpPerPerson;
            float above = Mathf.Clamp((float)Above(land, Zone, Wealth, FrontierState.Today), 0.02f, 0.98f);
            double pay = us * Math.Exp(0.72 * 0.55 * FrontierPerson.Normal(above)) * Mathf.Lerp(0.45f, 1, Mathf.InverseLerp(17, 30, Age));
            return (Age >= 66 ? 0.5 * pay : pay) * Scale(land, Zone);
        }

        public static double IncomeOr(FrontierLand land) => Income ?? UsualIncome(land);

        /// <summary>The share of what is spent that answers a fear: what they said, or what is usual for the income.</summary>
        public static double FearOr(FrontierLand land, LifeRates rates) => Fear ?? rates.FearShare(IncomeOr(land) / Scale(land, Zone));

        /// <summary>The share of take-home pay that stays: what they said, or what is usual for the income and the temper.</summary>
        public static double StaysOr(FrontierLand land, LifeRates rates) =>
            Stays ?? FrontierLife.StaysFor(rates, IncomeOr(land) / Scale(land, Zone), Ahead, Bold, Guard);

        /// <summary>Where their lives start.</summary>
        public static LifeStart Start(FrontierLand land, LifeRates rates)
        {
            double scale = Scale(land, Zone), income = IncomeOr(land), stays = StaysOr(land, rates);
            double usual = rates.FearShare(income / scale) * (1 - FrontierLife.StaysFor(rates, income / scale, Ahead, Bold, Guard));
            return new LifeStart
            {
                Age = Age, Wealth = Wealth, Followers = Followers, Income = income, Ahead = Ahead, Bold = Bold, Guard = Guard, Way = Way, Scale = scale,
                Stays = stays, Bare = Fear == null ? 0 : Math.Max(0, 1 - Fear.Value * (1 - stays) / usual),
                Move = rates.move.TryGetValue(land.Zones[Zone].id, out double m) ? m * rates.One("moveLow") : 1
            };
        }
    }

    /// <summary>
    /// The face of a land that rises from open water to the high ground, seen from the south as the camera looks: where the viewer stands, and
    /// where their lives spread. Along it a place is a lane (-1 to 1, west to east) and a rank. The ground's own place is the first from the
    /// shore on that reaches the rank; over its folds lies a veil, smooth and never behind them, on which paths can be followed with the eye.
    /// Nothing in front hides either, in any year.
    /// </summary>
    sealed class FrontierFace
    {
        const int Lanes = 65, Levels = 69;
        const float Level = 0.05f;

        public readonly int Tile;

        /// <summary>Its middle and half its width, in the tile's u.</summary>
        public readonly float Middle, Half;

        readonly Vector2[] at = new Vector2[Lanes * Levels];
        readonly float[] west = new float[Lanes];
        Vector2[] veil;

        /// <summary>Where the viewer stands across it (from its middle): their past to the left, what can come to the right.</summary>
        public float Home { get; private set; }

        FrontierFace(int tile, float middle, float half)
        {
            Tile = tile;
            Middle = middle;
            Half = half;
            Home = -0.40f * half;
        }

        /// <summary>
        /// The best face of a zone, by the stored ranks alone (any thread): much of its width climbs far within a short walk of the shore,
        /// evenly, near the middle of the land.
        /// </summary>
        public static FrontierFace Choose(FrontierLand land, int zone)
        {
            const int levels = 53, stride = 4;
            int n = land.Size;
            float best = float.NegativeInfinity;
            FrontierFace face = null;
            float[] first = new float[n * levels], mean = new float[levels];
            foreach (int tile in land.Zones[zone].Tiles)
            {
                float half = land.Tiles[tile].half, cell = 2 * half / n;
                int o = tile * n * n;
                for (int x = 0; x < n; x++)
                {
                    int k = 0;
                    for (int y = 0; y < n && k < levels; y++)
                    {
                        Vector2 f = land.Field[o + y * n + x];
                        if (f.y < 0.012f) continue;
                        while (k < levels && f.x >= k * Level) first[x * levels + k++] = y * cell;
                    }

                    for (; k < levels; k++) first[x * levels + k] = float.NaN;
                }

                int w = Mathf.Max(4, Mathf.RoundToInt(Mathf.Min(0.16f, 0.30f * half) / cell));
                for (int x = w + 2; x < n - w - 2; x += stride)
                {
                    float shore = 0;
                    int shores = 0;
                    for (int i = x - w; i <= x + w; i += 2)
                    {
                        if (float.IsNaN(first[i * levels])) continue;
                        shore += first[i * levels];
                        shores++;
                    }

                    if (shores < w / 2) continue;
                    shore /= shores;
                    float score = 0;
                    int reached = 0;
                    for (int k = 0; k < levels; k++)
                    {
                        int near = 0, of = 0;
                        float sum = 0, side = 0, lean = 0, wide = 0, off = 0;
                        for (int i = x - w; i <= x + w; i += 2)
                        {
                            of++;
                            float d = first[i * levels + k] - shore;
                            if (!(Mathf.Abs(d) < 0.34f)) continue;
                            near++;
                            sum += d;
                            side += i - x;
                        }

                        float rank = k * Level, need = rank < 1.2f ? 1 : rank < 2 ? 0.45f : 0.2f;
                        score += Mathf.Min(1, near / (need * of)) * (rank < 1.2f ? 1 : 0.8f);
                        if (near == 0) continue;
                        float level = sum / near, middle = side / near;
                        // the high ground should stand over the face, not beside it
                        if (rank > 1.5f) score -= 1.6f * Mathf.Max(0, Mathf.Abs(middle / w) - 0.35f);
                        if (k > 24) continue;
                        mean[reached++] = level;
                        if (k % 6 != 0 || near < 4) continue;
                        for (int i = x - w; i <= x + w; i += 2)
                        {
                            float d = first[i * levels + k] - shore;
                            if (!(Mathf.Abs(d) < 0.34f)) continue;
                            lean += (i - x - middle) * (d - level);
                            wide += (i - x - middle) * (i - x - middle);
                            off += (d - level) * (d - level);
                        }

                        // a slope that comes nearer toward the right would lead a way up down the screen
                        float turn = lean / Mathf.Max(1, wide) / cell;
                        score -= 7 * Mathf.Max(0, -turn - 0.03f) + 1.5f * Mathf.Max(0, turn - 0.7f) + 2 * Mathf.Sqrt(off / near) / (w * cell);
                    }

                    if (reached > 3)
                    {
                        float rough = 0;
                        for (int k = 1; k < reached - 1; k++) rough += Mathf.Abs(mean[k + 1] - 2 * mean[k] + mean[k - 1]);
                        score += 12 * Mathf.Min(0.2f, mean[reached - 1]) - 70 * rough / (reached - 2);
                    }

                    float u = (x + 0.5f) * cell - half;
                    score -= 1.5f * Mathf.Abs(u) / half;
                    if (score <= best) continue;
                    score -= Before(land, tile, u, shore - half);
                    if (score <= best) continue;
                    best = score;
                    face = new FrontierFace(tile, u, Mathf.Min(0.165f, Mathf.Min(1.25f * w * cell, half - Mathf.Abs(u) - 2 * cell)));
                }
            }

            return face;
        }

        /// <summary>How much land lies between a shore and the viewer's eye: it would fill the lower half of the picture and hide the way they came.</summary>
        static float Before(FrontierLand land, int tile, float u, float shore)
        {
            float high = 0;
            const int wide = 3, deep = 7;
            for (int i = 0; i < wide; i++)
            {
                for (int k = 1; k <= deep; k++)
                {
                    Vector2 p = land.Centre(tile) + land.Scaled(tile, u + 0.11f * (i - 1), shore - 0.06f * k);
                    int at = land.TileAt(p, out Vector2 m, out _);
                    if (at >= 0) high += Mathf.Min(1, 0.5f * land.Steps(land.Tiles[at].Zone, FrontierLaw.GroundRank(land.Rank(at, m, false).x)));
                }
            }

            return 16 * high / (wide * deep);
        }

        public bool Built { get; private set; }

        /// <summary>Finds every lane's places on the ground as it is drawn, ruggedness and all (some milliseconds on all cores, once).</summary>
        public void Build(FrontierLand land)
        {
            Built = true;
            float half = land.Tiles[Tile].half, g = land.Grow(Tile), step = 2 * half / land.Size * 0.6f;
            float[] top = new float[Lanes];
            Parallel.For(0, Lanes, x =>
            {
                float u = Middle + Half * (2f * x / (Lanes - 1) - 1), last = 0, lastV = 0;
                int k = 0;
                bool ashore = false;
                float shore = 0;
                for (float v = -half + step; v < half - step && k < Levels; v += step)
                {
                    if (ashore && v > shore + 0.75f) break;
                    // far from any land the stored coast alone tells it is water
                    Vector2 r = land.Rank(Tile, new Vector2(u, v) * g, false);
                    if (r.y < 0.002f)
                    {
                        last = 0;
                        lastV = v;
                        continue;
                    }

                    if (!ashore)
                    {
                        ashore = true;
                        shore = v;
                    }

                    r = land.Rank(Tile, new Vector2(u, v) * g);
                    while (k < Levels && r.x >= Mathf.Max(k * Level, 0.004f))
                    {
                        float want = k * Level, f = r.x - last > 1e-4f ? Mathf.Clamp01((want - last) / (r.x - last)) : 1;
                        at[x * Levels + k++] = new Vector2(u, Mathf.Lerp(Mathf.Max(lastV, shore), v, f));
                    }

                    last = r.x;
                    lastV = v;
                }

                top[x] = k;
            });

            // up high the ground no longer reaches across: the lanes at its sides crowd in to where it does, the middle ones go straight on
            Vector2[] whole = (Vector2[])at.Clone();
            for (int k = 0; k < Levels; k++)
            {
                int from = -1, to = -1, bestFrom = -1, bestTo = -2;
                for (int x = 0; x <= Lanes; x++)
                {
                    if (x < Lanes && top[x] > k)
                    {
                        if (from < 0) from = x;
                        to = x;
                    }
                    else if (from >= 0)
                    {
                        // a gap of a lane or two is a gully, not an end
                        if (x + 2 < Lanes && (top[x + 1] > k || top[x + 2] > k)) continue;
                        if (to - from > bestTo - bestFrom)
                        {
                            bestFrom = from;
                            bestTo = to;
                        }

                        from = -1;
                    }
                }

                float room = 0.3f * (bestTo - bestFrom);
                for (int x = 0; x < Lanes; x++)
                {
                    if (bestFrom < 0)
                    {
                        at[x * Levels + k] = k > 0 ? at[x * Levels + k - 1] : new Vector2(Middle, 0);
                        continue;
                    }

                    float p = x;
                    if (x < bestFrom + room) p = bestFrom + x * room / Mathf.Max(1e-3f, bestFrom + room);
                    else if (x > bestTo - room) p = bestTo - (Lanes - 1 - x) * room / Mathf.Max(1e-3f, Lanes - 1 - bestTo + room);
                    int i = Mathf.FloorToInt(p), j = Mathf.Min(i + 1, bestTo);
                    while (i > bestFrom && top[i] <= k) i--;
                    while (j < bestTo && top[j] <= k) j++;
                    at[x * Levels + k] = Vector2.Lerp(whole[i * Levels + k], whole[j * Levels + k], j > i ? Mathf.Clamp01((p - i) / (j - i)) : 0);
                }
            }

            // home is a spur left of the middle that stands out before the ground to its right: what sets out from there is seen from the first step
            float least = float.PositiveInfinity;
            for (int x = Mathf.RoundToInt(0.20f * Lanes); x <= Mathf.RoundToInt(0.40f * Lanes); x++)
            {
                float back = 0;
                int n = 0;
                for (int k = 3; k < 30 && top[x] > k; k++)
                {
                    float nearest = float.PositiveInfinity;
                    for (int d = -1; d <= 14; d++)
                    {
                        if (top[x + d] > k) nearest = Mathf.Min(nearest, whole[(x + d) * Levels + k].y);
                    }

                    back += whole[x * Levels + k].y - nearest;
                    n++;
                }

                if (n < 6) continue;
                back = back / n + 0.0006f * Mathf.Abs(x - 0.30f * Lanes);
                if (back >= least) continue;
                least = back;
                Home = Half * (2f * x / (Lanes - 1) - 1);
            }

            Hang();

            // the shores further west, past which a path from the open water must stay
            Parallel.For(0, Lanes, x =>
            {
                float u = Middle - Half * (1 + 1.5f * (Lanes - 1 - x) / (Lanes - 1)), v = -half + step;
                while (v < half - step && land.Rank(Tile, new Vector2(u, v) * g, false).y < 0.002f) v += step;
                west[x] = v < half - step ? v - 0.01f : float.PositiveInfinity;
            });
            for (int x = Lanes - 2; x >= 0; x--) west[x] = Mathf.Min(west[x], west[x + 1]);
        }

        /// <summary>Open water before the shores west of the face, as far as a place that lies across it (u) and no nearer than v.</summary>
        public float Water(float u, float v)
        {
            float k = (Middle - Half - u) / (1.5f * Half);
            return k <= 0 ? v : Mathf.Min(v, west[Mathf.Clamp(Mathf.RoundToInt((1 - k) * (Lanes - 1)), 0, Lanes - 1)]);
        }

        /// <summary>Stretches the veil: the nearest of the places around each, smoothed.</summary>
        void Hang()
        {
            const int wide = 5;
            veil = new Vector2[at.Length];
            Vector2[] next = new Vector2[at.Length];
            for (int x = 0; x < Lanes; x++)
            {
                for (int k = 0; k < Levels; k++)
                {
                    float v = at[x * Levels + k].y;
                    for (int d = -wide; d <= wide; d++) v = Mathf.Min(v, at[Mathf.Clamp(x + d, 0, Lanes - 1) * Levels + k].y);
                    veil[x * Levels + k] = new Vector2(at[x * Levels + k].x, v);
                }
            }

            for (int pass = 0; pass < 2; pass++)
            {
                for (int x = 0; x < Lanes; x++)
                {
                    for (int k = 0; k < Levels; k++)
                    {
                        Vector2 sum = Vector2.zero;
                        for (int d = -wide; d <= wide; d++) sum += (wide + 1 - Mathf.Abs(d)) * veil[Mathf.Clamp(x + d, 0, Lanes - 1) * Levels + k];
                        next[x * Levels + k] = sum / ((wide + 1) * (wide + 1));
                    }
                }

                for (int x = 0; x < Lanes; x++)
                {
                    for (int k = 0; k < Levels; k++)
                    {
                        int i = x * Levels;
                        veil[i + k] = 0.25f * next[i + Mathf.Max(0, k - 1)] + 0.5f * next[i + k] + 0.25f * next[i + Mathf.Min(Levels - 1, k + 1)];
                    }
                }
            }

            // smoothing has let single spurs through: there it is pushed out again, and evenly around them
            const int by = 2, reach = 6;
            float[] through = new float[Lanes];
            for (int k = 0; k < Levels; k++)
            {
                for (int x = 0; x < Lanes; x++)
                {
                    float v = float.PositiveInfinity;
                    for (int d = -by; d <= by; d++) v = Mathf.Min(v, at[Mathf.Clamp(x + d, 0, Lanes - 1) * Levels + k].y);
                    through[x] = Mathf.Max(0, veil[x * Levels + k].y - v + 0.003f);
                }

                for (int x = 0; x < Lanes; x++)
                {
                    float push = 0;
                    for (int d = -reach; d <= reach; d++) push = Mathf.Max(push, through[Mathf.Clamp(x + d, 0, Lanes - 1)] * (1 - Mathf.Abs(d) / (reach + 1f)));
                    veil[x * Levels + k].y -= push;
                }
            }
        }

        /// <summary>The ground's place in a lane at a rank (u, v at the 2025 size).</summary>
        public Vector2 At(float lane, float rank) => Read(at, lane, rank);

        /// <summary>The veil's place there: a mark hung there at its own height stands before the slope.</summary>
        public Vector2 Over(float lane, float rank) => Read(veil, lane, rank);

        static Vector2 Read(Vector2[] at, float lane, float rank)
        {
            float x = Mathf.Clamp((lane * 0.5f + 0.5f) * (Lanes - 1), 0, Lanes - 1.001f), k = Mathf.Clamp(rank / Level, 0, Levels - 1.001f);
            int xi = (int)x, ki = (int)k, i = xi * Levels + ki;
            float fx = x - xi, fk = k - ki;
            return Vector2.Lerp(Vector2.Lerp(at[i], at[i + Levels], fx), Vector2.Lerp(at[i + 1], at[i + Levels + 1], fx), fk);
        }
    }

    /// <summary>Marks in the flows' own layout (FrFlow.shader) that change while they are shown: a dot stands on the ground or moves over it, placed by the GPU.</summary>
    sealed class FrontierMarks
    {
        readonly Vector4[] ends, paths, lights;
        readonly int capacity;
        readonly Mesh mesh;

        public Mesh Mesh => mesh;
        public int Count { get; private set; }

        public FrontierMarks(string name, int marks)
        {
            capacity = marks;
            ends = new Vector4[6 * marks];
            paths = new Vector4[6 * marks];
            lights = new Vector4[6 * marks];
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(3 * marks,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4, 0),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4, 2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4, 0),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4, 2));
            int[] index = new int[3 * marks];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
        }

        public void Clear() => Count = 0;

        /// <summary>A dot at one place, or on its way from one to the other: <paramref name="laps"/> a second, now at <paramref name="place"/> of it.</summary>
        public void Dot(FlowEnd from, FlowEnd to, Color tint, float light, float sizePx, float sizeWorld = 0, float place = 0.5f, float laps = 0,
            float bow = 0, float clearance = 0.03f, bool streak = false)
        {
            if (Count >= capacity) return;
            bool ground = from.Steps <= FlowEnd.OnGround;
            Vector4 a = from.Packed, b = to.Packed, t = new Vector4(place, laps, sizePx, sizeWorld),
                q = new Vector4(ground ? (int)FlowRise.Ground : (int)FlowRise.Straight, 0, bow, clearance), c = new Vector4(tint.r, tint.g, tint.b, light);
            float kind = streak ? 1 : 0;
            int i = 6 * Count++;
            for (int k = 0; k < 3; k++, i += 2)
            {
                ends[i] = a;
                ends[i + 1] = b;
                paths[i] = t;
                paths[i + 1] = q;
                lights[i] = c;
                lights[i + 1] = new Vector4(k == 2 ? 3 : -1, k == 1 ? 3 : -1, kind, 0);
            }
        }

        /// <summary>Hands them to the GPU.</summary>
        public void Upload()
        {
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            int n = 6 * Count;
            if (n > 0)
            {
                mesh.SetVertexBufferData(ends, 0, 0, n, 0, quiet);
                mesh.SetVertexBufferData(paths, 0, 0, n, 1, quiet);
                mesh.SetVertexBufferData(lights, 0, 0, n, 2, quiet);
            }

            Show(Count);
        }

        /// <summary>Draws only the first of them.</summary>
        public void Show(int marks)
        {
            if (marks == drawn) return;
            drawn = marks;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, 3 * Mathf.Min(marks, Count)) { bounds = mesh.bounds }, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        int drawn = -1;
    }

    /// <summary>
    /// The viewer on the land, from the moment they place themselves. Today: one head, blue as every head, under a thin beam with the lantern of those who
    /// follow them, their life so far behind them and three ways up before them, each shaped by its price. When the year is ahead: a hundred
    /// of them gone their ways over the real ground of that year (<see cref="FrontierLife"/>), each as high as what it owns. The sea stands at
    /// the figure's feet, so who fares better stands dry.
    /// </summary>
    public sealed class FrontierYouLayer : GraphLayer
    {
        public override int Order => 62;
        public override string[] Needs => FrontierLand.Alone;

        public override IEnumerable<string> RequiredTexts => new[] { LifeRates.Path };

        /// <summary>Lives behind the odds; lives behind each of the three trails.</summary>
        const int Lives = 3000, TrailLives = 900;

        const int LivesHandheld = 1000, TrailLivesHandheld = 300;

        /// <summary>Between these distances of the camera a step of money can be read: nearer and further the trails and the hundred give way.</summary>
        const float ReadFrom = 0.10f, ReadTo = 2.6f;

        /// <summary>How far the camera stands off when it goes to the viewer (on a wide screen, on a tall one), and how it looks down.</summary>
        const float StandOffWide = 0.56f, StandOffTall = 1.05f, Pitch = 25;

        static float StandOff => ScreenLayout.IsPortrait ? StandOffTall : StandOffWide;

        /// <summary>How much of a tall screen the panel may cover, from its foot.</summary>
        public const float Sheet = 0.47f;

        /// <summary>How much of the light of the viewer's own land, and of all others, goes while the hundred walk, and while the ways are shown.</summary>
        const float Quieter = 0.66f, QuieterElsewhere = 0.78f, Dusk = 0.50f, DuskElsewhere = 0.66f;

        const int Row = FrontierLife.Horizon + 1, Hundred = FrontierLife.Hundred;

        /// <summary>Companies that set out on the trail "build": as many stop as were counted to close.</summary>
        const int Companies = 9;

        /// <summary>The oldest viewer.</summary>
        const int Oldest = 110;

        /// <summary>The height the string of "be seen" leads to: 100,000 followers.</summary>
        const float Crowd = 5;

        public static FrontierYouLayer Instance { get; private set; }

        /// <summary>One answer of the lives, run on a worker and shown when it is done.</summary>
        sealed class Answer
        {
            /// <summary>The lives with the way that was chosen, and the same lives without it.</summary>
            public FrontierLife Taken, Plain;

            /// <summary>Where each of the hundred stands across the face, year by year (world units from its middle).</summary>
            public readonly float[] Across = new float[Hundred * Row];

            /// <summary>The middle life that saves, year by year, and the middle one whose company is still open (steps); the share still open.</summary>
            public readonly float[] Save = new float[Row], Build = new float[Row], Open = new float[Row];

            public Way Way;
            public int Zone = -1;
        }

        LifeRates rates;
        FrontierLand land;
        FrontierFace[] faces;
        Answer front, back;
        FrontierLife trailLives;
        Task work;
        int asked = -1;
        bool answered;

        FrontierMarks beads, glows, prints, trails, walkers;
        Material beadLight, glowLight, printLight, trailLight, walkLight, figureLight, beamLight, riseLight, lampLight;
        MeshRenderer beadDraw, glowDraw, printDraw, trailDraw, lightDraw, figureDraw, beamDraw, riseDraw, lampDraw;
        Transform figure, beam, rise, lamp;

        readonly float[] curve = new float[96], lit = new float[Hundred], phase = new float[Hundred], steps = new float[Hundred], packed = new float[Hundred];
        readonly FlowEnd[] hung = new FlowEnd[Hundred];
        readonly Vector3[] screen = new Vector3[Hundred];
        float curveYear = float.NaN;
        int curveZone = -1;

        // the figure on its way to where the numbers put it
        FrontierFace face;
        float atSteps, shown, spread, trailShown, pastShown, lensShown = 1, asking = 1, glide, saidUntil = -1;
        Vector3 glideFrom, feet, lampAt;
        Vector2 stand;
        int drawnYear = -1, drawnVersion = -1, followed = -1, arrived = -1;
        float framedYear = FrontierState.Today, framed;
        bool moving, dimmed;
        Pick you;
        FrontierPerson person;

        LabelSpec youLabel, saidLabel, lampLabel, headLabel, goneLabel, saveLabel, buildLabel, seenLabel, pastLabel;
        readonly LabelSpec[] groupLabels = new LabelSpec[4], ageLabels = new LabelSpec[9];
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly float[] bandFrom = new float[5];
        readonly int[] bandCount = new int[4];

        public LifeRates Rates => rates;

        /// <summary>Whether the same work pays clearly more in a richer land than where the viewer lives.</summary>
        public bool MovePays => FrontierYou.Zone >= 0 && FrontierYou.Start(land, rates).Move > 1.2;

        /// <summary>Raised when the lives have answered again.</summary>
        public int AnswerVersion { get; private set; }

        /// <summary>The lives shown and the same without the way chosen, or null before the first answer.</summary>
        public FrontierLife Taken => answered ? front.Taken : null;

        public FrontierLife Plain => answered ? front.Plain : null;

        public override void Prepare(GraphContext ctx)
        {
            rates = LifeRates.Load(ctx.Text(LifeRates.Path));
            FrontierLand l = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            faces = new FrontierFace[l.Zones.Count];
            for (int i = 0; i < faces.Length; i++) faces[i] = FrontierFace.Choose(l, i);
        }

        public override void Upload(GraphContext ctx)
        {
            Instance = this;
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            FrontierYou.Reset();
            bool small = SystemInfo.deviceType == DeviceType.Handheld;
            int lives = small ? LivesHandheld : Lives;
            front = new Answer { Taken = new FrontierLife(rates, lives), Plain = new FrontierLife(rates, lives) };
            back = new Answer { Taken = new FrontierLife(rates, lives), Plain = new FrontierLife(rates, lives) };
            trailLives = new FrontierLife(rates, small ? TrailLivesHandheld : TrailLives);
            for (int i = 0; i < phase.Length; i++) phase[i] = FrontierLand.Hash(i, 3, 77u);

            transform.SetParent(FrontierRoot.Transform, false);
            glows = new FrontierMarks("YouGlow", 3 * Hundred);
            beads = new FrontierMarks("YouHundred", 2 * Hundred);
            prints = new FrontierMarks("YouPrints", Hundred * 2 * FrontierLife.Horizon);
            trails = new FrontierMarks("YouTrails", 720);
            walkers = new FrontierMarks("YouWalkers", 100);
            printLight = FrontierFlows.Material("You prints", 1, 3254);
            trailLight = FrontierFlows.Material("You trails", 1, 3255);
            walkLight = FrontierFlows.Material("You walkers", 1, 3258);
            glowLight = FrontierFlows.Material("You glow", 1, 3256);
            beadLight = FrontierFlows.Material("You hundred", 1, 3257);
            printDraw = AddMesh("Prints", prints.Mesh, printLight);
            trailDraw = AddMesh("Trails", trails.Mesh, trailLight);
            lightDraw = AddMesh("Walkers", walkers.Mesh, walkLight);
            glowDraw = AddMesh("Glow", glows.Mesh, glowLight);
            beadDraw = AddMesh("Hundred", beads.Mesh, beadLight);
            (beam, beamDraw, beamLight) = Card("Beam", BeamPicture(), 3259);
            (rise, riseDraw, riseLight) = Card("Beam foot", RisePicture(), 3259);
            (lamp, lampDraw, lampLight) = Card("Lantern", LampPicture(), 3260);
            (figure, figureDraw, figureLight) = Card("Figure", FigurePicture(), 3261);
            Show(false);

            Color soft = new Color(0.82f, 0.84f, 0.89f);
            youLabel = Label(16, 60, Color.white, TMPro.TextAlignmentOptions.Right, new Vector2(-20, -4));
            saidLabel = Label(14, 58, soft, TMPro.TextAlignmentOptions.Left, new Vector2(12, -60));
            lampLabel = Label(14, 50, soft, TMPro.TextAlignmentOptions.Right, new Vector2(-18, 0));
            headLabel = Label(15, 49, Color.white, TMPro.TextAlignmentOptions.Left, Vector2.zero);
            goneLabel = Label(14, 43, soft, TMPro.TextAlignmentOptions.Left, Vector2.zero);
            for (int i = 0; i < groupLabels.Length; i++) groupLabels[i] = Label(17, 48 - i, Color.white, TMPro.TextAlignmentOptions.Left, Vector2.zero);
            saveLabel = Label(16, 44, Color.white, TMPro.TextAlignmentOptions.Left, new Vector2(16, 0));
            buildLabel = Label(16, 45, Color.white, TMPro.TextAlignmentOptions.Left, new Vector2(16, 8));
            seenLabel = Label(16, 46, Color.white, TMPro.TextAlignmentOptions.Right, new Vector2(-16, 12));
            pastLabel = Label(14, 40, soft, TMPro.TextAlignmentOptions.Right, new Vector2(-14, 0));
            for (int i = 0; i < ageLabels.Length; i++) ageLabels[i] = Label(13, 30 - i, soft, TMPro.TextAlignmentOptions.Center, new Vector2(0, 14));
            saveLabel.Text = Named("Save", "costs time", "a little every month");
            buildLabel.Text = Named("Build", "costs risk", "half close within five years");
            saidLabel.Text = "Placed by what you own, not by address.";
            pastLabel.Text = "≈ your life so far";
            for (int i = 0; i < ageLabels.Length; i++) ageLabels[i].Text = (10 * (i + 1)).ToString(CultureInfo.InvariantCulture);
            saveLabel.OnClick = () => Choose(Way.Save);
            buildLabel.OnClick = () => Choose(Way.Build);
            seenLabel.OnClick = () => Choose(Way.Seen);
            ctx.Labels.Replace(this, labels);

            FrontierShots.Setting("you", ShotYou);
            FrontierShots.Setting("ahead", v =>
            {
                FrontierState.Year = FrontierState.Today + float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
                framedYear = -1;
            });
            FrontierShots.Setting("way", v => Choose((Way)Enum.Parse(typeof(Way), v, true)));
            FrontierShots.Setting("placing", v => FrontierState.Placing = v != "0");
            FrontierShots.Setting("owns", v =>
            {
                FrontierYou.Wealth = double.Parse(v, CultureInfo.InvariantCulture);
                FrontierYou.Touch();
            });
            FrontierShots.Setting("near", v =>
            {
                framed = float.Parse(v, CultureInfo.InvariantCulture);
                framedYear = -1;
            });
        }

        /// <summary>A way's name and price, and beneath it what that means.</summary>
        static string Named(string name, string price, string meaning) => $"<b><cspace=-0.04em>{name}</cspace></b> {price}\n<size=80%><color=#D1D6E1>{meaning}</color></size>";

        /// <summary>"USA,35,40000,900": a land, an age, what they own, who follows them.</summary>
        void ShotYou(string v)
        {
            string[] p = v.Split(',');
            FrontierYou.Zone = land.ZoneOf(p[0]);
            if (p.Length > 1) FrontierYou.Age = float.Parse(p[1], CultureInfo.InvariantCulture);
            if (p.Length > 2) FrontierYou.Wealth = double.Parse(p[2], CultureInfo.InvariantCulture);
            if (p.Length > 3) FrontierYou.Followers = double.Parse(p[3], CultureInfo.InvariantCulture);
            FrontierYou.Touch();
            FrontierState.Placing = true;
            framedYear = -1;
        }

        static void Choose(Way way)
        {
            FrontierYou.Way = way == FrontierYou.Way ? Way.None : way;
            FrontierYou.Touch();
        }

        LabelSpec Label(float size, float priority, Color color, TMPro.TextAlignmentOptions align, Vector2 offset)
        {
            LabelSpec s = new LabelSpec
            {
                Text = " ", Role = LabelRole.Name, SizePx = size, Priority = priority, Color = color, Align = align, PixelOffset = offset,
                Fixed = true, OnTop = true, Hidden = true, Undimmed = true, Plate = new Color(0.010f, 0.016f, 0.034f, 0.80f)
            };
            labels.Add(s);
            return s;
        }

        // ---------------------------------------------------------------- one frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (land == null || !FrontierRoot.Ready) return;
            bool here = FrontierRoot.Presence > 0.02f && FrontierYou.Zone >= 0 && (FrontierState.You != null || FrontierState.Placing);
            shown = Mathf.MoveTowards(shown, here ? 1 : 0, 3 * GraphTime.Delta);
            if (shown <= 0 || FrontierYou.Zone < 0)
            {
                if (figureDraw.enabled) Leave(ctx.Labels);
                return;
            }

            // power and attention are other questions: there only the figure stays, unless the viewer is placing themselves
            FrontierState.Ease(ref lensShown, FrontierState.Placing || FrontierState.Lens != Lens.Power && FrontierState.Lens != Lens.Attention, 0);
            face = faces[FrontierYou.Zone];
            if (!face.Built) face.Build(land);
            float ahead = Mathf.Clamp(FrontierRoot.Year - FrontierState.Today, 0, FrontierLife.Horizon);
            Curve();
            peak = land.Steps(FrontierYou.Zone, FrontierLaw.GroundEnd);
            Ask();
            Walk();
            Stand(rig);
            Frame(rig);

            // among people one step is a thousand patches high, and from the world's distance a thousandth of a screen
            float read = Mathf.InverseLerp(0.6f * ReadFrom, 1.4f * ReadFrom, FrontierRoot.Distance) * (1 - Mathf.InverseLerp(0.7f * ReadTo, ReadTo, FrontierRoot.Distance));
            float ready = shown * read * (answered && front.Zone == FrontierYou.Zone ? 1 : 0), future = Mathf.SmoothStep(0, 1, ahead / 1.2f), dt = 3 * GraphTime.Delta;
            spread = Mathf.MoveTowards(spread, ready * future * lensShown, dt);
            // with the panel closed the ways are gone, but for the one chosen
            FrontierState.Ease(ref asking, FrontierState.Placing, 0);
            trailShown = Mathf.MoveTowards(trailShown, ready * (1 - future) * lensShown, dt);
            pastShown = Mathf.MoveTowards(pastShown, ready * (1 - 0.5f * future) * lensShown * (0.4f + 0.6f * asking), dt);
            // the lenses of power and attention set the light themselves
            float alone = Mathf.InverseLerp(0.3f, 1, lensShown);
            Quiet(spread * alone, trailShown * alone * (FrontierYou.Way == Way.None ? asking : 0.5f + 0.5f * asking));
            Crowds(ahead);
            Trails();
            Words(ctx.Labels, rig.Cam, ahead);
        }

        void Show(bool on) => printDraw.enabled = trailDraw.enabled = lightDraw.enabled = glowDraw.enabled = beadDraw.enabled = figureDraw.enabled = beamDraw.enabled = riseDraw.enabled = lampDraw.enabled = on;

        void Leave(LabelSystem system)
        {
            Show(false);
            Quiet(0, 0);
            foreach (LabelSpec l in labels) l.Hidden = true;
            system.MarkDirty();
            spread = trailShown = pastShown = 0;
            followed = arrived = -1;
            person = null;
            FrontierState.GoalLine = null;
        }

        /// <summary>The lands step back while the hundred walk or the ways are shown, the viewer's own the least, and come up again after.</summary>
        void Quiet(float crowd, float ways)
        {
            ownLight = 1 - Mathf.Max(Quieter * crowd, Dusk * ways);
            if (crowd <= 0 && ways <= 0 && !dimmed) return;
            dimmed = crowd > 0 || ways > 0;
            float others = 1 - Mathf.Max(QuieterElsewhere * crowd, DuskElsewhere * ways);
            for (int i = 0; i < FrontierGroundLayer.ZoneLight.Length; i++) FrontierGroundLayer.Dim(this, i, i == FrontierYou.Zone ? ownLight : others);
        }

        /// <summary>The light left to the viewer's land; the marks on it make up for it.</summary>
        float ownLight = 1;

        /// <summary>The zone's wealth curve in the year shown, in steps: which rank an amount has.</summary>
        void Curve()
        {
            if (curveZone == FrontierYou.Zone && curveYear == land.Year) return;
            curveZone = FrontierYou.Zone;
            curveYear = land.Year;
            double[] c = land.Zones[curveZone].curve;
            double scale = land.Income(curveZone, land.Year);
            for (int i = 0; i < c.Length && i < curve.Length; i++) curve[i] = FrontierLaw.Money(c[i] * scale);
            moving = true;
        }

        /// <summary>The height of the zone's highest ground.</summary>
        float peak;

        float RankAt(float s)
        {
            int lo = 0, hi = land.Zones[curveZone].curve.Length - 1;
            if (s <= curve[0]) return 0;
            if (s >= curve[hi]) return FrontierLand.RankEnd;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (curve[mid] <= s) lo = mid;
                else hi = mid;
            }

            return (lo + (s - curve[lo]) / Mathf.Max(1e-5f, curve[hi] - curve[lo])) * (FrontierLand.RankEnd / (land.Zones[curveZone].curve.Length - 1));
        }

        /// <summary>
        /// A mark at a height across the face (world units from its middle), hung before the slope so that nothing hides it; the first years after
        /// setting out lead from the feet to there. Above the highest ground nothing is in the way, and there is room again.
        /// </summary>
        FlowEnd Hung(float across, float height, float years = 99)
        {
            Vector2 p = face.Over(across / face.Half, RankAt(height));
            float air = Mathf.InverseLerp(peak + 0.2f, peak + 1, height);
            if (air > 0) p = Vector2.Lerp(p, new Vector2(face.Middle + across, stand.y), Mathf.SmoothStep(0, 1, air));
            if (years < 4) p = Vector2.Lerp(stand, p, Mathf.SmoothStep(0, 1, 0.25f * years));
            return FlowEnd.At(face.Tile, p.x, p.y, height);
        }

        // ---------------------------------------------------------------- the figure

        /// <summary>The figure runs over the land to where the numbers put it, and tells the frontier where it stands.</summary>
        void Walk()
        {
            float want = FrontierLaw.Money(FrontierYou.Wealth);
            if (followed != FrontierYou.Zone)
            {
                glideFrom = feet;
                glide = followed < 0 ? 0 : 1;
                followed = FrontierYou.Zone;
                atSteps = want;
                moving = true;
                saidUntil = Time.unscaledTime + 9;
            }

            if (atSteps != want)
            {
                atSteps = Mathf.Abs(want - atSteps) > 0.002f ? Mathf.Lerp(atSteps, want, 1 - Mathf.Exp(-7f * GraphTime.Delta)) : want;
                moving = true;
            }

            if (moving || person == null || FrontierState.You == null || !ReferenceEquals(person, you?.Data) || drawnVersion != FrontierYou.Version)
            {
                float rank = DrawnRank(atSteps);
                stand = Exact(face.At(face.Home / face.Half, rank), rank);
                standRank = land.Rank(face.Tile, stand * land.Grow(face.Tile)).x;
                Tell();
                moving = false;
            }

            Vector3 at = FrontierRoot.WorldAt(face.Tile, stand.x, stand.y, float.IsNaN(you.Steps) ? Drawn() : you.Steps);
            glide = Mathf.MoveTowards(glide, 0, 0.8f * GraphTime.Delta);
            if (glide > 0)
            {
                // to another land the light runs over the lands between
                float k = Mathf.SmoothStep(0, 1, 1 - glide);
                Vector3 p = Vector3.Lerp(glideFrom, at, k);
                p.y += 0.12f * (at - glideFrom).magnitude * 4 * k * (1 - k);
                at = p;
            }

            feet = at;
        }

        float standRank;

        const int Places = FrontierLand.CurveTexels - 1;

        float Placed(int i) => land.Curves[FrontierYou.Zone * FrontierLand.CurveTexels + i];

        /// <summary>The height of the ground under the feet as it is drawn.</summary>
        float Drawn() => land.StepsDrawn(FrontierYou.Zone, FrontierLaw.GroundRank(standRank));

        /// <summary>The rank at which the ground, as it is drawn, is this high: there the shore runs past the feet at every distance.</summary>
        float DrawnRank(float steps)
        {
            float rank = RankAt(steps);
            if (FrontierLaw.GroundRank(rank) != rank) return rank;
            int lo = 0, hi = Places;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (Placed(mid) <= steps) lo = mid;
                else hi = mid;
            }

            float from = Placed(lo);
            return (lo + Mathf.Clamp01((steps - from) / Mathf.Max(1e-6f, Placed(hi) - from))) * FrontierLand.RankEnd / Places;
        }

        /// <summary>The nearest place to the north or south where the ground, with all its folds, has this rank: the shore then runs past the feet.</summary>
        Vector2 Exact(Vector2 uv, float rank)
        {
            float g = land.Grow(face.Tile), step = 0.0008f;
            float Off(float v) => land.Rank(face.Tile, new Vector2(uv.x, v) * g).x - rank;
            float here = Off(uv.y), a = uv.y, b = uv.y;
            if (rank > 3.4f) return uv;
            for (int k = 1; k <= 24; k++)
            {
                float v = uv.y - Mathf.Sign(here) * k * step;
                if (Off(v) > 0 == here > 0) continue;
                a = v;
                b = v + Mathf.Sign(here) * step;
                break;
            }

            if (a == b) return uv;
            bool up = Off(a) > 0;
            for (int k = 0; k < 14; k++)
            {
                float mid = 0.5f * (a + b);
                if (Off(mid) > 0 == up) a = mid;
                else b = mid;
            }

            return new Vector2(uv.x, 0.5f * (a + b));
        }

        void Tell()
        {
            FrontierPerson.Cell(land, face.Tile, stand * land.Grow(face.Tile), out int x, out int y);
            FrontierPerson p = FrontierPerson.At(land, face.Tile, x, y);
            p.U = stand.x;
            p.V = stand.y;
            p.Rank = RankAt(atSteps);
            p.Wealth = FrontierYou.Wealth;
            p.Age = Mathf.RoundToInt(FrontierYou.Age);
            p.Income = FrontierYou.IncomeOr(land);
            p.Keeps = (float)FrontierYou.StaysOr(land, rates);
            p.Fears = (float)FrontierYou.FearOr(land, rates);
            p.Followers = FrontierYou.Followers;
            if (p.Age >= 66) p.Work = Work.Retired;
            else if (p.Age < 18) p.Work = Work.School;
            else if (p.Work == Work.School || p.Work == Work.Retired || p.Work == Work.AtHome) p.Work = Work.Serving;
            p.Traits[1] = (float)FrontierLife.Z(FrontierYou.Ahead);
            p.Traits[0] = p.Traits[2] = (float)FrontierLife.Z(FrontierYou.Bold);
            p.Traits[4] = (float)FrontierLife.Z(FrontierYou.Guard);
            person = p;
            if (you == null)
            {
                you = new Pick { Kind = "you", Name = "You" };
                FrontierPicks.Add(this, you, 22, when: () => FrontierState.You != null);
            }

            Fill(you);
            if (IsYou(FrontierState.Picked)) Fill(FrontierState.Picked);
            if (IsYou(FrontierState.You))
            {
                // others look at the pick, not into it: a new height is told by a new one
                if (Mathf.Abs(atSteps - toldSteps) > 1e-4f) FrontierState.You = new Pick { Kind = "you", Name = "You" };
                Fill(FrontierState.You);
            }

            toldSteps = atSteps;
            // the sea comes to their feet with every change of what they own; who moves it on the ruler after that keeps it there
            if (seaFor != FrontierYou.Wealth || FrontierState.You == null) FrontierState.Sea = Mathf.Max(0, FrontierLaw.Money(FrontierYou.Wealth));
            seaFor = FrontierYou.Wealth;
            if (FrontierState.You != null) return;
            FrontierState.You = you;
            FrontierState.Picked = you;
        }

        double seaFor = double.NaN;
        float toldSteps = float.NaN;

        static bool IsYou(Pick p) => p != null && p.Kind == "you";

        void Fill(Pick p)
        {
            p.Zone = FrontierYou.Zone;
            p.Data = person;
            p.Tile = face.Tile;
            p.U = stand.x;
            p.V = stand.y;
            // who owns more than the ground reaches stands in the air over the summit
            p.Steps = atSteps > land.Steps(FrontierYou.Zone, FrontierLaw.GroundRank(person.Rank)) + 0.05f ? atSteps : float.NaN;
        }

        /// <summary>The figure, its beam and its lantern: as large on the screen from everywhere, a little taller than the others close up, never hidden by a hill.</summary>
        void Stand(CameraRig rig)
        {
            Transform eye = rig.Cam.transform;
            Vector3 look = eye.forward;
            float depth = Mathf.Max(1e-5f, Vector3.Dot(feet - eye.position, look)), px = depth / FrontierRoot.PixelsAtOne * LabelSystem.UiScale;
            Quaternion facing = Quaternion.LookRotation(look, eye.up);
            float far = Mathf.InverseLerp(1.5f, 5, FrontierRoot.Distance), tall = Mathf.Max((42 + 4 * far) * px, 1.8f * land.PersonSide), breath = Mathf.Sin((float)(FlowClock.Seconds % 1000) * 1.7f);
            // among people the part that draws the one picked draws the viewer too, in the middle of their rivers: one figure of the viewer is enough
            FrontierState.Ease(ref bare, !Embodied(), 0, 3.5f);
            figure.SetPositionAndRotation(feet + 0.5f * tall * eye.up, facing);
            figure.localScale = new Vector3(2 * tall, 2 * tall, 1);
            figureLight.color = new Color(1.0f + 0.15f * far, 1.0f + 0.15f * far, 1.15f + 0.2f * far, shown * bare);

            // the beam goes on over the lantern and thins out; over that body, which stands on a stage of its own up to four patches above the land,
            // it begins softly
            float patch = land.PersonSide, from = 2.4f * patch, start = Mathf.Lerp(7.5f * patch, 0, bare);
            Vector3 up = Vector3.up, foot = feet + start * up;
            crown = Vector3.Lerp(feet + 5.4f * patch * up, feet + Mathf.Max(tall, 2.7f * patch) * eye.up, bare);
            float high = FrontierRoot.WorldAt(face.Tile, stand.x, stand.y, FrontierLaw.Followers(FrontierYou.Followers)).y - foot.y;
            bool followed1 = FrontierYou.Followers >= 1;
            high = followed1 ? Mathf.Max(high, 70 * px) : 60 * px;
            float whole = high + (80 + 90 * far) * px;
            Vector3 flat = Vector3.ProjectOnPlane(look, up);
            if (flat.sqrMagnitude < 1e-6f) flat = eye.up;
            beam.SetPositionAndRotation(foot + 0.5f * whole * up, Quaternion.LookRotation(flat.normalized, up));
            beam.localScale = new Vector3(12 * px, whole, 1);
            riseDraw.enabled = start > from;
            if (riseDraw.enabled)
            {
                rise.SetPositionAndRotation(feet + 0.5f * (from + start) * up, beam.rotation);
                rise.localScale = new Vector3(12 * px, start - from, 1);
            }

            riseLight.color = beamLight.color = new Color(0.95f + 0.3f * far, 0.97f + 0.3f * far, 1 + 0.3f * far, (0.62f + 0.3f * far + 0.05f * breath) * shown);
            lampAt = foot + high * up;
            lamp.SetPositionAndRotation(lampAt, facing);
            float glow = 30 * px * (1 + 0.06f * breath);
            lamp.localScale = new Vector3(glow, glow, 1);
            lampLight.color = new Color(1.3f, 1.3f, 1.26f, followed1 ? shown : 0);
            figureDraw.enabled = bare > 0.002f;
            beamDraw.enabled = true;
            lampDraw.enabled = followed1;
        }

        /// <summary>How much the figure is the only one that stands for the viewer, and where its head is.</summary>
        float bare = 1;
        Vector3 crown;

        /// <summary>Another part draws the viewer's own body here: the one that also writes their card, close up, when they are picked and the year stands still.</summary>
        bool Embodied()
        {
            if (FrontierRoot.Distance > 0.006f || !IsYou(FrontierState.Picked) || FrontierRoot.True > 0 || Mathf.Abs(FrontierRoot.Year - FrontierRoot.WantYear) > 0.01f) return false;
            hasBody ??= FrontierCards.For(FrontierState.Picked) != null;
            return hasBody.Value;
        }

        bool? hasBody;   // asked once: the answer is a whole card

        /// <summary>
        /// The camera goes with the figure while its numbers change, and back to where a step of money can be read when the year goes ahead. Whoever
        /// steers themselves, or is flown elsewhere, is left alone until the next change, and keeps their own distance and angle then.
        /// </summary>
        void Frame(CameraRig rig)
        {
            Steer(rig);
            Alight(rig);
            leftAt = rig.Pose;
        }

        /// <summary>
        /// Another part's flight to the viewer ends on the land as it is reckoned, which up close is not quite where they stand, and one from afar, where
        /// the lands stand three times as steep, high over it, maybe on a company in the air. From there it goes on until they stand where the picture
        /// of one person wants them.
        /// </summary>
        void Alight(CameraRig rig)
        {
            if (rig.Flying)
            {
                if (landing != Landing.Ours) landing = mine ? Landing.None : Landing.Theirs;
                return;
            }

            bool theirs = landing == Landing.Theirs;
            landing = Landing.None;
            CameraPose p = rig.Pose;
            Vector3 off = p.Target - feet;
            if (!theirs || Embodied() || !IsYou(FrontierState.Picked) || p.Distance > 0.02f || new Vector2(off.x, off.z).magnitude > 1.5f * p.Distance) return;
            float far = ScreenLayout.IsPortrait ? Mathf.Max(p.Distance, 0.0042f) : p.Distance;   // both rivers fit across a tall screen from there
            Vector2 seat = Seat(far);
            Vector3 at = rig.Cam.WorldToScreenPoint(feet) / LabelSystem.UiScale;
            float x = at.x - 0.5f * rig.Cam.pixelWidth / LabelSystem.UiScale - seat.x, y = at.y - 0.5f * rig.Cam.pixelHeight / LabelSystem.UiScale - seat.y;
            if (at.z > 0 && Mathf.Abs(x) < 240 && Mathf.Abs(y) < 120 && p.Pitch < 56 && far < 1.01f * p.Distance) return;
            own = true;
            away = far;
            yaw = p.Yaw;
            pitch = 30;
            landing = Landing.Ours;
            FrontierRoot.Arrive(rig, There(rig), 0.8f, face.Tile);
        }

        enum Landing
        {
            None,
            Theirs,
            Ours
        }

        Landing landing;

        /// <summary>Where the feet are wanted close up, in pixels from the middle: low in what the panel or the card leaves free.</summary>
        static Vector2 Seat(float distance)
        {
            if (ScreenLayout.IsPortrait) return new Vector2(0, 130);
            float further = Mathf.InverseLerp(0.006f, 0.05f, distance);
            return new Vector2(FrontierState.Placing ? -117 : Mathf.Lerp(-117, 0, further), Mathf.Lerp(-180, -60, further));
        }

        void Steer(CameraRig rig)
        {
            bool taken = rig.UserActive || MovedByOthers(rig);
            if (taken)
            {
                steer = mine = false;
                own = true;
                away = rig.Pose.Distance;
                pitch = rig.Pose.Pitch;
                yaw = rig.Pose.Yaw;
            }

            bool ahead = FrontierState.Year > FrontierState.Today + 0.5f, was = framedYear > FrontierState.Today + 0.5f;
            bool near = FrontierState.Placing || !taken && FrontierRoot.Distance < 1.6f && (FrontierRoot.ToWorld(FrontierRoot.Focus) - feet).magnitude < 1.2f;
            bool first = framedYear < 0 || arrived != FrontierYou.Zone, turned = shape != ScreenLayout.OrientationVersion;
            shape = ScreenLayout.OrientationVersion;
            // from the world's distance nobody would see what a dial does: the camera comes back for it
            bool changed = framedVersion != FrontierYou.Version, lost = changed && FrontierState.Placing && !mine && rig.Pose.Distance > 3.2f;
            if (first || lost || (ahead != was || turned) && near)
            {
                arrived = FrontierYou.Zone;
                away = framed > 0 ? framed : StandOff;
                own = framed > 0;
                framed = 0;
                pitch = Mathf.Lerp(30, Pitch, Mathf.InverseLerp(0.1f, 0.4f, away));
                yaw = FrontierView.Yaw;
                steer = mine = true;
                goingFrom = rig.Pose;
                goingTo = There(rig);
                FrontierRoot.Arrive(rig, goingTo, first ? 1.4f : 1.6f, face.Tile);
            }
            else if (changed) steer = FrontierState.Placing;

            framedVersion = FrontierYou.Version;

            framedYear = FrontierState.Year;
            if (!steer || rig.Flying) return;
            CameraPose p = rig.Pose;
            // once there, nothing is worked out again until something moves
            Vector4 all = new Vector4(p.Distance, land.Lift, atSteps, land.Year + (FrontierState.Placing ? 0.5f : 0));
            if (framedAt == p.Target && framedAll == all) return;
            CameraPose to = View(rig);
            float k = 1 - Mathf.Exp(-6f * GraphTime.Delta);
            if ((to.Target - p.Target).sqrMagnitude < 1e-7f * away * away && Mathf.Abs(to.Distance - p.Distance) < 1e-3f * away)
            {
                framedAt = p.Target;
                framedAll = all;
                return;
            }

            p.Distance = Mathf.Lerp(p.Distance, to.Distance, k);
            p.Target = Vector3.Lerp(p.Target, to.Target, k);
            rig.SetPose(p);
        }

        /// <summary>Whether someone else has moved the camera since the last frame: a flight that was not begun here, or a jump.</summary>
        bool MovedByOthers(CameraRig rig)
        {
            CameraPose p = rig.Pose;
            p.Target -= FrontierRoot.Carried;
            float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
            if (!mine) return rig.Flying || Mathf.Abs(p.Distance - leftAt.Distance) > 1e-3f * p.Distance || Flat(p.Target - leftAt.Target) > 2e-3f * p.Distance;
            if (!rig.Flying)
            {
                mine = false;
                return Mathf.Abs(p.Distance - goingTo.Distance) > 0.01f * p.Distance || Flat(p.Target - goingTo.Target) > 0.02f * p.Distance;
            }

            // the middle of the picture goes straight from one place to the other, unless another flight took over
            Vector3 way = goingTo.Target - goingFrom.Target, gone = p.Target - goingFrom.Target;
            return (gone - way * Mathf.Clamp01(Vector3.Dot(gone, way) / Mathf.Max(1e-12f, way.sqrMagnitude))).magnitude > 0.01f * p.Distance;
        }

        /// <summary>
        /// A view of the figure from where the camera is to stand: close up it is the middle; from further it stands low and to the left, the lower the
        /// less it owns, with room for what it can become and for the panel. The target lies on the ground, where the camera would settle it.
        /// </summary>
        CameraPose View(CameraRig rig)
        {
            CameraPose p = rig.Pose;
            bool panel = FrontierState.Placing, tall = ScreenLayout.IsPortrait;
            // the picture's middle is the panel's on a tall screen: there the figure stands above it
            float highest = tall ? 380 : 320, lowest = tall ? 10 : -205, middle = tall ? 100 : -40;
            float px = LabelSystem.UiScale / FrontierRoot.PixelsAtOne;
            Vector3 foot = FrontierRoot.WorldAt(face.Tile, stand.x, stand.y, Drawn()), at = float.IsNaN(you.Steps) ? foot : FrontierRoot.WorldAt(face.Tile, stand.x, stand.y, you.Steps);
            // the richest stand in the air, far above any ground: the camera steps back until both are in the picture
            float air = Mathf.Max(0, at.y - foot.y) * Mathf.Cos(pitch * Mathf.Deg2Rad) / px, off = own ? away : Mathf.Max(away, air / (highest + 40));
            p.Pitch = pitch;
            p.Yaw = yaw;
            float wide = Mathf.InverseLerp(0.1f, 0.4f, off);
            Vector2 seat = Seat(off);
            float x = Mathf.Lerp(seat.x, tall ? 12 : panel ? -400 : -260, wide) * px;
            float y = Mathf.Lerp(seat.y, Mathf.Min(highest, Mathf.Lerp(lowest, middle, atSteps / 4.4f) + air / off), wide) * px;
            Quaternion look = Quaternion.Euler(p.Pitch, p.Yaw, 0);
            Vector3 side = look * new Vector3(x, y, 0), forward = look * Vector3.forward;
            Vector3 Target(float z) => at - side * z - forward * (z - off);
            float Above(Vector3 place)
            {
                Vector3 t = FrontierRoot.ToFrontier(place);
                return t.y - land.GroundAt(new Vector2(t.x, t.z));
            }

            const int tries = 20;
            float best = float.NaN, last = 0, lastZ = 0;
            if (air > 0.6f * highest * off)
            {
                // over the peaks the line of sight goes on to the land behind
                Vector3 eye = at - (side + forward) * off;
                for (int k = 0; k <= 2 * tries && float.IsNaN(best); k++)
                {
                    float z = off * Mathf.Lerp(0.6f, 3.4f, 0.5f * k / tries), above = Above(eye + forward * z);
                    if (k > 0 && above <= 0) best = last > 0 ? Mathf.Lerp(lastZ, z, last / (last - above)) : z;
                    last = above;
                    lastZ = z;
                }

                p.Distance = float.IsNaN(best) ? off : best;
                p.Target = eye + forward * p.Distance;
                return p;
            }

            // of the depths at which the middle of the picture lies on the ground, the one nearest to the distance asked for
            for (int k = 0; k <= tries; k++)
            {
                float z = off * Mathf.Lerp(1.7f, 0.5f, k / (float)tries), above = Above(Target(z));
                if (k > 0 && above > 0 != last > 0)
                {
                    float dry = above > 0 ? z : lastZ, wet = above > 0 ? lastZ : z;
                    for (int i = 0; i < 10; i++)
                    {
                        float mid = 0.5f * (dry + wet);
                        if (Above(Target(mid)) > 0) dry = mid;
                        else wet = mid;
                    }

                    if (float.IsNaN(best) || Mathf.Abs(Mathf.Log(dry / off)) < Mathf.Abs(Mathf.Log(best / off))) best = dry;
                }

                last = above;
                lastZ = z;
            }

            p.Distance = off;
            p.Target = Target(float.IsNaN(best) ? off : best);
            return p;
        }

        /// <summary>The same among the lands as they will stand once the camera is there.</summary>
        CameraPose There(CameraRig rig)
        {
            FrontierRoot.Pretend(face.Tile, away);
            CameraPose p = View(rig);
            FrontierRoot.Restore();
            return p;
        }

        /// <summary>The viewer has chosen their own distance.</summary>
        bool own;

        float away = StandOffWide, pitch = Pitch, yaw;
        Vector3 framedAt;
        Vector4 framedAll;
        int framedVersion = -1, shape;
        bool steer, mine;
        CameraPose leftAt, goingFrom, goingTo;

        // ---------------------------------------------------------------- the lives

        /// <summary>Asks the lives again when the numbers changed; the last answer stays until the next one is there.</summary>
        void Ask()
        {
            if (work != null)
            {
                if (!work.IsCompleted) return;
                if (work.IsFaulted) Debug.LogError($"[Why] the lives stopped: {work.Exception?.GetBaseException()}");
                else
                {
                    (front, back) = (back, front);
                    answered = true;
                    AnswerVersion++;
                    drawnYear = -1;
                }

                work = null;
            }

            if (asked == FrontierYou.Version && narrow == ScreenLayout.IsPortrait) return;
            asked = FrontierYou.Version;
            narrow = ScreenLayout.IsPortrait;
            back.Zone = FrontierYou.Zone;
            back.Way = FrontierYou.Way;
            work = Begin(back, FrontierYou.Start(land, rates), face);
        }

        /// <summary>The screen is a tall one: there the hundred gather over the viewer, for there is no room beside them.</summary>
        bool narrow;

        Task Begin(Answer to, LifeStart start, FrontierFace f) => Task.Run(() => Run(to, start, f));

        void Run(Answer a, LifeStart start, FrontierFace f)
        {
            LifeStart plain = start;
            plain.Way = Way.None;
            a.Plain.Run(plain);
            a.Taken.Run(start);
            Spread(a, f, narrow);

            LifeStart way = start;
            way.Way = Way.Save;
            trailLives.Run(way);
            for (int y = 0; y < Row; y++) a.Save[y] = trailLives.Middle(y);
            way.Way = Way.Build;
            trailLives.Run(way);
            for (int y = 0; y < Row; y++)
            {
                a.Build[y] = trailLives.Middle(y, 0.5f, true);
                a.Open[y] = (float)trailLives.OnShare(y);
            }
        }

        /// <summary>
        /// Finds each of the hundred its place across the face, year by year: together they walk off to the right as time passes, and spread
        /// most where most of them stand at one height, so the crowd is widest and brightest where most end up.
        /// </summary>
        static void Spread(Answer a, FrontierFace f, bool narrow)
        {
            const float step = 0.056f, near = 0.13f;
            float[] x = new float[Hundred], y = new float[Hundred], want = new float[Hundred];
            float size = Mathf.Min(1, f.Half / 0.2f), room = 0.0050f * size, home = f.Home;
            for (int year = 0; year < Row; year++)
            {
                float gone = 1 - Mathf.Exp(-year / 7f), middle = home + (narrow ? 0.036f * size : 0.66f * f.Half + 0.02f * size) * gone, wide = (0.006f + (narrow ? 0.040f : 0.050f) * gone) * size;
                for (int i = 0; i < Hundred; i++) y[i] = a.Taken.Own(a.Taken.Shown[i], year);
                float most = 0;
                for (int i = 0; i < Hundred; i++)
                {
                    float n = 0;
                    for (int j = 0; j < Hundred; j++)
                    {
                        float d = (y[i] - y[j]) / near;
                        n += Mathf.Exp(-d * d);
                    }

                    want[i] = n;
                    most = Mathf.Max(most, n);
                }

                for (int i = 0; i < Hundred; i++)
                {
                    float side = 2 * (float)((i * 0.6180339887498949 + 0.31) % 1.0) - 1;
                    x[i] = year == 0 ? home : middle + wide * (0.10f + 0.90f * Mathf.Pow(want[i] / most, 0.8f)) * side;
                }

                // nobody stands on another
                for (int pass = 0; pass < 12 && year > 0; pass++)
                {
                    for (int i = 0; i < Hundred; i++)
                    {
                        for (int j = i + 1; j < Hundred; j++)
                        {
                            float dy = (y[i] - y[j]) * step;
                            if (dy > room || dy < -room) continue;
                            float dx = x[i] - x[j], gap = Mathf.Sqrt(room * room - dy * dy) * Mathf.Min(1, 0.3f + gone);
                            if (dx > gap || dx < -gap) continue;
                            float push = 0.35f * (gap - Mathf.Abs(dx)) * (dx > 0 || dx == 0 && i > j ? 1 : -1);
                            x[i] += push;
                            x[j] -= push;
                        }
                    }
                }

                for (int i = 0; i < Hundred; i++) a.Across[i * Row + year] = Mathf.Clamp(x[i], -0.97f * f.Half, 0.97f * f.Half);
            }
        }

        static float Gold(float s) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.7f, 3.05f, s));

        /// <summary>The hundred below a million: plain, for nobody knows what they will live from; and the same as deep as the eye knows it: what glows, and thin lines, turn white in the paler one.</summary>
        static readonly Color Below = FrontierLaw.People, Deep = FrontierLaw.People.linear;

        /// <summary>Plain for what is worked for, gold above a million.</summary>
        static Color Tint(float s) => Color.Lerp(Deep, FrontierLaw.Capital, Gold(s));

        /// <summary>The hundred where the year puts them, and the prints of the years they walked.</summary>
        void Crowds(float ahead)
        {
            bool on = spread > 0.004f;
            printDraw.enabled = glowDraw.enabled = beadDraw.enabled = on;
            if (!on) return;
            // the land's light dims with the crowd: theirs does not
            float full = 1 / ownLight;
            FrontierFlows.SetAlpha(beadLight, spread * full);
            FrontierFlows.SetAlpha(glowLight, spread * full);
            FrontierFlows.SetAlpha(printLight, spread * full);
            FrontierLife lives = front.Taken;
            float t = (float)(FlowClock.Seconds % 3600), goal = FrontierState.Goal, dt = 4 * GraphTime.Delta;
            // once nobody walks or lights up they only stroll, and a third of the frames is enough
            bool quiet = !crowdLit && crowdYear == ahead && crowdGoal == goal && crowdAnswer == AnswerVersion && crowdLift == land.Lift;
            if (quiet && Time.frameCount % 3 != 0) return;
            crowdYear = ahead;
            crowdGoal = goal;
            crowdAnswer = AnswerVersion;
            crowdLift = land.Lift;
            int y = Mathf.Min(FrontierLife.Horizon - 1, (int)ahead);
            float f = ahead - y, big = Mathf.Lerp(1.1f, 0.75f, Mathf.InverseLerp(0.5f, 2.0f, FrontierRoot.Distance));
            bool relit = false;
            beads.Clear();
            glows.Clear();
            for (int i = 0; i < Hundred; i++)
            {
                int life = lives.Shown[i];
                bool alive = ahead < lives.Left[i];
                // where a life ends, its light goes out and stays
                float now = alive ? ahead : lives.Left[i];
                int year = alive ? y : Mathf.Min(FrontierLife.Horizon - 1, (int)now);
                float s = lives.Own(life, now), across = Mathf.Lerp(front.Across[i * Row + year], front.Across[i * Row + year + 1], alive ? f : now - year);
                bool bright = goal > 0 ? s >= goal : front.Way == Way.None || lives.On(life, ahead);
                // they never stand still: each strolls about its place
                if (alive)
                {
                    across += 0.0014f * Mathf.Sin(t * (0.35f + 0.3f * phase[i]) + 40 * phase[i]);
                    s += 0.012f * Mathf.Sin(t * (0.5f + 0.3f * phase[i]) + 90 * phase[i]);
                }

                float was = lit[i];
                lit[i] = Mathf.MoveTowards(was, !alive ? 0.03f : bright ? 1 : 0.12f, dt);
                relit |= was != lit[i];
                steps[i] = s;
                hung[i] = Hung(across, s, now);
                packed[i] = lit[i];
            }

            // on a narrow peak they stand so close that their halos would add up to one glare: where many are near, each gives less
            const float Near = 0.0075f, Room = 3;
            float tall = FrontierLaw.StepHeight * land.Lift;
            for (int i = 0; i < Hundred; i++)
            {
                for (int j = i + 1; j < Hundred; j++)
                {
                    float side = hung[i].U - hung[j].U, over = (steps[i] - steps[j]) * tall, by = 1 - (side * side + over * over) / (Near * Near);
                    if (by <= 0) continue;
                    packed[i] += by * by * lit[j];
                    packed[j] += by * by * lit[i];
                }
            }

            for (int i = 0; i < Hundred; i++)
            {
                FlowEnd at = hung[i];
                float s = steps[i], soft = Room / Mathf.Max(Room, packed[i]), light = lit[i] * (0.93f + 0.14f * Mathf.Sin(t * 1.3f + 60 * phase[i]));
                float size = big * (0.88f + 0.3f * phase[(i * 7 + 13) % Hundred]), body = light * Mathf.Sqrt(soft);
                Color c = Color.Lerp(Below, FrontierLaw.Capital, Gold(s));
                beads.Dot(at, at, c, 1.15f * body, 4.3f * size);
                beads.Dot(at, at, Color.white, 1.1f * body, 1.7f * size);
                c = Tint(s);
                light *= soft;
                glows.Dot(at, at, c, 0.24f * light, 9 * size);
                glows.Dot(at, at, c, 0.075f * light, 16 * size);
                glows.Dot(at, at, c, 0.026f * light, 30 * size);
            }

            beads.Upload();
            glows.Upload();
            crowdLit = relit;

            // the prints lie there from the start, in the order of the years: only as many are shown as have gone by
            if (printsAnswer != AnswerVersion || relit && ++printsWait >= 6 || printsLate && !relit)
            {
                Lay(lives);
                printsAnswer = AnswerVersion;
                printsWait = 0;
                printsLate = relit;
            }

            prints.Show(Hundred * Mathf.Max(0, Mathf.CeilToInt(2 * ahead) - 1));
        }

        /// <summary>The prints of the hundred, one each half year.</summary>
        void Lay(FrontierLife lives)
        {
            prints.Clear();
            for (int k = 1; k < 2 * FrontierLife.Horizon; k++)
            {
                float year = 0.5f * k, half = 0.5f * (k & 1);
                int from = k / 2;
                for (int i = 0; i < Hundred; i++)
                {
                    float s = lives.Own(lives.Shown[i], year);
                    if (year > lives.Left[i])
                    {
                        // a place in the row is kept, dark
                        prints.Dot(hung[i], hung[i], Color.black, 0, 0);
                        continue;
                    }

                    FlowEnd at = Hung(Mathf.Lerp(front.Across[i * Row + from], front.Across[i * Row + Mathf.Min(from + 1, Row - 1)], half), s, year);
                    prints.Dot(at, at, Color.Lerp(Below, FrontierLaw.Capital, Gold(s)), 0.42f * lit[i], half > 0 ? 1.2f : 1.9f);
                }
            }

            prints.Upload();
        }

        int printsAnswer = -1, printsWait, crowdAnswer = -1;
        float crowdYear, crowdGoal, crowdLift;
        bool printsLate, crowdLit;

        // ---------------------------------------------------------------- behind and ahead

        /// <summary>
        /// Their life so far, from the open water to their feet; and the three ways up, each with lights that go it. Saving is long and gentle, one
        /// print a year, and one light that takes its time; building is steep, nine set out together and as many fall back as companies close;
        /// being seen leads straight up the lantern's string, with nothing beneath, and most of its lights go out on the way. All of them fade
        /// where a life of that age probably ends.
        /// </summary>
        void Trails()
        {
            bool on = trailShown > 0.004f || pastShown > 0.004f;
            trailDraw.enabled = lightDraw.enabled = on;
            if (!on) return;
            float t = (float)(FlowClock.Seconds % 3600);
            FrontierFlows.SetAlpha(trailLight, 1 / ownLight);
            FrontierFlows.SetAlpha(walkLight, 1 / ownLight);
            bool settled = Settle();
            if (!settled || laidTrail != trailShown || laidPast != pastShown || laidAsking != asking)
            {
                laidTrail = trailShown;
                laidPast = pastShown;
                laidAsking = asking;
                trails.Clear();
                for (int a = 0; a < pastYears; a++)
                {
                    bool ten = a > 0 && a % 10 == 0;
                    trails.Dot(past[a], past[a], Behind, pastShown * (ten ? 1.15f : 0.45f), ten ? 3.6f : 2.0f);
                }

                if (trailShown > 0.004f) Ways();
                trails.Upload();
            }

            // what moves on them
            marks = walkers;
            walkers.Clear();
            float walk = t * 6 % (pastYears + 26);
            for (int a = Mathf.Max(0, (int)walk - 5); a < Mathf.Min(pastYears, (int)walk + 6); a++)
                walkers.Dot(past[a], past[a], Behind, pastShown * Mathf.Exp(-Mathf.Abs(a - walk) * 0.55f), 2.6f);
            if (trailShown > 0.004f)
            {
                Saver(t);
                Builders(t);
                Seekers(t);
            }

            walkers.Upload();
        }

        static readonly Color Behind = new Color(0.76f, 0.80f, 0.88f);

        /// <summary>How brightly a way is drawn: all alike until one is chosen; with the panel closed only the one chosen stays.</summary>
        float Lit(Way way) => trailShown * (FrontierYou.Way == way ? 1.3f - 0.4f * (1 - asking) : asking * (FrontierYou.Way == Way.None ? 1 : 0.16f));

        /// <summary>Where the marks of a moment go: what lies still is laid once, what moves again every frame.</summary>
        FrontierMarks marks;

        /// <summary>A print on the ground in a soft glow of its colour.</summary>
        void Print(in FlowEnd at, Color c, float light, float sizePx)
        {
            marks.Dot(at, at, c, 0.030f * light, 4.4f * sizePx);
            marks.Dot(at, at, c, 0.050f * light, 3.1f * sizePx);
            marks.Dot(at, at, c, 0.090f * light, 2.1f * sizePx);
            marks.Dot(at, at, Color.Lerp(c, Color.white, 0.18f), light, sizePx);
        }

        /// <summary>A light on its way from one place to another; at rest when they are the same.</summary>
        void Walker(in FlowEnd at, in FlowEnd to, Color c, float light)
        {
            marks.Dot(at, at, c, 0.030f * light, 25);
            marks.Dot(at, at, c, 0.060f * light, 17);
            marks.Dot(at, at, c, 0.12f * light, 11.5f);
            marks.Dot(at, at, c, 0.20f * light, 7.5f);
            marks.Dot(at, to, Color.Lerp(c, Color.white, 0.75f), 1.5f * light, 3.8f, streak: at.Steps != to.Steps, place: at.Steps != to.Steps ? 0.5f : 0);
        }

        /// <summary>What lies still of the ways.</summary>
        void Ways()
        {
            marks = trails;
            float light = Lit(Way.Save);
            for (int y = 1; y < Row; y++)
            {
                if (still[y] > 0.05f) Print(save[y], Tint(save[y].Steps), light * Mathf.Clamp01(0.4f * y) * still[y], y % 5 == 0 ? 4.6f : 3.2f);
            }

            light = Lit(Way.Build);
            for (int i = 0; i < Companies; i++)
            {
                int last = strandEnd[i];
                for (int y = 1; y <= last; y++)
                {
                    // the fan is narrow at its foot: there each gives little light, so that all of them together give enough
                    FlowEnd from1 = strand[i, y - 1], here = strand[i, y];
                    Color c = Tint(here.Steps);
                    float shine = light * still[y] * Mathf.Clamp01(0.12f + 0.16f * y);
                    trails.Dot(from1, here, c, 0.17f * shine, 6.5f, streak: true);
                    trails.Dot(from1, here, c, 2.2f * shine, 2.4f, streak: true);
                }

                if (last == 0) continue;
                FlowEnd end = strand[i, last];
                trails.Dot(end, end, Tint(end.Steps), 1.1f * light * still[last], last >= lifeEnd ? 5.5f : 3.8f);
                trails.Dot(end, end, Tint(end.Steps), 0.20f * light * still[last], last >= lifeEnd ? 13 : 9);
            }

            light = Lit(Way.Seen);
            const int beads = 15;
            float from = SeenFrom, to = Top;
            for (int i = 1; i < beads; i++)
            {
                float k = i / (float)beads;
                FlowEnd at = FlowEnd.At(face.Tile, stand.x, stand.y, Mathf.Lerp(from, to, k));
                trails.Dot(at, at, FrontierLaw.Attention, light * Mathf.Lerp(0.75f, 0.30f, k), 2.3f);
            }

            Print(FlowEnd.At(face.Tile, stand.x, stand.y, to), FrontierLaw.Attention, light * 0.95f, 4.8f);
        }

        /// <summary>One light goes the long way, a year in a little under half a second.</summary>
        void Saver(float t)
        {
            const float pace = 2.4f, rest = 3;
            float walk = t % (lifeEnd / pace + rest) * pace;
            if (walk > lifeEnd) return;
            int y = Mathf.Min(Row - 2, (int)walk);
            FlowEnd at = Between(save[y], save[y + 1], walk - y);
            Walker(at, at, Tint(at.Steps), Lit(Way.Save) * Mathf.Clamp01(walk) * Mathf.Clamp01(lifeEnd + 0.5f - walk));
        }

        /// <summary>Companies set out one after another; where one closes, its light falls back to the water.</summary>
        void Builders(float t)
        {
            const float pace = 4.2f, apart = 0.22f, round = FrontierLife.Horizon / pace + Companies * apart + 3, fall = 1.3f;
            float light = Lit(Way.Build);
            for (int i = 0; i < Companies; i++)
            {
                int last = strandEnd[i];
                float run = t % round - Turn(i) * apart, year = run * pace, done = run - last / pace;
                if (run < 0 || last == 0) continue;
                FlowEnd end = strand[i, last];
                if (year <= last)
                {
                    int y = Mathf.Min(last - 1, (int)year), z = Mathf.Min(last - 1, (int)(year + 0.8f));
                    FlowEnd at = Between(strand[i, y], strand[i, y + 1], year - y), to = Between(strand[i, z], strand[i, z + 1], Mathf.Min(1, year + 0.8f - z));
                    Walker(at, to, Tint(at.Steps), light * Mathf.Clamp01(0.1f + 0.15f * year));
                }
                else if (last >= lifeEnd) Walker(end, end, Tint(end.Steps), 1.4f * light * Mathf.Clamp01(1 - done / 3));
                else if (done < fall)
                {
                    float drop = 1.5f * done * done;
                    Walker(FlowEnd.At(end.Tile, end.U, end.V, end.Steps - drop), FlowEnd.At(end.Tile, end.U, end.V, end.Steps - drop - 0.1f), Deep, 0.8f * light * (1 - done / fall));
                }
            }
        }

        /// <summary>Lights rise from the lantern; few come near the top.</summary>
        void Seekers(float t)
        {
            const int lights = 26;
            float light = Lit(Way.Seen), from = SeenFrom, to = Top;
            for (int i = 0; i < lights; i++)
            {
                float life = (t * 0.10f * (0.7f + 0.6f * phase[i]) + phase[i + 44]) % 1, end = 0.08f + 0.92f * Mathf.Pow(phase[i + 22], 2.4f);
                float fade = Mathf.SmoothStep(0, 1, (1 - life) * 4) * Mathf.SmoothStep(0, 1, life * 8);
                FlowEnd at = FlowEnd.At(face.Tile, stand.x, stand.y, Mathf.Lerp(from, to, life * end));
                walkers.Dot(at, at, FrontierLaw.Attention, 1.2f * light * fade, 3.2f);
            }
        }

        static FlowEnd Between(in FlowEnd a, in FlowEnd b, float k) =>
            FlowEnd.At(a.Tile, a.U + (b.U - a.U) * k, a.V + (b.V - a.V) * k, a.Steps + (b.Steps - a.Steps) * k);

        /// <summary>Who goes on is spread over the fan, not at one side of it.</summary>
        static int Turn(int company) => (company * 4 + 2) % Companies;

        /// <summary>The company that goes on the longest: the way is named where it leads.</summary>
        const int Longest = 4;

        /// <summary>The height the way "be seen" sets out from; and where it is named: 100,000 followers, or ten times what they have, up to a billion.</summary>
        float SeenFrom => Mathf.Max(FrontierYou.Followers < 1 ? atSteps : 0, FrontierLaw.Followers(FrontierYou.Followers));

        float Top => Mathf.Min(Mathf.Max(Crowd, FrontierLaw.Followers(FrontierYou.Followers) + 1), Mathf.Max(9, FrontierLaw.Followers(FrontierYou.Followers) + 0.3f));

        /// <summary>
        /// Lays the ways again when the lives have answered or the figure has moved: where each year of saving is, each year of each company, and
        /// each year behind. Says whether everything lay already.
        /// </summary>
        bool Settle()
        {
            bool same = settledAnswer == AnswerVersion && settledStand == stand && settledYear == curveYear && settledAge == FrontierYou.Age && settledWay == FrontierYou.Way && Mathf.Abs(settledPeak - peak) < 0.05f;
            if (!same)
            {
                settledAnswer = AnswerVersion;
                settledStand = stand;
                settledYear = curveYear;
                settledAge = FrontierYou.Age;
                settledWay = FrontierYou.Way;
                settledPeak = peak;
                lifeEnd = 2;
                for (int y = 0; y < Row; y++)
                {
                    still[y] = (float)rates.Alive(FrontierYou.Age, y);
                    if (still[y] > 0.35f) lifeEnd = Mathf.Max(2, y);
                }

                for (int i = 0; i < Companies; i++)
                {
                    int last = 0, order = Turn(i);
                    while (last < lifeEnd && front.Open[last + 1] * Companies > order) last++;
                    strandEnd[i] = last;
                    for (int y = 0; y <= last; y++)
                    {
                        float across = face.Home + (0.03f + 0.58f * i / (Companies - 1f)) * face.Half * Mathf.Pow(y / (float)FrontierLife.Horizon, 0.7f);
                        strand[i, y] = Hung(across, front.Build[y] + 0.14f * Mathf.Sqrt(y / (float)FrontierLife.Horizon) * (2 * phase[i] - 1), y);
                    }
                }

                Remember();
                saveWant = Widest();
                if (trailShown <= 0.004f) saveWide = saveWant;
            }

            if (Mathf.Abs(saveWide - saveWant) > 0.002f) saveWide = Mathf.Lerp(saveWide, saveWant, 1 - Mathf.Exp(-5 * GraphTime.Delta));
            else if (same) return true;
            else saveWide = saveWant;
            for (int y = 0; y < Row; y++) save[y] = Hung(SaveAcross(y, saveWide), front.Save[y], y);
            return false;
        }

        readonly FlowEnd[] save = new FlowEnd[Row], past = new FlowEnd[Oldest + 1];
        readonly FlowEnd[,] strand = new FlowEnd[Companies, Row];
        readonly int[] strandEnd = new int[Companies];

        /// <summary>The share of people of the viewer's age still alive in each year ahead, and the last year most of them see.</summary>
        readonly float[] still = new float[Row];

        int lifeEnd = Row - 1, pastYears, settledAnswer = -1;
        Way settledWay;
        Vector2 settledStand;
        float settledYear, settledAge, settledPeak, laidTrail = -1, laidPast = -1, laidAsking = -1, saveWide = 1.28f, saveWant = 1.28f;

        /// <summary>Across the face: saving goes the long way to the right.</summary>
        float SaveAcross(float years, float wide) => face.Home + wide * face.Half * years / FrontierLife.Horizon;

        /// <summary>
        /// How far to the right saving can lead before the land falls back there: it is to end on the hill that stands before the viewer, not on
        /// the next one behind it.
        /// </summary>
        float Widest()
        {
            float least = float.PositiveInfinity, best = 1.28f;
            for (int k = 0; k <= 8; k++)
            {
                float wide = Mathf.Lerp(1.28f, 0.72f, k / 8f), steep = 0;
                for (int y = 4; y + 3 < Row; y++)
                {
                    float a = SaveAcross(y, wide), b = SaveAcross(y + 3, wide);
                    steep = Mathf.Max(steep, (face.Over(b / face.Half, RankAt(front.Save[y + 3])).y - face.Over(a / face.Half, RankAt(front.Save[y])).y) / (b - a));
                }

                float cost = 2.2f * Mathf.Max(0, steep - 0.7f) + (1.28f - wide);
                if (cost >= least) continue;
                least = cost;
                best = wide;
            }

            return best;
        }

        /// <summary>
        /// Where a typical life that got here stood at each age: it comes in over the open water, where one owns nothing, reaches the shore as one
        /// starts to earn, and climbs to the feet. What it owned is evened out over some years, for no life is known by the year. The path is a
        /// string pulled taut before the land: never behind it, never longer than it must be.
        /// </summary>
        void Remember()
        {
            const int wide = 5, pulls = 90;
            int n = pastYears = Mathf.Clamp(Mathf.RoundToInt(FrontierYou.Age), 1, Oldest);
            double now = rates.Past(FrontierYou.Age);
            float here = FrontierLaw.Money(FrontierYou.Wealth);
            for (int a = 0; a <= n; a++)
            {
                float sum = 0, of = 0;
                for (int d = -wide; d <= wide; d++)
                {
                    double own = now > 0 ? Math.Min(1, Math.Max(0, rates.Past(Mathf.Clamp(a + d, 0, FrontierYou.Age)) / now)) : 0;
                    float w = wide + 1 - Mathf.Abs(d);
                    sum += w * FrontierLaw.Money(Math.Max(0, FrontierYou.Wealth) * own);
                    of += w;
                }

                owned[a] = Mathf.Lerp(sum / of, here, Mathf.SmoothStep(0, 1, (a - n + wide) / (float)wide));
                float x = PastAcross(a), v = face.Over(Mathf.Max(-1, x / face.Half), RankAt(owned[a])).y;
                clear[a] = face.Water(face.Middle + x, v) - 0.004f;
                pulled[a] = clear[a] - 0.02f;
            }

            pulled[0] = clear[0] - 0.03f;
            clear[n] = pulled[n] = stand.y;
            for (int pass = 0; pass < pulls; pass++)
            {
                for (int a = 1; a < n; a++) pulled[a] = Mathf.Min(clear[a], 0.5f * (pulled[a - 1] + pulled[a + 1]));
                for (int a = n - 1; a > 0; a--) pulled[a] = Mathf.Min(clear[a], 0.5f * (pulled[a - 1] + pulled[a + 1]));
            }

            for (int a = 0; a <= n; a++) past[a] = FlowEnd.At(face.Tile, face.Middle + PastAcross(a), pulled[a], owned[a]);
        }

        float PastAcross(int age) => face.Home - 0.56f * face.Half * (1 - age / (float)pastYears);

        readonly float[] owned = new float[Oldest + 1], clear = new float[Oldest + 1], pulled = new float[Oldest + 1];

        // ---------------------------------------------------------------- words

        static Vector3 World(in FlowEnd e) => FrontierRoot.WorldAt(e.Tile, e.U, e.V, e.Steps);

        void Words(LabelSystem system, UnityEngine.Camera eye, float ahead)
        {
            bool changed = false, later = Mathf.Abs(FrontierRoot.Year - FrontierState.Today) > 1.5f || ahead > 0.5f;
            float d = FrontierRoot.Distance, scale = LabelSystem.UiScale;
            if (drawnVersion != FrontierYou.Version)
            {
                drawnVersion = FrontierYou.Version;
                drawnYear = -1;
                float year = FrontierState.Today;
                Rank = $": more than {Percent(FrontierYou.Above(land, FrontierYou.Zone, FrontierYou.Wealth, year))} of {In(land.Zones[FrontierYou.Zone])}, {Percent(FrontierYou.AboveWorld(land, FrontierYou.Wealth, year))} of the world";
                system.SetText(lampLabel, $"more followers than {Percent(1 - rates.WatchedMore(FrontierYou.Followers))} of people");
                system.SetText(seenLabel, Named("Be seen", "costs privacy", Rare(Math.Pow(10, Top), "gets to the top")));
                youSide = 0;
            }

            // among the hundred its name beside the figure is enough, and among people, beside the beam, where the rivers fill the ground; else the
            // whole line stands under its feet, clear of the ruler and of the ways. A tall screen has no room for it: there the panel says it
            bool tall = ScreenLayout.IsPortrait, close = d < 0.012f;
            int side = close ? 3 : tall ? -2 : later ? -1 : 1;
            if (youSide != side || youLater != later || youTall != tall)
            {
                youSide = side;
                youLater = later;
                youTall = tall;
                youLabel.Align = side > 0 ? TMPro.TextAlignmentOptions.Left : TMPro.TextAlignmentOptions.Right;
                youLabel.PixelOffset = side == 3 ? new Vector2(12, 14) : side == 1 ? new Vector2(12, -30) : side == -2 ? new Vector2(-12, 66) : new Vector2(-20, -4);
                changed = true;
                // the space makes the label read its side again
                system.SetText(youLabel, (later ? "<b>You</b>, today" : close || tall ? "<b>You</b>" : "<b>You</b>" + Rank) + (side > 0 ? " " : ""));
                buildLabel.PixelOffset = new Vector2(16, tall ? 20 : 8);
                // the trail of saving ends at a tall screen's edge
                saveLabel.Align = tall ? TMPro.TextAlignmentOptions.Right : TMPro.TextAlignmentOptions.Left;
                saveLabel.PixelOffset = tall ? new Vector2(30, 32) : new Vector2(16, 0);
                system.SetText(saveLabel, Named("Save", "costs time", "a little every month") + (tall ? " " : ""));
            }

            changed |= Put(youLabel, Clear(eye, close ? crown : feet), shown > 0.5f && glide < 0.05f);
            changed |= Put(saidLabel, feet, FrontierState.Placing && shown > 0.5f && glide < 0.05f && d > 0.05f && d < 2 && Time.unscaledTime < saidUntil && !later && !tall);
            changed |= Put(lampLabel, lampAt, shown > 0.5f && FrontierYou.Followers >= 1 && d < 2 && d > 0.1f && !later);

            // the ways, named where they lead
            bool ways = trailShown > 0.45f && answered, saves = ways && Lit(Way.Save) > 0.3f, builds = ways && Lit(Way.Build) > 0.3f && strandEnd[Longest] > 0, seen = ways && Lit(Way.Seen) > 0.3f;
            changed |= Put(saveLabel, saves ? World(save[lifeEnd]) : saveLabel.Data, saves);
            changed |= Put(buildLabel, builds ? World(strand[Longest, strandEnd[Longest]]) : buildLabel.Data, builds);
            changed |= Put(seenLabel, seen ? Highest(eye) : seenLabel.Data, seen);

            // the life so far
            bool behind = pastShown > 0.45f && pastYears >= 14;
            for (int i = 0; i < ageLabels.Length; i++)
            {
                int a = 10 * (i + 1);
                bool on = behind && a < pastYears - 2;
                changed |= Put(ageLabels[i], on ? World(past[a]) : ageLabels[i].Data, on);
            }

            Vector3 start = default;
            if (behind)
            {
                // beside its beginning, or beside the first of it that stands in the picture
                for (int a = 0; a < pastYears - 4; a++)
                {
                    start = eye.WorldToScreenPoint(World(past[a]));
                    if (start.x > (tall ? 145 : 190) * scale && start.y > (tall ? Sheet * eye.pixelHeight + 30 * scale : 150 * scale)) break;
                }
            }

            changed |= Put(pastLabel, behind ? Before(eye, start) : pastLabel.Data, behind);
            changed |= Groups(system, eye, ahead);
            Reached(ahead);
            if (changed) system.MarkDirty();
        }

        /// <summary>
        /// The place of a label on top, no nearer to the eye than its letters can be drawn: Unity cannot turn round a matrix as small as theirs
        /// would be there, and they would vanish.
        /// </summary>
        static Vector3 Clear(UnityEngine.Camera eye, Vector3 at)
        {
            const float least = 0.014f;
            Vector3 from = eye.transform.position, to = at - from;
            float depth = Vector3.Dot(to, eye.transform.forward);
            return depth > 0 && depth < least ? from + to * (least / depth) : at;
        }

        /// <summary>"≈1 in 3,100 gets to the top": how rare it is to have more followers than a number.</summary>
        string Rare(double followers, string does)
        {
            double share = rates.WatchedMore(followers);
            return share < 1e-8 ? $"almost nobody {does}" : $"≈{OneIn(followers)} {does}";
        }

        string OneIn(double followers)
        {
            double n = 1 / Math.Max(1e-9, rates.WatchedMore(followers)), p = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(n)) - 1));
            return "1 in " + (Math.Round(n / p) * p).ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>What the viewer's place means, to be read after a name: "more than 52% of the United States, 88% of the world".</summary>
        public string Rank { get; private set; } = "";

        int youSide;
        bool youLater, youTall;

        /// <summary>The top of the lantern's string, or the highest place of it that stands clear of the view's name, over the lantern.</summary>
        Vector3 Highest(UnityEngine.Camera eye)
        {
            float limit = (ScreenLayout.IsPortrait ? 0.76f : 0.83f) * eye.pixelHeight, lo = 0, hi = Top;
            if (!ScreenLayout.IsPortrait) limit = Mathf.Clamp(eye.WorldToScreenPoint(lampAt).y + 64 * LabelSystem.UiScale, 0.71f * eye.pixelHeight, limit);
            Vector3 At(float s) => FrontierRoot.WorldAt(face.Tile, stand.x, stand.y, s);
            if (eye.WorldToScreenPoint(At(hi)).y <= limit) return At(hi);
            for (int i = 0; i < 12; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (eye.WorldToScreenPoint(At(mid)).y < limit) lo = mid;
                else hi = mid;
            }

            return At(lo);
        }

        /// <summary>A place on the screen just before the eye: a sign the main font lacks is drawn by another, which a hill in front would hide.</summary>
        static Vector3 Before(UnityEngine.Camera eye, Vector3 screen) => eye.ScreenToWorldPoint(new Vector3(screen.x, screen.y, screen.z > 0 ? 4 * eye.nearClipPlane : screen.z));

        /// <summary>The hundred counted by where they stand: a column of numbers beside them, each at the height of its group.</summary>
        bool Groups(LabelSystem system, UnityEngine.Camera eye, float ahead)
        {
            bool changed = false, count = spread > 0.4f;
            int shownYear = Mathf.RoundToInt(ahead);
            if (count && (drawnYear != shownYear || countedGoal != FrontierState.Goal))
            {
                drawnYear = shownYear;
                Count(system, shownYear);
            }

            // nothing moves but their strolling: the column need not follow every frame
            Matrix4x4 view = eye.worldToCameraMatrix;
            if (count && columnShown && view == columnView && columnYear == ahead && Time.frameCount % 4 != 0) return false;
            columnShown = count;
            columnView = view;
            columnYear = ahead;
            float side = float.NegativeInfinity, scale = LabelSystem.UiScale, deep = 1, under = float.NegativeInfinity, all = 0, low = float.NaN;
            for (int i = 0; count && i < Hundred; i++)
            {
                screen[i] = eye.WorldToScreenPoint(World(hung[i]));
                side = Mathf.Max(side, screen[i].x);
                deep = screen[i].z;
                all += screen[i].y / Hundred;
            }

            count &= deep > 0;
            side = Rest(ref columnSide, side + 34 * scale, 4 * scale);
            // on a tall screen the panel covers the lowest of them: their number stands on its edge
            if (ScreenLayout.IsPortrait && FrontierState.Placing) under = Sheet * eye.pixelHeight + ((gone > 0 ? 50 : 20) - 43) * scale;
            for (int b = 0; b < 4; b++)
            {
                float sum = 0;
                int n = 0;
                for (int i = 0; count && i < Hundred; i++)
                {
                    if (steps[i] < bandFrom[b] || steps[i] >= bandFrom[b + 1] || ahead >= front.Taken.Left[i]) continue;
                    sum += screen[i].y;
                    n++;
                }

                bool on = n > 0 && bandCount[b] > 0;
                if (on) under = Mathf.Max(Rest(ref columnRow[b], sum / n, 3 * scale), under + 43 * scale);
                if (on && float.IsNaN(low)) low = under;
                changed |= Put(groupLabels[b], on ? Before(eye, new Vector3(side, under, deep)) : groupLabels[b].Data, on);
            }

            if (float.IsNaN(low)) low = under = all;
            changed |= Put(goneLabel, count && gone > 0 ? Before(eye, new Vector3(side, low - 30 * scale, deep)) : goneLabel.Data, count && gone > 0);
            return changed | Put(headLabel, count ? Before(eye, new Vector3(side, under + (Abroad && narrow ? 46 : 36) * scale, deep)) : headLabel.Data, count);
        }

        Matrix4x4 columnView;
        float columnYear;
        bool columnShown;

        /// <summary>How many of the hundred do not live to see the year shown.</summary>
        int gone;

        float columnSide;
        readonly float[] columnRow = new float[4];

        /// <summary>A place that stays where it is until what it follows has moved further than a little: the column does not tremble with the hundred's strolling.</summary>
        static float Rest(ref float held, float at, float little)
        {
            if (!(Mathf.Abs(at - held) < little)) held = at;
            return held;
        }

        /// <summary>Says how many of the hundred stand above the viewer's goal in the year shown, or ever reach it when that is today; the ruler prints it.</summary>
        void Reached(float ahead)
        {
            if (FrontierState.Goal <= 0 || !answered || FrontierState.You == null)
            {
                if (reachedGoal > 0) FrontierState.GoalLine = null;
                reachedGoal = 0;
                return;
            }

            int year = Mathf.RoundToInt(FrontierState.Today + ahead);
            if (reachedGoal == FrontierState.Goal && reachedYear == year && reachedAnswer == AnswerVersion) return;
            reachedGoal = FrontierState.Goal;
            reachedYear = year;
            reachedAnswer = AnswerVersion;
            bool today = ahead < 0.5f;
            int n = today ? Mathf.RoundToInt(100 * (float)front.Taken.Ever(FrontierLife.Horizon, reachedGoal)) : Reach(front.Taken, year - FrontierState.Today, reachedGoal);
            FrontierState.GoalLine = $"≈{n} of 100 like you, by {(today ? 2050 : year)}" + (land.Zones[FrontierYou.Zone].id == "USA" ? "" : ". Odds from US records");
        }

        float reachedGoal;
        int reachedYear, reachedAnswer;

        static bool Put(LabelSpec s, Vector3 at, bool show)
        {
            bool changed = s.Hidden == show;
            s.Hidden = !show;
            if (show && (at - s.Data).sqrMagnitude > 1e-12f)
            {
                s.Data = at;
                changed = true;
            }

            return changed;
        }

        /// <summary>The round sum the hundred are counted against: the viewer's goal, or the first of a million, ten, a hundred that is well above them.</summary>
        double Round1
        {
            get
            {
                double w = Math.Max(3 * FrontierYou.Wealth, FrontierYou.Wealth + 40000 * FrontierYou.Scale(land, FrontierYou.Zone)), round = 1e4;
                while (round < 2 * w) round *= 10;
                return round;
            }
        }

        /// <summary>
        /// Counts the hundred by where they stand: below half, about here, a good step up, above a round sum. A goal of the viewer's takes the
        /// place of the round sum, so that the column and the ruler say the same.
        /// </summary>
        void Count(LabelSystem system, int ahead)
        {
            double w = FrontierYou.Wealth, scale = FrontierYou.Scale(land, FrontierYou.Zone), round = Round1;
            // who owes counts from there: more debt, still in debt, out of it
            double half = w > 0 ? 0.5 * w : 1.5 * w - 2000 * scale, up = w < 0 ? 0 : Math.Max(3 * w, w + 40000 * scale);
            bandFrom[0] = float.NegativeInfinity;
            bandFrom[1] = FrontierLaw.Money(half);
            bandFrom[2] = FrontierLaw.Money(up);
            bandFrom[3] = FrontierLaw.Money(round);
            bandFrom[4] = float.PositiveInfinity;
            countedGoal = FrontierState.Goal;
            if (countedGoal > Mathf.Max(0, bandFrom[1]))
            {
                double p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(1, FrontierLaw.Dollars(countedGoal)))) - 1);
                round = Math.Round(FrontierLaw.Dollars(countedGoal) / p) * p;
                bandFrom[3] = countedGoal;
                bandFrom[2] = Mathf.Min(bandFrom[2], countedGoal);
            }

            for (int b = 0; b < 4; b++) bandCount[b] = 0;
            gone = 0;
            for (int i = 0; i < Hundred; i++)
            {
                if (ahead >= front.Taken.Left[i])
                {
                    gone++;
                    continue;
                }

                float s = front.Taken.Own(front.Taken.Shown[i], ahead);
                int b = 0;
                while (b < 3 && s >= bandFrom[b + 1]) b++;
                bandCount[b]++;
            }

            string plain = Hex(GraphStyle.Text), gold = Hex(FrontierLaw.Gilt);
            string less = w > 0 ? "own less than half" : w < 0 ? "owe more than you" : "in debt", same = w < 0 ? "still in debt" : "stand about here", more = w < 0 ? "out of debt" : "a good step up";
            string Number(int b, string c) => $"<size=150%><b><color=#{c}>{bandCount[b]}</color></b></size>";
            system.SetText(groupLabels[0], $"{Number(0, plain)} {less}");
            system.SetText(groupLabels[1], $"{Number(1, w >= 1e6 ? gold : plain)} {same}");
            system.SetText(groupLabels[2], $"{Number(2, up >= 1e6 ? gold : plain)} {more}");
            system.SetText(groupLabels[3], $"{Number(3, round >= 1e6 ? gold : plain)} above {Words(round)}");
            system.SetText(goneLabel, $"{gone} no longer alive");
            system.SetText(headLabel, $"≈ In {ahead} {(ahead == 1 ? "year" : "years")}, of 100 like you{(Abroad && !narrow ? " (odds from US records)" : "")}:{(Abroad && narrow ? "\nodds from US records" : "")}");
        }

        float countedGoal;

        /// <summary>The rates are American; for every other land the heading over the counts says so.</summary>
        bool Abroad => FrontierYou.Zone >= 0 && land.Zones[FrontierYou.Zone].id != "USA";

        /// <summary>What a way changes by a year, what it takes, and what goes wrong with it, for the panel.</summary>
        public string Says(Way way, float years)
        {
            if (!answered || front.Way != way) return "";
            CultureInfo c = CultureInfo.InvariantCulture;
            double round = Round1, scale = FrontierYou.Scale(land, FrontierYou.Zone), pay = FrontierYou.IncomeOr(land), take = pay * rates.AfterTax(pay / scale);
            float to = FrontierLaw.Money(round);
            int with = Reach(front.Taken, years, to), without = Reach(front.Plain, years, to), year = Mathf.RoundToInt(FrontierState.Today + years);
            string Money(double v)
            {
                double p = Math.Pow(10, Math.Max(0, Math.Floor(Math.Log10(Math.Max(1, Math.Abs(v)))) - 1));
                return Words(Math.Round(v / p) * p);
            }

            string owns = Money(FrontierLaw.Dollars(front.Taken.Middle(Mathf.RoundToInt(years)))), otherwise = Money(FrontierLaw.Dollars(front.Plain.Middle(Mathf.RoundToInt(years))));
            string first = Math.Abs(with - without) > 1 ? $"<b>≈{with}</b> instead of {without} of 100 reach {Words(round)} by {year}."
                : $"The middle one owns <b>≈{owns}</b> by {year}, {(owns == otherwise ? "with or without it" : "not " + otherwise)}.";
            first = $"<color=#FFFFFF>{first}</color>";

            string Odds(string id) => rates.falls[id].odds.ToString(rates.falls[id].odds >= 10 ? "0" : "0.#", c) + "%";
            switch (way)
            {
                case Way.Save:
                    return $"{first}\nTakes {Money(FrontierLife.SaveMore * take / 12)} more a month.\nGoes wrong: laid off, {Odds("layoff")} a year.";
                case Way.Build:
                    return $"{first}\n{Math.Round(100 * (1 - front.Taken.OnShare(years)))} of 100 companies have closed by then.\nTakes {Money(Math.Max(5000 * scale, rates.One("firmCost") * Math.Max(0, FrontierYou.Wealth)))}, and {Money((1 - rates.One("firmCost", 1)) * pay / 12)} a month of pay at first.\nGoes wrong: {Odds("closure")} close in their first year.";
                case Way.Seen:
                {
                    LifeRates.Tier before = rates.fame.tiers[0], after = rates.fame.tiers[2];
                    string rare = Top > Crowd ? Cap(Rare(Math.Pow(10, Top), $"has {Words(Math.Round(Math.Pow(10, Top - Math.Floor(Top)), 1) * Math.Pow(10, Math.Floor(Top))).Substring(1)} followers.")) : $"<b>1 in {rates.One("oneIn").ToString("N0", c)} to {rates.One("oneIn", 1).ToString("N0", c)}</b> has 100,000 followers.";
                    return $"<color=#FFFFFF>{rare}</color>\nTakes {Math.Round(100 * rates.One("seenHours"))}% of your working time.\nThere, freedom falls from {before.freedom.ToString("0.0", c)} to {after.freedom.ToString("0.0", c)} of 4, and fear rises from {before.fear.ToString("0.0", c)} to {after.fear.ToString("0.0", c)} (judged by an AI model).";
                }
                case Way.Home:
                    return $"{first}\nTakes {Money(rates.One("home") * rates.One("home", 1) * pay)} at the start, and a loan of 30 years.\nGoes wrong: taken by the bank, {Odds("foreclosure")} a year.";
                case Way.Study:
                    return $"{first}\nTakes {Money((1 - rates.One("study", 3)) * pay / 12)} a month of pay for {rates.One("study").ToString("0", c)} years. Who finishes earns {Math.Round(10 * rates.One("study", 1)) * 10}% more.\nGoes wrong: ≈{Math.Round(100 * (1 - rates.One("study", 2)))} of 100 do not finish.";
                default:
                    return $"{first}\nThe same work pays {(FrontierYou.Start(land, rates).Move).ToString("0.#", c)} times as much there.\nOnly {(100 * rates.One("moveOdds")).ToString("0.#", c)}% of people live outside the land they were born in.";
            }
        }

        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        static int Reach(FrontierLife lives, float years, float s)
        {
            int n = 0;
            for (int i = 0; i < Hundred; i++) n += years < lives.Left[i] && lives.Own(lives.Shown[i], years) >= s ? 1 : 0;
            return n;
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>"$1 million", "$100,000".</summary>
        public static string Words(double dollars)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            string sign = dollars < 0 ? "-$" : "$";
            dollars = Math.Abs(dollars);
            if (dollars >= 1e12) return sign + (dollars / 1e12).ToString("0.#", c) + " trillion";
            if (dollars >= 1e9) return sign + (dollars / 1e9).ToString("0.#", c) + " billion";
            if (dollars >= 1e6) return sign + (dollars / 1e6).ToString("0.#", c) + " million";
            return sign + dollars.ToString("N0", c);
        }

        /// <summary>"38%", "99.6%": as many digits as it takes not to say all.</summary>
        public static string Percent(double share)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            double p = 100 * Math.Min(1, Math.Max(0, share));
            if (p < 99) return Math.Round(p).ToString("0", c) + "%";
            int digits = Math.Min(4, Math.Max(1, (int)Math.Ceiling(-Math.Log10(Math.Max(1e-9, 100 - p)))));
            double cut = Math.Pow(10, digits);
            return (Math.Floor(p * cut) / cut).ToString("0." + new string('#', digits), c) + "%";
        }

        /// <summary>A land's name in the middle of a sentence.</summary>
        static string In(FrontierLand.ZoneFacts z) => z.id == "USA" || z.id == "EU27" || z.id == "MEA" ? "the " + z.name : z.name;

        // ---------------------------------------------------------------- pictures

        /// <summary>A picture on a square of one, drawn over the hills: the figure is never lost behind one.</summary>
        (Transform, MeshRenderer, Material) Card(string name, Texture2D picture, int queue)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) });
            m.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            m.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
            Material light = new Material(Shader.Find("UI/Default")) { name = name, mainTexture = picture, renderQueue = queue };
            light.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            MeshRenderer r = AddMesh(name, m, light);
            return (r.transform, r, light);
        }

        static Texture2D Picture(string name, int w, int h, Func<float, float, float> alpha, Func<float, float, Color> colour = null)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            Color32[] px = new Color32[w * h];
            // every row for itself, on all cores: what paints them only reckons
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    float at = (x + 0.5f) / w, up = (y + 0.5f) / h;
                    Color c = colour?.Invoke(at, up) ?? Color.white;
                    c.a = Mathf.Clamp01(alpha(at, up));
                    px[y * w + x] = c;
                }
            });

            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>
        /// The viewer's head, from the side, in a glow of its own: blue as every head, cut in facets of four blues, deep at the back
        /// and pale toward the lamp at the upper left, inside a pale outline; the mind the palest in it. It fills the middle half of the square.
        /// </summary>
        static Texture2D FigurePicture()
        {
            // the viewer's head from the side, looking the way time runs, the mind in it; its neck's cut where the card holds the feet
            HeadShape head = HeadShapes.Get("man");
            head.MindSide(out Vector2 mind, out Vector2 half);
            const int Rows = 24;
            const float High = 0.36f, Foot = 0.25f;   // of the card, which is square
            List<Vector2> outline = new List<Vector2>();
            for (int i = 0; i <= Rows; i++)
            {
                head.Reaches(i / (float)Rows, out _, out float ahead);
                outline.Add(new Vector2(ahead, i / (float)Rows));
            }

            for (int i = Rows; i >= 0; i--)
            {
                head.Reaches(i / (float)Rows, out float back, out _);
                outline.Add(new Vector2(back, i / (float)Rows));
            }

            // in the card's measure: how far a point is from the outline, below zero inside
            float Off(float x, float y)
            {
                Vector2 p = new Vector2((x - 0.5f) / High, (y - Foot) / High);
                float near = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
                {
                    Vector2 a = outline[i], e = outline[j] - a, w = p - a;
                    near = Mathf.Min(near, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-9f, e.sqrMagnitude))).sqrMagnitude);
                    if (a.y > p.y != outline[j].y > p.y && p.x < a.x + (p.y - a.y) / (outline[j].y - a.y) * e.x) inside = !inside;
                }

                return (inside ? -1 : 1) * Mathf.Sqrt(near) * High * 4;
            }

            bool InMind(float x, float y) => new Vector2(((x - 0.5f) / High - mind.x) / half.x, ((y - Foot) / High - mind.y) / half.y).sqrMagnitude < 1;
            Vector2 eye = new Vector2((head.EyeL.z - 0.5f * (head.Front + head.Back)) / (head.Crown.y - head.Neck.y) - 0.04f, (head.EyeL.y - head.Neck.y) / (head.Crown.y - head.Neck.y));
            bool Palest(float x, float y) => InMind(x, y) && Off(x, y) < -0.03f || (new Vector2((x - 0.5f) / High, (y - Foot) / High) - eye).sqrMagnitude < 0.04f * 0.04f;

            // a dark rim sets it off from gold and from the shore's light
            float Rim(float d) => d < 0.02f ? 0 : 0.85f * Mathf.Exp(-Mathf.Pow((d - 0.08f) / 0.06f, 2));
            float Glow(float x, float y, float d)
            {
                float away = new Vector2((x - 0.5f) * 6, (y - 0.5f) * 4).magnitude;
                return (0.34f * Mathf.Exp(-Mathf.Max(d, 0) / 0.14f) + 0.10f * Mathf.Exp(-Mathf.Max(d, 0) / 0.4f)) * (1 - Mathf.SmoothStep(1.3f, 1.98f, away));
            }

            // the four blues of a head, from the deep to the pale; the edge paler still
            Color[] blues = { new Color32(24, 44, 132, 255), new Color32(40, 82, 196, 255), new Color32(66, 126, 255, 255), new Color32(112, 168, 255, 255) };
            Color pale = new Color32(164, 202, 255, 255), heart = new Color32(132, 184, 255, 255);

            // one tone for each facet of a net of triangles, more of the light ones toward the lamp
            Color Face(float x, float y)
            {
                Vector2 p = new Vector2((x - 0.5f) / High, (y - Foot) / High);
                float u = 6.5f * p.x + 3.25f * p.y, v = 6.5f * p.y;
                int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v), half = u - i > v - j ? 1 : 0;
                float lamp = 0.15f + 0.85f * p.y - 0.75f * p.x + 0.50f * (FrontierLand.Hash(i * 2 + half + 64, j + 64, 9u) - 0.5f);
                return blues[Mathf.Clamp((int)(lamp * 4), 0, 3)];
            }

            return Picture("YouFigure", 256, 256, (x, y) =>
            {
                float d = Off(x, y), edge = Mathf.Exp(-Mathf.Pow(d / 0.022f, 2));
                if (d < 0) return 1;
                return Mathf.Max(edge, 1 - (1 - Glow(x, y, d)) * (1 - Rim(d)));
            }, (x, y) =>
            {
                float d = Off(x, y), edge = Mathf.Exp(-Mathf.Pow(d / 0.022f, 2)), rim = Rim(d);
                if (d < 0) return Color.Lerp(Palest(x, y) ? heart : Face(x, y), pale, edge);
                // outside: a dark rim that sets it off, in a blue glow
                float glow = 0.5f * Glow(x, y, d) + edge;
                return Color.Lerp(Color.Lerp(blues[2], pale, edge), Color.black, rim / Mathf.Max(1e-3f, rim + glow));
            });
        }

        /// <summary>A thread of light that thins out upward.</summary>
        static Texture2D BeamPicture() => Picture("YouBeam", 32, 128, (x, y) =>
        {
            float off = Mathf.Abs(x - 0.5f) * 2;
            return (Mathf.Exp(-off * off * 70) + 0.14f * Mathf.Exp(-off * off * 6)) * (1 - Mathf.SmoothStep(0.45f, 1, y));
        });

        /// <summary>The same thread where it begins in the air.</summary>
        static Texture2D RisePicture() => Picture("YouBeamFoot", 32, 32, (x, y) =>
        {
            float off = Mathf.Abs(x - 0.5f) * 2;
            return (Mathf.Exp(-off * off * 70) + 0.14f * Mathf.Exp(-off * off * 6)) * Mathf.SmoothStep(0, 1, y);
        });

        /// <summary>A small light with a soft round of its own.</summary>
        static Texture2D LampPicture() => Picture("YouLamp", 64, 64, (x, y) =>
        {
            float r = 2 * new Vector2(x - 0.5f, y - 0.5f).magnitude;
            return (r < 0.24f ? 1 : 0.75f * Mathf.Exp(-(r - 0.24f) * 7)) * (1 - Mathf.SmoothStep(0.7f, 1, r));
        });
    }
}
