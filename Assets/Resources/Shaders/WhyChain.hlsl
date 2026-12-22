#ifndef WHY_CHAIN_INCLUDED
#define WHY_CHAIN_INCLUDED

// What the chain's shaders share: a texel row for every node and link (ChainGpu.cs writes them each frame) and the ways of the
// streams. Everything is in chain space: x right, y up from the ground, z away from the viewer.

TEXTURE2D_FLOAT(_ChNode);
TEXTURE2D_FLOAT(_ChLink);
TEXTURE2D_FLOAT(_ChWay);
float4 _ChShow;   // how much of the chain is there, the camera's distance, pixels a unit covers at distance 1, the flow clock
float4 _ChSize;   // nodes, links, places along a way, the month of the shock (-1: none)

struct ChNode
{
    float3 at;      // where its middle is
    float reach;    // how far it reaches
    float3 tint;    // the three tiers, mixed as its work is
    float gold;     // of what comes in, the part it keeps beyond an ordinary business
    float glow;     // how bright: 1, or little when something else is picked
    float made;     // how much of its work it still does
    float paid;     // how much of its income still comes
    float picked;
    float usd, gate, people, level;
    float3 works;   // what it works on, adding up to 1: matter, living things, knowledge
    float4 phase;   // what makes its shore its own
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
    n.works = e.xyz; n.phase = f;
    return n;
}

struct ChLink
{
    float glow, gate, usd, need;
    float bought;   // how much the buyer still works: money comes down as long as it does
    float made;     // how much the maker still makes: goods go up as long as it does
    int from, to;
};

ChLink ChainLink(int i)
{
    float4 a = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_ChLink, int2(i, 1), 0);
    ChLink l;
    l.glow = a.x; l.gate = a.y; l.usd = a.z; l.need = a.w;
    l.bought = b.x; l.made = b.y; l.from = (int)b.z; l.to = (int)b.w;
    return l;
}

// a place on a stream's way, from who pays (0) to who is paid (1); w: units travelled so far
float4 ChainWay(int link, float t)
{
    float s = saturate(t) * (_ChSize.z - 1);
    int i = min((int)s, (int)_ChSize.z - 2);
    return lerp(LOAD_TEXTURE2D_LOD(_ChWay, int2(i, link), 0), LOAD_TEXTURE2D_LOD(_ChWay, int2(i + 1, link), 0), s - i);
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

#endif
