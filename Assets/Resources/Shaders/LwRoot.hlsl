// The roots under the Big Bang (Laws/Roots): what the figures, the limbs and the lights share. Everything is drawn in the roots' own axes (x right, y down
// from the Big Bang, z away); the light falls as in WhyFacet.hlsl, taken as the eye sees it, so that the lamp stays at the upper left.
#ifndef LW_ROOT_INCLUDED
#define LW_ROOT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "WhyFacet.hlsl"

float4 _LwLay;      // how far the fan is stretched across and down, how far its lower part is pushed to the side, how much going sideways counts as going down
float _LwDrop;      // how much further down than its place the whole hangs, from just under the beginning on
float4 _LwFade;     // how much of the roots is there, the depth at which they begin to fade and that at which they are gone, the figures' light
float4 _LwKnee;     // the depths between which the fan goes over to the side

// matter, life, mind, steel, dark glass, the pale stone of the beginning
static const float3 LW_HUE[6] = { float3(1.0, 0.10, 0.06), float3(0.16, 1.0, 0.22), float3(0.20, 0.42, 1.0), float3(0.34, 0.42, 0.55), float3(0.050, 0.060, 0.085), float3(0.72, 0.80, 0.92) };

// where a place of the fan stands: the shape of the screen stretches the fan, and in "Everything" its lower part leans aside, into the free black
float3 LwPlace(float3 c)
{
    return float3(c.x * _LwLay.x + _LwLay.z * smoothstep(_LwKnee.x, _LwKnee.y, -c.y), c.y * _LwLay.y - _LwDrop * smoothstep(0.0, 1.1, -c.y), c.z);
}

// it fades downward, and where only the upper parts may show, sideways too; counted in the fan's own places, not where they are moved to
float LwShown(float3 p) { return _LwFade.x * (1.0 - smoothstep(_LwFade.y, _LwFade.z, length(float2(p.x * _LwLay.w, max(-p.y, 0.0))))); }

// the facet's normal as the eye sees it: x right, y up, z away (as WHY_FACET_LAMP counts)
float3 LwNormal(float3 at)
{
    float3 n = WhyFacetNormal(at, _WorldSpaceCameraPos);
    float3 v = mul((float3x3)UNITY_MATRIX_V, n);
    return float3(v.x, v.y, -v.z);
}

float LwTone(float3 n, float own, float differs) { return WhyFacetTone(n, float3(0, 0, 0), float3(0, 0, -1), own, differs); }

#endif
