using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the chain is asked to show: which node is picked, what made it possible and what it makes possible, and the shock
    /// that runs (ChainStateStop.cs). The forms read it each frame. Main thread.
    /// </summary>
    public static partial class ChainState
    {
        /// <summary>The most bodies, and the most streams, that light up with a thing: more is a net nobody can read.</summary>
        const int Most = 15;

        /// <summary>And so many more where what lies under it does not reach the ground yet.</summary>
        const int Rooted = 5;

        /// <summary>
        /// How many of its causes light up with a thing, how many a step further down, and the same above it; of a thing with few
        /// causes more of what stands on it.
        /// </summary>
        const int Below = 5, Deeper = 2, Above = 3, AboveAlone = 5, Higher = 2;

        /// <summary>
        /// How hard to go round (<see cref="ChainNet.Link.Gate"/>) what lights up is, near and a step further down; and the least where
        /// there is nothing harder. A hair under the round numbers the file holds, so that no rounding decides.
        /// </summary>
        const float Hard = 0.299f, Harder = 0.499f, Soft = 0.049f, Softer = 0.0249f;

        /// <summary>How many links over a land's border light up, each way, and how many bodies of its own.</summary>
        const int Crossing = 5, Own = 12;

        /// <summary>
        /// How bright a body is: what belongs to the picked thing, what does not, what does not when nobody wrote down what the
        /// thing needs, and what belongs to it while one points at another part of its chain.
        /// </summary>
        const float Lit = 0.92f, Unlit = 0.085f, Unknown = 0.30f, Aside = 0.38f;

        /// <summary>Two bodies nearer to each other on the screen, heights of it, cannot be told apart.</summary>
        const float Apart = 0.03f;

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

        /// <summary>The links that light up with what is picked, in the order in which they were found: the stair first, then the nearest.</summary>
        public static IReadOnlyList<ChainNet.Link> Chain => chain;

        /// <summary>The lit link someone points at, in words or in the picture: it stays as it is and all others step back. Null: none.</summary>
        public static ChainNet.Link Pointed { get; set; }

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

        /// <summary>Another part says how bright things are this moment: leaves and wood follow it as they follow a pick.</summary>
        public static bool Told { get; private set; }

        /// <summary>Raised when another year is shown (<see cref="ChainNet.Now"/>); everything glides there by itself.</summary>
        public static event Action Turned;

        public static event Action PickedChanged;

        internal static void Reset(ChainNet net)
        {
            Net = net;
            Picked = Main = null;
            Land = -1;
            BodyLight.Clear();
            StreamLight.Clear();
            PickedChanged = Turned = null;
            Running01 = Settled01 = 1;
            stopped = false;
            int n = net?.Nodes.Count ?? 0, l = net?.Links.Count ?? 0;
            Cause = new float[n];
            Effect = new float[n];
            Away = new int[n];
            chain.Clear();
            Pointed = null;
            shared = null;
            pairs = null;
            Glow = new float[n];
            LinkLit = new float[l];
            LinkGlow = new float[l];
            Array.Fill(Glow, 1f);
            Array.Fill(LinkGlow, 1f);
            ResetStop();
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
            // what lights up is found on the Tree of that year
            ChainRoot.LayAgain();
            Dark();
            Turned?.Invoke();
            if (picked != null && !picked.Here)
            {
                FrontierState.Picked = null;
                PickedChanged?.Invoke();
            }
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
            // while something has stopped its picture stays, whatever one asks about in it
            if (node != null && Story == null) Spread(node);
            else LightStop();
            PickedChanged?.Invoke();
        }

        static void Dark()
        {
            Since = 0;
            Unlight();
        }

        static void Unlight()
        {
            Main = null;
            Pointed = null;
            chain.Clear();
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
                Look();
                Cross(zone, true);
                Cross(zone, false);
                near.Clear();
                foreach (ChainNet.Node n in Net.Nodes)
                {
                    if (n.Here && n.Zone == zone) near.Add(n);
                }

                // first those that sell or buy over the border, then the largest
                near.Sort((a, b) =>
                {
                    bool x = bodies.Contains(a), y = bodies.Contains(b);
                    return x != y ? y.CompareTo(x) : a.Size != b.Size ? b.Size.CompareTo(a.Size) : a.Index.CompareTo(b.Index);
                });
                for (int i = 0; i < near.Count && i < Own; i++) Cause[near[i].Index] = Effect[near[i].Index] = 1;
            }

            PickedChanged?.Invoke();
        }

        /// <summary>The strongest links over a land's border: what it needs of others, or others of it; each neighbour once for what it gives and once for what it takes.</summary>
        static void Cross(int zone, bool takes)
        {
            Border(zone, takes, across);
            float[] mark = takes ? Cause : Effect;
            int n = 0;
            foreach (ChainNet.Link l in across)
            {
                ChainNet.Node there = takes ? l.From : l.To, here = takes ? l.To : l.From;
                if (n >= Crossing) return;
                bool first = Dim(there);
                if (mark[there.Index] > 0 || first && !Clear(there) || !Seen(here)) continue;
                n++;
                chain.Add(l);
                if (first) bodies.Add(there);
                if (!bodies.Contains(here)) bodies.Add(here);
                LinkLit[l.Index] = 1;
                mark[there.Index] = Lit;
                if (first) Away[there.Index] = 1 + n / 2;
            }
        }

        /// <summary>
        /// The links that bring something into a land from others (or take it out), the one that would be missed most first; what
        /// comes from, or goes to, a trade that is at home all over the world after those of another land.
        /// </summary>
        internal static void Border(int zone, bool takes, List<ChainNet.Link> into)
        {
            into.Clear();
            foreach (ChainNet.Link l in Net.Links)
            {
                ChainNet.Node here = takes ? l.To : l.From, there = takes ? l.From : l.To;
                if (l.Moment == Net.Now && here.Zone == zone && there.Zone != zone && l.Gate >= Soft && Sure(l)) into.Add(l);
            }

            // what stops with it: the work of whoever buys, by how much they need it; and what is said of just these two comes before what is said of a whole trade
            float Missed(ChainNet.Link l) => ((takes ? l.From : l.To).Zone >= 0 ? 1000 : 1) * l.Gate * Mathf.Sqrt((float)Math.Max(0.01, l.To.Size) / SaidOf(l));
            into.Sort((a, b) => Missed(b) != Missed(a) ? Missed(b).CompareTo(Missed(a)) : a.Index.CompareTo(b.Index));
        }

        static readonly List<ChainNet.Link> chain = new List<ChainNet.Link>(), found = new List<ChainNet.Link>();
        static readonly List<ChainNet.Node> bodies = new List<ChainNet.Node>(), near = new List<ChainNet.Node>(), under = new List<ChainNet.Node>(), over = new List<ChainNet.Node>();

        // of what kind something has been found already: what is made, or which one stream of many buyers it is
        static readonly HashSet<(string made, int stream)> kinds = new HashSet<(string, int)>();

        // the view from the front, in which what lights up must be seen
        static CameraPose front;
        static Vector3 eye;

        static IReadOnlyList<ChainNet.Link> Look()
        {
            front = ChainRoot.Opening();
            eye = ChainRoot.EyeOf(front);
            bodies.Clear();
            return ChainForm.Now.Stair; // asked for its stair the form lays itself out for the year shown
        }

        /// <summary>
        /// Lights the chain of one thing: what it could least do without and what those stand on, what could least do without it and
        /// who buys from those, the hardest to go round first, of each kind of thing one; then one thread on to the ground and one
        /// to the top. A step of the stair lights the whole stair. Every lit body but the lowest has something lit under it.
        /// </summary>
        static void Spread(ChainNet.Node of)
        {
            Unlight();
            Main = of;
            if (of == null) return;
            IReadOnlyList<ChainNet.Link> stair = Look();
            Cause[of.Index] = Effect[of.Index] = 1;
            bodies.Add(of);
            int at = -1;
            for (int k = 0; k < stair.Count; k++)
            {
                if (stair[k].To == of) at = k;
                else if (stair[k].From == of) at = k + 1;
            }

            // its neighbours on the stair are among those it stands on, and that stand on it
            int step = at >= 0 && at < stair.Count ? 1 : 0, head = at > 0 ? 1 : 0;
            for (int k = 0; at >= 0 && k < stair.Count; k++)
            {
                chain.Add(stair[k]);
                LinkLit[stair[k].Index] = 1;
                Belong(stair[k].To, k - at);
                Belong(stair[k].From, k + 1 - at);
            }

            under.Clear();
            kinds.Clear();
            Grow(under, of, true, Below - step, Hard, 1);
            if (under.Count + step < Below - 1)
            {
                // another of the same kind, then what is easier to go round
                kinds.Clear();
                Grow(under, of, true, Below - 1 - step, Hard, 1);
                Grow(under, of, true, Below - 1 - step, Soft, 1);
            }

            if (under.Count + step < 1) Grow(under, of, true, 2, 0, 1);
            if (under.Count + step < 1) Grow(under, of, true, 3, 2 * Soft, 1, true);
            int down = under.Count + step;

            over.Clear();
            kinds.Clear();
            Grow(over, of, false, (down >= Above ? Above : AboveAlone) - head, Hard, 1);
            if (over.Count + head < Above)
            {
                kinds.Clear();
                Grow(over, of, false, Above - head, Softer, 1);
            }

            if (over.Count + head < 1)
            {
                kinds.Clear();
                Grow(over, of, false, 2, 0, 1);
            }

            int up = over.Count + head;
            Next(under, true, down > 2 ? Deeper : Below - down, down > 2 ? 1 : 2, 2, Harder, 2 * Soft);
            Next(over, false, up > 2 ? Higher : Below - up, up > 2 ? 1 : 2, 2, Hard, 2 * Soft);
            for (int away = 3; away <= 4; away++)
            {
                Next(under, true, 1, 1, away, Hard, 3 * Soft);
                Next(over, false, 1, 1, away, Hard, 4 * Soft);
            }

            // nothing hangs in the air
            for (int i = 0; i < bodies.Count && chain.Count < Most; i++)
            {
                ChainNet.Node n = bodies[i];
                ChainNet.Link best = null;
                bool stands = false;
                foreach (ChainNet.Link l in chain) stands |= l.To == n;
                if (stands) continue;
                foreach (ChainNet.Link l in n.Needs)
                {
                    if (!Dim(l.From) && l.Gate >= 2 * Soft && n.level - l.From.level >= 1 && Sure(l) && (best == null || l.Gate > best.Gate)) best = l;
                }

                if (best == null) continue;
                chain.Add(best);
                LinkLit[best.Index] = 1;
            }

            Ground();
        }

        /// <summary>
        /// Whatever of what it stands on still hangs goes on down by the one thing it could least do without, until one comes to
        /// what comes out of the earth: one looks at roots, and a root that ends in the air looks broken.
        /// </summary>
        static void Ground()
        {
            for (int i = 0; i < bodies.Count && bodies.Count < Most + Rooted; i++)
            {
                ChainNet.Node n = bodies[i];
                if (Cause[n.Index] <= 0) continue;
                bool stands = false;
                foreach (ChainNet.Link l in chain) stands |= l.To == n;
                if (stands) continue;
                ChainNet.Link best = null;
                foreach (ChainNet.Link l in n.Needs)
                {
                    if (n.level - l.From.level >= 1 && Sure(l) && (best == null || l.need > best.need)) best = l;
                }

                if (best == null) continue;
                if (Dim(best.From))
                {
                    bodies.Add(best.From);
                    Cause[best.from] = Lit;
                    Away[best.from] = Away[n.Index] + 1;
                }

                chain.Add(best);
                LinkLit[best.Index] = 1;
            }
        }

        /// <summary>A step of the stair belongs to the lit chain, so many links under the main one (below 0: over it).</summary>
        static void Belong(ChainNet.Node step, int below)
        {
            float[] mark = below > 0 ? Cause : Effect;
            if (!Dim(step)) return;
            mark[step.Index] = Lit;
            Away[step.Index] = Math.Abs(below);
            bodies.Add(step);
        }

        /// <summary>One ring further out: from each of a ring to what it needs most (or what needs it most), the hardest first; the ring becomes the new one.</summary>
        static void Next(List<ChainNet.Node> ring, bool down, int most, int each, int away, float hard, float soft)
        {
            near.Clear();
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (ChainNet.Node n in ring)
                {
                    int has = 0;
                    foreach (ChainNet.Link l in chain) has += (down ? l.To : l.From) == n && near.Contains(down ? l.From : l.To) ? 1 : 0;
                    kinds.Clear();
                    Grow(near, n, down, Mathf.Min(most, near.Count + each - has), pass == 0 ? hard : soft, away);
                }
            }

            ring.Clear();
            ring.AddRange(near);
        }

        /// <summary>From one thing to those it needs most (or that need it most), one of each kind, until there are so many.</summary>
        static void Grow(List<ChainNet.Node> got, ChainNet.Node of, bool down, int most, float hard, int away, bool rise = false)
        {
            if (got.Count >= most) return;
            found.Clear();
            foreach (ChainNet.Link l in down ? of.Needs : of.Feeds)
            {
                ChainNet.Node o = down ? l.From : l.To;
                if (!Dim(o) || l.Gate < hard || !Sure(l)) continue;
                // what it stands on is lower, unless it cannot do without it
                float climbs = l.To.level - l.From.level;
                if (rise || climbs >= (!down || Free(o) || l.Gate >= Harder ? 0 : 1)) found.Add(l);
            }

            // upward it also counts how much is paid: who would miss it, and who keeps it alive
            float Matters(ChainNet.Link l) => down ? Mathf.Round(100 * l.Gate) : (l.Gate + 0.02f) * Mathf.Pow((float)Worth(l) + 0.5f, 0.25f);
            found.Sort((x, y) =>
            {
                float a = Matters(x), b = Matters(y);
                if (a != b) return b.CompareTo(a);
                double p = Worth(x), q = Worth(y);
                return down && p != q ? q.CompareTo(p) : x.Index.CompareTo(y.Index);
            });
            float[] mark = down ? Cause : Effect;
            foreach (ChainNet.Link l in found)
            {
                if (got.Count >= most || bodies.Count >= Most) return;
                ChainNet.Node o = down ? l.From : l.To;
                (string, int) kind = down ? (o.kindOf ?? o.id, 0) : (null, l.bundle);
                if (!Dim(o) || kinds.Contains(kind) || !Clear(o)) continue;
                kinds.Add(kind);
                got.Add(o);
                bodies.Add(o);
                chain.Add(l);
                mark[o.Index] = Lit;
                Away[o.Index] = away;
                LinkLit[l.Index] = 1;
            }
        }

        /// <summary>No sum is known for it: people's work, water, a strait. It has no leaves.</summary>
        static bool Free(ChainNet.Node n) => n.Size <= 0;

        /// <summary>What is paid, or where no sum is known a small part of what the buyer takes in, by how much they need it: to tell first from last.</summary>
        static double Worth(ChainNet.Link l) => l.Size > 0 ? l.Size : 0.01 * l.need * Math.Max(0, l.To.Size);

        static bool Seen(ChainNet.Node n) => Free(n) || ChainForm.Now.Regrows || ChainForm.Now.Seen(n, eye);

        /// <summary>It can be seen from the front, and stands apart from all that is lit already; where all is laid out anew, always.</summary>
        static bool Clear(ChainNet.Node n)
        {
            ChainForm form = ChainForm.Now;
            if (Free(n) || form.Regrows) return true;
            if (!form.Seen(n, eye)) return false;
            Vector2 at = ChainRoot.OnScreen(form.Stand(n), front);
            foreach (ChainNet.Node o in bodies)
            {
                if (!Free(o) && (ChainRoot.OnScreen(form.Stand(o), front) - at).sqrMagnitude < Apart * Apart) return false;
            }

            return true;
        }

        // of how many pairs one sentence is said
        static Dictionary<int, int> pairs;

        static int SaidOf(ChainNet.Link l)
        {
            if (pairs == null)
            {
                pairs = new Dictionary<int, int>();
                foreach (ChainNet.Link o in Net.Links) pairs[o.bundle] = pairs.TryGetValue(o.bundle, out int k) ? k + 1 : 1;
            }

            return pairs[l.bundle];
        }

        // how many links share one need, in the year they were counted for
        static int[] shared;
        static int sharedOf = -1;

        /// <summary>
        /// One may say it aloud. Many links are only reckoned from a whole trade, by the size of those in it: whoever makes the thing
        /// itself does not buy it, and where one need was spread over several makers without a sum, not every one of them supplies.
        /// </summary>
        internal static bool Sure(ChainNet.Link l)
        {
            if (l.basis != "derived") return true;
            if (shared == null || sharedOf != Net.Now)
            {
                shared ??= new int[Net.Groups];
                sharedOf = Net.Now;
                Array.Clear(shared, 0, shared.Length);
                foreach (ChainNet.Link o in Net.Links)
                {
                    if (o.Moment == Net.Now) shared[o.group]++;
                }
            }

            if (l.Size <= 0 && shared[l.group] > 1 && !Free(l.From) && !Free(l.To)) return false;
            foreach (ChainNet.Link sells in l.To.Feeds)
            {
                if (sells.bundle == l.bundle) return false;
            }

            return true;
        }

        static bool Dim(ChainNet.Node n) => Cause[n.Index] <= 0 && Effect[n.Index] <= 0;

        /// <summary>The chain lights up once more, one link after the other, so many seconds from now.</summary>
        internal static void Again(float wait) => Since = -wait;

        static bool stopped;

        internal static void Tick()
        {
            float dt = GraphTime.Delta;
            Since += dt;
            TickStop(dt);
            float step = 2.2f * dt;
            bool any = Main != null || Land >= 0, stops = Shock != null;
            // what a stop lit besides goes out again
            if (stopped && !stops && Picked != null && Main == Picked) Spread(Picked);
            stopped = stops;
            ChainNet.Link pointed = stops ? null : Pointed;
            // of a thing whose causes nobody wrote down the rest of the picture still tells where it stands
            float unlit = chain.Count == 0 ? Unknown : Unlit;
            Told = false;
            for (int i = 0; i < Glow.Length; i++)
            {
                ChainNet.Node n = Net.Nodes[i];
                float want = 0, strong = Mathf.Max(Cause[i], Effect[i]);
                if (n.Here)
                {
                    bool lit = strong > 0 && Since >= LightsAfter * Away[i];
                    if (lit && pointed != null && pointed.from != i && pointed.to != i) strong *= Aside;
                    if (stops) want = Struck(i, lit ? strong : 0);
                    else if (any) want = lit ? strong : unlit;
                    else
                    {
                        float? said = Said(BodyLight, n);
                        Told |= said != null;
                        want = said ?? ChainForm.Now.Quiet(n);
                    }
                }

                Glow[i] = Mathf.MoveTowards(Glow[i], want, step);
            }

            for (int i = 0; i < LinkGlow.Length; i++)
            {
                ChainNet.Link l = Net.Links[i];
                if (l.Moment != Net.Now && LinkGlow[i] <= 0) continue;
                float want = 0;
                if (l.Moment == Net.Now)
                {
                    bool lit = LinkLit[i] > 0 && Since >= LightsAfter * Mathf.Max(Away[l.from], Away[l.to]) - 0.2f;
                    want = stops && !lit ? Stands(l) : any ? !lit ? 0 : pointed != null && pointed != l ? LinkLit[i] * Aside : LinkLit[i] : Said(StreamLight, l) ?? ChainForm.Now.Quiet(l);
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
