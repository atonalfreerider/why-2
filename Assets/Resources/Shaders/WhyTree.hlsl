#ifndef WHY_TREE_INCLUDED
#define WHY_TREE_INCLUDED

#include "WhyChain.hlsl"

// Wood and leaves: how the light falls on them. Everything is in chain space.

// the light of day on a surface that looks along n, seen from the direction v: from above, and along the rim
float ChDay(float3 n, float3 v)
{
    float up = max(0, dot(n, CH_LAMP)), rim = max(0, 1 - abs(dot(n, v)));
    return 0.07 + 1.25 * up * up + 0.55 * rim * rim * rim;
}

// what lies further back is darker, what comes forward brighter
float _ChAway; // how much darker all of it is while something else stands before it
float _ChSmall; // how much smaller it stands there then: grains that are as large on every screen must not pile up
float ChHaze(float w) { return clamp(exp(-0.22 * (w - _ChShow.y)), 0.25, 2.2) * (1 - _ChAway); }

// one of the tiers, and how much of its colour a dimmed background keeps
float3 ChFaded(float3 c, float light)
{
    float grey = 0.8 * saturate((1 - light) * 1.25);
    return lerp(c, dot(c, 1.0 / 3).xxx * float3(0.9, 0.95, 1.05), grey);
}

// While something has stopped the rest of the tree stands so far behind it and keeps its light there: on that part of the way lies no haze.
float _ChBack;
float ChHazeBehind(float w) { return ChHaze(w - _ChBack * smoothstep(0, max(_ChBack, 1e-3), w - _ChShow.y)); }
#define ChHaze ChHazeBehind

#endif
