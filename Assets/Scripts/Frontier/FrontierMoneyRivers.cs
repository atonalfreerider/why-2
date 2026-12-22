using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>One run of a river of money: places from where it begins to where it joins another or ends.</summary>
    public sealed class MoneyReach
    {
        public int Tile;

        /// <summary>From the summit to a company, not from the land to the summit; and whether it touches the summit city.</summary>
        public bool Air, Stem;

        /// <summary>The company whose gold it is; null for what people spend.</summary>
        public string Of;

        /// <summary>u, v (2025 size) and the height in steps in 2025.</summary>
        public readonly List<Vector3> At = new List<Vector3>();

        /// <summary>What runs through each place, as shares of all its tile's spending: toward a desire, away from a fear.</summary>
        public readonly List<Vector2> Flow = new List<Vector2>();

        /// <summary>What it buys at each place, as shares of matter and of life; the rest is mind.</summary>
        public readonly List<Vector2> Buys = new List<Vector2>();

        /// <summary>On the ground: the rank of the ground each place lies on, and how many steps it runs above it.</summary>
        public readonly List<Vector2> Bed = new List<Vector2>();

        /// <summary>How many steps it leaps above that: what runs toward a desire goes in long arcs; and how far each arc is open there, 0 to 1.</summary>
        public readonly List<Vector2> Leap = new List<Vector2>();

        /// <summary>On the ground: the cells its first places stand for; those after them run along the river it joins.</summary>
        public readonly List<int> Cells = new List<int>();
    }

    /// <summary>
    /// The way all of a tile's money takes over the ground to its summit, cell by cell, the smallest rills too: what is spent
    /// toward desires, or what is spent away from fears.
    /// </summary>
    public sealed class MoneyWays
    {
        public const byte None = 255;

        public readonly int N;
        public readonly float Cell, Half;

        /// <summary>Which of the sixteen steps leads on from a cell (<see cref="None"/>: none), and what runs through it.</summary>
        readonly byte[] way, flow;

        /// <summary>What a cell of the tile's land spends on average, as a share of all.</summary>
        public readonly float Each;

        public MoneyWays(int n, float cell, float half, float each)
        {
            N = n;
            Cell = cell;
            Half = half;
            Each = each;
            way = new byte[n * n];
            flow = new byte[n * n];
        }

        // seven powers of ten in a byte
        const float Tens = 7;

        internal void Set(int k, byte step, float share)
        {
            way[k] = step;
            flow[k] = (byte)Mathf.Clamp(Mathf.RoundToInt(255 + 255 / Tens * Mathf.Log10(Mathf.Max(1e-9f, share))), 0, 255);
        }

        public float Flow(int k) => flow[k] == 0 ? 0 : Mathf.Pow(10, (flow[k] - 255) * Tens / 255);

        /// <summary>The next cell, or -1.</summary>
        public int Next(int k) => way[k] == None ? -1 : k + FrontierMoneyRivers.StepX[way[k]] + FrontierMoneyRivers.StepY[way[k]] * N;

        public Vector2 Place(int k) => new Vector2((k % N + 0.5f) * Cell - Half, (k / N + 0.5f) * Cell - Half);
    }

    /// <summary>
    /// Finds where the rivers of money run. On the ground everyone's money takes the easiest way to the land's summit city:
    /// up the valleys, and along what already flows there, so that streams gather into rivers. From the summit it rises and
    /// divides the same way among the land's largest companies. Worker thread; the lands' own relief decides, nothing is stored.
    /// </summary>
    public static class FrontierMoneyRivers
    {
        /// <summary>Rounds of finding ways and letting what flows there make them easier.</summary>
        const int Rounds = 4;

        /// <summary>Steps from a cell to its neighbours: eight round it, eight as a knight goes.</summary>
        internal static readonly int[] StepX = { 1, 1, 0, -1, -1, -1, 0, 1, 2, 1, -1, -2, -2, -1, 1, 2 }, StepY = { 0, 1, 1, 1, 0, -1, -1, -1, 1, 2, 2, 1, -1, -2, -2, -1 };

        /// <summary>A net of cells in which money finds its way to one of them.</summary>
        sealed class Net
        {
            public readonly int N;
            public readonly float Cell;

            /// <summary>How hard a cell is to cross (0: closed) and its height in world units.</summary>
            public readonly float[] Hard, Rise;

            /// <summary>Money that starts in a cell; after <see cref="Run"/> what flows through it.</summary>
            public readonly Vector2[] From, Flow;

            /// <summary>The next cell on the way, -1 at the end and where no way leads.</summary>
            public readonly int[] Next;

            readonly float[] far, ease;
            readonly int[] order, heap, place;
            int reached, held;

            public Net(int n, float cell)
            {
                N = n;
                Cell = cell;
                int c = n * n;
                Hard = new float[c];
                Rise = new float[c];
                From = new Vector2[c];
                Flow = new Vector2[c];
                Next = new int[c];
                far = new float[c];
                ease = new float[c];
                order = new int[c];
                heap = new int[c + 1];
                place = new int[c];
            }

            /// <summary>Everything that starts finds its way to a cell; <paramref name="gather"/> (0..1) is how strongly it keeps to common ways.</summary>
            public void Run(int end, float gather, float small)
            {
                for (int k = 0; k < ease.Length; k++) ease[k] = Hard[k];
                for (int round = 0; round < Rounds; round++)
                {
                    Find(end);
                    Array.Copy(From, Flow, From.Length);
                    for (int i = reached - 1; i > 0; i--) Flow[Next[order[i]]] += Flow[order[i]];
                    if (round == Rounds - 1) break;
                    for (int k = 0; k < ease.Length; k++)
                        if (Hard[k] > 0) ease[k] = Hard[k] * Mathf.Pow(1 + (Flow[k].x + Flow[k].y) / small, -gather);
                }
            }

            /// <summary>Every cell's way, small enough to keep.</summary>
            public MoneyWays Ways(float half, float each)
            {
                MoneyWays w = new MoneyWays(N, Cell, half, each);
                for (int k = 0; k < Next.Length; k++)
                {
                    byte step = MoneyWays.None;
                    for (byte d = 0; d < 16 && Next[k] >= 0 && step == MoneyWays.None; d++)
                        if (k + StepX[d] + StepY[d] * N == Next[k]) step = d;
                    w.Set(k, step, Flow[k].x + Flow[k].y);
                }

                return w;
            }

            /// <summary>The cheapest way from every cell to one, nearest first.</summary>
            void Find(int end)
            {
                for (int k = 0; k < far.Length; k++)
                {
                    far[k] = float.PositiveInfinity;
                    Next[k] = -1;
                    place[k] = 0;
                }

                far[end] = 0;
                reached = held = 0;
                Push(end);
                while (held > 0)
                {
                    int k = Pop();
                    order[reached++] = k;
                    int x = k % N, y = k / N;
                    for (int d = 0; d < StepX.Length; d++)
                    {
                        int i = x + StepX[d], j = y + StepY[d];
                        if (i < 0 || j < 0 || i >= N || j >= N) continue;
                        int to = j * N + i;
                        if (Hard[to] <= 0 || place[to] < 0) continue;
                        float length = Cell * (d < 8 ? (d & 1) == 0 ? 1f : 1.41421f : 2.23607f), climb = 2.5f * (Rise[to] - Rise[k]);
                        float way = far[k] + Mathf.Sqrt(length * length + climb * climb) * 0.5f * (ease[k] + ease[to]);
                        if (way >= far[to]) continue;
                        far[to] = way;
                        Next[to] = k;
                        if (place[to] == 0) Push(to);
                        else Up(place[to]);
                    }
                }
            }

            void Push(int k)
            {
                heap[++held] = k;
                place[k] = held;
                Up(held);
            }

            int Pop()
            {
                int top = heap[1], last = heap[held--];
                place[top] = -1;
                if (held == 0) return top;
                int i = 1;
                while (true)
                {
                    int c = 2 * i;
                    if (c > held) break;
                    if (c < held && far[heap[c + 1]] < far[heap[c]]) c++;
                    if (far[heap[c]] >= far[last]) break;
                    heap[i] = heap[c];
                    place[heap[i]] = i;
                    i = c;
                }

                heap[i] = last;
                place[last] = i;
                return top;
            }

            void Up(int i)
            {
                int k = heap[i];
                while (i > 1 && far[heap[i / 2]] > far[k])
                {
                    heap[i] = heap[i / 2];
                    place[heap[i]] = i;
                    i /= 2;
                }

                heap[i] = k;
                place[k] = i;
            }

            /// <summary>
            /// The ways that carry at least <paramref name="least"/>, as runs of cells: the largest first, each from its first cell
            /// to the cell of a larger run it joins (or to the end).
            /// </summary>
            public List<List<int>> Runs(int end, float least)
            {
                List<int>[] into = new List<int>[N * N];
                for (int i = 1; i < reached; i++)
                {
                    int k = order[i];
                    if (Flow[k].x + Flow[k].y < least) continue;
                    (into[Next[k]] ??= new List<int>(3)).Add(k);
                }

                List<List<int>> runs = new List<List<int>>();
                Queue<(int cell, int joins)> heads = new Queue<(int, int)>();
                heads.Enqueue((end, -1));
                while (heads.Count > 0)
                {
                    (int k, int joins) = heads.Dequeue();
                    List<int> run = new List<int>();
                    if (joins >= 0) run.Add(joins);
                    while (true)
                    {
                        run.Add(k);
                        List<int> above = into[k];
                        if (above == null) break;
                        int most = above[0];
                        foreach (int a in above)
                            if (Flow[a].x + Flow[a].y > Flow[most].x + Flow[most].y) most = a;
                        foreach (int a in above)
                            if (a != most) heads.Enqueue((a, k));
                        k = most;
                    }

                    run.Reverse();
                    if (run.Count > 2) runs.Add(run);
                }

                return runs;
            }
        }

        /// <summary>A way bent smooth: each place drawn toward its neighbours, the ends held.</summary>
        static void Smooth(List<Vector3> p, int passes)
        {
            for (int s = 0; s < passes; s++)
            {
                Vector3 before = p[0];
                for (int i = 1; i < p.Count - 1; i++)
                {
                    Vector3 now = p[i];
                    p[i] = 0.25f * before + 0.5f * now + 0.25f * p[i + 1];
                    before = now;
                }
            }
        }

        /// <summary>One company a river from the summit ends at: where it floats, where its seat stands, what reaches it (toward a desire, away from a fear), and what it sells: the shares of matter and of life.</summary>
        public struct Mouth
        {
            public Vector3 At;
            public Vector2 Seat, Flow, Sells;
        }

        /// <summary>How high what is wanted leaps over the ground, against the length of a leap.</summary>
        const float LeapHigh = 0.30f;

        /// <summary>About how long a leap over the ground is, in world units.</summary>
        const float LeapLong = 0.62f;

        /// <summary>The net on which money finds its way from a summit to where several companies take it, and what each cell buys.</summary>
        sealed class Fan
        {
            const int N = 96;
            const float Margin = 0.12f;

            public readonly Net Net;
            public readonly int End;

            /// <summary>Where the mouths are, by cell; and of what flows through a cell the shares of matter and life: of all the companies it leads to.</summary>
            public readonly Dictionary<int, int> Mouths = new Dictionary<int, int>();

            public readonly Dictionary<int, Vector2> Buys = new Dictionary<int, Vector2>();
            readonly Vector2 corner;
            readonly float cell;

            /// <param name="to">Where a mouth is, and <paramref name="flow"/> what it takes.</param>
            public Fan(int tile, Vector2 summit, List<Mouth> mouths, Func<Mouth, Vector2> to, Func<Mouth, float> flow)
            {
                Vector2 lo = summit, hi = summit;
                foreach (Mouth m in mouths)
                {
                    lo = Vector2.Min(lo, to(m));
                    hi = Vector2.Max(hi, to(m));
                }

                float side = Mathf.Max(hi.x - lo.x, hi.y - lo.y) + 2 * Margin;
                cell = side / N;
                corner = 0.5f * (lo + hi) - new Vector2(0.5f * side, 0.5f * side);
                Net = new Net(N, cell);
                for (int k = 0; k < N * N; k++)
                {
                    Vector2 at = Middle(k);
                    Net.Hard[k] = Mathf.Exp(0.5f * Wave(at.x, at.y, 0.3f, (uint)tile + 90u));
                }

                End = Cell(summit);
                for (int i = 0; i < mouths.Count; i++)
                {
                    int k = Cell(to(mouths[i]));
                    Net.From[k] += new Vector2(flow(mouths[i]), 0);
                    if (k != End) Mouths[k] = i;
                }

                Net.Run(End, 0.6f, 0.02f);
                foreach (Mouth m in mouths)
                    for (int k = Cell(to(m)); k >= 0; k = Net.Next[k])
                    {
                        Buys.TryGetValue(k, out Vector2 b);
                        Buys[k] = b + flow(m) / Mathf.Max(Net.Flow[k].x, 1e-9f) * m.Sells;
                    }
            }

            int Cell(Vector2 p) => Mathf.Clamp((int)((p.y - corner.y) / cell), 0, N - 1) * N + Mathf.Clamp((int)((p.x - corner.x) / cell), 0, N - 1);

            public Vector2 Middle(int k) => corner + new Vector2(k % N + 0.5f, k / N + 0.5f) * cell;
        }

        /// <summary>
        /// What is wanted rises from the summit in one great arc to the companies of its tile, each branch from where it leaves a larger one: steep
        /// from the ground, then level along the height at which the companies float, and ever more open.
        /// </summary>
        public static List<MoneyReach> Arcs(int tile, Vector3 summit, List<Mouth> mouths)
        {
            List<MoneyReach> reaches = new List<MoneyReach>();
            if (mouths.Count == 0) return reaches;
            Fan fan = new Fan(tile, summit, mouths, m => m.At, m => m.Flow.x);
            Dictionary<int, Vector3> bent = new Dictionary<int, Vector3>();
            foreach (List<int> run in fan.Net.Runs(fan.End, 1e-6f))
            {
                // money runs from the summit outward: the runs are found the other way round
                run.Reverse();
                MoneyReach r = new MoneyReach { Tile = tile, Air = true, Stem = run[0] == fan.End };
                List<Vector3> p = new List<Vector3>(run.Count);
                foreach (int k in run)
                {
                    Vector2 at = fan.Middle(k);
                    p.Add(bent.TryGetValue(k, out Vector3 q) ? q : k == fan.End ? summit : fan.Mouths.TryGetValue(k, out int m) ? mouths[m].At : new Vector3(at.x, at.y, float.NaN));
                }

                Vector3 from = p[0], to = p[p.Count - 1];
                if (float.IsNaN(to.z)) continue;
                float whole = 0, gone = 0;
                for (int i = 1; i < p.Count; i++) whole += Vector2.Distance(p[i - 1], p[i]);
                for (int i = 1; i < p.Count - 1; i++)
                {
                    gone += Vector2.Distance(p[i - 1], p[i]);
                    float x = Mathf.Clamp01(gone / whole);
                    float rise = r.Stem ? Mathf.Pow(1 - Mathf.Pow(1 - x, 2.6f), 1 / 2.6f) : x * x * (3 - 2 * x);
                    p[i] = new Vector3(p[i].x, p[i].y, from.z + (to.z - from.z) * rise);
                }

                // the first cell of the stem climbs by itself: the ground is left straight up
                if (r.Stem) p.InsertRange(1, Climb(p[0], p[1], 8));
                Smooth(p, 20);
                int extra = p.Count - run.Count;
                for (int i = 1; i < run.Count; i++)
                    if (!bent.ContainsKey(run[i])) bent[run[i]] = p[i + extra];
                for (int i = 0; i < p.Count; i++)
                {
                    int k = run[Mathf.Max(i - extra, 1)];
                    r.At.Add(p[i]);
                    r.Flow.Add(new Vector2(fan.Net.Flow[k].x, 0));
                    r.Buys.Add(fan.Buys.TryGetValue(k, out Vector2 b) ? b : Vector2.zero);
                    r.Leap.Add(new Vector2(0, r.Stem ? Mathf.SmoothStep(0, 1, 2.5f * i / p.Count) : 1));
                }

                reaches.Add(r);
            }

            return reaches;
        }

        static IEnumerable<Vector3> Climb(Vector3 a, Vector3 b, int steps)
        {
            for (int i = 1; i < steps; i++)
            {
                float x = (float)i / steps;
                yield return new Vector3(Mathf.Lerp(a.x, b.x, x * x), Mathf.Lerp(a.y, b.y, x * x), Mathf.Lerp(a.z, b.z, x));
            }
        }

        /// <summary>
        /// What is feared for keeps low: from the summit over the ground to the companies' seats, together as long as it can. Largest first,
        /// each from where it leaves a larger one.
        /// </summary>
        /// <param name="rank">The land's rank at a place, and <paramref name="ground"/> the height of the ground at a rank, in steps.</param>
        public static List<MoneyReach> Low(int tile, Vector2 summit, List<Mouth> mouths, Func<Vector2, float> rank, Func<float, float> ground)
        {
            const float over = 0.08f;
            List<MoneyReach> reaches = new List<MoneyReach>();
            if (mouths.Count == 0) return reaches;
            Fan fan = new Fan(tile, summit, mouths, m => m.Seat, m => m.Flow.y);
            Dictionary<int, Vector2> bent = new Dictionary<int, Vector2>();
            foreach (List<int> run in fan.Net.Runs(fan.End, 1e-6f))
            {
                run.Reverse();
                MoneyReach r = new MoneyReach { Tile = tile, Air = true, Stem = run[0] == fan.End };
                List<Vector3> p = new List<Vector3>(run.Count);
                foreach (int k in run) p.Add(bent.TryGetValue(k, out Vector2 q) ? q : k == fan.End ? summit : fan.Mouths.TryGetValue(k, out int m) ? mouths[m].Seat : fan.Middle(k));
                Smooth(p, 14);
                for (int i = 0; i < run.Count; i++)
                {
                    int k = run[Mathf.Max(i, 1)];
                    // as high as the highest ground close by, so that no ridge cuts it
                    float high = rank(p[i]);
                    for (int side = 0; side < 8; side++) high = Mathf.Max(high, rank((Vector2)p[i] + 0.02f * new Vector2(Mathf.Cos(side * 0.7854f), Mathf.Sin(side * 0.7854f))));
                    bent.TryAdd(run[i], p[i]);
                    r.Bed.Add(new Vector2(high, over));
                    r.At.Add(new Vector3(p[i].x, p[i].y, Mathf.Max(0, ground(high)) + over));
                    r.Flow.Add(new Vector2(0, fan.Net.Flow[k].x));
                    r.Buys.Add(fan.Buys.TryGetValue(k, out Vector2 b) ? b : Vector2.zero);
                }

                reaches.Add(r);
            }

            return reaches;
        }

        /// <summary>
        /// The rivers over a tile's ground to its summit, largest first: what runs toward desires in valleys of its own, what runs
        /// from fears in others, as veins lie beside arteries.
        /// </summary>
        /// <param name="least">The smallest stream drawn, as a share of all the tile's spending.</param>
        /// <param name="spend">What a person spends at a rank, against the land's average.</param>
        /// <param name="desire">The share of it that runs toward a desire, at a rank.</param>
        /// <param name="ways">Receives the ways of all of it: toward desires, away from fears.</param>
        public static List<MoneyReach> Ground(FrontierLand land, int tile, Vector2 summit, float least, Func<float, float> spend, Func<float, float> desire, MoneyWays[] ways)
        {
            FrontierLand.Tile t = land.Tiles[tile];
            int each = t.half > 1.3f ? 1 : 2, n = land.Size / each;
            float cell = 2 * t.half / n;
            int row = tile * land.Size * land.Size;
            int end = Mathf.Clamp((int)((summit.y + t.half) / cell), 0, n - 1) * n + Mathf.Clamp((int)((summit.x + t.half) / cell), 0, n - 1);
            Vector2 corner = new Vector2(-t.half, -t.half);
            Vector3 top = new Vector3(summit.x, summit.y, land.Rank(tile, summit).x);
            List<MoneyReach> reaches = new List<MoneyReach>();
            float[] taken = new float[n * n];
            for (int side = 0; side < 2; side++)
            {
                Net net = new Net(n, cell);
                uint seed = (uint)(tile * 31 + 5 + 17 * side);
                float all = 0;
                int inhabited = 0;
                for (int j = 0; j < n; j++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        int k = j * n + i, from = row + j * each * land.Size + i * each;
                        Vector2 f = land.Field[from];
                        float crest = land.Crest[2 * from] / 128f - 1;
                        float u = (i + 0.5f) * cell - t.half, v = (j + 0.5f) * cell - t.half;
                        // a wide unevenness of its own bends every way a little
                        float bend = Wave(u, v, 0.16f, seed) + 0.5f * Wave(u, v, 0.07f, seed + 1);
                        if (f.y > 0)
                        {
                            net.Rise[k] = FrontierLaw.StepHeight * Mathf.Max(0, land.Steps(t.Zone, FrontierLaw.GroundRank(f.x)));
                            float home = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), summit) / 0.2f);
                            net.Hard[k] = Mathf.Exp(0.7f * crest + 0.9f * bend) * (1 + 1.5f * Mathf.Clamp01(1 - f.y / 0.03f)) * (1 + 3 * home * taken[k]);
                            float money = spend(f.x), toward = desire(f.x);
                            net.From[k] = side == 0 ? new Vector2(money * toward, 0) : new Vector2(0, money * (1 - toward));
                            all += money;
                            inhabited++;
                        }
                        else net.Hard[k] = f.y > -0.12f ? 14 : 0;   // a strait can be crossed, the open sea not
                    }
                }

                for (int k = 0; k < net.From.Length; k++) net.From[k] /= all;
                net.Run(end, 0.55f, 0.0002f);
                ways[side] = net.Ways(t.half, 0.5f / Mathf.Max(1, inhabited));
                reaches.AddRange(Reaches(net, end, least, tile, corner, top, side == 0, (at, flow) => Bed(land, tile, at, flow), rank => land.Steps(t.Zone, FrontierLaw.GroundRank(rank))));
                if (side == 0) Mark(net, taken, least);
            }

            return reaches;
        }

        /// <summary>Where one river runs, and a little beside it, the other finds it hard to go.</summary>
        static void Mark(Net net, float[] taken, float least)
        {
            const float wide = 0.05f;
            int r = Mathf.CeilToInt(wide / net.Cell), n = net.N;
            for (int k = 0; k < taken.Length; k++)
            {
                if (net.Flow[k].x < least || net.Hard[k] <= 0) continue;
                int x = k % n, y = k / n;
                for (int j = Mathf.Max(0, y - r); j <= Mathf.Min(n - 1, y + r); j++)
                    for (int i = Mathf.Max(0, x - r); i <= Mathf.Min(n - 1, x + r); i++)
                    {
                        float near = 1 - Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y)) * net.Cell / wide;
                        if (near > taken[j * n + i]) taken[j * n + i] = near;
                    }
            }
        }

        /// <summary>
        /// The rank of the ground a stream runs on: a rill lies where its people stand; the more it carries the more it leaves the
        /// hollows behind and runs level over the ridges beside it.
        /// </summary>
        static float Bed(FrontierLand land, int tile, Vector2 at, float flow)
        {
            float here = land.Rank(tile, at).x, ridge = here;
            for (int i = 0; i < 8; i++) ridge = Mathf.Max(ridge, land.Rank(tile, at + 0.022f * new Vector2(Mathf.Cos(i * 0.7854f), Mathf.Sin(i * 0.7854f))).x);
            return Mathf.Lerp(here, ridge, Large(flow));
        }

        /// <summary>0 for a rill, 1 for a river.</summary>
        internal static float Large(float flow) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.006f, 0.06f, flow));

        /// <summary>A smooth unevenness from -1 to 1, a bend every so many world units.</summary>
        internal static float Wave(float u, float v, float length, uint seed)
        {
            float x = u / length, y = v / length;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float a = x - i, b = y - j;
            a = a * a * (3 - 2 * a);
            b = b * b * (3 - 2 * b);
            return Mathf.Lerp(Mathf.Lerp(FrontierLand.Hash(i, j, seed), FrontierLand.Hash(i + 1, j, seed), a),
                Mathf.Lerp(FrontierLand.Hash(i, j + 1, seed), FrontierLand.Hash(i + 1, j + 1, seed), a), b) * 2 - 1;
        }

        /// <summary>
        /// Runs of cells as smooth ways: a stream ends on the bent line of the river it joins, running along it for its last cells.
        /// Until they are done the third number of a place is the rank of the ground it lies on.
        /// </summary>
        /// <param name="leaps">Whether they go in leaps, as what is wanted does.</param>
        static List<MoneyReach> Reaches(Net net, int end, float least, int tile, Vector2 corner, Vector3 summit, bool leaps, Func<Vector2, float, float> bed, Func<float, float> steps)
        {
            const int passes = 12, together = 4;
            List<MoneyReach> reaches = new List<MoneyReach>();
            Dictionary<int, Vector3> bent = new Dictionary<int, Vector3>();
            Dictionary<int, Vector2> leapt = new Dictionary<int, Vector2>();
            List<int> way = new List<int>();
            foreach (List<int> run in net.Runs(end, least))
            {
                List<Vector3> p = new List<Vector3>(run.Count + together);
                MoneyReach r = new MoneyReach { Tile = tile, Stem = run[run.Count - 1] == end };
                foreach (int k in run)
                {
                    if (!bent.TryGetValue(k, out Vector3 q))
                    {
                        q = corner + new Vector2(k % net.N + 0.5f, k / net.N + 0.5f) * net.Cell;
                        q.z = bed(q, net.Flow[k].x + net.Flow[k].y);
                    }

                    p.Add(k == end ? summit : q);
                    r.Flow.Add(net.Flow[k]);
                }

                // the last cells follow the larger river, so the two run together before they are one
                int joins = run[run.Count - 1], along = net.Next[joins];
                bool stream = bent.ContainsKey(joins);
                way.Clear();
                way.AddRange(run);
                r.Flow[r.Flow.Count - 1] = r.Flow[r.Flow.Count - 2];
                for (int s = 0; s < together && stream && along >= 0 && bent.TryGetValue(along, out Vector3 q); s++, along = net.Next[along])
                {
                    p.Add(q);
                    way.Add(along);
                    r.Flow.Add(r.Flow[r.Flow.Count - 1]);
                }

                Smooth(p, passes);
                if (leaps) Leap(r, p, way, run.Count, leapt);
                for (int i = 0; i < run.Count; i++)
                    if (!bent.ContainsKey(run[i])) bent[run[i]] = p[i];
                for (int i = 0; i < p.Count; i++)
                {
                    float over = Mathf.Lerp(0.07f, 0.13f, Large(r.Flow[i].x + r.Flow[i].y));
                    r.Bed.Add(new Vector2(p[i].z, over));
                    r.At.Add(new Vector3(p[i].x, p[i].y, Mathf.Max(0, steps(p[i].z)) + over + (leaps ? r.Leap[i].x : 0)));
                }

                r.Cells.AddRange(run);
                reaches.Add(r);
            }

            return reaches;
        }

        /// <summary>
        /// A river goes over its land in leaps from height to height, so that no valley pulls it down; the last one ends on the river it joins,
        /// as high as that one is there, and goes on with it.
        /// </summary>
        /// <param name="p">Its places; their ranks rise to the line between the two heights a leap goes from and to.</param>
        /// <param name="way">The cells of its places, the first <paramref name="own"/> its own.</param>
        /// <param name="leapt">How high larger rivers leap over their cells; receives this one's.</param>
        static void Leap(MoneyReach r, List<Vector3> p, List<int> way, int own, Dictionary<int, Vector2> leapt)
        {
            float[] gone = new float[p.Count];
            for (int i = 1; i < p.Count; i++) gone[i] = gone[i - 1] + Vector2.Distance(p[i - 1], p[i]);
            float length = Mathf.Max(gone[own - 1], 1e-4f);
            int arcs = Mathf.Max(1, Mathf.RoundToInt(length / LeapLong));
            leapt.TryGetValue(way[own - 1], out Vector2 joins);
            for (int arc = 0, from = 0; arc < arcs; arc++)
            {
                // it comes down on the highest place about where its share of the way ends
                int to = own - 1;
                if (arc < arcs - 1)
                    for (int i = from + 1, best = -1; i < own - 1; i++)
                        if (Mathf.Abs(gone[i] * arcs / length - arc - 1) < 0.3f && (best < 0 || p[i].z > p[best].z)) to = best = i;
                float span = Mathf.Max(gone[to] - gone[from], 1e-4f), a = p[from].z, b = p[to].z;
                for (int i = arc == 0 ? from : from + 1; i <= to; i++)
                {
                    float k = (gone[i] - gone[from]) / span, open = 0.5f - 0.5f * Mathf.Cos(6.2832f * k);
                    float high = LeapHigh * span / FrontierLaw.StepHeight * (0.8f + 0.2f * Large(r.Flow[i].x + r.Flow[i].y));
                    Vector2 leap = new Vector2(high * open + (arc == arcs - 1 ? joins.x * Mathf.SmoothStep(0, 1, k) : 0), open);
                    p[i] = new Vector3(p[i].x, p[i].y, Mathf.Max(p[i].z, Mathf.Lerp(a, b, k)));
                    r.Leap.Add(leap);
                    leapt.TryAdd(way[i], leap);
                }

                from = to;
            }

            for (int i = own; i < p.Count; i++) r.Leap.Add(leapt.TryGetValue(way[i], out Vector2 theirs) ? theirs : joins);
        }
    }
}
