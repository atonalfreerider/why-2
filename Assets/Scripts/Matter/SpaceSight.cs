using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Which shell of space a look into the picture falls on, and where. The shells exist only on the graphics card (Why/SpaceShell places them), so
    /// the look goes along its ray and asks the law which of them passes there; what hides what is then the same as on the screen. The path is taken
    /// from the shaders' own numbers (<see cref="GraphWarp.Push"/>). Main thread; allocates nothing.
    /// </summary>
    public sealed class SpaceSight
    {
        /// <summary>A shell a look can meet: its size, bright or one between, and the light its material gives it.</summary>
        public struct Wall
        {
            public double Size;
            public bool Bright;
        }

        /// <summary>Where a look met a shell.</summary>
        public struct Hit
        {
            /// <summary>Which of the shells, and where on it: clock arc, distance from our line (data units), units of the path from the focus, angle
            /// down from the rim (radians), e-folds since it left our line.</summary>
            public int Shell;

            public float U, Rho, Path, Angle, Swing;
            public Vector3 World;

            /// <summary>How much of the wall is there: 1 all, 0 it has faded.</summary>
            public float There;

            /// <summary>Room on screen (px at 1080p) of a cell that has not split.</summary>
            public float CellPx;
        }

        // the shader's own numbers (Why/SpaceShell takes them from here)
        /// <summary>E-folds after which a shell grows dim, is gone; dimming an e-fold.</summary>
        public static readonly Vector3 Ends = new Vector3(4.6f, 5.6f, 0.06f);

        /// <summary>The fade before the human branch: world units, more a unit further out.</summary>
        public static readonly Vector2 Fade = new Vector2(0.35f, 0.6f);

        /// <summary>The wall goes dark from here to there (radians down from the rim).</summary>
        public const float DarkFrom = 0.45f, DarkTo = 1.05f;

        /// <summary>Room (px at 1080p) at which a shell between two bright ones begins to show, and is all there.</summary>
        public const float GapFrom = 50, GapTo = 150;

        /// <summary>While the graph grows the farther out a shell has swung, the later: units of the path a data unit (WHY_SPACE_LATE).</summary>
        public const float Late = 0.3f;

        const int MostSteps = 110;

        /// <summary>A step along the look, as a share of the distance from our line.</summary>
        const float Step = 0.07f;

        static readonly int WarpA = Shader.PropertyToID("_WhyWarpA"), WarpC = Shader.PropertyToID("_WhyWarpC"), JunctionId = Shader.PropertyToID("_WhyJ"),
            BaseB = Shader.PropertyToID("_WhyBaseB"), BackId = Shader.PropertyToID("_WhyBack");

        readonly Wall[] walls;
        readonly double[] bornBefore, bornHere;
        readonly float[] paths = new float[SpaceLaw.Arcs];
        readonly double[] expansions = new double[SpaceLaw.Arcs];
        int version = -1;
        double junction, bend, back, reach;
        Vector2d pivot, tangent, normal;
        Vector2 branch, branchOut;

        /// <summary>Lines running out and shells between are left away (Why/SpaceShell's _Quiet).</summary>
        public float Quiet;

        struct Vector2d
        {
            public double X, Z;

            public Vector2d(double x, double z)
            {
                X = x;
                Z = z;
            }
        }

        public SpaceSight(IReadOnlyList<Wall> shells)
        {
            walls = new Wall[shells.Count];
            for (int i = 0; i < walls.Length; i++) walls[i] = shells[i];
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

        /// <summary>The first shell a look falls on, as the screen shows it. <paramref name="cam"/> tells how much room a cell has there.</summary>
        public bool Look(Camera cam, Vector2 screen, out Hit hit)
        {
            hit = default;
            if (cam == null || SpaceLaw.Version == 0) return false;
            Refresh();
            Ray ray = cam.ScreenPointToRay(screen);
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
                    if (walls[k].Size > SpaceLaw.Bound) bornBefore[k] = BornHere(k, step, part);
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

                // past the foot of every wall there is nothing more to meet
                if (has && Math.Atan2(-at.y, outwardNext) > DarkTo + 0.35 && way.y < 0) return false;
                had = has;
                level = levelNext;
                rho = has ? rhoNext : rho * 1.02 + 0.02;
                t = next;
            }

            return false;
        }

        /// <summary>The nearest shell that passes between two points of a look and can be seen there.</summary>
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

            hit.Shell = wall;
            hit.World = at;
            hit.Angle = (float)Math.Atan2(-at.y, outward);
            if (hit.Angle > DarkTo - 0.1f) return false; // as good as black
            hit.U = Mathf.Lerp(SpaceLaw.Now.TableArc(step), SpaceLaw.Now.TableArc(step + 1), (float)part);
            hit.Path = Mathf.Lerp(paths[step], paths[step + 1], (float)part);
            hit.Rho = (float)(rho / Math.Max(GraphWarp.Current.RhoScale, 1e-6f));
            hit.Swing = (float)Math.Log(1 + rho / reach);
            hit.There = There(cam, hit);
            if (!walls[wall].Bright) hit.There *= Room(cam, hit.U, walls[wall].Size);
            if (hit.There < 0.2f) return false;
            hit.CellPx = Cell(cam, hit);
            return true;
        }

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

        /// <summary>How far a shell between two bright ones has opened: by its room on screen to the next power of ten.</summary>
        float Room(Camera cam, float u, double size)
        {
            Vector2 rim = Screen(cam, GraphWarp.ToWorld(u, 0, SpaceLaw.Now.Rho(u, size))), next = Screen(cam, GraphWarp.ToWorld(u, 0, SpaceLaw.Now.Rho(u, size + 1)));
            return Soft(GapFrom, GapTo, (next - rim).magnitude / Px(cam)) * (1 - Quiet);
        }

        /// <summary>The room a cell has at a point of a shell: the mean of its two widths, as the shader takes it.</summary>
        float Cell(Camera cam, in Hit h)
        {
            double size = walls[h.Shell].Size, cell = 0.5 * Math.PI / SpaceLod.CellsPerQuarter;
            float nudge = h.Path < 0.5f * (paths[0] + paths[SpaceLaw.Arcs - 1]) ? 0.02f : -0.02f;
            if (!Find(h.Path + nudge, out int step, out double part)) return 0;
            float u = Mathf.Lerp(SpaceLaw.Now.TableArc(step), SpaceLaw.Now.TableArc(step + 1), (float)part);
            Vector2 here = Screen(cam, h.World), along = Screen(cam, OnWall(u, size, h.Angle)), round = Screen(cam, OnWall(h.U, size, h.Angle + 0.01f));
            double run = Math.Abs(Along(SpaceLaw.Now.Swing(u, size)) - Along(h.Swing));
            if (run < 1e-9) return 0;
            // a cell that leans on the screen is as narrow as its sides are apart, not as they are long
            Vector2 one = along - here, other = round - here;
            double a = one.magnitude, b = other.magnitude, area = Math.Abs(one.x * other.y - one.y * other.x);
            return (float)(area / Math.Sqrt(Math.Max(a * b, 1e-12)) * cell / Math.Sqrt(run * 0.01) / Px(cam));
        }

        /// <summary>Along a shell, counted so that cells even in it and in the angle are square (the shader's q).</summary>
        double Along(double swing)
        {
            double e = Math.Exp(swing), rate = SpaceLaw.Now.Rate, first = Math.Max(reach * rate, 1e-4);
            return Math.Log(Math.Max(e - 1, 1e-6)) + Math.Log(Math.Max(1 - 1 / e, 1e-6)) / first + swing / (rate * bend);
        }

        /// <summary>A point of a shell's wall in the world.</summary>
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
