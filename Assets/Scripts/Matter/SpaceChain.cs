using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Where the icons of a view float: over the fan of the blades, at mid distance, each above the blade of its own size or close to it, well apart from one
    /// another, from our line, from words, and with lines to our own line that cross as little as they can, each with its name on the side where that has room. They
    /// begin anywhere and move, one after the other, until none finds a better place; of many such beginnings the one that came out best is taken. It
    /// takes a tenth of a second or two: off the main thread.
    /// </summary>
    public static class SpaceChain
    {
        /// <summary>
        /// An icon to be placed: its size (log10 of the metres across), the moment on our line its own line leads to, the radius of the room it wants on the screen
        /// (pixels), half its height there, and half the breadth of its name (0: it has none in this view).
        /// </summary>
        public struct Body
        {
            public double Size;
            public float ToU, Radius, Height, Name;
        }

        /// <summary>Where one was placed: above the blade of which size, how many e-folds from its root, how high over it (world units), where the view's own
        /// camera sees it (pixels from the bottom left, depth), and on which side of it its name stands: under it, to the right, to the left, over it.</summary>
        public struct Place
        {
            public double Size;
            public float S, High;
            public Vector3 Screen;
            public int Side;
        }

        /// <summary>The fan ends, for the eye, so many e-folds before the blades do. Icons float between these shares of its depth.</summary>
        const double SeenShort = 0.35, From = 0.3, To = 0.7;

        /// <summary>How high an icon floats over its blade, in depths of the law.</summary>
        const double Above = 1.35;

        /// <summary>An icon may stand over a place that is so many powers of ten larger or smaller than itself.</summary>
        const double Aside = 5;

        const int Outward = 8, Along = 17;

        /// <summary>From so many beginnings, always the same ones; and at most so many times they all move.</summary>
        const int Beginnings = 18, Rounds = 8, Seed = 7;

        /// <summary>So many places of an icon are tried, with the sides of its name.</summary>
        const int Tries = 300;

        static readonly Vector2[] Beside = { Vector2.down, Vector2.right, Vector2.left, Vector2.up };

        /// <summary>A place an icon may have, with a side for its name: where both are on the screen, and what speaks against it whatever the others do.</summary>
        struct Try
        {
            public Place Place;
            public Vector2 At, Name;
            public float Cost;
        }

        /// <summary>Where the view's own camera sees a place of the world.</summary>
        public static Vector3 Project(Vector3 w, in CameraPose pose, float wide, float high)
        {
            Quaternion turn = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Vector3 l = Quaternion.Inverse(turn) * (w - (pose.Target - turn * Vector3.forward * pose.Distance));
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), z = Mathf.Max(l.z, 1e-3f);
            return new Vector3((0.5f + 0.5f * l.x / (z * tan * wide / high)) * wide, (0.5f + 0.5f * l.y / (z * tan)) * high, l.z);
        }

        /// <summary>Our own line as the view's camera sees it, a place every little way along it.</summary>
        public static List<Vector2> Line(SpaceLaw law, in WarpState warp, in CameraPose pose, float wide, float high)
        {
            List<Vector2> line = new List<Vector2>(100);
            for (int i = 0; i <= 90; i++)
            {
                Vector3 s = Project(GraphWarp.OnPath(law.TableFrom + (law.TableTo - law.TableFrom) * i / 90.0, 0, GraphStyle.MatterY, warp), pose, wide, high);
                if (s.z > 0) line.Add(s);
            }

            return line;
        }

        /// <summary>Where an icon placed so stands in the world.</summary>
        public static Vector3 At(SpaceLaw law, double size, double s, float high) =>
            GraphWarp.OnPath(law.Along(size, s), law.Outward(s), GraphStyle.MatterY + high);

        /// <summary>
        /// Places the icons. <paramref name="keep"/> is the part of the screen they may stand in (shares, from the bottom left), <paramref name="clear"/> the parts of
        /// it that words and panels have, <paramref name="words"/> what neither a line nor a name runs through (the same). One whose blade is not in the picture gets no place (its depth stays 0).
        /// </summary>
        public static void Solve(IReadOnlyList<Body> bodies, SpaceLaw law, in WarpState warp, in CameraPose pose, float wide, float high, Rect keep, IReadOnlyList<Rect> clear, IReadOnlyList<Rect> words, Place[] into)
        {
            float px = high / 1080f, lines = 19 * px;
            int n = bodies.Count;
            List<Vector2> line = Line(law, warp, pose, wide, high);
            Try[][] tries = new Try[n][];
            Vector2[] ends = new Vector2[n];
            double depth = law.Outward(law.Ends - SeenShort), from = law.After(From * depth), to = law.After(To * depth);
            float up = (float)(Above * law.Depth);
            List<Try> all = new List<Try>(Outward * Along * Beside.Length);
            for (int b = 0; b < n; b++)
            {
                Body body = bodies[b];
                all.Clear();
                Vector2 end = ends[b] = Project(GraphWarp.ToWorld(body.ToU, GraphStyle.MatterY, 0, warp), pose, wide, high);
                float r = body.Radius;
                for (int i = 0; i < Outward; i++)
                for (int k = 0; k < Along; k++)
                {
                    double s = from + (to - from) * i / (Outward - 1.0), aside = Aside * (2.0 * k / (Along - 1) - 1);
                    Place place = new Place { Size = body.Size + aside, S = (float)s, High = up };
                    place.Screen = Project(GraphWarp.OnPath(law.Along(place.Size, s), law.Outward(s), GraphStyle.MatterY + up, warp), pose, wide, high);
                    Vector2 at = place.Screen;
                    if (place.Screen.z <= 0 || at.x < keep.xMin * wide || at.x > keep.xMax * wide || at.y < keep.yMin * high || at.y > keep.yMax * high) continue;
                    // over its own blade, in the middle of the fan
                    float cost = 0.7f * (float)(aside * aside) + 2 * Mathf.Abs(2f * i / (Outward - 1) - 1);
                    float outside = Mathf.Max(0, keep.xMin * wide - (at.x - 1.2f * r)) + Mathf.Max(0, at.x + 1.2f * r - keep.xMax * wide) +
                                    Mathf.Max(0, keep.yMin * high - (at.y - r - 40 * px)) + Mathf.Max(0, at.y + r - keep.yMax * high);
                    if (outside > 0) cost += 30 + 200 * outside / r;
                    foreach (Rect c in clear)
                    {
                        float dx = Mathf.Max(c.xMin * wide - at.x, 0, at.x - c.xMax * wide), dy = Mathf.Max(c.yMin * high - at.y, 0, at.y - c.yMax * high);
                        float free = Mathf.Sqrt(dx * dx + dy * dy) - r;
                        if (free < 0) cost += 20 - 30 * free / r;
                    }

                    // its line runs through no words
                    foreach (Rect c in words)
                        if (Runs(at, end, new Vector2(c.center.x * wide, c.center.y * high), new Vector2(0.5f * c.width * wide, 0.5f * c.height * high))) cost += 50;
                    // off our own line, where the dates are, and with a line of its own long enough to be seen
                    float near = float.MaxValue;
                    foreach (Vector2 p in line) near = Mathf.Min(near, (p - at).sqrMagnitude);
                    float room = r + 60 * px, free2 = Mathf.Sqrt(near);
                    if (free2 < room) cost += 40 * (1 - free2 / room) + 5;
                    // the shorter its line the better
                    cost += 3 * (at - end).magnitude / high;
                    if (body.Name <= 0)
                    {
                        all.Add(new Try { Place = place, At = at, Cost = cost });
                        continue;
                    }

                    for (int side = 0; side < Beside.Length; side++)
                    {
                        // the middle of the two lines of its name
                        Vector2 name = at + Beside[side] * (side is 1 or 2 ? r + body.Name + 12 * px : body.Height + 30 * px), half = new Vector2(body.Name, lines);
                        float said = cost + (side == 0 ? 0 : side == 3 ? 1 : 1.5f);
                        if (Runs(at, end, name, half)) said += 20;
                        foreach (Rect c in clear)
                            if (Over(c, name, half)) said += 30;
                        foreach (Rect c in words)
                            if (Over(c, name, half)) said += 30;
                        for (int p = 1; p < line.Count; p++)
                        {
                            if (!Runs(line[p - 1], line[p], name, half + new Vector2(8, 12) * px)) continue;
                            said += 26;
                            break;
                        }

                        if (name.x < half.x || name.x > wide - half.x || name.y < 0.14f * high || name.y + half.y > (keep.yMax + 0.015f) * high) said += 30;
                        place.Side = side;
                        all.Add(new Try { Place = place, At = at, Name = name, Cost = said });
                    }
                }

                all.Sort((x, y) => x.Cost.CompareTo(y.Cost));
                tries[b] = new Try[Mathf.Min(all.Count, Tries)];
                all.CopyTo(0, tries[b], 0, tries[b].Length);
            }

            bool Over(Rect c, Vector2 name, Vector2 half) =>
                name.x + half.x > c.xMin * wide && name.x - half.x < c.xMax * wide && name.y + half.y > c.yMin * high && name.y - half.y < c.yMax * high;

            // the name of a and what b puts in its way: b's line, b's icon
            float Covers(int a, in Try name, int b, in Try other)
            {
                Vector2 half = new Vector2(bodies[a].Name, lines);
                float cost = Runs(other.At, ends[b], name.Name, half) ? 26 : 0;
                float dx = Mathf.Max(Mathf.Abs(other.At.x - name.Name.x) - half.x, 0), dy = Mathf.Max(Mathf.Abs(other.At.y - name.Name.y) - half.y, 0), room = bodies[b].Radius + 9 * px;
                float near = dx * dx + dy * dy;
                return near < room * room ? cost + 28 - 14 * Mathf.Sqrt(near) / room : cost;
            }

            float Pair(int a, in Try here, int b, in Try there)
            {
                // the larger ones stand nearer the beginning
                float cost = (bodies[a].Size - bodies[b].Size) * (here.Place.Size - there.Place.Size) < 0 ? 7 : 0, ra = bodies[a].Radius, rb = bodies[b].Radius;
                float wants = ra + rb + 26 * px, airy = ra + rb + 80 * px, apart = (here.At - there.At).magnitude;
                if (apart < airy) cost += 6 * (1 - apart / airy);
                if (apart < wants) cost += 30 + 40 * (1 - apart / wants);
                if (Cross(here.At, ends[a], there.At, ends[b])) cost += 18;
                if (FromSegment(here.At, there.At, ends[b]) < ra + 14 * px) cost += 26;
                if (FromSegment(there.At, here.At, ends[a]) < rb + 14 * px) cost += 26;
                if (bodies[a].Name > 0) cost += Covers(a, here, b, there);
                if (bodies[b].Name > 0) cost += Covers(b, there, a, here);
                if (bodies[a].Name > 0 && bodies[b].Name > 0 && Mathf.Abs(here.Name.x - there.Name.x) < bodies[a].Name + bodies[b].Name + 10 * px &&
                    Mathf.Abs(here.Name.y - there.Name.y) < 2 * lines) cost += 24;
                return cost;
            }

            float cheapest = float.MaxValue;
            int[] way = new int[n];
            System.Random chance = new System.Random(Seed);
            for (int beginning = 0; beginning < Beginnings; beginning++)
            {
                // (the first time each at its own best place)
                for (int b = 0; b < n; b++) way[b] = beginning == 0 || tries[b].Length == 0 ? 0 : chance.Next(tries[b].Length / 2 + 1);
                for (int round = 0; round < Rounds; round++)
                {
                    bool better = false;
                    for (int b = 0; b < n; b++)
                    {
                        float least = float.MaxValue;
                        int place = way[b];
                        for (int i = 0; i < tries[b].Length && tries[b][i].Cost < least; i++)
                        {
                            float cost = tries[b][i].Cost;
                            for (int o = 0; o < n && cost < least; o++)
                                if (o != b && tries[o].Length > 0) cost += Pair(b, tries[b][i], o, tries[o][way[o]]);
                            if (cost >= least) continue;
                            least = cost;
                            place = i;
                        }

                        better |= place != way[b];
                        way[b] = place;
                    }

                    if (!better) break;
                }

                float whole = 0;
                for (int b = 0; b < n; b++)
                {
                    if (tries[b].Length == 0) continue;
                    whole += tries[b][way[b]].Cost;
                    for (int o = 0; o < b; o++)
                        if (tries[o].Length > 0) whole += Pair(b, tries[b][way[b]], o, tries[o][way[o]]);
                }

                if (whole >= cheapest) continue;
                cheapest = whole;
                for (int b = 0; b < n; b++) into[b] = tries[b].Length == 0 ? default : tries[b][way[b]].Place;
            }
        }

        /// <summary>A piece of a line runs through a box (its middle, half its breadth and height).</summary>
        static bool Runs(Vector2 a, Vector2 b, Vector2 middle, Vector2 half)
        {
            Vector2 d = 0.5f * (b - a), m = 0.5f * (a + b) - middle;
            float x = Mathf.Abs(d.x), y = Mathf.Abs(d.y);
            return Mathf.Abs(m.x) <= half.x + x && Mathf.Abs(m.y) <= half.y + y && Mathf.Abs(m.x * d.y - m.y * d.x) <= half.x * y + half.y * x;
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        /// <summary>How far a point is from a piece of a line.</summary>
        public static float FromSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-3f));
            return (p - a - ab * t).magnitude;
        }
    }
}
