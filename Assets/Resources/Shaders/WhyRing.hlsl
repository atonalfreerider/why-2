#ifndef WHY_RING_INCLUDED
#define WHY_RING_INCLUDED

#include "WhyChain.hlsl"

// The golden ring over the tree (ChainRingLayer.cs): where a place on it is, how thick it is there, and the light it throws.
// Everyone has the same length of it. A place on it is a part of all people counted from the richest, 0 to 1, and lies on both
// sides: to the right (above 0) and to the left (below 0). The rich end is at the back, seen from wherever one looks.

// the year shown, or what lies between two of them: half the breadth of the ring by the cube root of the place; by the dollar, when
// all lie side by side, the richest owner's first, the cube root of the place where it is owned; and of that where one of profit lands
TEXTURE2D_FLOAT(_HaBand);
float4 _HaMid;              // its middle, its radius
float4 _HaTurn;             // where its rich end lies (cosine, sine), how large it is drawn, how high the flame stands
float4 _HaShow;             // its light, how far it is closed (1: all round, 2: the flame stands), what it throws on the leaves, how near one is
float4 _HaYear;             // how bright the flame is in the year shown, beside that of today; how many times as thick and as bright as from near the body is drawn; how far it leans, height by depth

float4 _HaAir;              // light of the gold that rises, of the rain, of the threads by which someone holds firms, of the white of being seen

#define HA_STEPS 1024
// a little redder than what one sees: what is bright comes out paler
#define HA_FLAME float3(1.0, 0.47, 0.080)
#define HA_GOLD float3(1.0, 0.51, 0.110)
#define HA_PALE float3(1.0, 0.61, 0.190)

// a turn that takes so many seconds, unbroken when the clock begins again
float HaTurns(float seconds) { return 6.2831853 * frac(_ChShow.w * round(4096 / seconds) / 4096); }

// a way of so many seconds, from 0 to 1 and again
float HaWay(float from, float seconds) { return frac(from + _ChShow.w * round(4096 / seconds) / 4096); }

// the ring is cut into straight pieces, this many to each side
#define HA_PIECES 24

// a place on the ring, moved outward and up from it; the rich end hangs lower by as much as it leans toward whoever looks
float3 HaAt(float part, float outward, float up)
{
    float r = _HaMid.w + outward, on = part * HA_PIECES, k = floor(on), s0, c0, s1, c1;
    sincos(3.14159265 / HA_PIECES * k, s0, c0);
    sincos(3.14159265 / HA_PIECES * (k + 1), s1, c1);
    float s = lerp(s0, s1, on - k), c = lerp(c0, c1, on - k);
    return _HaMid.xyz + float3(r * (s * _HaTurn.x + c * _HaTurn.y), up - r * c * _HaYear.w, r * (c * _HaTurn.x - s * _HaTurn.y));
}

float3 HaRow(float at)
{
    float s = saturate(at) * (HA_STEPS - 1);
    int i = min((int)s, HA_STEPS - 2);
    return lerp(LOAD_TEXTURE2D_LOD(_HaBand, int2(i, 0), 0).xyz, LOAD_TEXTURE2D_LOD(_HaBand, int2(i + 1, 0), 0).xyz, s - i);
}

// half the breadth of the ring at a place, as measured; and as it is drawn, for from afar one would see only a thread
float HaBare(float part) { return HaRow(pow(saturate(abs(part)), 1.0 / 3.0)).x; }
float HaThick(float part)
{
    // only where it is thin: where much is owned it is as thick as it is
    float bare = HaBare(part);
    return _HaTurn.z * bare * lerp(_HaYear.y, 1, smoothstep(0.012, 0.11, bare));
}

// whose a dollar is, and with whom one of profit lands: a place on the right side
float HaWhose(float dollar) { float p = HaRow(dollar).y; return p * p * p; }
float HaLands(float dollar) { float p = HaRow(dollar).z; return p * p * p; }

// how far to the right of the ring's middle something is, for whoever looks
float HaAside(float3 p) { return dot(p.xz - _HaMid.xz, float2(_HaTurn.x, -_HaTurn.y)); }

// the place on the ring that lies so far round from its rich end, to the right above 0
float HaPart(float angle) { return angle / 3.14159265; }

// how bright all that is golden stays while one asks who is seen
float HaGolden() { return 1 - 0.68 * saturate(_HaAir.w); }

// How much of the ring's light falls on a leaf at c that looks along n: from the flame, which also shines through it from behind, and
// from the arc over it.
float HaFalls(float3 c, float3 n)
{
    if (_HaShow.z <= 0) return 0;
    float3 fire = HaAt(0, 0, 0.12) - c, o = float3(c.x - _HaMid.x, 0, c.z - _HaMid.z), arc = _HaMid.xyz + o * (_HaMid.w / max(length(o), 0.3)) - c;
    float a = dot(fire, fire), b = dot(arc, arc);
    return _HaShow.z * ((0.45 + 0.55 * max(0, dot(n, fire) / sqrt(a))) * 4.6 * _HaYear.x / (0.6 + a) + max(0, dot(n, arc) / sqrt(b)) * 0.42 / (0.35 + b));
}

#endif
