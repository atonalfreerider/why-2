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
float4 _FrZone[FR_TILES];         // zone row, brightness (a lens or a chosen land dims the others), how much wider than all others its people stand in 2025, side of one of their patches now
float4 _FrLaw;                    // height of a step, texels a side of a tile, texels of a curve, rank at the curve's end
float4 _FrView;                   // focus x, focus z, distance of the camera from it, pixels per unit at distance 1
float4 _FrLook;                   // vertical exaggeration, share of the depth of debt that is drawn, haze start, haze end (camera distance)
float4 _FrShow;                   // whole frontier's alpha, people, how loose the ground is 0..1 (a year that has not happened), seconds
float4 _FrCrowd;                  // the side of a patch by which it is reckoned for how many a light stands, the same for all lands; how far the close lights reach from the focus, strength of the painted crowd, -
float4 _FrClose;                  // the close square of ground: half side (0: none), share of even spacing, cells a side; the rank where the ground gives out
float4 _FrSea;                    // where the sea stands in steps, how far it is raised 0..1, true height 0..1, the goal in steps (0: none)
float _FrHold[FR_TILES];          // by zone row: the steps of money that its share of the world's power is coloured like (FrontierGroundLayer)
float _FrHeld;                    // how far the lands are coloured by that share instead of by what their people own, 0..1
float _FrMost;                    // the steps of money above which the land's colour rises no further: under the Attention lens no land is gold
float4 _FrGlobe;                  // x: globe wrap 0..1 (0 = flat West-to-East, 1 = 3D sphere), y: spin rad, z: radius, w: spikes scale 0..1

// Exact GPU mirror of FrontierGlobe.Wrap: wraps frontier space smoothly between flat West-to-East (0) and 3D Earth globe (1).
float3 FrGlobePos(float3 p)
{
    float k = saturate(_FrGlobe.x);
    if (k <= 0.0001) return p;
    float spin = _FrGlobe.y * k;
    float R = _FrGlobe.z;
    float dx = p.x - 0.35, dz = p.z - 0.05;
    float uLon = clamp(dx / 6.2, -1.0, 1.0) * 3.14159265;
    float uLat = clamp(dz / 3.0, -1.0, 1.0) * 1.15;

    float ang = k * uLon + spin;
    float rArc = 6.2 / max(k * 3.14159265, 1e-4);
    float bendZ = (1.0 - cos(ang)) * min(rArc, R * 1.8);
    float3 peelP = float3(
        0.35 + sin(ang) * lerp(rArc, R, k * k),
        p.y + k * 0.35 * sin(uLat) * R + k * (1.0 - k) * 0.85,
        0.05 + dz * lerp(1.0, 0.45, k) + bendZ * 0.65);

    float lon = uLon + spin;
    float r = R + p.y * 0.50;
    float3 center = float3(0.35, R * 0.92, 0.05 - 0.15);
    float3 sphereP = center + r * float3(cos(uLat) * sin(lon), sin(uLat), -cos(uLat) * cos(lon));

    float om = 1.0 - k;
    return om * om * p + 2.0 * om * k * peelP + k * k * sphereP;
}

float3 FrGlobeNormal(float3 p, float3 flatN)
{
    float k = saturate(_FrGlobe.x);
    if (k <= 0.0001) return flatN;
    float3 center = float3(0.35, _FrGlobe.z * 0.92, 0.05 - 0.15);
    float3 radN = normalize(FrGlobePos(p) - center);
    return normalize(lerp(flatN, radN, smoothstep(0.15, 0.95, k)));
}

// The clock's three tiers say what a thing is made of, and on the map nothing but goods on their way and what lies open wears them. The same
// numbers as in the network of causes (WhyMountain.hlsl), and as light: green held back until none outshines the others, yet a step lighter
// than red, which is how the color-blind tell the two apart. Gold and steel.
#define FR_MATTER float3(1.0, 0.10, 0.06)
#define FR_LIFE float3(0.16, 1.0, 0.22)
#define FR_MIND float3(0.20, 0.42, 1.0)
#define FR_GOLD float3(1.0, 0.48, 0.055)
#define FR_STEEL float3(0.58, 0.64, 0.72)
float3 FrTierLight(int t) { return t == 0 ? FR_MATTER : t == 1 ? FR_LIFE * 0.78 : FR_MIND; }

// What a light is coloured by is what its height says: dark grey below $1,000, mid grey at $10,000, pale grey at $100,000, pale gold near
// $600,000, gold from $1 million, smoothly between by the logarithm. The knots are those amounts in steps; the colours are the ones the eye
// is to see, here as linear light (FrontierLaw.Wealth has them as they are written).
float3 FrWealth(float steps)
{
    float3 c = lerp(float3(0.064, 0.069, 0.084), float3(0.178, 0.195, 0.224), saturate((steps - 0.30) / 0.74));
    c = lerp(c, float3(0.479, 0.495, 0.523), saturate((steps - 1.04) / 0.96));
    c = lerp(c, float3(0.891, 0.692, 0.319), saturate((steps - 2.00) / 0.78));
    return lerp(c, FR_GOLD, saturate((steps - 2.78) / 0.22));
}

// The colour of what stands on a land: that of what its people own, or, where one asks who holds power, that of its share.
float3 FrLit(int zone, float steps) { return FrWealth(lerp(min(steps, _FrMost), _FrHold[zone], _FrHeld)); }

// The most seen are gold, by how many watch them (steps of followers): 150 million and more, pale gold at 80, pale grey at 30, mid grey at 10.
float3 FrSeen(float steps) { return FrWealth(3 - (8.18 - steps) * 1.7); }

// A place's folds and the works of its people are laid out as if everyone had the same room: this much is one unit of that in a tile (FrontierLand.Even).
float FrEven(int tile) { return _FrTile[tile].w * _FrZone[tile].z; }

// How far off a coast the seabed reaches; round an islet less.
float FrShelf(int tile) { return 0.055 * min(1, _FrTile[tile].w); }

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
    float even = FrEven(tile);
    r.x = max(0, r.x + FrDetail(m / even, fine / even) * saturate(r.x * 2));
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

// Owners: gold from a million dollars on, nowhere below it.
float FrOwner(float steps) { return step(3.0, min(steps, _FrMost)); }

// The ground's colour by height: dark neutral grey, a little less deep the higher it lies, dark gold where a million dollars begins. The people
// on it are the picture, the ground is the body that hides what lies behind it.
float3 FrTint(float h)
{
    h = min(h, _FrMost);
    float3 c = lerp(float3(0.0088, 0.0090, 0.0098), float3(0.0140, 0.0145, 0.0156), smoothstep(-0.2, 1.2, h));
    c = lerp(c, float3(0.030, 0.031, 0.034), smoothstep(1.2, 2.9, h));
    c = lerp(c, float3(0.130, 0.080, 0.028), smoothstep(2.95, 3.35, h));
    c = lerp(c, float3(0.300, 0.190, 0.056), smoothstep(3.5, 5.0, h));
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
