using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Where the bodies of a view stand on their blades, so that they read as one way down the sizes: each on the rim of the blade of
    /// its own size (that is measured), at the time along it (which is the picture's choice) that leaves room between each and the next
    /// for the sign "this small spot, enlarged", keeps them off one another and off our line, and leads the eye on: to the right on a
    /// wide screen, downward on a tall one. A search over a few places on each rim, the best few ways kept at every step.
    /// </summary>
    public static class SpaceChain
    {
        /// <summary>A body to be placed: the size of its blade and its radius on the screen (pixels).</summary>
        public struct Body
        {
            public double Size;
            public float Radius;

            /// <summary>Our line may not run through it: better it is left out.</summary>
            public bool Clear;
        }

        /// <summary>Where one was placed: the arc (NaN where its blade is not in the picture), and where the view's own camera sees it (pixels from
        /// the bottom left, depth).</summary>
        public struct Place
        {
            public float U;
            public Vector3 Screen;
        }

        const int Candidates = 90, Kept = 120;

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
            double first = law.TableFrom, last = law.TableTo;
            for (int i = 0; i <= 160; i++)
            {
                float u = (float)law.ArcAt(first + (last - first) * i / 160.0);
                Vector3 s = Project(GraphWarp.ToWorld(u, GraphStyle.MatterY, 0, warp), pose, wide, high);
                if (s.z > 0) line.Add(s);
            }

            return line;
        }

        sealed class Way
        {
            public Way Before;
            public Place Here;
            public float Radius, Cost;
        }

        /// <summary>
        /// Places the bodies, the largest first. <paramref name="keep"/> is the part of the screen they may stand in (shares, from the
        /// bottom left), <paramref name="clear"/> the parts of it that words and panels have (the same). Where the blades stand as a wheel, the way
        /// down the sizes goes round <paramref name="hub"/> with the clock.
        /// </summary>
        public static void Solve(IReadOnlyList<Body> bodies, SpaceLaw law, in WarpState warp, in CameraPose pose, float wide, float high, float ends, Rect keep,
            IReadOnlyList<Rect> clear, Vector2? hub, Place[] into)
        {
            bool tall = high > wide;
            float px = high / 1080f;
            Vector2 onward = tall ? new Vector2(0.25f, -1).normalized : new Vector2(1, -0.3f).normalized;

            // nothing should lie on our own line, where the dates are
            List<Vector2> line = Line(law, warp, pose, wide, high);

            List<Way> ways = new List<Way> { null }, next = new List<Way>(Kept * Candidates);
            List<Place> places = new List<Place>(Candidates);
            List<float> alone = new List<float>(Candidates);
            List<int> placed = new List<int>(bodies.Count);
            for (int b = 0; b < bodies.Count; b++)
            {
                Body body = bodies[b];
                into[b] = new Place { U = float.NaN };
                places.Clear();
                alone.Clear();
                BladeForm.Stretch(law, body.Size, ends, out double from, out double full);
                float r = body.Radius;
                for (int i = 0; i < Candidates; i++)
                {
                    // past the narrow root, short of the tip
                    float along = i / (Candidates - 1f);
                    float u = (float)law.ArcAt(from + 0.45 + Mathf.Max((float)(full - from) - 0.55f, 0) * along);
                    Vector3 s = Project(GraphWarp.ToWorld(u, GraphStyle.MatterY, law.Rho(u, body.Size), warp), pose, wide, high);
                    // where its blade is not in the picture it has no place
                    if (s.z <= 0 || s.x < keep.xMin * wide || s.x > keep.xMax * wide || s.y < keep.yMin * high || s.y > keep.yMax * high) continue;
                    float cost = 0;
                    float outside = Mathf.Max(0, keep.xMin * wide - (s.x - 1.2f * r)) + Mathf.Max(0, s.x + 1.2f * r - keep.xMax * wide) +
                                    Mathf.Max(0, keep.yMin * high - (s.y - r - 40 * px)) + Mathf.Max(0, s.y + r - keep.yMax * high);
                    if (outside > 0) cost += 30 + 200 * outside / r;
                    foreach (Rect c in clear)
                    {
                        float dx = Mathf.Max(c.xMin * wide - s.x, 0, s.x - c.xMax * wide), dy = Mathf.Max(c.yMin * high - s.y, 0, s.y - c.yMax * high);
                        float free = Mathf.Sqrt(dx * dx + dy * dy) - r;
                        if (free < 0) cost += 20 - 30 * free / r;
                    }

                    float near = float.MaxValue;
                    foreach (Vector2 p in line) near = Mathf.Min(near, (p - (Vector2)s).sqrMagnitude);
                    near = Mathf.Sqrt(near);
                    if (body.Clear && near < 1.15f * r) continue;
                    if (near < 1.7f * r) cost += 34 * (1 - near / (1.7f * r));
                    places.Add(new Place { U = u, Screen = s });
                    alone.Add(cost);
                }

                if (places.Count == 0) continue;
                placed.Add(b);
                next.Clear();
                foreach (Way way in ways)
                {
                    for (int i = 0; i < places.Count; i++)
                    {
                        Vector2 at = places[i].Screen;
                        float cost = alone[i] + (way?.Cost ?? 0);
                        if (way != null)
                        {
                            Vector2 before = way.Here.Screen, step = at - before;
                            float length = step.magnitude, free = length - way.Radius - r;
                            // room for the wedge between the two: about as much again as the discs take
                            float want = Mathf.Max(0.95f * (way.Radius + r), 90 * px), off = (free - want) / want;
                            cost += 4 * off * off + (free < 24 * px ? 25 : 0);
                            Vector2 way2 = onward;
                            if (hub.HasValue)
                            {
                                Vector2 out1 = before - hub.Value;
                                way2 = new Vector2(out1.y, -out1.x).normalized;
                            }

                            // on round the wheel; else the eye goes on to the right (on a tall screen down), up and down as room asks
                            Vector2 dir = step / Mathf.Max(length, 1);
                            cost += hub.HasValue ? 7 * (1 - Vector2.Dot(dir, way2)) : 12 * Mathf.Max(0, 0.3f - (tall ? -dir.y : dir.x)) + 2 * (1 - Vector2.Dot(dir, way2));
                            // the wedge that comes to the body before and the one that leaves it keep apart
                            if (way.Before != null)
                            {
                                float open = Vector2.Angle((Vector2)way.Before.Here.Screen - before, step);
                                if (open < 75) cost += 24 * (1 - open / 75);
                            }

                            // none on another, and no wedge through a third
                            for (Way other = way.Before; other != null; other = other.Before)
                            {
                                float room = other.Radius + r + 20 * px, apart = (at - (Vector2)other.Here.Screen).magnitude;
                                if (apart < room) cost += 20 + 30 * (1 - apart / room);
                                if (FromSegment(other.Here.Screen, before, at) < other.Radius) cost += 12;
                                if (other.Before != null && Cross(before, at, other.Before.Here.Screen, other.Here.Screen)) cost += 25;
                                if (other.Before != null && FromSegment(at, other.Before.Here.Screen, other.Here.Screen) < r) cost += 12;
                            }
                        }

                        next.Add(new Way { Before = way, Here = places[i], Radius = r, Cost = cost });
                    }
                }

                next.Sort((a, b) => a.Cost.CompareTo(b.Cost));
                ways.Clear();
                for (int i = 0; i < next.Count && i < Kept; i++) ways.Add(next[i]);
            }

            Way best = ways[0];
            for (int i = placed.Count - 1; i >= 0 && best != null; i--, best = best.Before) into[placed[i]] = best.Here;
        }

        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        static float FromSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-3f));
            return (p - a - ab * t).magnitude;
        }
    }
}
