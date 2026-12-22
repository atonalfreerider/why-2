// The years ahead as roads (PersonRoads): flat cut slabs one behind the other, each road as broad as the share of the lives that go there. Every
// plate is laid out on the CPU into a small table (a column each: near end, far end, the way across, thickness, gold); here it is only put there,
// glided from the old place to the new, drifted a little where it lies loose, and lit. One road at a time is walked by a small figure of the
// same person; its plates light under the feet; a shard leaves the brow and lies down ahead. Small plates grow from the open palms into the
// first plate. The glow under the walker and the way of the flying shard are only light, drawn with the same vertices' law by a second
// material. Where one does not ask what may come, the roads give a third of their light and pass behind the river.
// Metres of the stage: x to their right, y up, z ahead.
Shader "Why/PnRoad"
{
    Properties
    {
        _Origin ("The start plate, metres of the stage; how far old roads have given way to new ones", Vector) = (0, 0.02, 0.55, 1)
        _Shown ("Light, how far into the years they are open, night, how far they stand back", Vector) = (1, 1.1, 0, 0)
        _Touch ("Share of the plates that light for what is touched", Vector) = (0, 0, 0, 0)
        _Walker ("Where the walker stands, the way it faces (radians)", Vector) = (0, 0, 0, 0)
        _Step ("Its stride, its height (0: none), how far ahead it is, how much the upper roads lean", Vector) = (0, 0.3, 0, 0)
        _Step2 ("How much it walks, how far its head is turned", Vector) = (0, 0, 0, 0)
        _Trail ("How much of the walked road's light is left", Vector) = (0, 0, 0, 0)
        _HandR ("The right palm, metres", Vector) = (0.45, 0.04, 0.4, 0)
        _HandL ("The left palm, metres", Vector) = (-0.55, 0.04, 0.3, 0)
        _Hold ("Half the breadth, height and near end of the first plate", Vector) = (0.3, 0, -0.09, 0)
        _Brow ("The brow, metres", Vector) = (0, 0.7, 0.1, 0)
        _Fly ("The plate the shard flies to, how far it has come, how bright where it has landed", Vector) = (-1, 0, 0, 0)
        _Unfold ("How far into the years the roads may open, how far they have unfolded from the hands", Vector) = (1.2, 1, 0, 0)
        _Point ("The road at the side the pointer is on, how much", Vector) = (1, 0, 0, 0)
        _Fall ("Where the light from the brow falls, metres, how much of it", Vector) = (0, 0, 0, 0)
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+12" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Origin, _Shown, _Touch, _Walker, _Step, _Step2, _Trail, _HandR, _HandL, _Hold, _Brow, _Fly, _Unfold, _Point, _Fall;
            CBUFFER_END

            TEXTURE2D_FLOAT(_PnRoad);
            TEXTURE2D_FLOAT(_PnRoadWas);
            float4 _PnOn[4];       // of each road from how far to how far ahead it is walked
            float4 _PnBars[3];     // the cut bars at 5, 10 and 20 years: from, to across, ahead, height

            #define PN_FAR 1.7937  // metres ahead of the start at which the twentieth year lies (PersonRoads.Far)
            #define PN_FIRST 128   // the column of the first plate, between the hands (PersonRoads.Choices)

            struct Attributes
            {
                float3 pos : POSITION;   // of a slab: across (-1, 1), along (0, 1), level (0 top, 1 edge, 2 under); of the walker: metres of a figure one metre high
                float4 what : TEXCOORD0; // of a slab: column, -, the facet's own tone, what it is; of the walker: tier, -, chance, 10 + part
                float3 corner : TEXCOORD1;
                float3 turns : TEXCOORD2;
                float4 shift : TEXCOORD3; // corner cut off (across, along), set in (across, along)
                float3 step0 : TEXCOORD4; // of the walker: where the corner is at four moments of a stride
                float3 step1 : TEXCOORD5;
                float3 step2 : TEXCOORD6;
                float3 step3 : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                  // as the eye sees it, z away from it
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 tier : TEXCOORD3;  // colour, chance of the facet's own
                nointerpolation float4 more : TEXCOORD4;  // light that runs over it, white edges, how bright in all, kind
                float2 soft : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Cell(Texture2D t, int col, int row) { return LOAD_TEXTURE2D_LOD(t, int2(col, row), 0); }

            // light that runs from plate to plate toward the years: one lights as the last goes out
            float Runs(float ahead, float phase)
            {
                float d = frac(PnRun(0.3) - ahead * 0.75 - phase);
                return smoothstep(0.0, 0.11, d) * exp(-d * 8.0);
            }

            struct Laid
            {
                float3 p0, p1, s0, s1;
                float h0, h1, thick, kind, gold, known, road, mid;
            };

            // a plate where it lies now: on its way from the old roads to the new ones
            Laid Lies(int col)
            {
                Laid o = (Laid)0;
                float4 a = Cell(_PnRoad, col, 0), b = Cell(_PnRoad, col, 1), c = Cell(_PnRoad, col, 2), d = Cell(_PnRoad, col, 3), e = Cell(_PnRoad, col, 4);
                float4 a0 = Cell(_PnRoadWas, col, 0), b0 = Cell(_PnRoadWas, col, 1), c0 = Cell(_PnRoadWas, col, 2), d0 = Cell(_PnRoadWas, col, 3), e0 = Cell(_PnRoadWas, col, 4);
                float blend = saturate(_Origin.w * 1.3 - 0.3 * frac(col * 0.618034));
                blend = blend * blend * (3 - 2 * blend);
                // a plate that is new or goes away keeps its place and only grows or shrinks
                float grown = 1;
                if (d0.w < 0.5) { a0 = a; b0 = b; c0 = c; d0 = d; e0 = e; grown = blend; }
                if (d.w < 0.5) { a = a0; b = b0; c = c0; d = d0; e = e0; grown = 1 - blend; }
                o.kind = d.w;
                if (o.kind < 0.5) return o;
                a = lerp(a0, a, blend);
                b = lerp(b0, b, blend);
                o.p0 = a.xyz;
                o.p1 = b.xyz;
                o.h0 = a.w * grown;
                o.h1 = b.w * grown;
                o.s0 = normalize(lerp(c0.xyz, c.xyz, blend) + 1e-5);
                o.s1 = normalize(lerp(d0.xyz, d.xyz, blend) + 1e-5);
                o.thick = lerp(c0.w, c.w, blend);
                o.gold = blend > 0.5 ? e.x : e0.x;
                o.known = blend > 0.5 ? e.y : e0.y;
                o.road = e.z;
                o.mid = lerp(e0.w, e.w, blend);
                return o;
            }

            // the place of a vertex of a slab: across, along, level; up is what stands on the slab
            float3 OnSlab(Laid l, float3 pos, float4 shift, out float3 up)
            {
                float v = pos.y;
                float3 p = lerp(l.p0, l.p1, v), side = normalize(lerp(l.s0, l.s1, v));
                float half = lerp(l.h0, l.h1, v);
                float3 way = l.p1 - l.p0;
                float len = max(1e-4, length(way));
                way /= len;
                up = normalize(cross(way, side));
                // corners are cut off on the plates of the broad road and where one chooses; a whole road has none
                bool whole = l.kind > 1.5 && l.kind < 2.5;
                // where one chooses, the corners are cut far: eight sides
                float cham = whole ? 0 : l.kind > 2.5 ? min(0.55 * half, 0.30 * len) : min(0.022, min(0.22 * half, 0.22 * len));
                float bevel = min(0.011, min(0.22 * half, 0.2 * len));
                float across = pos.x * half + shift.x * cham + shift.z * bevel;
                float along = shift.y * cham + shift.w * bevel * (whole ? 0.0 : 1.0);
                float drop = pos.z > 1.5 ? l.thick + 0.004 : pos.z > 0.5 ? min(0.008, 0.5 * l.thick) : 0;
                return p + side * across + way * along - up * drop;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int col = (int)(v.what.x + 0.5), kind = (int)(v.what.w + 0.5);
                float3 q = 0, tier = PN_MIND;
                float lit = 0, white = 0, own = 0.5, bright = 1;
                // at a door that looks elsewhere the roads are not there at all
                float present = smoothstep(0.20, 0.45, _Shown.x), much = lerp(0.55, 1.15, saturate((_Shown.x - 0.3) / 0.7)) * lerp(1.0, 0.28, _Shown.z) * _PnShow.x;
                // while something else is asked they stand back: a third of their light
                much *= lerp(1.0, 0.43, _Shown.w);
                o.corner = v.corner;
                o.turns = v.turns;

                if (kind == 0 || kind == 6)
                {
                    bool shard = kind == 6;
                    if (shard) col = (int)(_Fly.x + 0.5);
                    if (shard && (_Fly.x < -0.5 || _Fly.y <= 0.0 || _Fly.y >= 1.0)) return o;
                    Laid l = Lies(col);
                    if (l.kind < 0.5) return o;

                    float3 h = PnDice((uint)col, 7u);
                    // the plates open toward the years, one after the other: all of them only where one asks what may come
                    float open = saturate((min(_Shown.y, _Unfold.x) - l.mid / PN_FAR) * 7) * present;
                    if (open < 0.01) return o;
                    float wide = sqrt(open);
                    l.h0 *= wide;
                    l.h1 *= wide;
                    float3 middle = 0.5 * (l.p0 + l.p1);
                    l.p0 = lerp(middle, l.p0, open);
                    l.p1 = lerp(middle, l.p1, open);
                    // where it lies loose it drifts
                    float loose = l.kind < 1.5 ? smoothstep(0.35, 1.0, l.mid / PN_FAR) : 0;
                    float bob = 0.012 * loose * sin(6.2832 * (PnRun(0.07 + 0.05 * h.z) + h.z));
                    l.p0.y += bob;
                    l.p1.y += bob;
                    // the upper roads lean toward the places that grow; each end by where it is, so that the road stays whole
                    l.p0.x += _Step.w * l.p0.z * smoothstep(0.15, 0.65, l.p0.y);
                    l.p1.x += _Step.w * l.p1.z * smoothstep(0.15, 0.65, l.p1.y);

                    float3 up;
                    if (l.kind > 1.5 && l.kind < 2.5 && l.gold > 0.5)
                    {
                        float4 on_ = _PnOn[(int)(l.road + 0.5)];
                        float woken = max(l.mid > on_.x - 0.02 && l.mid < on_.y + 0.02 ? _Trail.x : 0.0, abs(l.road - _Point.x) < 0.5 ? _Point.y : 0.0);
                        l.thick *= lerp(0.45, 1.0, woken);
                    }

                    float3 p = OnSlab(l, v.pos, v.shift, up);
                    if (shard)
                    {
                        // it leaves the brow small and turning, flies ahead in a flat arc and lies down as that plate
                        float t = _Fly.y, e = t * t * (3 - 2 * t);
                        float3 centre = 0.5 * (l.p0 + l.p1), from = _Brow.xyz - _Origin.xyz;
                        float3 c = p - centre;
                        float turn = (1 - e) * 2.6, cs = cos(turn), sn = sin(turn);
                        float3 axis = normalize(float3(0.8, 0.5, -0.35));
                        c = c * cs + cross(axis, c) * sn + axis * dot(axis, c) * (1 - cs);
                        p = lerp(from, centre, e) + c * lerp(0.32, 1.04, e * e) + float3(0, 0.16 * sin(3.14159 * t) + 0.014 * e, 0);
                    }

                    q = _Origin.xyz + p;

                    float far = saturate(l.mid / PN_FAR);
                    bool other = l.kind > 1.5 && l.kind < 2.5, choose = l.kind > 2.5, sinks = l.road > 2.5;
                    tier = l.gold > 0.5 ? PN_GOLD : PN_MIND;
                    white = l.known;
                    own = saturate(v.what.z + 0.3 * (h.x - 0.5));
                    // further off the two faces of a plate come nearer in tone: the road stays one, and does not read as rungs
                    if (l.kind < 1.5) own = lerp(own, 0.55, 0.65 * far);
                    lit = 0.08 + 0.55 * Runs(l.mid, l.road * 0.13);
                    // a place to choose shines a little and is edged, so that it is found
                    if (choose) { lit += 0.45; white = max(white, 0.75); }
                    // the others lie back: dimmer and thinner in body. The broad road is the brightest thing there is
                    bright = other ? 0.72 : choose ? 1.12 : lerp(1.18, 1.0, far);
                    if (sinks) bright *= lerp(1.05, 0.80, smoothstep(0.3, 1.0, far));
                    // the one that sinks may stay darker, but it has its joints and its sides like a road
                    if (other && !sinks)
                    {
                        // one deck of light: its joints are barely seen, and no face of a plate is darker than the next
                        own = 0.55 + 0.2 * (v.what.z - 0.5);
                        if (o.turns.x > 0.3 && o.turns.x < 0.5) o.turns.x = 0.12;
                        if (o.turns.y > 0.3 && o.turns.y < 0.5) o.turns.y = 0.12;
                        if (o.turns.z > 0.3 && o.turns.z < 0.5) o.turns.z = 0.12;
                    }

                    // what is touched: so many of the plates light up as its part is of all they put out
                    if (h.y < _Touch.x) lit += 1.3;

                    // the light from the brow lies on the slabs it falls on
                    float3 lies = _Origin.xyz + 0.5 * (l.p0 + l.p1) - _Fall.xyz;
                    lit += 0.45 * _Fall.w * exp(-dot(lies.xz, lies.xz) / 0.055);

                    float4 on = _PnOn[(int)(l.road + 0.5)];
                    bool walked = l.mid > on.x - 0.02 && l.mid < on.y + 0.02;
                    if (walked)
                    {
                        // the road that is walked: each plate lights as it is stepped on and stays so for a moment
                        float back = _Step.z - l.mid;
                        float trod = smoothstep(-0.07, 0.03, back);
                        float fresh = trod * exp(-max(0, back) / 0.22);
                        lit += _Trail.x * (0.10 + trod * 0.14 + 1.5 * fresh);
                        white = max(white, _Trail.x * fresh * 0.55);
                        bright = lerp(bright, 1.08, _Trail.x);
                    }
                    else bright *= 1 - 0.16 * _Trail.x;

                    // a golden ramp is the least likely of all: thin and at half the light until the walker goes there or the pointer is on it
                    if (other && l.gold > 0.5)
                    {
                        float woken = max(walked ? _Trail.x : 0.0, abs(l.road - _Point.x) < 0.5 ? _Point.y : 0.0);
                        bright *= lerp(0.48, 1.0, woken);
                        lit *= lerp(0.3, 1.0, woken);
                        white *= lerp(0.35, 1.0, woken);
                    }

                    // where the shard has landed the plate flashes
                    if (!shard && abs(_Fly.x - col) < 0.5 && _Fly.z > 0) { lit += 2.2 * _Fly.z; white = max(white, _Fly.z); bright = 1.15; }
                    if (shard) { lit = 1.4; white = 0.6; bright = 1.1; }
                }
                else if (kind == 1)
                {
                    // the years: cut bars under the broad road, standing out at its sides
                    float4 bar = _PnBars[col];
                    float open = saturate((min(_Shown.y, _Unfold.x) - bar.z / PN_FAR) * 7) * present;
                    if (bar.y <= bar.x || open <= 0.01) return o;
                    float mid = 0.5 * (bar.x + bar.y), half = 0.5 * (bar.y - bar.x) * open;
                    float in_ = v.pos.z > 0.5 ? 0.0 : 0.006;
                    float level = v.pos.z > 1.5 ? -0.016 : v.pos.z > 0.5 ? -0.005 : 0;
                    q = _Origin.xyz + float3(mid + v.pos.x * (half - in_), bar.w + level, bar.z + (v.pos.y - 0.5) * (0.030 - 2 * in_));
                    bright = 0.75;
                    own = v.what.z;
                    tier = lerp(PN_MIND, PN_WHITE, 0.30);
                    lit = 0.25;
                }
                else if (kind == 7)
                {
                    // the road begins in the open palms: three small plates from each, larger and larger, the last one against the first plate
                    int hand = col >= 3 ? 1 : 0, k = col - 3 * hand;
                    // who sleeps holds nothing: no road begins in their hands
                    float open = saturate(_Shown.y * 6 - 0.6 * k) * present * (1.0 - _Shown.z);
                    if (open < 0.01) return o;
                    float sx = hand == 0 ? 1.0 : -1.0;
                    float3 from = (hand == 0 ? _HandR.xyz : _HandL.xyz) + float3(0, 0.030, 0.012);
                    // as a hint they lie just over the palm, small, and go nowhere yet; asked what may come, they reach for the first plate
                    float joined = smoothstep(0.0, 1.0, saturate(_Unfold.y * 1.6));
                    float3 to = lerp(from + float3(sx * 0.050, 0.085, 0.095), _Origin.xyz + float3(sx * _Hold.x * 0.82, _Hold.y - 0.006, _Hold.z + (hand == 0 ? 0.230 : 0.040)), joined);
                    // where each begins and ends on the way from the palm: a finger between them, each longer than the one before. On their way they
                    // swing out to the side, so that a road is seen to begin in each hand and none lies under the first plate
                    float s0 = k == 0 ? 0.0 : k == 1 ? 0.235 : 0.575, s1 = k == 0 ? 0.205 : k == 1 ? 0.545 : 0.97, s = 0.5 * (s0 + s1);
                    float3 bob = float3(0, 0.003 * sin(6.2832 * (PnRun(0.21) + 0.37 * col)), 0);
                    // (the cameras that ask look from the right hand's side: its road meets the first plates further ahead, the left one's swings out)
                    float3 out_ = (hand == 0 ? float3(0.03, 0.0, 0.04) : float3(sx * clamp(0.62 - abs(from.x), 0.05, 0.27), 0.085, -0.015)) * joined;
                    float3 a = lerp(from, to, s0) + out_ * sin(3.14159 * s0) + bob, b = lerp(from, to, s1) + out_ * sin(3.14159 * s1) + bob;
                    float3 way = normalize(b - a);
                    Laid l = (Laid)0;
                    l.p0 = a - _Origin.xyz;
                    l.p1 = lerp(a, b, open) - _Origin.xyz;
                    float broad = max(0.072, _Hold.x * 0.32) * lerp(0.62, 1.0, joined);
                    l.h0 = lerp(0.026, broad, s0) * open;
                    l.h1 = lerp(0.026, broad, s1) * open;
                    l.s0 = l.s1 = normalize(cross(float3(0, 1, 0), way));
                    l.thick = lerp(0.007, 0.018, s);
                    l.kind = 1;
                    float3 up;
                    q = _Origin.xyz + OnSlab(l, v.pos, v.shift, up);
                    float d = frac(PnRun(0.5) - 0.55 * s + 0.5 * hand);
                    lit = (0.14 + 0.9 * smoothstep(0.0, 0.14, d) * exp(-d * 6.0)) * lerp(0.6, 1.0, joined);
                    // a hint: dark, but not so dark that it is not seen
                    much *= lerp(1.45, 1.0, joined);
                    // of the same stuff as the plate they grow into
                    // no gold in a hint: it would be the first thing looked at
                    tier = Lies(PN_FIRST).gold > 0.5 && joined > 0.5 ? PN_GOLD : PN_MIND;
                    own = saturate(v.what.z + 0.2 * (s - 0.5));
                    bright = 1.02;
                }
                else if (kind == 4)
                {
                    // a short tail of light behind the shard, bright where it is and soon gone: not a line back to the brow
                    if (_Fly.x < -0.5 || _Fly.y <= 0.0 || _Fly.y >= 1.0) return o;
                    Laid l = Lies((int)(_Fly.x + 0.5));
                    if (l.kind < 0.5) return o;
                    float3 centre = 0.5 * (l.p0 + l.p1), from = _Brow.xyz - _Origin.xyz;
                    float3 at[2];
                    float t = max(0, _Fly.y - 0.15 * (1 - v.pos.y)), t2 = t + 0.012;
                    for (int k = 0; k < 2; k++)
                    {
                        float u = k == 0 ? t : t2, e = u * u * (3 - 2 * u);
                        at[k] = _Origin.xyz + lerp(from, centre, e) + float3(0, 0.16 * sin(3.14159 * u), 0);
                    }

                    float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                    float3 side = normalize(cross(at[1] - at[0], eye - at[0]) + 1e-6);
                    q = at[0] + side * v.pos.x * 0.016 * v.pos.y;
                    bright = present * _PnShow.x * v.pos.y * sqrt(v.pos.y) * sin(3.14159 * min(1, _Fly.y * 1.05));
                    tier = lerp(PN_MIND, PN_WHITE, 0.45);
                    o.soft = float2(v.pos.x, 0);
                }
                else if (kind == 5)
                {
                    bright = present * _PnShow.x;
                    if (_Step.y <= 0.001 || bright <= 0.01) return o;
                    q = _Walker.xyz + float3(v.pos.x * 0.11, 0.004, v.pos.z * 0.11);
                    tier = lerp(PN_MIND, PN_WHITE, 0.45);
                    bright *= 0.7 * _Step.y / 0.3;
                    o.soft = v.pos.xz;
                }
                else
                {
                    // the walker: the same person small (person_bodies.py, net 4), gliding through four moments of a stride; the head turns
                    // where it chooses, the shoulders a little with it
                    if (_Step.y <= 0.001) return o;
                    float quarter = frac(_Step.x / 6.2831853) * 4.0, t = frac(quarter);
                    int k = (int)quarter;
                    float3 a = k == 0 ? v.step0 : k == 1 ? v.step1 : k == 2 ? v.step2 : v.step3;
                    float3 b = k == 0 ? v.step1 : k == 1 ? v.step2 : k == 2 ? v.step3 : v.step0;
                    float3 p = lerp(v.pos, lerp(a, b, t), _Step2.x);
                    bool head = v.what.y > 0.5;
                    float turn = _Step2.y * (head ? 1.0 : 0.35 * smoothstep(0.55, 0.82, p.y));
                    float c = cos(turn), s = sin(turn);
                    p = float3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c);
                    p *= _Step.y;
                    float cy = cos(_Walker.w), sy = sin(_Walker.w);
                    q = _Walker.xyz + float3(p.x * cy + p.z * sy, p.y, -p.x * sy + p.z * cy);
                    tier = col == 0 ? PN_MATTER : col == 1 ? PN_LIFE : head ? lerp(PN_MIND, PN_WHITE, 0.12) : PN_MIND;
                    own = v.what.z;
                    lit = head ? 0.22 : 0.40;
                    o.soft = float2(head ? 1 : 0, 0);
                    much = max(much, lerp(0.98, 0.42, _Shown.w) * _PnShow.x);
                }

                float3 world = TransformObjectToWorld(q), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                // standing back, they are drawn as if far behind where they are: the river, which runs over them, passes in front; what
                // lies in the hands stays there
                if (_Shown.w > 0.001 && kind != 7) o.positionCS.z = PnNearer(o.positionCS, q, -3.5 * _Shown.w);
                o.at = float3(view.x, view.y, -view.z);
                o.tier = float4(tier, own);
                float under = PnUnder(o.positionCS, kind >= 10 ? 0.0 : 0.55);
                o.more = float4(lit, white, bright * (kind == 0 || kind == 1 || kind >= 6 ? much : 1) * under, kind);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int kind = (int)(i.more.w + 0.5);
                if (kind == 4) return half4(i.tier.rgb * i.more.z * saturate(1 - i.soft.x * i.soft.x) * saturate(1 - i.soft.x * i.soft.x) * 0.55, 0);
                if (kind == 5)
                {
                    float a = max(0, exp(-3.2 * dot(i.soft, i.soft)) - 0.04);
                    return half4(i.tier.rgb * i.more.z * a * 0.5, 0);
                }

                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.tier.a, 0.85);
                bool head = kind >= 10 && i.soft.x > 0.5;
                float edge = WhyFacetEdge(i.corner, i.turns, head ? 1.5 : kind >= 10 ? 1.2 : 1.25, kind >= 10 ? 0.07 : 0.015);
                // the walker is lit from within a little, so that it is found on its road; its head is dark glass with a lit brow, as theirs is
                float3 colour = WhyFacetLight(i.tier.rgb, head ? tone * 0.45 + 0.08 : kind >= 10 ? tone + 0.12 : tone * 0.9 + 0.02, edge * (head ? 1.5 : 1.0 + 0.3 * i.more.x), i.more.x);
                colour += PN_WHITE * edge * i.more.y * 0.75;
                return half4(colour * i.more.z, 1);
            }
            ENDHLSL
        }
    }
}
