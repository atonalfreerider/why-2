using System.Collections.Generic;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Which blade of space a look into the picture falls on, and where. The blades exist only on the graphics card (Why/SpaceBlade places them), so
    /// the same facets are laid out here once more, as they stand on the screen in this moment, and the nearest one under the look is taken: what
    /// hides what is then the same as in the picture. Main thread; allocates nothing.
    /// </summary>
    public sealed class SpaceSight
    {
        /// <summary>Where a look met a blade.</summary>
        public struct Hit
        {
            /// <summary>Which of the blades, and where on it: e-folds from its root, the place along the path (units from the focus), how far outward (world
            /// units), the clock arc beside it.</summary>
            public int Shell;

            public float S, Path, Outward, U;
            public Vector3 World;

            /// <summary>How much of the blade is there: 1 all, 0 it has faded.</summary>
            public float There;

            /// <summary>Room on screen (px at 1080p) along one facet, outward.</summary>
            public float FacetPx;
        }

        // the shader's own numbers (Why/SpaceBlade takes them from here)
        /// <summary>Dimming an e-fold; e-folds in which a blade comes out of our line.</summary>
        public const float Dims = 0.06f, ComesOut = 0.12f;

        /// <summary>The fade before the human branch: world units, more a unit further out.</summary>
        public static readonly Vector2 Fade = new Vector2(0.35f, 0.6f);

        /// <summary>While the graph grows the farther out on a blade, the later: units of the path an e-fold (WHY_SPACE_LATE).</summary>
        public const float Late = 1.6f;

        /// <summary>Less of a blade than this is not looked at (the shader's pass WhySpaceSeen).</summary>
        const float Least = 0.2f;

        static readonly int WarpC = Shader.PropertyToID("_WhyWarpC"), BaseB = Shader.PropertyToID("_WhyBaseB"), JunctionId = Shader.PropertyToID("_WhyJ"),
            BackId = Shader.PropertyToID("_WhyBack");

        readonly double[] sizes;
        readonly float[] open;

        /// <summary>A corner of a facet: on the screen (pixels, depth), in the world, e-folds from the root, along the path and outward.</summary>
        struct Corner
        {
            public Vector3 At, World;
            public float S, Along, Outward;
        }

        /// <summary>The corners of all blades as they stand on the screen now: blade after blade, row after row. Laid out once for all looks of a frame.</summary>
        readonly Corner[] corners;

        const int Row = BladeForm.Along + 1;
        static readonly int Rows = BladeForm.Cuts.Length;
        int laidAt = -1;
        Matrix4x4 laidFor;

        double bend, junction;
        float back, fadeHalf, fadeSoft, fadeAmount;
        Vector2 pivot, tangent, normal, branch, branchOut;

        /// <summary>How far the facets have run on from where they would rest, in facets (the shader's frac of _Cells.w).</summary>
        public float Run;

        /// <param name="blades">The sizes of the blades, from the smallest to the largest.</param>
        /// <param name="peeled">How far each has peeled off our line (0 to 1); the layer keeps it up to date.</param>
        public SpaceSight(IReadOnlyList<double> blades, float[] peeled)
        {
            sizes = new double[blades.Count];
            for (int i = 0; i < sizes.Length; i++) sizes[i] = blades[i];
            open = peeled;
            corners = new Corner[sizes.Length * Rows * Row];
        }

        /// <summary>Takes over the path as this frame has it, in the shaders' own numbers (<see cref="GraphWarp.Push"/>).</summary>
        void Refresh()
        {
            back = Shader.GetGlobalFloat(BackId);
            Vector4 c = Shader.GetGlobalVector(WarpC), j = Shader.GetGlobalVector(JunctionId);
            fadeHalf = c.x;
            fadeSoft = Mathf.Max(c.y, 1e-4f);
            fadeAmount = c.z;
            junction = c.w;
            bend = Shader.GetGlobalVector(BaseB).z;
            pivot = new Vector2(j.x, j.y);
            tangent = new Vector2(j.z, j.w);
            normal = new Vector2(-j.w, j.z);
            Vector3 end = GraphWarp.ToWorld(MatterLayout.EndArc, GraphStyle.MatterY, 0), outward = GraphWarp.NormalAt(MatterLayout.EndArc, GraphWarp.Current);
            branch = new Vector2(end.x, end.z);
            branchOut = new Vector2(outward.x, outward.z);
        }

        /// <summary>Back from a place to the path: how far along it (units from the focus), and how far beside it, outward.</summary>
        void Beside(Vector3 at, out double along, out double outward)
        {
            double dx = at.x - pivot.x, dz = at.z - pivot.y, ahead = dx * tangent.x + dz * tangent.y, side = dx * normal.x + dz * normal.y, fromCentre = side + bend;
            if (ahead >= 0 && fromCentre >= 0)
            {
                along = junction + ahead;
                outward = side;
                return;
            }

            double angle = System.Math.Atan2(ahead, fromCentre);
            if (angle > 0) angle -= 2 * System.Math.PI;
            along = junction + bend * angle;
            outward = System.Math.Sqrt(ahead * ahead + fromCentre * fromCentre) - bend;
        }

        /// <summary>Where a look meets the red tier's plane: the clock arc and how far from our line (world units). False off the path's ends.</summary>
        public bool Plane(Camera cam, Vector2 screen, out float u, out float outward)
        {
            u = outward = 0;
            if (cam == null) return false;
            Refresh();
            Ray ray = cam.ScreenPointToRay(screen);
            if (ray.direction.y > -1e-4f) return false;
            Beside(ray.GetPoint(-ray.origin.y / ray.direction.y), out double along, out double out1);
            if (along < SpaceLaw.Now.TableFrom || along > SpaceLaw.Now.TableTo) return false;
            u = SpaceLaw.Now.Near(along);
            outward = (float)out1;
            return true;
        }

        /// <summary>The first blade a look falls on, as the screen shows it.</summary>
        public bool Look(Camera cam, Vector2 screen, out Hit hit)
        {
            hit = default;
            if (cam == null) return false;
            LayOut(cam);
            Vector3 eye = cam.transform.position;
            float nearest = float.MaxValue;
            bool found = false;
            for (int k = 0; k < sizes.Length; k++)
            {
                if (open[k] <= 0.001f) continue;
                for (int row = 0; row < Rows - 1; row++)
                {
                    int upper = (k * Rows + row) * Row, lower = upper + Row;
                    for (int i = 0; i < BladeForm.Along; i++)
                    {
                        // (cut across as the mesh is)
                        bool rises = BladeForm.Rises(i, row);
                        found |= Triangle(corners[upper + i], corners[upper + i + 1], corners[lower + (rises ? i : i + 1)], k, ref hit);
                        found |= Triangle(corners[lower + i], corners[lower + i + 1], corners[upper + (rises ? i + 1 : i)], k, ref hit);
                    }
                }
            }

            if (!found) return false;
            hit.U = SpaceLaw.Now.Near(hit.Path);
            hit.FacetPx /= Px(cam);
            return true;

            bool Triangle(in Corner a, in Corner b, in Corner c, int blade, ref Hit best)
            {
                if (a.At.z <= 0 || b.At.z <= 0 || c.At.z <= 0) return false;
                float x1 = b.At.x - a.At.x, y1 = b.At.y - a.At.y, x2 = c.At.x - a.At.x, y2 = c.At.y - a.At.y, x = screen.x - a.At.x, y = screen.y - a.At.y, area = x1 * y2 - y1 * x2;
                if (Mathf.Abs(area) < 1e-4f) return false;
                float v = (x * y2 - y * x2) / area, w = (x1 * y - y1 * x) / area;
                if (v < 0 || w < 0 || v + w > 1) return false;
                // what lies straight on the facet lies bent on the screen: evenly spread there is one over how far off a place is
                float near0 = 1 / a.At.z, over1 = 1 / b.At.z - near0, over2 = 1 / c.At.z - near0, over = near0 + v * over1 + w * over2, deep = 1 / over;
                if (deep >= nearest) return false;
                float ma = (1 - v - w) * near0 * deep, mb = v / b.At.z * deep, mc = w / c.At.z * deep, s = ma * a.S + mb * b.S + mc * c.S, path = ma * a.Along + mb * b.Along + mc * c.Along;
                Vector3 world = ma * a.World + mb * b.World + mc * c.World;
                float there = There(eye, world, path, s);
                if (there < Least) return false;
                nearest = deep;
                // how fast the e-folds change from pixel to pixel right here, as the shader sees it
                Vector2 risesV = new Vector2(y2, -x2) / area, risesW = new Vector2(-y1, x1) / area;
                Vector2 rises = (risesV * (b.S / b.At.z - a.S * near0 - s * over1) + risesW * (c.S / c.At.z - a.S * near0 - s * over2)) * deep;
                best.Shell = blade;
                best.S = s;
                best.Path = path;
                best.World = world;
                best.Outward = ma * a.Outward + mb * b.Outward + mc * c.Outward;
                best.There = there;
                best.FacetPx = BladeForm.FacetLong / Mathf.Max(rises.magnitude, 1e-6f);
                return true;
            }
        }

        /// <summary>Lays all corners out as this frame has them (ExpansionGridLayer.Build).</summary>
        void LayOut(Camera cam)
        {
            Matrix4x4 view = cam.projectionMatrix * cam.worldToCameraMatrix;
            if (laidAt == Time.frameCount && view == laidFor) return;
            laidAt = Time.frameCount;
            laidFor = view;
            Refresh();
            float wide = cam.pixelWidth, high = cam.pixelHeight;
            SpaceLaw law = SpaceLaw.Now;
            for (int k = 0, at = 0; k < sizes.Length; k++)
            foreach (float under in BladeForm.Cuts)
            for (int i = 0; i < Row; i++, at++)
            {
                if (open[k] <= 0.001f) continue;
                float s = Mathf.Clamp((i - 1 + Run) * BladeForm.FacetLong, 0, (float)law.Ends * open[k]);
                BladeForm.Corner(law, sizes[k], s, under, open[k], out double along, out double outward, out float up);
                Vector3 w = World(along, outward, up);
                Vector4 c = view * new Vector4(w.x, w.y, w.z, 1);
                corners[at] = new Corner
                {
                    At = new Vector3((0.5f + 0.5f * c.x / c.w) * wide, (0.5f + 0.5f * c.y / c.w) * high, c.w), World = w, S = s, Along = (float)along, Outward = (float)outward
                };
            }
        }

        /// <summary>A place beside the path in the world (WhyOnPath in WhyCommon.hlsl).</summary>
        Vector3 World(double along, double outward, float high)
        {
            double ahead = along - junction;
            Vector2 p;
            if (ahead >= 0) p = pivot + tangent * (float)ahead + normal * (float)outward;
            else
            {
                double phi = ahead / bend, sin = System.Math.Sin(phi), half = System.Math.Sin(phi * 0.5);
                p = pivot + tangent * (float)((bend + outward) * sin) + normal * (float)(outward * System.Math.Cos(phi) - 2 * bend * half * half);
            }

            return new Vector3(p.x, high, p.y);
        }

        /// <summary>How much of a blade's light is left at a point of it (the shader's There and Light).</summary>
        float There(Vector3 eye, Vector3 at, float along, float s)
        {
            float focus = 1 - fadeAmount * Soft(0, 1, (Mathf.Abs(along) - fadeHalf) / fadeSoft);
            return BeforeBranch(eye, at) * focus * Soft(0, ComesOut, s) * Mathf.Exp(-Dims * s) * (1 - Soft(BladeForm.FadesFrom, 1, s / (float)SpaceLaw.Now.Ends)) * (1 - back) *
                   BladeForm.There(-at.y) * BladeForm.Light(-at.y);
        }

        /// <summary>Whether the rim of a blade is drawn after so many e-folds, its fade toward the tip left aside: not where it has drawn back before the human branch, nor
        /// far off along our line.</summary>
        public bool Runs(Vector3 eye, double size, float s)
        {
            Refresh();
            double along = SpaceLaw.Now.Along(size, s);
            return BeforeBranch(eye, World(along, SpaceLaw.Now.Outward(s), 0)) * (1 - fadeAmount * Soft(0, 1, (Mathf.Abs((float)along) - fadeHalf) / fadeSoft)) > 0.5f;
        }

        float BeforeBranch(Vector3 eye, Vector3 at)
        {
            Vector2 seen = new Vector2(at.x, at.z), from = new Vector2(eye.x, eye.z);
            if (at.y < 0 && eye.y > 1e-3f) seen = from + (seen - from) * (eye.y / (eye.y - at.y));
            Vector2 off = seen - branch;
            float outward = Vector2.Dot(off, branchOut), before = -Vector2.Dot(off, new Vector2(branchOut.y, -branchOut.x));
            float run = Mathf.Clamp01(-before / 2), to = -1.3f * run;
            return Mathf.Lerp(1, Soft(0, Fade.x + Fade.y * Mathf.Max(outward, 0), before), Soft(to - 0.3f - 0.7f * run, to, outward));
        }

        /// <summary>Pixels a pixel at 1080p.</summary>
        public static float Px(Camera cam) => Mathf.Max(1, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f);

        static float Soft(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
