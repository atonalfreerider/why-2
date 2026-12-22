#ifndef WHY_MOAT_INCLUDED
#define WHY_MOAT_INCLUDED

#include "WhyLeaf.hlsl"

// A cup of scales round a neck: a row for each year a rival with enough money would need to get in. What keeps them out most is the
// rim and the largest part of it. MoatForm in MoatCup.cs is the same shape for whoever has to know where its wall runs.

#define MO_STEEL float3(0.30, 0.42, 0.62)
#define MO_NAME float3(0.72, 0.75, 0.84)
#define MO_MONEY float3(0.90, 0.47, 0.10)
#define MO_BARE float3(0.36, 0.29, 0.24)

struct MoCup
{
    float3 foot, up;    // the middle of its lowest edge, and which way it opens
    float rows, row;    // how many rows it has, how high each of them is
    float wide, neck;   // half its breadth at the rim and at the foot
    float kinds;        // what it is made of, three digits to the base of 16, the strongest last (0: nothing more)
    float worn, side;   // how many rows are gone where it is worn, and at which turn that is
    float seed;
};

// the colour a kind of protection has on the screen in full light; +8: the one over it has the same, so it is a shade darker
float3 MoInk(int kind)
{
    int k = kind & 7;
    float3 c = k == 1 ? CH_LEAF_MIND : k == 2 ? CH_LEAF_MATTER : k == 3 ? CH_LEAF_LIFE : k == 4 ? MO_STEEL : k == 5 ? MO_NAME : k == 6 ? MO_MONEY : MO_BARE;
    return kind > 7 ? c * 0.62 : c;
}

// which kind a row is made of, counted from the foot, of so many
int MoKind(float kinds, float j, float all)
{
    int k = (int)(kinds + 0.5), a = k & 15, b = (k >> 4) & 15, c = k >> 8;
    float x = (all - j - 0.5) / all - 1e-4;
    return b == 0 ? a : c == 0 ? (x < 0.6 ? a : b) : x < 0.5 ? a : x < 0.8 ? b : c;
}

// half its breadth at a part of its height, 0 at the foot, 1 at the rim: a round bottom and a nearly upright wall
float MoWall(MoCup c, float g) { return c.neck + (c.wide - c.neck) * pow(max(1e-5, 1 - pow(max(0, 1 - g), 2.2)), 0.62); }

// nothing that grew is quite round
float MoUneven(MoCup c, float a) { return 1 + 0.030 * sin(2 * a + c.seed) + 0.020 * sin(3 * a + 2.1 * c.seed) + 0.010 * sin(5 * a + 0.7 * c.seed); }

// A place on its wall, so many rows up from the foot and so far round it (radians, 0 to the right, -pi/2 toward the viewer), so far out from it.
float3 MoPlace(MoCup c, float v, float a, float off, out float3 n)
{
    float g = v / max(c.rows, 1e-3), deep = c.rows * c.row, e = 0.012, h = clamp(g, e, 1 - e);
    float r = MoWall(c, saturate(g)), r1 = MoWall(c, h + e) - MoWall(c, h - e);
    float2 o = normalize(float2(2 * e * deep + 1e-6, -r1));
    float3 x = normalize(cross(c.up, float3(0, 0, 1))), z = cross(x, c.up), about = x * cos(a) + z * sin(a);
    n = about * o.x + c.up * o.y;
    return c.foot + about * (r * MoUneven(c, a) + o.x * off) + c.up * (v * c.row + o.y * off);
}

// how many scales stand round it
float MoRound(MoCup c) { return clamp(round(4.33 * c.wide / max(c.row, 1e-5)), 9, 34); }

// how far the scales of a row are shifted round, in scales
float MoShift(float j, float seed) { return 0.5 * frac(0.5 * j) * 2 + 0.13 * ChHash(float2(j + 0.5, seed + 3.7)); }

// how many rows are gone at this turn, ragged
float MoWorn(MoCup c, float a)
{
    float d = a - c.side;
    d = (d - 6.2831853 * round(d / 6.2831853)) / 0.62;
    return c.worn * pow(max(0, 1 - d * d), 0.6) * (0.72 + 0.56 * ChDrift(a * 9 + 40 + c.seed, c.seed + 5));
}

#endif
