#ifndef WHY_FATE_INCLUDED
#define WHY_FATE_INCLUDED

// The look ahead (Chain/Fate/ChainFate.cs): how sure every leaf is in the year one looks at. A leaf that is sure sits on its twig all the time.
// One that is not sits there for that part of its time only: for the rest it has come away, along its own way, and the less sure it is the
// further it goes. Where nobody has counted what may become of a thing, nothing changes.
// To be included after WhyLeaf.hlsl.

TEXTURE2D_FLOAT(_ChSure);   // a row for each thing: the chance that it is at least so many times as large as today, by the root of that number, 16 texels for 1; after these 65 the part of its gold that is left (less than 0: nobody has counted what may become of it), and the part of all its leaves that stays
float4 _ChAhead;            // how far one looks ahead at all (0 to 1), how far that is from today (0 to 1), how near one looks at the tree (0 to 1)

float ChSureAt(int row, int k) { return LOAD_TEXTURE2D_LOD(_ChSure, int2(k, row), 0).x; }

// how open what may become of a thing is: 0 for a trade, 1 for a firm that may as well be gone or twice as large
float ChOpen(int row) { return smoothstep(0.04, 0.24, 1 - ChSureAt(row, 66)); }

// the chance that leaf x is there, counted in the leaves of today: 0.5 is the one in the middle, 2 would double them
float ChainChance(int row, float x)
{
    float k = min(sqrt(max(x, 0)) * 16, 63.99);
    int a = (int)k;
    return lerp(ChSureAt(row, a), ChSureAt(row, a + 1), k - a);
}

// The chance of the leaf at this place among its own kind: 0 in the middle, 1 the last one of today, 2 would double them. What a firm keeps
// beyond the ordinary is what others take first, so the gold leaves are the least sure ones; all together are as many as the table says.
// share: the part of all leaves that is gold.
float ChainKind(int row, float s, bool gold, float share)
{
    float kept = max(ChSureAt(row, 65), 0.05), all = lerp(1, kept, share);
    return ChainChance(row, s * (gold ? all / kept : all));
}

// the same for a leaf of today, by the part of all leaves that lie nearer to where the wood comes in: those are the gold ones
float ChainPlace(int row, float near, float share)
{
    bool gold = near < share;
    return ChainKind(row, gold ? near / max(share, 1e-3) : (near - share) / max(1 - share, 1e-3), gold, share);
}

// a leaf of the tree: 1 as long as nobody looks ahead, and where nobody has counted what may become of it
float ChainSure(int i, float near, float4 leaves)
{
    if (_ChAhead.x <= 0 || _ChAhead.y <= 0 || ChSureAt(i, 65) < 0) return 1;
    return lerp(1, ChainPlace(i, near, saturate(leaves.y / max(leaves.x, 1e-3))), _ChAhead.x);
}

// the light round a crown: what stays of all its leaves, to a power
float ChainSure(int i, float power) { return _ChAhead.x > 0 ? lerp(1, pow(saturate(ChSureAt(i, 66)), power), _ChAhead.x) : 1; }

// where in its own time a leaf or a grain is, 0 to 1: it comes and goes every 8 to 16 seconds
float ChBeat(float chance) { return frac(chance * 71.3 + _ChShow.w * floor(256 + 256 * frac(chance * 13.1)) / 4096); }

// how far a leaf of this chance goes when it comes away: by the size of its crown, and where the future is open never less than one can see
float ChAway(int i, float sure, float reach, float px)
{
    float scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
    return pow(saturate(1 - sure), 0.75) * (reach * 0.90 + 14 * scale / max(px, 1e-3) * ChOpen(i));
}

// one line for a leaf of the tree
void ChAhead(inout ChFate f, int i, float near, float4 leaves, float3 way, float3 luck, float chance, ChNode n)
{
    float sure = ChainSure(i, near, leaves);
    if (sure >= 0.999 || f.loose > 0) return;
    float t = ChBeat(chance), home = min(0.06, 0.5 * (1 - sure)), px;
    // it has just opened again
    f.whole *= smoothstep(0, home, t);
    if (t <= sure) return;
    float away = (t - sure) / (1 - sure), gone = smoothstep(0, 0.22, away);
    float3 out1 = normalize(way) + normalize((f.at - n.at) / max(float3(n.reach, n.tall, n.reach), 1e-4) + 1e-4) + 0.7 * (luck - 0.5);
    ChainClip(f.at, px);
    f.at += normalize(out1) * ChAway(i, sure, n.reach, px) * away;
    f.whole *= lerp(1, 0.34, gone) * (1 - smoothstep(0.65, 1, away));
    f.fresh -= 0.30 * gone;
}

// How bright a leaf like those of the tree is at this place of its crown, and a colour as it goes to the screen: the laws of ChLeaf.shader,
// before the crowns became umbrellas (the lower ones) and after.
float ChDay(float3 way, float3 at, float sky, float sun, float own)
{
#ifdef CH_LOBE_BROAD
    return ChTone(ChLight(ChFaces(way, at), float2(sky, 0.8), at.y), sun) * (0.72 + 0.56 * own);
#else
    return ChLight(way, float2(sky, 0.8), at.y) * (0.70 + 0.60 * own) * (1.02 + 1.2 * sun);
#endif
}

float3 ChSeen(float3 colour, float strength, float light, float w)
{
#ifdef CH_LOBE_BROAD
    return ChInk(ChFaded(colour, light) * ChKept(strength * light * ChAir(w))) + 0.0016;
#else
    return ChInk(ChFaded(colour, light) * ChShown(strength * light * ChHaze(w))) + 0.0016;
#endif
}

#endif
