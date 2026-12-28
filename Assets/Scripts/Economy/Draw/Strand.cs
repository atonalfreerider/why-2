using System.Collections.Generic;
using UnityEngine;

namespace Why.Economy.Draw
{
    /// <summary>
    /// One road of cut plates along a way that is given point by point: a company's life, a person's years, a thread of a
    /// view's loop (<see cref="Bands"/> is for many flows between places; this is for one way whose course is known). Each point
    /// has its own breadth and colour. Keeps its lists, so filling it again allocates nothing once it has grown.
    /// </summary>
    public sealed class Strand
    {
        readonly List<Vector3> at = new List<Vector3>();
        readonly List<float> wide = new List<float>(), along = new List<float>();
        readonly List<Color> colour = new List<Color>();

        /// <summary>Length of a plate and the gap between two (units of whoever draws).</summary>
        public float Plate = 4, Gap = .35f;

        /// <summary>The way the flat side looks: up, and toward those who look.</summary>
        public Vector3 Face = new Vector3(0, 1, .6f);

        /// <summary>Pulses of light a second, how bright they are, and how far one is from the next (units).</summary>
        public float Speed = .2f, Light = .5f, Pulse = 24;

        /// <summary>The light on the long sides.</summary>
        public float Rim = .6f;

        public int Count => at.Count;
        public Vector3 this[int i] => at[i];
        public float Length => along.Count > 0 ? along[along.Count - 1] : 0;

        public void Clear()
        {
            at.Clear();
            wide.Clear();
            along.Clear();
            colour.Clear();
        }

        public void Add(Vector3 point, float width, Color tone)
        {
            float so = at.Count == 0 ? 0 : along[along.Count - 1] + Vector3.Distance(at[at.Count - 1], point);
            if (at.Count > 0 && so - along[along.Count - 1] < 1e-4f) return;
            at.Add(point);
            wide.Add(width);
            colour.Add(tone);
            along.Add(so);
        }

        void Sample(float s, out Vector3 p, out float w, out Color c)
        {
            int k = along.BinarySearch(s);
            if (k < 0) k = ~k - 1;
            k = Mathf.Clamp(k, 0, at.Count - 2);
            float t = Mathf.Clamp01((s - along[k]) / Mathf.Max(1e-5f, along[k + 1] - along[k]));
            p = Vector3.Lerp(at[k], at[k + 1], t);
            w = Mathf.Lerp(wide[k], wide[k + 1], t);
            c = Color.Lerp(colour[k], colour[k + 1], t);
        }

        /// <summary>
        /// Cuts the plates. <paramref name="point"/>: the last plate comes to a point, where the way leads somewhere.
        /// <paramref name="loose"/>: how far the plates toward the end come apart and lie askew, 0 for what has happened
        /// (Docs/handoff/forms.md, rule 5: solid has happened, loose may come).
        /// </summary>
        public void Lay(Cut cut, bool point = false, float loose = 0)
        {
            if (at.Count < 2 || Length < .05f) return;
            float length = Length;
            int plates = Mathf.Clamp(Mathf.RoundToInt(length / Plate), 1, 400);
            float step = length / plates, gap = Mathf.Min(Gap * .5f, step * .2f);
            Vector3 face = Face.normalized;
            for (int i = 0; i < plates; i++)
            {
                bool last = point && i == plates - 1;
                float far = loose * (i + .5f) / plates;
                float s0 = i * step + gap + far * step * .2f, s1 = (i + 1) * step - (last ? 0 : gap) - far * step * .2f;
                Sample(s0, out Vector3 p0, out float w0, out Color c0);
                Sample(s1, out Vector3 p1, out float w1, out Color c1);
                Vector3 way = p1 - p0, side = Vector3.Cross(face, way);
                if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(Vector3.forward, way);
                side.Normalize();
                Vector3 up = Vector3.Cross(way, side).normalized;
                if (Vector3.Dot(up, face) < 0) up = -up;
                if (far > 0)
                {
                    // askew, each its own way, by a number that does not change
                    float turn = (Mathf.Repeat(i * .6180339887f, 1) - .5f) * 2 * far;
                    p0 += up * (turn * w0 * .5f);
                    p1 -= up * (turn * w1 * .5f);
                }

                Color c = (c0 + c1) * .5f;
                c.a = 1;
                float r0 = s0 / Pulse, r1 = s1 / Pulse, rm = .5f * (r0 + r1);
                Vector3 m = (p0 + p1) * .5f + up * Mathf.Min(.2f * (w0 + w1) * .5f, .5f);
                Vector3 a = p0 - side * (w0 * .5f), b = p0 + side * (w0 * .5f);
                Vector3 edge = new Vector3(0, 0, Rim), end = new Vector3(0, 0, Rim * .35f);
                cut.Tri(a, b, m, c, end, new Vector3(r0, r0, rm), Speed, Light);
                if (last)
                {
                    cut.Tri(b, p1, m, c, edge, new Vector3(r0, r1, rm), Speed, Light);
                    cut.Tri(p1, a, m, c, edge, new Vector3(r1, r0, rm), Speed, Light);
                    continue;
                }

                Vector3 b1 = p1 + side * (w1 * .5f), a1 = p1 - side * (w1 * .5f);
                cut.Tri(b, b1, m, c, edge, new Vector3(r0, r1, rm), Speed, Light);
                cut.Tri(b1, a1, m, c, end, new Vector3(r1, r1, rm), Speed, Light);
                cut.Tri(a1, a, m, c, edge, new Vector3(r1, r0, rm), Speed, Light);
            }
        }
    }
}
