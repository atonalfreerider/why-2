#ifndef WHY_CHLAW_INCLUDED
#define WHY_CHLAW_INCLUDED

#include "WhyLeaf.hlsl"

// The stage on which a law plays (ChainLawStage.cs): plants, their leaves, the scales of a cup, what falls and flies. Everything
// follows from one number, the moment of the play. The stage is a space of its own: x right, y up from its ground, z away.

TEXTURE2D_FLOAT(_ClPlant); // a column for each plant, written every frame
TEXTURE2D_FLOAT(_ClBlade); // a column for each blade, written once for a law
TEXTURE2D_FLOAT(_ClTwig);  // a column for each twig, written once for a law
TEXTURE2D_FLOAT(_ClFall);  // a column for each stream that falls through the air
float4 _ClTime;   // the moment of the play (0 to 1), how much of the stage is there, how many blades there are, how many twigs
float4 _ClLamp;   // the gold that shines on what stands near it: where, how strong
float4 _ClEarth;  // half its breadth, how deep it reaches to the back, how much of it there is, how many streams fall
float4 _ClHeave;  // a wave through the ground: where it begins, how far it has run, how high it is, how long
float4 _ClMore;   // how strongly the wind blows here, the shade under a great crown (where its middle is, how broad, how dark)

float4 _ClRift;   // where the ground breaks open and how wide; the height under which it is dusk, and how dark
float4 _ClFeet;   // how many of the plants are so large that grass stands round their feet, how many grains there are for it
float4 _ClMoves;  // how far the ground lies above its place (below it: less than 0); over how much of the height the light goes out under the canopy

struct ClPlant
{
    float3 foot, bend, top; // its stem runs from the foot past the bend to the top
    float r0, r1;           // half its breadth below and above
    float there;            // it is drawn at all, and how much of it
    float light, sap, dry;  // how bright; how much runs down in it; how far it has withered
    float3 works;           // what it is made of
    float wide, high;       // half the breadth and half the height of its crown
    float lift, leaf;       // how high the middle of the crown lies over the top of the stem; how large its leaves are, of what they are
    float slide, shake;     // how far its bark has run down; how far it is thrown to the side
    float flare;            // how much broader its top is, where it carries a cup
    float knots;            // units from one knot in its bark to the next; 0: it has none
    float open;             // how far the light comes into its crown, 1: no leaf stands in the shade of another
};

float3 ClGust(float3 at, float key, float much)
{
    float w = _ClMore.x * (0.6 + 0.8 * ChWind(at)) * much;
    return float3(ChSway(key * 0.37, 5) + 0.5 * ChSway(key * 0.71, 9), 0, 0.6 * ChSway(key * 0.53, 7)) * w;
}

// how high the ground is thrown at a place, and how it leans there
float2 ClGround(float x)
{
    // one swell after the other, the first the highest
    float w = max(_ClHeave.w, 1e-3), k = (abs(x - _ClHeave.x) - _ClHeave.y) / w, l = k + 2.3, a = _ClHeave.z * exp(-k * k), b = 0.55 * _ClHeave.z * exp(-l * l);
    return float2(a + b, -2 / w * (k * a + l * b) * sign(x - _ClHeave.x));
}

ClPlant ClPlantOf(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 1), 0), c = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 2), 0);
    float4 d = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 3), 0), e = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 4), 0), f = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 5), 0), g = LOAD_TEXTURE2D_LOD(_ClPlant, int2(i, 6), 0);
    ClPlant p;
    p.foot = a.xyz; p.r0 = a.w;
    p.bend = b.xyz; p.r1 = b.w;
    p.top = c.xyz; p.there = c.w;
    p.light = d.x; p.sap = d.y; p.dry = d.z; p.shake = d.w;
    p.works = e.xyz; p.slide = e.w;
    p.wide = f.x; p.high = f.y; p.lift = f.z; p.leaf = f.w;
    p.flare = g.x; p.knots = g.y; p.open = g.z;
    float2 ground = ClGround(p.foot.x);
    float tall = max(0, p.top.y - p.foot.y);
    float lean = p.shake - 0.55 * ground.y * tall;
    // what stands at the edge does not lean out of the picture
    lean *= 1 - 0.6 * smoothstep(0.45, 0.80, p.foot.x * sign(lean) / max(_ClEarth.x, 0.1));
    float3 off = ClGust(p.top, i + 0.3, tall) + float3(lean, ground.x, 0);
    p.foot.y += ground.x;
    p.bend += off * float3(0.30, 1, 0.30);
    p.top += off;
    return p;
}

// a place on its stem (0: the foot, 1: the top) and the way it runs there
float3 ClStem(ClPlant p, int i, float u, out float3 d)
{
    float v = 1 - u, tall = max(p.top.y - p.foot.y, 1e-3), k = sin(3.14159 * u);
    float3 q = v * v * p.foot + 2 * u * v * p.bend + u * u * p.top;
    d = 2 * v * (p.bend - p.foot) + 2 * u * (p.top - p.bend);
    float turn = 4.4 * u + i * 1.7;
    q.x += 0.030 * tall * sin(turn) * k;
    q.z += 0.020 * tall * cos(turn * 1.3) * k;
    d.x += 0.030 * tall * 4.4 * cos(turn) * k;
    d = normalize(d + float3(0, 1e-4, 0));
    return q;
}

// the way from the middle of a stem to its outside at the turn a, where it stands upright
float3 ClSide(float a) { return float3(0.98, 0, -0.20) * cos(a) + float3(0.20, 0, 0.98) * sin(a); }

// half its breadth there, on the side that lies at the turn a: it goes into the ground in a few strong roots, and narrows under its crown
float ClBroad(ClPlant p, int i, float u, float a)
{
    float tall = max(p.top.y - p.foot.y, 1e-3), root = 0.5 + 0.5 * cos(5 * a + 2.3 * i + 0.8 * sin(2 * a + i));
    return lerp(p.r0, p.r1, smoothstep(0, 1, u)) * (1 + (0.18 + 1.25 * root * root) * exp(-u * tall / max(1.7 * p.r0, 0.02))) * (1 + 0.05 * sin(3 * a + 7 * u + i)) * lerp(1, 0.80, smoothstep(0.86, 1, u)) * (1 + p.flare * exp(-(1 - u) * tall / 0.080));
}

// the light that gold throws on a surface that looks along n
float ClGolden(float3 at, float3 n)
{
    float3 way = _ClLamp.xyz - at;
    float far = max(dot(way, way), 0.02);
    return _ClLamp.w * saturate(0.25 + 0.75 * dot(n, way) / sqrt(far)) / (1 + 3.2 * far);
}

// how dark it is under a great crown, 0 to 1
float ClShade(float3 at)
{
    if (_ClMore.w <= 0) return 0;
    float k = (at.x - _ClMore.y) / max(_ClMore.z, 1e-3);
    return _ClMore.w * smoothstep(1.15, 0.7, abs(k));
}

// where the ground has been left behind, all that comes up from there comes out of the dark: nothing of it runs through the words at the foot
float ClDeep(float y) { return _ClMoves.x < 0 ? smoothstep(-0.46, -0.06, y) : 1; }

// the light at a height: under the canopy it is dusk
float ClDusk(float y) { return (1 - _ClRift.w * smoothstep(_ClRift.z + 0.4 * _ClMoves.y, _ClRift.z - 0.6 * _ClMoves.y, y)) * ClDeep(y); }

// what a blade is made of: 0 to 2 the tiers, 3 gold, 4 the steel of a state, 5 withered, 6 white
float3 ClInkOf(int kind)
{
    return kind <= 2 ? ChLeafTier(kind) : kind == 3 ? CH_LEAF_GOLD : kind == 4 ? float3(0.42, 0.48, 0.56) : kind == 5 ? float3(0.16, 0.12, 0.085) : float3(0.88, 0.90, 0.94);
}

// how far something has fallen that runs down a stem, unbroken when the clock begins again
float ChFlowOf(float key) { return _ChShow.w * round((0.30 + 0.16 * key) * 4096) / 4096; }

float ClPixels() { return max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

#endif
