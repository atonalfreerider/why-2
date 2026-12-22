#ifndef WHY_PERSON_INCLUDED
#define WHY_PERSON_INCLUDED

// One person in the river: what its shaders share. Everything is in metres of the person: x to their right, y up, z upstream, where they
// look; the river has its own zero in the middle of the head it runs through. The laws are those of PersonLaw.cs; small tables say the rest:
// a column for each of the hundred strands and the course of the river from the head to the crown it comes from.

TEXTURE2D_FLOAT(_PnStrand);  // 100 columns. 0: rest (part of the breadth), tier, chance, how much it stays; 1: the fingertip it goes out at, its lane in the arm; 2: which hand, chance, where its spring is: up, across; 3: where a blade catches it, across and up from the middle of the ring
TEXTURE2D_FLOAT(_PnCourse);  // 0: the middle, breadth as a part of its own; 1: to the right, light; 2: nearer to the eye by, -, -, -
TEXTURE2D_FLOAT(_PnArm);     // eleven places from the mind to the fingers (the first and the last are each strand's own), for each hand: 0 and 1 the right one's middle and side, 2 and 3 the left one's
float4 _PnShow;              // how much of the stage is there, metres of the course that the table holds: from, to; 1 on a phone
float4 _PnRock[32];          // others whose heads the river goes through: across, along, how much of them is there, how high their head is
float _PnRocks;
float _WhyFlowTime;

#define PN_MATTER float3(1.0, 0.10, 0.06)
#define PN_LIFE float3(0.16, 1.0, 0.22)
#define PN_MIND float3(0.20, 0.42, 1.0)
#define PN_GOLD float3(1.0, 0.68, 0.22)
#define PN_KEPT (PN_MIND * 0.93 + 0.055)
#define PN_WHITE float3(0.93, 0.96, 1.0)
#define PN_COURSE 256
#define PN_ARM 11

float3 PnTier(float t) { return t < 0.5 ? PN_MATTER : t < 1.5 ? PN_LIFE : PN_MIND; }

float PnHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float3 PnHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

// three chances for a number that stay the same for ever, without a pattern between neighbours (Jarzynski, Olano)
float3 PnDice(uint i, uint k)
{
    uint3 v = uint3(i, k, 0x9E3779B9u) * 1664525u + 1013904223u;
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    return float3(v >> 8u) / 16777216.0;
}

// a motion that repeats so many times a second and does not jump when the flow clock starts over
float PnRun(float rate) { return frac(_WhyFlowTime * (floor(rate * 4096 + 0.5) / 4096)); }

// the chance of a crossing of a grid, in whole numbers: fractions round differently from the two sides of a cell, and there the water would break
float PnKnot(int2 i)
{
    uint2 v = (uint2)i * uint2(1597334677u, 3812015801u);
    return (((v.x ^ v.y) * 1597334677u) >> 8u) / 16777216.0;
}

float PnNoise(float2 p)
{
    float2 c = floor(p), f = p - c;
    int2 i = (int2)c;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(PnKnot(i), PnKnot(i + int2(1, 0)), f.x), lerp(PnKnot(i + int2(0, 1)), PnKnot(i + 1), f.x), f.y) * 2 - 1;
}

// how high the water stands there
float PnRipple(float2 p)
{
    float t = _WhyFlowTime;
    return 0.010 * PnNoise(p * float2(2.1, 1.1) + float2(3.1, t * 0.6)) + 0.006 * PnNoise(p * float2(5.5, 3.0) + float2(9.7, t * 1.7));
}

// pixels one metre covers at a place in clip space
float PnPixels(float4 clip) { return abs(UNITY_MATRIX_P._m11) * 0.5 * _ScreenParams.y * length(UNITY_MATRIX_M._m00_m10_m20) / max(clip.w, 1e-5); }

// how much larger than on a screen 1080 high a point must be to look the same
float PnDot() { return max(0.8, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

struct PnBed
{
    float3 at, side;
    float wide, light, near;
};

PnBed PnCourseAt(float u)
{
    float f = saturate((u - _PnShow.y) / (_PnShow.z - _PnShow.y)) * (PN_COURSE - 1);
    int i = min((int)f, PN_COURSE - 2);
    float t = f - i;
    float4 a = lerp(LOAD_TEXTURE2D_LOD(_PnCourse, int2(i, 0), 0), LOAD_TEXTURE2D_LOD(_PnCourse, int2(i + 1, 0), 0), t);
    float4 b = lerp(LOAD_TEXTURE2D_LOD(_PnCourse, int2(i, 1), 0), LOAD_TEXTURE2D_LOD(_PnCourse, int2(i + 1, 1), 0), t);
    PnBed o;
    o.at = a.xyz;
    o.wide = a.w;
    o.side = b.xyz;
    o.light = b.w;
    o.near = lerp(LOAD_TEXTURE2D_LOD(_PnCourse, int2(i, 2), 0), LOAD_TEXTURE2D_LOD(_PnCourse, int2(i + 1, 2), 0), t).x;
    return o;
}

// a soft way through the places of an arm, 0 in the mind, 1 at the fingers. v: the lane, -1 to 1; start: where the strand goes through the head
float3 PnArmPlace(int k, int hand, float v, int strand, float3 start)
{
    if (k < 0) return start + float3(0, 0, 0.12); // it came from ahead
    if (k == 0) return start;
    int row = (1 - hand) * 2, m = min(k, PN_ARM - 2);
    float3 at = LOAD_TEXTURE2D_LOD(_PnArm, int2(m, row), 0).xyz + LOAD_TEXTURE2D_LOD(_PnArm, int2(m, row + 1), 0).xyz * v;
    if (k < PN_ARM - 1) return at;
    float3 tip = LOAD_TEXTURE2D_LOD(_PnStrand, int2(strand, 1), 0).xyz;
    return k == PN_ARM - 1 ? tip : tip + 0.5 * (tip - at);
}

float3 PnArmAt(float r, int hand, float v, int strand, float3 start)
{
    float f = saturate(r) * (PN_ARM - 1);
    int i = min((int)f, PN_ARM - 2);
    float t = f - i;
    float3 a = PnArmPlace(i - 1, hand, v, strand, start), b = PnArmPlace(i, hand, v, strand, start), c = PnArmPlace(i + 1, hand, v, strand, start), d = PnArmPlace(i + 2, hand, v, strand, start);
    return 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
}

#define PN_WORDS 20
float4 _PnWords[PN_WORDS]; // where words stand: middle, half of their breadth and height, parts of the screen from its lower left corner
float _PnHush[PN_WORDS];   // how much each of them asks for quiet, 0 to 1

// how much of its light something keeps that is seen behind words, if it would lose so much of it right under them
float PnUnder(float4 clip, float most)
{
    float2 p = clip.xy / max(clip.w, 1e-5) * 0.5 + 0.5;
    if (_ProjectionParams.x < 0) p.y = 1 - p.y;
    float2 px = _ScreenParams.xy / PnDot();
    float under = 0;
    for (int i = 0; i < PN_WORDS; i++)
    {
        float2 d = max(abs(p - _PnWords[i].xy) - _PnWords[i].zw, 0) * px;
        under = max(under, _PnHush[i] * exp(-dot(d, d) / 420));
    }

    return 1 - most * under;
}

// the depth a place would have if it lay so many metres nearer to the eye: light that shines through what is before it
float PnNearer(float4 clip, float3 at, float by)
{
    float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
    float4 n = TransformObjectToHClip(at + normalize(eye - at) * min(by, 0.6 * distance(eye, at)));
    return n.z / n.w * clip.w;
}

// the light of the specks a skin is made of: one in every cell so wide (metres) that it runs through, round on the screen. rest: where on the skin
float PnSpecks(float3 rest, float s)
{
    float3 dx = ddx(rest), dy = ddy(rest), across = cross(dx, dy);
    float g11 = dot(dx, dx), g12 = dot(dx, dy), g22 = dot(dy, dy), det = max(g11 * g22 - g12 * g12, 1e-18), px = sqrt(max(g11, g22));
    float sum = 0, dots = PnDot(), fine = saturate(2.0 - px * 2 / s);
    if (fine > 0)
    {
        float3 n0 = across / max(length(across), 1e-12), b = floor(rest / s - 0.5);
        for (int k = 0; k < 8; k++)
        {
            float3 at = b + float3(k & 1, (k >> 1) & 1, k >> 2), h = PnHash3(at);
            float3 d = (at + 0.5 + 0.8 * (h - 0.5)) * s - rest;
            float r1 = dot(dx, d), r2 = dot(dy, d);
            float a = (g22 * r1 - g12 * r2) / det, e = (g11 * r2 - g12 * r1) / det;
            sum += abs(dot(d, n0)) < 0.5 * s ? exp(-(a * a + e * e) / (0.42 * dots * dots)) * (0.5 + 0.9 * h.x) : 0;
        }
    }

    // too far off to see single ones: their mean light
    return lerp(min(0.95, 1.25 * px * px / (s * s)), sum, fine);
}

#endif
