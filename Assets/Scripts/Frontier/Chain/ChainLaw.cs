using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where everything stands on the mountain, in one year and for one shape of the screen.
    ///
    /// Height is counted, not chosen: one equal step for every step of work beneath a thing (<see cref="ChainNet.Node.level"/>).
    /// Its pool is as large as the money that goes through it in a year. The stair is the way down from the peak along what is
    /// hardest to go round; it comes toward the viewer in a slow bend. All else stands as near as it can to where it belongs:
    /// what works on life to the left, on matter to the right, what serves the peak in the middle; the lower, the further in
    /// front, and never before something lower. A trade that lives through the years stands near where it stood a year later.
    ///
    /// The rock falls away from the shore of a pool in steps, one for every step of work, and the mountain is the highest of all
    /// bodies over a place (<see cref="Height"/>). WhyMountain.hlsl mirrors the shore, the brim, the wobble and the steps.
    /// Plain arithmetic on what never changes after loading: any thread.
    /// </summary>
    public sealed class ChainLaw
    {
        /// <summary>The height of what comes out of the earth, and how much further out a wall stands one step lower.</summary>
        public const float Floor = 0.10f, Lean = 0.16f;

        /// <summary>No pool is drawn smaller than this.</summary>
        public const float Smallest = 0.014f;

        /// <summary>The uneven walls: a square of noise that repeats every <see cref="NoiseTile"/> units.</summary>
        public const int NoiseSize = 256;

        public const float NoiseTile = 12.8f;

        /// <summary>The part of a step's tread in which the wall falls; the rest is flat.</summary>
        public const float Wall = 0.34f;

        readonly ChainNet.Node[] facts;
        readonly double[] stake;

        public readonly int Moment;
        public readonly bool Upright;

        /// <summary>Half the mountain's width, its height from the lowest step to the highest there ever is, one step, one tread.</summary>
        public readonly float Half, High, Step, Tread;

        /// <summary>The area of a billion dollars (<see cref="ChainNet.Node.Size"/>): the same in every year.</summary>
        public readonly float Scale;

        /// <summary>The highest level of this year.</summary>
        public readonly float Top;

        /// <summary>Where the middle of each node's pool lies, and its radius (0: no sum is known), by <see cref="ChainNet.Node.Index"/>.</summary>
        public readonly Vector3[] At;

        public readonly float[] Radius;

        /// <summary>What stands at the head of the stair: of the firms on the highest step that has a price, the one into which most is put.</summary>
        public int Peak { get; private set; } = -1;

        /// <summary>The stair: what is paid from step to step, the highest first; and who stands on it, the peak first.</summary>
        public ChainNet.Link[] Stair { get; private set; } = Array.Empty<ChainNet.Link>();

        public int[] Steps { get; private set; } = Array.Empty<int>();

        /// <param name="high">From the lowest step to the highest there ever is: a tall screen lets it be higher (<see cref="ChainRoot.High"/>).</param>
        public ChainLaw(ChainNet net, int moment, bool upright, float high, ChainLaw later = null)
        {
            Moment = moment;
            Upright = upright;
            facts = net.Moments[moment].Facts;
            Top = net.Moments[moment].Top;
            Half = upright ? 3.15f : 6.9f;
            High = high;
            Step = High / Mathf.Max(1, net.Top - 1);
            Tread = upright ? 0.12f : 0.16f;
            double most = 1;
            foreach (ChainNet.Moment m in net.Moments)
            {
                double sum = 0;
                foreach (ChainNet.Node n in m.Facts) sum += n != null ? Math.Max(0, n.Size) : 0;
                most = Math.Max(most, sum);
            }

            Scale = Mathf.Min(upright ? 0.95e-4f : 2.3e-4f, (float)((upright ? 0.25 : 0.30) * Half * 12 / most));
            At = new Vector3[facts.Length];
            Radius = new float[facts.Length];
            stake = new double[facts.Length];
            foreach (ChainNet.Flow f in net.RainIn(moment))
            {
                if (f.to >= 0) stake[f.to] += Math.Max(0, f.usd);
            }

            for (int i = 0; i < facts.Length; i++)
            {
                if (!Here(i)) continue;
                Radius[i] = RadiusOf(facts[i].Size);
                At[i].y = Floor + Step * (Level(i) - 1);
            }

            FindStair();
            Place(later);
            Raise();
        }

        public bool Here(int i) => facts[i] != null;

        float Level(int i) => Mathf.Max(1, facts[i].level);

        bool Priced(int i) => facts[i] != null && facts[i].Size > 0;

        /// <summary>The radius of a pool, or half the breadth of a stream: the same money lying and falling.</summary>
        public float RadiusOf(double size) => Mathf.Sqrt((float)Math.Max(0, size) * Scale / Mathf.PI);

        /// <summary>The radius its rock is built around.</summary>
        public float Body(int i) => Mathf.Max(Smallest, Radius[i]);

        // ---- the stair

        void FindStair()
        {
            int n = facts.Length;
            List<int> order = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (Here(i)) order.Add(i);
            }

            if (order.Count == 0) return;
            order.Sort((a, b) => Level(a) != Level(b) ? Level(a).CompareTo(Level(b)) : a.CompareTo(b));

            // at every step to the maker that is hardest to go round, weighed by all that follows under it
            float[] worth = new float[n];
            ChainNet.Link[] down = new ChainNet.Link[n];
            foreach (int i in order)
            {
                foreach (ChainNet.Link l in facts[i].Needs)
                {
                    if (!Lower(i, l) || l.usd <= 0 || !Priced(l.from) || l.Gate + 0.02f + worth[l.from] <= worth[i]) continue;
                    worth[i] = l.Gate + 0.02f + worth[l.from];
                    down[i] = l;
                }
            }

            bool firms = false;
            float head = 1;
            foreach (int i in order) head = Mathf.Max(head, Priced(i) ? Level(i) : 1);
            foreach (int i in order) firms |= Level(i) >= head && Priced(i) && facts[i].kind == "company";
            foreach (int i in order)
            {
                if (Level(i) < head || !Priced(i) || firms && facts[i].kind != "company") continue;
                if (Peak < 0 || (stake[i], facts[i].Size).CompareTo((stake[Peak], facts[Peak].Size)) > 0) Peak = i;
            }

            if (Peak < 0) Peak = order[order.Count - 1];
            List<ChainNet.Link> stair = new List<ChainNet.Link>();
            List<int> steps = new List<int> { Peak };
            int at = Peak;
            while (down[at] != null)
            {
                stair.Add(down[at]);
                steps.Add(at = down[at].from);
            }

            // where no payment is known any more: on down along what the last one cannot do without
            while (Level(at) > 1)
            {
                ChainNet.Link next = null;
                foreach (ChainNet.Link l in facts[at].Needs)
                {
                    if (Lower(at, l) && (next == null || l.Gate > next.Gate)) next = l;
                }

                if (next == null) break;
                stair.Add(next);
                steps.Add(at = next.from);
            }

            Stair = stair.ToArray();
            Steps = steps.ToArray();
        }

        bool Lower(int i, ChainNet.Link l) => Here(l.from) && Level(l.from) <= Level(i) - 1;

        // ---- places

        void Place(ChainLaw later)
        {
            int n = facts.Length;
            float deep = Upright ? 0.40f : 0.46f, sway = Upright ? 0.26f : 0.30f, wide = Upright ? 0.15f : 0.20f, gap = Upright ? 0.07f : 0.085f, lean = Lean * Mathf.Sqrt(Step);
            const float front = -2.5f, shore = -2.95f;
            float Row(int i) => front + deep * (Level(i) - 1);
            float Room(int i, int j) => Radius[i] + Radius[j] + gap + lean * Mathf.Abs(Level(i) - Level(j));

            // the stair first, from the back to the front in a slow bend, each step clear of those below it
            List<int> done = new List<int>(Steps);
            for (int k = 0; k < Steps.Length; k++)
            {
                At[Steps[k]].x = k == 0 ? 0 : sway * Mathf.Sin(2 * k + 0.6f);
                At[Steps[k]].z = Row(Steps[k]);
            }

            for (int k = Steps.Length - 1; k >= 0; k--)
            {
                int i = Steps[k];
                foreach (int j in Steps)
                {
                    if (Level(j) >= Level(i)) continue;
                    float need = 0.8f * Room(i, j), dx = At[i].x - At[j].x;
                    if (Mathf.Abs(dx) < need) At[i].z = Mathf.Max(At[i].z, At[j].z + Mathf.Sqrt(need * need - dx * dx));
                }
            }

            // then all others, the lowest first and the largest first
            HashSet<int> stands = new HashSet<int>(Steps);
            List<int> rest = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (Priced(i) && !stands.Contains(i)) rest.Add(i);
            }

            rest.Sort((a, b) => Level(a) != Level(b) ? Level(a).CompareTo(Level(b)) : facts[b].Size != facts[a].Size ? facts[b].Size.CompareTo(facts[a].Size) : a.CompareTo(b));
            const int Tries = 277;
            float[] z = new float[Tries];
            bool[] bad = new bool[Tries];
            int main = Peak >= 0 ? facts[Peak].chain : -1;
            double balance = 0;
            foreach (int i in rest)
            {
                // a very large pool steps back, so that its near shore still lies on the stage
                float level = Level(i), r = Radius[i], row = Mathf.Max(Row(i), shore + r);
                // the mountain is wide at its foot and narrow at its peak
                float half = Half * (1 - 0.62f * Mathf.Pow((level - 1) / Mathf.Max(1, Top - 1), 1.2f));
                bool core = facts[i].chain == main || level > 0.62f * Top;
                float[] works = facts[i].works;
                float side = works[2] >= works[0] && works[2] >= works[1] ? balance > 0 ? -1 : 1 : works[0] > works[1] ? 1 : -1;
                float want = core ? 0 : side * (half - r) * (r < 0.5f ? 0.55f : 0.50f);
                if (later != null && later.Here(i)) want = Mathf.Lerp(want, later.At[i].x, 0.8f);
                for (int k = 0; k < Tries; k++)
                {
                    z[k] = row;
                    float x = Mathf.Lerp(-Half, Half, k / (Tries - 1f));
                    bad[k] = Mathf.Abs(x) + r > Half + 0.25f;
                }

                foreach (int j in done)
                {
                    if (Level(j) > level) continue;
                    float room = Room(i, j);
                    for (int k = 0; k < Tries; k++)
                    {
                        float dx = Mathf.Lerp(-Half, Half, k / (Tries - 1f)) - At[j].x;
                        if (Mathf.Abs(dx) < room) z[k] = Mathf.Max(z[k], At[j].z + Mathf.Sqrt(room * room - dx * dx));
                    }
                }

                foreach (int j in done)
                {
                    if (Level(j) <= level) continue;
                    // no higher one may stand in it, or before it
                    float room = Room(i, j), hides = 0.8f * r + Radius[j] + 0.10f + 0.035f * (Level(j) - level);
                    for (int k = 0; k < Tries; k++)
                    {
                        float dx = Mathf.Lerp(-Half, Half, k / (Tries - 1f)) - At[j].x, dz = z[k] - At[j].z;
                        bad[k] |= dx * dx + dz * dz < room * room || dz > -0.1f && Mathf.Abs(dx) < hides;
                    }
                }

                int best = 0;
                float least = float.PositiveInfinity;
                for (int k = 0; k < Tries; k++)
                {
                    float x = Mathf.Lerp(-Half, Half, k / (Tries - 1f)), clear = OffStair(x, z[k]) - r - wide, over = Mathf.Abs(x) + r - half - 0.4f;
                    float cost = (z[k] - row) * (z[k] - row) * (core ? 0.7f : 1.2f) + (x - want) * (x - want) * (core ? 1.5f : 0.32f) + (clear < 0 ? 40 * clear * clear + 3 : 0) +
                        (over > 0 ? over * over : 0) + (bad[k] ? 1000 : 0);
                    if (cost >= least) continue;
                    least = cost;
                    best = k;
                }

                At[i].x = Mathf.Lerp(-Half, Half, best / (Tries - 1f));
                At[i].z = z[best];
                done.Add(i);
                stands.Add(i);
                if (!core) balance += Math.Sign(At[i].x) * facts[i].Size;
            }

            // what has no price stands on the wall of what it goes into
            for (int i = 0; i < n; i++)
            {
                if (!Here(i) || stands.Contains(i)) continue;
                int into = Peak;
                float need = -1;
                foreach (ChainNet.Link l in facts[i].Feeds)
                {
                    if (l.need <= need || !stands.Contains(l.to) || !Priced(l.to)) continue;
                    need = l.need;
                    into = l.to;
                }

                float a = 2.39996f * i, d = Radius[into] + 0.10f + 0.05f * (i % 3);
                At[i].x = At[into].x + d * Mathf.Sin(a);
                At[i].z = At[into].z - Mathf.Abs(d * Mathf.Cos(a));
            }
        }

        /// <summary>How far a place is from the line of the stair, seen from above.</summary>
        float OffStair(float x, float z)
        {
            float least = 9;
            for (int k = 0; k + 1 < Steps.Length; k++)
            {
                Vector3 a = At[Steps[k]], b = At[Steps[k + 1]];
                float ux = b.x - a.x, uz = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * ux + (z - a.z) * uz) / Mathf.Max(ux * ux + uz * uz, 1e-9f));
                float dx = x - a.x - t * ux, dz = z - a.z - t * uz;
                least = Mathf.Min(least, Mathf.Sqrt(dx * dx + dz * dz));
            }

            return least;
        }

        // ---- the rock

        const float Uneven = 0.075f, Second = 0.75f, Third = 0.45f, Fourth = 0.25f;

        /// <summary>Keeps the area right whatever the shore does: WhyMountain.hlsl has the same number.</summary>
        const float SameArea = 0.99744f;

        /// <summary>What makes each shore its own: four turns, the same in every year.</summary>
        public static Vector4 Phase(int i)
        {
            uint seed = (uint)i * 2654435761u + 12345u;
            float Next()
            {
                seed = seed * 1664525u + 1013904223u;
                return (seed >> 8) * (6.2831853f / 16777216f);
            }

            return new Vector4(Next(), Next(), Next(), Next());
        }

        /// <summary>How far the shore lies from the middle in a direction (0: toward the viewer, a quarter turn: to the right), as a part of the radius.</summary>
        public static float Outline(Vector4 phase, float a) =>
            SameArea * (1 + Uneven * (Mathf.Cos(2 * a + phase.x) + Second * Mathf.Cos(3 * a + phase.y) + Third * Mathf.Cos(4 * a + phase.z) + Fourth * Mathf.Cos(5 * a + phase.w)));

        /// <summary>The flat edge between the water and the first wall.</summary>
        public static float Brim(float radius) => 0.020f + 0.105f * Mathf.Exp(-radius / 0.10f);

        static float[] noise;

        /// <summary>How far the walls stand in or out over a place, units: a square that repeats, for the shaders and for this class alike.</summary>
        public static float[] Noise()
        {
            if (noise != null) return noise;
            float[] all = new float[NoiseSize * NoiseSize];
            Octave(all, 17, 0.075f, 11);
            Octave(all, 44, 0.055f, 12);
            Octave(all, 115, 0.022f, 13);
            return noise = all;
        }

        static void Octave(float[] into, int cells, float high, uint seed)
        {
            float[] at = new float[cells * cells];
            uint s = seed * 7919u;
            for (int i = 0; i < at.Length; i++)
            {
                s = s * 1664525u + 1013904223u;
                at[i] = (s >> 8) * (2f / 16777216f) - 1;
            }

            for (int y = 0; y < NoiseSize; y++)
            {
                float v = (y + 0.5f) * cells / NoiseSize;
                int v0 = (int)v % cells, v1 = (v0 + 1) % cells;
                float fv = v - (int)v;
                fv = fv * fv * (3 - 2 * fv);
                for (int x = 0; x < NoiseSize; x++)
                {
                    float u = (x + 0.5f) * cells / NoiseSize;
                    int u0 = (int)u % cells, u1 = (u0 + 1) % cells;
                    float fu = u - (int)u;
                    fu = fu * fu * (3 - 2 * fu);
                    into[y * NoiseSize + x] += high * Mathf.Lerp(Mathf.Lerp(at[v0 * cells + u0], at[v0 * cells + u1], fu), Mathf.Lerp(at[v1 * cells + u0], at[v1 * cells + u1], fu), fv);
                }
            }
        }

        static float Wobble(float x, float z)
        {
            float u = (x / NoiseTile - Mathf.Floor(x / NoiseTile)) * NoiseSize - 0.5f, v = (z / NoiseTile - Mathf.Floor(z / NoiseTile)) * NoiseSize - 0.5f;
            int u0 = Mathf.FloorToInt(u), v0 = Mathf.FloorToInt(v);
            float fu = u - u0, fv = v - v0;
            u0 = (u0 + NoiseSize) % NoiseSize;
            v0 = (v0 + NoiseSize) % NoiseSize;
            int u1 = (u0 + 1) % NoiseSize, v1 = (v0 + 1) % NoiseSize;
            float[] n = noise;
            return Mathf.Lerp(Mathf.Lerp(n[v0 * NoiseSize + u0], n[v0 * NoiseSize + u1], fu), Mathf.Lerp(n[v1 * NoiseSize + u0], n[v1 * NoiseSize + u1], fu), fv);
        }

        const float Cell = 0.05f;
        float[] height;
        float left, near;
        int across, back;

        void Raise()
        {
            Noise();
            List<int> bodies = new List<int>();
            float right = float.NegativeInfinity, far = float.NegativeInfinity;
            left = near = float.PositiveInfinity;
            for (int i = 0; i < facts.Length; i++)
            {
                if (!Here(i)) continue;
                bodies.Add(i);
                left = Mathf.Min(left, At[i].x - Radius[i] - 1.1f);
                right = Mathf.Max(right, At[i].x + Radius[i] + 1.1f);
                near = Mathf.Min(near, At[i].z - Radius[i] - 0.8f);
                far = Mathf.Max(far, At[i].z + Radius[i] + 0.5f);
            }

            if (bodies.Count == 0)
            {
                height = new float[1];
                across = back = 1;
                return;
            }

            across = Mathf.CeilToInt((right - left) / Cell) + 1;
            back = Mathf.CeilToInt((far - near) / Cell) + 1;
            height = new float[across * back];
            Vector4[] phases = bodies.ConvertAll(Phase).ToArray();
            Parallel.For(0, back, row =>
            {
                float z = near + row * Cell;
                for (int b = 0; b < bodies.Count; b++)
                {
                    int i = bodies[b];
                    float r = Body(i), reach = 1.2f * r + 1.1f * Tread * (At[i].y / Step + 1) + 0.28f, dz = z - At[i].z;
                    if (Mathf.Abs(dz) >= reach) continue;
                    float half = Mathf.Sqrt(reach * reach - dz * dz), brim = Brim(r);
                    int from = Mathf.Max(0, Mathf.CeilToInt((At[i].x - half - left) / Cell)), to = Mathf.Min(across - 1, Mathf.FloorToInt((At[i].x + half - left) / Cell));
                    for (int c = from; c <= to; c++)
                    {
                        float x = left + c * Cell, dx = x - At[i].x, e = Mathf.Sqrt(dx * dx + dz * dz) - r * Outline(phases[b], Mathf.Atan2(dx, -dz));
                        float y = At[i].y - Step * Drop(e + Wobble(x, z) * Mathf.Clamp01(e / 0.12f), brim);
                        if (y > height[row * across + c]) height[row * across + c] = y;
                    }
                }
            });
        }

        /// <summary>How many steps the wall has fallen at a distance from the shore.</summary>
        float Drop(float e, float brim)
        {
            float u = Mathf.Max(0, e - brim) / Tread, k = Mathf.Floor(u), w = Mathf.Clamp01((u - k) / Wall);
            return k + w * w * (3 - 2 * w);
        }

        /// <summary>How high the mountain is over a place (0: beside it).</summary>
        public float Height(float x, float z)
        {
            float u = (x - left) / Cell, v = (z - near) / Cell;
            if (u < 0 || v < 0 || u >= across - 1 || v >= back - 1) return 0;
            int c = (int)u, r = (int)v;
            float fu = u - c, fv = v - r;
            int i = r * across + c;
            return Mathf.Lerp(Mathf.Lerp(height[i], height[i + 1], fu), Mathf.Lerp(height[i + across], height[i + across + 1], fu), fv);
        }

        /// <summary>The middle of its pool can be seen from there: nothing higher stands between.</summary>
        public bool Seen(int i, Vector3 eye)
        {
            Vector3 p = At[i] + new Vector3(0, 0.02f, 0), way = eye - p;
            float clear = 1.15f * Mathf.Max(0.02f, Radius[i]), flat = Mathf.Max(1e-3f, new Vector2(way.x, way.z).magnitude);
            for (float d = clear; d < 9 && d < flat; d += 0.06f)
            {
                Vector3 q = p + way * (d / flat);
                if (q.y > High + 1) break;
                if (Height(q.x, q.z) > q.y + 0.01f) return false;
            }

            return true;
        }

        // ---- the streams

        /// <summary>The place on the shore of a pool that looks toward another place; a smaller <paramref name="part"/> lies in the water.</summary>
        public Vector3 Shore(int i, float x, float z, float part = 1)
        {
            float a = Mathf.Atan2(x - At[i].x, -(z - At[i].z)), r = Body(i) * Outline(Phase(i), a) * part;
            return new Vector3(At[i].x + r * Mathf.Sin(a), At[i].y, At[i].z - r * Mathf.Cos(a));
        }

        static readonly float[] Bends = { 0, 0.12f, -0.12f, 0.25f, -0.25f, 0.42f, -0.42f, 0.65f, -0.65f, 0.95f, -0.95f };

        /// <summary>
        /// The way of what is paid, from who pays (first) to who is paid (last): over the shore, thrown a little, down into the pool.
        /// It goes round the rock and not through it. To someone who stands no lower it must be lifted: it goes over in a high arc.
        /// </summary>
        public Vector3[] Way(ChainNet.Link l, int places = ChainGpu.WaySteps)
        {
            bool falls = At[l.to].y > At[l.from].y + 0.5f * Step;
            float lift = falls ? 0.02f : 0.42f, least = float.PositiveInfinity, bend = 0;
            Vector3[] way = new Vector3[places];
            foreach (float b in Bends)
            {
                Throw(l, b, lift, way);
                float most = 0, under = 0;
                for (int k = 0; k < places; k++)
                {
                    float t = k / (places - 1f);
                    if (t < 0.06f || t > 0.88f) continue;
                    float rock = Height(way[k].x, way[k].z);
                    most = Mathf.Max(most, rock);
                    under = Mathf.Max(under, rock + 0.03f - way[k].y);
                }

                float cost = (falls ? 6 * Mathf.Max(0, most - way[0].y - 0.05f) : 0) + 1.2f * under + 0.8f * Mathf.Abs(b);
                if (cost >= least) continue;
                least = cost;
                bend = b;
            }

            Throw(l, bend, lift, way);
            float[] up = new float[places];
            for (int k = 0; k < places; k++)
            {
                float t = k / (places - 1f);
                up[k] = t > 0.02f && t < 0.9f ? Mathf.Max(way[k].y, Height(way[k].x, way[k].z) + 0.03f) : way[k].y;
            }

            for (int k = 0; k < places; k++)
            {
                float t = k / (places - 1f);
                if (t <= 0.04f || t >= 0.9f) continue;
                float sum = 0;
                for (int j = -2; j <= 2; j++) sum += up[Mathf.Clamp(k + j, 0, places - 1)];
                float m = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.3f);
                way[k].y = Mathf.Max(0.2f * sum, Mathf.Lerp(0.2f * sum, up[k], m));
            }

            return way;
        }

        void Throw(ChainNet.Link l, float bend, float lift, Vector3[] way)
        {
            Vector3 a = At[l.to], b = At[l.from], p = Shore(l.to, b.x, b.z), q = Shore(l.from, a.x, a.z, 0.45f);
            float drop = p.y - q.y, dx = q.x - p.x, dz = q.z - p.z, far = Mathf.Sqrt(dx * dx + dz * dz);
            float h = lift + 0.05f * far + (drop < 0.1f ? Mathf.Max(0, -drop) + 0.35f * far : 0), up = 2 * h + 2 * Mathf.Sqrt(Mathf.Max(0, h * h + h * Mathf.Max(drop, -0.999f * h))), down = up + drop;
            for (int k = 0; k < way.Length; k++)
            {
                float t = k / (way.Length - 1f), s = bend * Mathf.Sin(Mathf.PI * t);
                way[k] = new Vector3(p.x + dx * t - dz * s, p.y + up * t - down * t * t, p.z + dz * t + dx * s);
            }
        }
    }
}
