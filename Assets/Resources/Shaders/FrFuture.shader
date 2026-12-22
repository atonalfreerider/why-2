// What can happen next, as loose grain: every grain belongs to one of 200 possible worlds and stands where that world puts the ground
// (FrontierFutures.cs). Many worlds in one place are bright, few are thin. The same grain makes the knots of the events, the light
// that runs from an event to the lands it touches, and the sizes a company may have in ten years. Last, a calm shade under the words.
Shader "Why/FrFuture"
{
    Properties
    {
        _Kind ("0 whole lands, 1 round the focus, 2 events, 3 from an event to the lands, 4 a company's sizes, 5 one land, 6 its second coast, 7 shades under words", Float) = 0
        _Alpha ("Strength", Float) = 1
        _Focus ("Tile of the grains of one land or round the focus", Float) = -1
        _Lattice ("Side of the finest cell, half the lattice in cells, share of the finest and of the coarsest level; one land: share of its grains", Vector) = (1, 1, 1, 1)
        _Origin ("Cell under the focus, finest level", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-140" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrFuture"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha   // light adds itself (alpha 0), a shade covers
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Kind;
                float _Alpha;
                float _Focus;
                float4 _Lattice;
                float4 _Origin;
            CBUFFER_END

            #define FR_EVENTS 12
            #define FR_LANES 20
            #define FR_SAID 36

            // a column per world, a row per land: log10 on incomes, on what owners have, on people; its light. Below them a column per
            // land: the middle of all worlds and how far they lie apart, for incomes and for owners; then how bright its owners are, and
            // what the event asked about does to incomes and to owners and when it gets there
            TEXTURE2D_FLOAT(_FrWorlds);
            float4 _FrOwn;                     // the tiles that have grains of their own close by, and how far those are up
            float4 _FrField;                   // worlds, how far they are packed into the ground 0..1, seconds since the event was asked, pixels against 1080
            float4 _FrKnot[FR_EVENTS];         // an event's middle in frontier space, its radius
            float4 _FrKnotLook[FR_EVENTS];     // colour, strength
            float4 _FrKnotFoot[FR_EVENTS];     // the ground below it, how tight it is wound 0..1
            float4 _FrLaneFrom[FR_LANES];      // where a lane leaves, seconds before it starts
            float4 _FrLaneTo[FR_LANES];        // tile, place in it (2025 size), share of all grains up to this lane
            float4 _FrLaneLook;                // colour, lanes in use
            float4 _FrBody;                    // a company's middle in frontier space, its radius
            float _FrMakeUp;                   // what makes up for the dimmer ground
            float4 _FrBodyLook;                // its height in steps, the ground below it; what it works on: matter, matter and life
            float4 _FrSize[25];                // its size against today's in a hundred futures
            float4 _FrSaid[FR_SAID];           // a word's place in frontier space, how dark its shade is
            float4 _FrSaidBox[FR_SAID];        // half its width and height, its offset from the place: screens

            struct Attributes
            {
                float4 pos : POSITION;
                float4 corner : TEXCOORD0;     // corner of the grain, two more numbers
                uint id : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float3 uv : TEXCOORD0;         // corner; 0 for a grain, -1 for a glow, 2 + the middle of a veil, 9 for a shade
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Loose grain keeps the colour of what it is: the work its people live from at that place in that year, gold for owners. Dim where
            // two colours meet, and calmer from afar, where only gold may shine.
            float3 Wears(int tile, float2 m, float rank, float3 at, float high, inout float light)
            {
                float score = FrWorkOf(tile, m, rank, FrPixel(at) * _FrField.w, 0);
                float afar = FrAfar();
                light *= lerp(lerp(0.3, 1, FrSeam(tile, score, 0.13)) * lerp(1, 0.66, afar), 1, high);
                float3 c = FrTierLight(FrTierOf(tile, score));
                return lerp(lerp(c, dot(c, float3(0.25, 0.55, 0.20)).xxx, 0.12 * afar), FR_GOLD, high);
            }

            // A height in steps when what is owned there is multiplied by 10^k.
            float FrTimes(float s, float k) { return sign(s) * log10(1 + (pow(10, abs(s)) - 1) * pow(10, k)); }

            #define FR_SPREAD 20               // the row below the lands: how far the worlds lie apart
            #define FR_TURN 0.08984375         // lives of a grain a second: a whole number of them in the clock's 4096 s
            #define FR_TURNS 368u

            // One grain of the field: where its world puts the ground at a place, and how bright it is.
            void Field(uint grain, int tile, float2 m, float2 rank, float lit, inout float3 p, inout float3 col, inout float light, inout float size)
            {
                float t = _FrShow.w, pack = _FrField.y;
                int zone = (int)round(_FrZone[tile].x);
                float2 h = float2(FrHash((int)grain, 3, 17u), FrHash((int)grain, 5, 18u)), c = m / _FrTile[tile].w;
                // a grain leaves the ground for its world's height, stays a while and goes; the next time it belongs to another world.
                // Neighbours go at about the same time, so the haze rolls over the land
                float age = t * FR_TURN + 0.5 * h.x + 0.34 * sin(2.3 * c.x + 1.1 * c.y + tile) + 0.26 * sin(2.9 * c.y - 1.7 * c.x + 1.3 * tile) + 2;
                float turn = floor(age), f = age - turn;
                int world = (int)(FrHash((int)grain, (int)((uint)turn % FR_TURNS), 23u) * _FrField.x);
                float4 w = LOAD_TEXTURE2D_LOD(_FrWorlds, int2(world, zone), 0);

                float s = FrSteps(zone, FrGroundRank(rank.x));
                float there = FrTimes(s, lerp(w.x, w.y, smoothstep(2.0, 3.5, s)));
                float steps = lerp(s, there, smoothstep(0, 0.45, f) * (1 - pack));
                float2 home = m;
                m *= lerp(1, pow(10, 0.5 * w.z), 1 - pack);
                p = FrPlace(tile, m, steps);

                float alive = smoothstep(0, 0.12, f) * smoothstep(1, 0.72, f), spark = FrHash((int)grain, 7, 19u);
                // dust with a few sparks in it; it breathes in slow waves that cross the land
                light = lit * (0.55 + 0.9 * spark * spark * spark) * (0.78 + 0.22 * sin(6.2832 * h.x + 0.7 * t + 2.4 * p.x - 1.9 * p.z));
                light *= lerp(w.w * alive, 0.55, pack);
                float under = FrUnder(steps) * _FrSea.y, owner = FrOwner(s), high = smoothstep(2.0, 3.5, s);
                col = Wears(tile, home, rank.x, p, owner, light);
                float4 e = LOAD_TEXTURE2D_LOD(_FrWorlds, int2(zone, FR_SPREAD + 1), 0);
                light *= (1 - 0.7 * under) * _FrZone[tile].y * _FrMakeUp * lerp(1, e.x, owner);
                size = 0.8 + 0.3 * saturate(steps - 2.7) + 0.55 * spark * spark;

                // people whom the event puts below the line the viewer chose: the shore moved in over them
                float before = FrTimes(s, -lerp(e.y, e.z, high)), lost = _FrSea.y * step(_FrSea.x, before) * step(s, _FrSea.x) * (1 - pack);
                if (lost > 0)
                {
                    // they flash as they go, and go out slowly
                    float since = max(0, _FrField.z - e.w);
                    light = lost * (0.3 + spark) * alive * (0.35 + 0.15 * sin(2.2 * t + 6.2832 * h.x) + 1.8 * exp(-0.8 * since)) * saturate(1.5 * lit);
                    size += 0.2;
                }
            }

            // How far a point lies below the ground of a tile, by its nearest texel; less than 0 over it.
            float Over(int tile, int zone, float3 p)
            {
                float4 q = _FrTile[tile];
                float2 c = ((p.xz - q.xy) / (q.z * q.w) * 0.5 + 0.5) * _FrLaw.y;
                if (any(c < 0) || any(c >= _FrLaw.y)) return -1;
                float2 r = FrTexel(tile, (int)c.x, (int)c.y);
                return r.y > 0 ? FrHeight(FrSteps(zone, FrGroundRank(r.x))) - p.y : -1;
            }

            // A veil of light that stands where the ground may stand: as tall as the worlds lie apart, brightest at their middle.
            // Returns the middle in the veil's own measure, -1 at its foot and 1 at its head.
            float Veil(uint grain, int tile, float2 m, float rank, float lit, float corner, inout float3 p, inout float3 col, inout float light, inout float size)
            {
                float t = _FrShow.w;
                int zone = (int)round(_FrZone[tile].x);
                float s = FrSteps(zone, FrGroundRank(rank)), owners = smoothstep(2.0, 3.5, s);
                float4 w = LOAD_TEXTURE2D_LOD(_FrWorlds, int2(zone, FR_SPREAD), 0);
                float mid = lerp(w.x, w.z, owners), wide = lerp(w.y, w.w, owners);
                p = FrPlace(tile, m, FrTimes(s, mid));
                float pixel = FrPixel(p), at = p.y;
                float foot = min(FrHeight(FrTimes(s, mid - 1.4 * wide)), at - 2 * pixel), head = max(FrHeight(FrTimes(s, mid + 2.3 * wide)), at + 4 * pixel);
                p.y = lerp(foot, head, 0.5 * corner + 0.5);
                // it waves like a curtain
                float2 xz = p.xz;
                float wave = 0.5 + 1.1 * FrNoise(xz * 4.5 + float2(0.16, -0.11) * t, 51u) + 0.9 * FrNoise(xz * 23 + float2(-0.32, 0.41) * t, 52u);
                float under = FrUnder(s) * _FrSea.y;
                float tall = (head - foot) / pixel;
                size = clamp(0.11 * tall, 1.1, 2.4);
                // the taller they stand, the more of them lie over one another
                light = 4 / (tall + 8) * lit * (0.25 + 1.2 * saturate(wave)) * (1 - _FrField.y) * (1 - 0.8 * under) * _FrZone[tile].y * _FrMakeUp;
                col = Wears(tile, m, rank, p, FrOwner(s), light);
                return 2 * (at - foot) / (head - foot) - 1;
            }

            // The shade under one word, over the land as the words are.
            Varyings Shade(Attributes v, Varyings o)
            {
                int i = (int)round(v.pos.x);
                float4 word = _FrSaid[i], box = _FrSaidBox[i], cs = TransformObjectToHClip(word.xyz);
                if (word.w <= 0.004 || cs.w <= 0) return o;
                cs.xy += (box.zw + v.corner.xy * box.xy) * cs.w * float2(1, _ProjectionParams.x);
                cs.z = 0.999 * UNITY_NEAR_CLIP_VALUE * cs.w;
                o.posCS = cs;
                // the soft rim is as wide as at 1080 lines on every screen
                o.color = float4(box.xy * float2(0.5 * _ScreenParams.x / _ScreenParams.y * 1080 / 26, 540.0 / 14), 0, word.w);
                o.uv = float3(v.corner.xy, 9);
                return o;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = float4(0, 0, -10, 1);
                float3 p = 0, col = 1;
                float light = 0, size = 1.2;
                uint grain = v.id / 3u;
                float t = _FrShow.w;
                int kind = (int)round(_Kind);
                if (kind == 7) return Shade(v, o);

                float veil = 0;                // 0: a grain; else 2 + where the middle of a veil lies
                float3 along = 0;              // the way a grain runs, 0: it stands
                if (kind == 0 || kind == 1 || kind == 5)
                {
                    int tile = (int)round(kind == 0 ? v.pos.z : _Focus);
                    float4 q = _FrTile[tile];
                    float2 m = v.pos.xy * q.w, rank = float2(v.pos.w, 1);
                    float lit = v.corner.z, upright = v.corner.w;
                    uint id = grain;
                    if (kind == 0)
                    {
                        // a land close by has grains of its own
                        lit *= 1 - (tile == (int)round(_FrOwn.x) ? _FrOwn.z : 0) - (tile == (int)round(_FrOwn.y) ? _FrOwn.w : 0);
                    }
                    else if (kind == 5)
                    {
                        // as many as its room on the screen can hold
                        lit *= saturate((_Lattice.x - FrHash((int)grain, 9, 31u)) * 12);
                        id += 7919u;
                    }
                    else
                    {
                        int level = (int)round(v.pos.z), seed = (int)round(_Origin.z) + level;
                        float cell = _Lattice.x * exp2(level);
                        int2 c = (int2)round(v.pos.xy) + (int2)floor(_Origin.xy * exp2(-level));
                        float2 j = float2(FrHash(c.x, c.y, 301u + (uint)seed), FrHash(c.x, c.y, 341u + (uint)seed));
                        m = (c + 0.5 + (j - 0.5) * 0.94) * cell;
                        lit = (level == 0 ? _Lattice.z : level == 2 ? _Lattice.w : 1) * (1 - smoothstep(0.6, 1.0, length((v.pos.xy + 0.5) / _Lattice.y)));
                        id = FrBits(c.x, c.y, 401u + (uint)seed) & 0xFFFFFu;
                    }

                    if (lit <= 0.002) return o;
                    if (kind != 0)
                    {
                        rank = FrRank(tile, m, FrFine(q.xy + m));
                        if (rank.y < 0) return o;
                    }

                    if (kind == 1)
                    {
                        float crest = saturate(SAMPLE_TEXTURE2D_ARRAY_LOD(_FrCrest, sampler_FrCrest, m / (q.z * q.w) * 0.5 + 0.5, tile, 0).r * 3.2 - 2.2);
                        lit *= 0.42 + 0.55 * smoothstep(1.4, 3.6, FrSteps((int)round(_FrZone[tile].x), rank.x)) + 0.6 * crest + 0.5 * (1 - smoothstep(0, 0.02, rank.y));
                        upright = step(FrHash((int)id, 1, 33u), 0.05 + 0.25 * crest);
                    }

                    if (upright > 0.5) veil = 2 + Veil(id, tile, m, rank.x, lit, v.corner.y, p, col, light, size);
                    else
                    {
                        Field(id, tile, m, rank, lit, p, col, light, size);
                        size *= kind == 0 ? 1 : 1.2;
                    }
                }
                else if (kind == 2)
                {
                    int e = (int)round(v.pos.x);
                    float4 k = _FrKnot[e], look = _FrKnotLook[e], foot = _FrKnotFoot[e];
                    if (look.w <= 0) return o;
                    col = look.rgb;
                    float3 loose = float3(v.pos.zw, v.corner.w) - 0.5;
                    if (v.corner.z < 0.5)
                    {
                        // one closed thread wound round itself, looser where the odds are small, with light running along it
                        float a = 6.2832 * v.pos.y, turn = t * 0.21 + e * 1.7, run = 0.5 + 0.5 * sin(2 * a - 1.1 * t + e);
                        float3 q = float3(sin(2 * a) + 0.62 * sin(5 * a + 1.3), cos(3 * a) + 0.55 * cos(4 * a + 0.4), sin(3 * a + 0.9) + 0.62 * cos(5 * a)) * 0.62;
                        q = q * (1 + 0.07 * sin(3 * a + 0.8 * t + e)) + loose * lerp(0.55, 0.13, foot.w);
                        q.xz = float2(q.x * cos(turn) - q.z * sin(turn), q.x * sin(turn) + q.z * cos(turn));
                        p = k.xyz + q * k.w;
                        light = look.w * (0.26 + 0.9 * run * run * run);
                        size = 0.7 + 0.35 * v.pos.w;
                    }
                    else if (v.corner.z < 1.5)
                    {
                        // its heart, hot in the middle
                        float hot = saturate(1 - 2.4 * length(loose));
                        p = k.xyz + 1.25 * loose * k.w;
                        col = lerp(col, 1, 0.6 * hot);
                        light = look.w * (0.2 + 1.5 * hot);
                        size = 0.8 + 0.4 * hot;
                    }
                    else if (v.corner.z < 2.5)
                    {
                        p = k.xyz;
                        veil = -1;
                        light = look.w * 0.10;
                        size = lerp(0.8, 2.2, v.pos.y) * k.w / (FrPixel(p) * _FrField.w);
                    }
                    else
                    {
                        // what falls from it to its place
                        float f = frac(v.pos.y + t * 0.11);
                        p = lerp(k.xyz, foot.xyz, f * f);
                        p.xz += (v.pos.zw - 0.5) * k.w * 0.5 * (1 - f);
                        light = look.w * 0.5 * smoothstep(0, 0.15, f) * smoothstep(1, 0.75, f);
                        size = 0.8;
                    }
                }
                else if (kind == 3)
                {
                    int lane = 0, last = (int)round(_FrLaneLook.w) - 1;
                    if (last < 0) return o;
                    while (lane < last && v.pos.x > _FrLaneTo[lane].w) lane++;
                    float4 from = _FrLaneFrom[lane], to = _FrLaneTo[lane];
                    int tile = (int)round(to.x);
                    float4 q = _FrTile[tile];
                    float2 j = float2(FrHash((int)grain, 1, 61u), FrHash((int)grain, 2, 62u));
                    float a = 6.2832 * j.x, r = j.y * 0.18 * q.z;
                    float2 m = (to.yz + float2(cos(a), sin(a)) * r) * q.w, rank = FrRank(tile, m, 0.01 * q.w);
                    if (rank.y < 0) return o;
                    float3 b = FrPlace(tile, m, FrSteps((int)round(_FrZone[tile].x), FrGroundRank(rank.x)));
                    // the first light needs its time to arrive (FrontierFutureLayer.Arrives)
                    float far = distance(from.xz, b.xz), span = 1.5 + 0.28 * far, f = frac(v.pos.y + t / span), since = _FrField.z - from.w;
                    if (f * span > since) return o;
                    float3 mid = lerp(from.xyz, b, 0.42);
                    mid.y = max(from.y, b.y) + 0.10 + 0.15 * far;
                    mid.xz += (v.pos.zw - 0.5) * (0.015 + 0.007 * far);
                    p = lerp(lerp(from.xyz, mid, f), lerp(mid, b, f), f);
                    along = (2 * (1 - f) * (mid - from.xyz) + 2 * f * (b - mid)) * 0.02 / span;
                    col = _FrLaneLook.rgb;
                    // brightest at the head of the first wave
                    float head = exp(-2.5 * abs(since - f * span)) * smoothstep(span + 1, span, since);
                    light = (0.22 + 1.1 * head) * smoothstep(0, 0.04, f) * smoothstep(1.0, 0.88, f) * (0.25 + 1.1 * v.corner.w * v.corner.w);
                    size = 0.65 + 0.35 * v.corner.w * v.corner.w;
                }
                else if (kind == 6)
                {
                    // where the shore of the land asked about runs in one of the worlds: on the slope while the sea is raised, else round
                    // the land, which has as much room as it has people
                    int tile = (int)round(v.pos.z), world = (int)round(v.pos.w);
                    if (world < 0) return o;
                    int zone = (int)round(_FrZone[tile].x);
                    float wide = _FrSea.y > 0.5 ? 1 : pow(10, 0.5 * LOAD_TEXTURE2D_LOD(_FrWorlds, int2(world, zone), 0).z);
                    float2 m = v.pos.xy * _FrTile[tile].w * wide, rank = FrRank(tile, m, 0.01 * _FrTile[tile].w);
                    float s = rank.y > 0 ? FrSteps(zone, FrGroundRank(rank.x)) : 0;
                    p = FrPlace(tile, m, max(s, _FrSea.x * _FrSea.y));
                    // the ground is loose, and yet the shore behind it does not show through
                    float3 eye = TransformWorldToObject(GetCameraPositionWS()) - p;
                    float over = 0;
                    for (int i = 1; i <= 9; i++) over = max(over, Over(tile, zone, p + eye / length(eye) * 0.012 * i * i));
                    col = float3(0.72, 0.77, 0.86);
                    light = (v.corner.w > 0.5 ? 0.36 : 0.75) * (0.45 + 0.55 * v.corner.z) * (0.75 + 0.25 * sin(6.2832 * v.corner.z + 0.9 * t + 5 * m.x));
                    light *= 1 - saturate(over * 40 - 0.2);
                    size = 0.8 + 0.4 * v.corner.z;
                }
                else
                {
                    int i = (int)round(v.pos.x);
                    float times = _FrSize[i >> 2][i & 3];
                    float a = 6.2832 * v.pos.y + t * (0.05 + 0.04 * v.pos.w), z = 2 * v.pos.z - 1;
                    float3 n = float3(sqrt(1 - z * z) * float2(cos(a), sin(a)), z).xzy;
                    if (times > 0)
                    {
                        float r = _FrBody.w * pow(max(times, 1e-4), 0.3333) * (0.93 + 0.14 * v.pos.w);
                        float lift = FrHeight(FrTimes(_FrBodyLook.x, log10(times))) - FrHeight(_FrBodyLook.x);
                        p = _FrBody.xyz + float3(0, lift, 0) + n * r;
                        light = 0.42 * (0.7 + 0.3 * sin(6.2832 * v.pos.w + t));
                    }
                    else
                    {
                        // gone: it comes apart and falls like ash
                        float f = frac(v.pos.w + t * 0.07);
                        p = _FrBody.xyz + n * _FrBody.w * (0.8 + 0.5 * f);
                        p.y = lerp(p.y, _FrBodyLook.y, f * f);
                        light = 0.35 * smoothstep(0, 0.1, f) * smoothstep(1, 0.6, f);
                    }
                    // grains of what it works on, in its order: matter at the base, life, mind on top
                    float low = 0.5 + 0.5 * n.y;
                    col = FrTierLight(low < _FrBodyLook.z ? 0 : low < _FrBodyLook.w ? 1 : 2);
                    size = 0.85 + 0.5 * v.pos.w;
                }

                float3 ws = TransformObjectToWorld(p);
                light *= (1 - FrHaze(ws)) * _Alpha * _FrShow.x;
                if (light <= 0.002) return o;
                float4 cs = TransformWorldToHClip(ws);
                float2 off = v.corner.xy * size;
                if (veil > 0) off.y = 0;   // it stands in the world already
                else if (dot(along, along) > 0)
                {
                    float4 ahead = TransformWorldToHClip(TransformObjectToWorld(p + along));
                    float2 way = (ahead.xy / ahead.w - cs.xy / cs.w) * _ScreenParams.xy * 0.5 + float2(1e-5, 0);
                    float far = length(way);
                    way /= far;
                    off = way * v.corner.x * clamp(0.5 * far, 1.2, 12) + float2(-way.y, way.x) * off.y;
                }

                cs.xy += off * _FrField.w * 2 / _ScreenParams.xy * cs.w;
                #if UNITY_REVERSED_Z
                cs.z += 2e-4 * cs.w;
                #else
                cs.z -= 2e-4 * cs.w;
                #endif
                o.posCS = cs;
                o.color = float4(col, light);
                o.uv = float3(v.corner.xy, veil);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.uv.z > 5)
                {
                    // as dark all over the word, and out in a soft rim
                    float2 rim = smoothstep(0, 1, saturate((1 - abs(i.uv.xy)) * i.color.xy));
                    float dark = rim.x * rim.y * i.color.a;
                    clip(dark - 0.004);
                    return float4(float3(0.0012, 0.0018, 0.0036) * dark, dark);
                }

                float a = saturate(1.3 - 1.3 * dot(i.uv.xy, i.uv.xy));
                if (i.uv.z < 0)
                {
                    a = saturate(1 - dot(i.uv.xy, i.uv.xy));
                    a *= a * a * a * a;
                }
                else if (i.uv.z > 0)
                {
                    float middle = i.uv.z - 2, y = i.uv.y - middle;
                    y /= y > 0 ? 1 - middle : 1 + middle;
                    float2 r = saturate(1 - float2(i.uv.x * i.uv.x, y * y));
                    // inside the ground it is hardly seen
                    a = r.x * r.x * r.y * r.y * (y > 0 ? 1 : lerp(0.2, 1, r.y * r.y));
                }

                clip(a - 0.004);
                return float4(i.color.rgb * (i.color.a * a), 0);
            }
            ENDHLSL
        }
    }
}
