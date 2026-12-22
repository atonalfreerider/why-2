using System;
using UnityEngine;

namespace Why.Frontier
{
    // How the limbs lie: the ways the form gives them, softened to what wood can do.
    public sealed partial class ChainSap
    {
        /// <summary>A way the form has given, for how thick a limb, and how it lies; and how it lies where it has been moved to since.</summary>
        struct Lain
        {
            public Vector3[] Given, Lies, Moved;
            public Vector3 Off;
            public float Thick;
        }

        static Lain[] known = Array.Empty<Lain>();

        /// <summary>
        /// The way of a limb as wood can lie (<see cref="Soft"/>); all that goes along a limb goes this way. The last two of each limb are
        /// remembered, that in the whole tree and that in the part which is picked, wherever they have been moved to since.
        /// </summary>
        public static Vector3[] Way(ChainForm form, ChainNet.Link l) => Way(form, l, out _);

        /// <summary>lain: the same one where it lay at first, the very same for as long as it is only moved.</summary>
        static Vector3[] Way(ChainForm form, ChainNet.Link l, out Vector3[] lain)
        {
            Vector3[] way = lain = form.WayOf(l);
            float thick = form.Thick(l);
            if (way == null || thick <= 1e-4f) return way;
            int i = 2 * l.Index;
            if (i + 1 >= known.Length) Array.Resize(ref known, Mathf.Max(i + 2, 2 * known.Length));
            for (int k = i; k < i + 2; k++)
            {
                if (known[k].Given == null || known[k].Thick != thick || !Same(known[k].Given, way)) continue;
                lain = known[k].Lies;
                Vector3 off = way[0] - known[k].Given[0];
                if (off == Vector3.zero) return lain;
                if (known[k].Moved != null && known[k].Off == off) return known[k].Moved;
                way = (Vector3[])lain.Clone();
                for (int s = 0; s < Steps; s++) way[s] += off;
                (known[k].Moved, known[k].Off) = (way, off);
                return way;
            }

            known[i + 1] = known[i];
            known[i] = new Lain { Given = way, Lies = Soft(way, thick), Thick = thick };
            return lain = known[i].Lies;
        }

        static bool Same(Vector3[] a, Vector3[] b)
        {
            Vector3 off = b[0] - a[0];
            for (int s = 1; s < Steps; s++)
            {
                if ((b[s] - a[s] - off).sqrMagnitude > 1e-10f) return false;
            }

            return true;
        }

        static readonly float[] tight = new float[Steps], gives = new float[Steps], give = new float[Steps];
        static Vector3[] lies = new Vector3[Steps], next = new Vector3[Steps];

        /// <summary>
        /// The way of a limb as wood can lie: where it would bend more tightly than one and a half times its own thickness it gives way, and
        /// what is beside that place with it. Both ends stay. A way that bends softly everywhere comes back as it is.
        /// </summary>
        static Vector3[] Soft(Vector3[] way, float thick)
        {
            float step = 1e-5f;
            for (int s = 1; s < Steps; s++) step += (way[s] - way[s - 1]).magnitude / (Steps - 1);
            int over = Mathf.Max(1, Mathf.RoundToInt(0.6f * thick / step)), pull = Mathf.Max(1, Mathf.RoundToInt(0.7f * thick / step)), reach = Mathf.Max(1, Mathf.RoundToInt(thick / step));
            Array.Copy(way, lies, Steps);
            Array.Copy(way, next, Steps);
            Array.Clear(gives, 0, Steps);
            bool any = false;
            for (int turn = 0; turn < 48; turn++)
            {
                float most = 0;
                for (int s = 1; s < Steps - 1; s++)
                {
                    int g = Mathf.Min(over, s, Steps - 1 - s);
                    Vector3 u = lies[s] - lies[s - g], v = lies[s + g] - lies[s];
                    float a = Mathf.Max(1e-6f, u.magnitude), b = Mathf.Max(1e-6f, v.magnitude), bends = 2 * (u / a - v / b).magnitude / (a + b);
                    tight[s] = Mathf.Clamp01(1.25f - 1 / Mathf.Max(1e-6f, 1.5f * thick * bends));
                    most = Mathf.Max(most, tight[s]);
                }

                if (most <= 0.25f) break;
                any = true;
                Array.Clear(give, 0, Steps);
                for (int o = 1; o < Steps - 1; o++)
                {
                    if (tight[o] <= 0) continue;
                    for (int s = Math.Max(1, o - reach); s <= Math.Min(Steps - 2, o + reach); s++) give[s] = Math.Max(give[s], tight[o] * (1 - Math.Abs(o - s) / (reach + 1f)));
                }

                for (int s = 1; s < Steps - 1; s++)
                {
                    int g = Math.Min(pull, Math.Min(s, Steps - 1 - s));
                    gives[s] = Math.Max(gives[s], give[s]);
                    next[s] = give[s] <= 0 ? lies[s] : lies[s] + 0.7f * give[s] * (0.5f * (lies[s - g] + lies[s + g]) - lies[s]);
                }

                (lies, next) = (next, lies);
            }

            if (!any) return way;
            for (int turn = 0; turn < 8; turn++)
            {
                for (int s = 1; s < Steps - 1; s++) next[s] = lies[s] + 0.5f * Mathf.Min(1, 3 * gives[s]) * (0.5f * (lies[s - 1] + lies[s + 1]) - lies[s]);
                (lies, next) = (next, lies);
            }

            return (Vector3[])lies.Clone();
        }
    }
}
