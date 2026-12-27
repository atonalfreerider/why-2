#ifndef WHY_LEAF_INCLUDED
#define WHY_LEAF_INCLUDED

#include "WhyTree.hlsl"

// What the crowns share: their colours, the light that falls on them, the shell their plates lie in, how many plates there are and what
// becomes of each (a "leaf" in these names). ChainLeavesLayer.cs and ChainLeafFate.cs write the numbers.

float4 _ChCrown;  // how many leaves one stands for where few are drawn; how bright leaves are and how bright gold is under the question that is asked; how far the people have come forward
float4 _ChFallen; // the month of the stop, how much it holds (0 to 1), how far the leaves are on their way to the year shown (1: all are there), how much of the quiet field there is (0 to 1)
float4 _ChField;  // days of the last year that pass in a second (0 in the past)

TEXTURE2D_FLOAT(_ChCount); // for each thing the rows below
TEXTURE2D_FLOAT(_ChFall);  // for each thing, by the turn of a leaf: the month it comes loose, the month one grows there again

#define CH_GONE 0   // two rows, for the leaves of two years that are gone: where their crown was, its breadth
#define CH_FALLS 2  // and two more: half its height, the first leaf that falls and the one after the last, seconds since they began to
#define CH_HANG 4   // so many of the leaves that are drawn hang there, and so softly that number ends; how many billions that is this moment; how brightly its leaves fall when something stops
#define CH_STOP 6   // how much the stop holds it; which part of its leaves never falls; which part hangs again at the end
#define CH_FILL 7   // what part of its room its leaves fill this moment, while the year turns and as they fall; the same if nothing had stopped; how many plates its shell is laid out for
#define CH_FLY 8    // the way from where its crown goes to where it was, and how far it has come (1: it stands)
#define CH_BACK 9   // and two, for those of two years that are gone and still done: the crown of the wood their leaves go back to (before it), its breadth (0: none do)
#define CH_STEPS 32 // so many steps _ChFall has, the closer together the less is lost (Level in ChainLeafFate.cs)

// the shell of a crown, as in ChainPad.cs
#define CH_DISH_MIDDLE -0.16
#define CH_DISH_FACE 0.5
#define CH_DISH_TIP 0.50
#define CH_DISH_HOLLOW 0.30
#define CH_DISH_DEEP 0.95
#define CH_DISH_REACH 0.3713
#define CH_DISH_RIM 0.7
#define CH_EACH 1e6        // people behind one light, as in ChainFolkLayer.cs

#define CH_LANDS 4.8 // months a leaf needs at most until it lies on the ground, as in ChainLeafFate.cs

// the three tiers and gold as they shall look on the screen in full light (linear)
#define CH_LEAF_MATTER float3(0.84, 0.056, 0.034)
#define CH_LEAF_LIFE float3(0.074, 0.64, 0.120)
#define CH_LEAF_MIND float3(0.098, 0.285, 0.92)
#define CH_LEAF_GOLD float3(0.94, 0.44, 0.075)
#define CH_LEAF_AMBER float3(0.58, 0.19, 0.018)
#define CH_LEAF_GLINT float3(1.0, 0.76, 0.36)
#define CH_GLEAM_GOLD float3(1.0, 0.50, 0.135)

float3 ChLeafTier(int t) { return t == 0 ? CH_LEAF_MATTER : t == 1 ? CH_LEAF_LIFE : CH_LEAF_MIND; }

// the same where very much money comes to few people: it nearly glows by itself
float3 ChLeafLit(int t) { return t == 0 ? float3(0.90, 0.115, 0.075) : t == 1 ? float3(0.135, 0.72, 0.185) : float3(0.150, 0.350, 0.92); }

// where a few people's thinking earns so much that it shines by itself: the peak of the tree (0 to 1); most: the tier it works on most
float ChPeak(float sun, int most) { return most == 2 ? smoothstep(0.55, 0.95, sun) : 0; }

int ChWhich(float3 works, float chance) { return chance < works.x ? 0 : chance < works.x + works.y ? 1 : 2; }

// The light that comes out of the camera as this colour (linear, 0 to 1): the neutral tonemapper of the render pipeline and the hue
// guard (WhyHue.shader) taken back, so that a deep red stays a deep red however bright it is.
float3 ChInk(float3 c)
{
    float3 t = min(c, 0.80) / 1.313386 + 0.066667, p = 0.2 * (t - 1), q = 0.29 * (t - 0.24), r = 0.272 * (0.3 * t - 0.02);
    float3 x = max(0, (-q - sqrt(max(0, q * q - 4 * p * r))) / (2 * p)) / 1.313386;
    float m = max(x.r, max(x.g, x.b));
    if (m > 0.55)
    {
        float rest = min((m - 0.55) / 1.35, 0.95);
        x *= (0.55 + 2.16 * (1 / (1 - rest) - 1)) / m;
    }

    return x;
}

// how bright something of this strength is on the screen: it never burns out
float ChShown(float strength) { return 1 - exp(-strength); }

// the same for what is worked out as a part of full light already: all but the brightest stays as it is, so that leaves in the light keep apart
float ChKept(float light) { return light < 0.72 ? light : 0.72 + 0.28 * (1 - exp((0.72 - light) / 0.28)); }

// How strongly the wind blows at a place: a breath everywhere, and every half minute a wave that crosses the whole tree in some
// eight seconds. The clock runs 4096 s and starts again, so all times divide it.
float ChWind(float3 p)
{
    float way = _ChShow.w / 32 - 0.021 * p.x - 0.008 * p.y - 0.012 * p.z, wave = frac(way) - 0.5, much = 0.55 + 0.45 * ChHash(float2(floor(way), 5.3));
    return 0.30 + much * exp(-wave * wave * 420);
}

// a turn to and fro that takes so many times in 32 seconds
float ChSway(float phase, float times) { return sin(6.2831853 * (phase + _ChShow.w * times / 32)); }

// The light of a leaf or a lobe that looks along n, of which the sky and the lamp see so much, and that hangs so high in its crown.
float ChLight(float3 n, float2 seen, float high)
{
    float up = max(0, dot(n, CH_LAMP)), hang = smoothstep(-1.0, 0.6, high);
    return (0.05 + 0.20 * seen.x * saturate(0.45 + 0.55 * n.y) + 1.0 * seen.y * pow(up, 1.25)) * (0.30 + 0.70 * hang) * (0.35 + 0.65 * seen.x);
}

// The way a place in a crown looks, for the light: a crown is one umbrella first and a bunch of lobes after that. at: where it is in its
// room, within 1 of the middle; way: where its lobe looks there.
float3 ChFaces(float3 way, float3 at) { return normalize(0.42 * way + 0.58 * normalize(float3(at.x, at.y + 0.45, at.z))); }

// How bright a leaf is on the screen (0 to 1), by the light that falls on it and by the money for each person at work there: a farm glows softly,
// a chip firm shines. Light and shade stay as far apart in both.
float ChTone(float day, float sun) { return (1 - exp(-1.12 * day)) * (0.84 + 0.80 * sun * sun); }

// what lies further back is darker; what comes forward hardly brighter: else the crowns in front, seen from the side, would have no shade left
float ChAir(float w) { return min(ChHaze(w), 1.25); }

// how bright a thing is beside the others: 1, or little when something else is picked
float ChStands(float glow) { return lerp(1, saturate((glow - 0.085) / 0.8), _ChLeaf.y); }

// How much of its colour a thing keeps: what stands aside turns grey; what a stop has reached only grows dark. The last number of its
// row CH_HANG in _ChCount says which.
float ChHue(float light, float reached) { return lerp(light, max(light, reached), saturate(2 * _ChFallen.y)); }

// the room of a crowd of people: that of the leaves they stand on, or, where these are few or none, as much as they need
float3 ChCrowd(ChNode n, float leaf, bool leaves)
{
    float wide = max(n.reach, min(0.6, 2.4 * leaf * sqrt(max(n.people / CH_EACH, 1))));
    return leaves ? float3(n.reach, n.tall, n.reach) * (wide / max(n.reach, 1e-5)) : float3(wide, max(n.tall, 0.62 * wide), wide);
}

// how far a crown has come while the tree grows out of the map: what stands low comes first
float ChGrown(float level) { return saturate(_ChShow.x * 2.2 - 1.2 * level / 14); }

// The shell is folded into large flat faces, on a lattice of triangles half as wide as it (Fold in ChainPad.cs is the same). How high the
// fold stands at a place of the mosaic; face: its face, as the two indices of its cell and which half; slope: how it rises there
float ChRidge(float2 at)
{
    float2 p = CH_DISH_FACE * float2(at.x + 0.5 * at.y, 0.8660254 * at.y);
    return (frac(dot(at, float2(0.7548777, 0.5698403)) + 0.5) - 0.5) * (0.12 + 0.20 * min(1, dot(p, p)));
}

float2 ChSkew(float2 p) { float b = p.y / (0.8660254 * CH_DISH_FACE); return float2(p.x / CH_DISH_FACE - 0.5 * b, b); }

float ChFold(float2 p, out float3 face, out float2 slope)
{
    float2 skew = ChSkew(p), cell = floor(skew), t = skew - cell, g;
    bool upper = t.x + t.y > 1;
    float one = ChRidge(cell + float2(1, 0)), two = ChRidge(cell + float2(0, 1)), third = ChRidge(cell + (upper ? 1 : 0)), h;
    if (upper)
    {
        g = float2(third - two, third - one);
        h = third + (1 - t.x) * (two - third) + (1 - t.y) * (one - third);
    }
    else
    {
        g = float2(one - third, two - third);
        h = third + dot(t, g);
    }

    face = float3(cell, upper);
    slope = float2(g.x, (g.y - 0.5 * g.x) / 0.8660254) / CH_DISH_FACE;
    return h;
}

// a place of the flat mosaic (1: the rim) on the shell, in the room of the crown
float3 ChDish(float2 p)
{
    float3 face;
    float2 slope;
    float fold = ChFold(p, face, slope);
    return float3(p.x, CH_DISH_MIDDLE + CH_DISH_TIP * p.y + CH_DISH_HOLLOW * dot(p, p) + fold, CH_DISH_DEEP * p.y);
}

// three numbers of its own for each leaf
float3 ChLuck(float chance) { return float3(ChHash(float2(chance * 91.7, 1.7)), ChHash(float2(chance * 57.1, 2.9)), ChHash(float2(chance * 73.3, 4.3))); }

// how a leaf stands on its twig: along it, across it, and the way it looks
void ChBlade(float3 way, float3 eye, float3 luck, float turn, out float3 along, out float3 across, out float3 look)
{
    look = normalize(way * 0.55 + eye * 0.55 + float3(0, 0.35, 0) + 0.9 * (luck - 0.5) + 0.35 * turn * (luck.zxy - 0.5));
    along = normalize(way * 0.9 + (luck.yzx - 0.5) * 1.9 + float3(0, -0.10, 0));
    across = normalize(cross(look, along));
    along = cross(across, look);
}

// ---- what becomes of a leaf

// where a leaf is, how large, and what has become of it
struct ChFate
{
    float3 at;
    float whole;    // how much of it there is
    float loose;    // more than 0: it has come loose, 1: it has sunk as far as it goes
    float fresh;    // it has just opened
    float year;     // 1: it falls, because the year turned
    float back;     // more than 0: it is on its way back into the wood; 1: it has gone out there
    float3 room;    // half the breadth, height and breadth of the crown it is, or was, a plate of
    float2 disc;    // its place in the flat mosaic, 1: the rim
    float many;     // for how many plates that mosaic is laid out
    float rank;     // the part of all plates that lie nearer to the middle
};

// Down through the air from one place to another: slowly at first, to and fro; s from 0 to 1.
float3 ChDown(float3 from, float3 to, float s, float3 luck)
{
    float fall = s * s / (0.25 + 0.75 * s), wide = (0.10 + 0.20 * luck.x) * smoothstep(0, 0.3, s) * (1 - 0.6 * s) * smoothstep(0, 0.6, from.y - to.y);
    float3 p = lerp(from, to, float2(0.5 * s + 0.5 * s * s, fall).xyx);
    p.x += wide * sin(6.2832 * (luck.y + (1.2 + luck.z) * s));
    p.z += 0.6 * wide * sin(6.2832 * (luck.z + (1.0 + luck.y) * s));
    return p;
}

// What is lost loosens, sinks and drifts a little out from the middle of its shell; s from 0 to 1. It has gone out before it would lie anywhere.
float3 ChSinks(ChFate f, float s, float3 luck, bool root)
{
    float2 away = f.disc + 0.6 * (luck.xz - 0.5);
    float deep = (root ? 0.3 : 1) * (0.12 + f.room.y * (0.7 + 0.8 * luck.y));
    return f.at + float3(0.25 * f.room.x * away.x * s, -deep * s * s, 0.15 * f.room.x * away.y * s);
}

// When it is the turn of a plate to fall as something stops: 1 is the first, 0 the last. The rim goes first, a little ragged.
float ChTurn(float rank, float3 luck) { return saturate(rank + 0.07 * (luck.y - 0.5)); }

// Something has stopped, and it is month so much: is the money of this plate still earned? What comes loose sinks away and goes out; the
// month alone says where it is. True: it is not in its place.
bool ChStop(inout ChFate f, int i, float turn, float3 luck, bool root)
{
    float4 stop = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_STOP), 0);
    if (stop.x <= 0 || turn < stop.y) return false;
    float x = clamp(CH_STEPS * (1 - sqrt(1 - turn)) - 0.5, 0, CH_STEPS - 1);
    int k = min((int)x, CH_STEPS - 2);
    float2 a = LOAD_TEXTURE2D_LOD(_ChFall, int2(i, k), 0).xy, b = LOAD_TEXTURE2D_LOD(_ChFall, int2(i, k + 1), 0).xy;
    float off = a.x > 900 ? b.x : lerp(a.x, b.x, x - k), again = turn >= stop.z ? 999 : b.y > 900 ? a.y : lerp(a.y, b.y, x - k), lasts = 2.4 + 1.6 * luck.x;
    if (off > 900) return false;
    // what is lost the moment it stops has fallen by month 0
    if (off <= 0.001) off = -lasts - (CH_LANDS - 4.0) * luck.y;
    again = max(again, off + lasts + 1);
    float m = _ChFallen.x;
    if (m <= off) return false;
    float lies = saturate((again - m) / 0.6) * saturate(2 * stop.x - 1), grows = max(saturate((m - again) / 1.5), saturate(1 - 2 * stop.x));
    if (lies <= 0)
    {
        f.whole *= grows;
        f.fresh = 1 - grows;
        return m < again;
    }

    float s = saturate((m - off) / lasts);
    f.whole *= lies * (1 - smoothstep(0.45, 1, s));
    f.loose = max(0.01, s);
    f.fresh = 0;
    f.at = ChSinks(f, s, luck, root);
    return true;
}

// The year turned and there are fewer: this one, at the rim of the crown that was, comes loose, tilts, sinks and goes out. They let go one
// after the other, the outermost first. Within two seconds all have gone. None ever rises.
void ChLeaves(inout ChFate f, float since, float3 luck, bool root)
{
    float wait = 0.04 + 0.45 * saturate(1.6 * (1 - f.rank)) + 0.25 * frac(luck.y * 5.3 + luck.x), lasts = 0.6 + 0.7 * frac(luck.x * 7.7 + luck.z), s = (since - wait) / lasts;
    f.year = 1;
    if (s <= 0) return;
    f.loose = max(0.01, saturate(s));
    f.at = ChSinks(f, saturate(s), luck, root);
    f.whole *= (1 - smoothstep(0.45, 1, s)) * (1 - smoothstep(1.55, 2.05, since));
}

// The crown is not drawn any more, but the work is done all the same: a part of its leaves goes back into the wood behind, up and
// away, and goes out in the crown of the wood that takes it.
void ChBack(inout ChFate f, float since, float4 into, float3 luck)
{
    float wait = 0.05 + 0.40 * frac(luck.y * 5.3 + luck.x), lasts = 1.05 + 0.55 * frac(luck.x * 7.7 + luck.z), s = saturate((since - wait) / lasts);
    f.year = 1;
    if (s <= 0) return;
    float3 aim = into.xyz + into.w * float3(0.9 * (luck.x + luck.z - 1), 0.6 * (frac(luck.y * 3.7) - 0.3), 0);
    // slowly off its twig, and slowly into the dark
    float t = s * s * (3 - 2 * s);
    float3 p = lerp(f.at, aim, t);
    p.y += (0.25 + 0.55 * frac(luck.z * 9.1)) * sin(3.14159265 * t);
    f.at = p;
    f.back = max(0.01, s);
    f.whole *= 1 - smoothstep(0.80, 1, s);
}

// The thing lives on and its crown goes to another place: each of its leaves flies there in its own time, in an arc, so that the leaves
// are seen to go from the old crown to the new one. The crown itself stands where its thing is this moment.
void ChFlies(inout ChFate f, int i, float3 luck)
{
    float4 fly = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FLY), 0);
    float far = length(fly.xyz);
    if (fly.w >= 1 || far < 0.02) return;
    // they keep close together, so that it is a crown on its way and not dust
    float own = smoothstep(0, 1, saturate((fly.w - 0.22 * luck.y) / 0.78)), aloft = sin(3.14159265 * own);
    f.at += fly.xyz * (fly.w - own) + float3(0.04 * (luck.x - 0.5), 0.03 + 0.07 * luck.z, 0.04 * (luck.y - 0.5)) * far * aloft;
    f.loose = 0;
}

// The field never stands still: each second is a day of the last year. Who grew faster than the whole opens a new plate now and then, at its
// rim; who grew more slowly loses one there. As many of them as were measured, and other ones each time.
void ChQuiet(inout ChFate f, int i, float chance, float3 luck, bool root)
{
    float grows = ChainMore(i).w, pace = _ChField.x / 365, quiet = _ChFallen.w;
    if (quiet <= 0 || pace <= 0 || abs(grows) <= 0.0002 || f.rank <= CH_DISH_RIM) return;
    // only those at the rim come and go, so each of them the more often
    float share = 1 / (1 - CH_DISH_RIM);
    if (grows > 0)
    {
        // a beat is 16 seconds: it opens at the start of one, and one that shall open at the start of the next has drawn in by then
        float clock = luck.z + _ChShow.w / 16, beat = floor(clock), t = 16 * (clock - beat), often = 1.6 * grows * 16 * pace * share, own = chance * 31.7, open = 1;
        if (frac(own + 0.61803 * fmod(beat, 256)) < often)
        {
            open = smoothstep(0, 1.2, t);
            f.fresh = quiet * (0.42 * (1 - smoothstep(5.4, 7.0, t)) + 0.55 * (1 - smoothstep(0.8, 2.6, t)));
        }

        if (t > 14.4 && frac(own + 0.61803 * fmod(beat + 1, 256)) < often) open *= 1 - smoothstep(14.4, 15.9, t);
        f.whole *= lerp(1, open, quiet);
        return;
    }

    float clock = luck.z + _ChShow.w / 32, beat = floor(clock), t = 32 * (clock - beat);
    if (frac(chance * 31.7 + 0.61803 * fmod(beat, 128)) >= -grows * 32 * pace * share) return;
    float lasts = 2.8 + 1.2 * luck.x, gone = lasts + 21.5;
    if (t >= gone)
    {
        // its place fills again
        f.whole *= lerp(1, smoothstep(gone, gone + 6, t), quiet);
        return;
    }

    if (quiet < 0.5)
    {
        f.whole *= 1 - 2 * quiet;
        return;
    }

    float s = saturate(t / lasts);
    f.loose = max(0.01, s);
    f.whole *= (2 * quiet - 1) * (1 - smoothstep(0.45, 1, s));
    f.at = ChSinks(f, s, luck, root);
}

// before: how many of its plates come before this one, from the middle outwards; cell: its place in the mosaic, in sides of a plate.
ChFate ChFateOf(int i, ChNode n, float before, float2 cell, float chance, float3 luck, bool root)
{
    ChFate f;
    float4 hang = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0);
    float3 middle = n.at;
    f.room = float3(n.reach, n.tall, n.reach);
    f.many = max(LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FILL), 0).z, 1);
    f.whole = saturate((hang.x - before) / hang.y);
    f.fresh = saturate(hang.y - 1) * (1 - f.whole);
    f.loose = 0;
    f.year = 0;
    f.back = 0;
    float4 into = 0;
    // a plate that falls with a year belongs to one of two such years
    bool gone = false;
    float since = 0;
    if (_ChFallen.z < 1)
    {
        float4 one = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FALLS), 0), two = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FALLS + 1), 0);
        bool first = one.w >= 0 && before >= one.y && before < one.z;
        gone = first || two.w >= 0 && before >= two.y && before < two.z;
        if (gone)
        {
            float4 falls = first ? one : two, was = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, first ? CH_GONE : CH_GONE + 1), 0);
            middle = was.xyz;
            f.room = float3(was.w, falls.x, was.w);
            f.many = max(falls.z, 1);
            f.whole = saturate(falls.z - before);
            f.fresh = 0;
            since = falls.w;
            into = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, first ? CH_BACK : CH_BACK + 1), 0);
        }
    }

    f.disc = cell / (CH_DISH_REACH * sqrt(f.many));
    f.rank = saturate((before + 0.5) / f.many);
    f.at = middle + ChDish(f.disc) * f.room;
    if (f.whole <= 0) return f;
    if (!gone) ChFlies(f, i, luck);
    bool down = _ChFallen.y > 0 && ChStop(f, i, ChTurn(f.rank, luck), luck, root);
    if (!gone)
    {
        if (_ChFallen.y <= 0) ChQuiet(f, i, chance, luck, root);
    }
    // what a stop has taken already goes from where it is
    else if (down) f.whole *= f.loose > 0 ? saturate(1 - 1.4 * since) : 0;
    // half of them, of a trade that is still done, go back into the wood; the others fall
    else if (into.w > 0 && !root && frac(luck.y * 13.7 + luck.z * 3.1) < 0.5) ChBack(f, since, into, luck);
    else ChLeaves(f, since, luck, root);
    return f;
}

#endif
