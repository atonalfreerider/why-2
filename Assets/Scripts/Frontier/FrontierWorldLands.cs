using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// How large the lands are in each of the possible worlds of the future's lens. A land that grows richer there than others is more often
    /// among those that gain power, and how far it may stray is what such shares have done since 1980 (<see cref="PowerShares"/>): of all
    /// worlds nine in ten lie between the ends that are said and drawn for a later year. In every world the shares are all of the world, so
    /// what one gains the others lack. The lands keep their neighbours: each world has its own layout, reckoned once.
    /// </summary>
    public sealed class FrontierWorldLands
    {
        /// <summary>Places on a tile's coast by which it is kept off the others, and the water that stays between two of them.</summary>
        const int Outline = 64;

        const float Water = 0.045f;

        /// <summary>Lands with less water between them than this pull and push each other when one grows.</summary>
        const float Touch = 0.42f;

        const int Pulls = 90, Pushes = 40, Fits = 8;

        /// <summary>How much of a land's luck with power is its luck with wealth (judged).</summary>
        const float Rich = 0.6f;

        static FrontierWorldLands now;
        static readonly Vector3[] stir = new Vector3[32];
        static readonly float[] shares = new float[32];
        static int shown = -1;
        static float sharesYear;

        readonly FrontierLand land;
        readonly int worlds, zones, tiles;
        readonly float[] strays;                              // world by world, land by land: how far its share lies from today's, in widths
        readonly Vector3[][] moves;                           // by world and tile, in the last year: where its centre goes, and nothing; null until reckoned
        readonly Vector2[][] coast;                           // places on every tile's coast, at the 2025 size
        readonly Vector2[] rest;                              // where the tiles lie as expected, and how large they are there
        readonly float[] size;
        readonly List<(int a, int b)> near = new List<(int, int)>();

        /// <summary>Worker thread: draws every world's shares. <paramref name="luck"/>: how much richer than expected a land is in a world at the end, log10.</summary>
        public FrontierWorldLands(FrontierLand land, int worlds, Func<int, int, float> luck)
        {
            this.land = land;
            this.worlds = worlds;
            zones = land.Zones.Count;
            tiles = land.Tiles.Count;
            strays = new float[worlds * zones];
            moves = new Vector3[worlds][];
            Draw(luck);

            coast = new Vector2[tiles][];
            rest = new Vector2[tiles];
            size = new float[tiles];
            float[] power = new float[PowerShares.Count + 1];
            power[0] = 1;
            for (int t = 0; t < tiles; t++)
            {
                rest[t] = land.Will(t, land.LastYear, power, out size[t], out _);
                coast[t] = Places(t);
            }

            for (int a = 0; a < tiles; a++)
                for (int b = a + 1; b < tiles; b++)
                    if (Mathf.Max(Deepest(a, b, rest, size, out _), Deepest(b, a, rest, size, out _)) > -Touch) near.Add((a, b));
        }

        /// <summary>The worlds that are shown from now on (main thread); their layouts are reckoned meanwhile. Null: none.</summary>
        public static void Use(FrontierWorldLands lands)
        {
            now = lands;
            shown = -1;
            Array.Clear(stir, 0, stir.Length);
            if (lands != null) Task.Run(() => Parallel.For(0, lands.worlds, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Max(1, Environment.ProcessorCount / 4) }, w => lands.moves[w] = lands.Settle(w)));
        }

        // ---------------------------------------------------------------- how large

        /// <summary>
        /// Strays such that every land's shares over all worlds have the spread that is said for it. Shares that add up to 1 pull each
        /// other in, so the first draw is stretched until they fit.
        /// </summary>
        void Draw(Func<int, int, float> luck)
        {
            System.Random chance = new System.Random(80);
            float Normal() => Mathf.Sqrt(-2 * Mathf.Log(1 - (float)chance.NextDouble())) * Mathf.Cos(2 * Mathf.PI * (float)chance.NextDouble());
            float[] of = new float[worlds * zones], row = new float[worlds], got = new float[zones];
            int[] order = new int[worlds];
            for (int z = 0; z < zones; z++)
            {
                float mean = 0, wide = 0;
                for (int w = 0; w < worlds; w++) mean += row[w] = luck(w, z);
                mean /= worlds;
                for (int w = 0; w < worlds; w++) wide += (row[w] - mean) * (row[w] - mean);
                wide = Mathf.Sqrt(Mathf.Max(1e-12f, wide / worlds));
                for (int w = 0; w < worlds; w++) of[w * zones + z] = Rich * (row[w] - mean) / wide + Mathf.Sqrt(1 - Rich * Rich) * Normal();
            }

            for (int round = 0; round <= Fits; round++)
            {
                for (int z = 0; z < zones; z++)
                {
                    for (int w = 0; w < worlds; w++)
                    {
                        row[w] = of[w * zones + z];
                        order[w] = w;
                    }

                    Array.Sort(row, order);
                    for (int k = 0; k < worlds; k++)
                    {
                        int i = order[k] * zones + z;
                        float want = Far((k + 0.5f) / worlds);
                        strays[i] = round == 0 ? want : strays[i] + want - row[k];
                    }
                }

                if (round == Fits) break;
                for (int w = 0; w < worlds; w++)
                {
                    Shares(w, land.LastYear, got);
                    for (int z = 0; z < zones; z++) of[w * zones + z] = land.Shares.Widths(z, Measure.Power, land.LastYear - FrontierLand.BaseYear, got[z]);
                }
            }
        }

        /// <summary>At how many widths from the middle so great a part of all futures is passed.</summary>
        float Far(float part)
        {
            float[] tail = land.Shares.measures[0].field.tail;
            float left = Mathf.Min(part, 1 - part), k = Mathf.Min(9, (0.5f - left) / 0.05f);
            int i = Mathf.Min(8, (int)k);
            float far = Mathf.Lerp(tail[i], tail[i + 1], k - i);
            // past the last twentieth, which the past can count no further, it thins out as it did before
            if (left < 0.05f) far += (tail[9] - tail[8]) * Mathf.Log(0.05f / Mathf.Max(left, 0.01f), 2);
            return part < 0.5f ? -far : far;
        }

        /// <summary>Every land's share of the world's power in a world and a year.</summary>
        void Shares(int world, float year, float[] to)
        {
            float all = 0, years = Mathf.Max(0, PowerWords.Count(year, land.LastYear) - FrontierLand.BaseYear);
            for (int z = 0; z < zones; z++) all += to[z] = land.Shares.Gone(z, Measure.Power, years, strays[world * zones + z]);
            for (int z = 0; z < zones; z++) to[z] /= all;
        }

        // ---------------------------------------------------------------- where

        /// <summary>Places on the coast of a tile, spread evenly over all its texels at the water.</summary>
        Vector2[] Places(int tile)
        {
            int n = land.Size;
            float half = land.Tiles[tile].half, cell = 2 * half / n;
            List<Vector2> all = new List<Vector2>();
            for (int y = 1; y < n - 1; y++)
            {
                for (int x = 1; x < n - 1; x++)
                {
                    int k = (tile * n + y) * n + x;
                    if (land.Field[k].y > 0 && land.Field[k].y < 1.5f * cell) all.Add(new Vector2((x + 0.5f) * cell - half, (y + 0.5f) * cell - half));
                }
            }

            // each next one as far as it can be from those before it
            Vector2[] kept = new Vector2[Mathf.Min(Outline, all.Count)];
            float[] gap = new float[all.Count];
            Array.Fill(gap, float.PositiveInfinity);
            int next = 0;
            for (int k = 0; k < kept.Length; k++)
            {
                kept[k] = all[next];
                float most = -1;
                for (int i = 0, last = next; i < all.Count; i++)
                {
                    gap[i] = Mathf.Min(gap[i], (all[i] - all[last]).sqrMagnitude);
                    if (gap[i] <= most) continue;
                    most = gap[i];
                    next = i;
                }
            }

            return kept;
        }

        /// <summary>How deep the coast of one tile reaches into another (below nothing: the water between them, as far as it is known), and which way that one's land lies.</summary>
        float Deepest(int of, int into, Vector2[] at, float[] grown, out Vector2 inland)
        {
            int n = land.Size;
            float deep = -9, half = land.Tiles[into].half, g = grown[into];
            Vector2 where = default;
            inland = default;
            foreach (Vector2 q in coast[of])
            {
                Vector2 m = (at[of] + q * grown[of] - at[into]) / g;
                Vector2 inside = new Vector2(Mathf.Clamp(m.x, -half, half), Mathf.Clamp(m.y, -half, half));
                float over = (m - inside).magnitude * g;
                if (over > Touch || -over <= deep) continue;
                float d = Field(into, inside, n, half) * g - over;
                if (d <= deep) continue;
                deep = d;
                where = inside;
            }

            if (deep <= -9) return deep;
            float e = 4 * half / n;
            inland = new Vector2(Field(into, where + new Vector2(e, 0), n, half) - Field(into, where - new Vector2(e, 0), n, half), Field(into, where + new Vector2(0, e), n, half) - Field(into, where - new Vector2(0, e), n, half));
            inland = inland.sqrMagnitude > 1e-12f ? inland.normalized : (at[into] - at[of]).normalized;
            return deep;
        }

        float Field(int tile, Vector2 m, int n, float half)
        {
            int x = Mathf.Clamp((int)((m.x / half * 0.5f + 0.5f) * n), 0, n - 1), y = Mathf.Clamp((int)((m.y / half * 0.5f + 0.5f) * n), 0, n - 1);
            return land.Field[(tile * n + y) * n + x].y;
        }

        /// <summary>Lays out one world as it is in the last year: neighbours stay as far apart as their sizes ask, then no coast touches another.</summary>
        Vector3[] Settle(int world)
        {
            float[] share = new float[zones], grown = new float[tiles];
            Shares(world, land.LastYear, share);
            Vector2[] at = (Vector2[])rest.Clone();
            for (int t = 0; t < tiles; t++) grown[t] = size[t] * Factor(share, t);
            Vector2[] want = new Vector2[near.Count];
            for (int k = 0; k < want.Length; k++)
            {
                (int a, int b) = near[k];
                Vector2 way = rest[b] - rest[a], to = way.normalized;
                float ra = Reaches(a, to) * size[a], rb = Reaches(b, -to) * size[b];
                want[k] = way * ((ra * grown[a] / size[a] + rb * grown[b] / size[b]) / (ra + rb));
            }

            for (int round = 0; round < Pulls; round++)
            {
                for (int k = 0; k < want.Length; k++)
                {
                    (int a, int b) = near[k];
                    Vector2 off = 0.3f * (at[b] - at[a] - want[k]);
                    float part = Heavy(b, grown) / (Heavy(a, grown) + Heavy(b, grown));
                    at[a] += off * part;
                    at[b] -= off * (1 - part);
                }

                for (int t = 0; t < tiles; t++) at[t] = Vector2.Lerp(at[t], rest[t], 0.02f);
            }

            for (int round = 0; round < Pushes; round++)
            {
                bool clear = true;
                foreach ((int i, int j) in near)
                {
                    for (int side = 0; side < 2; side++)
                    {
                        int a = side == 0 ? i : j, b = side == 0 ? j : i;
                        float deep = Deepest(a, b, at, grown, out Vector2 inland) + Water;
                        if (deep <= 0) continue;
                        clear = false;
                        float part = Heavy(b, grown) / (Heavy(a, grown) + Heavy(b, grown));
                        at[a] -= inland * (0.7f * deep * part);
                        at[b] += inland * (0.7f * deep * (1 - part));
                    }
                }

                if (clear) break;
            }

            Vector3[] move = new Vector3[tiles];
            for (int t = 0; t < tiles; t++) move[t] = at[t] - rest[t];
            return move;
        }

        /// <summary>How far a tile reaches from its middle one way.</summary>
        float Reaches(int tile, Vector2 way)
        {
            float most = 0.01f;
            foreach (Vector2 q in coast[tile]) most = Mathf.Max(most, Vector2.Dot(q, way));
            return most;
        }

        /// <summary>The larger a land, the less it gives way.</summary>
        float Heavy(int tile, float[] grown) => (float)land.Tiles[tile].area * grown[tile] * grown[tile];

        float Factor(float[] share, int tile)
        {
            int z = land.Tiles[tile].Zone;
            float least = land.Shares.least;
            return Mathf.Sqrt(Mathf.Max(least, share[z]) / Mathf.Max(least, land.Shares.Share(z, Measure.Power, FrontierLand.BaseYear)));
        }

        /// <summary>How deep the worst overlap of two lands is in a world's layout, for the check; and the shares of that world in the last year.</summary>
        internal float Overlap(int world, float[] share)
        {
            Shares(world, land.LastYear, share);
            Vector3[] move = moves[world] ??= Settle(world);
            Vector2[] at = new Vector2[tiles];
            float[] grown = new float[tiles];
            for (int t = 0; t < tiles; t++)
            {
                at[t] = rest[t] + (Vector2)move[t];
                grown[t] = size[t] * Factor(share, t);
            }

            float worst = -9;
            for (int a = 0; a < tiles; a++)
                for (int b = 0; b < tiles; b++)
                    if (a != b) worst = Mathf.Max(worst, Deepest(a, b, at, grown, out _));
            return worst;
        }

        internal static FrontierWorldLands Now => now;
        internal int Count => worlds;

        // ---------------------------------------------------------------- every frame

        /// <summary>One frame: the lands glide to what they are in the world shown (-1: to what is expected). True while they move.</summary>
        public static bool Tick(FrontierLand land, int world, float year, float dt)
        {
            if (now == null || now.land != land) return false;
            if (world >= 0 && now.moves[world] == null) world = -1;
            float after = Mathf.Max(0, PowerWords.Count(year, land.LastYear) - FrontierLand.BaseYear) / (land.LastYear - FrontierLand.BaseYear);
            if (world >= 0 && (world != shown || year != sharesYear)) now.Shares(world, year, shares);
            shown = world;
            sharesYear = year;
            // coasts stray as a power of the years, and so do the places
            float way = Mathf.Pow(after, land.Shares.measures[0].field.p), glide = 1 - Mathf.Exp(-(world >= 0 ? 5 : 3) * dt), most = 0;
            for (int t = 0; t < now.tiles; t++)
            {
                Vector3 want = default;
                if (world >= 0)
                {
                    want = way * now.moves[world][t];
                    want.z = now.Factor(shares, t) - 1;
                }

                Vector3 by = (want - stir[t]) * glide;
                if ((want - stir[t]).sqrMagnitude < 1e-9f) by = want - stir[t];
                stir[t] += by;
                most = Mathf.Max(most, by.sqrMagnitude);
            }

            land.Stir = stir;
            return most > 0;
        }

        /// <summary>A possible world has the screen: what a land has of the world's power there.</summary>
        public static bool Shown(int zone, out float share)
        {
            share = shown >= 0 ? shares[zone] : 0;
            return shown >= 0;
        }

        /// <summary>Who has most more power in a world than today and who most less: "China 21 of 100, European Union 9".</summary>
        public static string Story(int world, float year)
        {
            if (now == null || world < 0) return null;
            float[] there = new float[now.zones];
            now.Shares(world, year, there);
            int up = 0, down = 0;
            float Gains(int z) => there[z] - now.land.Shares.Share(z, Measure.Power, FrontierLand.BaseYear);
            for (int z = 1; z < now.zones; z++)
            {
                if (Gains(z) > Gains(up)) up = z;
                if (Gains(z) < Gains(down)) down = z;
            }

            return $"{now.land.Zones[up].name} {PowerShares.Say(there[up])} of 100, {now.land.Zones[down].name} {PowerShares.Say(there[down])}";
        }
    }
}
