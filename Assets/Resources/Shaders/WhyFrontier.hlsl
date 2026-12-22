#ifndef WHY_FRONTIER_INCLUDED
#define WHY_FRONTIER_INCLUDED

// The frontier's ground on the GPU: the same height for the terrain and for everything that stands on it. Mirrors
// FrontierLand.cs (Rank, Detail, Height) - keep the two in step. All positions are in frontier space (the frontier
// root's object space): x west to east, y up, z south to north.

#define FR_TILES 32
#define FR_DETAIL_LENGTH 0.035
#define FR_DETAIL_RANK 0.34
#define FR_DETAIL_RATIO 0.42
#define FR_DETAIL_OCTAVES 8

TEXTURE2D_ARRAY_FLOAT(_FrLand);   // r = rank t (-log10 of the share who own more), g = distance to the coast (2025 size)
TEXTURE2D_FLOAT(_FrCurve);        // a row per zone: steps of money at rank t, for the year shown
TEXTURE2D_ARRAY(_FrCrest);        // how far a place stands above its surroundings: 0 a hollow, .5 even ground, 1 a crest; the sun on it, .5 flat ground
SAMPLER(sampler_FrCrest);
float4 _FrTile[FR_TILES];         // centre x, centre z, half side (2025 size), growth against 2025
float4 _FrZone[FR_TILES];         // zone row, brightness (a lens or a chosen land dims the others), chosen 0..1, -
float4 _FrLaw;                    // height of a step, texels a side of a tile, texels of a curve, rank at the curve's end
float4 _FrView;                   // focus x, focus z, distance of the camera from it, pixels per unit at distance 1
float4 _FrLook;                   // vertical exaggeration, share of the depth of debt that is drawn, haze start, haze end (camera distance)
float4 _FrShow;                   // whole frontier's alpha, people, how loose the ground is 0..1 (a year that has not happened), seconds
float4 _FrCrowd;                  // side of one person's patch, how far the close lights reach from the focus, strength of the painted crowd, -
float4 _FrClose;                  // the close square of ground: half side (0: none), share of even spacing, cells a side; the rank where the ground gives out
float4 _FrSea;                    // where the sea stands in steps, how far it is raised 0..1, true height 0..1, the goal in steps (0: none)

uint FrBits(int x, int y, uint seed)
{
    uint h = (uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u ^ seed * 0xC2B2AE3Du;
    h ^= h >> 15; h *= 0x2C1B3C6Du;
    h ^= h >> 12; h *= 0x297A2D39u;
    h ^= h >> 15;
    return h;
}

float FrHash(int x, int y, uint seed) { return FrBits(x, y, seed) * (1.0 / 4294967296.0); }

// Value noise from -.5 to .5.
float FrNoise(float2 p, uint seed)
{
    int2 i = (int2)floor(p);
    float2 f = p - floor(p);
    f = f * f * f * (f * (f * 6 - 15) + 10);
    float a = lerp(FrHash(i.x, i.y, seed), FrHash(i.x + 1, i.y, seed), f.x);
    float b = lerp(FrHash(i.x, i.y + 1, seed), FrHash(i.x + 1, i.y + 1, seed), f.x);
    return lerp(a, b, f.y) - 0.5;
}

// Ruggedness finer than the stored field; waves shorter than a few pixels (fine = a pixel in world units) are left out.
float FrDetail(float2 p, float fine)
{
    float sum = 0, l = FR_DETAIL_LENGTH, a = FR_DETAIL_RANK;
    for (int o = 0; o < FR_DETAIL_OCTAVES; o++)
    {
        float k = saturate(l / max(fine * 7, 1e-9) - 0.5);
        if (k <= 0) break;
        sum += k * a * FrNoise(p / l, (uint)o + 11u);
        l *= FR_DETAIL_RATIO;
        a *= FR_DETAIL_RATIO;
    }
    return sum;
}

float2 FrTexel(int tile, int x, int y)
{
    int n = (int)_FrLaw.y - 1;
    return LOAD_TEXTURE2D_ARRAY_LOD(_FrLand, int2(clamp(x, 0, n), clamp(y, 0, n)), tile, 0).rg;
}

// Rank and coast distance at a place of a tile (world units from its centre), by a cubic spline in full precision: the
// sampler's 8-bit weights would cut the ground into terraces close up.
float2 FrRank(int tile, float2 m, float fine)
{
    float4 q = _FrTile[tile];
    float2 p = (m / (q.z * q.w) * 0.5 + 0.5) * _FrLaw.y - 0.5;
    float2 i = floor(p), f = p - i, f2 = f * f, f3 = f2 * f, g = 1 - f;
    float2 w[4];
    w[0] = g * g * g / 6;
    w[1] = (3 * f3 - 6 * f2 + 4) / 6;
    w[2] = (-3 * f3 + 3 * f2 + 3 * f + 1) / 6;
    w[3] = f3 / 6;
    float2 r = 0;
    for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            r += w[x].x * w[y].y * FrTexel(tile, (int)i.x + x - 1, (int)i.y + y - 1);
    r.y *= q.w;
    r.x = max(0, r.x + FrDetail(m / q.w, fine) * saturate(r.x * 2));
    return r;
}

// How much light a place gets for standing above or below its surroundings: <low> in a hollow, 1 on even ground, <high> on a
// crest (x); and from the sun, 1 on flat ground, about 2 on a slope that faces it, little in a range's shadow (y). Among
// people there is no such thing any more: all have the same.
float2 FrLight(int tile, float2 m, float low, float high)
{
    float4 q = _FrTile[tile];
    float2 c = SAMPLE_TEXTURE2D_ARRAY_LOD(_FrCrest, sampler_FrCrest, m / (q.z * q.w) * 0.5 + 0.5, tile, 0).rg;
    float k = c.x < 0.5 ? lerp(low, 1, c.x * 2) : lerp(1, high, c.x * 2 - 1);
    return lerp(1, float2(k, c.y * 2), smoothstep(0.012, 0.12, _FrView.z));
}

// How far the camera is out: 0 inside a land, 1 where the whole world is in sight.
float FrAfar() { return smoothstep(0.8, 6, _FrView.z); }

// Steps of money (ten times more each) at a rank in a zone.
float FrSteps(int zone, float rank)
{
    float x = clamp(rank / _FrLaw.w, 0, 0.99999) * (_FrLaw.z - 1);
    int i = (int)x;
    float a = LOAD_TEXTURE2D_LOD(_FrCurve, int2(i, zone), 0).r;
    float b = LOAD_TEXTURE2D_LOD(_FrCurve, int2(i + 1, zone), 0).r;
    return lerp(a, b, x - i);
}

// The rank the ground itself reaches; people who own more float above it (FrontierLaw.GroundRank).
float FrGroundRank(float rank)
{
    float over = rank - _FrClose.w + 1.1;
    return over <= 0 ? rank : _FrClose.w - 1.1 * exp(-over / 1.1);
}

float FrGroundSteps(int zone, float rank) { return FrSteps(zone, FrGroundRank(rank)); }

// A height in steps as it is drawn. Steps of ten flatter the top; at true height every dollar is as high as the next, and five
// trillion of them reach the tenth step (FrontierLaw.Shown).
float FrShown(float steps)
{
    float t = _FrSea.z;
    steps *= steps < 0 ? _FrLook.y : 1;
    return t <= 0 ? steps : lerp(steps, sign(steps) * (pow(10, abs(steps)) - 1) * 2e-9, t);
}

float FrHeight(float steps) { return FrShown(steps) * _FrLaw.x * _FrLook.x; }

// Points and lines are reckoned in pixels of a screen 1080 high (or wide, held upright): a finer one shows the same picture.
float FrDots() { return max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

// World units a pixel covers at a point of frontier space.
float FrPixel(float3 p)
{
    float3 ws = TransformObjectToWorld(p);
    return max(distance(ws, GetCameraPositionWS()), 1e-6) / _FrView.w;
}

// The same near the focus before the ground's height is known: the focus lies on the ground, so its distance is about right.
float FrPixelNear(float2 xz)
{
    float2 d = xz - _FrView.xy;
    return sqrt(dot(d, d) + _FrView.z * _FrView.z) / _FrView.w;
}

// The finest wave the close square of ground can carry at a place: what stands on it must leave out the same ones, or it sinks in.
float FrFine(float2 xz)
{
    float px = FrPixelNear(xz);
    if (_FrClose.x <= 0) return px;
    float2 r = saturate(abs(xz - _FrView.xy) / _FrClose.x), e = pow(r, 0.4);
    for (int k = 0; k < 3; k++)
        e -= (_FrClose.y * e + (1 - _FrClose.y) * e * e * e - r) / (_FrClose.y + 3 * (1 - _FrClose.y) * e * e);
    float2 wide = _FrClose.y + 3 * (1 - _FrClose.y) * e * e;
    return max(px, 0.35 * _FrClose.x / _FrClose.z * max(wide.x, wide.y));
}

// Whether the light of a place belongs to someone who lives on what they own: more of them the higher it is, all of them from
// two million dollars. Blue and gold mix on the slope between; no light is half of each.
float FrOwner(float steps, float chance) { return step(chance, smoothstep(2.55, 3.3, steps)); }

// The ground's colour by height: deep blue where people live on what they earn, pale toward the third step, gold above it.
// It stays dark: the people on it are the picture, the ground is the body that hides what lies behind it.
float3 FrTint(float h)
{
    float3 c = lerp(float3(0.004, 0.008, 0.020), float3(0.006, 0.015, 0.050), smoothstep(-0.2, 0.7, h));
    c = lerp(c, float3(0.011, 0.030, 0.105), smoothstep(0.6, 1.7, h));
    c = lerp(c, float3(0.030, 0.056, 0.150), smoothstep(1.7, 2.5, h));
    c = lerp(c, float3(0.070, 0.062, 0.096), smoothstep(2.45, 2.95, h));
    c = lerp(c, float3(0.180, 0.112, 0.040), smoothstep(2.9, 3.5, h));
    c = lerp(c, float3(0.300, 0.190, 0.056), smoothstep(3.6, 5.0, h));
    // among people the ground steps back further, and from afar the people draw it
    return c * lerp(0.26, 1, smoothstep(0.008, 0.6, _FrView.z)) * lerp(1, 0.62, smoothstep(2, 7, _FrView.z));
}

// A place of a tile in frontier space at a height in steps.
float3 FrPlace(int tile, float2 m, float steps)
{
    return float3(_FrTile[tile].x + m.x, FrHeight(steps), _FrTile[tile].y + m.y);
}

// 0 on dry land, 1 a third of a step under the sea.
float FrUnder(float steps) { return saturate((_FrSea.x - steps) * 3 + 0.02); }

float FrHaze(float3 ws)
{
    float d = distance(ws, GetCameraPositionWS());
    return saturate((d - _FrLook.z) / max(_FrLook.w - _FrLook.z, 1e-4));
}

#endif
