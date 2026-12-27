using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// The inlet round the head, as numbers: a ring on the ground with one slot for each narrow place, two bent blades to a slot and between them
    /// the throat. Places within reach stand in front (toward the camera, -z), those held by others behind, evenly. The meshes, the pointer and
    /// the names take the form from here; LfNarrowFlood.shader and LfNarrowJet.shader say the same wall in HLSL.
    /// </summary>
    public sealed class NarrowShape
    {
        public const float Outer = 25, Inner = 17;

        /// <summary>How high a blade stands, within reach and held by others.</summary>
        public const float HighReach = 6.6f, HighHeld = 4.8f;

        /// <summary>Where the pivots of the blades stand, as a share of half a slot: just short of the neighbour's.</summary>
        const float Mouth = 0.80f;

        const float Belly = 0.16f, Widest = 0.91f;

        /// <summary>The places drawn: 4 to 16 of them, as they come in the data.</summary>
        public readonly int Count;

        /// <summary>Half a slot, radians.</summary>
        public readonly float Half;

        /// <summary>For each place the middle of its slot, radians from the camera's side, positive to the right.</summary>
        public readonly float[] At;

        public readonly bool[] Reach;

        public NarrowShape(AheadBook.Place[] places)
        {
            Count = Mathf.Min(places.Length, 16);
            At = new float[Count];
            Reach = new bool[Count];
            int reach = 0, held;
            for (int i = 0; i < Count; i++)
            {
                Reach[i] = places[i].reach;
                if (Reach[i]) reach++;
            }

            held = Count - reach;
            float step = 2 * Mathf.PI / Mathf.Max(Count, 4);
            Half = step / 2;
            // those in front, seen nearly end on, get a little more air between them, taken from those behind; most between the two in the
            // middle, whose blades else read as one shield
            float spare = held > 0 && reach > 1 ? Mathf.Min(0.09f * step * reach, 0.06f * step * held) : 0;
            float middle = reach % 2 == 0 ? spare * 0.45f : 0, each = reach > 1 ? (spare - middle) / (reach - 1) : 0;
            float back = held > 0 ? (2 * Mathf.PI - reach * step - spare) / held : step;
            if (spare <= 0) back = step;
            int r = 0, h = 0;
            for (int i = 0; i < Count; i++)
            {
                if (!Reach[i])
                {
                    At[i] = Mathf.PI - (h++ - (held - 1) / 2f) * back;
                    continue;
                }

                float from = r - (reach - 1) / 2f;
                At[i] = from * (step + each) + (from < 0 ? -0.5f : 0.5f) * middle;
                r++;
            }
        }

        /// <summary>A place of the world at a radius and an angle from the camera's side.</summary>
        public static Vector3 Polar(float radius, float angle, float y) => new Vector3(Mathf.Sin(angle) * radius, y, -Mathf.Cos(angle) * radius);

        /// <summary>Half the throat, radians: half as wide as 0.10 + 0.62 x open of half a slot.</summary>
        public float Throat(float open) => Half * (0.10f + 0.62f * Mathf.Clamp01(open));

        public float High(int place) => Reach[place] ? HighReach : HighHeld;

        static float Ease(float t) => Mathf.Lerp(t, t * t * (3 - 2 * t), 0.85f);

        /// <summary>Half the angle between the two walls of a slot, t along the chord from the pivot (0) to the throat (1).</summary>
        public float Wall(float t, float throat) =>
            Mathf.Min(Mathf.Lerp(Half * Mouth, throat, Ease(t)) + Half * Belly * Mathf.Sin(t * Mathf.PI), Half * Widest);

        /// <summary>
        /// How high the blade stands along its chord, as a share: cut in three straight runs, low at the outer lip, full before the middle, and a
        /// raised point at the throat.
        /// </summary>
        public static float Crest(float t) =>
            t < 0.375f ? Mathf.Lerp(0.55f, 1, t / 0.375f) : t < 0.75f ? Mathf.Lerp(1, 0.76f, (t - 0.375f) / 0.375f) : Mathf.Lerp(0.76f, 1.14f, (t - 0.75f) / 0.25f);

        /// <summary>
        /// A point of one of the two blades of a place. side: -1 or 1; t along the chord from the pivot to the throat; h from the ground to the top;
        /// face: -1 toward the throat, 1 away from it.
        /// </summary>
        public Vector3 Blade(int place, int side, float t, float h, int face, float open)
        {
            float throat = Throat(open);
            // the leading edge is swept back: its top begins farther in than its foot
            float radius = Mathf.Lerp(Outer - 3.6f * h, Inner + 0.3f * h, t);
            float thick = 1.25f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.001f, 0.999f)), 0.8f) * (1 - 0.8f * h);
            // a ridge folds the face that looks into the throat: the band above it takes the light
            float ridge = face < 0 && h > 0.5f && h < 0.8f ? 0.75f * Mathf.Sin(Mathf.PI * t) : 0;
            float angle = Wall(t, throat) + Half * 0.15f * h * h * (1 - t) + (face * thick * 0.5f - ridge) / radius;
            return Polar(radius, At[place] + side * angle, LifeDesk.Ground + h * High(place) * Crest(t));
        }

        /// <summary>The middle of the throat, at the inner radius.</summary>
        public Vector3 ThroatAt(int place, float up = 3.0f) => Polar(Inner, At[place], LifeDesk.Ground + up);

        /// <summary>A jet from outside (s = 0) through the throat to the mind (s = 1), as LfNarrowJet.shader draws it.</summary>
        public Vector3 Jet(int place, float s)
        {
            float a = At[place];
            if (Reach[place])
            {
                if (s < 0.42f)
                {
                    float q = s / 0.42f;
                    return Polar(Mathf.Lerp(40, Inner, q), a, Mathf.Lerp(-5.5f, -7.4f, q));
                }

                float t = (s - 0.42f) / 0.58f;
                Vector3 p0 = Polar(Inner, a, -7.4f), p1 = Polar(9.5f, a, -2.5f);
                return Vector3.Lerp(Vector3.Lerp(p0, p1, t), Vector3.Lerp(p1, Vector3.zero, t), t);
            }

            if (s < 0.42f)
            {
                float q = s / 0.42f;
                return Polar(Mathf.Lerp(40, Inner, q), a, Mathf.Lerp(-6.5f, -7.8f, q));
            }

            // theirs bends away outside the head and goes back out over the ring
            float u = (s - 0.42f) / 0.58f, v = 1 - u, way = Mathf.Sin(a) < 0 ? -1 : 1;
            Vector3 b0 = Polar(Inner, a, -7.8f), b1 = Polar(10.5f, a, -5.5f), b2 = Polar(15, a - way * 0.8f, 0), b3 = Polar(35, a - way * 1.1f, 2);
            return v * v * v * b0 + 3 * v * v * u * b1 + 3 * v * u * u * b2 + u * u * u * b3;
        }

        /// <summary>The way of a root from the neck (u = 0) over the ground to its throat (u = 1).</summary>
        public Vector3 Root(int place, float u, Vector3 neck, float thick)
        {
            float a = At[place], low = LifeDesk.Ground + thick * 0.75f + 0.05f;
            if (u < 0.16f)
            {
                float q = u / 0.16f;
                Vector3 p0 = new Vector3(neck.x, neck.y + 1.6f, neck.z) + Polar(1.0f, a, 0), p1 = Polar(2.8f, a, neck.y + 0.4f), p2 = Polar(4.6f, a, low);
                return Vector3.Lerp(Vector3.Lerp(p0, p1, q), Vector3.Lerp(p1, p2, q), q);
            }

            float v = (u - 0.16f) / 0.84f;
            float radius = Mathf.Lerp(4.6f, Inner + 0.6f, v), wander = (Mathf.Sin(v * 7.1f + place * 2.3f) + 0.5f * Mathf.Sin(v * 15.7f + place)) * 0.55f * Mathf.Sin(Mathf.PI * Mathf.Min(1, v * 1.05f));
            return Polar(radius, a + wander / radius, low);
        }
    }
}
