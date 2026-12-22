using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The land of the present: twenty zones of the world, each as large as its population, with the high ground where
    /// its cities' lights are brightest (Tools/frontier/land.py). The ground stores a rank, not a height: t = -log10 of
    /// the share of the zone's people who own more. A zone's wealth curve for the year shown turns the rank into money,
    /// and <see cref="FrontierLaw"/> turns money into height, so the same ground rises and sinks with time.
    ///
    /// Everything here is in frontier space: x runs west to east, y up, z south to north, in world units. The shaders
    /// (WhyFrontier.hlsl) compute the same height on the GPU; keep the two in step.
    /// </summary>
    public sealed class FrontierLand
    {
        public const string SharedKey = "frontier.land";
        public const string LandPath = "Data/frontier/land", WorldPath = "Data/frontier/world", FieldPath = "Data/frontier/ground";

        /// <summary>Ranks a wealth curve covers: from everyone (0) to the richest of a billion (9).</summary>
        public const float RankEnd = 9f;

        public sealed class Tile
        {
            public string id, zone;
            public float half, top, lon, lat, scale, cx, cy;
            public double people;
            public float[][] at;
            [JsonIgnore] public int Zone;
            [JsonIgnore] public int Index;
        }

        public sealed class StateFacts
        {
            public string kind;
            public float? democracy, spending, military, warheads, owned;
            public string[] blocs;

            /// <summary>How far it looks ahead, how much it stakes, how much it guards, 0 to 1 (judged by Jev): <see cref="Temper.From"/>.</summary>
            public float[] temper;
        }

        public sealed class ZoneFacts
        {
            public string id, name;
            public double adults, mean, median, gdpPerPerson;
            public double[] population, income, curve;

            /// <summary>Shares of the people aged 0-14, 15-24, 25-39, 40-64 and 65 or more, 2025.</summary>
            public float[] ages;
            public float top1, richest;
            public double billionaires, billionaireWealth;
            public StateFacts state;
            [JsonIgnore] public int Index;
            [JsonIgnore] public readonly List<int> Tiles = new List<int>();
        }

        public sealed class City
        {
            public string name, zone;
            public int tile;
            public float u, v, weight;
        }

        public sealed class Rich
        {
            public string name, zone, from, seat;
            public double bn;
            public int tile;
            public float u, v;
        }

        public sealed class Flow
        {
            public string from, to;
            public double bn;
        }

        public sealed class Bloc
        {
            public string id, name, kind;
            public Dictionary<string, int[]> zones;
        }

        sealed class LandFile
        {
            public int size;
            public double landPerMillion;
            public int[] years;
            public List<Tile> tiles;
        }

        sealed class WorldFile
        {
            public int[] years;
            public float tStep;
            public List<ZoneFacts> zones;
            public List<City> cities;
            public List<Rich> summit;
            public List<Flow> trade;
            public List<Bloc> blocs;
        }

        public int Size { get; private set; }

        /// <summary>World units squared of ground one person has.</summary>
        public double PerPerson { get; private set; }

        /// <summary>Side of one person's patch.</summary>
        public float PersonSide { get; private set; }

        public IReadOnlyList<Tile> Tiles => tiles;
        public IReadOnlyList<ZoneFacts> Zones => zones;
        public IReadOnlyList<City> Cities { get; private set; }
        public IReadOnlyList<Rich> Summit { get; private set; }
        public IReadOnlyList<Flow> Trade { get; private set; }
        public IReadOnlyList<Bloc> Blocs { get; private set; }

        /// <summary>Rank and coast distance (world units at the 2025 size, positive on land) of every texel, tile after tile.</summary>
        public Vector2[] Field { get; private set; }

        /// <summary>
        /// How far every texel stands above its surroundings, 0 in a hollow, 128 on even ground, 255 on a crest: where the light
        /// falls. Tile after tile.
        /// </summary>
        public byte[] Crest { get; private set; }

        /// <summary>First and last year of the curves.</summary>
        public int FirstYear => years[0];

        public int LastYear => years[years.Length - 1];

        /// <summary>The year whose populations size the lands in the files.</summary>
        public const float BaseYear = 2025;

        List<Tile> tiles;
        List<ZoneFacts> zones;
        readonly Dictionary<string, int> zoneIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        int[] years, landYears;
        float curveStep;

        // the year shown, resolved per tile and zone (main thread)
        readonly Vector2[] centre = new Vector2[32];
        readonly float[] grow = new float[32], income = new float[32];
        float yearShown = float.NaN;

        /// <summary>So many places of a zone's wealth curve the shaders know, and so many zones they have room for (_FrCurve).</summary>
        public const int CurveTexels = 512, CurveRows = 32;

        /// <summary>The wealth curves of the year shown as the shaders read them: a row a zone, steps of money at even ranks up to <see cref="RankEnd"/>.</summary>
        public float[] Curves { get; } = new float[CurveTexels * CurveRows];

        public float Year => yearShown;

        public static FrontierLand Load(string landJson, string worldJson, byte[] field)
        {
            LandFile l = JsonConvert.DeserializeObject<LandFile>(landJson);
            WorldFile w = JsonConvert.DeserializeObject<WorldFile>(worldJson);
            FrontierLand land = new FrontierLand
            {
                Size = l.size,
                PerPerson = l.landPerMillion / 1e6,
                PersonSide = (float)Math.Sqrt(l.landPerMillion / 1e6),
                tiles = l.tiles,
                zones = w.zones,
                Cities = w.cities,
                Summit = w.summit,
                Trade = w.trade,
                Blocs = w.blocs,
                years = w.years,
                landYears = l.years,
                curveStep = w.tStep
            };
            for (int i = 0; i < w.zones.Count; i++)
            {
                w.zones[i].Index = i;
                land.zoneIndex[w.zones[i].id] = i;
            }

            for (int i = 0; i < l.tiles.Count; i++)
            {
                Tile t = l.tiles[i];
                t.Index = i;
                t.Zone = land.zoneIndex[t.zone];
                w.zones[t.Zone].Tiles.Add(i);
            }

            land.Field = Unpack(field, l.size, l.tiles.Count);
            land.Show(BaseYear);
            land.Crest = land.Crests();
            return land;
        }

        /// <summary>
        /// Two bytes a place. First its height in 2025 against its own blur, near (a ridge) and wide (a range), each by what is usual in
        /// that land. Then the light a low sun in the south-west throws on it, with the shadows of the ranges: half is flat ground.
        /// </summary>
        byte[] Crests()
        {
            int n = Size, cells = n * n;
            byte[] crest = new byte[2 * cells * tiles.Count];
            Vector3 sun = new Vector3(-0.62f, 0.52f, -0.38f).normalized;
            Vector2 toSun = new Vector2(sun.x, sun.z).normalized;
            System.Threading.Tasks.Parallel.For(0, tiles.Count, i =>
            {
                Tile t = tiles[i];
                float texel = 2 * t.half / n;
                float[] h = new float[cells], near = new float[cells], wide = new float[cells], swap = new float[cells];
                for (int k = 0; k < cells; k++)
                {
                    Vector2 f = Field[i * cells + k];
                    h[k] = f.y < 0 ? 0 : Mathf.Max(0, Steps(t.Zone, FrontierLaw.GroundRank(f.x)));
                }

                Blur(h, near, swap, n, Mathf.Max(1, Mathf.RoundToInt(0.014f / texel)));
                Blur(h, wide, swap, n, Mathf.Max(2, Mathf.RoundToInt(0.055f / texel)));
                double a = 0, b = 0;
                int on = 1;
                for (int k = 0; k < cells; k++)
                {
                    if (Field[i * cells + k].y <= 0) continue;
                    a += (h[k] - near[k]) * (h[k] - near[k]);
                    b += (h[k] - wide[k]) * (h[k] - wide[k]);
                    on++;
                }

                float ridge = 0.85f / (float)Math.Max(1e-3, Math.Sqrt(a / on)), range = 0.65f / (float)Math.Max(1e-3, Math.Sqrt(b / on));
                for (int k = 0; k < cells; k++)
                {
                    float c = ridge * (h[k] - near[k]) + range * (h[k] - wide[k]);
                    crest[2 * (i * cells + k)] = (byte)Mathf.Clamp(Mathf.RoundToInt(127.5f + 127.5f * c / Mathf.Sqrt(1 + c * c)), 0, 255);
                }

                const float low = 0.42f, reach = 0.4f;                          // the tangent of the sun's height over the land, how far shadows reach
                float up = FrontierLaw.StepHeight / texel;
                for (int y = 0, k = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++, k++)
                    {
                        float dx = (h[y * n + Mathf.Min(x + 1, n - 1)] - h[y * n + Mathf.Max(x - 1, 0)]) * 0.5f * up;
                        float dz = (h[Mathf.Min(y + 1, n - 1) * n + x] - h[Mathf.Max(y - 1, 0) * n + x]) * 0.5f * up;
                        float lit = Mathf.Max(0, (sun.y - dx * sun.x - dz * sun.z) / Mathf.Sqrt(1 + dx * dx + dz * dz)) / sun.y, shade = 0;
                        for (float s = 1.5f; s * texel < reach && shade < 1; s *= 1.16f)
                        {
                            int sx = Mathf.RoundToInt(x + toSun.x * s), sy = Mathf.RoundToInt(y + toSun.y * s);
                            if (sx < 0 || sy < 0 || sx >= n || sy >= n) break;
                            shade = Mathf.Max(shade, Mathf.InverseLerp(low, 1.7f * low, (h[sy * n + sx] - h[k]) * up / s));
                        }

                        crest[2 * (i * cells + k) + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(127.5f * lit * (1 - 0.8f * shade)), 0, 255);
                    }
                }
            });
            return crest;
        }

        /// <summary>Three box blurs of a square field, close to a bell curve.</summary>
        static void Blur(float[] from, float[] to, float[] swap, int n, int radius)
        {
            Array.Copy(from, to, from.Length);
            for (int pass = 0; pass < 3; pass++)
            {
                Rows(to, swap, n, radius);      // each turns the square, so twice blurs both ways
                Rows(swap, to, n, radius);
            }
        }

        static void Rows(float[] from, float[] to, int n, int r)
        {
            float part = 1f / (2 * r + 1);
            for (int y = 0; y < n; y++)
            {
                int row = y * n;
                float sum = 0;
                for (int x = -r; x <= r; x++) sum += from[row + Mathf.Clamp(x, 0, n - 1)];
                for (int x = 0; x < n; x++)
                {
                    to[x * n + y] = sum * part;
                    sum += from[row + Mathf.Min(x + r + 1, n - 1)] - from[row + Mathf.Max(x - r, 0)];
                }
            }
        }

        /// <summary>Two 16-bit fields a tile, stored as differences along each row and deflated.</summary>
        static Vector2[] Unpack(byte[] packed, int size, int count)
        {
            int cells = size * size;
            Vector2[] field = new Vector2[cells * count];
            byte[] raw = new byte[cells * 2];
            using (DeflateStream z = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
            {
                for (int tile = 0; tile < count; tile++)
                {
                    for (int f = 0; f < 2; f++)
                    {
                        for (int read = 0; read < raw.Length;)
                        {
                            int n = z.Read(raw, read, raw.Length - read);
                            if (n <= 0) throw new InvalidDataException("the frontier's ground is cut short");
                            read += n;
                        }

                        for (int y = 0, k = 0; y < size; y++)
                        {
                            ushort v = 0;
                            for (int x = 0; x < size; x++, k++)
                            {
                                v = (ushort)(v + (raw[2 * k] | raw[2 * k + 1] << 8));
                                if (f == 0) field[tile * cells + k].x = v / 6000f;
                                else field[tile * cells + k].y = (v - 32768) / 50000f;
                            }
                        }
                    }
                }
            }

            return field;
        }

        public int ZoneOf(string id) => id != null && zoneIndex.TryGetValue(id, out int i) ? i : -1;

        // ---------------------------------------------------------------- the year shown

        /// <summary>Resolves the lands' places and sizes and the zones' incomes for a year (main thread).</summary>
        public void Show(float year)
        {
            year = Mathf.Clamp(year, FirstYear, LastYear);
            if (year == yearShown) return;
            yearShown = year;
            for (int i = 0; i < tiles.Count; i++)
            {
                Tile t = tiles[i];
                float k = Slot(landYears, year, out int a);
                centre[i] = Vector2.Lerp(new Vector2(t.at[a][0], t.at[a][1]), new Vector2(t.at[a + 1][0], t.at[a + 1][1]), k);
                grow[i] = Mathf.Sqrt((float)(Population(t.Zone, year) / Population(t.Zone, BaseYear)));
            }

            for (int z = 0; z < zones.Count; z++)
            {
                income[z] = (float)Income(z, year);
                StepsOf(z, Curves, z * CurveTexels, CurveTexels);
            }
        }

        static float Slot(int[] ys, float year, out int a)
        {
            a = 0;
            while (a < ys.Length - 2 && year >= ys[a + 1]) a++;
            return Mathf.Clamp01((year - ys[a]) / (ys[a + 1] - ys[a]));
        }

        /// <summary>People of a zone in a year, thousands.</summary>
        public double Population(int zone, float year)
        {
            float k = Slot(years, year, out int a);
            double[] p = zones[zone].population;
            return p[a] + (p[a + 1] - p[a]) * k;
        }

        /// <summary>Income per person against 2025's.</summary>
        public double Income(int zone, float year)
        {
            float k = Slot(years, year, out int a);
            double[] p = zones[zone].income;
            return Math.Exp(Math.Log(p[a]) + (Math.Log(p[a + 1]) - Math.Log(p[a])) * k);
        }

        public Vector2 Centre(int tile) => centre[tile];
        public float Grow(int tile) => grow[tile];

        /// <summary>What the person owns of whom one in 10^rank owns more, in 2025 dollars, in the year shown.</summary>
        public double Wealth(int zone, float rank) => WealthAt(zone, rank, income[zone]);

        /// <summary>As <see cref="Wealth"/>, with the zone's income per person at <paramref name="scale"/> times 2025's.</summary>
        public double WealthAt(int zone, float rank, double scale)
        {
            double[] c = zones[zone].curve;
            float x = Mathf.Clamp(rank / curveStep, 0, c.Length - 1.001f);
            int i = (int)x;
            // between knots in steps, not in dollars: the ground bends evenly
            double a = FrontierLaw.Money(c[i] * scale), b = FrontierLaw.Money(c[i + 1] * scale);
            return FrontierLaw.Dollars(a + (b - a) * (x - i));
        }

        public float Steps(int zone, float rank) => FrontierLaw.Money(Wealth(zone, rank));

        /// <summary>
        /// <see cref="Steps"/> of a zone at <paramref name="n"/> even ranks from 0 to <see cref="RankEnd"/>, written from
        /// <paramref name="from"/> on. Between two knots a curve runs straight in steps, so each knot is worked out once: a few dozen
        /// logarithms for a curve instead of three and a power for every place on it.
        /// </summary>
        void StepsOf(int zone, float[] to, int from, int n)
        {
            double[] c = zones[zone].curve;
            double scale = income[zone];
            float step = RankEnd / (n - 1) / curveStep, last = c.Length - 1.001f;
            int i = 0;
            float b = FrontierLaw.Money(c[0] * scale);
            for (int k = 0; i < n; k++)
            {
                float a = b;
                b = FrontierLaw.Money(c[Mathf.Min(k + 1, c.Length - 1)] * scale);
                for (; i < n; i++)
                {
                    float x = Mathf.Min(i * step, last);
                    if (x >= k + 1) break;
                    to[from + i] = a + (b - a) * (x - k);
                }
            }
        }

        /// <summary>
        /// The same at a rank as the land is drawn: straight between the places the shaders know (<see cref="Curves"/>). Whatever stands on
        /// the ground goes by this; at steep places it is some patches off the amount that <see cref="Steps"/> tells.
        /// </summary>
        public float StepsDrawn(int zone, float rank)
        {
            float x = Mathf.Clamp(rank / RankEnd, 0, 0.99999f) * (CurveTexels - 1);
            int i = (int)x, k = zone * CurveTexels + i;
            return Mathf.Lerp(Curves[k], Curves[k + 1], x - i);
        }

        /// <summary>The rank at which a zone's people own this much in the year shown.</summary>
        public float RankOf(int zone, double dollars)
        {
            float lo = 0, hi = RankEnd;
            for (int i = 0; i < 40; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (Wealth(zone, mid) < dollars) lo = mid;
                else hi = mid;
            }

            return lo;
        }

        // ---------------------------------------------------------------- the ground (mirrors WhyFrontier.hlsl)

        /// <summary>Rank and coast distance at a place of a tile (world units from its centre in the year shown).</summary>
        public Vector2 Rank(int tile, Vector2 m, bool detail = true)
        {
            Tile q = tiles[tile];
            float g = grow[tile];
            Vector2 p = new Vector2((m.x / (q.half * g) * 0.5f + 0.5f) * Size - 0.5f, (m.y / (q.half * g) * 0.5f + 0.5f) * Size - 0.5f);
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y);
            Spline(p.x - ix, out float x0, out float x1, out float x2, out float x3);
            Spline(p.y - iy, out float y0, out float y1, out float y2, out float y3);
            Vector2 r = Vector2.zero;
            for (int j = 0; j < 4; j++)
            {
                float wy = j == 0 ? y0 : j == 1 ? y1 : j == 2 ? y2 : y3;
                r += wy * (x0 * At(tile, ix - 1, iy + j - 1) + x1 * At(tile, ix, iy + j - 1) + x2 * At(tile, ix + 1, iy + j - 1) + x3 * At(tile, ix + 2, iy + j - 1));
            }

            r.y *= g;
            if (detail) r.x = Mathf.Max(0, r.x + Detail(m / g) * Mathf.Clamp01(r.x * 2));
            return r;
        }

        static void Spline(float f, out float a, out float b, out float c, out float d)
        {
            float f2 = f * f, f3 = f2 * f, g = 1 - f;
            a = g * g * g / 6;
            b = (3 * f3 - 6 * f2 + 4) / 6;
            c = (-3 * f3 + 3 * f2 + 3 * f + 1) / 6;
            d = f3 / 6;
        }

        Vector2 At(int tile, int x, int y) =>
            Field[tile * Size * Size + Mathf.Clamp(y, 0, Size - 1) * Size + Mathf.Clamp(x, 0, Size - 1)];

        /// <summary>Ruggedness finer than the stored field, in rank: each finer wave is lower in step with its length.</summary>
        static float Detail(Vector2 p)
        {
            float sum = 0, l = DetailLength, a = DetailRank;
            for (int o = 0; o < DetailOctaves; o++)
            {
                sum += a * Noise(p / l, (uint)o + 11u);
                l *= DetailRatio;
                a *= DetailRatio;
            }

            return sum;
        }

        public const float DetailLength = 0.035f, DetailRank = 0.34f, DetailRatio = 0.42f;
        public const int DetailOctaves = 8;

        /// <summary>Value noise from -.5 to .5.</summary>
        static float Noise(Vector2 p, uint seed)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            float fx = p.x - x, fy = p.y - y;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10);
            fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float a = Mathf.Lerp(Hash(x, y, seed), Hash(x + 1, y, seed), fx);
            float b = Mathf.Lerp(Hash(x, y + 1, seed), Hash(x + 1, y + 1, seed), fx);
            return Mathf.Lerp(a, b, fy) - 0.5f;
        }

        /// <summary>The frontier's one source of chance: the same number on the GPU and here for a cell and a seed.</summary>
        public static uint HashBits(int x, int y, uint seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u ^ seed * 0xC2B2AE3Du;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return h;
            }
        }

        public static float Hash(int x, int y, uint seed) => HashBits(x, y, seed) * (1f / 4294967296f);

        // ---------------------------------------------------------------- places

        /// <summary>Vertical exaggeration: whole at the world's distance, half of it standing among people.</summary>
        public float Lift { get; set; } = 1f;

        /// <summary>
        /// How far another future or an event moves what a land's people own, in steps of ten, by zone: of those who live on what they
        /// earn (x) and of those who live on what they own (y). Zero is what is expected. It moves the ground as it is drawn and stood
        /// on; <see cref="Wealth"/> and <see cref="Steps"/> stay what is expected.
        /// </summary>
        public readonly Vector2[] Shift = new Vector2[32];

        /// <summary>From people who live on what they earn (0) to those who live on what they own (1), by height.</summary>
        public static float Owning(float steps) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 3.5f, steps));

        /// <summary>A height in steps as <see cref="Shift"/> moves it.</summary>
        public float Shifted(int zone, float steps)
        {
            Vector2 by = Shift[zone];
            if (by.x == 0 && by.y == 0) return steps;
            return FrontierLaw.Money(FrontierLaw.Dollars(steps) * Mathf.Pow(10, Mathf.Lerp(by.x, by.y, Owning(steps))));
        }

        /// <summary>The ground's height (frontier units) at a place of a tile; below 0 is debt, off the coast the sea floor.</summary>
        public float Height(int tile, Vector2 m)
        {
            Vector2 r = Rank(tile, m);
            int zone = tiles[tile].Zone;
            return FrontierLaw.Shown(Shifted(zone, StepsDrawn(zone, FrontierLaw.GroundRank(r.x)))) * FrontierLaw.StepHeight * Lift;
        }

        /// <summary>
        /// Where the person of a patch is (<paramref name="m"/> their place in the tile): on the ground, or, where they own more
        /// than the ground reaches, above it and drifted free (FrPeople.shader).
        /// </summary>
        public Vector3 PersonAt(int tile, Vector2 m, int x, int y)
        {
            Vector3 p = PointAt(tile, m, Shifted(tiles[tile].Zone, StepsDrawn(tiles[tile].Zone, Rank(tile, m).x)));
            float free = Mathf.Max(0, p.y - Height(tile, m)) * (0.15f + 0.75f * Hash(x, y, 12u)), way = 2 * Mathf.PI * Hash(x, y, 11u);
            return p + free * new Vector3(Mathf.Cos(way), 0, Mathf.Sin(way));
        }

        /// <summary>A place of a tile on the ground, in frontier space.</summary>
        public Vector3 Point(int tile, Vector2 m)
        {
            Vector2 c = centre[tile];
            return new Vector3(c.x + m.x, Height(tile, m), c.y + m.y);
        }

        /// <summary>The same, at a height in steps instead of on the ground.</summary>
        public Vector3 PointAt(int tile, Vector2 m, float steps)
        {
            Vector2 c = centre[tile];
            return new Vector3(c.x + m.x, FrontierLaw.Shown(steps) * FrontierLaw.StepHeight * Lift, c.y + m.y);
        }

        /// <summary>A place given at the 2025 size (the files' u, v) in the year shown.</summary>
        public Vector2 Scaled(int tile, float u, float v) => new Vector2(u, v) * grow[tile];

        /// <summary>The tile whose land holds a point of the plane, or -1 at sea; <paramref name="m"/> is the place in it.</summary>
        public int TileAt(Vector2 p, out Vector2 m, out float coast)
        {
            int best = -1;
            m = default;
            coast = float.NegativeInfinity;
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector2 d = p - centre[i];
                float h = tiles[i].half * grow[i];
                if (Mathf.Abs(d.x) >= h || Mathf.Abs(d.y) >= h) continue;
                Vector2 r = Rank(i, d, false);
                if (r.y <= coast) continue;
                coast = r.y;
                m = d;
                best = i;
            }

            return coast > 0 ? best : -1;
        }

        /// <summary>
        /// A place in a zone where people own as much as one in 10^rank: the nearest to a wanted place (u, v of its tile at the
        /// 2025 size), or for no wanted place (tile -1) one in the middle of the land. Never on a cliff if a gentler place
        /// is about as near.
        /// </summary>
        public bool Find(int zone, float rank, int nearTile, Vector2 near, out int tile, out Vector2 uv)
        {
            tile = -1;
            uv = default;
            float best = float.PositiveInfinity;
            foreach (int k in zones[zone].Tiles)
            {
                Tile q = tiles[k];
                float cell = 2 * q.half / Size;
                int o = k * Size * Size;
                for (int j = 2; j < Size - 2; j++)
                {
                    for (int i = 2; i < Size - 2; i++)
                    {
                        Vector2 f = Field[o + j * Size + i];
                        if (f.y < 0.01f) continue;
                        float off = Mathf.Abs(f.x - rank);
                        if (off > 0.25f) continue;
                        Vector2 p = new Vector2((i + 0.5f) * cell - q.half, (j + 0.5f) * cell - q.half);
                        float slope = Mathf.Abs(Field[o + j * Size + i + 1].x - Field[o + j * Size + i - 1].x) +
                                      Mathf.Abs(Field[o + (j + 1) * Size + i].x - Field[o + (j - 1) * Size + i].x);
                        float d = nearTile == k ? (p - near).magnitude : nearTile < 0 ? 0.3f * p.magnitude : 2 + p.magnitude;
                        float cost = d + 1.5f * off + 0.10f * slope;
                        if (cost >= best) continue;
                        best = cost;
                        tile = k;
                        uv = p;
                    }
                }
            }

            if (tile < 0) return false;
            // from the texel to the place itself, down or up the slope
            float g = grow[tile];
            for (int step = 0; step < 24; step++)
            {
                const float e = 0.0015f;
                float t = Rank(tile, uv * g).x;
                Vector2 grad = new Vector2(Rank(tile, (uv + new Vector2(e, 0)) * g).x - t, Rank(tile, (uv + new Vector2(0, e)) * g).x - t) / e;
                float miss = rank - t;
                if (Mathf.Abs(miss) < 1e-3f || grad.sqrMagnitude < 1e-6f) break;
                uv += Vector2.ClampMagnitude(grad * (0.6f * miss / grad.sqrMagnitude), 0.01f);
            }

            return true;
        }

        /// <summary>The tile nearest a point of the plane, by its coast.</summary>
        public int NearestTile(Vector2 p)
        {
            int at = TileAt(p, out _, out _);
            if (at >= 0) return at;
            float best = float.PositiveInfinity;
            for (int i = 0; i < tiles.Count; i++)
            {
                Vector2 d = p - centre[i];
                float h = tiles[i].half * grow[i];
                float gap = new Vector2(Mathf.Max(0, Mathf.Abs(d.x) - h * 0.8f), Mathf.Max(0, Mathf.Abs(d.y) - h * 0.8f)).magnitude + 0.1f * d.magnitude;
                if (gap >= best) continue;
                best = gap;
                at = i;
            }

            return at;
        }

        /// <summary>The land across the water: the tile other than <paramref name="tile"/> whose coast is nearest a point, -1 beyond <paramref name="reach"/>.</summary>
        public int NeighbourTile(Vector2 p, int tile, float reach)
        {
            int at = -1;
            float best = -reach;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == tile) continue;
                Vector2 d = p - centre[i];
                float h = tiles[i].half * grow[i];
                float out0 = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) - h;
                float coast = out0 > 0 ? -out0 : Rank(i, d).y * grow[i];
                if (coast <= best) continue;
                best = coast;
                at = i;
            }

            return at;
        }

        /// <summary>
        /// Where a ray meets the ground or the sea (frontier space), or null when it leaves the world. Steps along the ray by
        /// what it still has to fall, then halves the last step.
        /// </summary>
        public Vector3? Raycast(Ray ray, float reach = 60f)
        {
            float top = FrontierLaw.StepHeight * 5.5f * Lift;
            float t = 0;
            if (ray.origin.y > top)
            {
                if (ray.direction.y >= -1e-4f) return null;
                t = (top - ray.origin.y) / ray.direction.y;
            }

            float last = t;
            for (int i = 0; i < 220 && t < reach; i++)
            {
                Vector3 p = ray.GetPoint(t);
                float g = GroundAt(new Vector2(p.x, p.z));
                float gap = p.y - g;
                if (gap <= 1e-6f)
                {
                    float lo = last, hi = t;
                    for (int k = 0; k < 24; k++)
                    {
                        float mid = 0.5f * (lo + hi);
                        Vector3 q = ray.GetPoint(mid);
                        if (q.y > GroundAt(new Vector2(q.x, q.z))) lo = mid;
                        else hi = mid;
                    }

                    return ray.GetPoint(hi);
                }

                last = t;
                t += Mathf.Clamp(gap * 0.45f, 2e-5f + 0.002f * t, 0.12f);
            }

            return null;
        }

        /// <summary>
        /// The height under a point of the plane: the ground, or the sea's surface where the ground lies lower. Among people the sea gives
        /// way: those who owe stand under it, and can be seen, clicked and visited.
        /// </summary>
        public float GroundAt(Vector2 p)
        {
            int tile = TileAt(p, out Vector2 m, out _);
            float sea = -0.3f * Mathf.InverseLerp(0.03f, 0.008f, FrontierRoot.Distance);
            return tile < 0 ? 0 : Mathf.Max(sea, Height(tile, m));
        }
    }
}
