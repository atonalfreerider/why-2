using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Which blade of space a look into the picture falls on, and where. The blades exist only on the graphics card (Why/SpaceBlade places them), so
    /// the look goes along its ray and asks the law which of their shells passes there, and whether the blade reaches that far; what hides what is
    /// then the same as on the screen. The path is taken from the shaders' own numbers (<see cref="GraphWarp.Push"/>). Main thread; allocates nothing.
    /// </summary>
    public sealed class SpaceSight
    {
        /// <summary>A blade a look can meet: its size.</summary>
        public struct Wall
        {
            public double Size;
        }

        /// <summary>Where a look met a blade.</summary>
        public struct Hit
        {
            /// <summary>Which of the blades, and where on it: clock arc, distance from our line (data units), units of the path from the focus, angle
            /// down from the rim (radians), e-folds since it left our line.</summary>
            public int Shell;

            public float U, Rho, Path, Angle, Swing;
            public Vector3 World;

            /// <summary>How much of the blade is there: 1 all, 0 it has faded.</summary>
            public float There;

            /// <summary>Room on screen (px at 1080p) down one facet.</summary>
            public float FacetPx;
        }

        // the shader's own numbers (Why/SpaceBlade takes them from here)
        /// <summary>E-folds after which a shell grows dim, is gone; dimming an e-fold.</summary>
        public static readonly Vector3 Ends = new Vector3(4.6f, 5.6f, 0.06f);

        /// <summary>The fade before the human branch: world units, more a unit further out.</summary>
        public static readonly Vector2 Fade = new Vector2(0.35f, 0.6f);

        /// <summary>While the graph grows the farther out a shell has swung, the later: units of the path a data unit (WHY_SPACE_LATE).</summary>
        public const float Late = 0.3f;

        const int MostSteps = 110;

        /// <summary>A step along the look, as a share of the distance from our line.</summary>
        const float Step = 0.07f;

        static readonly int WarpA = Shader.PropertyToID("_WhyWarpA"), WarpC = Shader.PropertyToID("_WhyWarpC"), JunctionId = Shader.PropertyToID("_WhyJ"),
            BaseB = Shader.PropertyToID("_WhyBaseB"), BackId = Shader.PropertyToID("_WhyBack");

        readonly Wall[] walls;
        readonly float[] open;
        readonly double[] bornBefore, bornHere;
        readonly float[] paths = new float[SpaceLaw.Arcs];
        readonly double[] expansions = new double[SpaceLaw.Arcs];
        int version = -1;
        double junction, bend, back, reach;
        Vector2d pivot, tangent, normal;
        Vector2 branch, branchOut;

        /// <summary>E-folds after which a blade ends now (the shader's _Ends).</summary>
        public float Reaching = BladeForm.EndsOnClock;

        /// <summary>How far the facets have run on from where they would rest, in facets (the shader's frac of _Cells.w).</summary>
        public float Run;

        /// <summary>The blades a look passes close by without meeting their shell, one bit each.</summary>
        ulong nearby;

        struct Vector2d
        {
            public double X, Z;

            public Vector2d(double x, double z)
            {
                X = x;
                Z = z;
            }
        }

        /// <param name="blades">From the smallest to the largest.</param>
        /// <param name="peeled">How far each has peeled off our line (0 to 1); the layer keeps it up to date.</param>
        public SpaceSight(IReadOnlyList<Wall> blades, float[] peeled)
        {
            walls = new Wall[blades.Count];
            for (int i = 0; i < walls.Length; i++) walls[i] = blades[i];
            open = peeled;
            bornBefore = new double[walls.Length];
            bornHere = new double[walls.Length];
        }

        /// <summary>Takes over the path and the law as this frame has them.</summary>
        void Refresh()
        {
            back = Shader.GetGlobalFloat(BackId);
            if (version == SpaceLaw.Version) return;
            version = SpaceLaw.Version;
            Vector4 c = Shader.GetGlobalVector(WarpC), j = Shader.GetGlobalVector(JunctionId);
            junction = c.w;
            bend = Shader.GetGlobalVector(BaseB).z;
            pivot = new Vector2d(j.x, j.y);
            tangent = new Vector2d(j.z, j.w);
            normal = new Vector2d(-j.w, j.z);
            reach = SpaceLaw.Now.Reach * GraphWarp.Current.RhoScale;
            for (int i = 0; i < SpaceLaw.Arcs; i++)
            {
                double u = SpaceLaw.Now.TableArc(i);
                paths[i] = (float)SpaceLaw.Now.PathAt(u);
                expansions[i] = MatterLayout.Log10Expansion(u);
            }

            Vector3 end = GraphWarp.ToWorld(MatterLayout.EndArc, GraphStyle.MatterY, 0), outward = GraphWarp.NormalAt(MatterLayout.EndArc, GraphWarp.Current);
            branch = new Vector2(end.x, end.z);
            branchOut = new Vector2(outward.x, outward.z);
            for (int k = 0; k < walls.Length; k++) bornHere[k] = bornBefore[k] = SpaceLaw.Now.Born(walls[k].Size);
        }

        /// <summary>Back from a place to the path: how far along it (units from the focus), and how far beside it, outward.</summary>
        void Beside(Vector3 at, out double along, out double outward)
        {
            double x = at.x - pivot.X, z = at.z - pivot.Z, ahead = x * tangent.X + z * tangent.Z, side = x * normal.X + z * normal.Z, fromCentre = side + bend;
            if (ahead >= 0 && fromCentre >= 0)
            {
                along = junction + ahead;
                outward = side;
                return;
            }

            double angle = Math.Atan2(ahead, fromCentre);
            if (angle > 0) angle -= 2 * Math.PI;
            along = junction + bend * angle;
            outward = Math.Sqrt(ahead * ahead + fromCentre * fromCentre) - bend;
        }

        /// <summary>Where a point along the path falls in the law's table: a place between two of its steps. False off its ends.</summary>
        bool Find(double along, out int step, out double part)
        {
            step = 0;
            part = 0;
            if (along < paths[0] || along > paths[SpaceLaw.Arcs - 1]) return false;
            int a = 0, b = SpaceLaw.Arcs - 1;
            while (b - a > 1)
            {
                int m = (a + b) >> 1;
                if (paths[m] <= along) a = m;
                else b = m;
            }

            step = a;
            part = (along - paths[a]) / Math.Max(paths[a + 1] - paths[a], 1e-9);
            return true;
        }

        /// <summary>At a point of the look: the growth at which the shell that passes there left our line. False where there is none: over the red tier's plane,
        /// beside the path's ends.</summary>
        bool Level(Vector3 at, out double level, out int step, out double part, out double rho, out double outward)
        {
            Beside(at, out double along, out outward);
            level = rho = 0;
            if (!Find(along, out step, out part)) return false;
            rho = Math.Sqrt(outward * outward + (double)at.y * at.y);
            level = SpaceLaw.Now.TableGrowth(step + part) - Math.Log(1 + rho / reach);
            return true;
        }

        /// <summary>Where a look meets the red tier's plane: the clock arc and how far from our line (data units). False off the path's ends.</summary>
        public bool Plane(Camera cam, Vector2 screen, out float u, out float rho)
        {
            u = rho = 0;
            if (cam == null) return false;
            Refresh();
            Ray ray = cam.ScreenPointToRay(screen);
            if (ray.direction.y > -1e-4f) return false;
            Beside(ray.GetPoint(-ray.origin.y / ray.direction.y), out double along, out double outward);
            if (!Find(along, out int step, out double part)) return false;
            u = Mathf.Lerp(SpaceLaw.Now.TableArc(step), SpaceLaw.Now.TableArc(step + 1), (float)part);
            rho = (float)(outward / Math.Max(GraphWarp.Current.RhoScale, 1e-6f));
            return true;
        }

        double BornHere(int wall, int step, double part) => walls[wall].Size <= SpaceLaw.Bound
            ? bornHere[wall]
            : SpaceLaw.Now.Born(SpaceLaw.Grown(walls[wall].Size, expansions[step] + (expansions[step + 1] - expansions[step]) * part));

        /// <summary>The first blade a look falls on, as the screen shows it. <paramref name="cam"/> tells how much room a facet has there.</summary>
        public bool Look(Camera cam, Vector2 screen, out Hit hit)
        {
            hit = default;
            if (cam == null || SpaceLaw.Version == 0) return false;
            Refresh();
            Ray ray = cam.ScreenPointToRay(screen);
            nearby = 0;
            bool found = March(cam, ray, out hit);
            return nearby == 0 ? found : AtEdges(cam, ray, found, ref hit);
        }

        /// <summary>Follows a look through the law's shells to the first that carries a blade there.</summary>
        bool March(Camera cam, Ray ray, out Hit hit)
        {
            hit = default;
            Vector3 from = ray.origin, way = ray.direction;
            float t = cam.nearClipPlane;
            if (from.y > 0)
            {
                if (way.y > -1e-4f) return false;
                t = Mathf.Max(t, -from.y / way.y);
            }

            bool had = Level(from + way * t, out double level, out int step, out double part, out double rho, out double outward);
            if (had)
                for (int k = 0; k < walls.Length; k++)
                {
                    if (walls[k].Size > SpaceLaw.Bound) bornBefore[k] = BornHere(k, step, part);
                    // the lip lies just under the plane, outside the rim: the look may fall on it and never cross the law's shell
                    double beyond = level - bornBefore[k];
                    if (beyond > -0.12 && beyond < 0.02) nearby |= 1UL << k;
                }
            for (int i = 0; i < MostSteps; i++)
            {
                float next = t + Mathf.Max(Step * (float)(rho + reach), 1e-3f * t);
                Vector3 at = from + way * next;
                bool has = Level(at, out double levelNext, out int stepNext, out double partNext, out double rhoNext, out double outwardNext);
                if (has)
                {
                    for (int k = 0; k < walls.Length; k++)
                        if (walls[k].Size > SpaceLaw.Bound) bornHere[k] = BornHere(k, stepNext, partNext);
                    if (had && Between(cam, ray, t, next, level, levelNext, out hit)) return true;
                    for (int k = 0; k < walls.Length; k++)
                        if (walls[k].Size > SpaceLaw.Bound) bornBefore[k] = bornHere[k];
                }

                // past the foot of every blade there is nothing more to meet
                if (has && Math.Atan2(-at.y, outwardNext) > BladeForm.RootAngle + 0.15 && way.y < 0) return false;
                had = has;
                level = levelNext;
                rho = has ? rhoNext : rho * 1.02 + 0.02;
                t = next;
            }

            return false;
        }

        /// <summary>The nearest blade that passes between two points of a look and can be seen there.</summary>
        bool Between(Camera cam, Ray ray, float a, float b, double levelA, double levelB, out Hit hit)
        {
            hit = default;
            double after = -1;
            while (true)
            {
                int wall = -1;
                double nearest = 2;
                for (int k = 0; k < walls.Length; k++)
                {
                    double before = levelA - bornBefore[k], here = levelB - bornHere[k];
                    if (before > 0 == here > 0) continue;
                    double share = before / (before - here);
                    if (share <= after || share >= nearest) continue;
                    nearest = share;
                    wall = k;
                }

                if (wall < 0) return false;
                if (Meet(cam, ray, a, b, wall, levelA - bornBefore[wall] > 0, out hit)) return true;
                after = nearest;
            }
        }

        bool Meet(Camera cam, Ray ray, float a, float b, int wall, bool above, out Hit hit)
        {
            hit = default;
            int step = 0;
            double part = 0, rho = 0, outward = 0;
            Vector3 at = default;
            for (int i = 0; i < 14; i++)
            {
                float m = 0.5f * (a + b);
                at = ray.GetPoint(m);
                if (!Level(at, out double level, out step, out part, out rho, out outward)) return false;
                if (level - BornHere(wall, step, part) > 0 == above) a = m;
                else b = m;
            }

            hit = Fill(wall, at, step, part, rho, outward);

            // is the blade there: between its rim and its foot, and not beyond where it has peeled to
            float down = BladeForm.Reaches(hit.Swing) * open[wall];
            if (open[wall] <= 0.001f) return false;
            float row = Mathf.Clamp01(hit.Angle / Mathf.Max(down, 1e-3f));
            BladeForm.Stretch(SpaceLaw.Now, walls[wall].Size, Reaching, out double from, out double full);
            double grown = SpaceLaw.Now.TableGrowth(step + part), to = from + Math.Max(full - from, 0) * open[wall], end = Math.Max(to - BladeForm.RakeAtTip * BladeForm.Rake * row, from);
            if (hit.Angle < -0.005f || hit.Angle > down || grown < from || grown > end)
            {
                // just off the law's shell the drawn facets may still be there: their sides are straight and their lip stands out
                if (hit.Angle > -0.06f && hit.Angle < 1.1f * down + 0.05f && grown > from - 0.4 && grown < end + 0.4) nearby |= 1UL << wall;
                return false;
            }

            hit.There = There(cam, hit);
            if (hit.There < 0.2f) return false;
            Facets(cam, wall, Screen(cam, hit.World), out _, out float room);
            hit.FacetPx = room;
            return true;
        }

        /// <summary>At the edges the drawn facets have the last word: the nearest of those the look falls on, against what the march found.</summary>
        bool AtEdges(Camera cam, Ray ray, bool found, ref Hit hit)
        {
            Vector3 forward = cam.transform.forward;
            float start = Vector3.Dot(ray.origin - cam.transform.position, forward), ahead = Vector3.Dot(ray.direction, forward);
            float nearest = found ? Vector3.Dot(hit.World - cam.transform.position, forward) : float.MaxValue;
            Vector2 at = cam.WorldToScreenPoint(ray.GetPoint(10));
            for (int k = 0; k < walls.Length; k++)
            {
                if ((nearby & 1UL << k) == 0 || found && k == hit.Shell || open[k] <= 0.001f) continue;
                if (!Facets(cam, k, at, out float depth, out float room) || depth >= nearest) continue;
                Vector3 world = ray.GetPoint((depth - start) / Mathf.Max(ahead, 1e-3f));
                if (!Level(world, out _, out int step, out double part, out double rho, out double outward)) continue;
                Hit edge = Fill(k, world, step, part, rho, outward);
                edge.There = There(cam, edge);
                if (edge.There < 0.2f) continue;
                edge.FacetPx = room;
                hit = edge;
                nearest = depth;
                found = true;
            }

            return found;
        }

        Hit Fill(int wall, Vector3 at, int step, double part, double rho, double outward) => new Hit
        {
            Shell = wall, World = at, Angle = (float)Math.Atan2(-at.y, outward),
            U = Mathf.Lerp(SpaceLaw.Now.TableArc(step), SpaceLaw.Now.TableArc(step + 1), (float)part),
            Path = Mathf.Lerp(paths[step], paths[step + 1], (float)part),
            Rho = (float)(rho / Math.Max(GraphWarp.Current.RhoScale, 1e-6f)), Swing = (float)Math.Log(1 + rho / reach)
        };

        /// <summary>How much of a wall is left where the picture lets its shells fade (Why/SpaceShell's vertex stage).</summary>
        float There(Camera cam, in Hit h)
        {
            float sigma = GraphWarp.BasePath.Sigma(h.U, (float)DeepTime.YearsAgo(h.U));
            float there = GraphWarp.FocusFade(h.U, GraphWarp.Current) * Soft(0, 0.12f, h.Swing) * (1 - Soft(Ends.x, Ends.y, h.Swing)) * Mathf.Exp(-Ends.z * h.Swing);
            return there * BeforeBranch(cam.transform.position, h.World) * Soft(0, 0.25f, GraphWarp.BasePath.SigmaHandoff - sigma) * (1 - (float)back);
        }

        float BeforeBranch(Vector3 eye, Vector3 at)
        {
            Vector2 seen = new Vector2(at.x, at.z), from = new Vector2(eye.x, eye.z);
            if (at.y < 0 && eye.y > 1e-3f) seen = from + (seen - from) * (eye.y / (eye.y - at.y));
            Vector2 off = seen - branch;
            float outward = Vector2.Dot(off, branchOut), before = -Vector2.Dot(off, new Vector2(branchOut.y, -branchOut.x));
            return Mathf.Lerp(1, Soft(0, Fade.x + Fade.y * Mathf.Max(outward, 0), before), Soft(-2.2f, -1.2f, outward));
        }

        /// <summary>
        /// A corner of a blade in the world, as Why/SpaceBlade's Corner places it: <paramref name="along"/> facets from the root, row from the rim. The
        /// lip and the ridge stand out of the law's own shell and the foot lies behind, so how large a facet is shows only on these.
        /// </summary>
        Vector3 Corner(int wall, float along, int row)
        {
            SpaceLaw space = SpaceLaw.Now;
            double size = walls[wall].Size;
            BladeForm.Stretch(space, size, Reaching, out double from, out double full);
            double to = from + Math.Max(full - from, 0) * open[wall];
            float t = Mathf.Max(row, 0) / (float)BladeForm.Rows, x = Mathf.Max(along, 0);
            if (size > SpaceLaw.Bound) x = x * x / (x + 3) * 1.35f;
            double growth = from + x * BladeForm.FacetLong - BladeForm.Rake * t * Soft(0, 3, x);
            float u = (float)space.ArcAt(Math.Min(Math.Max(growth, from), Math.Max(to - BladeForm.RakeAtTip * BladeForm.Rake * t, from)));
            float swing = (float)space.Swing(u, size), rho = space.Rho(u, size), stands = Mathf.Clamp01(swing * 1.5f);
            float angle = BladeForm.Reaches(swing) * t * open[wall], lip = row < 0 ? BladeForm.Lip * stands : 0, out1 = 1 + lip + (row == 1 ? BladeForm.Ridge * stands : 0);
            Vector3 at = GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * out1 * Mathf.Cos(angle));
            at.y -= rho * GraphWarp.Current.RhoScale * (Mathf.Sin(angle) + lip * 0.35f);
            return at;
        }

        /// <summary>
        /// Lays a place on the screen on the drawn facets of a blade, lip and all. True where it falls on one: then the nearest such, how far off it is,
        /// and the room down it (px at 1080p): how far apart the shader finds two rows right there, seen from where the eye is. False where it passes beside them all: then the room of the nearest facet.
        /// </summary>
        bool Facets(Camera cam, int wall, Vector2 at, out float depth, out float room)
        {
            float found = 0, nearest = float.MaxValue, far = float.MaxValue;
            for (int row = -1; row < BladeForm.Rows; row++)
            {
                // the two rows of this band, each half a facet on from the one before it
                float top = ((row & 1) != 0 ? 0.5f : 0) - 1 + Run, foot = (((row + 1) & 1) != 0 ? 0.5f : 0) - 1 + Run;
                Vector3 a = cam.WorldToScreenPoint(Corner(wall, top, row)), c = cam.WorldToScreenPoint(Corner(wall, foot, row + 1));
                for (int k = 0; k < BladeForm.Along; k++)
                {
                    Vector3 b = cam.WorldToScreenPoint(Corner(wall, k + 1 + top, row)), d = cam.WorldToScreenPoint(Corner(wall, k + 1 + foot, row + 1));
                    bool odd = (row & 1) != 0;
                    Triangle(a, b, odd ? d : c);
                    Triangle(c, d, odd ? a : b);
                    a = b;
                    c = d;
                }
            }

            depth = far;
            room = found / Px(cam);
            return nearest <= 0;

            // one side along a row, and the corner on the other row
            void Triangle(Vector3 from, Vector3 to, Vector3 other)
            {
                if (from.z <= 0 || to.z <= 0 || other.z <= 0) return;
                Vector2 side = (Vector2)to - (Vector2)from, across = (Vector2)other - (Vector2)from, here = at - (Vector2)from;
                float area = side.x * across.y - side.y * across.x, length = side.magnitude;
                if (Mathf.Abs(area) < 1e-4f || length < 1e-4f) return;
                float v = (here.x * across.y - here.y * across.x) / area, w = (side.x * here.y - side.y * here.x) / area;
                bool inside = v >= 0 && w >= 0 && v + w <= 1;
                // what lies straight on the facet lies bent on the screen: evenly spread there is one over how far off a place is
                float near0 = 1 / from.z, toward1 = 1 / to.z - near0, toward2 = 1 / other.z - near0, over = near0 + v * toward1 + w * toward2;
                float off = inside ? 0 : (at - ((Vector2)from + (Vector2)to + (Vector2)other) / 3).magnitude, deep = 1 / Mathf.Max(over, 1e-6f);
                if (off > nearest || inside && nearest <= 0 && deep >= far) return;
                nearest = off;
                far = inside ? deep : float.MaxValue;
                found = Mathf.Abs(area) / length;
                if (!inside) return;
                // how fast the row changes from pixel to pixel right here, as the shader sees it
                Vector2 risesV = new Vector2(across.y, -across.x) / area, risesW = new Vector2(-side.y, side.x) / area;
                Vector2 rises = (risesW * over - w * (risesV * toward1 + risesW * toward2)) / (other.z * over * over);
                found = 1 / Mathf.Max(rises.magnitude, 1e-6f);
            }
        }

        /// <summary>A point of a blade in the world.</summary>
        public static Vector3 OnWall(float u, double size, float angle)
        {
            float rho = SpaceLaw.Now.Rho(u, size);
            Vector3 at = GraphWarp.ToWorld(u, GraphStyle.MatterY, rho * Mathf.Cos(angle));
            at.y -= rho * GraphWarp.Current.RhoScale * Mathf.Sin(angle);
            return at;
        }

        static Vector2 Screen(Camera cam, Vector3 world) => cam.WorldToScreenPoint(world);

        /// <summary>Pixels a pixel at 1080p.</summary>
        public static float Px(Camera cam) => Mathf.Max(1, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f);

        static float Soft(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
