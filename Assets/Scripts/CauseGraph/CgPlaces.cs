using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")] // the Editor's tests move the graph as its layer does

namespace Why.CauseGraph
{
    /// <summary>
    /// Where every body of the graph stands in the world now, and how large it is. One place per body, worked out here once a frame, for
    /// drawing, names, picking and streams alike.
    ///
    /// Each body has a place of rest that follows <see cref="CgState.Blend"/>: on the clock at its moment (0), over its moment at the height
    /// it has in the graph (0.5, "the stair"), in the graph (1). The low ones leave first. Around that place it hangs on a spring, and on
    /// weaker springs to those it is linked to: pull one and its neighbours come along, let go and all find back.
    /// </summary>
    public static class CgPlaces
    {
        /// <summary>World units of one unit of the graph, and how high its lowest law stands over the plane of the clock.</summary>
        public const float Unit = 0.8f, Foot = 1.3f;

        /// <summary>The share of a leg of the way by which the highest bodies start later than the lowest.</summary>
        const float Lag = 0.35f;

        const float Hold = 30f, Tie = 9f, Brake = 6.2f, StepTime = 1 / 120f;

        /// <summary>Where each body is and its radius, in world units. Zero radius: not there.</summary>
        public static Vector3[] At { get; private set; } = Array.Empty<Vector3>();
        public static float[] Radius { get; private set; } = Array.Empty<float>();

        /// <summary>How far a body has lost its hold because what it stands on was taken away: 0 stands, 1 fallen. Moved by <see cref="Step"/>.</summary>
        public static float[] Fallen { get; private set; } = Array.Empty<float>();

        /// <summary>Something moved in the last step: positions have to be handed to the graphics card and names laid anew.</summary>
        public static bool Moved { get; private set; }

        /// <summary>The shape in use: "wide" or "tall".</summary>
        public static string Shape { get; private set; } = "wide";

        static CgBook book;
        static Vector3[] clock = Array.Empty<Vector3>(), away = Array.Empty<Vector3>(), speed = Array.Empty<Vector3>(), force = Array.Empty<Vector3>();
        static Vector2[] over = Array.Empty<Vector2>();
        static float[] rise = Array.Empty<float>(), loose = Array.Empty<float>();
        static int[] head = Array.Empty<int>(), steps;
        static (int a, int b)[] ties = Array.Empty<(int, int)>();
        static int pulled = -1;
        static Vector3 hand;
        static float still, seenBlend = -1, seenWhen = -1, fallClock;
        static readonly float[] seenOpen = new float[8];
        static bool wasWithout;
        static int wasChosen = -1;

        public static CgNode Node(int i) => book.nodes[i];

        /// <summary>Main thread, once: the clock's own places come from the warp of the view "Everything".</summary>
        internal static void Build(CgBook of, WarpState everything, bool portrait)
        {
            book = of;
            int n = of.nodes.Length;
            (At, Radius, Fallen) = (new Vector3[n], new float[n], new float[n]);
            (clock, away, speed, force) = (new Vector3[n], new Vector3[n], new Vector3[n], new Vector3[n]);
            (over, rise, loose, head) = (new Vector2[n], new float[n], new float[n], new int[n]);
            Shape = portrait ? "tall" : "wide";

            // bodies of the same moment stand around it like seeds, the largest in the middle
            var same = new Dictionary<long, List<int>>();
            foreach (CgNode a in of.nodes)
            {
                head[a.Index] = a.level.Length > 0 && a.Kind != CgKind.Player ? of.Of(a.level).Index : -1;
                float u = a.ago < 0 ? 1 : Mathf.Max(DeepTime.Arc(a.ago), DeepTime.NowArc);
                clock[a.Index] = GraphWarp.ToWorld(u, 0, 0, everything);
                if (!a.IsLaw) continue;
                long key = a.ago < 0 ? -1 : (long)Mathf.Round(u * 200);
                if (!same.TryGetValue(key, out List<int> seeds)) same[key] = seeds = new List<int>();
                seeds.Add(a.Index);
            }

            foreach (List<int> seeds in same.Values)
            {
                seeds.Sort((x, y) => of.nodes[y].count.CompareTo(of.nodes[x].count));
                for (int k = 0; k < seeds.Count; k++)
                {
                    float r = 0.17f * Mathf.Sqrt(k), t = k * 2.39996f;
                    over[seeds[k]] = new Vector2(r * Mathf.Cos(t), r * Mathf.Sin(t));
                    if (of.nodes[seeds[k]].ago < 0) before = Mathf.Max(0.2f, r);
                }
            }

            float high = of.Top("wide") + 5;
            foreach (CgNode a in of.nodes) rise[a.Index] = a.wide != null ? Mathf.Clamp01(a.wide[1] / high) : 1;
            foreach (CgNode a in of.nodes) if (a.Kind != CgKind.Player && a.level.Length > 0) rise[a.Index] = 1;

            var t2 = new List<(int, int)>();
            var many = new int[n];
            foreach (CgLink l in of.links)
            {
                if (l.Kind == CgLinkKind.Push || l.Kind == CgLinkKind.Feeds || l.Kind == CgLinkKind.Quiets) continue;
                t2.Add((l.A, l.B));
                many[l.A]++;
                many[l.B]++;
            }

            ties = t2.ToArray();
            for (int i = 0; i < n; i++) loose[i] = Tie / Mathf.Max(1, Mathf.Sqrt(many[i]));
            Settle();
        }

        /// <summary>Its moment on the clock.</summary>
        public static Vector3 Moment(int i) => clock[i];

        /// <summary>Where these rise in the stair: before the place of the Big Bang (x, z), on the side from which time begins.</summary>
        static readonly Vector2 Early = new Vector2(-0.4f, -4.4f);

        static Vector3 starAt;
        static float starReach;
        static Quaternion starTurn = Quaternion.identity;

        /// <summary>
        /// Where the white star of the rules stands, how large it is and how it faces the eye: the laws that were at work before the Big Bang have no moment on
        /// the clock: they come out of it.
        /// </summary>
        internal static void Star(Vector3 at, float reach, Transform eye)
        {
            if (CgState.Blend >= 1 && CgState.Hot < 0 && CgState.Chosen < 0) return;
            if ((at - starAt).sqrMagnitude < 1e-8f && Mathf.Abs(reach - starReach) < 1e-5f && Quaternion.Angle(eye.rotation, starTurn) < 0.01f) return;
            (starAt, starReach, starTurn, seenBlend) = (at, reach, eye.rotation, -1);
            Vector3 right = eye.right, up = eye.up;
            foreach (CgNode n in book.nodes)
            {
                if (n.ago >= 0 || !n.IsLaw) continue;
                Vector2 o = over[n.Index] / before * (0.86f * reach);
                clock[n.Index] = at + right * o.x + up * o.y;
            }
        }

        /// <summary>How far from the middle the outermost of the laws without a moment is seeded.</summary>
        static float before = 1;

        /// <summary>The screen was turned: the other of the two shapes.</summary>
        internal static void Turn(bool portrait)
        {
            Shape = portrait ? "tall" : "wide";
            seenBlend = -1;
        }

        public static Vector3 World(float[] place) => new Vector3(place[0] * Unit, Foot + place[1] * Unit, place[2] * Unit);

        static float[] Given(float[] wide, float[] tall) => Shape == "tall" && tall != null ? tall : wide;

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6 - 15) + 10);
        }

        /// <summary>The first leg of the way (clock to stair) and the second (stair to graph) for a body, each 0..1.</summary>
        public static (float up, float over) Legs(int i, float blend)
        {
            float d = rise[i];
            return (Ease((2 * blend - Lag * d) / (1 - Lag)), Ease((2 * blend - 1 - Lag * (1 - d)) / (1 - Lag)));
        }

        /// <summary>
        /// Its place in the graph itself, with its group so far open and the players by name so far on their way between two moments; asked: as it will be when
        /// all groups have done what they were asked.
        /// </summary>
        public static Vector3 InGraph(int i, bool asked = false)
        {
            CgNode n = book.nodes[i];
            if (n.Kind == CgKind.Named)
            {
                float w = asked ? CgState.When : CgState.WhenShown;
                int k = Mathf.Clamp((int)w, 0, n.when.Length - 1), m = Mathf.Min(k + 1, n.when.Length - 1);
                Vector3 p = Vector3.Lerp(World(Given(n.when[k].wide, n.when[k].tall)), World(Given(n.when[m].wide, n.when[m].tall)), Ease(w - k));
                return Vector3.Lerp(InGraph(head[i], asked), p, n.Group < 0 ? 1 : Opened(n.Group, asked));
            }

            Vector3 shut = World(Given(n.wide, n.tall));
            if (n.wideOpen == null) return shut;
            int g = n.Group >= 0 ? n.Group : book.GroupOf(n.level);
            return g < 0 ? shut : Vector3.Lerp(shut, World(Given(n.wideOpen, n.tallOpen)), Opened(g, asked));
        }

        /// <summary>How far a group is open now, or will be.</summary>
        static float Opened(int g, bool asked) => asked ? CgState.Asked[g] ? 1 : 0 : Ease(CgState.Open[g]);

        /// <summary>Where a body belongs at this blend, without what its springs do; asked: when all groups have done what they were asked.</summary>
        public static Vector3 Rest(int i, float blend, bool asked = false)
        {
            CgNode n = book.nodes[i];
            Vector3 g = InGraph(i, asked);
            if (blend >= 1) return g;
            (float up, float across) = Legs(i, blend);
            Vector3 c = clock[i];
            Vector3 s = n.ago < 0 && n.IsLaw ? new Vector3(Early.x + over[i].x, g.y, Early.y + over[i].y) : new Vector3(c.x + over[i].x, g.y, c.z + over[i].y);
            // the four players are all of the present: at the stair they stand apart over it as they do in the graph, and their own with them
            if (n.Kind == CgKind.Player) s = new Vector3(c.x + g.x, g.y, c.z + g.z);
            else if (head[i] >= 0)
            {
                Vector3 h = InGraph(head[i], asked);
                s = new Vector3(c.x + h.x, h.y, c.z + h.z);
            }
            return Vector3.Lerp(Vector3.Lerp(c, s, up), g, across);
        }

        /// <summary>Its radius at this blend, in world units.</summary>
        public static float Large(int i, float blend)
        {
            CgNode n = book.nodes[i];
            float r = n.size * Unit;
            if (n.Kind == CgKind.Named && n.sizes.Length == 3)
            {
                float w = CgState.WhenShown;
                int k = Mathf.Clamp((int)w, 0, 2), m = Mathf.Min(k + 1, 2);
                r = Mathf.Lerp(n.sizes[k], n.sizes[m], Ease(w - k)) * Unit;
            }

            (float up, float across) = Legs(i, blend);
            float there = n.IsLaw || n.Kind == CgKind.Player ? Mathf.Clamp01(blend * 12) * Mathf.Lerp(0.3f, 1, up) : across;
            return r * there * (n.Group < 0 ? 1 : Opened(n.Group, false));
        }

        /// <summary>A hand pulls a body to a place in the world; <see cref="LetGo"/> gives it back to its springs.</summary>
        public static void Pull(int i, Vector3 to)
        {
            (pulled, hand) = (i, to);
            still = 0;
        }

        public static void LetGo() => pulled = -1;

        public static int Pulled => pulled;

        /// <summary>Everything at its place of rest, at once.</summary>
        public static void Settle()
        {
            pulled = -1;
            Array.Clear(away, 0, away.Length);
            Array.Clear(speed, 0, speed.Length);
            for (int i = 0; i < At.Length; i++) (At[i], Radius[i]) = (Rest(i, CgState.Blend), Large(i, CgState.Blend));
            Moved = true;
            seenBlend = -1;
        }

        /// <summary>Once a frame while the graph is on, after the layer has moved Blend, Open and WhenShown.</summary>
        internal static void Step(float seconds)
        {
            Fall(seconds);
            bool asked = CgState.Blend != seenBlend || CgState.WhenShown != seenWhen;
            for (int g = 0; g < seenOpen.Length; g++) asked |= seenOpen[g] != CgState.Open[g];
            still = pulled >= 0 ? 0 : still + seconds;
            bool swings = Swing(Mathf.Min(seconds, 0.05f));
            Moved = asked || swings || falling;
            if (!Moved) return;
            (seenBlend, seenWhen) = (CgState.Blend, CgState.WhenShown);
            Array.Copy(CgState.Open, seenOpen, seenOpen.Length);
            for (int i = 0; i < At.Length; i++)
            {
                float f = Fallen[i];
                At[i] = Rest(i, CgState.Blend) + away[i] + new Vector3(0, -0.45f * f * f * Unit, 0);
                Radius[i] = Large(i, CgState.Blend) * (1 - 0.35f * f);
            }
        }

        static bool swinging;

        static bool Swing(float seconds)
        {
            if (pulled < 0 && !swinging) return false;
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds / StepTime));
            float dt = seconds / count, most = 0;
            for (int s = 0; s < count; s++)
            {
                for (int i = 0; i < away.Length; i++) force[i] = -Hold * away[i] - Brake * speed[i];
                foreach ((int a, int b) in ties)
                {
                    Vector3 d = away[b] - away[a];
                    force[a] += d * loose[a];
                    force[b] -= d * loose[b];
                }

                most = 0;
                for (int i = 0; i < away.Length; i++)
                {
                    if (i == pulled)
                    {
                        away[i] = hand - Rest(i, CgState.Blend);
                        speed[i] = Vector3.zero;
                        most = 1;
                        continue;
                    }

                    speed[i] += force[i] * dt;
                    away[i] += speed[i] * dt;
                    most = Mathf.Max(most, Mathf.Max(away[i].sqrMagnitude, speed[i].sqrMagnitude * 0.05f));
                }
            }

            swinging = most > 1e-7f;
            if (!swinging)
            {
                Array.Clear(away, 0, away.Length);
                Array.Clear(speed, 0, speed.Length);
            }

            return true;
        }

        static bool falling;

        /// <summary>What was taken away falls out from under the rest: those right above go first, the far ones after them.</summary>
        static void Fall(float seconds)
        {
            if (CgState.Without != wasWithout || CgState.Chosen != wasChosen)
            {
                (wasWithout, wasChosen, fallClock) = (CgState.Without, CgState.Chosen, 0);
                steps = CgState.Without ? book.RestsOn(CgState.Chosen) : steps;
            }

            fallClock += seconds;
            falling = false;
            for (int i = 0; i < Fallen.Length; i++)
            {
                bool down = CgState.Without && steps != null && steps[i] >= 0 && fallClock > 0.14f * steps[i];
                float next = Mathf.MoveTowards(Fallen[i], down ? 1 : 0, seconds / (down ? 0.55f : 0.35f));
                falling |= next != Fallen[i];
                Fallen[i] = next;
            }
        }

        /// <summary>How many of the bodies that are on the screen have fallen or will (for the card).</summary>
        public static (int laws, int causes) Lost(int node) => (book.nodes[node].laws, book.nodes[node].people);

        /// <summary>The middle and half the size of the box around some bodies as they will rest at a blend, all groups open or shut as asked: for the camera.</summary>
        public static Bounds Box(Func<CgNode, bool> which, float blend)
        {
            Bounds b = default;
            bool any = false;
            foreach (CgNode n in book.nodes)
            {
                if (!which(n)) continue;
                // who moves from one year to another has room for all of them: the camera stands still while they go
                int moments = n.Kind == CgKind.Named && blend >= 1 ? n.when.Length : 1;
                for (int k = 0; k < moments; k++)
                {
                    float r = (moments > 1 ? n.sizes[k] : n.size) * Unit;
                    Vector3 size = n.Kind == CgKind.Player ? 2 * CgHeads.Room(n) : new Vector3(2 * r, 2 * r, 2 * r);
                    var one = new Bounds(moments > 1 ? World(Given(n.when[k].wide, n.when[k].tall)) : Rest(n.Index, blend, true), size);
                    if (!any) b = one;
                    else b.Encapsulate(one);
                    any = true;
                }
            }

            return b;
        }
    }
}
