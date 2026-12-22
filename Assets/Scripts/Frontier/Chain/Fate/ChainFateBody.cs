using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Somebody who holds up a crown: seen from the side, one arm raised, the other a little away from the body. A person is no plant, so this
    /// stands where others have a stem. Drawn simply, until the body of the *Person* view takes its place: one smooth skin round a skeleton of
    /// round limbs, measured in heights of the person from the ground under the raised hand. Any thread.
    /// </summary>
    internal static class ChainFateBody
    {
        /// <summary>How high the raised hand is, and how far beside the middle of the body, in heights of the person.</summary>
        internal const float Hand = 1.216f, Beside = -0.10f;

        /// <summary>How far one limb flows into the next.</summary>
        const float Flows = 0.0085f;

        /// <summary>The parts of the body: a limb from one place to another, each with its breadth, and how far along an arm it begins and ends; or an oval.</summary>
        readonly struct Limb
        {
            public readonly Vector3 From, Along;
            public readonly float Thick, Thin, Far, Begins, Ends;

            public Limb(Vector3 a, Vector3 b, float thick, float thin, float begins, float ends) => (From, Along, Thick, Thin, Far, Begins, Ends) = (a, b - a, thick, thin, 1 / (b - a).sqrMagnitude, begins, ends);
        }

        readonly struct Oval
        {
            public readonly Vector3 At, Is;

            public Oval(Vector3 at, float x, float y, float z) => (At, Is) = (at, new Vector3(x, y, z));
        }

        static readonly List<Limb> limbs = new List<Limb>();
        static readonly List<Oval> ovals = new List<Oval>();
        static readonly float Cos = Mathf.Cos(58 * Mathf.Deg2Rad), Sin = Mathf.Sin(58 * Mathf.Deg2Rad);
        static readonly object making = new object();
        static ChainFateCrown.Corner[] corners;
        static int[] index;

        /// <summary>A place on the body, which is turned aside: x across it, y up, z behind it.</summary>
        static Vector3 On(float x, float y, float z) => new Vector3(Cos * x - Sin * z, y, Sin * x + Cos * z);

        /// <summary>The skin; the same for everybody, so it is made once. fine: how far apart its corners are.</summary>
        internal static (ChainFateCrown.Corner[], int[]) Skin(float fine)
        {
            lock (making)
            {
                if (corners != null) return (corners, index);
                Grow();
                Net(fine);
                return (corners, index);
            }
        }

        static void Grow()
        {
            limbs.Clear();
            ovals.Clear();
            void L(Vector3 a, Vector3 b, float thick, float thin, float begins = 0, float ends = 0) => limbs.Add(new Limb(a, b, thick, thin, begins, ends));
            void O(float x, float y, float z, float rx, float ry, float rz) => ovals.Add(new Oval(On(x, y, z), rx, ry, rz));
            // the head: skull, jaw, nose, hair
            O(0, 0.940f, 0.004f, 0.042f, 0.056f, 0.054f);
            O(0, 0.902f, -0.030f, 0.026f, 0.026f, 0.026f);
            L(On(0, 0.930f, -0.052f), On(0, 0.915f, -0.068f), 0.008f, 0.006f);
            O(0, 0.958f, 0.070f, 0.027f, 0.028f, 0.026f);
            O(0, 0.955f, 0.018f, 0.046f, 0.048f, 0.047f);
            // neck, shoulders, chest, waist, hips
            Vector3 near = On(-0.092f, 0.805f, 0.004f), far = On(0.092f, 0.805f, -0.004f);
            L(On(0, 0.80f, 0.012f), On(0, 0.885f, 0.004f), 0.031f, 0.027f);
            L(near, far, 0.033f, 0.033f);
            O(0, 0.725f, -0.002f, 0.080f, 0.098f, 0.056f);
            O(0, 0.735f, -0.034f, 0.062f, 0.044f, 0.038f);
            O(0, 0.61f, 0.004f, 0.064f, 0.080f, 0.048f);
            O(0, 0.525f, 0.010f, 0.085f, 0.068f, 0.066f);
            // a tunic, and the legs in loose trousers
            L(On(0, 0.56f, 0.004f), On(0, 0.455f, 0.004f), 0.070f, 0.082f);
            Vector3 toe = On(0, 0, -1);
            void Leg(Vector3 hip, Vector3 knee, Vector3 ankle)
            {
                L(hip, knee, 0.060f, 0.044f);
                L(knee, ankle, 0.043f, 0.033f);
                L(ankle + new Vector3(0, -0.030f, 0), ankle + 0.082f * toe + new Vector3(0, -0.036f, 0), 0.021f, 0.014f);
            }

            Leg(On(-0.046f, 0.47f, 0.010f), On(-0.050f, 0.262f, 0.012f), On(-0.052f, 0.050f, 0.052f));
            Leg(On(0.046f, 0.47f, -0.004f), On(0.050f, 0.268f, -0.052f), On(0.052f, 0.052f, -0.052f));
            void Arm(Vector3 shoulder, Vector3 hand, Vector3 bend)
            {
                Vector3 elbow = 0.5f * (shoulder + hand) + bend, wrist = hand - 0.055f * (hand - elbow).normalized;
                L(shoulder, elbow, 0.028f, 0.021f, 0, 0.5f);
                L(elbow, wrist, 0.0205f, 0.0125f, 0.5f, 0.9f);
                L(wrist, hand, 0.0145f, 0.006f, 0.9f, 1);
            }

            Arm(near, new Vector3(Beside, 1.21f, -0.02f), new Vector3(-0.035f, -0.012f, -0.02f));
            Arm(far, new Vector3(0.27f, 0.53f, -0.06f), new Vector3(-0.005f, -0.050f, -0.01f));
        }

        /// <summary>How far a place is from the skin; less than 0 within.</summary>
        static float Away(Vector3 p)
        {
            Span<float> d = stackalloc float[32];
            int n = 0;
            float least = float.MaxValue;
            foreach (Limb l in limbs)
            {
                Vector3 v = p - l.From;
                float t = Mathf.Clamp01(Vector3.Dot(v, l.Along) * l.Far), x = (v - t * l.Along).magnitude - Mathf.Lerp(l.Thick, l.Thin, t);
                d[n++] = x;
                if (x < least) least = x;
            }

            foreach (Oval o in ovals)
            {
                Vector3 v = p - o.At;
                Vector3 q = new Vector3((Cos * v.x + Sin * v.z) / o.Is.x, v.y / o.Is.y, (Cos * v.z - Sin * v.x) / o.Is.z);
                float one = q.magnitude, two = new Vector3(q.x / o.Is.x, q.y / o.Is.y, q.z / o.Is.z).magnitude, x = one * (one - 1) / Mathf.Max(two, 1e-6f);
                d[n++] = x;
                if (x < least) least = x;
            }

            float sum = 0;
            for (int i = 0; i < n; i++)
            {
                float x = (d[i] - least) / Flows;
                if (x < 10) sum += Mathf.Exp(-x);
            }

            return least - Flows * Mathf.Log(sum);
        }

        /// <summary>How far along an arm a place on the skin is, 0 at the shoulder, 1 at the finger tips; 0 on the rest of the body.</summary>
        static float OnArm(Vector3 p)
        {
            float least = float.MaxValue, along = 0;
            foreach (Limb l in limbs)
            {
                Vector3 v = p - l.From;
                float t = Mathf.Clamp01(Vector3.Dot(v, l.Along) * l.Far), x = (v - t * l.Along).magnitude - Mathf.Lerp(l.Thick, l.Thin, t);
                if (x < least) (least, along) = (x, Mathf.Lerp(l.Begins, l.Ends, t));
            }

            return along;
        }

        /// <summary>One corner in every cell the skin runs through, where it runs on the mean; two faces over every edge it crosses.</summary>
        static void Net(float fine)
        {
            Vector3 low = new Vector3(-0.24f, -0.02f, -0.24f), high = new Vector3(0.32f, 1.25f, 0.24f);
            int nx = Mathf.CeilToInt((high.x - low.x) / fine), ny = Mathf.CeilToInt((high.y - low.y) / fine), nz = Mathf.CeilToInt((high.z - low.z) / fine);
            float[] far = new float[(nx + 1) * (ny + 1) * (nz + 1)];
            int At(int x, int y, int z) => (z * (ny + 1) + y) * (nx + 1) + x;
            const int block = 6;
            for (int bz = 0; bz <= nz; bz += block)
            {
                for (int by = 0; by <= ny; by += block)
                {
                    for (int bx = 0; bx <= nx; bx += block)
                    {
                        // where the skin is far, nothing more has to be known
                        float whole = Away(low + fine * new Vector3(bx + 0.5f * block, by + 0.5f * block, bz + 0.5f * block));
                        bool near = Mathf.Abs(whole) < 0.95f * block * fine + 0.01f;
                        for (int z = bz; z < bz + block && z <= nz; z++)
                        {
                            for (int y = by; y < by + block && y <= ny; y++)
                            {
                                for (int x = bx; x < bx + block && x <= nx; x++) far[At(x, y, z)] = near ? Away(low + fine * new Vector3(x, y, z)) : whole;
                            }
                        }
                    }
                }
            }

            List<ChainFateCrown.Corner> to = new List<ChainFateCrown.Corner>();
            List<int> of = new List<int>();
            int[] own = new int[far.Length];
            for (int z = 0; z < nz; z++)
            {
                for (int y = 0; y < ny; y++)
                {
                    for (int x = 0; x < nx; x++)
                    {
                        int cell = At(x, y, z), count = 0;
                        own[cell] = -1;
                        Vector3 sum = Vector3.zero;
                        for (int e = 0; e < 12; e++)
                        {
                            // the twelve edges of a cell: along x, y, z from four corners each
                            int axis = e >> 2, u = e & 1, v = (e >> 1) & 1;
                            Vector3Int a = axis == 0 ? new Vector3Int(x, y + u, z + v) : axis == 1 ? new Vector3Int(x + u, y, z + v) : new Vector3Int(x + u, y + v, z), b = a;
                            b[axis]++;
                            float da = far[At(a.x, a.y, a.z)], db = far[At(b.x, b.y, b.z)];
                            if (da < 0 == db < 0) continue;
                            sum += Vector3.Lerp(a, b, da / (da - db));
                            count++;
                        }

                        if (count == 0) continue;
                        Vector3 p = low + fine * (sum / count);
                        const float s = 0.002f;
                        Vector3 way = new Vector3(Away(p + new Vector3(s, 0, 0)) - Away(p - new Vector3(s, 0, 0)), Away(p + new Vector3(0, s, 0)) - Away(p - new Vector3(0, s, 0)), Away(p + new Vector3(0, 0, s)) - Away(p - new Vector3(0, 0, s))).normalized;
                        p -= way * Away(p);
                        own[cell] = to.Count;
                        to.Add(new ChainFateCrown.Corner { At = new Vector4(p.x - Beside, p.y, p.z, OnArm(p)), Way = way });
                    }
                }
            }

            for (int z = 1; z < nz; z++)
            {
                for (int y = 1; y < ny; y++)
                {
                    for (int x = 1; x < nx; x++)
                    {
                        float here = far[At(x, y, z)];
                        for (int axis = 0; axis < 3; axis++)
                        {
                            Vector3Int next = new Vector3Int(x, y, z);
                            next[axis]++;
                            if (here < 0 == far[At(next.x, next.y, next.z)] < 0) continue;
                            Vector3Int u = axis == 0 ? new Vector3Int(0, 1, 0) : axis == 1 ? new Vector3Int(0, 0, 1) : new Vector3Int(1, 0, 0), v = axis == 0 ? new Vector3Int(0, 0, 1) : axis == 1 ? new Vector3Int(1, 0, 0) : new Vector3Int(0, 1, 0);
                            int Cell(int i, int j) => own[At(x - i * u.x - j * v.x, y - i * u.y - j * v.y, z - i * u.z - j * v.z)];
                            int a = Cell(0, 0), b = Cell(1, 0), c = Cell(1, 1), d = Cell(0, 1);
                            if (a < 0 || b < 0 || c < 0 || d < 0) continue;
                            of.AddRange(here < 0 ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c });
                        }
                    }
                }
            }

            corners = to.ToArray();
            index = of.ToArray();
        }
    }
}
