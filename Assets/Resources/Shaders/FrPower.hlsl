#ifndef WHY_FR_POWER_INCLUDED
#define WHY_FR_POWER_INCLUDED

// The coasts in years that have not come: how likely it is that there will be land. After WhyFrontier.hlsl.

TEXTURE2D_FLOAT(_FrChance);       // a row per tile: the chance that there will be land in the year shown, from so far inside the coast to so far outside
float4 _FrReach;                  // how far the coasts are a field 0..1, the distance the rows begin and end at (2025 size), texels of a row, tiles

// The distance to a tile's coast, inside positive (2025 size), past the edge of what is stored as well (FrontierFieldLayer.Coast).
float FrCoast(int tile, float2 m)
{
    float h = _FrTile[tile].z;
    float2 u = m / _FrTile[tile].w, c = clamp(u, -h, h), p = (c / h * 0.5 + 0.5) * _FrLaw.y - 0.5, i = floor(p), f = p - i;
    int x = (int)i.x, y = (int)i.y;
    return lerp(lerp(FrTexel(tile, x, y).y, FrTexel(tile, x + 1, y).y, f.x), lerp(FrTexel(tile, x, y + 1).y, FrTexel(tile, x + 1, y + 1).y, f.x), f.y) - distance(u, c);
}

float FrChance(int tile, float coast)
{
    float x = clamp((_FrReach.y - coast) / (2 * _FrReach.y), 0, 0.99999) * (_FrReach.z - 1);
    int i = (int)x;
    return lerp(LOAD_TEXTURE2D_LOD(_FrChance, int2(i, tile), 0).r, LOAD_TEXTURE2D_LOD(_FrChance, int2(i + 1, tile), 0).r, x - i);
}

// The share of the ground's grains that is missing at a place (coast: its distance to the coast as it lies now): what has not happened yet is
// loose, and toward a coast as loose as the chance is small that there will be land.
float FrLoose(int tile, float coast)
{
    float loose = 0.78 * _FrShow.z;
    UNITY_BRANCH if (_FrReach.x > 0) loose = max(loose, _FrReach.x * (1 - FrChance(tile, coast / _FrTile[tile].w)));
    return loose;
}

// The light of what stands at a place: whole where nineteen of twenty futures leave land, less where it may come or go.
float FrSure(int tile, float coast)
{
    float sure = 1;
    UNITY_BRANCH if (_FrReach.x > 0) sure = lerp(1, lerp(0.5, 1, smoothstep(0.70, 0.95, FrChance(tile, coast / _FrTile[tile].w))), _FrReach.x);
    return sure;
}

#endif
