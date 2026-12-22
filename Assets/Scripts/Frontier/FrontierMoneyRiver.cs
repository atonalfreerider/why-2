using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What a river of money is for. It is told by where it goes and how it moves; its colours are those of what it buys.</summary>
    public enum MoneyKind
    {
        /// <summary>Spent toward something wanted: it leaps, opens and runs ahead, a flight of grains.</summary>
        Desire,

        /// <summary>Spent to get away from something feared: it keeps low, one closed body between two banks, at a steady walk.</summary>
        Fear,

        /// <summary>What companies keep beyond the ordinary, on its way to their owners.</summary>
        Gold
    }

    /// <summary>Chance that repeats from its seed and costs nothing to start again.</summary>
    public sealed class MoneyDice
    {
        uint state;

        public MoneyDice(uint seed) => Seed(seed);

        public void Seed(uint seed) => state = seed * 2654435769u + 1013904223u;

        /// <summary>0 to 1.</summary>
        public float Next()
        {
            state = state * 1664525u + 1013904223u;
            uint h = state;
            h = (h ^ h >> 15) * 0x2C1B3C6Du;
            return ((h ^ h >> 13) >> 8) * (1f / 16777216f);
        }

        /// <summary>-1 to 1, mostly near 0.</summary>
        public float Bell() => (Next() + Next() + Next()) / 1.5f - 1;
    }

    /// <summary>
    /// One river of money along a reach. It is as wide as the root of what it carries, widens and narrows a little on its way, and
    /// is drawn as a soft glow, its currents, and grains that travel in slow swells. What buys matter, life and mind goes side by side in
    /// it, a red, a green and a blue current, each as wide as its share; a stream too thin for three has one colour, and all streams of a
    /// land together have them in the right shares.
    /// </summary>
    public sealed class MoneyRiver
    {
        /// <summary>Half the width of a river that carries a billion dollars a day, in world units.</summary>
        const float HalfWidth = 0.0066f;

        /// <summary>How fast it goes, in world units a second: what is wanted runs ahead, what is feared for walks.</summary>
        public float Pace => Kind == MoneyKind.Desire ? 0.17f : Kind == MoneyKind.Fear ? 0.05f : 0.09f;

        /// <summary>The same against the pace of an ordinary river.</summary>
        float Fast => Kind == MoneyKind.Desire ? 1.8f : Kind == MoneyKind.Fear ? 0.6f : 1;

        /// <summary>From this half width a river has a body and strands; streams have a body and a line, the thinnest only the line.</summary>
        const float Wide = 0.007f, Thin = 0.0028f;

        public readonly MoneyReach Reach;
        public readonly MoneyKind Kind;

        /// <summary>What it buys at each place, as shares: matter, life; the rest is mind. And the tier it shows while it is thin.</summary>
        readonly Vector2[] buys;

        readonly Tier own;

        /// <summary>Its length, its greatest half width, and money times the time it is on its way: how many grains it takes.</summary>
        public readonly float Length, Most, Carried;

        /// <summary>A stream so small that it stays with the ground; larger rivers run level over the ridges beside them.</summary>
        public readonly bool Low;

        /// <summary>From one swell to the next, which is also how far a grain goes before another takes its place.</summary>
        readonly float wave;

        readonly float start;

        /// <summary>From near, where no other land is beside it to compare with, a poorer land's rivers are drawn a little wider.</summary>
        readonly float full;
        float foot;                                  // the height of the ground a stem rises from
        readonly float ends;                         // over how much of its way it goes out
        readonly Vector3[] middle, beside, over;     // its middle line; one world unit to its own side, and up
        readonly float[] gone, half, flow, open;     // how far along; half its width; what it carries; how far it is open, 0 to 1

        // the places a ribbon needs, more where it bends: how far along, where, half as wide as the river to its side and up
        readonly float[] knots, wide, opens;
        readonly Color[] tint;
        readonly Vector3[] at, side, up;
        readonly int[] slot;

        /// <param name="day">What the tile spends a day, in billions of dollars.</param>
        /// <param name="own">The tier it shows while it is thin.</param>
        public MoneyRiver(MoneyReach reach, MoneyKind kind, Tier own, float day, MoneyDice dice)
        {
            Reach = reach;
            Kind = kind;
            this.own = own;
            buys = reach.Buys.ToArray();
            wave = kind == MoneyKind.Desire ? 0.46f : kind == MoneyKind.Fear ? 0.30f : 0.36f;
            start = dice.Next();
            full = Mathf.Pow(Mathf.Max(1, 60 / day), 0.2f);
            int n = reach.At.Count;
            middle = reach.At.ToArray();
            beside = new Vector3[n];
            over = new Vector3[n];
            gone = new float[n];
            half = new float[n];
            flow = new float[n];
            open = new float[n];
            for (int i = 1; i < n; i++) gone[i] = gone[i - 1] + World(middle[i] - middle[i - 1]).magnitude;
            Length = gone[n - 1];
            float heave = dice.Next() * 6.28f;
            for (int i = 0; i < n; i++)
            {
                Vector3 w = World(reach.At[Mathf.Min(i + 1, n - 1)] - reach.At[Mathf.Max(i - 1, 0)]).normalized;
                Vector2 level = new Vector2(w.x, w.y);
                level = level.sqrMagnitude > 1e-8f ? level.normalized : i > 0 ? new Vector2(over[i - 1].y, -over[i - 1].x) : Vector2.right;
                Vector3 left = new Vector3(-level.y, level.x, 0);
                flow[i] = kind == MoneyKind.Fear ? reach.Flow[i].y : reach.Flow[i].x;
                open[i] = reach.Leap.Count > 0 ? reach.Leap[i].y : 0;
                // loose where it leaps, dense where it keeps low
                float form = kind == MoneyKind.Desire ? 0.8f + 0.4f * open[i] : kind == MoneyKind.Fear ? 0.62f : 1;
                float calm = kind == MoneyKind.Gold ? 1 : 0.5f;   // a wide ribbon shows how it breathes
                half[i] = HalfOf(day * flow[i]) * form * (1 + 0.16f * calm * Mathf.Sin(heave + gone[i] * 11) + 0.10f * calm * calm * Mathf.Sin(1.7f * heave + gone[i] * 27));
                if (reach.Air && kind != MoneyKind.Fear)
                {
                    float s = w.z, c = Mathf.Sqrt(Mathf.Max(0, 1 - s * s));
                    beside[i] = new Vector3(-s * level.x, -s * level.y, c / FrontierLaw.StepHeight);
                    over[i] = left;
                    half[i] *= Mathf.Lerp(0.35f, 1, Mathf.SmoothStep(0, 1, (Length - gone[i]) / 0.3f));
                }
                else
                {
                    beside[i] = left;
                    over[i] = new Vector3(0, 0, 0.45f / FrontierLaw.StepHeight);
                }

                Most = Mathf.Max(Most, half[i]);
                if (i > 0) Carried += 0.5f * (flow[i] + flow[i - 1]) * (gone[i] - gone[i - 1]) / Fast;
            }

            foot = middle[0].z;
            ends = reach.Air ? kind == MoneyKind.Fear ? 0.04f : 0.09f : Mathf.Clamp(Length - gone[Mathf.Clamp(reach.Cells.Count - 1, 0, n - 1)], 0.02f, 0.3f * Length);
            Vector2 last = reach.Flow[n - 1];
            Low = !reach.Air && !reach.Stem && last.x + last.y < 0.03f;
            knots = Knots();
            int m = knots.Length;
            wide = new float[m];
            opens = new float[m];
            tint = new Color[m];
            at = new Vector3[m];
            side = new Vector3[m];
            up = new Vector3[m];
            slot = new int[m];
            for (int j = 0; j < m; j++)
            {
                int i = slot[j] = Slot(knots[j], out float k);
                wide[j] = Mathf.Lerp(half[i], half[i + 1], k);
                opens[j] = Mathf.Lerp(open[i], open[i + 1], k);
                tint[j] = Tint(i, k);
                side[j] = Vector3.Lerp(beside[i], beside[i + 1], k) * wide[j];
                up[j] = Vector3.Lerp(over[i], over[i + 1], k) * wide[j];
                at[j] = At(knots[j]);
            }
        }

        /// <summary>Half the width of a river that carries so many billion dollars a day.</summary>
        public static float HalfOf(float billions) => HalfWidth * Mathf.Sqrt(billions);

        static Vector3 World(Vector3 d) => new Vector3(d.x, d.y, d.z * FrontierLaw.StepHeight);

        /// <summary>Places along it such that straight pieces between them stray less than two thousandths of a unit.</summary>
        float[] Knots()
        {
            float stray = Kind == MoneyKind.Gold ? 0.0018f : 0.0007f;   // a wide ribbon shows every corner
            List<float> k = new List<float> { 0 };
            for (float x = 0; x < Length;)
            {
                Vector3 a = World(At(x)), b = World(At(Mathf.Min(Length, x + 0.025f))), c = World(At(Mathf.Min(Length, x + 0.05f)));
                float bend = (a - 2 * b + c).magnitude / (0.025f * 0.025f);
                x += Mathf.Clamp(Mathf.Sqrt(8 * stray / Mathf.Max(bend, 1e-3f)), 0.02f, 0.13f);
                k.Add(Mathf.Min(x, Length));
            }

            if (k.Count > 2 && Length - k[k.Count - 2] < 0.015f) k.RemoveAt(k.Count - 2);
            return k.ToArray();
        }

        /// <summary>
        /// Comes to the ground as it is now, which grows with the years and has higher peaks among people. Streams pass over it as
        /// high as the eye needs, in one smooth line, and climb to the river they join; a stem rises from it.
        /// </summary>
        public void Settle(FrontierLand land, MoneyEye eye)
        {
            if (Kind == MoneyKind.Gold) return;
            int zone = land.Tiles[Reach.Tile].Zone, n = middle.Length;
            float grow = land.Grow(Reach.Tile), up = eye.Float * (Kind == MoneyKind.Fear ? 0.45f : 1);
            float Ground(Vector2 at) => Mathf.Max(0, land.StepsDrawn(zone, FrontierLaw.GroundRank(land.Rank(Reach.Tile, at * grow).x)));
            if (Reach.Bed.Count < n)
            {
                // from the ground up to a company: its foot goes with the ground
                float rise = Ground(middle[0]) - foot;
                for (int i = 0; i < n; i++) middle[i].z += rise * (1 - Mathf.SmoothStep(0, 1, gone[i] / Mathf.Min(0.5f, Length)));
                foot += rise;
                return;
            }

            for (int i = 0; i < n; i++)
            {
                Vector2 bed = Reach.Bed[i];
                float level = Mathf.Max(0, land.StepsDrawn(zone, FrontierLaw.GroundRank(bed.x))) + bed.y;
                if (Low)
                {
                    float high = 0, joins = Mathf.SmoothStep(0, 1, (float)(i - Reach.Cells.Count + 7) / 7);
                    for (int k = -2; k <= 2; k++) high = Mathf.Max(high, Ground(Vector2.Lerp(middle[i], middle[Mathf.Clamp(i + Math.Sign(k), 0, n - 1)], 0.25f * Mathf.Abs(k) * (1 - joins))));
                    level = Mathf.Lerp(high + up, Mathf.Max(level, high + 0.4f * up), joins);
                }

                middle[i].z = level;
            }

            for (int pass = 0; Low && pass < 5; pass++)
                for (int i = 1; i < Reach.Cells.Count - 1; i++)
                    middle[i].z = Mathf.Max(middle[i].z - 0.12f * up, 0.25f * middle[i - 1].z + 0.5f * middle[i].z + 0.25f * middle[i + 1].z);
            for (int i = 0; i < Reach.Leap.Count; i++) middle[i].z += Reach.Leap[i].x;
        }

        /// <summary>Tells where it runs over each of the cells it was made of, unless a larger river has.</summary>
        public void Tell(Dictionary<int, Vector3> places)
        {
            for (int i = 0; i < Reach.Cells.Count; i++) places.TryAdd(Reach.Cells[i], middle[i]);
        }

        int Slot(float x, out float k)
        {
            int i = Array.BinarySearch(gone, x);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, gone.Length - 2);
            k = Mathf.InverseLerp(gone[i], gone[i + 1], x);
            return i;
        }

        /// <summary>
        /// A place in the river: so far along it, and off its middle by parts of its half width, to its own side and up.
        /// </summary>
        public Vector3 At(float x, float a = 0, float b = 0)
        {
            int i = Slot(x, out float k), n = middle.Length;
            Vector3 p = middle[Mathf.Max(i - 1, 0)], q = middle[i], r = middle[i + 1], s = middle[Mathf.Min(i + 2, n - 1)];
            float k2 = k * k, k3 = k2 * k;
            Vector3 place = 0.5f * (2 * q + (r - p) * k + (2 * p - 5 * q + 4 * r - s) * k2 + (3 * q - p - 3 * r + s) * k3);
            if (a == 0 && b == 0) return place;
            float w = Mathf.Lerp(half[i], half[i + 1], k);
            return place + Vector3.Lerp(beside[i], beside[i + 1], k) * (a * w) + Vector3.Lerp(over[i], over[i + 1], k) * (b * w);
        }

        /// <summary>What a ribbon of currents is told of a place: the shares of matter and life, and the river's own tier. Gold is gold.</summary>
        Color Tint(int i, float k)
        {
            if (Kind == MoneyKind.Gold) return FrontierLaw.Capital;
            Vector2 b = Vector2.Lerp(buys[i], buys[i + 1], k);
            return new Color(b.x, b.y, (int)own);
        }

        Color Glow => Kind == MoneyKind.Gold ? FrontierLaw.Capital : FrontierTiers.Light(own);

        /// <summary>
        /// How bright it shines: a rill comes up out of the ground and goes out along the river it joins; from the summit on it goes out
        /// inside the company it comes to.
        /// </summary>
        float Light(float x) => Even(Kind) * Mathf.SmoothStep(0, 1, (Length - x) / ends) * Mathf.SmoothStep(0, 1, x / (!Reach.Air ? Kind == MoneyKind.Desire ? 0.16f : 0.06f : Reach.Stem ? 0.02f : Kind == MoneyKind.Desire ? 0.14f : 0.05f));

        /// <summary>What is loose is faint for what it carries, what is dense is bright; gold is brighter to the eye and held back.</summary>
        public static float Even(MoneyKind kind) => kind == MoneyKind.Fear ? 1.15f : kind == MoneyKind.Gold ? 0.7f : 0.9f;

        // ---------------------------------------------------------------- ribbons

        [ThreadStatic] static FrontierMoneyMesh.Place[] line;

        internal static FrontierMoneyMesh.Place[] Line(int n) => line != null && line.Length >= n ? line : line = new FrontierMoneyMesh.Place[Mathf.NextPowerOfTwo(Mathf.Max(64, n))];

        /// <summary>
        /// Its body: a wide faint glow and its currents. What is wanted hangs loose, three flights of grains that part and come together with every
        /// leap; what is feared for runs dense and close. Gold has strands that wind through it. A stream has one soft line.
        /// </summary>
        public void Draw(FrontierMoneyMesh mesh, MoneyDice dice)
        {
            bool loose = Kind == MoneyKind.Desire;
            if (Kind != MoneyKind.Gold)
            {
                // where all of it has one colour it glows; over currents of three a glow would be a fourth, and between loose grains there is night
                if (!loose && Most > Thin && Most < 0.6f * Three) Band(mesh, 2.1f, 0.0007f, 0.3f, Most > Wide ? 0.05f : 0.09f);
                River(mesh);
                return;
            }

            if (Most < Wide)
            {
                Band(mesh, 1.6f, 0.0007f, 0.3f, Most < Thin ? 0.45f : 0.24f);
                return;
            }

            bool large = Most > 0.012f;
            Band(mesh, 2.5f, 0, 0, large ? 0.055f : 0.07f);
            if (large) Band(mesh, 1.4f, 0, 0, 0.085f);
            Band(mesh, 0.85f, 0, 0.3f, large ? 0.13f : 0.18f);
            int strands = Mathf.Clamp(Mathf.RoundToInt(Most / 0.0085f), 1, 4);
            for (int j = 0; j < strands; j++)
            {
                float off = 0.8f * Mathf.Sqrt((j + 0.6f) / strands), wind = (dice.Next() < 0.5f ? -1 : 1) * (3f + 4f * dice.Next());
                Strand(mesh, off, 2.4f * j + dice.Next(), wind, 0.22f + 0.25f * dice.Next());
            }
        }

        /// <summary>Its currents: one ribbon as wide as it is.</summary>
        void River(FrontierMoneyMesh mesh)
        {
            FrontierMoneyMesh.Place[] l = Line(knots.Length);
            bool loose = Kind == MoneyKind.Desire;
            for (int j = 0; j < knots.Length; j++)
                l[j] = new FrontierMoneyMesh.Place { At = at[j], Half = 1.1f * wide[j] + 0.0006f, Tint = tint[j], Aside = loose ? 0.4f + 0.6f * opens[j] : 0, Light = (loose ? 0.5f : 0.38f) * Light(knots[j]) * Mathf.Clamp01(0.45f + wide[j] / 0.015f), Gone = knots[j] };
            mesh.Ribbon(Reach.Tile, l, knots.Length, 0.7f, Pace, wave, start, true);
        }

        void Band(FrontierMoneyMesh mesh, float part, float plus, float edgePx, float light)
        {
            FrontierMoneyMesh.Place[] l = Line(knots.Length);
            Color glow = Glow;
            for (int j = 0; j < knots.Length; j++)
                l[j] = new FrontierMoneyMesh.Place { At = at[j], Half = wide[j] * part + plus, Tint = glow, Light = light * Light(knots[j]) * Mathf.Clamp01(0.3f + wide[j] / 0.012f), Gone = knots[j] };
            mesh.Ribbon(Reach.Tile, l, knots.Length, edgePx);
        }

        void Strand(FrontierMoneyMesh mesh, float off, float angle, float wind, float light)
        {
            FrontierMoneyMesh.Place[] l = Line(knots.Length);
            for (int j = 0; j < knots.Length; j++)
            {
                float x = knots[j], w = angle + wind * x;
                l[j] = new FrontierMoneyMesh.Place { At = at[j] + side[j] * (off * Mathf.Cos(w)) + up[j] * (off * Mathf.Sin(w)), Half = 0.1f * wide[j] + 0.0004f, Tint = Glow, Light = light * Light(x), Gone = x };
            }

            mesh.Ribbon(Reach.Tile, l, knots.Length, 0.4f, Pace, wave, start + 0.15f * Mathf.Sin(angle));
        }

        /// <summary>
        /// The same river as seen from near: a soft body in which strands wind, evenly lit, for the coins in it (the light that
        /// runs along a strand from afar has a front that is a cut from near); its colours go along with them. All rivers narrow alike toward the eye
        /// (<see cref="MoneyEye.Slim"/>), so that a great one stays a river and never covers the view. Fine near the eye, coarse beyond.
        /// </summary>
        /// <param name="scratch">Room for its places, shared by the rivers of one worker.</param>
        public void DrawNear(FrontierMoneyMesh mesh, MoneyDice dice, MoneyEye eye, Scratch scratch)
        {
            if (eye.Waits(Reach)) return;
            int n = 0;
            for (float x = 0; n < Scratch.Size; n++)
            {
                int i = Slot(x, out float k);
                Vector3 p = At(x);
                float away = eye.OffEye(p), w = Mathf.Lerp(half[i], half[i + 1], k) * full * eye.Slim(away) + 1.5f * eye.Line(away);
                scratch.X[n] = x;
                scratch.At[n] = p;
                scratch.Side[n] = Vector3.Lerp(beside[i], beside[i + 1], k) * w;
                scratch.Up[n] = Vector3.Lerp(over[i], over[i + 1], k) * w;
                scratch.Half[n] = w;
                scratch.Line[n] = eye.Line(away);
                scratch.Light[n] = Light(x) * eye.Clear(away) * eye.Shows(p, Vector3.Lerp(Along(i), Along(i + 1), k));
                if (x >= Length) break;
                float step = 0.028f * Mathf.Lerp(1, 2.5f, Mathf.InverseLerp(2, 4, away / eye.Distance)) * away;
                x = n == Scratch.Size - 2 ? Length : Mathf.Min(Length, x + Mathf.Clamp(step, 0.0003f, 0.05f));
            }

            n = Mathf.Min(n + 1, Scratch.Size);
            float swell = eye.Hop / Waves, pace = FlowClock.SeamlessRate(eye.Walk * Fast / eye.Hop) * eye.Hop;
            if (Kind != MoneyKind.Gold)
            {
                bool loose = Kind == MoneyKind.Desire;
                FrontierMoneyMesh.Place[] w = Line(n);
                for (int j = 0; j < n; j++)
                {
                    int i = Slot(scratch.X[j], out float k);
                    w[j] = new FrontierMoneyMesh.Place { At = scratch.At[j], Half = 1.1f * scratch.Half[j], Tint = Tint(i, k), Aside = loose ? 0.5f + 0.5f * Mathf.Lerp(open[i], open[i + 1], k) : 0, Light = (loose ? 0.40f : 0.34f) * scratch.Light[j], Gone = scratch.X[j] };
                }

                mesh.Ribbon(Reach.Tile, w, n, 0, pace, swell, start, true);
                return;
            }

            Near(mesh, scratch, n, 2, 0, 0.03f);
            Near(mesh, scratch, n, 1.15f, 0, 0.07f);
            Near(mesh, scratch, n, 0.6f, 0.6f, 0.07f);
            int strands = Mathf.Clamp(Mathf.RoundToInt(Most / 0.006f), 2, 6);
            for (int t = 0; t < strands; t++)
            {
                float off = 0.8f * Mathf.Sqrt((t + 0.6f) / strands), wind = (dice.Next() < 0.5f ? -1 : 1) * (2 + 2.5f * dice.Next()) / eye.Distance, turn = 2.4f * t + dice.Next();
                float light = 0.14f + 0.19f * dice.Next();
                FrontierMoneyMesh.Place[] l = Line(n);
                for (int j = 0; j < n; j++)
                {
                    float w = turn + wind * scratch.X[j];
                    l[j] = new FrontierMoneyMesh.Place
                    {
                        At = scratch.At[j] + scratch.Side[j] * (off * Mathf.Cos(w)) + scratch.Up[j] * (off * Mathf.Sin(w)), Half = Mathf.Max(0.05f * scratch.Half[j], 0.9f * scratch.Line[j]),
                        Tint = Glow, Light = light * scratch.Light[j]
                    };
                }

                mesh.Ribbon(Reach.Tile, l, n, 0);
            }
        }

        /// <summary>From near a coin goes so many swells before another takes its place.</summary>
        public const int Waves = 3;

        /// <summary>Which way it runs at one of its places.</summary>
        Vector3 Along(int i) => middle[Mathf.Min(i + 1, middle.Length - 1)] - middle[Mathf.Max(i - 1, 0)];

        /// <summary>One band along the places in <paramref name="scratch"/>: so many times as wide as the river, and so many lines more.</summary>
        void Near(FrontierMoneyMesh mesh, Scratch scratch, int n, float part, float lines, float light)
        {
            FrontierMoneyMesh.Place[] l = Line(n);
            for (int j = 0; j < n; j++)
                l[j] = new FrontierMoneyMesh.Place { At = scratch.At[j], Half = part * scratch.Half[j] + lines * scratch.Line[j], Tint = Glow, Light = light * scratch.Light[j] };
            mesh.Ribbon(Reach.Tile, l, n, 0);
        }

        /// <summary>Room for the places of a river seen from near.</summary>
        public sealed class Scratch
        {
            public const int Size = 1024;

            public readonly float[] X = new float[Size], Half = new float[Size], Line = new float[Size], Light = new float[Size];
            public readonly Vector3[] At = new Vector3[Size], Side = new Vector3[Size], Up = new Vector3[Size];
        }

        // ---------------------------------------------------------------- grains

        /// <summary>
        /// Grains in it, more where it carries more. Each travels one swell's length over and over: where it goes out another comes
        /// up, so the river runs on everywhere. Most travel close behind a swell's front and spread wide there.
        /// </summary>
        /// <param name="px">A grain's radius in pixels, plus <paramref name="world"/> world units.</param>
        /// <param name="one">Drawn from afar: a stream too thin for its currents has grains of its own colour alone.</param>
        public void Scatter(FrontierMoneyMesh mesh, float count, float px, float world, float light, bool one, MoneyDice dice)
        {
            // in a closed body only a few of them show
            int grains = (int)(count * (Kind == MoneyKind.Fear ? 0.4f : 1) + dice.Next());
            for (int g = 0; g < grains; g++) Grain(mesh, Somewhere(dice), wave, 1, Pace, px, world, light, one && Most < Three, dice);
        }

        /// <summary>From this half width on the currents part from afar (as Why/FrFlow has it, some pixels).</summary>
        const float Three = 0.03f;

        /// <summary>A coin round the eye, of the river as <see cref="DrawNear"/> has drawn it.</summary>
        public void Coin(FrontierMoneyMesh mesh, float x, MoneyEye eye, float px, float world, MoneyDice dice, float slim) =>
            Grain(mesh, x, eye.Hop, Waves, eye.Walk * Fast, px, world, 1, false, dice, slim * full);

        /// <param name="waves">How many swells it goes along before another takes its place.</param>
        /// <param name="slim">How much narrower than it is the river is drawn there.</param>
        void Grain(FrontierMoneyMesh mesh, float x, float hop, int waves, float pace, float px, float world, float light, bool one, MoneyDice dice, float slim = 1)
        {
            float c = dice.Next(), behind = dice.Next() < 0.65f ? 0.5f * c * c : c, spread = slim * Mathf.Lerp(1.15f, 0.65f, Mathf.Min(1, 2 * behind));
            float from = Length <= hop ? 0 : Mathf.Clamp(x - 0.5f * hop, 0, Length - hop), to = Mathf.Min(Length, from + hop), aside = 0;
            Color tint = FrontierLaw.Capital;
            float a = 0, b = spread * dice.Bell(), a2 = 0, b2 = b + 0.3f * slim * dice.Bell();
            if (Kind == MoneyKind.Gold)
            {
                a = spread * dice.Bell();
                a2 = a + 0.3f * slim * dice.Bell();
            }
            else
            {
                // it keeps to the current of its colour: aside of the middle as the eye sees it
                int i = Slot(0.5f * (from + to), out float k);
                Vector2 share = Vector2.Lerp(buys[i], buys[i + 1], k);
                Tier t = one ? own : What(share, dice.Next());
                float lo = one ? 0 : t == Tier.Matter ? 0 : t == Tier.Life ? share.x : share.x + share.y, hi = one ? 1 : t == Tier.Matter ? share.x : t == Tier.Life ? share.x + share.y : 1;
                float place = 0.5f * (lo + hi) + (Kind == MoneyKind.Desire ? 0.55f : 0.42f) * (hi - lo) * dice.Bell();
                aside = (2 * place - 1) * 1.1f * slim * Mathf.Lerp(half[i], half[i + 1], k);
                behind = Mathf.Repeat(behind - 0.37f * (int)t, 1);
                tint = FrontierTiers.Light(t);
                b *= 0.3f;
                b2 *= 0.3f;
            }

            Vector3 p = At(from, a, b), q = At(to, a2, b2), bend = At(0.5f * (from + to), 0.5f * (a + a2), 0.5f * (b + b2)) - 0.5f * (p + q);
            Vector2 d = new Vector2(q.x - p.x, q.y - p.y);
            float bow = (bend.x * -d.y + bend.y * d.x) / Mathf.Max(d.magnitude, 1e-6f), phase = Mathf.Repeat((-start - behind + (int)(waves * dice.Next())) / waves - from / hop, 1);
            float bright = Bright(dice);
            mesh.Grain(Reach.Tile, p, q, new Vector2(bow, bend.z), phase, (to - from) / pace, px * (0.75f + 0.5f * bright), world * (0.75f + 0.4f * bright), tint, light * bright * Even(Kind), false, aside);
        }

        /// <summary>What a grain of a river buys, by a chance: the shares are of matter and of life, the rest is mind.</summary>
        public static Tier What(Vector2 buys, float chance) => chance < buys.x ? Tier.Matter : chance < buys.x + buys.y ? Tier.Life : Tier.Mind;

        /// <summary>Few grains shine, most only glow.</summary>
        internal static float Bright(MoneyDice dice)
        {
            float b = dice.Next();
            return 0.35f + 0.5f * b + 2.2f * Mathf.Pow(b, 24);
        }

        /// <summary>A place along it, as likely as there is money.</summary>
        public float Somewhere(MoneyDice dice)
        {
            float money = dice.Next() * Carried * Fast;
            for (int i = 1; i < gone.Length; i++)
            {
                float part = 0.5f * (flow[i] + flow[i - 1]) * (gone[i] - gone[i - 1]);
                if (money <= part) return Mathf.Lerp(gone[i - 1], gone[i], part > 0 ? money / part : 0);
                money -= part;
            }

            return Length;
        }

        /// <summary>How far it is open at a place: 1 at the height of a leap, 0 on the ground.</summary>
        public float Open(int i) => open[i];

        /// <summary>Its places, for whoever looks for the ones near the eye.</summary>
        public int Places => gone.Length;

        /// <summary>A place, how far along it is, how far from the one before, and half the river's width there.</summary>
        public Vector3 Place(int i, out float x, out float length, out float width)
        {
            x = gone[i];
            length = i > 0 ? gone[i] - gone[i - 1] : 0;
            width = half[i] * full;
            return middle[i];
        }
    }
}
