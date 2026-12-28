#ifndef WHY_SPACE_INCLUDED
#define WHY_SPACE_INCLUDED

// The way of the blades of space: SpaceLaw.cs for the shaders (it sets everything here). Include WhyCommon.hlsl first.
//
//   along(s) = start + a (1 - exp(-s / c)) - b s          outward(s) = depth (exp(s) - 1)          s from 0 to ends, in e-folds
//
// start: where our own line has the size of the blade. b brings its tip back by a share of the way it has come since the beginning.
#define WHY_SPACE_ARCS 129

float4 _WhySpace;                         // a (units of the path), c (e-folds), depth (world units), ends (e-folds)
float4 _WhySpaceHome;                     // where our line has the Earth's size (units of the path from the focus), how much farther on a larger decade, a smaller one; the Earth's size
float4 _WhySpaceTurn;                     // where the picture begins (units of the path), the share a tip comes back, 1 - exp(-ends / c), the last place of our line
float4 _WhySpaceRange;                    // first and last place of the table of arcs, its steps a unit of the path, a blade's fade begins here (share of its length)
float _WhySpaceArc[WHY_SPACE_ARCS];       // arcs at equal steps of the path
float4 _WhySpaceBranch;                   // where the human branch begins (world x, z), which way it runs (x, z)
float4 _WhySpaceRibbon;                   // how long that is and how far out its streams reach (world units); how much of a blade behind it goes out, and how softly (units)
float4 _WhySpaceFade;                     // the fade before it: world units, more a unit further out; dimming an e-fold, e-folds in which a blade comes out of our line

// where along the path our own line has a size (log10 of the metres across)
float WhySpaceStart(float size)
{
    float d = size - _WhySpaceHome.w;
    return _WhySpaceHome.x + d * (d > 0 ? _WhySpaceHome.y : _WhySpaceHome.z);
}

// a point of the blade of a size: along the path, outward from it (world units)
float2 WhySpaceOn(float size, float s)
{
    float start = WhySpaceStart(size), a = _WhySpace.x;
    float b = (_WhySpaceTurn.y * (start - _WhySpaceTurn.x) + a * _WhySpaceTurn.z) / _WhySpace.w;
    return float2(start + a * (1.0 - exp(-s / _WhySpace.y)) - b * s, _WhySpace.z * (exp(s) - 1.0));
}

// the clock arc at a place of the path, from the table: near enough for a look, not to say when it was
float WhySpaceArcAt(float along)
{
    float x = clamp((along - _WhySpaceRange.x) * _WhySpaceRange.z, 0.0, WHY_SPACE_ARCS - 1.0);
    int i = min((int)x, WHY_SPACE_ARCS - 2);
    return lerp(_WhySpaceArc[i], _WhySpaceArc[i + 1], x - i);
}

// how far a place of the plane lies before the beginning of the human branch, and how far outward beside it
float2 WhySpaceBeside(float2 at)
{
    float2 off = at - _WhySpaceBranch.xy;
    return float2(-dot(off, _WhySpaceBranch.zw), dot(off, float2(-_WhySpaceBranch.w, _WhySpaceBranch.z)));
}

// The blades and all that stands on them dissolve before the human branch: by their own place, so that a blade ends upright there however deep it hangs. And
// what hangs behind the branch, as the eye sees it, goes out as far as that is long and broad: its streams lie on black. SpaceSight.BeforeBranch.
float WhySpaceBefore(float3 w)
{
    float2 own = WhySpaceBeside(w.xz);
    float left = smoothstep(0.0, _WhySpaceFade.x + _WhySpaceFade.y * max(own.y, 0.0), own.x);
    // the far side of the clock is not before it: what is left there draws back from the branch the farther that has run
    float run = saturate(-own.x / 2.0), to = -1.3 * run;
    left = lerp(1.0, left, smoothstep(to - 0.3 - 0.7 * run, to, own.y));
    float3 eye = _WorldSpaceCameraPos;
    if (w.y >= 0.0 || eye.y <= 1e-3) return left;
    float2 seen = WhySpaceBeside(eye.xz + (w.xz - eye.xz) * (eye.y / (eye.y - w.y)));
    // (toward its beginning it is half as broad, and on its open side the dusk ends far more softly)
    float broad = _WhySpaceRibbon.y * lerp(0.5, 1.0, saturate(-seen.x / _WhySpaceRibbon.x));
    float2 past = max(max(float2(seen.x, -seen.y), float2(-_WhySpaceRibbon.x - seen.x, (seen.y - broad) * 0.4)), 0.0);
    return left * (1.0 - _WhySpaceRibbon.z * (1.0 - smoothstep(0.0, _WhySpaceRibbon.w, length(past))));
}

// While the graph grows (Genesis) the farther out on a blade, the later: units of the path an e-fold (SpaceSight.Late).
#define WHY_SPACE_LATE 1.6

// what is left of a blade at a point of it: it comes out of our line, dims a little outward, and is gone at its tip
float WhySpaceThere(float3 w, float along, float s)
{
    return WhySpaceBefore(w) * WhyFocusFade(along) * smoothstep(0.0, _WhySpaceFade.w, s) * exp(-_WhySpaceFade.z * s) * (1.0 - smoothstep(_WhySpaceRange.w, 1.0, s / _WhySpace.w));
}

#endif
