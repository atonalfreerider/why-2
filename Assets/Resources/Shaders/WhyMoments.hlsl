#ifndef WHY_MOMENTS_INCLUDED
#define WHY_MOMENTS_INCLUDED

#include "WhyCommon.hlsl"

// WhyToWorld for a moment whose years are known: near the present the arc of the clock cannot say them to the year, and a point
// that travels along a life of the last decades has to. The world place of (u, y, rho) at ya years ago.
float3 WhyMomentToWorld(float u, float ya, float y, float rho, out float sLin)
{
    sLin = _WhyWarpB.z * (_WhyWarpB.y - log(ya + _WhyWarpB.x));
    float s = lerp(WhyBaseSigma(u, ya) - _WhyWarpA.x, sLin, saturate(_WhyWarpA.z)) - _WhyWarpC.w;
    float2 tj = _WhyJ.zw, nj = float2(-tj.y, tj.x);
    float rhoW = rho * _WhyWarpB.w;
    float2 p;
    if (s >= 0)
    {
        p = _WhyJ.xy + tj * s + nj * rhoW;
    }
    else
    {
        float R = _WhyBaseB.z, phi = s / R, sh = sin(phi * 0.5);
        p = _WhyJ.xy + tj * (R * sin(phi)) - nj * (2.0 * R * sh * sh) + (nj * cos(phi) + tj * sin(phi)) * rhoW;
    }

    return float3(p.x, y * _WhyWarpA.w, p.y);
}

// A smooth curve through a and b (t 0..1 between them), with the samples before and after them.
float4 WhyCurve(float4 before, float4 a, float4 b, float4 after, float t)
{
    return a + 0.5 * t * (b - before + t * (2.0 * before - 5.0 * a + 4.0 * b - after + t * (3.0 * (a - b) + after - before)));
}

#endif
