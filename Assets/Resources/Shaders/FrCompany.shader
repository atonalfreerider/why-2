// Companies as living bodies. A body is a bell given by a few numbers (FrontierCompanyBody.cs), computed here from the crown to the
// rim, so far and near, the dark shell, the lights on it and the nerves in it are one shape that breathes as one.
// Two passes, one a material: the shell hides what is behind the body (its far wall is drawn, so one looks into it), the lights are
// what it is made of: closed it is grey, as all that owns no gold; opened, grains of what it works on, matter at the base, life in the
// middle, mind on top, each in the clock's colour; a
// steel band for what a state holds of it; those who work in it; and, in the few that keep more of what
// they sell than an ordinary tenth, a body of gold inside, as large against the whole as that money is against its value.
Shader "Why/FrCompany"
{
    Properties
    {
        _Body ("Body (-1: from the mesh)", Float) = -1
        _Foot ("Ground under the body", Float) = 0
        _Grow ("Outline in pixels (0: the shell itself)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WhyFrontier.hlsl"

        #define TURN 6.2831853

        CBUFFER_START(UnityPerMaterial)
            float _Body;
            float _Foot;
            float _Grow;
        CBUFFER_END

        // a row for every body, in a texture: a phone's vertex program has no room for so many constants
        #define CO_AT 0      // tile, u, v (2025 size), height in steps
        #define CO_SIZE 1    // world units of one unit of the shape, phase, strokes a second, how blue it is from afar (its staff against its value)
        #define CO_BELL 2    // height of the crown, how far the skin wraps (1 - cosine of the rim's angle), shoulder, middle height
        #define CO_LOBE 3    // lobes round it, their depth, how the rim hangs at them, furrow
        #define CO_FORM 4    // crown pointed (+) or dipped (-), share of the skin in rows, rows, main nerves
        #define CO_ARMS 5    // arms, their length, how far they are thrown out, how they wave
        #define CO_LAW 6     // the part a state owns, the part paid toward a desire, what stays with the owners (below 0: they pay in), what goes to staff
        #define CO_SELF 7    // temper: ahead, bold, guard; chief executives
        #define CO_VOTES 8   // the largest holder of its votes: the part held, who that is to it (0 its chief, 1 a state, 2 another owner)
        #define CO_WORKS 9   // what it works on, as parts of one: matter, life; what it keeps beyond the ordinary, as a part of its sales; how large the gold in it is
        #define CO_LIFE 10   // how much it is there, its light, how far it is open, how strongly it is fed (new every frame)
        #define CO_SEAT 11   // the thread down to its seat (new every frame)
        TEXTURE2D_FLOAT(_CoData);
        TEXTURE2D_FLOAT(_CoLife);
        float4 _CoLook;              // the picked body (-1: none), how far its crown is lit, how strong the threads to the seats are, how far the whole world is in sight

        static const float3 PLAIN = float3(0.62, 0.66, 0.74);
        static const float3 INK = float3(0.0035, 0.0045, 0.0085);

        // the colour of what it is made of shows as far as it lies open
        float3 Made(float3 colour, float open) { return lerp(float3(0.30, 0.31, 0.34), colour, open); }

        // a rate that comes round when the clock does (FlowClock.SeamlessRate)
        float Rate(float perSecond) { return floor(perSecond * 4096 + 0.5) / 4096; }

        // what is told in pixels is told in those of a screen of 1080 lines: a finer one shows the same picture
        float Dots() { return max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

        float4 Of(int b, int what) { return what >= CO_LIFE ? LOAD_TEXTURE2D_LOD(_CoLife, int2(b, what - CO_LIFE), 0) : LOAD_TEXTURE2D_LOD(_CoData, int2(what, b), 0); }

        struct Body
        {
            int id;
            float4 size, bell, lobe, form;
            float3 at;        // its middle in frontier space
            float scale, px;  // world units and pixels of one unit of its shape
            float turn;       // it turns slowly
            float2 lean;
            float4 life, works;
        };

        // A swimmer's stroke: it closes quickly and opens slowly, from the crown down.
        float Stroke(Body o, float u)
        {
            float ph = frac(_FrShow.w * o.size.z + o.size.y - 0.10 * u);
            return smoothstep(0, 0.24, ph) * (1 - smoothstep(0.24, 0.92, ph));
        }

        // The skin at an angle round the body, u from the crown (0) to the rim (1): equal steps of u cover about equal areas.
        float3 Bell(Body o, float a, float u, float stroke)
        {
            float4 s = o.bell, l = o.lobe;
            float c = 1 - u * s.y;
            float sn = sqrt(saturate(1 - c * c));
            float ring = pow(max(sn, 1e-4), s.z);
            float wave = cos(a * l.x), down = u * u;
            float g = (u - 0.62) * 13;
            ring *= (1 + l.y * wave * down) * (1 - l.w * exp(-g * g)) * (1 - stroke * (0.012 + 0.095 * down));
            float y = c * s.x * (c > 0 ? 1 : 0.85) + o.form.x * exp(-sn * sn * 7)
                - l.z * down * down * down * (0.5 + 0.5 * wave) + stroke * 0.03 * (1 - u);
            return float3(ring * cos(a), y - s.w, ring * sin(a));
        }

        // The underside: from the rim (0) up into a shallow vault (1).
        float3 Vault(Body o, float a, float s, float stroke)
        {
            float3 rim = Bell(o, a, 1, stroke);
            float up = 0.42 * (o.bell.x - o.bell.w - rim.y), r = sqrt(saturate(1 - s * s));
            return float3(rim.x * r, rim.y + up * (1 - (1 - s) * (1 - s)), rim.z * r);
        }

        float3 Skin(Body o, float a, float u, float stroke, out float3 n)
        {
            float3 p = Bell(o, a, u, stroke);
            float3 about = Bell(o, a + 0.02, u, stroke) - p, along = Bell(o, a, u + 0.02, stroke) - p;
            n = cross(about, along);
            float m = length(n);
            n = m > 1e-8 ? n / m : float3(0, 1, 0);
            return p;
        }

        Body Load(int b, float4 life)
        {
            Body o;
            o.id = b;
            o.size = Of(b, CO_SIZE);
            o.bell = Of(b, CO_BELL);
            o.lobe = Of(b, CO_LOBE);
            o.form = Of(b, CO_FORM);
            float4 at = Of(b, CO_AT), size = o.size;
            int tile = (int)round(at.x);
            float t = _FrShow.w;
            o.scale = size.x;
            o.at = FrPlace(tile, at.yz * _FrTile[tile].w, at.w);
            // true height lays most of them on the floor: they rest on it, not in it
            o.at.y = max(o.at.y, size.x * 0.9 * _FrSea.z);
            o.at = FrGlobePos(o.at);
            float ph = size.y * TURN;
            o.at += size.x * 0.05 * float3(sin(t * TURN * Rate(0.031) + ph), sin(t * TURN * Rate(0.047) + ph * 2.3), cos(t * TURN * Rate(0.027) + ph * 1.7));
            o.lean = 0.09 * float2(sin(t * TURN * Rate(0.036) + ph * 3.1), cos(t * TURN * Rate(0.029) + ph * 1.3));
            o.turn = TURN * frac(t * Rate(0.0062) + size.y * 7.3);
            float3 ws = TransformObjectToWorld(o.at);
            float deep = max(TransformWorldToHClip(ws).w, 1e-4);
            o.px = o.scale * abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y * 0.5 / (deep * Dots());
            o.life = life;
            o.works = Of(b, CO_WORKS);
            return o;
        }

        // The tier of a grain of its work, by a chance; the one most of its work is in, the higher one when it is a near thing (ChainNet.Tier).
        int Grain(float4 works, float chance) { return chance < works.x ? 0 : chance < works.x + works.y ? 1 : 2; }

        int Most(float4 works)
        {
            float mind = 1 - works.x - works.y, most = max(works.x, max(works.y, mind)) - 0.1;
            return mind >= most ? 2 : works.y >= most ? 1 : 0;
        }

        // The colour of the skin at a place, crown 0 to rim 1: mind on top, then life, matter at the base. Dark where two meet.
        float3 Layer(float4 works, float u, float soft)
        {
            float mind = 1 - works.x - works.y, life = mind + works.y, near = 1;
            if (mind > 0.005 && mind < 0.995) near = abs(u - mind);
            if (works.y > 0.005 && life < 0.995) near = min(near, abs(u - life));
            return FrTierLight(u < mind ? 2 : u < life ? 1 : 0) * lerp(0.25, 1, smoothstep(0, soft, near));
        }

        // What a state holds is a steel band round the rim: this much of the skin's height.
        float Band(float part) { return part <= 0 ? 0 : 0.05 + 0.20 * part; }

        float3 Place(Body o, float3 p)
        {
            p.xz += p.y * o.lean;
            p.y -= dot(p.xz, o.lean);
            return o.at + p * o.scale;
        }

        float3 Eye(Body o) { return (TransformWorldToObject(GetCameraPositionWS()) - o.at) / o.scale; }

        // the gold inside: its middle, in the body's own space
        static const float3 HEART = float3(0, 0.08, 0);
        ENDHLSL

        // ---------------------------------------------------------------- the dark body and its outline
        Pass
        {
            Name "FrCompanyShell"
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 a : POSITION;     // body, kind, angle, place: 0 crown .. 1 rim .. 2 the vault's top
                float4 c : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 p : TEXCOORD0;               // place in the body's own space, place on the skin
                float3 n : TEXCOORD1;
                nointerpolation float4 eye : TEXCOORD2;  // the eye in the body's space, pixels of one unit
                nointerpolation float4 life : TEXCOORD3;
                nointerpolation float2 own : TEXCOORD4;  // the state's part, how bright its staff is from afar
                nointerpolation float4 works : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                bool near = _Body >= 0;
                int b = (int)round(near ? _Body : v.a.x);
                float4 life = Of(b, CO_LIFE);
                o.posCS = float4(0, 0, -10, 1);
                // an opened body is drawn by the finer mesh
                if (life.x <= 0.002 || (!near && life.z > 0)) return o;
                Body body = Load(b, life);
                float u = v.a.w, a = v.a.z + body.turn;
                float stroke = Stroke(body, min(u, 1));
                float3 n, p;
                if (u <= 1) p = Skin(body, a, max(u, 0.0005), stroke, n);
                else
                {
                    p = Vault(body, a, u - 1, stroke);
                    n = float3(-0.35 * cos(a), -1, -0.35 * sin(a));
                }
                float3 out3 = u > 0.96 && u < 1.08 ? float3(0.75 * cos(a), -0.66, 0.75 * sin(a)) : n;
                float3 ps = Place(body, p * lerp(0.5, 1, smoothstep(0, 1, life.x)));
                float4 c = TransformWorldToHClip(TransformObjectToWorld(ps));
                if (_Grow > 0)
                {
                    float2 scr = _ScreenParams.xy * 0.5 / Dots();
                    float2 d = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldDir(out3)).xy * scr;
                    float l = length(d);
                    if (l > 1e-5) c.xy += d / l * _Grow / scr * c.w;
                    // the line stands behind the whole body, or it would show through where the skin folds
                    float3 ws = TransformObjectToWorld(ps);
                    float4 behind = TransformWorldToHClip(ws + normalize(ws - GetCameraPositionWS()) * body.scale * 1.1);
                    c.z = behind.z / max(behind.w, 1e-5) * c.w;
                }
                o.posCS = c;
                // as it leans, or the gold inside would jump from its far wall to its underside
                o.p = float4((ps - body.at) / body.scale, u);
                o.n = n;
                o.eye = float4(Eye(body), body.px);
                o.life = life;
                o.own = float2(Of(b, CO_LAW).x, body.size.w);
                o.works = body.works;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // it comes and goes through a fine screen, so it needs no sorting
                clip(i.life.x - 0.02 - 0.96 * frac(52.9829189 * frac(dot(i.posCS.xy, float2(0.06711056, 0.00583715)))) * step(i.life.x, 0.98));
                float px = i.eye.w;
                float small = 1 - smoothstep(12, 60, px);
                bool under = i.p.w > 1;
                float3 most = Made(FrTierLight(Most(i.works)), i.life.z);
                float light = i.life.y;
                float loose = _FrShow.z;
                if (_Grow > 0) return float4(most * light * lerp(0.30, 0.62, small) * (1 - 0.75 * loose), 1);

                float3 skin = Made(under ? FrTierLight(i.works.x > 0.02 ? 0 : i.works.y > 0.02 ? 1 : 2) : Layer(i.works, i.p.w, 0.05), i.life.z);
                skin = lerp(skin, FR_STEEL, step(1 - Band(i.own.x), under ? 1 : i.p.w) * step(1e-4, i.own.x));
                float3 view = normalize(i.eye.xyz - i.p.xyz);
                float edge = under ? 0 : 1 - abs(dot(normalize(i.n), view));
                // deep water inside; far away the lights of the skin run together and its rim glows
                float rim = edge * edge * edge;
                float3 c = INK + skin * (0.030 * rim + small * (under ? 0.05 : 0.12 + 1.05 * edge * edge));
                // those who work in it, seen as one light until the body opens
                float3 heart = HEART - i.p.xyz;
                float off = length(cross(heart, view)), gold = i.works.w;
                float glow = exp(-off * off * lerp(6.5, 5, small)) * lerp(i.own.y, 1, 0.5 * small), mind = 0.030 + (1 - i.life.z) * lerp(0.13, 0.42, small);
                c = lerp(c, most * mind, saturate(glow * lerp(0.62, 0.95, small)));
                if (gold > 0)
                {
                    // the gold it keeps: a round body, lit from above
                    float along = dot(heart, view), r = off / gold, soft = max(1.5 / max(px * gold, 1e-3), 0.02);
                    float z = sqrt(saturate(1 - r * r));
                    float3 at = (view * along - heart + view * z * gold) / gold;
                    float lit = 0.30 + 0.70 * pow(saturate(0.487 + 0.487 * at.y + 0.162 * z), 1.5);
                    float3 body = FR_GOLD * lit * lerp(0.55, 1.15, small);
                    c = lerp(c + FR_GOLD * 0.10 * exp(-3.2 * max(0, r - 1)) * lerp(1, 2.2, small), body, 1 - smoothstep(1 - soft, 1 + soft, r));
                }

                return float4(c * light, 1);
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------- the lights it is made of
        Pass
        {
            Name "FrCompanyLights"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha   // light adds itself (alpha 0); what wears a colour of work covers what lies behind it
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            // what a light is
            #define SKIN 0
            #define STAFF_LIGHT 1
            #define NERVE 2
            #define KNOT 3
            #define CHIEF 4
            #define BOARD 5
            #define ARM 6
            #define FEED 7
            #define RIM 8
            #define SEAT_THREAD 9
            #define SEAT 10

            struct Attributes
            {
                float4 a : POSITION;     // body, kind, two numbers of its own (skin: angle and place; seat: u and v)
                float4 c : TEXCOORD0;    // corner x, corner y, number among its kind, how many of its kind the mesh holds
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;   // corner, kind (0 to 0.4 dot and how firm its edge is, 1 line, 2 star, 3 glow), how much a dot covers what lies behind it
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // A nerve starts under the chief, runs down the bell and forks three times; way 0 .. 1.
            float2 Nerve(Body o, float main, float side, float way)
            {
                float mains = o.form.w, w = TURN / mains, k = floor(main * mains);
                float bits = floor(side * 8);
                float3 s = float3(fmod(bits, 2), fmod(floor(bits / 2), 2), floor(bits / 4)) * 2 - 1;
                float a = (k + 0.5) * w + w * dot(s, float3(0.25 * smoothstep(0.18, 0.46, way), 0.125 * smoothstep(0.44, 0.72, way), 0.0625 * smoothstep(0.70, 0.98, way)));
                return float2(a + 0.05 * sin(way * 8 + k * 2.4) * way, lerp(0.012, 0.93, way));
            }

            // An arm: from the rim (0) to its tip (1). What people buy toward a wish comes up an arm that opens and swings out in a long arc;
            // what they buy away from a fear up one that hangs close and straight, like a bar.
            float3 Arm(Body o, float4 m, float j, float q, float stroke, bool wish)
            {
                float2 as = wish ? float2(1.25, 0.55 + m.z) : float2(0.80, -0.22);
                float a = (j + 0.5) / m.x * TURN;
                float3 rim = Bell(o, a + o.turn, 1, stroke);
                float2 out2 = normalize(rim.xz + 1e-5), side = float2(-out2.y, out2.x);
                float len = m.y * as.x * (wish ? 0.72 + 0.56 * FrHash((int)j, o.id, 5u) : 1);
                float t = _FrShow.w, ph = j * 1.71 + o.id;
                float2 w = float2(sin(TURN * (1.25 * q - t * Rate(0.11)) + ph), sin(TURN * (0.95 * q - t * Rate(0.083)) + ph * 2.1)) * (0.035 + 0.12 * m.w) * q * (wish ? 1.25 : 0.12);
                rim.xz = rim.xz * 0.985 + out2 * (as.y * q * (1.6 - 0.6 * q) - 0.10 * stroke * q + w.x) + side * w.y;
                rim.y -= len * q * (1 - 0.06 * stroke) * (wish ? 1 - 0.62 * q * q : 1);
                return rim;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = float4(0, 0, -10, 1);
                bool near = _Body >= 0;
                int b = (int)round(near ? _Body : v.a.x), kind = (int)round(v.a.y);
                float4 life = Of(b, CO_LIFE);
                if (life.x <= 0.002) return o;
                Body body = Load(b, life);
                float open = life.z, t = _FrShow.w, n = v.c.z;
                int i = (int)n;
                float4 h = float4(FrHash(i, b, 21u), FrHash(i, b, 22u), FrHash(i, b, 23u), FrHash(i, b, 24u));
                float3 eye = Eye(body);
                float3 p = 0, col = PLAIN, nrm = float3(0, 1, 0);
                float alpha = 1, size = 1.2, shown = life.x * life.x;
                float2 line2 = 0;
                bool isLine = false, star = false, halo = false, covers = kind == SKIN || kind == RIM || kind == STAFF_LIGHT || kind == FEED;

                if (kind == SKIN || kind == RIM)
                {
                    float a = v.a.z, u = max(v.a.w, 0.003);
                    float rows = body.form.z;
                    bool row = kind == SKIN && h.x < body.form.y;
                    if (row) a = (floor(a * rows) + 0.5) / rows;
                    a = a * TURN + body.turn;
                    float stroke = Stroke(body, u);
                    p = Skin(body, a, u, stroke, nrm);
                    // the guarded wear a thicker shell
                    float guard = Of(b, CO_SELF).z;
                    p *= 1.008 - (0.01 + 0.17 * guard * guard) * h.y * (kind == RIM ? 0.2 : 1);
                    float edge = 1 - abs(dot(nrm, normalize(eye - p)));
                    float body2 = lerp(0.34, 0.15, open);
                    alpha = kind == RIM ? 0.85 : lerp(body2, 1, pow(saturate(edge), 1.7));
                    // the stroke runs down it as light
                    float ph = frac(t * body.size.z + body.size.y);
                    float band = (u - ph * 1.5) / 0.10;
                    alpha *= 0.80 + 0.35 * sin(TURN * (t * Rate(0.06 + 0.12 * h.z) + h.w)) + 0.75 * exp(-band * band);
                    if (row && rows < 12) alpha *= 1 + 1.6 * exp(-7 * frac(u * 4 - t * Rate(0.22) + h.z * 0.04));
                    float part = Of(b, CO_LAW).x;
                    col = Made(Layer(body.works, u, 0.03), open);
                    if (kind == RIM && part > 0)
                    {
                        // the state's band: its lights lie over the skin
                        float down = 1 - Band(part) * h.y;
                        p = Skin(body, a, down, Stroke(body, down), nrm) * 1.03;
                        col = FR_STEEL * 1.25;
                    }
                    // as many as the body has room for
                    float room = near ? 1e6 : body.px * body.px * 0.30;
                    alpha *= saturate((room - n) / max(room * 0.25, 1)) * smoothstep(9, 26, body.px);
                    if (near) alpha *= open;
                    size = max(0.95, (kind == RIM ? 0.0040 : 0.0046) * body.px) * (0.8 + 0.45 * h.w);
                    float loose = _FrShow.z;
                    p += loose * 0.55 * (float3(h.y, h.z, h.w) - 0.5);
                    alpha *= 1 - 0.35 * loose;
                }
                else if (kind == STAFF_LIGHT || kind == NERVE || kind == KNOT)
                {
                    float way, lose = 0;
                    float2 at;
                    float deep = 0.13 + 0.05 * h.x;
                    if (kind == STAFF_LIGHT)
                    {
                        // everyone leaves one day and someone else takes the seat: the nerve stays
                        float span = t * Rate(0.017 + 0.010 * h.x) + h.y, turn = floor(span), age = span - turn;
                        uint seed = 40u + (uint)turn;
                        way = 0.5 + 0.49 * sin(TURN * (t * Rate(0.012 + 0.030 * h.z) + h.w));
                        at = Nerve(body, FrHash(i, b, seed), FrHash(b, i, seed), way);
                        float crowd = 0.012 + 0.07 * body.size.w * body.size.w;
                        at += crowd * (float2(FrHash(i, 3, seed), FrHash(i, 5, seed)) - 0.5) * float2(2.2, 1);
                        // who stands here works on what the layer is made of: neighbours are alike, for red and green side by side would read as gold
                        col = Made(Layer(body.works, saturate(at.y), 0.03), open);
                        lose = max(smoothstep(0.93, 1, age), 1 - smoothstep(0, 0.07, age));
                        alpha = 0.95 * (1 - lose);
                        size = max(near ? 1.35 : 1.15, 0.0068 * body.px) * (0.75 + 0.5 * h.x);
                        alpha *= near ? open : smoothstep(16, 34, body.px) * saturate((body.px * body.px * 0.10 - n) * 0.1);
                    }
                    else if (kind == NERVE)
                    {
                        way = v.a.w;
                        col = PLAIN * 0.8;
                        at = Nerve(body, v.a.z, h.x, way);
                        float ph = frac(t * body.size.z + body.size.y), wave = (way - ph * 1.7 + 0.1) / 0.09;
                        alpha = (0.62 - 0.22 * way + 0.95 * exp(-wave * wave)) * open;
                        size = max(0.9, (0.0048 - 0.0018 * way) * body.px);
                    }
                    else
                    {
                        // where a nerve forks sits someone who passes the word on
                        float mains = body.form.w;
                        float level = n < mains ? 0 : n < 3 * mains ? 1 : 2;
                        if (n >= 7 * mains) return o;
                        way = level == 0 ? 0.19 : level == 1 ? 0.46 : 0.72;
                        float k = n - (level == 0 ? 0 : level == 1 ? mains : 3 * mains);
                        float per = level == 0 ? 1 : level == 1 ? 2 : 4;
                        at = Nerve(body, (floor(k / per) + 0.5) / mains, (fmod(k, per) + 0.5) / 8, way);
                        alpha = (1.05 - 0.2 * level) * open * (0.8 + 0.2 * sin(TURN * (t * Rate(0.21) + h.x)));
                        size = max(1.7, (0.0125 - 0.0025 * level) * body.px);
                        deep = 0.13;
                        col = lerp(FR_MIND, 1, 0.35);
                    }
                    float a = at.x + body.turn;
                    p = Skin(body, a, clamp(at.y, 0.005, 1), Stroke(body, at.y), nrm);
                    float facing = dot(nrm, normalize(eye - p));
                    alpha *= lerp(kind == STAFF_LIGHT ? 0.35 : 0.10, 1, smoothstep(-0.20, 0.25, facing));
                    p = lerp(p, float3(0, p.y * 0.86, 0), deep);
                    p += lose * lose * (float3(cos(a), 0, sin(a)) * 0.75 + float3(0, h.y - 0.75, 0) * 0.7);
                }
                else if (kind == CHIEF || kind == BOARD)
                {
                    float stroke = Stroke(body, 0);
                    float3 top = Bell(body, 0, 0.0005, stroke);
                    float lit = abs(_CoLook.x - b) < 0.5 ? _CoLook.y : 0;
                    if (kind == CHIEF)
                    {
                        float chiefs = Of(b, CO_SELF).w;
                        if (n >= chiefs) return o;
                        p = float3(0, top.y + 0.06, 0) + (chiefs > 1 ? (n - 0.5) * 0.10 * float3(cos(body.turn), 0, sin(body.turn)) : 0);
                        col = lerp(FR_MIND, 1, 0.6);
                        size = max(4, 0.075 * body.px) * (1 + 0.10 * stroke);
                        alpha = (1.5 + 0.5 * lit) * smoothstep(14, 32, body.px);
                        star = true;
                        // with the whole world in sight there is nobody to see: the same light is the glow round the drop, behind it
                        halo = body.px < 14;
                        if (halo)
                        {
                            if (n > 0) return o;
                            p = 0;
                            // the light of its gold is as strong as the gold is large; who keeps nothing glows faintly, grey
                            float gold = saturate(body.works.w / 0.13);
                            col = gold > 0.3 ? FR_GOLD : Made(0, 0);
                            size = 1.9 * body.px;
                            alpha = lerp(0.12, 0.36, gold > 0.3 ? gold * gold : 0) * _CoLook.w * smoothstep(3, 8, body.px) * (1 - smoothstep(11, 14, body.px));
                            star = false;
                        }

                        if (near) return o;
                    }
                    else
                    {
                        // twelve seats on a fine line: as many as one holder has of the votes are his and bright, a state's steel
                        bool seat = n < 12;
                        float along = seat ? n / 12 : (n - 12) / (v.c.w - 12), a = along * TURN + body.turn * 1.6;
                        float2 held = Of(b, CO_VOTES).xy;
                        bool his = along + (seat ? 0.04 : 0) < held.x;
                        float ring = 0.215 + 0.012 * stroke;
                        p = float3(ring * cos(a), top.y + 0.055, ring * sin(a));
                        col = !his ? PLAIN * 0.7 : held.y > 0.5 && held.y < 1.5 ? FR_STEEL * 1.3 : lerp(FR_MIND, 1, 0.6);
                        size = seat ? max(1.4, 0.0110 * body.px) : max(0.8, 0.0030 * body.px);
                        alpha = (seat ? 0.9 : 0.36) * (his ? 1.35 : 1) * (1 + 0.7 * lit) * open;
                    }
                }
                else if (kind == ARM || kind == FEED)
                {
                    float4 limb = Of(b, CO_ARMS), law = Of(b, CO_LAW);
                    float arms = limb.x, stroke = Stroke(body, 1);
                    if (kind == ARM)
                    {
                        float j = v.a.z, q = v.a.w;
                        if (j >= arms) return o;
                        bool wish = (j + 0.5) / arms < law.y;
                        p = Arm(body, limb, j, q, stroke, wish);
                        col = PLAIN;
                        alpha = (wish ? 0.50 - 0.40 * q : 0.62 - 0.20 * q) * open * lerp(0.6, 1, life.w);
                        size = max(0.85, (wish ? 0.0046 - 0.0028 * q : 0.0056) * body.px);
                    }
                    else
                    {
                        // one way of a coin, in the colour of what it buys: a wish or a fear lifts it off the ground, up an arm, into the bell;
                        // what is left over climbs to the owners' ring, and what is more than an ordinary tenth gathers inside as gold; pay
                        // falls back in the colour of the work it is for, the rest goes to other companies at the rim
                        float j = floor(h.x * arms), way = frac(t * Rate(0.040 + 0.022 * h.z) + h.w);
                        bool wish = (j + 0.5) / arms < law.y;
                        float left = law.z, pay = law.w, fate = FrHash(i, b, 25u), spread = FrHash(i, b, 26u);
                        float a = (j + 0.5) / arms * TURN + body.turn;
                        float foot = (_Foot - body.at.y) / body.scale;
                        // two wells an arm: the same people wish or fear, pay and are paid
                        int well = (int)(2 * j + floor(spread * 2));
                        float wa = a + (FrHash(well, b, 31u) - 0.5) * 0.9, wr = 0.45 + 0.95 * FrHash(well, b, 32u);
                        float3 people = float3(cos(wa) * wr, foot + 0.02, sin(wa) * wr);
                        col = FrTierLight(Grain(body.works, FrHash(i, b, 28u)));
                        alpha = 0.95;
                        if (left < 0 && fate < -left)
                        {
                            // it does not pay for itself: its owners feed it from the crown
                            float u = saturate(way * 1.1);
                            p = Bell(body, a, lerp(0.03, 1, u), stroke) * 1.012;
                            alpha = smoothstep(0, 0.1, way) * (1 - smoothstep(0.8, 0.95, way));
                        }
                        else if (way < 0.30)
                        {
                            float k = way / 0.30, aside = smoothstep(0.1, 1, k);
                            float3 tip = Arm(body, limb, j, 1, stroke, wish);
                            p = float3(lerp(people.x, tip.x, aside), lerp(people.y, tip.y, k), lerp(people.z, tip.z, aside));
                            alpha *= 0.85 * smoothstep(0, 0.10, k);
                        }
                        else if (way < 0.58) p = Arm(body, limb, j, 1 - (way - 0.30) / 0.28, stroke, wish);
                        else
                        {
                            float k = (way - 0.58) / 0.42;
                            if (fate < body.works.z)
                            {
                                // kept beyond the ordinary: from the rim into the gold
                                float in01 = smoothstep(0, 0.85, k);
                                float3 to = HEART + body.works.w * 0.9 * normalize(float3(h.y, h.z, h.w) - 0.5);
                                p = lerp(Bell(body, a, 0.98, stroke), to, in01) + float3(0, 0.25 * sin(3.1416 * in01), 0);
                                col = lerp(col, FR_GOLD, smoothstep(0.35, 0.75, k));
                                alpha = 1.1 * (1 - smoothstep(0.92, 1, k));
                            }
                            else if (fate < left)
                            {
                                float u = lerp(1, 0.028, k * k * (3 - 2 * k));
                                p = Bell(body, a, u, Stroke(body, u)) * 1.012;
                                alpha = 1.1 * (1 - smoothstep(0.95, 1, k));
                            }
                            else if (fate < left + pay)
                            {
                                float3 rim = Bell(body, a + 0.5 * TURN / arms, 1, stroke);
                                p = lerp(rim, people, float3(k, k * k, k));
                                col = FrTierLight(Grain(body.works, FrHash(i, b, 29u)));
                                alpha = 0.9 * smoothstep(0, 0.12, k) * (1 - smoothstep(0.85, 1, k));
                            }
                            else
                            {
                                p = Bell(body, a, 1 - 0.12 * k, stroke) * 0.98;
                                alpha *= 1 - smoothstep(0, 0.22, k);
                            }
                        }
                        alpha *= open * life.w;
                        size = max(1.35, 0.0072 * body.px) * (0.8 + 0.4 * h.y);
                    }
                }
                else
                {
                    // the seat: where on the ground it is run from, and a hair-thin thread down to it
                    int tile = (int)round(Of(b, CO_AT).x);
                    float2 m = v.a.zw * _FrTile[tile].w;
                    float2 r = FrRank(tile, m, FrPixelNear(_FrTile[tile].xy + m));
                    float3 seat = FrPlace(tile, m, FrGroundSteps((int)round(_FrZone[tile].x), r.x));
                    seat.y = max(seat.y, 0) + 0.002;
                    seat = FrGlobePos(seat);
                    float3 from = Place(body, float3(0, Bell(body, 0, 1, 0).y + 0.05, 0));
                    alpha = max(Of(b, CO_SEAT).x, _FrSea.z) * _CoLook.z * max(smoothstep(7, 14, body.px), _CoLook.w * smoothstep(2, 5, body.px)); // from afar small ones are tied too
                    float4 top = TransformWorldToHClip(TransformObjectToWorld(from));
                    alpha *= top.w > 0 ? 1 - smoothstep(0.94, 1.06, max(abs(top.x), abs(top.y)) / top.w) : 0;
                    isLine = kind == SEAT_THREAD;
                    p = isLine ? lerp(from, seat, v.c.y) : seat;
                    line2 = v.c.xy;
                    if (isLine)
                    {
                        float4 low = TransformWorldToHClip(TransformObjectToWorld(seat));
                        float2 d = (low.xy / max(low.w, 1e-4) - top.xy / max(top.w, 1e-4)) * _ScreenParams.xy;
                        line2 = length(d) > 1e-3 ? normalize(float2(-d.y, d.x)) : float2(1, 0);
                        alpha *= 0.24;
                    }
                    col = PLAIN;
                    size = isLine ? 0.8 : 1.7;
                }

                bool seatKind = kind == SEAT_THREAD || kind == SEAT;
                float3 ps = seatKind ? p : Place(body, p * lerp(0.5, 1, smoothstep(0, 1, life.x)));
                float4 c = TransformWorldToHClip(TransformObjectToWorld(ps));
                float a2 = alpha * shown * life.y * _FrShow.x;
                if (c.w < 1e-4 || a2 < 0.002) return o;
                float2 pix = _ScreenParams.xy * 0.5 / Dots();
                float fine = min(1, size / 0.9);
                size = max(size, 0.9);
                float firm = covers ? saturate(2 * size - 2) : 0;
                float2 off = isLine ? line2 * v.c.x * size : v.c.xy * size * (star ? 1 : lerp(1.35, 1.1, firm));
                c.xy += off / pix * c.w;
                if (halo)
                {
                    float3 ws = TransformObjectToWorld(ps);
                    float4 behind = TransformWorldToHClip(ws + normalize(ws - GetCameraPositionWS()) * body.scale * 1.4);
                    c.z = behind.z / max(behind.w, 1e-5) * c.w;
                }

                if (seatKind)
                {
                    #if UNITY_REVERSED_Z
                    c.z += 1e-4 * c.w;
                    #else
                    c.z -= 1e-4 * c.w;
                    #endif
                }
                o.posCS = c;
                o.color = float4(col, a2 * fine * fine * (1 - FrHaze(TransformObjectToWorld(ps))));
                // who is far back in it is dim, not to be seen through
                o.uv = float4(v.c.xy, isLine ? 1 : star ? 2 : halo ? 3 : 0.4 * firm, covers ? saturate(o.color.a * (kind == STAFF_LIGHT ? 3 : 1)) : 0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.uv.z > 0.5 && i.uv.z < 1.5) return float4(i.color.rgb * i.color.a * saturate(1.5 - 1.5 * abs(i.uv.x)), 0);
                float r = dot(i.uv.xy, i.uv.xy);
                clip(1 - r);
                if (i.uv.z > 2.5) return float4(i.color.rgb * i.color.a * exp(-r * 7) * (1 - r), 0);
                // the one star of a body: a hard white core in a soft halo
                if (i.uv.z > 1.5) return float4(lerp(i.color.rgb, 1, exp(-r * 22)) * i.color.a * (2.2 * exp(-r * 38) + 0.42 * exp(-r * 9) * (1 - r)), 0);
                // red and green must not meet as a third colour: a point large enough to see has a firm edge, a fine one covers a little wider than it shines
                float s = 1 - r, firm = 2.5 * i.uv.z, solid = saturate(2 * s * s);
                return float4(i.color.rgb * i.color.a * 1.5 * lerp(s * s, solid, firm), i.uv.w * lerp(saturate(4 * s), solid, firm));
            }
            ENDHLSL
        }
    }
}
