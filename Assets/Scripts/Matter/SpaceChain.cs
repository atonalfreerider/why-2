using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Where the icons of a view float: over the fan of the blades, at mid distance, each above the blade of its own size or close to it, well apart from one
    /// another, from our line, from words and from the drawing of the rules, and with lines to our own line that cross neither that nor one another, as far as that
    /// can be, each with its name on the side where that has room. They begin anywhere and move, one after the other, until none finds a better place; of many such
    /// beginnings the one that came out best is taken. One that the picture could do without and that finds no good place is left out. It takes some tenths
    /// of a second: off the main thread.
    /// </summary>
    public static class SpaceChain
    {
        /// <summary>
        /// An icon to be placed: its size (log10 of the metres across), the moment on our line its own line leads to, the radius of the room it wants on the screen
        /// (pixels), half its height there, half the breadth of its name (0: it has none in this view), and how far to both sides the moon rides that goes round it, with
        /// the radius of that (0: it has none). One that is <see cref="Needed"/> always gets a place.
        /// </summary>
        public struct Body
        {
            public double Size;
            public float ToU, Radius, Height, Name, Ride, Moon;
            public bool Needed;
        }

        /// <summary>What a picture leaves the icons (all in pixels from the bottom left): how large it is and how large its words are, the part of it they may stand
        /// in, what others have of that, the words no line runs through, the areas no icon stands in, and the ways of other lines: from the rules to the Big Bang, and of a world
        /// that falls to us.</summary>
        public sealed class Room
        {
            public float Wide, High, Ui = 1;
            public Rect Keep;
            public readonly List<Rect> Clear = new List<Rect>(), Words = new List<Rect>();
            public readonly List<Vector2[]> Areas = new List<Vector2[]>(), Ways = new List<Vector2[]>();

            /// <summary>A part of the screen, given in shares of it.</summary>
            public Rect Part(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0 * Wide, y0 * High, x1 * Wide, y1 * High);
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

        const int Outward = 9, Along = 21;

        /// <summary>From so many beginnings, always the same ones; and at most so many times they all move.</summary>
        const int Beginnings = 18, Rounds = 8, Seed = 7;

        /// <summary>So many places of an icon are tried, with the sides of its name.</summary>
        const int Tries = 340;

        /// <summary>What speaks against a place, in the same coin as all the rest: a disc or a line that lies on another icon, on the way from the rules to the Big Bang or on
        /// words; a line that crosses our own. An icon the picture can do without stays away when more than so much speaks against its best place.</summary>
        const float OnAnother = 70, OverOurs = 34, TooMuch = 45;

        /// <summary>A name this near (px at 1080p) to an icon that is not its own reads as that one's.</summary>
        const float Mistaken = 44;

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

        /// <summary>Places the icons in the room a view leaves them. One whose blade is not in the picture gets no place, nor one without a good one that is not needed (its
        /// depth stays 0).</summary>
        public static void Solve(IReadOnlyList<Body> bodies, SpaceLaw law, in WarpState warp, in CameraPose pose, Room room, Place[] into, CancellationToken stop = default)
        {
            float px = room.Ui, lines = 19 * px, wide = room.Wide, high = room.High;
            int n = bodies.Count;
            List<Vector2> line = Line(law, warp, pose, wide, high);
            Try[][] tries = new Try[n][];
            Vector2[] ends = new Vector2[n];
            for (int b = 0; b < n && !stop.IsCancellationRequested; b++)
            {
                ends[b] = Project(GraphWarp.ToWorld(bodies[b].ToU, GraphStyle.MatterY, 0, warp), pose, wide, high);
                tries[b] = Find(bodies[b], ends[b], law, warp, pose, room, line, lines);
            }

            int[] way = new int[n];
            while (!stop.IsCancellationRequested)
            {
                Settle(tries, way, stop);
                // the one the picture can best do without goes, and the others have its room
                int worst = -1;
                float most = TooMuch;
                for (int b = 0; b < n; b++)
                {
                    if (bodies[b].Needed || tries[b].Length == 0) continue;
                    float cost = Against(b, way);
                    if (cost <= most) continue;
                    most = cost;
                    worst = b;
                }

                if (worst < 0) break;
                tries[worst] = System.Array.Empty<Try>();
            }

            for (int b = 0; b < n; b++) into[b] = tries[b] == null || tries[b].Length == 0 ? default : tries[b][way[b]].Place;

            float Against(int b, int[] at)
            {
                float cost = tries[b][at[b]].Cost;
                for (int o = 0; o < n; o++)
                    if (o != b && tries[o].Length > 0) cost += Pair(b, tries[b][at[b]], o, tries[o][at[o]]);
                return cost;
            }

            void Settle(Try[][] all, int[] best, CancellationToken cancel)
            {
                float cheapest = float.MaxValue;
                int[] at = new int[n];
                System.Random chance = new System.Random(Seed);
                for (int beginning = 0; beginning < Beginnings && !cancel.IsCancellationRequested; beginning++)
                {
                    // (the first time each at its own best place)
                    for (int b = 0; b < n; b++) at[b] = beginning == 0 || all[b].Length == 0 ? 0 : chance.Next(all[b].Length / 2 + 1);
                    for (int round = 0; round < Rounds; round++)
                    {
                        bool better = false;
                        for (int b = 0; b < n; b++)
                        {
                            float least = float.MaxValue;
                            int place = at[b];
                            for (int i = 0; i < all[b].Length && all[b][i].Cost < least; i++)
                            {
                                float cost = all[b][i].Cost;
                                for (int o = 0; o < n && cost < least; o++)
                                    if (o != b && all[o].Length > 0) cost += Pair(b, all[b][i], o, all[o][at[o]]);
                                if (cost >= least) continue;
                                least = cost;
                                place = i;
                            }

                            better |= place != at[b];
                            at[b] = place;
                        }

                        if (!better) break;
                    }

                    float whole = 0;
                    for (int b = 0; b < n; b++)
                    {
                        if (all[b].Length == 0) continue;
                        whole += all[b][at[b]].Cost;
                        for (int o = 0; o < b; o++)
                            if (all[o].Length > 0) whole += Pair(b, all[b][at[b]], o, all[o][at[o]]);
                    }

                    if (whole >= cheapest) continue;
                    cheapest = whole;
                    at.CopyTo(best, 0);
                }
            }

            // the name of a and what b puts in its way: b's line, b's icon; and near b's icon it reads as the name of that
            float Covers(int a, in Try name, int b, in Try other)
            {
                Vector2 half = new Vector2(bodies[a].Name, lines);
                float cost = Runs(other.At, ends[b], name.Name, half) ? 30 : 0, near = Apart(bodies[b], other.At, name.Name, half);
                return near < 9 * px ? cost + 40 : cost + 26 * Mathf.Clamp01(1 - (near / px - 9) / (Mistaken - 9));
            }

            float Pair(int a, in Try here, int b, in Try there)
            {
                // the larger ones stand nearer the beginning
                float cost = (bodies[a].Size - bodies[b].Size) * (here.Place.Size - there.Place.Size) < 0 ? 7 : 0, ra = bodies[a].Radius, rb = bodies[b].Radius;
                float wants = ra + rb + 26 * px, airy = ra + rb + 80 * px, apart = (here.At - there.At).magnitude;
                if (apart < airy) cost += 6 * (1 - apart / airy);
                if (apart < wants) cost += 30 + 40 * (1 - apart / wants);
                if (Cross(here.At, ends[a], there.At, ends[b])) cost += 22;
                if (Through(bodies[a], here.At, there.At, ends[b], 12 * px)) cost += OnAnother;
                if (Through(bodies[b], there.At, here.At, ends[a], 12 * px)) cost += OnAnother;
                if (bodies[a].Name > 0) cost += Covers(a, here, b, there);
                if (bodies[b].Name > 0) cost += Covers(b, there, a, here);
                if (bodies[a].Name > 0 && bodies[b].Name > 0 && Mathf.Abs(here.Name.x - there.Name.x) < bodies[a].Name + bodies[b].Name + 10 * px &&
                    Mathf.Abs(here.Name.y - there.Name.y) < 2 * lines) cost += 30;
                return cost;
            }
        }

        /// <summary>The places one icon may have, the best first, by what speaks against each whatever the others do.</summary>
        static Try[] Find(in Body body, Vector2 end, SpaceLaw law, in WarpState warp, in CameraPose pose, Room room, List<Vector2> line, float lines)
        {
            float px = room.Ui, r = body.Radius, wide = room.Wide, high = room.High;
            Rect keep = room.Keep;
            double depth = law.Outward(law.Ends - SeenShort), from = law.After(From * depth), to = law.After(To * depth);
            float up = (float)(Above * law.Depth);
            List<Try> all = new List<Try>(Outward * Along * Beside.Length);
            for (int i = 0; i < Outward; i++)
            for (int k = 0; k < Along; k++)
            {
                double s = from + (to - from) * i / (Outward - 1.0), aside = Aside * (2.0 * k / (Along - 1) - 1);
                Place place = new Place { Size = body.Size + aside, S = (float)s, High = up };
                place.Screen = Project(GraphWarp.OnPath(law.Along(place.Size, s), law.Outward(s), GraphStyle.MatterY + up, warp), pose, wide, high);
                Vector2 at = place.Screen;
                if (place.Screen.z <= 0 || !keep.Contains(at)) continue;
                // over its own blade, in the middle of the fan
                float cost = 0.7f * (float)(aside * aside) + 2 * Mathf.Abs(2f * i / (Outward - 1) - 1);
                float side_ = Mathf.Max(1.2f * r, body.Ride + body.Moon);
                float outside = Mathf.Max(0, keep.xMin - (at.x - side_)) + Mathf.Max(0, at.x + side_ - keep.xMax) + Mathf.Max(0, keep.yMin - (at.y - r)) + Mathf.Max(0, at.y + r - keep.yMax);
                if (outside > 0) cost += 30 + 200 * outside / r;
                foreach (Rect c in room.Clear)
                {
                    float free = Apart(body, at, c.center, 0.5f * c.size);
                    if (free < 0) cost += OnAnother - 30 * free / r;
                    if (Runs(at, end, c.center, 0.5f * c.size)) cost += OnAnother;
                }

                foreach (Vector2[] area in room.Areas)
                    if (Within(area, at)) cost += OnAnother;

                // neither it nor its line lies on words
                foreach (Rect c in room.Words)
                {
                    if (Runs(at, end, c.center, 0.5f * c.size)) cost += 50;
                    if (Apart(body, at, c.center, 0.5f * c.size) < 4 * px) cost += OnAnother;
                }

                // off our own line, where the dates are, and with a line of its own long enough to be seen
                float near = float.MaxValue;
                foreach (Vector2 p in line) near = Mathf.Min(near, (p - at).sqrMagnitude);
                float wants = r + 60 * px, has = Mathf.Sqrt(near);
                if (has < wants) cost += 40 * (1 - has / wants) + 5;
                // the shorter its line the better
                Vector2 toward = end - at;
                float far = toward.magnitude;
                cost += 12 * far / high;
                // its line comes to ours from outside and does not cross it before (its last bit lies on it)
                Vector2 last = at + toward * Mathf.Max(0, 1 - 25 * px / Mathf.Max(far, 1));
                int crossings = 0;
                for (int p = 1; p < line.Count; p++)
                    if (Cross(at, last, line[p - 1], line[p])) crossings++;
                cost += OverOurs * Mathf.Min(crossings, 2);
                foreach (Vector2[] way in room.Ways)
                {
                    bool meets = false, crosses = false;
                    for (int p = 1; p < way.Length; p++)
                    {
                        meets |= Through(body, at, way[p - 1], way[p], 10 * px);
                        crosses |= Cross(at, last, way[p - 1], way[p]);
                    }

                    cost += (meets ? OnAnother : 0) + (crosses ? 24 : 0);
                }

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
                    if (Runs(at, end, name, half)) said += 24;
                    if (side is 1 or 2 && body.Ride > 0) said += 30; // (there its moon comes by)
                    foreach (Rect c in room.Clear)
                        if (Over(c, name, half)) said += 40;
                    foreach (Rect c in room.Words)
                        if (Over(c, name, half)) said += 40;
                    if (On(line, name, half + new Vector2(8, 12) * px)) said += 34;
                    foreach (Vector2[] way in room.Ways)
                        if (On(way, name, half + new Vector2(8, 6) * px)) said += 60;
                    if (name.x < half.x + 8 * px || name.x > wide - half.x - 8 * px || name.y < 0.14f * high || name.y + half.y > keep.yMax + 0.015f * high) said += 40;
                    place.Side = side;
                    all.Add(new Try { Place = place, At = at, Name = name, Cost = said });
                }
            }

            all.Sort((x, y) => x.Cost.CompareTo(y.Cost));
            if (all.Count > Tries) all.RemoveRange(Tries, all.Count - Tries);
            return all.ToArray();
        }

        public static void Dump(string view, IReadOnlyList<Body> bodies, string[] called, SpaceLaw law, in WarpState warp, in CameraPose pose, Room room) // TEMP
        {
            System.Text.StringBuilder t = new System.Text.StringBuilder();
            string N(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            string P(Vector2 v) => "[" + N(v.x) + "," + N(v.y) + "]";
            string R(Rect r) => "[" + N(r.xMin) + "," + N(r.yMin) + "," + N(r.xMax) + "," + N(r.yMax) + "]";
            t.Append("{\"view\":\"" + view + "\",\"wide\":" + N(room.Wide) + ",\"high\":" + N(room.High) + ",\"ui\":" + N(room.Ui) + ",\"keep\":" + R(room.Keep));
            t.Append(",\"clear\":[" + string.Join(",", room.Clear.ConvertAll(r => R(r))) + "],\"words\":[" + string.Join(",", room.Words.ConvertAll(r => R(r))) + "]");
            t.Append(",\"strand\":[" + (room.Ways.Count == 0 ? "" : string.Join(",", System.Array.ConvertAll(room.Ways[0], r => P(r)))) + "],\"areas\":[" + string.Join(",", room.Areas.ConvertAll(a => "[" + string.Join(",", System.Array.ConvertAll(a, q => P(q))) + "]")) + "]");
            t.Append(",\"line\":[" + string.Join(",", Line(law, warp, pose, room.Wide, room.High).ConvertAll(r => P(r))) + "],\"bodies\":[");
            double depth = law.Outward(law.Ends - SeenShort);
            float up = (float)(Above * law.Depth);
            for (int b = 0; b < bodies.Count; b++)
            {
                Body body = bodies[b];
                Vector2 end = Project(GraphWarp.ToWorld(body.ToU, GraphStyle.MatterY, 0, warp), pose, room.Wide, room.High);
                t.Append((b > 0 ? "," : "") + "{\"called\":\"" + called[b] + "\",\"size\":" + N((float)body.Size) + ",\"radius\":" + N(body.Radius) + ",\"height\":" + N(body.Height) + ",\"name\":" + N(body.Name) + ",\"ride\":" + N(body.Ride) +
                         ",\"moon\":" + N(body.Moon) + ",\"needed\":" + (body.Needed ? "1" : "0") + ",\"end\":" + P(end) + ",\"at\":[");
                bool first = true;
                for (int i = 0; i <= 16; i++)
                for (int k = 0; k < 33; k++)
                {
                    double share = 0.15 + 0.8 * i / 16.0, s = law.After(share * depth), aside = 8 * (2.0 * k / 32 - 1);
                    Vector3 at = Project(GraphWarp.OnPath(law.Along(body.Size + aside, s), law.Outward(s), GraphStyle.MatterY + up, warp), pose, room.Wide, room.High);
                    t.Append((first ? "" : ",") + "[" + N((float)share) + "," + N((float)aside) + "," + N(at.x) + "," + N(at.y) + "," + N(at.z) + "]");
                    first = false;
                }

                t.Append("]}");
            }

            t.Append("]}");
            System.IO.File.WriteAllText("/home/john/.cache/why2-forms/scratch/fin32/dump/" + view + "-" + room.Wide + "x" + room.High + ".json", t.ToString());
        }

        static bool Over(Rect c, Vector2 name, Vector2 half) => name.x + half.x > c.xMin && name.x - half.x < c.xMax && name.y + half.y > c.yMin && name.y - half.y < c.yMax;

        static bool On(IReadOnlyList<Vector2> line, Vector2 name, Vector2 half)
        {
            for (int p = 1; p < line.Count; p++)
                if (Runs(line[p - 1], line[p], name, half)) return true;
            return false;
        }

        /// <summary>How far a box (its middle, half its breadth and height) stays from an icon and from the way of its moon; below zero they meet.</summary>
        static float Apart(in Body body, Vector2 at, Vector2 middle, Vector2 half)
        {
            float dx = Mathf.Max(Mathf.Abs(at.x - middle.x) - half.x, 0), dy = Mathf.Max(Mathf.Abs(at.y - middle.y) - half.y, 0), free = Mathf.Sqrt(dx * dx + dy * dy) - body.Radius;
            if (body.Ride <= 0) return free;
            dx = Mathf.Max(Mathf.Abs(at.x - middle.x) - half.x - body.Ride, 0);
            return Mathf.Min(free, Mathf.Sqrt(dx * dx + dy * dy) - body.Moon);
        }

        /// <summary>A line comes this near to an icon, or to the way of its moon.</summary>
        static bool Through(in Body body, Vector2 at, Vector2 a, Vector2 b, float room) =>
            FromSegment(at, a, b) < body.Radius + room || body.Ride > 0 && Runs(a, b, at, new Vector2(body.Ride + body.Moon + room, body.Moon + room));

        /// <summary>A place lies in an area (its corners one after another).</summary>
        static bool Within(Vector2[] area, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = area.Length - 1; i < area.Length; j = i++)
                if (area[i].y > p.y != area[j].y > p.y && p.x < (area[j].x - area[i].x) * (p.y - area[i].y) / (area[j].y - area[i].y) + area[i].x) inside = !inside;
            return inside;
        }

        /// <summary>A piece of a line runs through a box (its middle, half its breadth and height).</summary>
        public static bool Runs(Vector2 a, Vector2 b, Vector2 middle, Vector2 half)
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
