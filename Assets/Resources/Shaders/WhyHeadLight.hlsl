// The colours of a head (WhyHead.shader, LwStays.shader). A head that stands for a person is blue, everywhere, and still has form: not one
// colour brighter and darker, but four that follow one another, from a deep one in the shade over the tier's own to a pale one where the lamp
// falls, and a pale light on the edges. (A forebear's face is partly green, living matter in which mind grows: the same four, in green.)
#ifndef WHY_HEAD_LIGHT_INCLUDED
#define WHY_HEAD_LIGHT_INCLUDED

#define HD_LIFE float3(0.077, 1.0, 0.112)    // PeoplesData.Green

float3 WhyHeadPale(float3 tier) { return lerp(tier, tier.g > tier.b ? float3(0.70, 1.0, 0.62) : float3(0.36, 0.66, 1.0), 0.8); }

// tone: from WhyFacetTone
float3 WhyHeadShade(float3 tier, float tone)
{
    float3 deep = tier * 0.07 + float3(0.001, 0.003, 0.016), mid = tier * 0.34, full = tier * 0.92;
    float3 c = lerp(deep, mid, smoothstep(0.03, 0.22, tone));
    c = lerp(c, full, smoothstep(0.22, 0.52, tone));
    return lerp(c, WhyHeadPale(tier), smoothstep(0.52, 0.98, tone));
}

// the face, or a solid facet of it: its shade, the bright edge where the form turns, and the light that climbs
float3 WhyHeadFace(float3 tier, float tone, float edge, float lit)
{
    float3 pale = WhyHeadPale(tier);
    return WhyHeadShade(tier, tone * (1.0 + 1.2 * lit)) + lerp(tier, pale, 0.75) * edge * (0.80 + 0.8 * lit);
}

#endif
