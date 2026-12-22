#ifndef WHY_CHAIN_INCLUDED
#define WHY_CHAIN_INCLUDED

#include "WhyFacet.hlsl"

// What the chain's shaders share: a texel row for every node and link (ChainGpu.cs writes them each frame) and the ways between
// them, where they ran before and where they run now. Everything is in chain space: x right, y up from the ground, z away from the viewer.

TEXTURE2D_FLOAT(_ChNode);
TEXTURE2D_FLOAT(_ChLink);
TEXTURE2D_FLOAT(_ChWay);
TEXTURE2D_FLOAT(_ChWas);
TEXTURE2D_FLOAT(_ChSlot); // the limbs there are to draw, the thickest first (-1: none)
float4 _ChShow;   // how much of the chain is there, the camera's distance, pixels a unit covers at distance 1, the flow clock
float4 _ChSize;   // nodes, links, places along a way, the month of the shock (-1: none)
float4 _ChLeaf;   // the height of the ground, how far all that is not lit has stepped back

#define CH_MATTER float3(1.0, 0.10, 0.06)
#define CH_LIFE float3(0.16, 1.0, 0.22)
#define CH_MIND float3(0.20, 0.42, 1.0)
#define CH_GOLD float3(1.0, 0.68, 0.22)
#define CH_STEEL float3(0.58, 0.64, 0.72)

// ---- cut crystal (Docs/handoff/forms.md): the flat faces of a limb, and whose they are

// How many of n faces belong to each tier: its true share of the work, whole faces, the largest remainder first; a tier with over 5 of 100 has at least one.
int3 ChCounts(float3 works, int n)
{
    float3 w = works / max(dot(works, 1), 1e-4), q = w * n, whole = floor(q);
    float3 forced = (w > 0.05 && whole < 0.5) ? 1 : 0, c = whole + forced, rest = lerp(q - whole, -1, forced);
    // hand out what is left, one face to a tier at a time; what is over is taken from the greatest
    for (int k = 0; k < 3; k++)
    {
        float left = n - dot(c, 1);
        float3 most = left > 0.5 ? rest : c;
        float3 one = most.x >= max(most.y, most.z) ? float3(1, 0, 0) : most.y >= most.z ? float3(0, 1, 0) : float3(0, 0, 1);
        if (left > 0.5) { c += one; rest -= 3 * one; }
        else if (left < -0.5) c -= one;
    }

    return (int3)(c + 0.5);
}

// Where the k-th of n faces comes when they are filled: opposite ones after each other, so that from any side one sees about the true share.
int ChFaceRank(int k, int n)
{
    if (n == 8) return ((k & 1) << 2) | (k & 2) | ((k & 4) >> 2);
    if (n == 6) return k < 3 ? 2 * k : 2 * (k - 3) + 1;
    if (n == 4) return k == 1 ? 2 : k == 2 ? 1 : k;
    return k;
}

// the tier of the k-th face of n: the smallest share takes its places first
int ChFaceTier(int k, int n, int3 counts)
{
    k = (k % n + n) % n;
    int least = counts.x <= counts.y && counts.x <= counts.z && counts.x > 0 ? 0 : counts.y > 0 && (counts.y <= counts.z || counts.z == 0) && (counts.y <= counts.x || counts.x == 0) ? 1 : counts.z > 0 ? 2 : counts.x > 0 ? 0 : 1;
    int most = counts.x >= counts.y && counts.x >= counts.z ? 0 : counts.y >= counts.z ? 1 : 2;
    int mid = 3 - least - most;
    int rank = ChFaceRank(k, n);
    if (least == most) return most;
    return rank < counts[least] ? least : rank < counts[least] + counts[mid] ? mid : most;
}

// A corner of a face, from its code 0 to 5: two triangles to a face. a: which of its two long sides, b: which of its two ends, and the
// barycentric place in its triangle.
void ChCorner(int code, out float a, out float b, out float3 bary)
{
    int tri = code / 3, c = code % 3;
    a = tri == 0 ? (c == 1 ? 1 : 0) : (c == 2 ? 0 : 1);
    b = tri == 0 ? (c == 2 ? 1 : 0) : (c == 0 ? 0 : 1);
    bary = float3(c == 0, c == 1, c == 2);
}

// The light on the sides of the two triangles of a face, each side opposite to a corner. left, right: the long sides; near, far: the ends
// (b = 0 and b = 1); the diagonal between the triangles is only just seen.
float3 ChTurns(int code, float left, float right, float near_, float far_)
{
    return code < 3 ? float3(0, left, near_) : float3(far_, 0, right);
}


// one of the three tiers, never two of them mixed: 0 matter, 1 life, 2 mind
float3 ChTier(int t) { return t == 0 ? CH_MATTER : t == 1 ? CH_LIFE : CH_MIND; }

// which tier a grain of something has, given by chance (0 to 1), when the whole works on all three
float3 ChGrainOf(float3 works, float chance) { return ChTier(chance < works.x ? 0 : chance < works.x + works.y ? 1 : 2); }

struct ChNode
{
    float3 at;      // where its middle is
    float reach;    // how far it reaches to the sides
    float3 tint;    // the three tiers, mixed as its work is
    float gold;     // of what stays with it, the part beyond an ordinary business
    float glow;     // how bright: 1, or little when something else is picked
    float made;     // how much of its work it still does
    float paid;     // how much of its income still comes
    float picked;
    float usd, gate, people, level;
    float3 works;   // what it works on, adding up to 1: matter, living things, knowledge
    float tall;     // half its height
    float4 phase;   // four angles that make it its own
};

ChNode ChainNode(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 1), 0);
    float4 c = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 2), 0), d = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 3), 0);
    float4 e = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 4), 0), f = LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 5), 0);
    ChNode n;
    n.at = a.xyz; n.reach = a.w;
    n.tint = b.xyz; n.gold = b.w;
    n.glow = c.x; n.made = c.y; n.paid = c.z; n.picked = c.w;
    n.usd = d.x; n.gate = d.y; n.people = d.z; n.level = d.w;
    n.works = e.xyz; n.tall = e.w; n.phase = f;
    return n;
}

// where its wood meets (xyz) and how thick that is (w)
float4 ChainFoot(int i) { return LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 6), 0); }

// its leaves, how many of them are gold, how much light there is on them (0 to 1), 1 if it stands in the ground
float4 ChainLeaves(int i) { return LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 7), 0); }

// four numbers that a part of the mode wrote for it (ChainGpu.More)
float4 ChainMore(int i) { return LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 8), 0); }

// how large one of its leaves is, how broad one fibre
float2 ChainGrain(int i) { return LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 9), 0).xy; }

// how far it is cut out of the tree, 0 to 1: it has stopped
float ChainCut(int i) { return LOAD_TEXTURE2D_LOD(_ChNode, int2(i, 9), 0).z; }

struct ChLink
{
    float glow, gate, usd, need;
    float bought;   // how much the buyer still works: money comes down as long as it does
    float made;     // how much the maker still makes: goods go up as long as it does
    int from, to;   // who is paid, who pays
};

ChLink ChainLink(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 1), 0);
    ChLink l;
    l.glow = a.x; l.gate = a.y; l.usd = a.z; l.need = a.w;
    l.bought = b.x; l.made = b.y; l.from = (int)b.z; l.to = (int)b.w;
    return l;
}

struct ChWood
{
    float thick;    // half its breadth
    float length;   // units from one end to the other
    float grown;    // how far it has grown, from who is paid up to who pays, 0 to 1
    float light;    // 1, or little when something else is picked
    float3 works;   // what it is made of: matter, life, knowledge
    float dry;      // how far it has run dry, from who is paid up to who pays, 0 to 1
};

ChWood ChainWood(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 2), 0), b = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 3), 0);
    ChWood w;
    w.thick = a.x; w.length = a.y; w.grown = a.z; w.light = a.w; w.works = b.xyz; w.dry = b.w;
    return w;
}

// the limb a slot of the wood draws, or -1
int ChainSlot(float slot) { return (int)round(LOAD_TEXTURE2D_LOD(_ChSlot, int2((int)(slot + 0.5), 0), 0).x); }

// how far both ends of a link have come to where they stand now (of who pays, of who is paid); how broad a fibre is; the gate of who pays
float4 ChainEnds(int link) { return LOAD_TEXTURE2D_LOD(_ChLink, int2(link, 4), 0); }
float2 ChainGlide(int link) { return ChainEnds(link).xy; }

// a place on a link's way, from who pays (0) to who is paid (1); w: units travelled so far
float4 ChainWayAt(int link, float t, float2 glide)
{
    float s = saturate(t) * (_ChSize.z - 1);
    int i = min((int)s, (int)_ChSize.z - 2);
    float4 now = lerp(LOAD_TEXTURE2D_LOD(_ChWay, int2(i, link), 0), LOAD_TEXTURE2D_LOD(_ChWay, int2(i + 1, link), 0), s - i);
    float g = lerp(glide.x, glide.y, saturate(t));
    if (g >= 1) return now;
    float4 was = lerp(LOAD_TEXTURE2D_LOD(_ChWas, int2(i, link), 0), LOAD_TEXTURE2D_LOD(_ChWas, int2(i + 1, link), 0), s - i);
    return float4(lerp(was.xyz, now.xyz, g), now.w);
}

float4 ChainWay(int link, float t) { return ChainWayAt(link, t, ChainGlide(link)); }

// How thick a limb is along its way, as a part of its own breadth: drawn together just over who is paid where nobody can go round
// them, swollen above that, and drawn together again under a thing that is a gate itself. t: 0 at who pays, 1 at who is paid.
float ChainGirth(float t, float length, float gate, float gateOfBuyer, float fibre)
{
    float z = pow(max(fibre, 1e-5) / 0.002, 0.55), s = (1 - t) * length / z, e = t * length / z;
    return (1 - 0.78 * gate * exp(-pow(s / 0.17, 2)) + 0.20 * gate * exp(-pow((s - 0.36) / 0.13, 2))) * (1 - 0.62 * gateOfBuyer * exp(-pow(e / 0.15, 2)));
}

// How much still runs in a limb at a place of its way, 0 to 1: nothing where who pays has stopped; and where who delivers has
// stopped it runs dry from there upward, as the stock is used up. t: 0 at who pays, 1 at who is paid.
float ChainRuns(ChLink l, ChWood w, float t)
{
    return l.bought * lerp(1, l.made, smoothstep(0, 0.07, w.dry * 1.07 - (1 - t)));
}

// Between which places of its way a limb stands: all of it, but a limb that led to a thing that has stopped ends before it, sawn
// aslant, so that from the front one looks into the open wood. away: how far that place of the limb lies behind its middle, from -1
// (its bark on the side one sees) to 1
float2 ChainStands(ChLink l, ChWood w, float4 ends, float away)
{
    float2 cut = float2(ChainCut(l.to), ChainCut(l.from));
    if (cut.x + cut.y <= 0) return float2(0, 1);
    float gap = min(0.15 * pow(max(ends.z, 1e-5) / 0.002, 0.55), 0.26 * w.length) / max(w.length, 1e-4);
    float2 at = float2(gap * cut.x, 1 - gap * cut.y);
    float2 r = w.thick * float2(ChainGirth(at.x, w.length, l.gate, ends.w, ends.z), ChainGirth(at.y, w.length, l.gate, ends.w, ends.z));
    float lean = -1.1 * away / max(w.length, 1e-4);
    return at + float2(lean, -lean) * r * cut;
}

// clip space of a point of the chain, and pixels one unit covers there
float4 ChainClip(float3 p, out float pixels)
{
    float4 clip = TransformObjectToHClip(p);
    pixels = _ChShow.z / max(clip.w, 1e-4);
    return clip;
}

float ChHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// chance that runs softly along a line
float ChDrift(float x, float key)
{
    float i = floor(x), f = x - i;
    f = f * f * (3 - 2 * f);
    return lerp(ChHash(float2(i, key)), ChHash(float2(i + 1, key)), f);
}

// where the light comes from, toward it: from above, a little from the left and from the viewer's side
#define CH_LAMP float3(-0.3211, 0.8027, -0.5017)

#endif
