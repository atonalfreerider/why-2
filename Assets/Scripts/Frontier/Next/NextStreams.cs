using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The small streams (_NxWay, drawn by NxStream.shader and NxBody.shader): the causes of a forecast, those that lift it running
    /// into the middle of its cloud from above, those that hold it down leaving it as ash below, both as thick as their share.
    /// What came is not theirs: where it left the cloud a white spark marks the place. What somebody said is a loose white thread
    /// from the curtain to a star. A stop of the past is two rivers side by side, what was foretold and what happened, each thinner
    /// past the stop by what was lost, which falls away there. A dotted line keeps the height they had.
    /// </summary>
    public sealed class NextStreams
    {
        /// <summary>Streams at once.</summary>
        public const int Most = 12;

        /// <summary>Numbers that say how one runs.</summary>
        const int Wide = 7;

        /// <summary>Causes shown of one arm, and white stars of one example. The card has a row for every one of them, and on a phone it has fewer rows.</summary>
        public const int MostCauses = 4, MostSaid = 2;

        const int MostUpright = 2;

        /// <summary>The stars of what was said, their threads, and the spark where reality left its cloud.</summary>
        const int FirstSaid = MostCauses, FirstThread = FirstSaid + MostSaid, Spark = FirstThread + MostSaid;

        /// <summary>A cause with a smaller part than this stands only on the card.</summary>
        internal const float Least = 0.055f;

        /// <summary>Where what lifts an arm runs into it, a share of the way ahead.</summary>
        internal const float Joins = 0.24f;

        /// <summary>Soft lights along one, so many of its grains (NxStream.shader has the same).</summary>
        const int Glow = 24;

        /// <summary>Of each river of a stop: as it was known, as it went on, what falls, the height it had, more of what is loose.</summary>
        const int Parts = 5;

        /// <summary>Seconds a river of the past runs before it is cut, and until all that is lost has fallen.</summary>
        const float Before = 1.3f, Falls = 1.5f;

        static readonly int WayId = Shader.PropertyToID("_NxWay");

        readonly Texture2D way = new Texture2D(Wide, Most, TextureFormat.RGBAFloat, false, true) { name = "Next streams", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        readonly Vector4[] rows = new Vector4[Wide * Most];
        readonly float[] light = new float[Most], bright = new float[Most];

        /// <summary>A name that stands at a stream: its text, where, how far off on the screen, and whether it ends there (-1), has its middle there or begins there (1).</summary>
        public struct Tag
        {
            public string Text;
            public Vector3 At;
            public Vector2 Off;
            public int Side;
            public bool Bright;
        }

        public readonly List<Tag> Tags = new List<Tag>();

        /// <summary>Goes up when the names changed.</summary>
        public int Version { get; private set; }

        /// <summary>They have come far enough for their names: by then the words that stood in their place have gone.</summary>
        public bool Named { get; private set; }

        /// <summary>How much of the ring round the cut lies under streams that run in: it steps back, or bits of it would show between them.</summary>
        internal static float Over { get; private set; }

        /// <summary>Room for a name between the screen's edge and the beginning of its stream.</summary>
        const float NameRoom = 1.65f;

        /// <summary>How softly a stream ends that runs into its cloud.</summary>
        const float Closes = 0.12f;

        NextBook.Strand picked;
        NextBook.Stop stop;
        NextBook.Example example;
        int cast = -1, stage = -1, causes, marks;
        float covers;
        /// <summary>Years ahead at which reality left the cloud of what is asked about, 0 where it did not.</summary>
        float left;

        /// <summary>The numbers stand beside the two rivers of a stop; how far it had fallen when their names were last set.</summary>
        bool told;
        float fallen;

        /// <summary>One frame. The streams of what was asked last fade while the new ones come.</summary>
        public void Write(NextGpu gpu, float dt)
        {
            bool still = Mathf.Abs(NextState.Turned - NextState.From) < 0.02f || NextState.Cast == NextState.Group.Casts.Length - 1 && !NextState.Held;
            // what is asked about another river waits until that one has come
            still &= NextState.Come >= 1 && NextState.Chosen == NextState.Group && gpu.Settled;
            NextBook.Strand want = still ? NextState.Picked : null;
            NextBook.Example said = still ? NextState.Example : null;
            bool same = want == picked && NextState.Stop == stop && said == example && NextState.Cast == cast && NextStage.Version == stage;
            if (!same && Dark(dt))
            {
                picked = want;
                stop = NextState.Stop;
                example = said;
                cast = NextState.Cast;
                stage = NextStage.Version;
                Tags.Clear();
                causes = marks = 0;
                covers = left = 0;
                told = false;
                fallen = float.NaN;
                System.Array.Clear(rows, 0, rows.Length);
                System.Array.Clear(bright, 0, bright.Length);
                if (stop != null) Lay(stop);
                else
                {
                    if (picked != null) Causes(gpu, picked);
                    if (example != null) Said(gpu, example);
                    Leaves(gpu, picked ?? example?.Strands[0]);
                }

                Version++;
            }

            if (same)
            {
                for (int i = 0; i < Most; i++) light[i] = Mathf.MoveTowards(light[i], 1, dt * 1.6f);
            }

            if (stop != null) Fall(stop);
            else if (left > 0) bright[Spark] = NextState.Solid * Mathf.Clamp01(2 * (NextState.Ran * NextState.Reach - left)) * 1.5f;
            Over = covers * light[0];
            Named = stop != null || light[0] > 0.45f || !same;
            for (int i = 0; i < Most; i++) rows[i * Wide + 2].w = light[i] * bright[i] * NextStage.Shown;
            way.SetPixelData(rows, 0);
            way.Apply(false, false);
            Shader.SetGlobalTexture(WayId, way);
        }

        /// <summary>Something is there to draw.</summary>
        public bool Any => causes + marks > 0 || left > 0 || stop != null;

        bool Dark(float dt)
        {
            bool dark = true;
            for (int i = 0; i < Most; i++)
            {
                light[i] = Any ? Mathf.MoveTowards(light[i], 0, dt * 4) : 0;
                dark &= light[i] <= 0;
            }

            return dark;
        }

        /// <summary>How one runs: the four points it bends by, how thick it is at both ends, and what it is made of.</summary>
        void Run(int i, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float r0, float r1, bool loose, Vector4 works, float pace, float comes, float ends, float share, float shine, int colour = 0)
        {
            int k = i * Wide;
            rows[k] = new Vector4(a.x, a.y, a.z, r0);
            rows[k + 1] = new Vector4(b.x, b.y, b.z, r1);
            rows[k + 2] = new Vector4(c.x, c.y, c.z, 0);
            rows[k + 3] = new Vector4(d.x, d.y, d.z, loose ? 1 : 0);
            rows[k + 4] = NextGpu.Upto(works);
            rows[k + 4].w = FlowClock.SeamlessRate(pace);
            rows[k + 5] = new Vector4(comes, ends, Mathf.Clamp01(share), colour);
            rows[k + 6] = new Vector4(0, 1, 0, i);
            bright[i] = shine;
        }

        // ------------------------------------------------------------------ causes

        /// <summary>Pixels the name of a fall steps to the west where its arm opens so wide that the loose light would run through it.</summary>
        float Beside(NextGpu gpu, NextBook.Strand s, Vector3 foot, int letters)
        {
            NextBook.Cast c = s.At[cast];
            float dot = LabelSystem.UiScale * NextStage.Distance / NextStage.PixelsAtOne, half = 0.5f * 0.47f * NextLayer.NameSize * NextLayer.Zoom * letters * dot;
            for (int i = 0; i <= 8; i++)
            {
                float x = foot.x + i / 8f * half, h = Mathf.Clamp((x - gpu.Curtain) / gpu.PerYear, 0, c.Ahead);
                if (gpu.Low(s.Index, h).y > foot.y + 0.08f) continue;
                return Mathf.Clamp(foot.x + half - x, 0, Mathf.Max(0, foot.x - half - gpu.Curtain - 0.08f)) / dot;
            }

            return 0;
        }

        /// <summary>How many streams an arm has that lift it, and that drag it.</summary>
        internal static void Drawn(float?[] why, out int lifts, out int drags)
        {
            lifts = drags = 0;
            float all = 0;
            foreach (float? w in why) all += Mathf.Abs(w ?? 0);
            foreach (int i in NextWords.Order(why))
            {
                float w = why[i] ?? 0;
                if (lifts + drags >= (NextStage.Upright ? MostUpright : MostCauses) || w == 0 || Mathf.Abs(w) < Least * all) return;
                if (w > 0) lifts++;
                else drags++;
            }
        }

        void Causes(NextGpu gpu, NextBook.Strand s)
        {
            // what is too far to say has no causes to be told
            float?[] why = s.At[cast]?.why;
            if (why == null || s.At[cast].Untold(s.Group.Told)) return;
            float all = 0;
            foreach (float? w in why) all += Mathf.Abs(w ?? 0);
            if (all <= 0) return;
            bool upright = NextStage.Upright;
            float ahead = NextState.Told, x0 = gpu.Curtain, wide = upright ? 0.62f : 1, radius = gpu.River(s.Group, x0);
            Vector3 near = new Vector3(0, 0, -0.10f), root = gpu.Middle(s.Index, 0.07f * ahead) + near, into = gpu.Middle(s.Index, Joins * ahead) + near;
            // what has to cross the river runs over its face, never through it
            float front = into.y < NextStage.River + 0.6f * radius ? NextStage.Bed(x0).y - radius - 0.40f : 0;
            int up = 0, down = 0;
            Drawn(why, out int lifting, out _);
            if (front < 0) covers = Mathf.Clamp01((lifting - 1) / 3f);
            // the more of them run in the closer they stand: under the year over the curtain, clear of the words at the top left
            float apart = Mathf.Min(0.60f, 1.08f / Mathf.Max(1, lifting - 1)), beside = Mathf.Min(0.95f, 2.5f / Mathf.Max(1, lifting - 1));
            foreach (int i in NextWords.Order(why))
            {
                float w = why[i] ?? 0, part = Mathf.Abs(w) / all;
                if (part < Least || causes >= (upright ? MostUpright : MostCauses) || !(s.Group.CauseAt(i) is NextBook.Cause cause)) continue;
                bool lifts = w > 0;
                int k = lifts ? up++ : down++;
                float r = 0.21f * Mathf.Sqrt(part);
                string text = cause.Word(lifts, NextState.Group.Casts[cast]);
                if (lifts)
                {
                    // from the free sky over the river, each its own way, the strongest the lowest; it narrows as it joins the arm. On a
                    // phone there is no such sky: from the left, a little over where they join
                    Vector3 a = upright ? new Vector3(x0 - 1.45f + 0.24f * k, into.y + 0.34f + 0.86f * k, -1.4f - 0.15f * k) : new Vector3(x0 - 2.9f + beside * k, NextStage.River + 1.50f + apart * k, -1.4f - 0.15f * k);
                    a.x = Mathf.Max(a.x, NextStage.Edge(a.y, a.z) + (upright ? 0 : NameRoom));
                    Vector3 b = a + new Vector3(upright ? 0.75f : 1.5f, 0.05f, 0), c = upright ? into + new Vector3(-0.55f, 0.14f + 0.12f * k, -0.35f) : root + new Vector3(-0.15f, 0.30f + 0.12f * k, -0.35f);
                    c.z = Mathf.Min(c.z, front);
                    Run(causes, a, b, c, into, r, 0.7f * r, false, s.Works, 1 / 8f, 0.30f, Closes, 0.18f + 0.5f * part, 1);
                    rows[causes * Wide + 6] = new Vector4(0.45f, 0.5f, 0, causes);
                    // it runs out of its name; on a phone, where that would be off the screen, under it
                    Tags.Add(upright ? new Tag { Text = text, At = a + new Vector3(0, r, 0), Off = new Vector2(8, 14), Side = 1, Bright = true } : new Tag { Text = text, At = a, Off = new Vector2(-6, 0), Side = -1, Bright = true });
                }
                else
                {
                    // as thick as a lift of the same share, but ash: it leaves the middle of the cloud downward and goes out under it, one after
                    // the other, the strongest first
                    float h = (0.20f + (upright ? 0.18f : 0.15f) * k) * ahead;
                    Vector3 a = gpu.Middle(s.Index, h) + near;
                    float deep = Mathf.Clamp(a.y - gpu.Low(s.Index, h).y + 0.30f, 0.8f + 0.9f * Mathf.Sqrt(part), Mathf.Max(0.5f, a.y - 0.10f * NextStage.Height)), run = wide * Mathf.Clamp(0.55f * deep, 0.55f, 1.1f);
                    Vector3 foot = a + new Vector3(run, -deep, -0.45f);
                    Run(causes, a, a + new Vector3(0.62f * run, -0.03f, -0.15f), a + new Vector3(0.95f * run, -0.35f * deep, -0.38f), foot, 0.7f * r, r, false, s.Works, 1 / 8f, 0.14f, 0.42f, 0.18f + 0.5f * part, 1, 1);
                    Tags.Add(new Tag { Text = text, At = foot, Off = new Vector2(-Beside(gpu, s, foot, text.Length), -8), Bright = false });
                }

                causes++;
            }
        }

        /// <summary>A white spark where reality left its cloud: from there on nothing that was known led it.</summary>
        void Leaves(NextGpu gpu, NextBook.Strand s)
        {
            NextBook.Cast c = s?.At[cast];
            int h = NextState.Measured(s, c, NextState.After);
            if (h == 0 || !c.Missed(h)) return;
            // the very place where the two lines cross
            left = c.Left(h);
            for (float y = Mathf.Max(0, left - 1); y <= left; y += 0.05f)
            {
                float real = gpu.Real(s.Index, y).y;
                if (real <= gpu.High(s.Index, y).y && real >= gpu.Low(s.Index, y).y) continue;
                left = Mathf.Max(0.1f, y);
                break;
            }

            Vector3 at = gpu.Real(s.Index, left) + new Vector3(0, 0, -gpu.Thick(s.Index, left, true) - 0.03f);
            Run(Spark, at, at, at, at, 0.10f, 0.10f, true, Vector4.zero, 0, 0, 0, 0.05f, 0, 2);
        }

        // ------------------------------------------------------------------ what was said

        void Said(NextGpu gpu, NextBook.Example e)
        {
            foreach (NextBook.Saying s in e.Said)
            {
                if (marks >= MostSaid || s.Strand == null || s.Strand.Group != NextState.Group || !s.Beside(s.Strand.At[cast], out int h, out float off)) continue;
                int arm = s.Strand.Index;
                Vector3 at = gpu.Arm(arm, h, off), p0 = gpu.Arm(arm, 0, 0), p1 = gpu.Arm(arm, h / 3f, off / 3), p2 = gpu.Arm(arm, 2 * h / 3f, 2 * off / 3);
                Run(FirstSaid + marks, at, at, at, at, 0.13f, 0.13f, true, Vector4.zero, 0, 0, 0, 0.05f, 1.3f, 2);
                // on the way there it changes by the same part every year; the bend runs through the places at one and at two thirds of it
                Run(FirstThread + marks, p0, (-5 * p0 + 18 * p1 - 9 * p2 + 2 * at) / 6, (2 * p0 - 9 * p1 + 18 * p2 - 5 * at) / 6, at, 0.022f, 0.022f, true, Vector4.zero, 1 / 16f, 0.10f, 0, 0.45f, 1.1f, 3);
                // its words stand where they are clear of the forecast, of what came and of the curtain: over it or under it, on it or beside it
                bool upright = NextStage.Upright;
                string told = string.IsNullOrEmpty(s.told) ? NextWords.Number((float)s.number.Value, s.Strand) : s.told, who = NextWords.Family(s.who);
                Tag tag = new Tag { Text = who + ":" + (upright ? "\n" : " ") + told, At = at, Bright = true };
                float dot = LabelSystem.UiScale * NextStage.Distance / NextStage.PixelsAtOne, letters = upright ? Mathf.Max(10, told.Length) : tag.Text.Length;
                float wide = 0.47f * NextLayer.NameSize * NextLayer.Zoom * letters * dot, most = float.MinValue;
                // right of the year that is told the names of the arms stand
                for (int side = at.x + wide < NextStage.Gate ? 1 : at.x + 0.5f * wide < NextStage.Gate ? 0 : -1; side >= -1; side--)
                {
                    for (int over = 1; over >= -1; over -= 2)
                    {
                        Vector2 aside = new Vector2(side != 0 ? -10 * side : upright ? -44 : 0, (upright ? 36 : 24) * over);
                        Vector3 from = at + new Vector3((0.5f * side - 0.5f) * wide, 0, 0) + (Vector3)aside * dot;
                        if (upright) from.y -= 11 * over * dot;
                        float room = Room(gpu, from, wide) + (side == 0 ? 0.04f : 0) + 0.01f * over;
                        if (room <= most) continue;
                        most = room;
                        tag.Side = side;
                        tag.Off = aside;
                    }
                }

                Tags.Add(tag);
                marks++;
            }
        }

        /// <summary>How far words that begin there stay clear of what is asked about, as it was forecast and as it came; more than enough counts as enough.</summary>
        float Room(NextGpu gpu, Vector3 from, float wide)
        {
            float room = from.x < gpu.Curtain + 0.08f ? 0.02f : 0.25f;
            foreach (NextBook.Strand s in NextState.Group.Strands)
            {
                NextBook.Cast c = s.At[cast];
                if (c == null || !NextState.Asks(s)) continue;
                for (int i = 0; i <= 8; i++)
                {
                    float h = (from.x + i / 8f * wide - gpu.Curtain) / gpu.PerYear;
                    if (h < 0) continue;
                    h = Mathf.Min(h, c.Ahead);
                    room = Mathf.Min(room, Mathf.Abs(from.y - gpu.Middle(s.Index, h).y) - gpu.Thick(s.Index, h, false));
                    if (!float.IsNaN(c.Path[Mathf.RoundToInt(h)])) room = Mathf.Min(room, Mathf.Abs(from.y - gpu.Real(s.Index, h).y) - gpu.Thick(s.Index, h, true));
                }
            }

            return room;
        }

        // ------------------------------------------------------------------ a stop of the past

        static float Thick => NextStage.Upright ? 0.46f : 0.62f;

        /// <summary>Where the stop comes, and the height each of the two rivers runs at.</summary>
        internal static float Cut => -0.20f * NextStage.HalfWidth;

        static float Lane(int body) => (body == 0 ? 0.67f : 0.345f) * NextStage.Height;

        const float Z = -0.4f;

        static float East => (NextStage.Upright ? 0.30f : 0.62f) * NextStage.HalfWidth;

        void Lay(NextBook.Stop s)
        {
            float west = NextStage.Upright ? -10 : -14.5f, r = Thick;
            for (int body = 0; body < 2; body++)
            {
                float y = Lane(body), from = Mathf.Lerp(NextStage.River, y, body == 0 ? 0.25f : 0.6f);
                int i = Parts * body;
                bool loose = body == 0;
                Vector3 a = new Vector3(west, from, 1.8f), b = new Vector3(Cut, y, Z), c = new Vector3(East, y, Z - 0.3f), way = b - a;
                Run(i, a, new Vector3(west + 0.4f * way.x, Mathf.Lerp(from, y, 0.2f), 0.9f), new Vector3(Cut - 0.35f * way.x, y, Z), b, 0.8f * r, r, false, s.Works, 1 / 36f, 0.80f, 0, 1, 1);
                Run(i + 1, b, Vector3.Lerp(b, c, 0.33f), Vector3.Lerp(b, c, 0.67f), c, r, r, loose, s.Works, 1 / 17f, 0, loose ? 0.12f : 0.20f, 1, 1);
                // what is only predicted is loose light, twice as much of it as one stream has
                if (loose) Run(i + 4, b, Vector3.Lerp(b, c, 0.33f), Vector3.Lerp(b, c, 0.67f), c, r, r, true, s.Works, 1 / 21f, 0, 0.12f, 1, 1);
                Vector3 high = new Vector3(0, r + 0.02f, 0);
                if (Seen(Change(s, body)) < 0)
                    Run(i + 3, b + high, Vector3.Lerp(b, c, 0.33f) + high, Vector3.Lerp(b, c, 0.67f) + high, c + high, 0.006f, 0.006f, true, Vector4.zero, 1 / 21f, 0, 0.12f, 0.07f, 0, 1);
                Tags.Add(new Tag { Text = Name(body), At = c + new Vector3(0, -0.1f, 0), Off = new Vector2(18, 0), Side = 1, Bright = body == 1 });
            }
        }

        static string Name(int body) => body == 0 ? "Foretold" : "What happened";

        /// <summary>The change each river shows: what could be said without knowing the end, and what came.</summary>
        static float Change(NextBook.Stop s, int body) => body == 1 ? s.Happened : float.IsNaN(s.Bare) ? s.Said : s.Bare;

        /// <summary>The free place between the two rivers of a stop before it comes, a part of their way along.</summary>
        internal Vector3 Between(float t)
        {
            Vector3 Of(int body)
            {
                int k = Parts * body * Wide;
                float i = 1 - t;
                return i * i * i * rows[k] + 3 * i * i * t * rows[k + 1] + 3 * i * t * t * rows[k + 2] + t * t * t * rows[k + 3];
            }

            return 0.5f * (Of(0) + Of(1));
        }

        /// <summary>A change that is told as nothing is drawn as nothing.</summary>
        static float Seen(float change) => Mathf.Abs(change) < 0.005f ? 0 : change;

        /// <summary>What is lost falls away where the stop comes; what is gained pours in from above, right behind it.</summary>
        void Fall(NextBook.Stop s)
        {
            float t = Mathf.SmoothStep(0, 1, (NextState.StopTime - Before) / Falls);
            for (int body = 0; body < 2; body++)
            {
                float change = Seen(Change(s, body)), r = Thick, left = r * Mathf.Max(0, 1 + change * t);
                int i = Parts * body;
                for (int part = 1; part < Parts; part += 3)
                {
                    int k = (i + part) * Wide;
                    if (bright[i + part] <= 0) continue;
                    rows[k + 1].w = left;
                    // fewer grains in what is left, or it would burn like a wire
                    rows[k + 5].z = Mathf.Clamp(left / r, 0.22f, 1);
                    // thinner at once past the stop, on the same bed; the threads that are left run on
                    rows[k + 6] = new Vector4(0, 0.13f, 1, i);
                }

                bright[i + 3] = 0.9f * t;
                float lost = r * Mathf.Sqrt(Mathf.Abs(change)) * 0.62f * t, many = 0.35f + 0.65f * Mathf.Abs(change);
                Vector3 at = new Vector3(Cut + 0.04f, Lane(body) + r - 0.9f * lost, Z - 0.6f * r);
                if (change < 0)
                    Run(i + 2, at, at + new Vector3(0.50f, 0.12f, -0.50f), at + new Vector3(0.82f, -0.55f, -0.80f), at + new Vector3(0.95f, -2f * r - 0.70f, -0.85f), lost, lost * 1.6f, true, s.Works, 1 / 4.5f, 0, 0.55f, many, 2.1f * t);
                else if (change > 0)
                    Run(i + 2, at + new Vector3(0.42f, 1.10f, -0.30f), at + new Vector3(0.40f, 0.70f, -0.42f), at + new Vector3(0.42f, 0.25f, -0.36f), at + new Vector3(0.90f, -0.05f, -0.05f), lost * 1.2f, lost, true, s.Works, 1 / 4.5f, 0.45f, 0.02f, many, 2.1f * t);
            }

            bool now = NextState.StopTime > Before + 0.6f * Falls;
            if (now == told && t == fallen || Tags.Count < 2) return;
            for (int body = 0; body < 2; body++)
            {
                Tag tag = Tags[body];
                float change = Change(s, body);
                if (now != told)
                {
                    tag.Text = Name(body) + (now ? (body == 0 && Seen(change) != 0 ? "  \u2248 " : "  ") + (Seen(change) == 0 ? "no loss" : NextWords.Percent(change)) : "");
                    // what could only be reckoned once one knew the end is told apart, and never as foretold
                    if (now && body == 0 && s.Hindsight) tag.Text += "\n<size=78%>Knowing the end  \u2248 " + NextWords.Percent(s.Said) + "</size>";
                }

                // it stays beside what is left
                tag.At.y = Lane(body) - 0.1f + Thick * Mathf.Max(-1, change * t);
                Tags[body] = tag;
            }

            told = now;
            fallen = t;
            Version++;
        }

        // ------------------------------------------------------------------ the mesh

        internal static NextGpu.Form Grains(int each)
        {
            NextGpu.Grain[] all = new NextGpu.Grain[3 * each * Most];
            int[] index = new int[all.Length];
            int n = 0;
            uint seed = 97;
            float Next()
            {
                seed = seed * 1664525u + 1013904223u;
                return (seed >> 8) * (1f / 16777216f);
            }

            for (int s = 0; s < Most; s++)
            {
                for (int i = 0; i < each; i++)
                {
                    Vector4 c = new Vector4(Next(), Next(), Next(), Next());
                    for (int k = 0; k < 3; k++, n++)
                    {
                        index[n] = n;
                        all[n] = new NextGpu.Grain(new Vector3(s, k, i < Glow ? -(i + 0.5f) / Glow : (i + 0.5f) / each), c, Vector4.zero);
                    }
                }
            }

            return new NextGpu.Form<NextGpu.Grain> { Name = "Next streams", At = all, Parts = NextGpu.Grain.Parts, Index = index };
        }
    }
}
