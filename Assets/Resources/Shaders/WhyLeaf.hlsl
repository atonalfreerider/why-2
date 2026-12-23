#ifndef WHY_LEAF_INCLUDED
#define WHY_LEAF_INCLUDED

#include "WhyTree.hlsl"

// What the crowns share: their colours, the light that falls on them, the wind that goes through them, how many leaves there are and what
// becomes of each. ChainLeavesLayer.cs and ChainLeafFate.cs write the numbers.

float4 _ChCrown;  // how many leaves one stands for where few are drawn; how bright leaves are and how bright gold is under the question that is asked; how far the people have come forward
float4 _ChFallen; // the month of the stop, how much it holds (0 to 1), how far the leaves are on their way to the year shown (1: all are there), how much of the quiet field there is (0 to 1)
float4 _ChField;  // days of the last year that pass in a second (0 in the past)

TEXTURE2D_FLOAT(_ChCount); // for each thing the rows below
TEXTURE2D_FLOAT(_ChFall);  // for each thing, by the turn of a leaf: the month it comes loose, the month one grows there again

#define CH_GONE 0   // two rows, for the leaves of two years that are gone: where their crown was, its breadth
#define CH_FALLS 2  // and two more: half its height, the first leaf that falls and the one after the last, seconds since they began to
#define CH_HANG 4   // so many of the leaves that are drawn hang there, and so softly that number ends; how many billions that is this moment; how brightly its leaves fall when something stops
#define CH_HEAP 5   // where its heap lies, to the side and back; its leaves; how far its light may go before it meets another crown
#define CH_STOP 6   // how much the stop holds it; which part of its leaves never falls; which part hangs again at the end; from where on, to the sides, new ones open
#define CH_FILL 7   // what part of its room its leaves fill this moment, while the year turns and as they fall; the same if nothing had stopped
#define CH_FLY 8    // the way from where its crown goes to where it was, and how far it has come (1: it stands)
#define CH_BACK 9   // and two, for those of two years that are gone and still done: the crown of the wood their leaves go back to (before it), its breadth (0: none do)
#define CH_STEPS 32 // so many steps _ChFall has, the closer together the less is lost (Level in ChainLeafFate.cs)

#define CH_LOBE_BROAD 1.08 // a lobe is broader than tall, as in ChainPad.cs
#define CH_LOBE_FLAT 0.80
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
    float loose;    // more than 0: it has left its twig, 1: it lies on the ground
    float fresh;    // it has just opened
    float3 bed;     // where the ground looks on which it lies
    float year;     // 1: it falls, or lies, because the year turned
    float back;     // more than 0: it is on its way back into the wood; 1: it has gone out there
};

// Down through the air from its twig: slowly at first, to and fro, turning; s from 0 to 1.
float3 ChDown(float3 from, float3 to, float s, float3 luck)
{
    float fall = s * s / (0.25 + 0.75 * s), wide = (0.10 + 0.20 * luck.x) * smoothstep(0, 0.3, s) * (1 - 0.6 * s) * smoothstep(0, 0.6, from.y - to.y);
    float3 p = lerp(from, to, float2(0.5 * s + 0.5 * s * s, fall).xyx);
    p.x += wide * sin(6.2832 * (luck.y + (1.2 + luck.z) * s));
    p.z += 0.6 * wide * sin(6.2832 * (luck.z + (1.0 + luck.y) * s));
    return p;
}

// When it is the turn of a leaf to fall as something stops: 1 is the first, 0 the last. Shared out evenly among however many leaves a
// thing has, so that of a small crown, too, as many fall as the numbers ask for.
float ChTurn(float before) { return frac(0.5 + 0.41421356 * before); }

// Something has stopped, and it is month so much: is the money of this leaf still earned? What comes loose falls onto the heap of its
// thing, the first of them in the middle of it, the later ones round them and on top. The month alone says where it is. True: it is not on its twig.
bool ChStop(inout ChFate f, int i, float turn, float3 luck, float leaf, bool root)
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
    f.whole *= lies;
    f.loose = max(0.01, s);
    f.fresh = 0;
    if (root)
    {
        // in the ground nothing falls far: it crumbles where it is
        f.at.y -= 0.12 * s * (0.4 + luck.z);
        return true;
    }

    // as broad as those that fell before it need: a few hundred lie flat, thousands are a mound
    float4 heap = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HEAP), 0);
    float q = (1 - turn) * heap.z, wide = 1.30 * leaf * sqrt(q + 3), high = 0.44 * wide * smoothstep(60, 1000, q), u = ChHash(float2(turn * 37.7, 7.1)), r = sqrt(u), way = 6.2832 * ChHash(float2(turn * 19.3, 8.3)), c, d;
    sincos(way, c, d);
    float3 lie = float3(heap.x + wide * r * d, _ChLeaf.x + leaf * (0.5 + 0.8 * luck.z) + high * (1 - u), heap.y + 0.62 * wide * r * c);
    f.at = ChDown(f.at, lie, s, luck);
    f.bed = float3(2 * high * r * d / wide, 1, 2 * high * r * c / (0.62 * wide));
    return true;
}

// The year turned and there are fewer: this one falls from where its crown was, lies on the ground and is no more. They let go one
// after the other and each comes down at its own speed, so that at any moment some are just leaving, a column of them is in the air and
// a litter grows below: a still of it reads as falling. Within two seconds all have gone. None ever rises.
void ChLeaves(inout ChFate f, float since, float high, float3 luck, float leaf, bool root)
{
    float wait = 0.04 * (0.5 - 0.5 * high) + 0.34 * frac(luck.y * 5.3 + luck.x), deep = max(0, f.at.y - _ChLeaf.x);
    float lasts = root ? 0.6 : clamp(0.42 + 0.30 * sqrt(deep), 0.5, 1.1) * (0.40 + 0.95 * frac(luck.x * 7.7 + luck.z)), s = (since - wait) / lasts;
    f.year = 1;
    if (s <= 0) return;
    f.loose = max(0.01, saturate(s));
    if (root)
    {
        f.at.y -= 0.10 * saturate(s) * luck.z;
        f.whole *= 1 - smoothstep(0.2, 1, s);
        return;
    }

    // nearly below its crown, a few a little aside: a crown does not come down as a block
    float2 aside = float2(luck.z + frac(7.3 * luck.x), frac(5.7 * luck.y) + frac(3.1 * luck.z)) - 1;
    float3 to = float3(f.at.x + 0.12 * deep * aside.x, min(f.at.y, _ChLeaf.x + leaf * (0.5 + 3.5 * luck.z * luck.z)), f.at.z + 0.08 * deep * aside.y);
    float t = saturate(s);
    // under way at once, a little faster the further it has come; to and fro as a leaf goes
    float3 p = lerp(f.at, to, float2(t, t * (0.62 + 0.38 * t)).xyx);
    p.x += 0.085 * smoothstep(0, 0.25, t) * (1 - t) * sin(6.2832 * (luck.y + (1.2 + luck.z) * t));
    f.at = p;
    // it lies turned a little toward whoever looks, else a litter seen from its own height would be nothing but edges
    f.bed = float3(1.6 * (luck.x - 0.5), 0.55, -1);
    f.whole *= 1 - smoothstep(1.55, 2.05, since);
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

// The field never stands still: each second is a day of the last year. Who grew faster than the whole opens a new leaf now and then, at its
// rim; who grew more slowly loses one. As many of them as were measured, and other ones each time.
void ChQuiet(inout ChFate f, int i, float4 at, float3 way, float chance, float3 luck, float leaf, bool root)
{
    float grows = ChainMore(i).w, pace = _ChField.x / 365, quiet = _ChFallen.w;
    if (quiet <= 0 || pace <= 0 || abs(grows) <= 0.0002) return;
    if (grows > 0)
    {
        // a beat is 16 seconds: it opens at the start of one, and one that shall open at the start of the next has drawn in by then
        if (length(at.xz) <= LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_STOP), 0).w) return;
        float clock = luck.z + _ChShow.w / 16, beat = floor(clock), t = 16 * (clock - beat), often = 1.6 * grows * 16 * pace, own = chance * 31.7, open = 1;
        if (frac(own + 0.61803 * fmod(beat, 256)) < often)
        {
            open = smoothstep(0, 1.2, t);
            f.fresh = quiet * (0.42 * (1 - smoothstep(5.4, 7.0, t)) + 0.55 * (1 - smoothstep(0.8, 2.6, t)));
            f.whole *= 1 + 0.8 * quiet * open * (1 - smoothstep(1.2, 3.4, t));
            f.at -= 1.3 * leaf * (1 - open) * way;
        }

        if (t > 14.4 && frac(own + 0.61803 * fmod(beat + 1, 256)) < often) open *= 1 - smoothstep(14.4, 15.9, t);
        f.whole *= lerp(1, open, quiet);
        return;
    }

    float clock = luck.z + _ChShow.w / 32, beat = floor(clock), t = 32 * (clock - beat);
    if (frac(chance * 31.7 + 0.61803 * fmod(beat, 128)) >= -grows * 32 * pace) return;
    float deep = max(0, f.at.y - _ChLeaf.x), lasts = clamp(1.7 + 0.95 * sqrt(deep), 2.5, 4), gone = lasts + 21.5;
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

    f.loose = max(0.01, saturate(t / lasts));
    f.whole *= (2 * quiet - 1) * (1 - smoothstep(gone - 1.5, gone, t));
    if (root)
    {
        f.at.y -= 0.08 * f.loose * luck.z;
        f.whole *= 1 - smoothstep(0.3, 1, t / lasts);
        return;
    }

    f.at = ChDown(f.at, float3(f.at.x + 0.9 * (luck.x - 0.5), _ChLeaf.x + leaf * (0.5 + luck.y), f.at.z + 0.7 * (luck.y - 0.5)), saturate(t / lasts), luck);
}

// before: how many of its leaves come before this one; at: its place among them, within 1 of their middle; way: where it looks.
ChFate ChFateOf(int i, ChNode n, float before, float4 at, float3 way, float chance, float3 luck, float leaf, bool root)
{
    ChFate f;
    float4 hang = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0);
    f.at = n.at + at.xyz * float3(n.reach, n.tall, n.reach);
    f.whole = saturate((hang.x - before) / hang.y);
    f.fresh = saturate(hang.y - 1) * (1 - f.whole);
    f.loose = 0;
    f.bed = float3(0, 1, 0);
    f.year = 0;
    f.back = 0;
    float4 into = 0;
    // a leaf that falls with a year belongs to one of two such years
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
            f.at = was.xyz + at.xyz * float3(was.w, falls.x, was.w);
            f.whole = saturate(falls.z - before);
            f.fresh = 0;
            since = falls.w;
            into = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, first ? CH_BACK : CH_BACK + 1), 0);
        }
    }

    if (f.whole <= 0) return f;
    if (!gone) ChFlies(f, i, luck);
    bool down = _ChFallen.y > 0 && ChStop(f, i, ChTurn(before), luck, leaf, root);
    if (!gone)
    {
        if (_ChFallen.y <= 0) ChQuiet(f, i, at, way, chance, luck, leaf, root);
    }
    // what a stop has taken already goes from where it lies
    else if (down) f.whole *= f.loose > 0 ? saturate(1 - 1.4 * since) : 0;
    // half of them, of a trade that is still done, go back into the wood; the others fall
    else if (into.w > 0 && !root && frac(luck.y * 13.7 + luck.z * 3.1) < 0.5) ChBack(f, since, into, luck);
    else ChLeaves(f, since, at.y, luck, leaf, root);
    return f;
}

#endif
