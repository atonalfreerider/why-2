using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What the shaders of "What next" read (WhyNext.hlsl): how the layers lie in the river in every year, how each arm runs from
    /// the curtain on, and how each strand looks. The river is written when another is chosen; the arms whenever the curtain
    /// moves, blended between the two forecasts it stands between. The meshes never change: a grain only knows its number.
    /// One law holds for every arm of a river, in every year of it: its lane runs on straight and means that nothing changes, and
    /// every doubling lifts it by the same step. So a height is an amount, and the gap between a cloud and what came is the miss.
    /// </summary>
    public sealed class NextGpu
    {
        /// <summary>Places stored along each arm, from the curtain to the end of the forecast.</summary>
        public const int Steps = 64;

        const int Most = NextBook.MostStrands, StrandRows = 4, Who = 4096;

        /// <summary>Soft lights along an arm, and along a layer of the river (NxGrain.shader has the same); dust on the lane of an arm.</summary>
        const int ArmGlow = 40, LayerGlow = 54, LaneDust = 70;

        /// <summary>Forecasts whose place is marked on the ground, at most (NxCurtain.shader has the same).</summary>
        const int Stands = 32;

        static readonly int PastId = Shader.PropertyToID("_NxPast"), ArmId = Shader.PropertyToID("_NxArm"), StrandId = Shader.PropertyToID("_NxStrand"),
            WhoId = Shader.PropertyToID("_NxWho"), TimeId = Shader.PropertyToID("_NxTime"), KnownId = Shader.PropertyToID("_NxKnown"), ShowId = Shader.PropertyToID("_NxShow"),
            RunId = Shader.PropertyToID("_NxRun"), EndsId = Shader.PropertyToID("_NxEnds"), VeilId = Shader.PropertyToID("_NxVeil"),
            BackId = Shader.PropertyToID("_NxBack"), StandId = Shader.PropertyToID("_NxStand"), MarkId = Shader.PropertyToID("_NxMark");

        readonly Texture2D past = Make("Next past", NextBook.MostYears, Most + 1), arm = Make("Next arms", Steps, 2 * Most), strand = Make("Next strands", Most, StrandRows),
            who = Make("Next grains", Who, 2);

        readonly Vector4[] pastRow = new Vector4[NextBook.MostYears * (Most + 1)], armRow = new Vector4[Steps * 2 * Most], strandRow = new Vector4[Most * StrandRows];

        /// <summary>How the arms of one forecast lie side by side, made when the curtain first comes near it.</summary>
        sealed class Fan
        {
            /// <summary>The height an arm keeps to if nothing changes, how far back it runs, the room over and under it, the threads of light round it.</summary>
            public readonly float[] Lane = new float[Most], Back = new float[Most], Over = new float[Most], Under = new float[Most], Threads = new float[Most];

            /// <summary>The arms as they are drawn, two rows each, for so many years told; and which strand every grain belongs to.</summary>
            public Vector4[] Rows, Whose;

            public float Span = -1;
        }

        Fan[] fans = Array.Empty<Fan>();
        Vector4[] whose;

        /// <summary>The same where the curtain stands now, between two forecasts.</summary>
        readonly float[] lane = new float[Most], back = new float[Most], over = new float[Most], under = new float[Most], step = new float[Most];

        /// <summary>Stage units a doubling lifts an arm, and the thickness of an arm against that of the river, for the same amount: one of each for a river.</summary>
        float rise = 1, slim = 0.4f;

        /// <summary>What one asks about alone has the stage for itself: its lane, its step and its room there, and how far it has come to them.</summary>
        readonly float[] askLane = new float[Most], askStep = new float[Most], askOver = new float[Most], askUnder = new float[Most], asked = new float[Most];

        readonly List<NextBook.Strand> asks = new List<NextBook.Strand>();
        int askedFor = -1;
        bool easing;
        float gathered = -1;

        /// <summary>What is asked about has its place on the stage, and the years told are the ones asked for.</summary>
        public bool Settled => !easing && ahead == NextState.Told && askedFor == NextState.Version;

        /// <summary>The thickness every arm would have by its own amount in its newest forecast.</summary>
        readonly float[] wide = new float[Most];

        /// <summary>Where each strand leaves the river at the curtain (from the river's middle), and half its height and depth there.</summary>
        readonly Vector3[] root = new Vector3[Most];

        /// <summary>How bright each strand is, eased; 1 as it is, less while another is asked about.</summary>
        public readonly float[] Glow = new float[Most];

        /// <summary>Threads of light that lie side by side on a unit of an arm's skin.</summary>
        const float ThreadsAUnit = 26;

        /// <summary>Threads of the water from the river's foot to its top, in all its layers.</summary>
        const float RiverThreads = 150;

        /// <summary>Where the curtain stands, and the room of a year ahead.</summary>
        public float Curtain { get; private set; }

        /// <summary>Where the light of the curtain hangs: at the year, or where a stop of the past is told.</summary>
        public float Hangs { get; private set; }

        public float PerYear { get; private set; } = 0.2f;

        /// <summary>The past, as the shaders have it (<see cref="NextStage.Behind"/>).</summary>
        Vector4 behind = new Vector4(0, 2000, 0.06f, 1e4f);

        readonly Vector4[] stand = new Vector4[Stands];

        /// <summary>The small measure beside the foot of the light: where it stands, how high it is, what its height means ("twice as much").</summary>
        public Vector3 Measure { get; private set; }

        public float MeasureHigh { get; private set; }
        public string MeasureWord { get; private set; } = "";

        /// <summary>Whether a height means an amount here: not where things are told in steps that can fall below nothing.</summary>
        public bool Measures { get; private set; }

        float measured, woke;

        readonly Mesh tubes;
        NextBook.Group laid;
        int shape = -1;
        float turned = float.NaN, filled;
        readonly float[] weights = new float[Steps * 4];
        readonly int[] places = new int[Steps];
        float ahead = -1;

        public NextGpu(Mesh tubes) => this.tubes = tubes;

        static Texture2D Make(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        // ------------------------------------------------------------------ the river and the lanes

        /// <summary>Another river, or a stage of another shape.</summary>
        void Lay(NextBook.Group g)
        {
            int years = g.Last - g.First + 1, n = g.Strands.Count;
            float radius = NextStage.Radius;
            for (int s = 0; s < n; s++)
            {
                NextBook.Strand a = g.Strands[s];
                for (int i = 0; i < NextBook.MostYears; i++)
                {
                    int y = Mathf.Min(i, years - 1);
                    pastRow[s * NextBook.MostYears + i] = new Vector4(a.From[y], a.To[y], 0, 0);
                }
            }

            for (int i = 0; i < NextBook.MostYears; i++)
                pastRow[Most * NextBook.MostYears + i] = new Vector4(Mathf.Max(0.10f, radius * g.Thick[Mathf.Min(i, years - 1)]), 0, 0, 0);
            past.SetPixelData(pastRow, 0);
            past.Apply(false, false);

            for (int s = 0; s < n; s++)
            {
                NextBook.Strand k = g.Strands[s];
                NextBook.Cast c = k.casts[0];
                foreach (NextBook.Cast one in k.casts)
                {
                    if (one.from > c.from) c = one;
                }

                wide[s] = 2 * radius * Mathf.Sqrt(Mathf.Max(c.Amount[0], c.Amount[c.Ahead]) / g.Most);
                // threads of the water in every layer: by the most room it ever has
                float room = 0;
                for (int i = 0; i < years; i++) room = Mathf.Max(room, (k.To[i] - k.From[i]) / Mathf.PI);
                strandRow[3 * Most + s] = new Vector4(Mathf.Max(2, Mathf.Round(RiverThreads * room)), 0, 0, 0);
            }

            // one step for a doubling and one thickness for an amount, the same in every year of this river: three of four forecasts stay on
            // the stage with their whole range, the few that would leave it are drawn in softly
            rise = Mathf.Min(MostRise, (NextStage.Upright ? 1.50f : 1.62f) / g.Reach);
            int most = 0;
            for (int c = 0; c < g.Casts.Length; c++) most = Mathf.Max(most, g.Strands.FindAll(k => k.At[c] != null).Count);
            slim = Mathf.Lerp(0.52f, 0.34f, (most - 4) / 20f);
            behind = NextStage.Behind(g);
            for (int i = 0; i < Stands; i++) stand[i] = i < g.Casts.Length ? new Vector4(NextStage.Curtain(g, g.Casts[i]), 0, 0, 0) : new Vector4(-1000, 0, 0, 0);
            fans = new Fan[g.Casts.Length];
            Array.Clear(asked, 0, Most);
            askedFor = -1;
            laid = g;
            shape = NextStage.Version;
            turned = float.NaN;
        }

        /// <summary>A doubling never lifts an arm by more than this.</summary>
        const float MostRise = 4.2f;

        /// <summary>
        /// The lanes of one forecast lie close together, matter below, life over it, mind on top; inside each of them they are ordered by
        /// what was foretold, so that the arms part and do not cross. How wide the delta gets is up to the forecasts.
        /// </summary>
        Fan Lanes(NextBook.Group g, int cast)
        {
            Fan f = new Fan();
            List<NextBook.Strand> there = g.Strands.FindAll(s => s.At[cast] != null);
            float Grows(NextBook.Strand s) => s.At[cast].Mid[Mathf.Min(g.Told, Mathf.Min(s.At[cast].Sure, s.At[cast].Ahead))];
            there.Sort((a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : Grows(a) != Grows(b) ? Grows(a).CompareTo(Grows(b)) : a.Index.CompareTo(b.Index));
            int n = there.Count, tiers = 0;
            for (int i = 1; i < n; i++) tiers += there[i].Tier != there[i - 1].Tier ? 1 : 0;
            float wide01 = n > 1 ? 1.2f * Mathf.Pow(n - 1, 0.25f) * (NextStage.Upright ? 1.05f : 1) : 0, gap = n > 1 ? wide01 / (n - 1 + tiers) : 0, y = NextStage.River - 0.5f * wide01;
            for (int i = 0; i < n; i++)
            {
                int s = there[i].Index;
                if (i > 0) y += there[i].Tier != there[i - 1].Tier ? 2 * gap : gap;
                f.Lane[s] = y;
                // the arms open like the bell of a horn: the middle ones come toward the viewer; neighbours run one behind the other
                float v = n > 1 ? (y - NextStage.River) / (0.5f * wide01) : 0, weave = (i * 2 % 5 - 2) * 0.5f;
                f.Back[s] = (NextStage.Upright ? 0.75f : 1f) * (0.25f - 1.35f * (1 - v * v) + 0.42f * weave);
                Room(y, f.Back[s], out f.Over[s], out f.Under[s]);
                // threads round an arm: as many as its skin has room for
                f.Threads[s] = Mathf.Clamp(Mathf.Round(ThreadsAUnit * Mathf.PI * slim * wide[s]), 9, 44);
            }

            f.Whose = Shared(g, cast) ?? Fill(g, cast, n);
            return f;
        }

        /// <summary>The room over and under a lane, up to where the words begin.</summary>
        static void Room(float y, float z, out float above, out float below)
        {
            above = Mathf.Clamp(NextStage.Ceiling(NextStage.Gate, z) - 0.10f - y, 0.3f, 5f);
            below = Mathf.Clamp(y - 0.085f * NextStage.Height, 0.3f, 5f);
        }

        /// <summary>The grains of another forecast that knows the same things.</summary>
        Vector4[] Shared(NextBook.Group g, int cast)
        {
            for (int c = 0; c < fans.Length; c++)
            {
                if (fans[c] == null) continue;
                bool same = true;
                foreach (NextBook.Strand s in g.Strands) same &= s.At[c] == null == (s.At[cast] == null);
                if (same) return fans[c].Whose;
            }

            return null;
        }

        /// <summary>How much every grain likes every strand: the logarithm of a chance of its own.</summary>
        static float[] likes;

        /// <summary>What takes a moment is made on the worker thread, once.</summary>
        internal static void Ready()
        {
            if (likes != null) return;
            float[] all = new float[Who * Most];
            for (int i = 0; i < all.Length; i++)
            {
                uint h = (uint)(i / Most * 8191 + i % Most) * 2654435761u;
                h = (h ^ h >> 15) * 2246822519u;
                h ^= h >> 13;
                all[i] = Mathf.Log((h >> 8) * (1f / 16777216f) + 1e-7f);
            }

            likes = all;
        }

        /// <summary>
        /// Which strand every grain belongs to: the solid ones by how much of the river's skin a strand has, the loose ones nearly alike
        /// among the arms there are. Each grain has its own order of liking them, so that where one arm joins only its own grains move.
        /// </summary>
        Vector4[] Fill(NextBook.Group g, int cast, int arms)
        {
            int n = g.Strands.Count, from = g.Casts[cast];
            float river = 0, delta = 0; // by how thick each would be
            foreach (NextBook.Strand s in g.Strands)
            {
                river += wide[s.Index];
                if (s.At[cast] != null) delta += wide[s.Index];
            }

            river = Mathf.Max(1e-6f, river);
            delta = Mathf.Max(1e-6f, delta);
            Vector4[] all = new Vector4[2 * Who];
            float[] share = new float[n], per = new float[n];
            int[] some = new int[n];
            for (int row = 0; row < 2; row++)
            {
                float sum = 0;
                int there = 0;
                foreach (NextBook.Strand s in g.Strands)
                {
                    bool arm = s.At[cast] != null, known = arm || s.First <= from;
                    share[s.Index] = row == 1 ? arm ? 0.62f / arms + 0.38f * wide[s.Index] / delta : 0
                        : known ? (0.25f / n + 0.75f * wide[s.Index] / river) * (arm ? 1 : 0.3f) : 0;
                    sum += share[s.Index];
                    if (share[s.Index] <= 0) continue;
                    per[there] = 1 / share[s.Index];
                    some[there++] = s.Index;
                }

                if (there == n)
                {
                    // all of them: every place exactly once, spread by a step that meets each; one after the other would make stripes
                    int s = 0;
                    float edge = share[0] / sum;
                    for (int i = 0; i < Who; i++)
                    {
                        while ((i + 0.5f) / Who > edge && s < n - 1) edge += share[++s] / sum;
                        all[row * Who + i * 1549 % Who] = new Vector4(s, share[s] / sum, 0, 0);
                    }

                    continue;
                }

                for (int i = 0; i < Who; i++)
                {
                    int best = 0;
                    float most = float.MinValue;
                    for (int k = 0; k < there; k++)
                    {
                        float like = likes[i * Most + some[k]] * per[k];
                        if (like <= most) continue;
                        most = like;
                        best = some[k];
                    }

                    all[row * Who + i] = new Vector4(best, share[best] / Mathf.Max(1e-9f, sum), 0, 0);
                }
            }

            return all;
        }

        // ------------------------------------------------------------------ the arms

        void Weigh(float years)
        {
            if (ahead == years) return;
            ahead = years;
            for (int i = 0; i < Steps; i++)
            {
                float h = i / (Steps - 1f) * years;
                int k = Mathf.Max(0, Mathf.Min(Mathf.CeilToInt(years) - 1, (int)h));
                float t = h - k, t2 = t * t, t3 = t2 * t;
                places[i] = k;
                weights[4 * i] = 0.5f * (-t3 + 2 * t2 - t);
                weights[4 * i + 1] = 0.5f * (3 * t3 - 5 * t2 + 2);
                weights[4 * i + 2] = 0.5f * (-3 * t3 + 4 * t2 + t);
                weights[4 * i + 3] = 0.5f * (t3 - t2);
            }
        }

        /// <summary>A curve through the years' values at one of the places along an arm; it holds its last known value.</summary>
        float At(float[] a, int step, int last)
        {
            int k = places[step], w = 4 * step;
            return weights[w] * a[Mathf.Clamp(k - 1, 0, last)] + weights[w + 1] * a[Mathf.Min(k, last)] + weights[w + 2] * a[Mathf.Min(k + 1, last)] + weights[w + 3] * a[Mathf.Min(k + 2, last)];
        }

        /// <summary>A height as it is drawn: exact for the first part of the room there is, then drawn in softly, each still beyond the last, never past the edge.</summary>
        static float Soft(float height, float above, float below)
        {
            float room = height > 0 ? above : below, far = Mathf.Abs(height), exact = Exact * room;
            return far <= exact ? height : Mathf.Sign(height) * (exact + (room - exact) * (1 - Mathf.Exp(-(far - exact) / Mathf.Max(1e-3f, room - exact))));
        }

        /// <summary>So much of the room over and under a lane is true to scale.</summary>
        const float Exact = 0.70f;

        float Radius(float amount) => Mathf.Max(0.024f, slim * NextStage.Radius * Mathf.Sqrt(Mathf.Max(0, amount) / laid.Most));

        void Arms(NextBook.Group g)
        {
            float year = NextState.Turned;
            int a = g.CastAt(year), b = Mathf.Min(a + 1, g.Casts.Length - 1);
            float t = b > a ? Mathf.Clamp01((year - g.Casts[a]) / (g.Casts[b] - g.Casts[a])) : 0;
            Weigh(NextState.Span);
            float past = Mathf.Clamp(year - g.First, 0, g.Last - g.First);
            int i0 = (int)past, i1 = Mathf.Min(i0 + 1, g.Last - g.First);
            float f = past - i0, radius = Mathf.Max(0.10f, NextStage.Radius * Mathf.Lerp(g.Thick[i0], g.Thick[i1], f));
            Fan first = Of(g, a), second = t > 0 ? Of(g, b) : first, near = t < 0.5f ? first : second;
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                bool ina = k.At[a] != null, inb = t > 0 ? k.At[b] != null : ina;
                float there = ina && inb ? 1 : ina ? 1 - t : inb ? t : 0, u = !ina ? 1 : !inb ? 0 : t;
                float lo = Mathf.Lerp(k.From[i0], k.From[i1], f), hi = Mathf.Lerp(k.To[i0], k.To[i1], f);
                float y = 0.5f * radius * (Mathf.Sin(lo) + Mathf.Sin(hi)), hy = Mathf.Max(0.012f, 0.5f * radius * (Mathf.Sin(hi) - Mathf.Sin(lo)));
                root[s] = new Vector3(y, hy, radius * Mathf.Cos(Mathf.Clamp(Mathf.Asin(Mathf.Clamp(y / radius, -1, 1)), -1.5f, 1.5f)));
                strandRow[s] = new Vector4(root[s].x, root[s].y, root[s].z, there);
                step[s] = rise;
                if (ina || inb)
                {
                    // where the other forecast has no such arm its lane is this one's
                    lane[s] = Mathf.Lerp(first.Lane[s], second.Lane[s], u);
                    back[s] = Mathf.Lerp(first.Back[s], second.Back[s], u);
                    over[s] = Mathf.Lerp(first.Over[s], second.Over[s], u);
                    under[s] = Mathf.Lerp(first.Under[s], second.Under[s], u);
                    if (asked[s] <= 0)
                    {
                        for (int i = 2 * s * Steps, end = i + 2 * Steps; i < end; i++) armRow[i] = Vector4.LerpUnclamped(first.Rows[i], second.Rows[i], u);
                    }
                    else
                    {
                        float e = Mathf.SmoothStep(0, 1, asked[s]);
                        lane[s] = Mathf.Lerp(lane[s], askLane[s], e);
                        step[s] = Mathf.Lerp(rise, askStep[s], e);
                        over[s] = Mathf.Lerp(over[s], askOver[s], e);
                        under[s] = Mathf.Lerp(under[s], askUnder[s], e);
                        back[s] = Mathf.Lerp(back[s], AskBack, e);
                        Rows(armRow, k, k.At[ina ? a : b], k.At[inb ? b : a] ?? k.At[ina ? a : b], u, step[s], over[s], under[s]);
                    }
                }

                strandRow[Most + s] = new Vector4(lane[s], back[s], Glow[s], Mathf.Clamp(k.Last - year, 0, NextState.Span));
                // of several that are asked about each has one colour, so that one can tell whose light it is
                strandRow[2 * Most + s] = Upto(asked[s] > 0 && asks.Count > 1 ? Vector4.Lerp(k.Works, Mostly(k.Works), Mathf.SmoothStep(0, 1, asked[s])) : k.Works);
                strandRow[2 * Most + s].w = ina && (near == first || !inb) ? first.Threads[s] : second.Threads[s];
            }

            if (whose != near.Whose || easing || gathered != Gathers())
            {
                whose = near.Whose;
                gathered = Gathers();
                who.SetPixelData(Gather(g), 0);
                who.Apply(false, false);
            }

            for (int s = g.Strands.Count; s < Most; s++) strandRow[s] = Vector4.zero;
            arm.SetPixelData(armRow, 0);
            arm.Apply(false, false);
            turned = year;
        }

        /// <summary>How each arm ends: what left its cloud, and when; what held; how far its middle can be told.</summary>
        void Fates(NextBook.Group g)
        {
            int after = NextState.After;
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                NextBook.Cast c = k.At[NextState.Cast];
                int h = NextState.Measured(k, c, after);
                bool missed = h > 0 && c.Missed(h), alone = NextState.Picked != null || NextState.Example != null;
                strandRow[3 * Most + s].y = alone && !NextState.Asks(k) ? 0 : missed ? 1 : h > 0 && !alone && !c.Untold(h) ? -1 : 0;
                strandRow[3 * Most + s].z = missed ? c.Left(h) : 0;
                // no middle at all where the range is too wide for a number, but a test always tells its own; where it would turn, up to its
                // lowest point, and below nothing where beyond it not even the range is known
                float sure = c == null ? 2 : c.turns ? c.Sure / (float)NextState.Told : c.Vague(NextState.Told) && !(NextState.Example != null && NextState.Asks(k)) ? 0 : 2;
                strandRow[3 * Most + s].w = c != null && c.Lost ? -Mathf.Max(1e-3f, sure) : sure;
            }
        }

        /// <summary>The arms of one forecast, as many years long as are told: while the curtain moves, two of them are blended.</summary>
        Fan Of(NextBook.Group g, int cast)
        {
            Fan f = fans[cast] ??= Lanes(g, cast);
            if (f.Span == ahead) return f;
            f.Span = ahead;
            f.Rows ??= new Vector4[2 * g.Strands.Count * Steps];
            foreach (NextBook.Strand s in g.Strands)
            {
                if (s.At[cast] is NextBook.Cast c) Rows(f.Rows, s, c, c, 0, rise, f.Over[s.Index], f.Under[s.Index]);
            }

            return f;
        }

        /// <summary>One arm between two forecasts of it: its range, its middle and what came as heights over its lane, and how thick it is.</summary>
        void Rows(Vector4[] rows, NextBook.Strand strand, NextBook.Cast a, NextBook.Cast b, float u, float up, float above, float below)
        {
            int s = strand.Index, known = Known(strand, a), known2 = Known(strand, b);
            bool two = u > 0 && a != b;
            float[] came = Calm(a, Mathf.Min(known, NextState.Told), calm), came2 = two ? Calm(b, Mathf.Min(known2, NextState.Told), calm2) : came;
            for (int i = 0; i < Steps; i++)
            {
                float Lift(float[] one, float[] other, int last, int last2)
                {
                    float d = At(one, i, last);
                    if (two) d = Mathf.LerpUnclamped(d, At(other, i, last2), u);
                    return Soft(d * up, above, below);
                }

                float Thickness(float[] one, float[] other, int last, int last2)
                {
                    float d = At(one, i, last);
                    if (two) d = Mathf.LerpUnclamped(d, At(other, i, last2), u);
                    return Radius(d);
                }

                rows[2 * s * Steps + i] = new Vector4(Lift(a.Low80, b.Low80, a.Ahead, b.Ahead), Lift(a.Low50, b.Low50, a.Ahead, b.Ahead), Lift(a.High50, b.High50, a.Ahead, b.Ahead), Lift(a.High80, b.High80, a.Ahead, b.Ahead));
                rows[(2 * s + 1) * Steps + i] = new Vector4(Lift(came, came2, known, known2), i / (Steps - 1f) * ahead <= a.Ahead + 0.01f ? Thickness(a.Amount, b.Amount, a.Ahead, b.Ahead) : 0,
                    Thickness(a.RealAmount, b.RealAmount, known, known2), Lift(a.Mid, b.Mid, a.Ahead, b.Ahead));
            }
        }

        readonly float[] calm = new float[NextBook.MostYears], calm2 = new float[NextBook.MostYears];

        /// <summary>What came as it is drawn: every year together with the two on either side of it, so that an arm is a current and not a rope. Where it begins and where it ends it is exact.</summary>
        static float[] Calm(NextBook.Cast c, int last, float[] into)
        {
            for (int h = 0; h < c.Path.Length && h < into.Length; h++)
            {
                int near = Mathf.Min(2, Mathf.Min(h, last - h));
                into[h] = near <= 0 ? c.Path[h] : near == 1 ? 0.25f * (c.Path[h - 1] + c.Path[h + 1]) + 0.5f * c.Path[h]
                    : 0.0625f * (c.Path[h - 2] + c.Path[h + 2]) + 0.25f * (c.Path[h - 1] + c.Path[h + 1]) + 0.375f * c.Path[h];
            }

            return into;
        }

        /// <summary>Shares as the shaders read them: up to which chance a grain is matter, life, mind; what is left is wealth.</summary>
        internal static Vector4 Upto(Vector4 works) => new Vector4(works.x, works.x + works.y, works.w > 0.002f ? works.x + works.y + works.z : 2, 0);

        /// <summary>All of it in the tier it works in most.</summary>
        static Vector4 Mostly(Vector4 works)
        {
            int best = 0;
            for (int i = 1; i < 4; i++) best = works[i] > works[best] ? i : best;
            Vector4 all = Vector4.zero;
            all[best] = 1;
            return all;
        }

        /// <summary>Years after a forecast that were measured, at most as far as it reaches.</summary>
        static int Known(NextBook.Strand s, NextBook.Cast c)
        {
            int last = Mathf.Clamp(s.Last - c.from, 0, c.Ahead);
            while (last > 0 && float.IsNaN(c.Real[last])) last--;
            return last;
        }

        // ------------------------------------------------------------------ what is asked about alone

        /// <summary>How far back an arm runs that one asks about.</summary>
        const float AskBack = -0.55f;

        /// <summary>The room over and under the river that a card leaves on a phone.</summary>
        const float CardRoom = 2.3f;

        /// <summary>Doublings two things may lie apart and still stand on one scale.</summary>
        const float OneScale = 3;

        /// <summary>Where a layer lies in the river's round in a year: its height from the river's middle.</summary>
        static float Rooted(NextBook.Group g, NextBook.Strand k, int year)
        {
            int i = Mathf.Clamp(year - g.First, 0, g.Last - g.First);
            return 0.5f * Mathf.Max(0.10f, NextStage.Radius * g.Thick[i]) * (Mathf.Sin(k.From[i]) + Mathf.Sin(k.To[i]));
        }

        /// <summary>
        /// One arm, or the few of a test, get the stage for themselves: a step so large that their ranges, what came and what was said
        /// fill the room, at most four times that of the river. One alone runs straight on from its layer. Two that are counted alike stand
        /// on one scale: the higher one is more, and one can pass the other.
        /// </summary>
        void Ask(NextBook.Group g)
        {
            asks.Clear();
            foreach (NextBook.Strand s in g.Strands)
            {
                if (NextState.Asks(s) && s.At[NextState.Cast] != null) asks.Add(s);
            }

            if (asks.Count == 0) return;
            int n = asks.Count, told = NextState.Told;
            float[] low = new float[n], high = new float[n], lift = new float[n];
            bool one = n > 1;
            float now0 = asks[0].Now(asks[0].At[NextState.Cast]);
            for (int i = 0; i < n; i++)
            {
                NextBook.Strand s = asks[i];
                NextBook.Cast c = s.At[NextState.Cast];
                for (int h = 0; h <= Mathf.Min(told, c.Ahead); h++)
                {
                    if (!c.Lost || h <= c.Sure)
                    {
                        low[i] = Mathf.Min(low[i], c.Low80[h]);
                        high[i] = Mathf.Max(high[i], c.High80[h]);
                    }

                    if (float.IsNaN(c.Real[h])) continue;
                    low[i] = Mathf.Min(low[i], c.Real[h]);
                    high[i] = Mathf.Max(high[i], c.Real[h]);
                }

                if (NextState.Example != null)
                {
                    foreach (NextBook.Saying said in NextState.Example.Said)
                    {
                        if (said.Strand != s || !said.Beside(c, out int _, out float off)) continue;
                        low[i] = Mathf.Min(low[i], off);
                        high[i] = Mathf.Max(high[i], off);
                    }
                }

                lift[i] = s.Doublings(s.Now(c), now0);
                one &= Together(s, asks[0]) && s.Plain <= 0 && Mathf.Abs(lift[i]) <= OneScale;
            }

            Room(NextStage.River, AskBack, out float above, out float below);
            // on a phone a card stands under it and the words over it
            if (NextStage.Upright && NextState.Picked != null) (above, below) = (Mathf.Min(above, CardRoom), Mathf.Min(below, CardRoom));
            float foot = NextStage.River - below + 0.25f, top = NextStage.River + above - 0.12f, room = top - foot, up;
            if (n == 1)
            {
                float root = NextStage.River + Rooted(g, asks[0], NextState.From), over = Mathf.Max(0.02f, high[0]), under = Mathf.Max(0.02f, -low[0]);
                // it goes a little up or down where most of what could come lies to one side
                float at = Mathf.Clamp(foot + room * under / (over + under), root - 0.75f, root + 0.75f);
                up = Mathf.Clamp(0.92f * Mathf.Min((top - at) / over, (at - foot) / under), rise, 4 * rise);
                Stand(asks[0], at, up, foot, top);
                return;
            }

            float sum = 0, least = 0, most = 0, middle = 0;
            for (int i = 0; i < n; i++)
            {
                if (!one) lift[i] = 0;
                least = i == 0 ? low[i] + lift[i] : Mathf.Min(least, low[i] + lift[i]);
                most = i == 0 ? high[i] + lift[i] : Mathf.Max(most, high[i] + lift[i]);
                middle += lift[i] / n;
                sum += Mathf.Max(0.02f, high[i] - low[i]);
            }

            float all = one ? Mathf.Max(0.02f, most - least) : sum, free = one ? 0 : 0.5f * (n - 1), fills;
            up = Mathf.Clamp(0.92f * (room - free) / all, rise, 4 * rise);
            fills = Mathf.Min(room, up * all + free);
            float from = one ? Mathf.Clamp(NextStage.River - (middle - least) * up, foot, Mathf.Max(foot, top - fills)) : foot + 0.5f * (room - fills);
            for (int i = 0; i < n; i++)
            {
                // the lowest first: strands come from below, matter to mind
                Stand(asks[i], one ? from + (lift[i] - least) * up : from - low[i] * up, up, foot, top);
                if (!one) from += (high[i] - low[i]) * up + 0.5f;
            }
        }

        /// <summary>Counted alike: in the same unit, or both as parts of a hundred.</summary>
        static bool Together(NextBook.Strand a, NextBook.Strand b) =>
            a.unit == b.unit || (a.unit ?? "").StartsWith("%", StringComparison.Ordinal) && (b.unit ?? "").StartsWith("%", StringComparison.Ordinal);

        void Stand(NextBook.Strand s, float at, float up, float foot, float top)
        {
            int i = s.Index;
            askStep[i] = up;
            askLane[i] = Mathf.Clamp(at, foot + 0.15f, top - 0.15f);
            askOver[i] = Mathf.Max(0.3f, top + 0.12f - askLane[i]);
            askUnder[i] = Mathf.Max(0.3f, askLane[i] - foot + 0.20f);
        }

        /// <summary>How many of the loose grains come to what is asked about: more of them for a cloud that has the stage for itself.</summary>
        float Gathers()
        {
            float all = 0;
            for (int s = 0; s < Most; s++) all += asked[s];
            return Mathf.Min(1, all) * (all > 1 ? 0.46f : 0.34f);
        }

        readonly Vector4[] gather = new Vector4[2 * Who];

        Vector4[] Gather(NextBook.Group g)
        {
            float part = Gathers(), all = 0;
            if (part <= 0) return whose;
            for (int s = 0; s < g.Strands.Count; s++) all += asked[s];
            Array.Copy(whose, gather, gather.Length);
            for (int i = 0; i < Who; i++)
            {
                // each at its own moment
                float chance = (i * 2531 % Who + 0.5f) / Who;
                if (chance >= part) continue;
                float at = i * 1171 % Who / (float)Who * all;
                for (int s = 0; s < g.Strands.Count; s++)
                {
                    at -= asked[s];
                    if (at > 0 || asked[s] <= 0) continue;
                    gather[Who + i].x = s;
                    break;
                }
            }

            return gather;
        }

        // ------------------------------------------------------------------ a frame

        /// <summary>What a height means: "twice as much" where that is neither too small nor too large to be seen, else the nearest step one can say.</summary>
        static readonly (float times, string word)[] Words =
            { (2, "twice as much"), (1.5f, "+50%"), (1.25f, "+25%"), (1.1f, "+10%"), (10, "10 times as much"), (100, "100 times as much"), (1000, "1,000 times as much") };

        /// <summary>One frame: what has changed is written, the rest stays.</summary>
        public void Write(float dt, NextBook.Strand hovered)
        {
            NextBook.Group g = NextState.Group;
            if (g != laid && tubes != null) Count(tubes, g.Strands.Count);
            if (g != laid || shape != NextStage.Version) Lay(g);
            Curtain = NextStage.Curtain(g, NextState.Turned);
            PerYear = NextStage.PerYear(Curtain, NextState.Span);
            if (askedFor != NextState.Version)
            {
                askedFor = NextState.Version;
                Ask(g);
                Fates(g);
                turned = float.NaN;
            }

            bool eased = false;
            easing = false;
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                bool asks = NextState.Asks(k), alone = NextState.Picked != null || NextState.Example != null;
                float want = !alone ? 1 : asks ? 1.35f : 0.05f;
                if (k == hovered && want < 1.2f) want = Mathf.Max(0.6f, want * 1.35f);
                float glow = Mathf.MoveTowards(Glow[s], want, dt * 2.4f), come = Mathf.MoveTowards(asked[s], asks && k.At[NextState.Cast] != null ? 1 : 0, dt / 0.8f);
                eased |= glow != Glow[s];
                easing |= come != asked[s];
                Glow[s] = glow;
                asked[s] = come;
            }

            if (NextState.Turned != turned || easing || ahead != NextState.Span) Arms(g);
            else if (eased)
            {
                for (int s = 0; s < g.Strands.Count; s++) strandRow[Most + s].z = Glow[s];
            }

            strand.SetPixelData(strandRow, 0);
            strand.Apply(false, false);
            Shader.SetGlobalTexture(PastId, past);
            Shader.SetGlobalTexture(ArmId, arm);
            Shader.SetGlobalTexture(StrandId, strand);
            Shader.SetGlobalTexture(WhoId, who);

            // it comes in from the screen's edge on, runs out from there too, and is gone before the stage is
            float west = NextStage.West, east = NextStage.East, edge = Mathf.Max(west, -1.6f * NextStage.HalfWidth);
            float come01 = Mathf.Min(NextStage.Come, NextState.Come), gone = Mathf.Max(Mathf.InverseLerp(0, 0.85f, NextStage.Gone), NextState.Gone);
            // in a test the light ends where the test does, and so it does once one knows what came; else single grains go on for a while
            float far = NextState.Example != null ? 1.0f : Mathf.Lerp((east - Curtain) / Mathf.Max(0.1f, NextStage.Gate - Curtain), 1, NextState.Open ? 0 : NextState.Solid);
            Shader.SetGlobalVector(TimeId, new Vector4(Curtain, PerYear, far, NextState.Span));
            Shader.SetGlobalVector(BackId, behind);
            // once what came fills the cut, the far side of its ring would only show in bits between the arms
            filled = Mathf.MoveTowards(filled, NextState.Picked == null && NextState.Example == null ? NextState.Solid : 0, dt * 2.4f);
            Shader.SetGlobalVector(KnownId, new Vector4(g.First, g.Last - g.First + 1, NextState.Turned, filled));
            Shader.SetGlobalVector(ShowId, new Vector4(come01 >= 1 ? 1000 : Mathf.Lerp(edge, east + 1.5f, come01), gone <= 0 ? -1000 : Mathf.Lerp(edge, east + 1.5f, gone), NextStage.PixelsAtOne, FlowClock.Wrapped));
            float there = Mathf.SmoothStep(0, 1, NextStage.Shown / 0.25f) * (1 - NextState.Aside);
            Shader.SetGlobalVector(RunId, new Vector4(NextState.Ran * NextState.Reach, NextState.Solid, g.Strands.Count, there));
            float aside = Mathf.SmoothStep(0, 1, NextState.Aside);
            Hangs = Mathf.Lerp(Curtain, NextStreams.Cut, aside);
            Shader.SetGlobalVector(VeilId, new Vector4(Hangs, NextStage.Shown, (1 - aside) * (1 - NextStreams.Over), NextStage.Under));
            Shader.SetGlobalVector(EndsId, new Vector4(west, east, NextStage.River, NextStage.Distance));
            // where the light can go back to is always marked; where it can go on to, over the years of what is told, only while one reaches for it
            woke = Mathf.MoveTowards(woke, NextState.Held ? 1 : NextLayer.Pointed ? 0.6f : 0, dt * 3);
            for (int i = 0; i < g.Casts.Length && i < Stands; i++)
                stand[i].y = Mathf.Lerp(i == NextState.Cast ? 0.55f : g.Casts[i] < NextState.Turned ? 0.34f : 0, 0.85f, woke) * (1 - aside);
            Shader.SetGlobalVectorArray(StandId, stand);
            Mark(dt, there);
        }

        /// <summary>The measure stands beside the foot of the light, as high as an amount one can say in words is in this river.</summary>
        void Mark(float dt, float there)
        {
            float up = rise;
            foreach (NextBook.Strand s in asks) up = Mathf.Lerp(rise, askStep[s.Index], Mathf.SmoothStep(0, 1, asked[s.Index]));
            int best = 0;
            for (int i = 0; i < Words.Length; i++)
            {
                float high = Mathf.Log(Words[i].times, 2) * up;
                best = i;
                if (high >= MeasureLeast && high <= MeasureMost) break;
            }

            MeasureHigh = Mathf.Log(Words[best].times, 2) * up;
            MeasureWord = Words[best].word;
            Measure = new Vector3(Curtain + 0.24f, 0.085f * NextStage.Height, NextStage.Bed(Curtain).y);
            Measures = laid.Strands.TrueForAll(Doubles);
            measured = Mathf.MoveTowards(measured, Measures ? 1 : 0, dt * 2);
            Shader.SetGlobalVector(MarkId, new Vector4(Measure.x, Measure.y, Measure.y + MeasureHigh, 0.75f * there * measured));
        }

        const float MeasureLeast = 0.36f, MeasureMost = 2.75f;

        static readonly Predicate<NextBook.Strand> Doubles = s => s.Plain <= 0;

        // ------------------------------------------------------------------ places

        /// <summary>The x of a year as the curtain stands now.</summary>
        public float X(float year)
        {
            float d = year - NextState.Turned;
            if (d >= 0) return Curtain + d * PerYear;
            d = year - behind.y;
            return behind.x + behind.z * (d >= 0 ? d : -behind.w * Mathf.Log(1 - d / behind.w));
        }

        /// <summary>How thick the river is at a place west of the curtain: its radius there.</summary>
        public float River(NextBook.Group g, float x)
        {
            float d = (x - behind.x) / behind.z, year = behind.y + (d >= 0 ? d : -behind.w * (Mathf.Exp(Mathf.Min(60, -d / behind.w)) - 1)), at = Mathf.Clamp(year - g.First, 0, g.Last - g.First);
            int i = (int)at;
            return Mathf.Max(0.10f, NextStage.Radius * Mathf.Lerp(g.Thick[i], g.Thick[Mathf.Min(i + 1, g.Thick.Length - 1)], at - i));
        }

        /// <summary>Where so many doublings of an arm stand, so many years from the curtain.</summary>
        public Vector3 Arm(int s, float h, float doublings) => On(s, h, Soft(doublings * step[s], over[s], under[s]));

        /// <summary>Where the middle of its cloud runs, where what came runs, and the ends of its range.</summary>
        public Vector3 Middle(int s, float h) => On(s, h, Row(2 * s + 1, h).w);

        public Vector3 Real(int s, float h) => On(s, h, Row(2 * s + 1, h).x);

        public Vector3 Low(int s, float h) => On(s, h, Row(2 * s, h).x);

        public Vector3 High(int s, float h) => On(s, h, Row(2 * s, h).w);

        Vector3 On(int s, float h, float above)
        {
            Vector2 bed = NextStage.Bed(Curtain);
            float part = NextStage.Part(h / Mathf.Max(0.5f, ahead));
            return new Vector3(Curtain + h * PerYear, Mathf.Lerp(NextStage.River + bed.x + root[s].x, lane[s], part) + above, Mathf.Lerp(bed.y, back[s], part));
        }

        Vector4 Row(int row, float h)
        {
            float at = Mathf.Clamp01(h / Mathf.Max(0.5f, ahead)) * (Steps - 1);
            int i = Mathf.Min((int)at, Steps - 2);
            return Vector4.Lerp(armRow[row * Steps + i], armRow[row * Steps + i + 1], at - i);
        }

        /// <summary>How thick an arm is there: its reality where it has run, else what was expected.</summary>
        public float Thick(int s, float h, bool real)
        {
            Vector4 v = Row(2 * s + 1, h);
            return real ? v.z : v.y;
        }

        /// <summary>Bounds that hold the whole stage: the shaders place things, so the meshes' own would not do.</summary>
        public static Bounds Stage => new Bounds(new Vector3(-6, 4, 0), new Vector3(46, 26, 20));

        // ------------------------------------------------------------------ the meshes

        /// <summary>What a mesh is made of. Working it out takes a while, so that is done on the worker thread; the main thread only hands it on.</summary>
        internal abstract class Form
        {
            const MeshUpdateFlags AsItIs = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

            public string Name;
            public int[] Index;

            /// <summary>The mesh will show more or fewer of its triangles later.</summary>
            public bool Changes;

            protected abstract void Fill(Mesh m, MeshUpdateFlags flags);

            public Mesh Make()
            {
                Mesh m = new Mesh { name = Name };
                Fill(m, AsItIs);
                m.SetIndexBufferParams(Index.Length, IndexFormat.UInt32);
                m.SetIndexBufferData(Index, 0, 0, Index.Length, AsItIs);
                m.SetSubMesh(0, new SubMeshDescriptor(0, Index.Length), AsItIs);
                m.bounds = Stage;
                if (!Changes) m.UploadMeshData(true);
                return m;
            }
        }

        /// <summary>The same for vertices of one kind.</summary>
        internal sealed class Form<T> : Form where T : struct
        {
            public T[] At;
            public VertexAttributeDescriptor[] Parts;

            protected override void Fill(Mesh m, MeshUpdateFlags flags)
            {
                m.SetVertexBufferParams(At.Length, Parts);
                m.SetVertexBufferData(At, 0, 0, At.Length, 0, flags);
            }
        }

        /// <summary>A corner of a grain, packed: three numbers, four shares from 0 to 1, four small numbers.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct Grain
        {
            public Vector3 Who;
            public ushort A, B, C, D, E, F, G, H;

            public static readonly VertexAttributeDescriptor[] Parts =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4)
            };

            public Grain(Vector3 who, Vector4 shares, Vector4 small)
            {
                Who = who;
                A = Share(shares.x);
                B = Share(shares.y);
                C = Share(shares.z);
                D = Share(shares.w);
                E = Mathf.FloatToHalf(small.x);
                F = Mathf.FloatToHalf(small.y);
                G = Mathf.FloatToHalf(small.z);
                H = Mathf.FloatToHalf(small.w);
            }

            static ushort Share(float v) => (ushort)(Mathf.Clamp01(v) * 65535 + 0.5f);
        }

        /// <summary>A corner of a body or of the curtain: four numbers; the shaders place it by them.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct Corner
        {
            public Vector3 None;
            public Vector4 At;

            public static readonly VertexAttributeDescriptor[] Parts =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4)
            };

            public static Form Mesh(string name, List<Vector4> at, List<int> index, bool changes = false)
            {
                Corner[] all = new Corner[at.Count];
                for (int i = 0; i < all.Length; i++) all[i].At = at[i];
                return new Form<Corner> { Name = name, At = all, Parts = Parts, Index = index.ToArray(), Changes = changes };
            }
        }

        static uint seed;

        static float Chance()
        {
            seed = seed * 1664525u + 1013904223u;
            return (seed >> 8) * (1f / 16777216f);
        }

        static float Bell()
        {
            float r = Mathf.Sqrt(-2 * Mathf.Log(Mathf.Max(1e-6f, Chance())));
            return Mathf.Clamp(r * Mathf.Cos(6.2831853f * Chance()), -3.2f, 3.2f);
        }

        /// <summary>
        /// All grains of the river and the delta. Solid ones are the water: they run on the river's skin, and on through the arms
        /// as far as reality has run. Loose ones stand for what could happen: a quarter runs close to the middle, most of the others keep
        /// to one of fifteen possible ways, equally likely each, the rest fall anywhere the range allows. The last are large and faint,
        /// the same way apart along every arm and every layer, together a glow; and dust on the lane of every arm.
        /// </summary>
        internal static Form Grains(int solid, int loose)
        {
            const int ways = 15;
            seed = 29;
            float rate = FlowClock.SeamlessRate(1 / 64f), slow = FlowClock.SeamlessRate(1 / 27f);
            int glow = Most * (ArmGlow + LayerGlow), dust = Most * LaneDust, n = solid + loose + glow + dust;
            Grain[] all = new Grain[3 * n];
            int[] index = new int[3 * n];
            int next = 0;
            void Put(float number, float kind, Vector4 at, Vector4 its)
            {
                for (int k = 0; k < 3; k++, next++)
                {
                    index[next] = next;
                    all[next] = new Grain(new Vector3(number, k, kind), at, its);
                }
            }

            for (int i = 0; i < solid + loose; i++)
            {
                bool hard = i < solid;
                int number = hard ? i : i - solid;
                float z = Bell(), line = 0;
                float kind = Chance();
                if (!hard && kind < Spine) line = 51 + (int)(Chance() * 3);
                else if (!hard && kind < 0.85f)
                {
                    int j = (int)(Chance() * ways);
                    z = Quantile((j + 0.5f) / ways);
                    line = j + 1;
                }

                Put(number, hard ? 0 : 1, new Vector4(Chance(), hard ? rate : slow, Chance(), Chance()), new Vector4(z, line, Chance(), Bell()));
            }

            for (int i = 0; i < glow; i++)
            {
                int s = i / (ArmGlow + LayerGlow), k = i % (ArmGlow + LayerGlow);
                bool arm = k < ArmGlow;
                Put(s, arm ? 2 : 3, new Vector4(arm ? (k + 0.5f) / ArmGlow : (k - ArmGlow + 0.5f) / LayerGlow, arm ? slow : rate, Chance(), Chance()), Vector4.zero);
            }

            for (int i = 0; i < dust; i++) Put(i / LaneDust, 4, new Vector4((i % LaneDust + Chance()) / LaneDust, 0, Chance(), Chance()), new Vector4(Bell(), 0, Chance(), Bell()));

            return new Form<Grain> { Name = "Next grains", At = all, Parts = Grain.Parts, Index = index };
        }

        /// <summary>The share of an arm's loose grains that keep close to its middle (NxGrain.shader reckons with a quarter).</summary>
        const float Spine = 0.25f;

        /// <summary>How many spreads from the middle a share of all cases lies.</summary>
        static float Quantile(float p)
        {
            float lo = -4, hi = 4;
            for (int i = 0; i < 30; i++)
            {
                float mid = 0.5f * (lo + hi), k = 1 / (1 + 0.2316419f * Mathf.Abs(mid));
                float tail = 0.3989423f * Mathf.Exp(-0.5f * mid * mid) * k * (0.3193815f + k * (-0.3565638f + k * (1.781478f + k * (-1.821256f + k * 1.330274f))));
                if ((mid > 0 ? 1 - tail : tail) < p) lo = mid;
                else hi = mid;
            }

            return 0.5f * (lo + hi);
        }

        /// <summary>
        /// The dark bodies the grains run on, so that what lies behind is hidden: the river with the cut the curtain makes, and a
        /// round arm for every strand and every small stream. Vertex: strand (-1: the river, 100 on: a stream), place along, turns
        /// round, 0 the skin or how far in on the cut.
        /// </summary>
        internal static Form Bodies()
        {
            List<Vector4> at = new List<Vector4>();
            List<int> index = new List<int>();
            void Tube(int strand, int along, int round, bool cut)
            {
                int first = at.Count, rings = along + (cut ? 7 : 1);
                for (int i = 0; i < rings; i++)
                {
                    float u = Mathf.Min(1, i / (float)along);
                    // a small stream has a third of its rings in its head
                    if (strand >= 100) u = u < 0.67f ? u / 0.67f * 0.88f : 0.88f + 0.12f * Mathf.Sin(0.5f * Mathf.PI * (u - 0.67f) / 0.33f);
                    float into = i > along ? (i - along - 1) / 5f : 0;
                    for (int j = 0; j <= round; j++) at.Add(new Vector4(strand, u, j / (float)round, i > along ? 1 + into : 0));
                }

                for (int i = 0; i + 1 < rings; i++)
                {
                    for (int j = 0; j < round; j++)
                    {
                        int a = first + i * (round + 1) + j, b = a + round + 1;
                        index.Add(a);
                        index.Add(a + 1);
                        index.Add(b);
                        index.Add(b);
                        index.Add(a + 1);
                        index.Add(b + 1);
                    }
                }
            }

            Tube(-1, 150, 36, true);
            for (int s = 0; s < NextStreams.Most; s++) Tube(100 + s, 48, 20, true);
            arms = index.Count;
            // the arms last: a river that has fewer of them draws only so many
            for (int s = 0; s < Most; s++) Tube(s, ArmRings, ArmRound, false);
            return Corner.Mesh("Next bodies", at, index, true);
        }

        const int ArmRings = 76, ArmRound = 14;

        /// <summary>Where in the mesh the arms begin.</summary>
        static int arms;

        /// <summary>Bodies for as many arms as this river has.</summary>
        void Count(Mesh tubes, int strands)
        {
            tubes.SetSubMesh(0, new SubMeshDescriptor(0, arms + 6 * ArmRings * ArmRound * strands), MeshUpdateFlags.DontRecalculateBounds);
            tubes.bounds = Stage;
        }

        /// <summary>The curtain: a faint sheet, a ring round the cut, the beam, and dust that sinks along it.</summary>
        internal static Form Veil(int dust)
        {
            const int round = 72;
            seed = 71;
            List<Vector4> at = new List<Vector4>();
            List<int> index = new List<int>();
            void Quad(int a, int b, int c, int d) => index.AddRange(new[] { a, b, c, c, b, d });
            for (int piece = -1; piece >= -3; piece -= 2)
            {
                for (int k = 0; k < 4; k++) at.Add(new Vector4(k, piece, 0, 0));
                Quad(at.Count - 4, at.Count - 3, at.Count - 2, at.Count - 1);
            }

            for (int i = 0; i <= round; i++)
            {
                for (int k = -1; k <= 1; k += 2) at.Add(new Vector4(k, -2, 6.2831853f * i / round, 0));
                if (i > 0) Quad(at.Count - 4, at.Count - 3, at.Count - 2, at.Count - 1);
            }

            // where the light can stand, and the three strokes of the measure
            for (int i = 0; i < Stands + 3; i++)
            {
                for (int k = 0; k < 4; k++) at.Add(new Vector4(k, i < Stands ? -4 : -5, i < Stands ? i : i - Stands, 0));
                Quad(at.Count - 4, at.Count - 3, at.Count - 2, at.Count - 1);
            }

            for (int i = 0; i < dust; i++)
            {
                Vector4 d = new Vector4(0, Chance(), Chance(), Chance());
                for (int k = 0; k < 3; k++)
                {
                    d.x = k;
                    index.Add(at.Count);
                    at.Add(d);
                }
            }

            return Corner.Mesh("Next curtain", at, index);
        }
    }
}
