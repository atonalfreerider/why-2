using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What becomes of the leaves: how many each thing has in the year shown, which of them fall with a year that is gone, and, when
    /// something stops, in which month each of them comes loose, where it comes to lie, and in which one grows there again. All of it
    /// stands in two small tables that the shaders read (WhyLeaf.hlsl), so a month that is dragged back and forth costs nothing.
    /// Every thing goes on from where it is: a year pressed while the last one still falls takes nothing back. Main thread.
    /// </summary>
    internal sealed class ChainLeafFate
    {
        /// <summary>The rows of _ChCount, as in WhyLeaf.hlsl.</summary>
        const int Gone = 0, Falls = 2, Hang = 4, Heap = 5, Stopped = 6, Fill = 7, Fly = 8, Back = 9, Rows = 11;

        /// <summary>The leaves of a thing come loose in so many steps, each when it is its turn (ChTurn); between two of them the shader works it out.</summary>
        const int Steps = 32;

        /// <summary>
        /// What part of the leaves still hangs at a step (CH_STEPS): close together where little is lost, for most things lose a few in a
        /// hundred, further apart where nearly all is.
        /// </summary>
        static float Level(int step)
        {
            float far = (Steps - step - 0.5f) / Steps;
            return 1 - far * far;
        }

        /// <summary>Months a leaf needs at most until it lies on the ground (CH_LANDS), and the seconds in which that comes down which is lost the moment something stops.</summary>
        const float Lands = 4.8f, Drops = 2.4f;

        /// <summary>
        /// Seconds after a year has turned in which the leaves of the one before may still be on their way; those in which new ones open
        /// once their crown has come; and in which some draw in that have no time to fall.
        /// </summary>
        const float Passes = 2.4f, Opens = 0.45f, Draws = 0.3f;

        /// <summary>Seconds until the leaves that fall with a year have lain on the ground and are no more (ChLeaves in WhyLeaf.hlsl).</summary>
        const float Ends = 2.1f;

        /// <summary>How far a crown that lives on has to be on its way before the new leaves of it open.</summary>
        const float Arrives = 0.6f;

        /// <summary>Seconds in which all is as before when a stop ends, and when another begins; in which the quiet field comes, and goes.</summary>
        const float Returns = 1.4f, Clears = 0.35f, Calms = 1.5f, Hurries = 0.3f;

        /// <summary>How broad a heap is, in leaves, for the root of their number, and how deep for its breadth: as in ChStop.</summary>
        const float Spread = 1.3f, Deep = 0.62f;

        static readonly int CountId = Shader.PropertyToID("_ChCount"), FallId = Shader.PropertyToID("_ChFall"), FallenId = Shader.PropertyToID("_ChFallen"), FieldId = Shader.PropertyToID("_ChField");

        readonly ChainNet net;
        readonly int few, n;
        readonly Texture2D count, fall;
        readonly Vector4[] rows, months;
        readonly float[] loose = new float[Steps], last = new float[Steps];

        // of each thing: the leaves on its twigs now, when the year turned, and in the end; seconds since then
        readonly float[] front, from, goal, since;

        // of each thing: how far the stop holds it, the most it ever did, and what part of its leaves is down in the month shown
        readonly float[] held, peak, lost;

        // where each thing goes, how far its light may go there, and the things in the order in which their heaps look for a place
        readonly ChainForm.Body[] body;
        readonly float[] gap, broad;
        readonly int[] order;
        float fell, most, quiet, month, turned = Passes;
        int laid = -1;
        bool due, on, dirty = true;

        public ChainLeafFate(ChainNet net, int few)
        {
            this.net = net;
            this.few = few;
            n = net.Nodes.Count;
            count = Make("ChainLeafCount", n, Rows);
            fall = Make("ChainLeafFall", n, Steps);
            rows = new Vector4[Rows * n];
            months = new Vector4[Steps * n];
            front = new float[n];
            from = new float[n];
            goal = new float[n];
            since = new float[n];
            held = new float[n];
            peak = new float[n];
            lost = new float[n];
            body = new ChainForm.Body[n];
            gap = new float[n];
            broad = new float[n];
            order = new int[n];
            for (int i = 0; i < n; i++)
            {
                rows[Stopped * n + i].w = ChainLeavesLayer.PadOf(net, i)?.Rim ?? 0;
                rows[Hang * n + i].w = 1;
                goal[i] = Wants(i);
            }

            Grow();
            Rest();
            Upload(fall, months);
            ChainState.Turned += Turn;
            ChainState.ShockChanged += Stop;
        }

        /// <summary>Leaves are still on their way to the year shown.</summary>
        public bool Turning { get; private set; }

        static Texture2D Make(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        static void Upload(Texture2D to, Vector4[] rows)
        {
            to.SetPixelData(rows, 0);
            to.Apply(false, false);
        }

        /// <summary>The leaves a thing has in the year shown, as many as are drawn for them.</summary>
        float Wants(int i) => net.Nodes[i].Here ? ChainForm.Now.Leaves(net.Nodes[i]).x / few : 0;

        /// <summary>
        /// The leaves that hang on the tree now, and those the numbers of the year ask for, billions of dollars: they are the same, or a
        /// mesh is too small. For whoever tests it.
        /// </summary>
        public (double hang, double asked) Sum(int[] room)
        {
            (double hang, double asked) = (0, 0);
            for (int i = 0; i < n; i++)
            {
                hang += few * (double)Mathf.Min(front[i], room[i]);
                if (net.Nodes[i].Here) asked += ChainTreeLaw.Leaves(net.Nodes[i]);
            }

            return (hang, asked);
        }

        // ---- the last year, a day a second

        /// <summary>
        /// What part of its leaves each thing has won since a year ago, if all of them together had grown as fast as the whole: so as many
        /// are won as are lost. Known for today only.
        /// </summary>
        void Grow()
        {
            ChainField field = ChainField.Now;
            ChainGpu gpu = ChainGpu.Now;
            (double now, double before) = (0, 0);
            bool known = field != null && net.Today;
            for (int i = 0; known && i < n; i++)
            {
                (float pace, _, string basis) = field.Growth(net.Nodes[i]);
                if (basis == null || !net.Nodes[i].Here) continue;
                float own = few * goal[i];
                now += own;
                before += own / (1 + pace);
            }

            float whole = before > 0 ? (float)(now / before) : 1;
            for (int i = 0; i < n; i++)
            {
                (float pace, _, string basis) = known ? field.Growth(net.Nodes[i]) : default;
                gpu.More[i].w = basis != null && net.Nodes[i].Here ? 1 - whole / (1 + pace) : 0;
            }

            Shader.SetGlobalVector(FieldId, new Vector4(known ? 1 : 0, 0, 0, 0));
        }

        // ---- the years

        /// <summary>
        /// Another year. What it has less falls from where it is this moment; what it has more opens once the wood has grown, and once
        /// nothing falls from there any more.
        /// </summary>
        void Turn()
        {
            ChainGpu gpu = ChainGpu.Now;
            bool seen = ChainRoot.Shown > 0.002f;
            for (int i = 0; i < n; i++)
            {
                float had = front[i], want = Wants(i), wait = 0;
                for (int k = 0; k < 2; k++)
                {
                    int at = (Falls + k) * n + i;
                    if (rows[at].w >= 0) wait = Mathf.Max(wait, Ends - rows[at].w);
                }

                for (int k = 0; k < 2 && seen && want < front[i] - 0.01f; k++)
                {
                    if (rows[(Falls + k) * n + i].w >= 0) continue;
                    rows[(Gone + k) * n + i] = new Vector4(gpu.At[i].x, gpu.At[i].y, gpu.At[i].z, gpu.Reach[i]);
                    rows[(Falls + k) * n + i] = new Vector4(gpu.Tall[i], want, had, 0);
                    // a crown that goes though its work is still done: a part of its leaves goes back into the wood (ChBack)
                    rows[(Back + k) * n + i] = LivesOn(i) ? ChainWoodlandLayer.Into(gpu.At[i]) : Vector4.zero;
                    front[i] = want;
                }

                from[i] = front[i];
                goal[i] = want;
                since[i] = want > front[i] ? -Mathf.Max(0, wait - 1) : 0;
                // a thing that lives on takes its leaves along: from where its crown was to where it goes, each in its own time (ChFateOf)
                bool flies = seen && had > 0.5f && want > 0.5f;
                Vector3 way = flies ? gpu.At[i] - ChainForm.Now.Of(net.Nodes[i]).At : Vector3.zero;
                rows[Fly * n + i] = new Vector4(way.x, way.y, way.z, flies ? 0 : 1);
            }

            Grow();
            turned = 0;
            Turning = seen;
            if (!seen) Rest();
            dirty = true;
        }

        /// <summary>
        /// A trade that is not drawn in the year shown, though its work was done then: one of those everybody knows, or one that was
        /// counted before that year and after it, or, going on in time, is counted later. Not a firm: what goes of it is its own.
        /// </summary>
        bool LivesOn(int i)
        {
            ChainNet.Node node = net.Nodes[i];
            if (node.Here || node.kind == "company") return false;
            if (node.id == "farmers" || node.id == "shops" || node.id == "builders" || node.id == "hospitals" || node.id == "schools" || node.id == "banks") return true;
            bool before = false, after = false;
            for (int m = 0; m < net.Moments.Count; m++)
            {
                if (net.Moments[m].Facts[i] == null) continue;
                if (m < net.Now) before = true;
                else after = true;
            }

            return before && after;
        }

        /// <summary>Nobody looks: every leaf is where it belongs.</summary>
        public void Rest()
        {
            for (int i = 0; i < n; i++)
            {
                rows[Falls * n + i].w = rows[(Falls + 1) * n + i].w = -1;
                front[i] = from[i] = goal[i];
                since[i] = Passes;
                held[i] = 0;
                rows[Fly * n + i] = new Vector4(0, 0, 0, 1);
                rows[Fill * n + i] = net.Nodes[i].Here ? new Vector4(1, 1, 0, 0) : Vector4.zero;
            }

            turned = Passes;
            Turning = on = false;
            due = ChainState.Shock != null;
            fell = most = quiet = 0;
            laid = -1;
            dirty = true;
        }

        /// <summary>How far each thing has come with its leaves, and what part of its room they fill.</summary>
        void Go(float dt)
        {
            ChainGpu gpu = ChainGpu.Now;
            bool any = false;
            turned += dt;
            for (int i = 0; i < n; i++)
            {
                float falling = 0, fallen = 0;
                for (int k = 0; k < 2; k++)
                {
                    int at = (Falls + k) * n + i;
                    if (rows[at].w < 0) continue;
                    rows[at].w += dt;
                    float all = rows[at].z - rows[at].y;
                    falling += all * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.8f, rows[at].w)));
                    fallen += all;
                    if (rows[at].w > Ends) rows[at].w = -1;
                    any = true;
                }

                bool more = goal[i] >= from[i];
                float wait = more ? 0 : 0.05f, takes = more ? Opens : Draws, goes = Mathf.Abs(goal[i] - from[i]), soft = 1;
                // no leaf is seen before the wood it sits on: new ones open when their crown has come to stand
                if (!more || since[i] < 0 || gpu.Glided[i] >= Arrives) since[i] += dt;
                if (rows[Fly * n + i].w < 1)
                {
                    rows[Fly * n + i].w = gpu.Glided[i];
                    any = true;
                }

                if (goes > 0 && since[i] < wait + takes)
                {
                    front[i] = Mathf.Lerp(from[i], goal[i], Mathf.SmoothStep(0, 1, (since[i] - wait) / takes));
                    soft += Mathf.Min(0.24f * goes, Mathf.Min(Mathf.Abs(front[i] - from[i]), Mathf.Abs(goal[i] - front[i])));
                    any = true;
                }
                else front[i] = goal[i];

                // what a stop has taken is missing on the twig until one grows there again
                float left = 1 - Mathf.Clamp01(2 * held[i]) * lost[i], hang = Mathf.Max(0, front[i] - 0.5f * (soft - 1)) + falling, fill = rows[Fill * n + i].y;
                if (goal[i] > 0 || from[i] > 0) fill = Mathf.Clamp01(hang / Mathf.Max(0.01f, Mathf.Lerp(from[i] > 0 ? from[i] : goal[i], goal[i], gpu.Glided[i])));
                else if (fallen > 0) fill = falling / fallen;
                // a crowd without leaves comes with its thing, not before
                else fill = Mathf.MoveTowards(fill, net.Nodes[i].Here && (fill > 0.01f || gpu.Glided[i] > 0.9f) ? 1 : 0, 3 * dt);
                rows[Fill * n + i] = new Vector4(left * fill, fill, 0, 0);
                rows[Hang * n + i] = new Vector4(front[i], soft, hang * left * few, rows[Hang * n + i].w);
            }

            dirty |= any || Turning || turned < Passes;
            Turning = any;
        }

        // ---- a stop

        void Stop() => due = ChainState.Shock != null;

        /// <summary>
        /// How far a stop holds a thing, as a part of what it would: <see cref="ChainState"/> may take hold softly, and let go of what
        /// stands lowest first. Below 0: it takes so little from it in this month that nobody can tell.
        /// </summary>
        static float Grip(ChainShock shock, int i)
        {
            float month = ChainState.Month, want = 1 - Mathf.Min(shock.Made(i, month), shock.Paid(i, month));
            return want < 0.02f ? -1 : Mathf.Clamp01((1 - ChainState.Left(i)) / want);
        }

        static bool Holds(ChainShock shock)
        {
            foreach (ChainNet.Node s in shock.Stopped)
            {
                if (Grip(shock, s.Index) > 0.001f) return true;
            }

            return ChainState.Month > 0.5f;
        }

        void Shocked(float dt)
        {
            ChainShock shock = ChainState.Shock;
            if (due)
            {
                // what the last stop took is back on its twig, and nothing is on its way, before the next one takes hold
                bool clear = quiet <= 0;
                for (int i = 0; i < n; i++)
                {
                    held[i] = Mathf.MoveTowards(held[i], 0, dt / Clears);
                    clear &= held[i] <= 0;
                }

                if (clear && Holds(shock))
                {
                    due = false;
                    on = true;
                    fell = 0;
                    Fall(shock);
                    Array.Clear(peak, 0, n);
                    Array.Fill(held, 1f);
                }
            }
            else if (on)
            {
                fell = Mathf.MoveTowards(fell, 1, dt / Drops);
                float of = 1;
                for (int k = 0; shock != null && k < 2; k++)
                {
                    // who loses nothing in this month goes with the others; and only once it holds everything can it let go
                    for (int i = 0; i < n; i++)
                    {
                        float grip = Grip(shock, i);
                        if (k == 0 != grip >= 0) continue;
                        if (k == 0) peak[i] = Mathf.Max(peak[i], grip);
                        float to = k == 1 ? of : fell >= 1 && peak[i] > 0 ? grip / peak[i] : 1;
                        held[i] = Mathf.MoveTowards(held[i], to, dt / Hurries);
                        if (k == 0) of = Mathf.Min(of, held[i]);
                    }
                }

                for (int i = 0; shock == null && i < n; i++) held[i] = Mathf.MoveTowards(held[i], 0, dt / Returns);
            }

            most = 0;
            foreach (float h in held) most = Mathf.Max(most, h);
            if (on && shock == null && most <= 0) on = false;
            if (shock != null && !due) month = ChainState.Month - Lands * (1 - fell);
            for (int i = 0; i < n; i++)
            {
                if (shock != null && !due) lost[i] = !net.Nodes[i].Here ? 0 : month >= 0 ? 1 - Mathf.Min(shock.Made(i, month), shock.Paid(i, month)) : (1 - Mathf.Min(shock.Made(i, 0), shock.Paid(i, 0))) * Mathf.SmoothStep(0, 1, (month + Lands) / (Lands - 2.4f));
                dirty |= rows[Stopped * n + i].x != held[i] || on && fell < 1;
                rows[Stopped * n + i].x = held[i];
            }

            dirty |= on;
        }

        /// <summary>When the leaves of each thing come loose, the first of them as soon as it earns a little less, and when they are back.</summary>
        void Fall(ChainShock shock)
        {
            const int half = 2 * ChainShock.Months;
            for (int i = 0; i < n; i++)
            {
                float least = 1, at = 0, end = 1, before = 1;
                bool falls = net.Nodes[i].Here && shock.Least(i) < 0.998f;
                Array.Fill(loose, -1f);
                Array.Fill(last, 0f);
                for (int s = 0; falls && s <= half; s++)
                {
                    float t = 0.5f * s, left = Mathf.Min(shock.Made(i, t), shock.Paid(i, t));
                    if (left < least - 1e-4f) (least, at) = (left, t);
                    for (int k = 0; k < Steps; k++)
                    {
                        float level = Level(k);
                        if (left >= level) continue;
                        if (loose[k] < 0) loose[k] = s == 0 ? 0 : t - 0.5f * Mathf.Clamp01((level - left) / Mathf.Max(1e-4f, before - left));
                        last[k] = t;
                    }

                    before = end = left;
                }

                for (int k = 0; k < Steps; k++)
                {
                    // a step that never falls stands for the month in which it comes nearest to it: so the leaves between two steps have a month too
                    if (loose[k] < 0) (loose[k], last[k]) = (at, at);
                    else if (last[k] < ChainShock.Months)
                    {
                        // it is back when there is as much again, and that is between two half months
                        float level = Level(k), a = Mathf.Min(shock.Made(i, last[k]), shock.Paid(i, last[k])), b = Mathf.Min(shock.Made(i, last[k] + 0.5f), shock.Paid(i, last[k] + 0.5f));
                        last[k] += 0.5f * Mathf.Clamp01((level - a) / Mathf.Max(1e-4f, b - a));
                    }

                    months[k * n + i] = new Vector4(loose[k], last[k], 0, 0);
                }

                rows[Stopped * n + i] = new Vector4(held[i], falls ? least : 1, falls ? end : 1, rows[Stopped * n + i].w);
                // what the stop passes by steps back, and what falls there with it
                rows[Hang * n + i].w = shock.Least(i) < 0.97f ? 1 : 0.1f;
            }

            Upload(fall, months);
            laid = -1;
        }

        // ---- the room round each crown

        /// <summary>Everything has found another place: how far the light of each crown may go before it meets the next, and where on the ground its leaves come to lie.</summary>
        void Lay()
        {
            bool first = laid < 0 && !on;
            laid = ChainRoot.Version;
            for (int i = 0; i < n; i++)
            {
                body[i] = net.Nodes[i].Here ? ChainForm.Now.Of(net.Nodes[i]) : default;
                gap[i] = 4;
            }

            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n && body[i].Broad > 1e-4f; j++)
                {
                    if (body[j].Broad <= 1e-4f) continue;
                    Vector3 to = body[j].At - body[i].At;
                    float wide = body[i].Broad + body[j].Broad, tall = body[i].Tall + body[j].Tall, off = Mathf.Sqrt((to.x * to.x + to.z * to.z) / (wide * wide) + to.y * to.y / (tall * tall));
                    float free = off > 1 ? to.magnitude * (1 - 1 / off) : 0;
                    gap[i] = Mathf.Min(gap[i], free);
                    gap[j] = Mathf.Min(gap[j], free);
                }

                if (first) rows[Heap * n + i].w = gap[i];
            }

            Heaps();
            dirty = true;
        }

        /// <summary>
        /// A heap lies under its crown; where another crown stands on the ground, or a larger heap lies already, beside that. As large as it
        /// becomes in the worst month: so it never moves.
        /// </summary>
        void Heaps()
        {
            for (int i = 0; i < n; i++)
            {
                float least = rows[Stopped * n + i].y, own = few * goal[i];
                bool falls = on && least < 1 && body[i].Broad > 1e-4f;
                order[i] = i;
                broad[i] = falls ? -Spread * body[i].Leaf * Mathf.Sqrt((1 - least) * own + 3) : 0;
                rows[Heap * n + i] = new Vector4(body[i].At.x, body[i].At.z, own, rows[Heap * n + i].w);
            }

            Array.Sort(broad, order);
            for (int k = 0; k < n && broad[k] < 0; k++)
            {
                int i = order[k];
                float reach = -broad[k], best = float.MaxValue, step = Mathf.Max(0.10f, 0.4f * reach);
                Vector2 under = new Vector2(body[i].At.x, body[i].At.z), place = under;
                for (int ring = 0; ring <= 6 && best > 0.02f * ring; ring++)
                {
                    for (int a = 0; a < (ring == 0 ? 1 : 10); a++)
                    {
                        float turn = 0.6283185f * a + ring;
                        Vector2 there = under + ring * step * new Vector2(Mathf.Cos(turn), 0.7f * Mathf.Sin(turn));
                        float bad = 0.02f * ring + Crowd(i, k, there, reach);
                        if (bad < best) (best, place) = (bad, there);
                    }
                }

                (rows[Heap * n + i].x, rows[Heap * n + i].y) = (place.x, place.y);
            }
        }

        /// <summary>How far a heap would lie in what stands or lies there already.</summary>
        float Crowd(int i, int before, Vector2 there, float reach)
        {
            float bad = 0, ground = ChainForm.Now.Ground;
            for (int j = 0; j < n; j++)
            {
                if (j == i || body[j].Broad <= 1e-4f || body[j].At.y - body[j].Tall > ground + 0.2f || body[j].At.y < ground) continue;
                bad += Mathf.Max(0, 0.9f * (body[j].Broad + reach) - Vector2.Distance(there, new Vector2(body[j].At.x, body[j].At.z)));
            }

            for (int k = 0; k < before; k++)
            {
                Vector4 other = rows[Heap * n + order[k]];
                bad += Mathf.Max(0, 0.9f * (reach - broad[k]) - new Vector2(there.x - other.x, (there.y - other.y) / Deep).magnitude);
            }

            return bad;
        }

        // ---- every frame

        public void Tick(float dt)
        {
            Shocked(dt);
            Go(dt);
            if (laid != ChainRoot.Version) Lay();
            bool busy = Turning || on || due;
            quiet = Mathf.MoveTowards(quiet, busy ? 0 : 1, dt / (busy ? Hurries : Calms));
            float near = 1 - Mathf.Exp(-3.5f * dt);
            for (int i = 0; i < n; i++)
            {
                int at = Heap * n + i;
                if (Mathf.Abs(rows[at].w - gap[i]) < 1e-3f) continue;
                rows[at].w = Mathf.Lerp(rows[at].w, gap[i], near);
                dirty = true;
            }

            if (dirty) Upload(count, rows);
            dirty = false;
            Shader.SetGlobalTexture(CountId, count);
            Shader.SetGlobalTexture(FallId, fall);
            Shader.SetGlobalVector(FallenId, new Vector4(month, on ? most : 0, Turning ? Mathf.Min(0.999f, turned / Passes) : 1, quiet));
        }

        public void Clear()
        {
            ChainState.Turned -= Turn;
            ChainState.ShockChanged -= Stop;
            UnityEngine.Object.Destroy(count);
            UnityEngine.Object.Destroy(fall);
        }
    }
}
