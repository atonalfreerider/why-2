#ifndef WHY_PERSON_INCLUDED
#define WHY_PERSON_INCLUDED

// One person in the river: what its shaders share. Everything is in metres of the person: x to their right, y up from the water,
// z upstream, where they look. The laws are those of PersonLaw.cs; two small tables say the rest: a column for each of the hundred
// strands (which hand it meets, how far it is on its way there) and the course of the river from the body to the crown it comes from.

TEXTURE2D_FLOAT(_PnStrand);  // 100 columns. 0: rest (part of the breadth), tier, chance, how much it stays; 1: the finger it meets, its lane in the arm; 2: which hand, chance, where it would run at the finger, its spring; 3 and 4: its way along that finger
TEXTURE2D_FLOAT(_PnCourse);  // 0: the middle, breadth as a part of its own; 1: to the right, light; 2: nearer to the eye by, -, -, -
TEXTURE2D_FLOAT(_PnArm);     // eleven places from the fingertips to the heart (the first three are each strand's own), for each hand: 0 and 1 the right one's middle and side, 2 and 3 the left one's
float4 _PnShow;              // how much of the stage is there, metres of the course that the table holds: from, to; 1 on a phone
float4 _PnRock[32];          // others who stand in the river: across, along, half breadth (0: nobody)
float _PnRocks;
float _WhyFlowTime;

#define PN_MATTER float3(1.0, 0.10, 0.06)
#define PN_LIFE float3(0.16, 1.0, 0.22)
#define PN_MIND float3(0.20, 0.42, 1.0)
#define PN_GOLD float3(1.0, 0.68, 0.22)
#define PN_KEPT (PN_MIND * 0.93 + 0.055)
#define PN_WHITE float3(0.93, 0.96, 1.0)
#define PN_COURSE 256
#define PN_OVER 0.003 // metres over a fingertip at which a strand meets it (PersonRiver.Over)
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

float2 PnRoot(float2 z)
{
    float m = length(z);
    return float2(sqrt(max(0, 0.5 * (m + z.x))), sqrt(max(0, 0.5 * (m - z.x))) * (z.y < 0 ? -1 : 1));
}

// the way of slow water round a body in a channel (PersonLaw.Round): the place of the strand that rests at s, phi along it: x across, y upstream
float2 PnRound(float s, float phi, float bed)
{
    // at the very bank the steps between the numbers of a shader are too coarse for this: there a strand runs beside its neighbour
    float bank = s - clamp(s, -0.47 * bed, 0.47 * bed);
    s -= bank;
    float k = 3.14159265 / bed, al = 0.19 * k, most = 9 / k, a = min(phi, most) * k, b = s * k;
    float e = exp(a), n = 1 / e, shr = 0.5 * (e - n) * cos(b), shi = 0.5 * (e + n) * sin(b), ca = cos(al), sa = sin(al);
    float2 z = PnRoot(float2(ca * ca * (shr * shr - shi * shi) - sa * sa, ca * ca * 2 * shr * shi));
    z *= z.y * s < 0 ? -1 : 1;
    float2 w = z + PnRoot(float2(z.x * z.x - z.y * z.y + 1, 2 * z.x * z.y));
    return float2(atan2(w.y, w.x), log(length(w))) / k + float2(bank, max(0, phi - most));
}

// how far the others who stand in it push a strand aside: each by how near it rests to them, so that it bends softly round one after the other
float PnAside(float s, float u)
{
    float off = 0;
    int n = (int)_PnRocks;
    for (int i = 0; i < n; i++)
    {
        float4 r = _PnRock[i];
        float d = s - r.x, q = (u - r.y) / (2.4 * r.z), g = r.z * r.z * exp(-q * q);
        off += (d < 0 ? -1 : 1) * (sqrt(d * d + g) - abs(d));
    }

    return off;
}

// where a strand is: s where it rests (metres from the middle), p along it (metres upstream; below 0 behind the body). body: how much of somebody stands there
float2 PnWay(float s, float p, float bed, float body)
{
    if (abs(s) < 1e-4) s = 1e-4;
    float2 o;
    if (p >= 0)
    {
        o = PnRound(s, max(p, 1e-4), bed);
        o = lerp(float2(s, p), o, body);
    }
    else
    {
        float x0 = PnRound(s, 1e-4, bed).x;
        o = float2(lerp(s, x0 + (s - x0) * (1 - exp(-pow(abs(p) / 0.57, 1.6))), body), p);
    }

    if (_PnRocks > 0.5) o.x += PnAside(s, o.y);
    return o;
}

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

// a soft way through the places of an arm, 0 at the fingertip, 1 at the heart. v: the lane, -1 to 1; before: where it comes from
float3 PnArmPlace(int k, int hand, float v, int strand, float3 before)
{
    float3 at = before;
    if (k >= 0 && k < 3) at = LOAD_TEXTURE2D_LOD(_PnStrand, int2(strand, k == 0 ? 1 : k + 2), 0).xyz + float3(0, k == 0 ? PN_OVER : 0, 0);
    else if (k >= 3)
    {
        int row = (1 - hand) * 2;
        k = min(k, PN_ARM - 1);
        at = LOAD_TEXTURE2D_LOD(_PnArm, int2(k, row), 0).xyz + LOAD_TEXTURE2D_LOD(_PnArm, int2(k, row + 1), 0).xyz * v;
    }

    return at;
}

float3 PnArmAt(float r, int hand, float v, int strand, float3 before)
{
    float f = saturate(r) * (PN_ARM - 1);
    int i = min((int)f, PN_ARM - 2);
    float t = f - i;
    float3 a = PnArmPlace(i - 1, hand, v, strand, before), b = PnArmPlace(i, hand, v, strand, before), c = PnArmPlace(i + 1, hand, v, strand, before), d = PnArmPlace(i + 2, hand, v, strand, before);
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
