#ifndef WHY_CHSHIFT_INCLUDED
#define WHY_CHSHIFT_INCLUDED

#include "WhyChain.hlsl"

// What pushes the field (ChainShift.cs, ChainShiftLayer.cs): up to four pushes at once, the one that is on and those whose work stays or
// fades. What they do to the ground and to the leaves that are there anyway is worked out here; what they bring with them draws ChShift.shader.

#define SH_PUSHES 4
float4 _ShWhen[SH_PUSHES];  // seconds since it began (below 0: there is none), seconds since what comes with it went out (below 0: it is on), how strong it is, its kind: 0 from above, 1 from below, 2 by a state's hand, 3 none of them
float4 _ShBreak[SH_PUSHES]; // the ground: where it breaks, how high it goes this moment, how far its waves reach, how far they have come. Of a rule: from which side it comes (-1 left, 1 right), how high its hand comes in, how far out, 0
float4 _ShEnds;             // of each push the seconds since what it did to the tree began to go back (below 0: it stays)
float4 _ShLasts;            // how much of what it did to the leaves is left
float4 _ShSwift;            // and how many times faster than of itself its light goes out
float4 _ShAll;              // 1: there is a push; pixels for one of a name; days of the last year that pass in a second (0: in the past)
TEXTURE2D_FLOAT(_ShLeaf);   // of each thing, a row for each push: which part of its leaves opens (above 0) or comes loose (below 0), when the push comes to it (1000: never), how much light it throws on it, and how much brighter it is as long as it is lifted

#define SH_OPENS 8.5        // seconds after which a leaf opens once more while the push is on
#define SH_FALLS 26         // and after which another one falls from the same twig
#define SH_AGAIN 7.5        // and after which the ground shakes once more, less than at first

// the ground as it lies: the same waves as in ChGrain.shader
float ShSoil(float x, float z) { return 0.022 * sin(1.7 * x + 1.02 * z + 0.5) + 0.012 * sin(4.3 * x + 1); }

// how far the ground is thrown up at a place this moment
float ShHeave(float x)
{
    float y = 0;
    for (int s = 0; s < SH_PUSHES; s++)
    {
        float4 b = _ShBreak[s];
        float d = abs(x - b.x);
        if (b.y > 0 && _ShWhen[s].w == 1) y += b.y * smoothstep(0, 0.9, b.w - d) * exp(-d / b.z) * cos(4.6 * d - 4.2 * _ShWhen[s].x);
    }

    return y;
}

// how much the ground glows there
float ShGlows(float x)
{
    float light = 0;
    for (int s = 0; s < SH_PUSHES; s++)
    {
        float4 b = _ShBreak[s];
        float d = abs(x - b.x);
        if (b.y > 0 && _ShWhen[s].w == 1) light += min(1, b.y / 0.12) * smoothstep(0, 0.9, b.w - d) * exp(-d / (0.7 * b.z));
    }

    return light;
}

// a grain of the ground, so deep under its top
void ShGround(float x, float deep, inout float y, inout float light)
{
    if (_ShAll.x <= 0) return;
    y += ShHeave(x) * exp(-1.3 * deep);
    light *= 1 + 3.0 * ShGlows(x) * exp(-1.1 * deep);
}

// What the pushes do to one leaf. way: where it looks; chance, luck: numbers of its own; leaf: how large one is, units.
void ShLeaves(int i, float3 way, float chance, float3 luck, float leaf, bool root, inout float3 at, inout float whole, inout float loose, inout float fresh)
{
    if (_ShAll.x <= 0) return;
    for (int s = 0; s < SH_PUSHES; s++)
    {
        float4 when = _ShWhen[s];
        if (when.x < 0 || loose > 0) continue;
        float4 on = LOAD_TEXTURE2D_LOD(_ShLeaf, int2(i, s), 0);
        when.z *= _ShLasts[s];
        float t = when.x - on.y, ends = _ShEnds[s];
        if (t < -0.4) continue;
        if (on.w > 0 && t > 0) fresh += on.w * when.z * smoothstep(0, 0.8, t) * (ends < 0 ? 1 : 1 - smoothstep(0, 1.6, ends));
        if (on.z > 0 && t > 0 && when.w < 2.5)
        {
            // light falls on it from above, or comes up through it from below
            float side = when.w < 0.5 ? saturate(0.30 + 0.70 * way.y) : when.w < 1.5 ? saturate(0.65 - 0.45 * way.y) : 0.55;
            float drops = pow(0.5 + 0.5 * sin(6.2831853 * (luck.x + when.x * (0.35 + 0.35 * luck.z))), 8);
            fresh += on.z * when.z * smoothstep(0, 0.8, t) * (1 - smoothstep(0, 1.2, when.y)) * side * (0.30 + 1.4 * drops);
        }

        if (on.x > 0 && frac(chance * 31.7 + 0.37 * s) < on.x)
        {
            // it draws in, opens anew and shines for a while; again and again as long as the push is on. What has begun when it ends goes on
            float x = t - 0.25 - 2.6 * luck.y;
            x -= SH_OPENS * max(0, floor((x + 0.3) / SH_OPENS));
            if (x < -0.3 || ends >= 0 && x + 0.3 < ends) continue;
            float folds = smoothstep(-0.30, 0, x) * (1 - smoothstep(0, 0.55, x)), open = step(0, x) * exp(-1.2 * max(0, x));
            whole *= (1 - 0.96 * folds) * (1 + 0.7 * open);
            fresh += 2.2 * open * when.z;
        }
        else if (on.x < 0 && frac(chance * 47.3 + 0.37 * s) < -on.x)
        {
            float x = t - 0.2 - 3.0 * luck.y;
            x -= SH_FALLS * max(0, floor(x / SH_FALLS));
            if (x < 0 || ends >= 0 && x < ends) continue;
            float takes = clamp((at.y - _ChLeaf.x) / 1.15, 1.2, 4.6) * (0.85 + 0.3 * luck.x), lies = takes + 13 + 3 * luck.z;
            if (root)
            {
                // in the ground nothing falls: it crumbles where it is
                whole *= 1 - smoothstep(0, 1.2, x) * (1 - smoothstep(lies, lies + 1.6, x));
                at.y -= 0.06 * smoothstep(0, 1.2, x) * luck.z;
                continue;
            }

            if (x >= lies + 0.7)
            {
                whole *= smoothstep(0, 1.4, x - lies - 0.9);
                continue;
            }

            float s01 = saturate(x / takes), far = smoothstep(6, 2, leaf * _ChShow.z / _ChShow.y), air = 1 - smoothstep(0.92, 1, s01);
            float3 to = float3(at.x + 0.8 * (luck.x - 0.5), 0, 0.6 * at.z - 0.22 + 0.5 * (luck.z - 0.5));
            if (when.w > 1.5 && when.w < 2.5) to.x -= _ShBreak[s].x * (0.25 + 0.75 * luck.x);
            to.y = min(at.y, _ChLeaf.x + 0.012 + 0.045 * luck.z * luck.z + ShSoil(to.x, to.z) + ShHeave(to.x));
            float swing = (0.10 + 0.16 * luck.x) * smoothstep(0, 0.25, s01) * (1 - s01 * s01), turn = 6.2831853 * (luck.y + (1.1 + 0.6 * luck.z) * s01 * takes / 2.4);
            at = lerp(at, to, float3(s01, s01 * (0.35 + 0.65 * s01), s01));
            at.x += swing * sin(turn);
            at.z += 0.6 * swing * cos(turn);
            whole *= saturate((lies + 0.7 - x) / 0.7) * saturate(5 * when.z) * (1 + far * (0.5 + 1.6 * air));
            loose = max(0.01, s01);
        }
    }
}

#endif
