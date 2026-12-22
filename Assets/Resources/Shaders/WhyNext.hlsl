#ifndef WHY_NEXT_INCLUDED
#define WHY_NEXT_INCLUDED

// What the shaders of "What next" share; NextGpu.cs writes the tables, NextStage.cs has the same time and the same bed. All in the
// stage's space: x is time, west to east, y up from the ground, z away from the viewer. West of the curtain runs the river, all that
// is known, its layers lying in its round; east of it every layer goes its own way, an arm of the delta.

TEXTURE2D_FLOAT(_NxPast);     // a row per strand, a column per year: the angles it runs between; the last row: the river's radius
TEXTURE2D_FLOAT(_NxArm);      // two rows per strand, from the curtain to the year that is told, as heights over its lane (below 0: under it): the ends of the
                              // ranges (80 low, 50 low, 50 high, 80 high); what came, the arm's radius as expected (0: no forecast) and as it came, the middle
TEXTURE2D_FLOAT(_NxStrand);   // a column per strand: where it leaves the river (up from its middle, half height, half depth), how much it is there;
                              // its lane, how far back, its light, years reality is known; its grains' tiers, threads round its arm;
                              // threads side by side in its layer, how it ends (1 it leaves its cloud, -1 it held, 0 neither is told), the year it
                              // leaves its cloud, how far its middle can be told (a share of the way; 0: not at all; below 0: nor its range from there on)
TEXTURE2D_FLOAT(_NxWho);      // which strand a grain belongs to, and that strand's share of all grains: solid, loose
TEXTURE2D_FLOAT(_NxWay);      // a row per small stream: four points its way bends by, with the radius at its beginning and end, its light, whether it
                              // is loose; its tiers and ways a second; how softly it begins and ends, which part of its grains it has, its
                              // colour (0 its tiers, 1 its tiers going out to ash, 2 white); where on its way the radius begins to change, over which part of it, whether
                              // it keeps its foot, the stream whose threads run on in it
float4 _NxTime;               // x of the curtain, room of a year ahead, how far the light goes on (1: to the year that is told), years that are told
float4 _NxBack;               // the past, which stands still: x and year of the first forecast, room of a year, years over which what came before is drawn together
float4 _NxKnown;              // the first year, years known, the year of the curtain, how far the ring round the cut is filled
float4 _NxShow;               // how far east the river has come in, up to where it has run out, pixels a unit covers at distance 1, the flow clock
float4 _NxRun;                // years reality has run, how strongly it shows, strands, how much of all this is there
float4 _NxEnds;               // the far west, the far east, the river's height, the camera's distance
float4 _NxVeil;               // where the curtain hangs, how much of it is there, and of the ring round the cut; how high on the screen words begin

#define NX_STRANDS 72
#define NX_STEPS 64
#define NX_YEARS 256
#define NX_WHO 4096

// the clock's three tiers and wealth, as light
static const float3 NX_MATTER = float3(1, 0.045, 0.025);
static const float3 NX_LIFE = float3(0.045, 0.80, 0.075);
static const float3 NX_MIND = float3(0.055, 0.20, 1);
static const float3 NX_GOLD = float3(1, 0.42, 0.05);

// what is told in pixels is told in those of a screen of 1080 lines
float NxDots() { return max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

float NxHash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// smooth noise along a line, -1 to 1
float NxWander(float x, float seed)
{
    float i = floor(x), f = x - i;
    f = f * f * (3 - 2 * f);
    return lerp(NxHash(float2(i, seed)), NxHash(float2(i + 1, seed)), f) * 2 - 1;
}

float2 NxBed(float x) { return float2(0.07 * sin(0.9 * x + 1.1), 0.42 * sin(0.5 * x + 0.9) - 0.1); }

float NxPart(float ahead) { return 1 - exp(-pow(max(0, ahead) * 4.6, 1.55)); }

// the year at a place west of the curtain, and the place of a year
float NxYear(float x)
{
    float d = (x - _NxBack.x) / _NxBack.z;
    return _NxBack.y + (d >= 0 ? d : -_NxBack.w * (exp(min(60, -d / _NxBack.w)) - 1));
}

float NxPlace(float year)
{
    float d = year - _NxBack.y;
    return _NxBack.x + _NxBack.z * (d >= 0 ? d : -_NxBack.w * log(1 - d / _NxBack.w));
}

// the river's surface turns a little on its way, so its layers wind; it lies flat at the curtain, where the arms begin
float NxTwist(float x)
{
    float d = max(0, _NxTime.x - x);
    return (0.13 * sin(0.8 * x + 0.4) + 0.05 * sin(1.9 * x + 2.0 - 6.2831853 * frac(_NxShow.w * 32 / 4096))) * smoothstep(0, 1.8, d);
}

float2 NxPastAt(int row, float year)
{
    float c = clamp(year - _NxKnown.x, 0, _NxKnown.y - 1);
    int i = (int)c, j = min(i + 1, (int)_NxKnown.y - 1);
    return lerp(LOAD_TEXTURE2D_LOD(_NxPast, int2(i, row), 0).xy, LOAD_TEXTURE2D_LOD(_NxPast, int2(j, row), 0).xy, c - i);
}

struct NxRiver
{
    float year, radius;
    float early;     // units west of the first year that was measured: nothing is known there
    float2 bed;
};

NxRiver NxRiverAt(float x)
{
    NxRiver r;
    r.year = NxYear(x);
    r.early = max(0, NxPlace(_NxKnown.x) - x);
    r.radius = NxPastAt(NX_STRANDS, r.year).x * (1 - 0.6 * smoothstep(0, 5, r.early));
    r.bed = NxBed(x);
    return r;
}

struct NxStrand
{
    float y, high, deep, there;
    float lane, back, glow, known;
    float3 works;
    float threads, layer;
    float fate, left;
    float sure;      // how far its middle can be told, a share of the way
    bool vague, lost;
};

NxStrand NxLoad(int s)
{
    float4 a = LOAD_TEXTURE2D_LOD(_NxStrand, int2(s, 0), 0), b = LOAD_TEXTURE2D_LOD(_NxStrand, int2(s, 1), 0), c = LOAD_TEXTURE2D_LOD(_NxStrand, int2(s, 2), 0);
    NxStrand k;
    k.y = a.x; k.high = a.y; k.deep = a.z; k.there = a.w;
    k.lane = b.x; k.back = b.y; k.glow = b.z; k.known = b.w;
    k.works = c.xyz;
    k.threads = max(3, c.w);
    float4 d = LOAD_TEXTURE2D_LOD(_NxStrand, int2(s, 3), 0);
    k.layer = max(2, d.x);
    k.fate = d.y;
    k.left = d.z;
    k.sure = abs(d.w);
    k.vague = k.sure < 0.0005;
    k.lost = d.w < 0;
    return k;
}

float4 NxArmAt(int row, float ahead)
{
    float c = saturate(ahead) * (NX_STEPS - 1);
    int i = min((int)c, NX_STEPS - 2);
    return lerp(LOAD_TEXTURE2D_LOD(_NxArm, int2(i, row), 0), LOAD_TEXTURE2D_LOD(_NxArm, int2(i + 1, row), 0), c - i);
}

// where the middle of an arm runs, a share of the way ahead, and how far it has parted from the others
float3 NxLaneAt(NxStrand k, float ahead, out float part)
{
    part = NxPart(ahead);
    float2 bed = NxBed(_NxTime.x);
    return float3(_NxTime.x + ahead * _NxTime.w * _NxTime.y, lerp(_NxEnds.z + bed.x + k.y, k.lane, part), lerp(bed.y, k.back, part));
}

// half the height and half the depth of an arm: a layer of the river is broad to the back; it draws together at once, before it has parted
float2 NxCut(NxStrand k, float r, float part)
{
    float i = 1 - part;
    return float2(lerp(k.high, r, part), lerp(k.deep, r, 1 - i * i * i * i));
}

// years up to which reality is drawn for a strand
float NxFront(NxStrand k) { return min(_NxRun.x, k.known) * step(0.001, _NxRun.y); }

// the river comes in from the west and runs out to the east: 0 where it is not, 1 where it is full
float NxThin(float x) { return saturate((_NxShow.x - x) / 0.9) * saturate((x - _NxShow.y) / 0.9); }

// what is known ends where the figures end: an arm h years from the curtain. While it still runs its head stays bright.
float NxEnding(NxStrand k, float h)
{
    float last = min(k.known, _NxTime.w), front = min(_NxRun.x, last);
    return lerp(1, smoothstep(0, min(0.05 * _NxTime.w, 0.4 * last), last - h), saturate(_NxRun.x - last + 1));
}

// reality has left its cloud: how strongly it burns h years from the curtain (from the moment it leaves, most of all past that place;
// not yet where it is still a broad layer of the river: that would be a white sheet)
float NxBurn(NxStrand k, float h)
{
    if (k.fate <= 0) return 0;
    float room = 0.05 * _NxTime.w;
    return _NxRun.y * smoothstep(0, 1.6 * room, NxFront(k) - k.left) * lerp(0.25, 1, smoothstep(k.left - 1.5 * room, k.left + room, h)) * smoothstep(0.04, 0.24, h / _NxTime.w);
}

// where not even the range is known the light goes out little by little, the grains one after the other
float NxKnowing(NxStrand k, float ahead) { return k.lost ? exp(-5.5 * max(0, ahead - k.sure)) : 1; }

// what held steps back once reality has run its way
float NxHeld(NxStrand k) { return k.fate < 0 ? _NxRun.y * smoothstep(0.86, 1, _NxRun.x / max(0.01, min(k.known, _NxTime.w))) : 0; }

// the share of its strand's tiers a possible way takes its colour from: neighbours differ, all together have the shares
float NxShare(int s, float way) { return frac(way * 0.6180340 + NxHash(float2(s, 5.7))); }

// an arm is wound like a rope: how often it has turned
float NxWound(float x, int s) { return x * (0.055 + 0.03 * ((uint)s % 3u)) + 0.37 * ((uint)s % 5u); }

// a grain has the colour of one of the tiers its strand works in, never a mixture
float3 NxTier(NxStrand k, float chance)
{
    return chance < k.works.x ? NX_MATTER : chance < k.works.y ? NX_LIFE : chance < k.works.z ? NX_MIND : NX_GOLD;
}

// the tier it works in most: the colour of its body (no wealth: its last limit lies past every chance)
float3 NxMost(float3 works)
{
    float z = min(1, works.z);
    float4 w = float4(works.x, works.y - works.x, z - works.y, 1 - z);
    return w.w >= max(w.x, max(w.y, w.z)) ? NX_GOLD : w.x >= max(w.y, w.z) ? NX_MATTER : w.y >= w.z ? NX_LIFE : NX_MIND;
}

// the light on a round body: a key from above, on the viewer's left, and a rim where the skin turns away
float NxLit(float3 n, float3 eye)
{
    float key = saturate(dot(n, normalize(float3(-0.30, 0.78, -0.55)))), rim = 1 - abs(dot(n, eye));
    return 0.17 + 0.95 * key * key * key + 0.70 * rim * rim * rim;
}

// a small stream, a part of its way along: its middle, where it heads, how thick it is
float3 NxStreamAt(int s, float t, out float3 along, out float r)
{
    float4 a = LOAD_TEXTURE2D_LOD(_NxWay, int2(0, s), 0), b = LOAD_TEXTURE2D_LOD(_NxWay, int2(1, s), 0), c = LOAD_TEXTURE2D_LOD(_NxWay, int2(2, s), 0),
        d = LOAD_TEXTURE2D_LOD(_NxWay, int2(3, s), 0), e = LOAD_TEXTURE2D_LOD(_NxWay, int2(6, s), 0);
    float i = 1 - t;
    along = 3 * i * i * (b.xyz - a.xyz) + 6 * i * t * (c.xyz - b.xyz) + 3 * t * t * (d.xyz - c.xyz);
    along = dot(along, along) > 1e-6 ? normalize(along) : float3(1, 0, 0);
    r = lerp(a.w, b.w, smoothstep(e.x, e.x + max(1e-3, e.y), t));
    return i * i * i * a.xyz + 3 * i * i * t * b.xyz + 3 * i * t * t * c.xyz + t * t * t * d.xyz - float3(0, e.z * (a.w - r), 0);
}

// threads round a small stream: a thick one has more of them, and they wind and run more slowly
bool NxThick(int s) { return LOAD_TEXTURE2D_LOD(_NxWay, int2(0, s), 0).w > 0.35; }
float NxFibres(int s) { return NxThick(s) ? 72 : 26; }
float NxTurned(int s, float x) { return x * (NxThick(s) ? 0.045 : 0.22); }
float NxRuns(int s, float x) { return x * (NxThick(s) ? 1.2 : 3) - 0.6 * _NxShow.w; }

// how far it has come out of the dark, a part of its way along
float NxComes(float over, float t) { return over > 0 ? smoothstep(0, over, t) : 1; }

// a direction round it, an angle in turns; the same for its body and its grains
float3 NxRound(float3 along, float turn)
{
    float3 side = normalize(cross(along, float3(0.05, 0.1, 1))), up = cross(side, along);
    return cos(6.2831853 * turn) * side - sin(6.2831853 * turn) * up;
}

// where in its room a thread runs, and how bright it is by itself: the grains on it and the skin under them agree
float NxThreadAt(float thread, float seed) { return thread + 0.5 + 0.4 * (NxHash(float2(thread + 0.7, seed + 0.1)) - 0.5); }

// threads of light on the skin of a round body, so many side by side: turns round it with its winding taken off, place along with
// the current in it, how many turns a pixel covers. Every thread has the colour of one of the tiers, some are bright, most are fine.
float3 NxSilk(float turn, float many, float along, float wide, float seed, int s, float3 works)
{
    float u = frac(turn) * many, mid = floor(u), soft = wide * many;
    float3 all = 0;
    for (int a = -1; a <= 1; a++)
    {
        float thread = fmod(mid + a + many, many), own = NxHash(float2(seed, thread));
        float d = u - (mid + a) - (NxThreadAt(thread, seed) - thread), fine = lerp(0.16, 0.34, own), drawn = max(fine, 0.75 * soft);
        float run = 0.5 + 0.5 * NxWander(along, 31 * seed + thread), share = NxShare(s, thread);
        all += (share < works.x ? NX_MATTER : share < works.y ? NX_LIFE : share < works.z ? NX_MIND : NX_GOLD) * (exp(-d * d / (drawn * drawn)) * fine / drawn * (0.10 + 1.3 * own * own * own) * (0.25 + 1.5 * run * run));
    }
    return all;
}

// where a thread of the river runs in its layer, in threads from the layer's foot: it wanders among its neighbours
float NxDrift(float thread, float x, int s) { return thread + 0.5 + 0.65 * NxWander(0.6 * x, 31 * s + thread); }

// the same light on the river's skin: how far up in its layer, how much of it a pixel covers
float3 NxWater(float up, float wide, float x, int s, NxStrand k)
{
    float u = up * k.layer, mid = floor(u), soft = wide * k.layer;
    float3 all = 0;
    for (int a = -1; a <= 1; a++)
    {
        float thread = mid + a;
        if (thread < 0 || thread >= k.layer) continue;
        float seed = 31 * s + thread, own = NxHash(float2(seed, 3.1)), d = u - NxDrift(thread, x, s), fine = lerp(0.18, 0.36, own), drawn = max(fine, 0.75 * soft), share = NxShare(s, thread);
        all += (share < k.works.x ? NX_MATTER : share < k.works.y ? NX_LIFE : share < k.works.z ? NX_MIND : NX_GOLD) *
            (exp(-d * d / (drawn * drawn)) * fine / drawn * (0.10 + 1.3 * own * own * own) * (0.80 + 0.75 * NxWander(1.1 * x - 0.31 * _NxShow.w, seed)));
    }
    return all;
}

// what lies nearer to the viewer is brighter
float NxNear(float z) { return lerp(1.25, 0.62, saturate((z + 1.6) / 2.6)); }

float4 NxClip(float3 p, out float pixels)
{
    float4 clip = TransformObjectToHClip(p);
    pixels = _NxShow.z / max(clip.w, 1e-4);
    return clip;
}

// which way on the screen it is from one place to the next
float2 NxAlong(float4 clip, float4 next)
{
    float2 dir = (next.xy / next.w - clip.xy / clip.w) * _ScreenParams.xy * 0.5;
    return dir / max(sqrt(dot(dir, dir)), 1e-4);
}

float3 NxEye() { return TransformWorldToObject(GetCameraPositionWS()); }

// how high on the screen a place stands: -1 the foot, 1 the top
float NxUp(float3 p)
{
    float3 v = TransformWorldToView(TransformObjectToWorld(p));
    return v.y / max(-v.z, 1e-4) * abs(UNITY_MATRIX_P._m11);
}

// the words at the top keep their ground: what comes up under them goes dark
float NxUnder(float up) { return 1 - smoothstep(_NxVeil.w - 0.10, _NxVeil.w + 0.04, up); }

#endif
