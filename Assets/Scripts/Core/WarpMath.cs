using Unity.Burst;
using Unity.Mathematics;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// The vertex shader's data -> world mapping (WhyToWorld in WhyCommon.hlsl) on the CPU, compiled by Burst. Labels, picking, the
    /// time axis and every layer that asks where a point stands come through here, thousands of times a frame while the camera
    /// moves. Managed code calls it like any static method (a Burst direct call, safe on any thread); where Burst is off, the same
    /// code runs as C#. Reach it through <see cref="GraphWarp"/>.
    /// </summary>
    [BurstCompile]
    static class WarpMath
    {
        /// <summary>A warp with all the mapping needs of it (GraphWarp.Derive, GraphWarp.BasePath and DeepTime), so Burst reads no managed statics.</summary>
        internal struct Map
        {
            public float SigmaF, SH, BendRadius, LensC, LensLnYaF, Remap;
            public Vector2 PJ, TJ;
            public float KLin, RhoScale, YScale, FadeHalfLength, FadeSoftness, FadeAmount;
            public float LnAge, HandoffArc, SigmaHandoff, SigmaPerArc, SigmaPerLn, LnHandoffC, BranchLogOffset;
        }

        /// <summary>Years ago for an arc, as the shader computes it.</summary>
        static float YearsAgo(in Map m, float u) => math.exp(math.pow(u, -1.4f - 2.39f * u) * math.log(u) + m.LnAge);

        /// <summary>World units from the focus along the lens's own time, positive toward the present (the shader's sLin).</summary>
        static float Lens(in Map m, float yearsAgo) => m.KLin * (m.LensLnYaF - math.log(yearsAgo + m.LensC));

        [BurstCompile(FloatPrecision.High, FloatMode.Strict)]
        public static void ToWorld(in Map m, in Vector3 data, out Vector3 world)
        {
            float u = math.max(data.x, 1e-4f), ya = YearsAgo(m, u);
            float sigma = u >= m.HandoffArc ? (1f - u) * m.SigmaPerArc : m.SigmaHandoff + m.SigmaPerLn * (m.LnHandoffC - math.log(ya + m.BranchLogOffset));
            float arc = math.lerp(sigma - m.SigmaF, Lens(m, ya), m.Remap);
            float2 pj = m.PJ, tj = m.TJ, nj = new float2(-tj.y, tj.x);
            float rho = data.z * m.RhoScale;
            float2 p;
            if (arc >= m.SH)
            {
                p = pj + tj * (arc - m.SH) + nj * rho; // the straight human branch
            }
            else
            {
                // the circle (its radius grows toward infinity as the lens unrolls)
                float r = m.BendRadius, phi = (arc - m.SH) / r, half = math.sin(phi * 0.5f);
                math.sincos(phi, out float sin, out float cos);
                p = pj + tj * (r * sin) - nj * (2f * r * half * half) + (nj * cos + tj * sin) * rho;
            }

            world = new Vector3(p.x, data.y * m.YScale, p.y);
        }

        /// <summary>1 inside the lens window, fading outside it (the shader's WhyFocusFade).</summary>
        [BurstCompile(FloatPrecision.High, FloatMode.Strict)]
        public static float FocusFade(in Map m, float u)
        {
            if (m.FadeAmount <= 0) return 1;
            float d = math.abs(Lens(m, YearsAgo(m, math.max(u, 1e-4f))));
            float k = math.saturate((d - m.FadeHalfLength) / m.FadeSoftness);
            return 1f - m.FadeAmount * (k * k * (3f - 2f * k));
        }
    }
}
