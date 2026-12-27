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

        const int Most = NextBook.MostStrands, StrandRows = 4;

        /// <summary>Forecasts whose place is marked on the ground, at most (NxCurtain.shader has the same).</summary>
        const int Stands = 32;

        static readonly int PastId = Shader.PropertyToID("_NxPast"), ArmId = Shader.PropertyToID("_NxArm"), StrandId = Shader.PropertyToID("_NxStrand"),
            TimeId = Shader.PropertyToID("_NxTime"), KnownId = Shader.PropertyToID("_NxKnown"), ShowId = Shader.PropertyToID("_NxShow"),
            RunId = Shader.PropertyToID("_NxRun"), EndsId = Shader.PropertyToID("_NxEnds"), VeilId = Shader.PropertyToID("_NxVeil"),
            BackId = Shader.PropertyToID("_NxBack"), TryingId = Shader.PropertyToID("_NxTrying"), StandId = Shader.PropertyToID("_NxStand"), MarkId = Shader.PropertyToID("_NxMark");

        readonly Texture2D past = Make("Next past", NextBook.MostYears, Most + 1), arm = Make("Next arms", Steps, 2 * Most), strand = Make("Next strands", Most, StrandRows);

        readonly Vector4[] pastRow = new Vector4[NextBook.MostYears * (Most + 1)], armRow = new Vector4[Steps * 2 * Most], strandRow = new Vector4[Most * StrandRows];

        /// <summary>How the arms of one forecast lie side by side, made when the curtain first comes near it.</summary>
        sealed class Fan
        {
            /// <summary>The height an arm keeps to if nothing changes, how far back it runs, the room over and under it.</summary>
            public readonly float[] Lane = new float[Most], Back = new float[Most], Over = new float[Most], Under = new float[Most];

            /// <summary>The arms of this forecast, the one that ends lowest first.</summary>
            public int[] Order;

            /// <summary>The arms as they are drawn, two rows each, for so many years told.</summary>
            public Vector4[] Rows;

            public float Span = -1;
        }

        Fan[] fans = Array.Empty<Fan>();

        /// <summary>The same where the curtain stands now, between two forecasts.</summary>
        readonly float[] lane = new float[Most], back = new float[Most], over = new float[Most], under = new float[Most], step = new float[Most];

        /// <summary>Stage units a doubling lifts an arm, and the thickness of an arm against that of the river, for the same amount: one of each for a river.</summary>
        float rise = 1, slim = 0.4f;

        /// <summary>What one asks about alone has the stage for itself: its lane, its step and its room there, and how far it has come to them.</summary>
        readonly float[] askLane = new float[Most], askStep = new float[Most], askOver = new float[Most], askUnder = new float[Most], asked = new float[Most];

        readonly List<NextBook.Strand> asks = new List<NextBook.Strand>();
        int askedFor = -1;
        bool easing;

        /// <summary>What is asked about has its place on the stage, and the years told are the ones asked for.</summary>
        public bool Settled => !easing && ahead == NextState.Told && askedFor == NextState.Version;

        /// <summary>The thickness every arm would have by its own amount in its newest forecast.</summary>
        readonly float[] wide = new float[Most];

        /// <summary>Where each strand lies in the river at the curtain (from the river's middle), half its height there, and where its road leaves.</summary>
        readonly Vector3[] root = new Vector3[Most];

        /// <summary>
        /// Lands are too many to give each a road: at rest only those with a name on the picture have one, and the others run on as
        /// one quiet dark bed. How far each has its road, eased; which are named, and for which river that was said.
        /// </summary>
        readonly float[] ways = new float[Most];

        readonly bool[] named = new bool[Most];
        NextBook.Group namedFor;

        /// <summary>The names that stand on the picture (NextLayer).</summary>
        public void Roads(List<(int strand, float weight)> names)
        {
            Array.Clear(named, 0, Most);
            foreach ((int strand, float _) in names) named[strand] = true;
            namedFor = laid;
        }

        static bool Lands(NextBook.Group g) => g.id == "total" || g.id == "state" || g.id.StartsWith("land", StringComparison.Ordinal);

        /// <summary>How bright each strand is, eased; 1 as it is, less while another is asked about.</summary>
        public readonly float[] Glow = new float[Most];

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

        readonly Mesh plates;
        NextBook.Group laid;
        int shape = -1;
        float turned = float.NaN, filled;
        readonly float[] weights = new float[Steps * 4];
        readonly int[] places = new int[Steps];
        float ahead = -1;

        public NextGpu(Mesh plates) => this.plates = plates;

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
                strandRow[3 * Most + s] = Vector4.zero;
            }

            // one step for a doubling and one thickness for an amount, the same in every year of this river: three of four forecasts stay on
            // the stage with their whole range, the few that would leave it are drawn in softly
            rise = Mathf.Min(MostRise, (NextStage.Upright ? 1.50f : 1.62f) / g.Reach);
            int most = 0;
            for (int c = 0; c < g.Casts.Length; c++) most = Mathf.Max(most, g.Strands.FindAll(k => k.At[c] != null).Count);
            // broad enough for three bands to be read in a strand of middle size
            slim = Mathf.Lerp(0.66f, 0.44f, (most - 4) / 20f);
            behind = NextStage.Behind(g);
            for (int i = 0; i < Stands; i++) stand[i] = i < g.Casts.Length ? new Vector4(NextStage.Curtain(g, g.Casts[i]), 0, 0, 0) : new Vector4(-1000, 0, 0, 0);
            fans = new Fan[g.Casts.Length];
            Array.Clear(asked, 0, Most);
            Array.Clear(ways, 0, Most);
            namedFor = null;
            askedFor = -1;
            laid = g;
            shape = NextStage.Version;
            turned = float.NaN;
        }

        /// <summary>A doubling never lifts an arm by more than this.</summary>
        const float MostRise = 4.2f;

        /// <summary>
        /// The lanes of one forecast lie close together, ordered by what was foretold and by nothing else, so that a road that ends higher
        /// grows faster than one that ends lower (the line at the foot says so). Ordered by tier first, as the layers of the river are, a
        /// thing of the lowest tier that grows ran downward. How wide the delta gets is up to the forecasts.
        /// </summary>
        Fan Lanes(NextBook.Group g, int cast)
        {
            Fan f = new Fan();
            List<NextBook.Strand> there = g.Strands.FindAll(s => s.At[cast] != null);
            float Grows(NextBook.Strand s) => s.At[cast].Mid[Mathf.Min(g.Told, Mathf.Min(s.At[cast].Sure, s.At[cast].Ahead))];
            there.Sort((a, b) => Grows(a) != Grows(b) ? Grows(a).CompareTo(Grows(b)) : a.Index.CompareTo(b.Index));
            int n = there.Count;
            f.Order = new int[n];
            for (int i = 0; i < n; i++) f.Order[i] = there[i].Index;
            float wide01 = n > 1 ? 1.2f * Mathf.Pow(n - 1, 0.25f) * (NextStage.Upright ? 1.05f : 1) : 0, gap = n > 1 ? wide01 / (n - 1) : 0, y = NextStage.River - 0.5f * wide01;
            for (int i = 0; i < n; i++)
            {
                int s = there[i].Index;
                if (i > 0) y += gap;
                f.Lane[s] = y;
                // the arms open like the bell of a horn: the middle ones come toward the viewer; neighbours run one behind the other
                float v = n > 1 ? (y - NextStage.River) / (0.5f * wide01) : 0, weave = (i * 2 % 5 - 2) * 0.5f;
                f.Back[s] = (NextStage.Upright ? 0.75f : 1f) * (0.25f - 1.35f * (1 - v * v) + 0.42f * weave);
                Room(y, f.Back[s], out f.Over[s], out f.Under[s]);
            }

            return f;
        }

        /// <summary>The room over and under a lane, up to where the words begin.</summary>
        static void Room(float y, float z, out float above, out float below)
        {
            above = Mathf.Clamp(NextStage.Ceiling(NextStage.Gate, z) - 0.10f - y, 0.3f, 5f);
            below = Mathf.Clamp(y - 0.085f * NextStage.Height, 0.3f, 5f);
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

        float Radius(float amount) => Mathf.Max(Thinnest, slim * NextStage.Radius * Mathf.Sqrt(Mathf.Max(0, amount) / laid.Most));

        /// <summary>Half the breadth of the thinnest arm: below it its bands could not be told apart.</summary>
        const float Thinnest = 0.032f;

        readonly float[] leave = new float[Most], leaveNext = new float[Most];

        /// <summary>
        /// Where the roads of one forecast leave the river: stacked as the layers are, but in the order in which they end, so that they
        /// part without crossing one another just past the curtain. An arm that has no road keeps the height of its layer.
        /// </summary>
        void Leave(Fan f, float[] into)
        {
            float y = float.MaxValue;
            for (int s = 0; s < Most; s++) into[s] = root[s].x;
            foreach (int s in f.Order) y = Mathf.Min(y, root[s].x - root[s].y);
            foreach (int s in f.Order)
            {
                into[s] = y + root[s].y;
                y += 2 * root[s].y;
            }
        }

        void Arms(NextBook.Group g)
        {
            float year = NextState.Turned;
            int a = g.CastAt(year), b = Mathf.Min(a + 1, g.Casts.Length - 1);
            float t = b > a ? Mathf.Clamp01((year - g.Casts[a]) / (g.Casts[b] - g.Casts[a])) : 0;
            Weigh(NextState.Span);
            float past = Mathf.Clamp(year - g.First, 0, g.Last - g.First);
            int i0 = (int)past, i1 = Mathf.Min(i0 + 1, g.Last - g.First);
            float f = past - i0, radius = Mathf.Max(0.10f, NextStage.Radius * Mathf.Lerp(g.Thick[i0], g.Thick[i1], f));
            Fan first = Of(g, a), second = t > 0 ? Of(g, b) : first;
            // the layers first: where each lies in the river in this year
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                float lo = Mathf.Lerp(k.From[i0], k.From[i1], f), hi = Mathf.Lerp(k.To[i0], k.To[i1], f);
                float y = 0.5f * radius * (Mathf.Sin(lo) + Mathf.Sin(hi)), hy = Mathf.Max(0.012f, 0.5f * radius * (Mathf.Sin(hi) - Mathf.Sin(lo)));
                root[s] = new Vector3(y, hy, y);
            }

            Leave(first, leave);
            Leave(second, leaveNext);
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                bool ina = k.At[a] != null, inb = t > 0 ? k.At[b] != null : ina;
                float there = ina && inb ? 1 : ina ? 1 - t : inb ? t : 0, u = !ina ? 1 : !inb ? 0 : t;
                // where its road leaves the river; one that is asked about alone runs straight on from its layer
                root[s].z = Mathf.Lerp(Mathf.Lerp(leave[s], leaveNext[s], u), root[s].x, Mathf.SmoothStep(0, 1, asked[s]));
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
                strandRow[2 * Most + s] = Upto(k.Works);
            }

            for (int s = g.Strands.Count; s < Most; s++) strandRow[s] = Vector4.zero;
            arm.SetPixelData(armRow, 0);
            arm.Apply(false, false);
            turned = year;
        }

        /// <summary>At most so many arms keep their full light once one knows what came: the largest misses. A phone shows no more than so many
        /// arms at all: those, and then the largest.</summary>
        const int Surprises = 8, OnAPhone = 8;

        /// <summary>Of each arm, once one knows what came: 1 it left its cloud and is told in full, -1 it steps back, -2 a phone leaves it out; 0 where neither is said.</summary>
        readonly float[] fate = new float[Most];

        readonly List<(int strand, float by)> order = new List<(int, float)>();

        /// <summary>An arm that left its cloud and is one of those that are told in full.</summary>
        public bool Surprised(int s) => fate[s] > 0;

        /// <summary>A phone leaves this arm out once reality has run.</summary>
        public bool LeftOut(int s) => fate[s] < -1.5f;

        /// <summary>How each arm ends: what left its cloud, and when; what held; how far its middle can be told.</summary>
        void Fates(NextBook.Group g)
        {
            int after = NextState.After;
            bool alone = NextState.Picked != null || NextState.Example != null;
            Array.Clear(fate, 0, Most);
            order.Clear();
            foreach (NextBook.Strand k in g.Strands)
            {
                NextBook.Cast c = k.At[NextState.Cast];
                int h = NextState.Measured(k, c, after);
                bool missed = h > 0 && c.Missed(h);
                if (alone) fate[k.Index] = NextState.Asks(k) && missed ? 1 : 0;
                else fate[k.Index] = -1;
                // how far outside its cloud it ended, in doublings: that is the miss
                if (!alone && missed) order.Add((k.Index, Mathf.Max(c.Real[h] - c.High80[h], c.Low80[h] - c.Real[h])));
            }

            order.Sort((a, b) => a.by != b.by ? b.by.CompareTo(a.by) : a.strand.CompareTo(b.strand));
            for (int i = 0; i < order.Count && i < Surprises; i++) fate[order[i].strand] = 1;
            if (!alone && NextStage.Upright)
            {
                order.Clear();
                foreach (NextBook.Strand k in g.Strands)
                {
                    if (!(k.At[NextState.Cast] is NextBook.Cast c)) continue;
                    // where things do not add up all are as broad: of one unit the largest numbers are the largest, else the order of the file decides
                    float now = g.Alike ? k.Now(c) : float.NaN;
                    order.Add((k.Index, g.Adds ? c.Amount[Mathf.Min(NextState.Told, c.Ahead)] : float.IsNaN(now) ? -k.Rank : now));
                }

                order.Sort((a, b) => fate[a.strand] != fate[b.strand] ? fate[b.strand].CompareTo(fate[a.strand]) : a.by != b.by ? b.by.CompareTo(a.by) : a.strand.CompareTo(b.strand));
                for (int i = OnAPhone; i < order.Count; i++) fate[order[i].strand] = -2;
            }

            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                NextBook.Cast c = k.At[NextState.Cast];
                int h = NextState.Measured(k, c, after);
                strandRow[3 * Most + s].y = fate[s];
                strandRow[3 * Most + s].z = h > 0 && c.Missed(h) ? c.Left(h) : 0;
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

        /// <summary>A share smaller than this has no band of its own.</summary>
        const float LeastBand = 0.04f;

        /// <summary>
        /// Shares as the shaders read them: how high up a strand the bands of matter, life and mind reach (0 its foot, 1 its top);
        /// what is above them is wealth. A boundary that has nothing under it lies off the strand. No shares at all: all below zero.
        /// </summary>
        internal static Vector4 Upto(Vector4 works)
        {
            float sum = 0;
            for (int i = 0; i < 4; i++) sum += works[i] = works[i] < LeastBand ? 0 : works[i];
            if (sum <= 0) return new Vector4(-9, -9, -9, 0);
            works /= sum;
            float matter = works.x, life = matter + works.y, mind = life + works.z;
            return new Vector4(matter > 0 ? matter : -1, life > 0 ? life : -1, works.w > 0 ? mind > 0 ? mind : -1 : 2, 0);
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

        // ------------------------------------------------------------------ a frame

        /// <summary>What a height means: "twice as much" where that is neither too small nor too large to be seen, else the nearest step one can say.</summary>
        static readonly (float times, string word)[] Words =
            { (2, "twice as much"), (1.5f, "+50%"), (1.25f, "+25%"), (1.1f, "+10%"), (10, "10 times as much"), (100, "100 times as much"), (1000, "1,000 times as much") };

        /// <summary>One frame: what has changed is written, the rest stays.</summary>
        public void Write(float dt, NextBook.Strand hovered)
        {
            NextBook.Group g = NextState.Group;
            if (g != laid && plates != null) Count(plates, g.Strands.Count);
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

            Try(dt, g);
            bool lands = Lands(g);
            for (int s = 0; s < g.Strands.Count; s++)
            {
                NextBook.Strand k = g.Strands[s];
                // one that is chosen, found or pointed at has its road too
                bool own = !lands || namedFor == g && named[s] || k == hovered || NextState.Asks(k);
                ways[s] = lands ? Mathf.MoveTowards(ways[s], own ? 1 : 0, dt * 1.8f) : 1;
                // 2: not one of the lands, its river has no bed (NxPlate.shader)
                strandRow[2 * Most + s].w = lands ? Mathf.SmoothStep(0, 1, ways[s]) : 2;
            }

            strand.SetPixelData(strandRow, 0);
            strand.Apply(false, false);
            Shader.SetGlobalTexture(PastId, past);
            Shader.SetGlobalTexture(ArmId, arm);
            Shader.SetGlobalTexture(StrandId, strand);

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

        /// <summary>Seconds the roads of one strand stay open while nothing is asked.</summary>
        const float Trying = 4.5f;

        float tried;
        int trying;

        /// <summary>
        /// The mind tries the roads: while nothing is asked, the ways of one strand after the other open into their roads, the
        /// widest first and then as they lie. Once reality runs, or something is asked about, they rest.
        /// </summary>
        void Try(float dt, NextBook.Group g)
        {
            bool still = NextState.Picked == null && NextState.Example == null && NextState.Stop == null && !NextState.Held && NextState.Solid <= 0 && NextState.Come >= 1;
            if (still) tried += dt;
            else tried = 0;
            int cast = NextState.Cast, n = g.Strands.Count, turn = (int)(tried / Trying);
            if (!still || turn != trying || Open == null || Open.Group != g)
            {
                trying = turn;
                Open = still ? Widest(g, cast, turn) : null;
            }

            int open = Open != null ? Open.Index : -1;
            float part = tried / Trying - turn, want01 = still ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(5 * part)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(5 * (1 - part))) : 0;
            float most = 0;
            for (int s = 0; s < n; s++)
            {
                int i = 3 * Most + s;
                strandRow[i].x = Mathf.MoveTowards(strandRow[i].x, s == open ? want01 : 0, dt * 2);
                most = Mathf.Max(most, strandRow[i].x);
            }

            Shader.SetGlobalFloat(TryingId, most);
        }

        /// <summary>The strand whose roads are open while nothing is asked, or null: its name lights with them.</summary>
        public NextBook.Strand Open { get; private set; }

        /// <summary>So many of the widest come round: broad enough to be read, and each with its name.</summary>
        const int Round = 8;

        readonly List<NextBook.Strand> widest = new List<NextBook.Strand>();
        System.Comparison<NextBook.Strand> byWidth;

        NextBook.Strand Widest(NextBook.Group g, int cast, int turn)
        {
            widest.Clear();
            foreach (NextBook.Strand s in g.Strands)
            {
                if (s.At[cast] != null) widest.Add(s);
            }

            widest.Sort(byWidth ??= (a, b) => wide[b.Index] != wide[a.Index] ? wide[b.Index].CompareTo(wide[a.Index]) : a.Index.CompareTo(b.Index));
            int n = Mathf.Min(Round, widest.Count);
            // neighbours in size do not follow each other
            return n > 0 ? widest[turn * (n > 3 && n % 3 != 0 ? 3 : 1) % n] : null;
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
            // on an upright screen the row of words under "What next" stands on two lines: the measure ends over them
            Measure = new Vector3(Curtain + 0.24f, (ScreenLayout.IsPortrait ? 0.115f : 0.085f) * NextStage.Height, NextStage.Bed(Curtain).y);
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
            return new Vector3(Curtain + h * PerYear, Mathf.Lerp(NextStage.River + bed.x + root[s].z, lane[s], part) + above, Mathf.Lerp(bed.y, back[s], part));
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

        /// <summary>A corner of the curtain: four numbers; the shader places it by them.</summary>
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

        /// <summary>A corner of a plate (NxPlate.shader): its place in the plate, what it belongs to, its place in its facet, which sides are lit.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct Facet
        {
            public Vector3 At;
            public Vector4 What;
            public Vector3 Corner, Turns;

            public static readonly VertexAttributeDescriptor[] Parts =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 3)
            };
        }

        /// <summary>What a plate belongs to.</summary>
        internal const int OfRiver = 0, OfCut = 1, OfRoad = 2, OfCame = 3, OfLevel = 4, OfStream = 5, OfStone = 6;

        /// <summary>Plates are cut into facets here, each with corners of its own, so that each has one tone.</summary>
        internal sealed class Cutter
        {
            readonly List<Facet> all = new List<Facet>();

            public int Count => all.Count;

            void Tri(Vector4 what, Vector3 a, Vector3 b, Vector3 c, float ta, float tb, float tc)
            {
                Vector3 turns = new Vector3(ta, tb, tc);
                all.Add(new Facet { At = a, What = what, Corner = new Vector3(1, 0, 0), Turns = turns });
                all.Add(new Facet { At = b, What = what, Corner = new Vector3(0, 1, 0), Turns = turns });
                all.Add(new Facet { At = c, What = what, Corner = new Vector3(0, 0, 1), Turns = turns });
            }

            /// <summary>Four corners in a row, two facets; how strongly the sides ab, bc, cd and da are lit.</summary>
            public void Quad(Vector4 what, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ab, float bc, float cd, float da)
            {
                Tri(what, a, b, c, bc, 0, ab);
                Tri(what, a, c, d, cd, da, 0);
            }

            /// <summary>A plate with a ridge along its middle; its long sides are lit, its ends half, and it may have a rim.</summary>
            public void Plate(Vector4 what, bool rim)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Quad(what, new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, side, 0), new Vector3(0, side, 0), 0, 0.5f, 1, 0.5f);
                    if (rim) Quad(what, new Vector3(0, side, 0), new Vector3(1, side, 0), new Vector3(1, side, 1), new Vector3(0, side, 1), 0.7f, 0, 0, 0);
                }
            }

            /// <summary>Eight faces round a middle.</summary>
            public void Stone(Vector4 what)
            {
                Vector3[] round = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
                for (int i = 0; i < 8; i++)
                {
                    Vector4 w = what;
                    w.y = i;
                    Tri(w, i < 4 ? Vector3.up : Vector3.down, round[i % 4], round[(i + 1) % 4], 0.7f, 1, 1);
                }
            }

            public Form Mesh(string name)
            {
                int[] index = new int[all.Count];
                for (int i = 0; i < index.Length; i++) index[i] = i;
                return new Form<Facet> { Name = name, At = all.ToArray(), Parts = Facet.Parts, Index = index, Changes = true };
            }
        }

        /// <summary>
        /// How finely it is cut, a phone more coarsely: plates of a road and pieces of what came in every strand, the length of a
        /// plate of the river, pieces of a small stream (NxPlate.shader reads the same).
        /// </summary>
        internal static Vector4 Counts(bool phone) => phone ? new Vector4(15, 28, 0.38f, 54) : new Vector4(22, 40, 0.26f, 72);

        /// <summary>Plates of the river in every strand: loose ones west of the first measured year (NX_WEST in WhyNext.hlsl), then one for
        /// every ten years far back and one for every year since; those past the curtain are not drawn.</summary>
        const int RiverPlates = 30 + 84;

        /// <summary>Strokes where an arm would run if nothing changed (NxPlate.shader has the same), and plates past the year that is told.</summary>
        const int Strokes = 28, Past = 3;

        /// <summary>
        /// The river, the roads, what came and the strokes of every strand, one strand after the other: a river that has fewer of them
        /// draws only so many.
        /// </summary>
        internal static Form Plates(bool phone)
        {
            Vector4 counts = Counts(phone);
            int road = (int)counts.x, came = (int)counts.y;
            Cutter cut = new Cutter();
            for (int s = 0; s < Most; s++)
            {
                for (int i = 0; i < RiverPlates; i++) cut.Plate(new Vector4(s, 0, i, OfRiver), false);
                cut.Quad(new Vector4(s, 0, 0, OfCut), new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0), 1, 0.3f, 0, 0.3f);
                for (int lane = 0; lane < 5; lane++)
                {
                    for (int i = 0; i < road + (lane == 2 ? Past : 0); i++) cut.Plate(new Vector4(s, lane, i, OfRoad), !phone);
                }

                for (int i = 0; i < came; i++) cut.Plate(new Vector4(s, 0, i, OfCame), !phone);
                for (int i = 0; i < Strokes; i++) cut.Plate(new Vector4(s, 0, i, OfLevel), false);
                if (s == 0) eachStrand = cut.Count;
            }

            return cut.Mesh("Next plates");
        }

        /// <summary>Corners of one strand in the mesh.</summary>
        static int eachStrand;

        /// <summary>Plates for as many strands as this river has.</summary>
        void Count(Mesh mesh, int strands)
        {
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, eachStrand * strands), MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = Stage;
        }

        /// <summary>The curtain: the edge where knowing ends, a tall cut blade, faint; a ring where the river breaks on it, and dust that sinks along it.</summary>
        internal static Form Veil(int dust)
        {
            const int round = 72;
            seed = 71;
            List<Vector4> at = new List<Vector4>();
            List<int> index = new List<int>();
            void Quad(int a, int b, int c, int d) => index.AddRange(new[] { a, b, c, c, b, d });
            // the blade: eight facets, each with corners of its own
            for (int facet = 0; facet < 8; facet++)
            {
                for (int k = 0; k < 3; k++)
                {
                    index.Add(at.Count);
                    at.Add(new Vector4(k, -1, facet, 0));
                }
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
