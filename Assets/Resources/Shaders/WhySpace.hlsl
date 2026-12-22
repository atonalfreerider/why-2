#ifndef WHY_SPACE_INCLUDED
#define WHY_SPACE_INCLUDED

// The law by which space opens inside space: SpaceLaw.cs for the shaders (it sets everything here). Include WhyCommon.hlsl first.
//
//   rho(u, size) = reach (exp(growth(u) - born(size)) - 1)        size = log10 of a diameter in metres
//
// growth: e-folds the picture has opened since the path began; born: the growth at which our own line had that size.
#define WHY_SPACE_ARCS 129

float4 _WhySpace;                         // reach (data units), e-folds a world unit along the clock's own path, along the lens's, both together
float4 _WhySpaceHome;                     // the growth at which our line has the Earth's size, how much more it takes a decade for larger sizes, for smaller, -
float4 _WhySpaceSize;                     // the Earth's size, decades over which the one pace eases into the other, size up to which gravity holds, 1 / decades to where nothing does
float4 _WhySpaceAge;                      // age of the universe in years, the rate in the expansion's sinh, ln of its value today, -
float4 _WhySpaceRange;                    // growth at the first and the last arc of the table, table steps a unit of growth, -
float _WhySpaceArc[WHY_SPACE_ARCS];       // arcs at equal steps of growth
float4 _WhySpaceBranch;                   // where the human branch begins (world x, z), which way it runs (x, z)
float4 _WhySpaceFade;                     // the fade before it: world units, more a unit further out; e-folds after which a shell grows dim, is gone

// ln of the scale factor of the universe (0 today): MatterLayout.Log10Expansion
float WhyExpansionLn(float ya)
{
    float x = max(_WhySpaceAge.x - ya, 1.0) * _WhySpaceAge.y;
    float s = x < 1e-2 ? x : sinh(x);
    return (2.0 / 3.0) * log(s) - _WhySpaceAge.z;
}

float WhySpaceGrowth(float u)
{
    float ya = WhyYearsAgo(u);
    return _WhySpace.y * WhyBaseSigma(u, ya) + _WhySpace.z * _WhyWarpB.z * (_WhyWarpB.y - log(ya + _WhyWarpB.x));
}

float WhySpaceBorn(float size)
{
    float x = size - _WhySpaceSize.x, t = x / _WhySpaceSize.y;
    float larger = _WhySpaceSize.y * ((t > 40.0 ? t : log(1.0 + exp(t))) - 0.69314718);
    return _WhySpaceHome.x + _WhySpaceHome.y * larger + _WhySpaceHome.z * (x - larger);
}

// what no gravity holds keeps its place in units of today's size, so it also grows with space itself
float WhySpaceThen(float u, float size)
{
    float k = saturate((size - _WhySpaceSize.z) * _WhySpaceSize.w);
    if (k <= 0) return size;
    return size + k * k * (3.0 - 2.0 * k) * WhyExpansionLn(WhyYearsAgo(u)) * 0.4342944819;
}

// e-folds a shell has opened since it left our line, below 0 before that
float WhySpaceSwing(float u, float size)
{
    return WhySpaceGrowth(u) - WhySpaceBorn(WhySpaceThen(u, size));
}

float WhySpaceReach(float swing)
{
    return _WhySpace.x * (exp(max(swing, 0.0)) - 1.0);
}

// where the shell of a size stands at arc u (data units outward from our line)
float WhySpaceRho(float u, float size)
{
    return WhySpaceReach(WhySpaceSwing(u, size));
}

// the arc at which the picture has opened so many e-folds, from the table: near enough to place a vertex, not to say where it stands
float WhySpaceArcAt(float growth)
{
    float x = clamp((growth - _WhySpaceRange.x) * _WhySpaceRange.z, 0.0, WHY_SPACE_ARCS - 1.0);
    int i = min((int)x, WHY_SPACE_ARCS - 2);
    return lerp(_WhySpaceArc[i], _WhySpaceArc[i + 1], x - i);
}

// The shells and all that stands on them dissolve before the human branch: by the place on the red tier's plane that the eye sees through a
// point, so all that lies behind one another there dims as one, and no dark shell stands before a lit one.
float WhySpaceBefore(float3 w)
{
    float3 eye = _WorldSpaceCameraPos;
    float2 seen = w.xz;
    if (w.y < 0 && eye.y > 1e-3) seen = eye.xz + (w.xz - eye.xz) * (eye.y / (eye.y - w.y));
    float2 off = seen - _WhySpaceBranch.xy;
    float before = -dot(off, _WhySpaceBranch.zw), out1 = dot(off, float2(-_WhySpaceBranch.w, _WhySpaceBranch.z));
    float left = smoothstep(0.0, _WhySpaceFade.x + _WhySpaceFade.y * max(out1, 0.0), before);
    return lerp(1.0, left, smoothstep(-2.2, -1.2, out1));   // the far side of the clock is not before it
}

// While the graph grows (Genesis) the farther out a shell has swung, the later: units of the path a unit of rho (SpaceSight.Late).
#define WHY_SPACE_LATE 0.3

// what is left of a shell at a point of it, by how far it has opened and where it stands
float WhySpaceThere(float3 w, float swing, float sigma)
{
    return WhySpaceBefore(w) * (1.0 - smoothstep(_WhySpaceFade.z, _WhySpaceFade.w, swing)) * smoothstep(0.0, 0.25, _WhyBaseA.z - sigma);
}

#endif
