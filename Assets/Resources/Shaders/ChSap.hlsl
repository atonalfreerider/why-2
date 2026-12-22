#ifndef WHY_CHSAP_INCLUDED
#define WHY_CHSAP_INCLUDED

#include "WhyTree.hlsl"

// What the wood, the air round it and what climbs along it share: where a limb is and how thick, what runs in it (ChainSap.cs writes
// the tables), its bark and the light of its sap. Chain space; s: units along a limb from who is paid, up to who pays.

TEXTURE2D_FLOAT(_ChSap);     // rows 0 to 7 and 10: what is said of a link below; for each node: row 6 (x) how thick its knot is, row 8 how much of its wood (x) and of its root (y) is there and what its knot is made of (matter, life), row 9 which way its wood runs and how bright its bark is; rows 11 and 12: whose strands run on into a link and into the knot of a node (ChJoint)
TEXTURE2D_FLOAT(_ChSapWay);  // how much of a way lies before each of its places: where it ran before, where it runs now (xy); where its rings stand (z); how broad its bends let it be, before and now (w)

float _ChSapSince;           // seconds since both were written: the drops have fallen on

struct ChSapOf
{
    float fallen;       // how far its drops have fallen, in lengths that grow with the wood (ChSwell)
    float whole;        // units from one end to the other
    float shine;        // how bright its sap is among all that are seen
    float band;         // half the breadth of the money that falls in it
    float4 flow;        // how much of it still runs, at four places from who pays down to who is paid
    float3 hold;        // the direction its turns are counted from
    float neck;         // units from who is paid to where it is narrowest
    float gate, under;  // how far it is drawn together there, and under who pays, 0 to 1
    float low, high;    // how many units that takes, there and here
    float tip, root;    // how broad it is at its very end under who pays and at its foot, as parts of its own: there it runs into what stands on it, here into what it stands on
    float4 lean;        // where that end leans to, from where its way begins, and over how many units
    float2 dry;         // how much of it carries nothing any more: at who pays, at who is paid
    float3 wood;        // what it is made of, and what the money is paid for: matter, life, knowledge
    float3 sap;
    float goods;        // how much is seen of the goods that climb along it
    float tone;         // how bright its bark is: in the crown of the tree brighter than below
    float grown;        // how far it has grown, from who is paid up to who pays, 0 to 1
    float sink;         // the cup of who pays reaches down so far over it: only under that it is drawn together
    float key;          // the chance its strands and drops are made from: the same for as long as it stands, also from year to year
};

ChSapOf ChainSap(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 0), 0), c = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 2), 0), d = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 3), 0);
    float4 e = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 4), 0);
    ChSapOf o;
    o.fallen = a.x; o.whole = a.y; o.shine = a.z; o.band = a.w;
    o.flow = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 1), 0);
    o.hold = c.xyz; o.neck = c.w;
    o.gate = d.x; o.under = d.y; o.dry = d.zw;
    o.sink = ChainMore((int)LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 1), 0).w).x;
    o.wood = e.xyz; o.goods = e.w;
    float4 f = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 5), 0), g = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 6), 0);
    o.sap = f.xyz; o.tone = f.w;
    o.low = max(g.y, 1e-4); o.high = max(g.z, 1e-4); o.tip = g.w;
    o.lean = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 7), 0);
    float4 h = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 10), 0);
    o.grown = h.x; o.root = h.y; o.key = h.w;
    o.fallen += h.z * _ChSapSince;
    o.sink = ChainMore((int)LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 1), 0).w).x;
    return o;
}

// where a part of the tree has grown larger, everything about its wood is larger by this
float ChSwell(float fibre) { return pow(max(fibre, 1e-5) / 0.002, 0.55); }

// how much of the sap still runs at a place, 0 at who pays, 1 at who is paid
float ChFlow(float4 flow, float t)
{
    float3 w = saturate((t - float3(0, 1, 2) / 3) * 3);
    return lerp(lerp(lerp(flow.x, flow.y, w.x), flow.z, w.y), flow.w, w.z);
}

// A place on a limb (0 at who pays, 1 at who is paid) and how many units it lies over who is paid (w); d: which way the money goes there;
// room: how much of its breadth the bend leaves it there.
float4 ChHold(ChSapOf o, int link, float t, float2 glide, out float3 d, out float room)
{
    int last = (int)_ChSize.z - 1;
    float x = saturate(t) * last;
    int i = min((int)x, last - 1);
    x -= i;
    float3 p[4];
    [unroll] for (int k = 0; k < 4; k++)
    {
        int j = clamp(i + k - 1, 0, last);
        float g = lerp(glide.x, glide.y, j / (float)last);
        p[k] = LOAD_TEXTURE2D_LOD(_ChWay, int2(j, link), 0).xyz;
        if (g < 1) p[k] = lerp(LOAD_TEXTURE2D_LOD(_ChWas, int2(j, link), 0).xyz, p[k], g);
    }

    // a curve through the places that bends softly and never overshoots, however far apart they are
    float3 from = p[2] - p[1], a = i == 0 ? from : p[2] - p[0], b = i == last - 1 ? from : p[3] - p[1];
    float far = length(from), x2 = x * x, x3 = x2 * x;
    a *= far / max(length(a), 1e-6);
    b *= far / max(length(b), 1e-6);
    d = (6 * x2 - 6 * x) * (p[1] - p[2]) + (3 * x2 - 4 * x + 1) * a + (3 * x2 - 2 * x) * b;
    d /= max(length(d), 1e-6);
    float4 e = LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i, link), 0), f = LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i + 1, link), 0);
    float glided = saturate(lerp(glide.x, glide.y, saturate(t))), s = (1 - lerp(lerp(e.x, f.x, x), lerp(e.y, f.y, x), glided)) * o.whole;
    room = lerp(lerp(floor(e.w), floor(f.w), x) / 1023, lerp(frac(e.w), frac(f.w), x) / 0.999, glided);
    float3 q = (2 * x3 - 3 * x2 + 1) * p[1] + (x3 - 2 * x2 + x) * a + (3 * x2 - 2 * x3) * p[2] + (x3 - x2) * b;

    // its upper end leans into the foot of the crown over it
    float l = saturate(1 - (o.whole - s) / max(o.lean.w, 1e-4));
    q += o.lean.xyz * l * l * (3 - 2 * l);
    d = normalize(d - o.lean.xyz * 6 * l * (1 - l) / max(o.lean.w, 1e-4) + 1e-7);
    return float4(q, s);
}

// which place of its way lies s units over who is paid
float ChSpanAt(ChSapOf o, int link, float s)
{
    int last = (int)_ChSize.z - 1;
    float u = saturate(1 - s / max(o.whole, 1e-4)) * last;
    int i = min((int)u, last - 1);
    return lerp(LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i, link), 0).z, LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i + 1, link), 0).z, saturate(u - i));
}

// How far the wood is drawn together s units over who is paid: to a wrist just over the crown of one nobody can go round, from which it opens
// slowly upward and only a little downward (ChainSap.Narrow); and toward the top of a limb under a thing that nobody can go round itself.
float ChWrist(ChSapOf o, float s)
{
    float a = (s - o.neck) / o.low, b = max(0, o.whole - s - o.sink) / o.high;
    return (1 - 0.78 * o.gate * (a < 0 ? lerp(0.6, 1, exp(-a * a)) : exp(-0.28 * a * a))) * (1 - 0.38 * o.under * exp(-b * b));
}

// Which place on a limb its x-th part of rings has (both 0 at who pays, 1 at who is paid): they stand closer where it bends and where it
// is drawn together (ChainSap.Spread).
float ChRings(int link, float x)
{
    int last = (int)_ChSize.z - 1, i = min((int)(x * last), last - 1);
    return lerp(LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i, link), 0).z, LOAD_TEXTURE2D_LOD(_ChSapWay, int2(i + 1, link), 0).z, saturate(x * last - i));
}

// Half the breadth of a limb there: thicker and thicker toward the root, a little uneven, thin where it carries nothing any more.
float ChBreadth(ChSapOf o, int link, float thick, float s, float wrist, float room)
{
    float up = saturate(s / max(o.whole, 1e-4)), over = max(max(3 * thick, 0.35 * o.whole), 1e-4);
    float top = smoothstep(0, 1, (o.whole - s) / over), foot = smoothstep(0, 1, s / over);
    float r = wrist * lerp(1.10, 0.74, up) * lerp(o.tip, 1, top) * lerp(o.root, 1, foot) * (1 + 0.16 * (ChDrift(s * 2.3, o.key) - 0.5) * top * foot);
    return thick * min(r, 1.2 * room) * lerp(1, 0.55, lerp(o.dry.y, o.dry.x, up));
}

// Between which places of its way a limb stands: all of it, but one that led to a thing that has stopped ends before it, sawn aslant, so
// that from the front one looks into the open wood; one that came out of the ground ends over it. away: how far that place lies behind
// the middle of the limb, from -1 (its bark on the side one sees) to 1. wrist: how far it is drawn together there; cut through it stands
// open, as broad as it is.
float2 ChSpan(ChSapOf o, int link, ChLink l, ChWood w, float4 ends, float away, inout float wrist)
{
    float2 cut = float2(ChainCut(l.to), ChainCut(l.from));
    if (cut.x + cut.y <= 0) return float2(0, 1);
    wrist = lerp(wrist, 1, max(cut.x, cut.y));
    float clear = 0.15 * ChSwell(ends.z), rise = _ChLeaf.x + 0.05 - ChainFoot(l.from).y;
    float2 gap = min(float2(clear, max(clear, rise)), float2(0.28, rise > clear ? 0.5 : 0.28) * o.whole) * cut, s = float2(o.whole - gap.x, gap.y);
    float2 r = float2(ChBreadth(o, link, w.thick, s.x, 1, 10), ChBreadth(o, link, w.thick, s.y, 1, 10)) * cut;
    return float2(cut.x > 0 ? ChSpanAt(o, link, s.x + 1.1 * away * r.x) : 0, cut.y > 0 ? ChSpanAt(o, link, s.y - 1.1 * away * r.y) : 1);
}

// how bright its sap is: of those that hardly shine from far away one sees it from close by
float ChShine(ChSapOf o, int link)
{
    return lerp(o.shine, max(o.shine, 0.34), smoothstep(8, 3.5, _ChShow.y)) * LOAD_TEXTURE2D_LOD(_ChLink, int2(link, 0), 0).x;
}

// a limb finer than this many pixels to each side of its middle is a soft line in the air (Why/ChSap), no tube
#define CH_FINEST 0.9
#define CH_AIRY 240         // the slots that have air beside them (ChainWoodLayer.Airy)

// ---- bark

#define CH_BARK 0.14        // how much of the light that falls on it bark gives back
#define CH_STRAND 0.055     // the broadest strand, units
#define CH_FINE 2.1         // the narrowest one that is still drawn, pixels
#if defined(CH_LITE)
    #define CH_LEVELS 2
#else
    #define CH_LEVELS 5
#endif

// where a strand runs: wound round the limb and leaning on its neighbours. turn: 0 to 1 round it, without a seam
float ChWind(float turn, float s, float key)
{
    float a = 6.2831853 * turn;
    return turn + 0.143 * s + 0.022 * sin(a + 2.1 * s + key * 1.7) + 0.011 * sin(2 * a - 3.4 * s + key * 0.9) + 0.006 * sin(3 * a + 6.1 * s + key * 2.3);
}

// what the bark of a place has its colours from
struct ChDyeOf
{
    float2 own, over, under;    // what the limb is made of (matter, life), and the wood it runs into at its top and at its foot
    float2 ends;                // how far those two are, in units of half its breadth
    int first;                  // from which level on each strand has a colour of its own
};

struct ChBarkOf
{
    float3 tier;    // the colour of the strand
    float tone;     // how bright it is, 1 on the whole
    float lean;     // which way its side looks, -1 to 1
};

// The colour of a strand. It is the same for as long as the strand runs, and where it ends, or another one begins, it grows narrow, but never
// narrower than two pixels; one too narrow to be told apart, or seen so far from the side, has that of the greater strand it is in, and a
// greatest one that of its neighbour. Where two limbs meet, strands of the one run on into the other, each as far as it likes.
// at: the middle of the pixel, u: where in it one looks; all: how many pixels lie round the limb as a whole, here: how many at this place
float3 ChStrandOf(float u, float at, float s, float thick, float key, ChDyeOf dye, float all, float here, float2 facing)
{
    float reach = 0.3, chance = 0, ahead = 0, place = atan2(facing.y, facing.x);
    for (int i = dye.first; i < dye.first + 7; i++)
    {
        float n = 3 * exp2(i), told = smoothstep(1.4 * CH_FINE, 2.5 * CH_FINE, all / n);
        if (told <= 0) break;
        float id = floor(u * n), f = abs(2 * (u * n - id) - 1), middle = place - 6.2831853 * (at - (id + 0.5) / n), half_ = 3.1415927 / n;
        // how many pixels of it are on the side one sees
        float seen = here * 0.1591549 * (sin(min(middle + half_, 1.5707963)) - sin(max(middle - half_, -1.5707963))) / CH_FINE;
        if (i == dye.first && seen < 1.4) id -= sign(middle);
        else if (seen < 1.4 || f > seen - 0.7) break;
        float own = ChHash(float2(id - n * floor(id / n) + 1.5, key + i * 7 + 0.5));
        chance += told * (own - 0.5) * (i < dye.first + 3 ? 0.9 : 0.30);
        if (i < dye.first + 3) reach = lerp(reach, frac(own * 7.3) - 0.4 * f, told);
        ahead = lerp(ahead, 48 * thick * f / n, told);
    }

    // of a limb too thin to show its strands the colour changes on the way; else each strand keeps its own nearly for as long as it runs
    chance += lerp(0.85 * ChDrift((s + 3 * thick * abs(facing.y)) * 1.3 + key * 3.1, key + 3), 0.12 * ChDrift((s + ahead) * 0.6, key + 3), smoothstep(1.4 * CH_FINE, 2.2 * CH_FINE, all / 3));
    reach *= 6;
    float2 made = reach > dye.ends.x ? dye.over : reach > dye.ends.y ? dye.under : dye.own;
    return ChGrainOf(float3(made, 1 - made.x - made.y), min(frac(chance + 16), 0.9999));
}

// The bark: strands of strands of fibres. A level has 3, 6, 12, ... strands round the limb, so none ends at a seam and none jumps while the
// limb grows; a level is there from where a strand is as broad as the broadest down to where it would be narrower than two pixels.
// The finest one sees are strings of grains. wide: turns a pixel covers here; far: units along the limb it covers; pixels: of one unit;
// steady: the same for the limb as a whole, where it is thinnest, so that a strand has one colour from end to end; facing: how far the place looks toward us, and to
// the side (cosine, sine).
ChBarkOf ChBark(float u, float s, float thick, ChDyeOf dye, float key, float wide, float far, float pixels, float steady, float2 facing)
{
    ChBarkOf o;
    float about = 6.2831853 * thick, most = log2(max(1, about / (3 * CH_STRAND))), all = about * min(steady, 2.5 * pixels);
#if defined(CH_LITE)
    o.tier = ChStrandOf(u, u, s, thick, key, dye, all, about * pixels, facing);
#else
    // two looks at each pixel: where two colours lie side by side no edge is jagged
    o.tier = 0.5 * (ChStrandOf(u - 0.25 * wide, u, s, thick, key, dye, all, about * pixels, facing) + ChStrandOf(u + 0.25 * wide, u, s, thick, key, dye, all, about * pixels, facing));
#endif
    int from = (int)floor(most), i;
    o.tone = 1;
    o.lean = 0;
    for (i = 0; i < from + CH_LEVELS && i < 9; i++)
    {
        float n = 3 * exp2(i), broad = about * pixels / n;
        if (broad < CH_FINE) break;
        float x = u * n, id = floor(x), f = x - id - 0.5;
        id -= n * floor(id / n);
        float own = ChHash(float2(id + 1.5, key + i * 7 + 0.5));
        float across = 1 / (n * wide), seen = smoothstep(CH_FINE, 1.8 * CH_FINE, across) * saturate(i - most + 1);
        if (i < from || seen <= 0) continue;
        float b = about / n, edge = abs(2 * f), finest = seen * (1 - smoothstep(6, 14, across));
        // the nearer one comes, the deeper the folds
        float deep = lerp(0.62, 1, smoothstep(3, 14, across)) * seen;
        o.tone *= (1 + deep * (1.04 * pow(own, 1.6) - 0.40)) * (1 + deep * 0.60 * (ChDrift(s / (14 * b) + own * 61, key + id) - 0.5)) * (1 + deep * (0.13 - 0.65 * pow(edge, 4)));
        o.lean += deep * f * 1.5 * saturate(b / 0.012);
        // the finest strands one sees are strings of grains, none of them smaller than two pixels
        float g = log2(max(1.5 * b, 2.6 * far) / 0.001), whole = floor(g);
        o.tone *= 1 + finest * 1.0 * (lerp(ChDrift(s * 1000 * exp2(-whole) + own * 61, id + 13 * whole), ChDrift(s * 500 * exp2(-whole) + own * 61, id + 13 * whole + 13), g - whole) - 0.5);
    }

    o.lean = clamp(o.lean, -1, 1);
    return o;
}

// Where wood goes over into other wood its bark goes on: the strands of a limb run up into the limbs, the knot and the twigs that it carries,
// and in the ground down into the fingers of its root, each to a point of its own; between them those of the other wood begin. (ChainSap.Joint)
struct ChJoint
{
    int limb;       // the one whose strands these are
    float much;     // how much of this is there
    float turn;     // how far its turns are behind ours
    float2 off;     // where our middle lies beside its own, in units of half our breadth there
    float from;     // units along it to where it ends
};

ChJoint ChainJoint(int i, int row)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, row), 0);
    ChJoint j;
    j.limb = (int)abs(a.x);
    j.much = frac(abs(a.x)) / 0.999;
    j.turn = a.y; j.off = a.zw;
    j.from = a.x < 0 ? 0 : LOAD_TEXTURE2D_LOD(_ChSap, int2(j.limb, 0), 0).y;
    return j;
}

// how far the strand at u runs on, 0 to 1; least: how many there are at least round the wood; slope: how fast that changes with u
float ChTooth(float u, float thick, float key, float least, out float slope)
{
    float n = max(least, 3 * exp2(max(0, floor(log2(max(1, 6.2831853 * thick / (3 * CH_STRAND))) + 0.5)))), id = floor(u * n), f = abs(2 * (u * n - id) - 1);
    float long_ = 0.2 + 0.8 * ChHash(float2(id - n * floor(id / n) + 1.5, key + 71));
    slope = 2 * n * long_;
    return long_ * (1 - f);
}

// how far its great strands stand out of a broad limb, as a part of its breadth
float ChRelief(float u, float thick, float key)
{
    float l = saturate(log2(max(1, 6.2831853 * thick / 0.30)));
    float2 id = floor(float2(3 * u, 6 * u)), f = 2 * (float2(3 * u, 6 * u) - id) - 1;
    id -= float2(3, 6) * floor(id / float2(3, 6));
    float a = (1 - f.x * f.x) * (0.5 + ChHash(float2(id.x, key))), b = (1 - f.y * f.y) * (0.5 + ChHash(float2(id.y, key + 7)));
    return 0.15 * (lerp(a, b, l) - 0.6) * smoothstep(0.03, 0.09, thick);
}

// ---- sap

#define CH_GAIN 10.0     // how much brighter the brightest sap is than a white wall
#define CH_THREAD 0.85   // how bright the one thread is that a limb a few pixels broad shows, beside those in a broad one

// one of the three colours as light: the weaker the deeper, only the strongest a little paler. m: how strong
float3 ChLight(float tier, float m)
{
    float3 c = ChTier((int)(tier + 0.5));
    m /= 1 + m / 12;
    return lerp(pow(c, 1.4) + 0.012, lerp(c, 1, 0.16), smoothstep(1, 7, m)) * m;
}

// What falls in a limb: one drop after the other, a bright head and a long tail of light over it, never quite dark between two. lane: the
// thread it is seen in; all threads of a limb fall together, some a little before the others (-1: the limb as one).
void ChPlace(ChSapOf o, float s, float lane, float key, float swell, out float id, out float f, out float mine)
{
    float own = ChHash(float2(key + 0.5, 17.5));
    mine = lane < 0 ? 0.5 : ChHash(float2(lane + 0.5, key + 3));
    float p = (s / swell + o.fallen) * (3 + floor(own * 2)) / 3 + own * 5 + 0.36 * (mine - 0.5);
    id = floor(p);
    f = p - id;
}

float ChPart(ChSapOf o, float chance) { return chance < o.sap.x ? 0 : chance < o.sap.x + o.sap.y ? 1 : 2; }

// the colour of the greatest part of it
float ChMost(ChSapOf o) { return o.sap.x >= max(o.sap.y, o.sap.z) ? 0 : o.sap.y >= o.sap.z ? 1 : 2; }

// which of the three colours falls where: in a band that is broad enough they lie side by side, never one in the other; x: -1 to 1 across it
float ChSide(ChSapOf o, float x) { return ChPart(o, 0.5 + 0.5 * tanh(2.2 * x)); }

// x: how bright, y: the colour it has in a limb that shows but one: another one from drop to drop
float2 ChDrops(ChSapOf o, float s, float lane, float key, float swell)
{
    float id, f, mine;
    ChPlace(o, s, lane, key, swell, id, f, mine);
    float head = (f - 0.08) / 0.05, light = 0.45 + 0.9 * ChHash(float2(id + 0.5, key + 47));
    light *= smoothstep(0, 0.07, f) * (0.55 * exp(-head * head) + 0.85 * pow(max(0, 1 - f), 2.6));
    return float2(0.26 + light, ChPart(o, ChHash(float2(id + 0.5, key + 31))));
}

// the same light spread out in the air round the limb: before the head as far as behind it
float2 ChHalo(ChSapOf o, float s, float key, float swell)
{
    float id, f, mine;
    ChPlace(o, s, -1, key, swell, id, f, mine);
    float a = (0.45 + 0.9 * ChHash(float2(id + 0.5, key + 47))) * (0.55 * exp(-pow((f - 0.12) / 0.16, 2)) + 0.85 * smoothstep(0, 0.25, f) * pow(max(0, 1 - f), 2.6));
    float b = (0.45 + 0.9 * ChHash(float2(id + 1.5, key + 47))) * 0.55 * exp(-pow((f - 1.12) / 0.16, 2));
    return float2(max(a, b), ChPart(o, ChHash(float2(a > b ? id + 0.5 : id + 1.5, key + 31))));
}

// A thread is a string of embers, each with a small head and a tail of its own over it, no two alike. thread: which of them. x: how
// bright, y: chance, another one for each ember
float2 ChEmber(ChSapOf o, float s, float thread, float key, float swell)
{
    float e = (s / swell + o.fallen) * 4 + 17 * ChHash(float2(thread + 0.5, key + 11)), id = floor(e);
    e -= id;
    float light = 0.34 + 2.3 * pow(ChHash(float2(id + 0.5, thread + 7 * key)), 1.3) * smoothstep(0, 0.18, e) * pow(max(0, 1 - e), 1.8);
    return float2(light, ChHash(float2(id + 0.5, thread + 7 * key + 3)));
}

// lights that meet add up, but the strongest gives the colour: matter, life and knowledge are never mixed. x: all light, y: the strongest, z: its colour
void ChMeet(inout float3 all, float2 drops, float part)
{
    float light = drops.x * part;
    all.x += light;
    if (light > all.y) all.yz = float2(light, drops.y);
}

// one set of threads round the limb, brighter where a drop of the whole limb comes by; each has its colour from end to end. side: in a band
// that is broad enough threads of one colour lie together, else beside those of the others
void ChThreads(inout float3 all, ChSapOf o, float u, float s, float n, float x, float about, float key, float swell, float pixels, float part, bool side)
{
    float g = u * n + 0.5, id = floor(g), f = g - id - 0.5, broad = max(0.20, 0.8 * n / (about * pixels));
    id -= n * floor(id / n);
    float own = ChHash(float2(id + 0.5, key + 11));
    float2 drops = ChDrops(o, s, id, key, swell), ember = ChEmber(o, s, id, key, swell);
    float light = drops.x * ember.x * part * (0.35 + 1.4 * own * own) * (exp(-f * f / (broad * broad)) + 0.18 * exp(-f * f / 0.09));
    ChMeet(all, float2(light, side ? ChSide(o, x + 0.3 * (own - 0.5)) : ChPart(o, frac(id * 0.6180339 + key * 0.37))), 1);
}

// What falls under the bark at a place: seen through the folds between the strands, on the side toward us, in a band as broad as the
// money is much; where the wood is drawn together all its threads crowd through. x: how bright, y: its colour, z: how bright the wood
// round it is lit by it, w: the colour that wood has under a broad band, from end to end the same (-1: beside it). across: units from the middle
// of that side; breadth: half the breadth of the limb here.
float4 ChStream(ChSapOf o, float u, float s, float across, float breadth, float thick, float wrist, float key, float swell, float pixels)
{
    float band = max(min(o.band, 1.02 * thick) * min(1, wrist), 1.2 / pixels), about = 6.2831853 * breadth, x = across / band;
    float l = max(0, log2(6.2831853 * thick / (3 * max(0.016 * swell, 2.4 / pixels)))), low = floor(l), n = 3 * exp2(low), one = smoothstep(2.6, 1.3, breadth * pixels);
    bool side = band * pixels > 3.2;
    float part = exp(-1.6 * x * x);
    float3 all = 0;
    if (one < 1 && part > 0.03)
    {
        ChThreads(all, o, u, s, n, x, about, key, swell, pixels, part * (1 - one) * (1 - l + low), side);
        if (l > low) ChThreads(all, o, u, s, 2 * n, x, about, key, swell, pixels, part * (1 - one) * (l - low), side);
    }

    // a limb a few pixels broad is one such thread
    float2 drops = ChDrops(o, s, -1, key, swell);
    ChMeet(all, drops, one * part * ChEmber(o, s, 0, key, swell).x * CH_THREAD);
    return float4(all.x, all.z, drops.x * exp(-0.35 * x * x) * (1 - one), side && part > 0.3 ? ChSide(o, x) : -1);
}

// ChBark for those who know less of the limb
ChBarkOf ChBark(float u, float s, float thick, float3 works, float key, float wide, float far, float pixels) { ChDyeOf dye = (ChDyeOf)0; dye.own = dye.over = dye.under = works.xy; dye.ends = 1e6; return ChBark(u, s, thick, dye, key, wide, far, pixels, pixels, float2(1, 0)); }

#endif
