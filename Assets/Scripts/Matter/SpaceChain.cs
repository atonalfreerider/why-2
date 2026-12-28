using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Where the icons of a view float: over the fan of the blades, at mid distance, each above the blade of its own size or close to it, well apart from one
    /// another, from our line, from words, and with lines to our own line that cross as little as they can. Places are tried one icon after the other, again
    /// and again, until none finds a better one.
    /// </summary>
    public static class SpaceChain
    {
        /// <summary>An icon to be placed: its size (log10 of the metres across), its radius on the screen (pixels), and the moment on our line its own line leads to.</summary>
        public struct Body
        {
            public double Size;
            public float Radius, ToU;
        }

        /// <summary>Where one was placed: above the blade of which size, how many e-folds from its root, how high over it (world units), and where the view's own
        /// camera sees it (pixels from the bottom left, depth).</summary>
        public struct Place
        {
            public double Size;
            public float S, High;
            public Vector3 Screen;
        }

        /// <summary>The fan ends, for the eye, so many e-folds before the blades do. Icons float between these shares of its depth.</summary>
        const double SeenShort = 0.35, From = 0.3, To = 0.7;

        /// <summary>How high an icon floats over its blade, in depths of the law.</summary>
        const double Above = 1.35;

        /// <summary>An icon may stand over a place that is so many powers of ten larger or smaller than itself.</summary>
        const double Aside = 5;

        const int Outward = 9, Along = 21, Rounds = 12;

        /// <summary>The room a name takes beside its icon (pixels at 1080p).</summary>
        static readonly Vector2 NameRoom = new Vector2(190, 46);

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
            List<Vector2> line = new List<Vector2>(200);
            for (int i = 0; i <= 160; i++)
            {
                Vector3 s = Project(GraphWarp.OnPath(law.TableFrom + (law.TableTo - law.TableFrom) * i / 160.0, 0, GraphStyle.MatterY, warp), pose, wide, high);
                if (s.z > 0) line.Add(s);
            }

            return line;
        }

        /// <summary>Where an icon placed so stands in the world.</summary>
        public static Vector3 At(SpaceLaw law, double size, double s, float high) =>
            GraphWarp.OnPath(law.Along(size, s), law.Outward(s), GraphStyle.MatterY + high);

        /// <summary>
        /// Places the icons. <paramref name="keep"/> is the part of the screen they may stand in (shares, from the bottom left), <paramref name="clear"/> the parts of
        /// it that words and panels have, <paramref name="words"/> what no line runs through (the same). One whose blade is not in the picture gets no place (its depth stays 0).
        /// </summary>
        public static void Solve(IReadOnlyList<Body> bodies, SpaceLaw law, in WarpState warp, in CameraPose pose, float wide, float high, Rect keep, IReadOnlyList<Rect> clear, IReadOnlyList<Rect> words, Place[] into)
        {
            float px = high / 1080f;
            int n = bodies.Count;
            List<Vector2> line = Line(law, warp, pose, wide, high);
            List<Place>[] places = new List<Place>[n];
            List<float>[] alone = new List<float>[n];
            Vector2[] ends = new Vector2[n];
            int[] chosen = new int[n];
            double depth = law.Outward(law.Ends - SeenShort), from = law.After(From * depth), to = law.After(To * depth);
            float up = (float)(Above * law.Depth);
            for (int b = 0; b < n; b++)
            {
                Body body = bodies[b];
                places[b] = new List<Place>(Outward * Along);
                alone[b] = new List<float>(Outward * Along);
                chosen[b] = -1;
                ends[b] = Project(GraphWarp.ToWorld(body.ToU, GraphStyle.MatterY, 0, warp), pose, wide, high);
                float r = body.Radius, least = float.MaxValue;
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
                    {
                        Vector2 a = new Vector2(c.xMin * wide, c.yMin * high), z = new Vector2(c.xMax * wide, c.yMax * high);
                        if (Cross(at, ends[b], a, z) || Cross(at, ends[b], new Vector2(a.x, z.y), new Vector2(z.x, a.y))) cost += 24;
                    }

                    // off our own line, where the dates are, and with a line of its own long enough to be seen
                    float near = float.MaxValue;
                    foreach (Vector2 p in line) near = Mathf.Min(near, (p - at).sqrMagnitude);
                    float room = r + 60 * px, free2 = Mathf.Sqrt(near);
                    if (free2 < room) cost += 40 * (1 - free2 / room) + 5;
                    // the shorter its line the better
                    cost += 3 * (at - ends[b]).magnitude / high;
                    places[b].Add(place);
                    alone[b].Add(cost);
                    if (cost >= least) continue;
                    least = cost;
                    chosen[b] = places[b].Count - 1;
                }
            }

            float Pair(int a, in Place place, int b, in Place other)
            {
                Vector2 at = place.Screen, there = other.Screen;
                // the larger ones stand nearer the beginning
                float cost = (bodies[a].Size - bodies[b].Size) * (place.Size - other.Size) < 0 ? 12 : 0, ra = bodies[a].Radius, rb = bodies[b].Radius;
                // the discs keep apart by the names under them
                Vector2 off = new Vector2(Mathf.Abs(at.x - there.x), Mathf.Abs(at.y - there.y));
                float wants = ra + rb + 26 * px, apart = (at - there).magnitude;
                if (apart < wants) cost += 30 + 40 * (1 - apart / wants);
                Vector2 name = new Vector2(Mathf.Max(ra + rb, NameRoom.x * px), ra + rb + NameRoom.y * px);
                if (off.x < name.x && off.y < name.y) cost += 14 * (1 - off.x / name.x) + 14 * (1 - off.y / name.y);
                if (Cross(at, ends[a], there, ends[b])) cost += 14;
                float through = FromSegment(at, there, ends[b]), over = FromSegment(there, at, ends[a]);
                if (through < ra + 14 * px) cost += 12;
                if (over < rb + 14 * px) cost += 12;
                return cost;
            }

            for (int round = 0; round < Rounds; round++)
            {
                bool better = false;
                for (int b = 0; b < n; b++)
                {
                    if (chosen[b] < 0) continue;
                    int best = chosen[b];
                    float least = float.MaxValue;
                    for (int i = 0; i < places[b].Count; i++)
                    {
                        float cost = alone[b][i];
                        for (int o = 0; o < n && cost < least; o++)
                            if (o != b && chosen[o] >= 0) cost += Pair(b, places[b][i], o, places[o][chosen[o]]);
                        if (cost >= least) continue;
                        least = cost;
                        best = i;
                    }

                    better |= best != chosen[b];
                    chosen[b] = best;
                }

                if (!better) break;
            }

            for (int b = 0; b < n; b++) into[b] = chosen[b] < 0 ? default : places[b][chosen[b]];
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
