#ifndef WHY_MOUNTAIN_INCLUDED
#define WHY_MOUNTAIN_INCLUDED

// The shape of a body on the mountain of causes, as ChainLaw.cs lays it out: a pool with an uneven shore, a flat brim, and rock that
// falls away in steps, one for every step of work. Bodies are drawn whole and overlap; what is highest hides the rest, and that is
// the mountain. All of it hangs on the nodes' table (WhyChain.hlsl), so it glides, sinks and tips by itself.

#include "WhyChain.hlsl"

TEXTURE2D(_ChNoise);
float4 _ChRock;    // one step of height, one tread, the part of a tread in which the wall falls, turns of the noise in a unit
float4 _ChRock2;   // the area of a billion dollars, how many steps a stopped body sinks, how far it tips (radians)

#define CH_MATTER float3(1.0, 0.10, 0.06)
#define CH_LIFE float3(0.16, 1.0, 0.22)
#define CH_MIND float3(0.20, 0.42, 1.0)
#define CH_GOLD float3(1.0, 0.68, 0.22)
#define CH_STEEL float3(0.58, 0.64, 0.72)

// one of the three tiers, never two of them mixed: 0 matter, 1 life, 2 mind
float3 ChTier(int t) { return t == 0 ? CH_MATTER : t == 1 ? CH_LIFE : CH_MIND; }

// the tier most of its work is in; when it is a near thing, the higher one (ChainNet.Tier)
int ChMain(float3 works)
{
    float most = max(works.x, max(works.y, works.z)) - 0.1;
    return works.z >= most ? 2 : works.y >= most ? 1 : 0;
}

// the tier at a depth under the shore, in steps: mind on top, life in the middle, matter at the base, as in the clock
int ChLayer(float3 works, float drop)
{
    return drop > 1.02 ? ChMain(works) : drop < works.z ? 2 : drop < works.z + works.y ? 1 : 0;
}

// how far the shore lies from the middle in a direction (0: toward the viewer), as a part of the radius (ChainLaw.Outline)
float ChOutline(float4 phase, float a)
{
    return 0.99744 * (1 + 0.075 * dot(float4(1, 0.75, 0.45, 0.25), cos(float4(2, 3, 4, 5) * a + phase)));
}

float ChBrim(float r) { return 0.020 + 0.105 * exp(-r / 0.10); }

float ChWobble(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_ChNoise, sampler_LinearRepeat, xz * _ChRock.w, 0).r; }

struct ChPool
{
    float3 at;     // the middle of its water
    float r;       // its radius when nothing is missing
    float left;    // how much of what it was still runs, 0 to 1
    float tip;     // how far its bed leans toward the viewer: height for a unit of depth
};

ChPool ChPoolOf(ChNode n)
{
    ChPool b;
    b.left = saturate(min(n.made, n.paid));
    b.r = max(n.reach, 0.014);
    b.at = n.at;
    b.at.y -= _ChRock2.y * _ChRock.x * (1 - b.left);
    b.tip = tan(_ChRock2.z * (1 - b.left));
    return b;
}

// what the wall's distance from the shore is where noise pushes it in or out: none of it at the shore itself
float ChUneven(float e, float wobble)
{
    return e - wobble >= 0.12 ? e - wobble : e / max(1 + wobble / 0.12, 0.05);
}

// A place on the rock of a body: the direction (0: toward the viewer, a quarter turn: to the right) and how deep, in steps under its
// shore (-1 to 0: over the brim). Gives how far it has fallen, in steps, and how far out it stands.
float3 ChRockAt(ChPool b, float4 phase, float a, float depth, out float drop, out float e)
{
    float2 dir = float2(sin(a), -cos(a));
    float shore = b.r * ChOutline(phase, a), brim = ChBrim(b.r);
    depth = min(depth, max(0, b.at.y / _ChRock.x + 1.2));
    float k = floor(max(depth, 0)), w = max(depth, 0) - k;
    float level = depth < 0 ? brim * (1 + depth) : brim + _ChRock.y * (k + w);
    e = ChUneven(level, ChWobble(b.at.xz + dir * (shore + level)));
    e = ChUneven(level, ChWobble(b.at.xz + dir * (shore + e)));
    drop = k + smoothstep(0, _ChRock.z, w);
    float2 xz = dir * (shore + e);
    return b.at + float3(xz.x, b.tip * clamp(xz.y, -b.r - brim, b.r + brim) - _ChRock.x * drop, xz.y);
}

float3 ChHash3(float2 p)
{
    float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yxz + 33.33);
    return frac((q.xxy + q.yzz) * q.zyx);
}

// Grains of light lying on a surface. p: where on it, in units; px: how many units one pixel is, both ways; density: how many of the
// places for a grain are taken. The places are two to five pixels apart whatever the distance: on the way in they split in two, and
// the finer ones come up while the coarser go. Every row of places is pushed along by its own chance, so no pattern shows. On average
// as bright as one even light of strength density.
float ChGrains(float2 p, float2 px, float density, float seed)
{
    float2 level = log2(max(px, 1e-6) * 3.6 * _ScreenParams.y / 1080), whole = floor(level), part = level - whole;
    float sum = 0;
    UNITY_UNROLL
    for (int j = 0; j < 4; j++)
    {
        float2 o = float2(j & 1, j >> 1), cell = exp2(whole + o), q = p / cell, wide = cell / max(px, 1e-6);
        q.x += 64 * ChHash(float2(floor(q.y), seed + 7.7 * whole.y + 3.1 * o.y));
        float2 id = floor(q);
        float3 h = ChHash3(id + seed + 19.19 * (whole + o));
        float2 d = (q - id - (0.25 + 0.5 * h.xy)) * wide, weight = lerp(1 - part, part, o);
        float up = h.z < density ? 1.0 : 0.0;
        sum += up * weight.x * weight.y * exp(-1.3 * dot(d, d)) * min(wide.x * wide.y, 16) * 0.41 * (0.25 + 1.5 * frac(h.z * 91.7 + h.x));
    }
    return sum;
}

#endif
