using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the chain is asked to show: which node is picked, what made it possible and what it makes possible, and the shock
    /// that runs. The forms read it each frame. Main thread.
    /// </summary>
    public static class ChainState
    {
        /// <summary>How many of its causes light up with a thing, how many a step further down, and the same above it: more is a net nobody can read.</summary>
        const int Below = 5, Deeper = 2, Above = 3, Higher = 2;

        /// <summary>How hard to go round (<see cref="ChainNet.Link.Gate"/>) what lights up must be, near and a step further down.</summary>
        const float Hard = 0.3f, Harder = 0.5f;

        /// <summary>How many links over a land's border light up, each way.</summary>
        const int Crossing = 6;

        /// <summary>How bright a body is: what belongs to the picked thing, what does not, what a stop reaches, and what it does not reach.</summary>
        const float Lit = 0.92f, Unlit = 0.085f, Hurt = 0.70f, Unhurt = 0.10f;

        /// <summary>Seconds from one link to the next while the chain of a thing lights up.</summary>
        const float LightsAfter = 0.35f;

        public static ChainNet Net { get; private set; }

        /// <summary>The picked node, or null.</summary>
        public static ChainNet.Node Picked { get; private set; }

        /// <summary>The one whose chain is lit: the picked thing, or of what has stopped the one that is hardest to go round. Null: no chain.</summary>
        public static ChainNet.Node Main { get; private set; }

        /// <summary>The picked land, or -1: all that is made in it is lit, with what it takes from other lands and what they take from it.</summary>
        public static int Land { get; private set; } = -1;

        /// <summary>Seconds since it was picked: causes light one after the other, the nearest first.</summary>
        public static float Since { get; private set; }

        /// <summary>How much a node is a cause of the picked one (below it), and how much it is an effect (above), 0 to 1.</summary>
        public static float[] Cause { get; private set; } = Array.Empty<float>();

        public static float[] Effect { get; private set; } = Array.Empty<float>();

        /// <summary>How many links away from the picked one: the order in which they light.</summary>
        public static int[] Away { get; private set; } = Array.Empty<int>();

        /// <summary>The links that carry the causes and the effects, 0 to 1.</summary>
        public static float[] LinkLit { get; private set; } = Array.Empty<float>();

        /// <summary>How bright a node and a link are now, 0 to 1, eased: 1 for all when nothing is picked.</summary>
        public static float[] Glow { get; private set; } = Array.Empty<float>();

        public static float[] LinkGlow { get; private set; } = Array.Empty<float>();

        /// <summary>The shock that runs, or null, and the month it has reached.</summary>
        public static ChainShock Shock { get; private set; }

        public static float Month { get; set; }

        /// <summary>The month runs on by itself.</summary>
        public static bool Running { get; set; }

        /// <summary>Months that pass in a second while it runs.</summary>
        public const float Pace = 1.5f;

        /// <summary>How much the streams run, 0 to 1: they dry up while everything moves to where it stood in another year.</summary>
        public static float Running01 { get; internal set; } = 1;

        /// <summary>How far everything has come to where it stands in the year shown, 0 to 1.</summary>
        public static float Settled01 { get; internal set; } = 1;

        /// <summary>
        /// Another part's word on how bright a body, or a stream, is while nothing is picked and nothing stops: the first that says
        /// something counts, null leaves it to the form (<see cref="ChainForm.Quiet(ChainNet.Node)"/>). For a lens or a view of its own.
        /// </summary>
        public static readonly List<Func<ChainNet.Node, float?>> BodyLight = new List<Func<ChainNet.Node, float?>>();

        public static readonly List<Func<ChainNet.Link, float?>> StreamLight = new List<Func<ChainNet.Link, float?>>();

        /// <summary>Raised when another year is shown (<see cref="ChainNet.Now"/>); everything glides there by itself.</summary>
        public static event Action Turned;

        public static event Action PickedChanged, ShockChanged;

        static ChainShock shock;

        internal static void Reset(ChainNet net)
        {
            Net = net;
            Picked = Main = null;
            Land = -1;
            Shock = null;
            BodyLight.Clear();
            StreamLight.Clear();
            PickedChanged = ShockChanged = Turned = null;
            Running01 = Settled01 = 1;
            Month = 0;
            Running = false;
            int n = net?.Nodes.Count ?? 0, l = net?.Links.Count ?? 0;
            Cause = new float[n];
            Effect = new float[n];
            Away = new int[n];
            taken = new int[n];
            Glow = new float[n];
            LinkLit = new float[l];
            LinkGlow = new float[l];
            Array.Fill(Glow, 1f);
            Array.Fill(LinkGlow, 1f);
            shock = net != null ? new ChainShock(net) : null;
        }

        /// <summary>Shows another year. What is picked stays picked if it was there then; its causes are those of that year.</summary>
        internal static void Turn(int moment)
        {
            EndShock();
            ChainNet.Node picked = Picked;
            int land = Land;
            Picked = null;
            Land = -1;
            Net.Turn(moment);
            Dark();
            Turned?.Invoke();
            if (picked != null && !picked.Here) FrontierState.Picked = null;
            else if (picked != null) Pick(picked);
            else if (land >= 0) PickLand(land);
            else PickedChanged?.Invoke();
        }

        /// <summary>Picks a node (null: none) and finds what made it possible and what it makes possible.</summary>
        internal static void Pick(ChainNet.Node node)
        {
            if (Picked == node && Land < 0) return;
            Picked = node;
            Land = -1;
            Dark();
            if (node != null) Spread(node);
            else if (Shock != null) Spread(Hardest(Shock.Stopped));
            PickedChanged?.Invoke();
        }

        static void Dark()
        {
            Since = 0;
            Main = null;
            Array.Clear(Cause, 0, Cause.Length);
            Array.Clear(Effect, 0, Effect.Length);
            Array.Clear(LinkLit, 0, LinkLit.Length);
            Array.Clear(Away, 0, Away.Length);
        }

        static readonly List<ChainNet.Link> across = new List<ChainNet.Link>();

        /// <summary>
        /// Picks a land: what is made in it, and of what goes over its border the links whose loss would be felt most, first those it
        /// could not do without, then those others could not.
        /// </summary>
        internal static void PickLand(int zone)
        {
            if (Land == zone && Picked == null) return;
            Picked = null;
            Land = zone;
            Dark();
            if (zone >= 0)
            {
                foreach (ChainNet.Node n in Net.Nodes)
                {
                    if (n.Here && n.Zone == zone) Cause[n.Index] = Effect[n.Index] = 1;
                }

                Cross(zone, true);
                Cross(zone, false);
            }

            PickedChanged?.Invoke();
        }

        /// <summary>The strongest links over a land's border: what it needs of others, or others of it.</summary>
        static void Cross(int zone, bool takes)
        {
            Border(zone, takes, across);
            float[] mark = takes ? Cause : Effect;
            for (int i = 0; i < across.Count && i < Crossing; i++)
            {
                ChainNet.Link l = across[i];
                ChainNet.Node there = takes ? l.From : l.To;
                LinkLit[l.Index] = Mathf.Max(0.4f, l.need);
                mark[there.Index] = Mathf.Max(mark[there.Index], Mathf.Max(0.4f, l.need));
                Away[there.Index] = 1;
            }
        }

        /// <summary>The links that bring something into a land from others (or take it out), the one that would be missed most first.</summary>
        internal static void Border(int zone, bool takes, List<ChainNet.Link> into)
        {
            into.Clear();
            foreach (ChainNet.Link l in Net.Links)
            {
                ChainNet.Node here = takes ? l.To : l.From, there = takes ? l.From : l.To;
                if (l.Moment == Net.Now && here.Zone == zone && there.Zone != zone && there.Zone >= 0) into.Add(l);
            }

            // what stops with it: the work of whoever buys, by how much they need it
            into.Sort((a, b) => (b.need * Math.Max(0, b.To.usd)).CompareTo(a.need * Math.Max(0, a.To.usd)));
        }

        static readonly List<ChainNet.Node> near = new List<ChainNet.Node>(), far = new List<ChainNet.Node>();
        static readonly List<ChainNet.Link> found = new List<ChainNet.Link>();
        static int[] taken = Array.Empty<int>();

        /// <summary>
        /// Lights the chain of one thing: what it could least do without and what those stand on, what could least do without it and
        /// who buys from those, the hardest to go round first. A step of the stair lights the whole stair.
        /// </summary>
        static void Spread(ChainNet.Node of)
        {
            Main = of;
            if (of == null) return;
            Cause[of.Index] = Effect[of.Index] = 1;
            foreach (bool down in new[] { true, false })
            {
                near.Clear();
                near.Add(of);
                far.Clear();
                Grow(near, far, down, down ? Below : Above, 9, Hard, 1);
                if (far.Count < 2) Grow(near, far, down, 3, 9, 0, 1); // easy to go round as they are, it does not run without them
                near.Clear();
                Grow(far, near, down, down ? Deeper : Higher, down ? 1 : 2, down ? Harder : Hard, 2);
            }

            IReadOnlyList<ChainNet.Link> stair = ChainForm.Now.Stair;
            int at = -1;
            for (int k = 0; k < stair.Count; k++)
            {
                if (stair[k].To == of) at = k;
                else if (stair[k].From == of) at = k + 1;
            }

            if (at < 0) return;
            for (int k = 0; k < stair.Count; k++)
            {
                LinkLit[stair[k].Index] = 1;
                Belong(stair[k].To, k - at);
                Belong(stair[k].From, k + 1 - at);
            }
        }

        /// <summary>A step of the stair belongs to the lit chain, so many links under the main one (below 0: over it).</summary>
        static void Belong(ChainNet.Node step, int under)
        {
            if (under == 0) return;
            float[] mark = under > 0 ? Cause : Effect;
            if (mark[step.Index] > 0) return;
            mark[step.Index] = Lit;
            Away[step.Index] = Math.Abs(under);
        }

        /// <summary>From some to those they need most (or that need them most), up to so many in all and so many for each.</summary>
        static void Grow(List<ChainNet.Node> from, List<ChainNet.Node> to, bool down, int most, int each, float hard, int away)
        {
            found.Clear();
            Array.Clear(taken, 0, taken.Length);
            foreach (ChainNet.Node n in from)
            {
                foreach (ChainNet.Link l in down ? n.Needs : n.Feeds)
                {
                    ChainNet.Node o = down ? l.From : l.To;
                    float climbs = down ? n.level - o.level : o.level - n.level;
                    if (Dim(o) && o.Size > 0 && l.Size > 0 && l.Gate >= hard && climbs >= (down ? 1 : 0) && ChainForm.Now.Clear(o, !down)) found.Add(l);
                }
            }

            // upward it also counts how much is paid: who would miss it, and who keeps it alive
            float Matters(ChainNet.Link l) => (l.Gate + 0.02f) * (down ? 1 : Mathf.Pow((float)l.Size + 0.5f, 0.25f));
            found.Sort((x, y) => Matters(y).CompareTo(Matters(x)));
            float[] mark = down ? Cause : Effect;
            foreach (ChainNet.Link l in found)
            {
                ChainNet.Node o = down ? l.From : l.To;
                if (to.Count >= most) return;
                if (!Dim(o) || taken[down ? l.to : l.from]++ >= each) continue;
                to.Add(o);
                mark[o.Index] = Lit;
                Away[o.Index] = away;
                LinkLit[l.Index] = 1;
            }
        }

        static bool Dim(ChainNet.Node n) => Cause[n.Index] <= 0 && Effect[n.Index] <= 0;

        /// <summary>Of several, the one that others could least go round.</summary>
        static ChainNet.Node Hardest(IEnumerable<ChainNet.Node> of)
        {
            ChainNet.Node best = null;
            foreach (ChainNet.Node n in of)
            {
                if (n.Here && n.Size > 0 && (best == null || n.gate > best.gate)) best = n;
            }

            return best;
        }

        /// <summary>What if these stop? Runs the shock from month 0.</summary>
        public static void Stop(string title, IEnumerable<ChainNet.Node> nodes, float lasts = ChainShock.Months, float part = 1)
        {
            shock.Run(title, nodes, lasts, part);
            Shock = shock;
            Month = 0;
            Running = true;
            if (Picked == null || !shock.Stopped.Contains(Picked))
            {
                Dark();
                Spread(Hardest(shock.Stopped));
            }

            ShockChanged?.Invoke();
        }

        public static void Stop(ChainNet.Node node) => Stop(node.name, new[] { node });

        /// <summary>All that is made in one land stops.</summary>
        public static void Stop(int zone, string name)
        {
            List<ChainNet.Node> of = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in Net.Nodes)
            {
                if (n.Here && n.Zone == zone && n.kind != "state" && n.kind != "person" && n.kind != "class") of.Add(n);
            }

            Stop(name, of);
        }

        public static void EndShock()
        {
            if (Shock == null) return;
            Shock = null;
            Running = false;
            Month = 0;
            if (Main != Picked)
            {
                ChainNet.Node picked = Picked;
                int land = Land;
                Dark();
                Picked = null;
                Land = -1;
                if (picked != null) Pick(picked);
                else if (land >= 0) PickLand(land);
            }

            ShockChanged?.Invoke();
        }

        /// <summary>How much of its work a node still does (1 without a shock), and of its income.</summary>
        public static float Made(int node) => Shock?.Made(node, Month) ?? 1;

        public static float Paid(int node) => Shock?.Paid(node, Month) ?? 1;

        /// <summary>The smaller of the two: how much of it still runs.</summary>
        public static float Left(int node) => Mathf.Min(Made(node), Paid(node));

        internal static void Tick()
        {
            float dt = GraphTime.Delta;
            Since += dt;
            if (Shock != null && Running)
            {
                Month += Pace * dt;
                if (Month >= ChainShock.Months)
                {
                    Month = ChainShock.Months;
                    Running = false;
                }
            }

            float step = 2.2f * dt;
            bool any = Main != null || Land >= 0, stops = Shock != null;
            for (int i = 0; i < Glow.Length; i++)
            {
                ChainNet.Node n = Net.Nodes[i];
                float want = 0, strong = Mathf.Max(Cause[i], Effect[i]);
                if (n.Here)
                {
                    bool lit = strong > 0 && Since >= LightsAfter * Away[i];
                    if (stops)
                    {
                        float left = Left(i);
                        want = lit ? strong : Shock.Least(i) < 0.93f ? Hurt : Unhurt;
                        if (left < 0.985f) want *= 0.04f + 0.96f * Mathf.Pow(left, 2.5f);
                    }
                    else want = any ? lit ? strong : Unlit : Said(BodyLight, n) ?? ChainForm.Now.Quiet(n);
                }

                Glow[i] = Mathf.MoveTowards(Glow[i], want, step);
            }

            for (int i = 0; i < LinkGlow.Length; i++)
            {
                ChainNet.Link l = Net.Links[i];
                float want = 0;
                if (l.Moment == Net.Now)
                {
                    bool lit = LinkLit[i] > 0 && Since >= LightsAfter * Mathf.Max(Away[l.from], Away[l.to]) - 0.2f;
                    want = any || stops ? lit ? LinkLit[i] : 0 : Said(StreamLight, l) ?? ChainForm.Now.Quiet(l);
                }

                LinkGlow[i] = Mathf.MoveTowards(LinkGlow[i], want, step);
            }
        }

        static float? Said<T>(List<Func<T, float?>> all, T of)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i](of) is float said) return said;
            }

            return null;
        }
    }
}
