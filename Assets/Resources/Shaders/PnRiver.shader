// The river: a hundred strands of light, each a part of a hundred of the money that runs past somebody in a year. They part round the
// body, close again behind it, and the few that meet a hand turn to the light of what stays and run up the arm into the heart. A strand
// is a strip turned to the eye; its way is worked out here from a few numbers, so a handle moves it at once. The same strips, each with four
// places of its own (PN_THREADS), are what made somebody, running into the nape, and the ways of money outside the river.
Shader "Why/PnRiver"
{
    Properties
    {
        _River ("Breadth, thickness of a strand, bed, how much of somebody stands in it", Vector) = (1.66, 0.0021, 1.66, 1)
        _Fade ("Behind the body: gone at, whole at; metres to a third far off; light", Vector) = (-2.7, 0, 22, 0.6)
        _Spring ("Rises from those who pay: from, to, how much", Vector) = (2.2, 3.6, 0, 0)
        _Mix ("Colour before it is sorted", Vector) = (0.5, 0.5, 0.5, 0)
        _Kept ("Light of what stays, its thickness, how far it has come up the arm, how bright one of many is there", Vector) = (1, 1.35, 1, 1)
        _Calm ("Light of the three tiers", Vector) = (0.70, 1.0, 1.05, 0)
        _Run ("Metres a second in the river, in the arm", Vector) = (0.55, 0.35, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PN_DROPS PN_THREADS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _River, _Fade, _Spring, _Mix, _Kept, _Calm, _Run;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;      // strand, place along it (metres upstream; from 100 on a part of the far way; below -50 a part of the arm), side
                float4 more : TEXCOORD0;    // drops: across, up, size, light; strips: x is the step to the next place
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // across it in metres, along it in metres, pixels of a metre, breadth of the river there
                float4 light : TEXCOORD1;                   // of the strand, of its band, how much it is light that stays, place along the arm
                nointerpolation float4 own : TEXCOORD2;     // tier, chance, chance, kept
                float mixed : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #define NOWHERE float4(2, 2, 2, 1)

            TEXTURE2D_FLOAT(_PnThread); // a column a way: 0 to 3 its four places, 4 colour and light, 5 thickness, kind (0 a cause, 1 money), chance, how far it has come

            float3 Bend(float3 a, float3 b, float3 c, float3 d, float t)
            {
                float s = 1 - t;
                return s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
            }

            // where a strand is, and how far up its way that lies (w)
            float4 Place(float4 a, float4 b, float4 c, float p, out PnBed bed, out float2 way)
            {
                float s = a.x * _River.x;
                way = PnWay(s, p, _River.z, _River.w);
                float g = _Spring.z * smoothstep(_Spring.x, _Spring.y, way.y);
                way.x = lerp(way.x, c.w + a.x * _River.x * 0.02, g);
                bed = PnCourseAt(way.y);
                float3 q = bed.at + bed.side * way.x * bed.wide;
                q.y += PnRipple(q.xz) * saturate(1 - (way.y - 2.6) / 3) + 0.004;
                return float4(q, way.y);
            }

            // drawn to the finger it meets: in like a funnel, up out of the water on the last two hands' breadth, so that it never climbs steeply
            float3 Drawn(float3 q, float2 way, float4 b, float4 c, float keeps)
            {
                float d = max(0, way.y - b.z), off = b.x - c.z;
                float in_ = exp(-pow(abs(d / (0.30 + 0.9 * abs(off) + 0.20 * c.y)), 1.6)), up = exp(-pow(abs(d / 0.30), 1.5));
                float3 k = float3(lerp(q.x, b.x, in_), lerp(q.y, b.y + PN_OVER, up), q.z);
                if (way.y < b.z) k = float3(b.x, b.y + PN_OVER, b.z);
                return lerp(q, k, keeps);
            }

            // the strand so many metres upstream of the finger it meets
            float3 Before(float4 a, float4 b, float4 c, float on)
            {
                float lo = 0, hi = b.z + on + 1;
                [loop] for (int k = 0; k < 12; k++)
                {
                    float mid = 0.5 * (lo + hi);
                    if (PnWay(a.x * _River.x, mid, _River.z, _River.w).y < b.z + on) lo = mid;
                    else hi = mid;
                }

                PnBed bed;
                float2 way;
                float3 q = Place(a, b, c, 0.5 * (lo + hi), bed, way).xyz;
                return Drawn(q, way, b, c, 1);
            }

            #if defined(PN_DROPS)
            Varyings Vert(Attributes v)
            {
                // single drops on the water: they give it a surface
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = NOWHERE;
                int i = (int)(v.pos.x + 0.5);
                float4 a = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 1), 0), c = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 2), 0);
                float from = min(6.6, _Spring.z > 0.5 ? _Spring.y - 0.1 : 6.6), to = _Fade.x, p = lerp(from, to, frac(v.pos.y + PnRun(_Run.x / (from - to))));
                PnBed bed;
                float2 way;
                float3 q = Place(a, b, c, p, bed, way).xyz;
                q += float3(v.more.x, 0.4 * v.more.y, 0) * _River.y * 2.2;
                float4 clip = TransformObjectToHClip(q);
                float px = PnPixels(clip), size = max(0.0015 * px, 0.62 * PnDot());
                float tier = a.y, light = _Fade.w * _Calm[(int)(tier + 0.5)] * smoothstep(_Fade.x, _Fade.y, way.y) * smoothstep(from, from - 1.2, way.y) * v.more.w * _PnShow.x * _River.x / 1.66;
                light *= 1 - a.w * exp(-pow(max(0, way.y - b.z) / 0.5, 2)) * step(-0.4, way.y);
                if (light < 0.004) return o;
                float2 corner = v.pos.z < 0.5 ? float2(-1, -1) : v.pos.z < 1.5 ? float2(-1, 3) : float2(3, -1);
                clip.xy += corner * size * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = float4(corner, 0, 0);
                o.light = float4(light, 0, 0, 0);
                o.own = float4(tier, 0, 0, 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float a = exp(-2.2 * dot(i.at.xy, i.at.xy)) - 0.04;
                clip(a);
                return half4((PnTier(i.own.x) * 0.95 + 0.03) * a * i.light.x, 0);
            }
            #elif defined(PN_THREADS)
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = NOWHERE;
                int i = (int)(v.pos.x + 0.5);
                float4 hue = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 4), 0), kind = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 5), 0);
                if (hue.w < 0.002) return o;
                float3 a = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 0), 0).xyz, b = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 1), 0).xyz, c = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 2), 0).xyz, e = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 3), 0).xyz;
                float t = v.pos.y, t1 = t + 0.01;
                float3 q = Bend(a, b, c, e, t), n = Bend(a, b, c, e, t1);
                if (kind.y < 0.5)
                {
                    float f = lerp(5, 11, kind.z), w = 0.012 * (1 - 0.9 * t);
                    q.y += w * sin(t * f + kind.z * 40);
                    n.y += w * sin(t1 * f + kind.z * 40);
                }

                float4 clip = TransformObjectToHClip(q), c1 = TransformObjectToHClip(n);
                float2 d = (c1.xy / c1.w - clip.xy / clip.w) * _ScreenParams.xy;
                d /= max(length(d), 1e-4);
                float px = PnPixels(clip), wide = max(3 * kind.x * px, 1.7 * PnDot());
                clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = float4(v.pos.z * wide / px, t, px, kind.x);
                o.light = float4(hue.w * _PnShow.x * PnUnder(clip, 0.6), kind.y, kind.w, 0);
                o.own = float4(hue.rgb, kind.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float least = 0.55 * PnDot() / i.at.z, s = max(i.at.w, least), t = i.at.y, chance = i.own.w;
                float a = exp(-0.5 * i.at.x * i.at.x / (s * s)) * i.at.w / s, light;
                if (i.light.y < 0.5)
                {
                    float run = frac(t * lerp(1.6, 2.6, chance) - PnRun(lerp(0.16, 0.24, frac(chance * 7))) + chance * 5);
                    light = (0.12 + 0.88 * smoothstep(0.08, 0.62, t)) * (1 - smoothstep(0.95, 1, t)) * (0.075 + 0.30 * pow(run, 9)) * lerp(0.5, 1.4, frac(chance * 13));
                }
                else
                {
                    float run = frac(t * 3 - PnRun(0.33) + chance);
                    light = (0.05 + 0.10 * t + 1.1 * pow(run, 26)) * smoothstep(0, 0.05, t) * (1 - smoothstep(0.97, 1, t));
                }

                light *= 1 - smoothstep(i.light.z - 0.06, i.light.z + 0.001, t);
                return half4(i.own.rgb * a * light * i.light.x, 0);
            }
            #else
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = NOWHERE;
                int i = (int)(v.pos.x + 0.5);
                float4 a = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 1), 0), c = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 2), 0);
                float dots = PnDot();
                o.own = float4(a.y, a.z, c.y, a.w);
                if (v.pos.y < -50)
                {
                    // the way of a strand that stays: out of the river, over the finger into the hollow of the hand, up the arm, into the heart
                    if (a.w < 0.004) return o;
                    float r = v.pos.y + 100, on = a.w * _Kept.x * _Kept.w * _PnShow.x * (1 - smoothstep(_Kept.z - 0.08, _Kept.z + 0.001, r)) * smoothstep(-0.06, -0.008, r);
                    int hand = (int)(c.x + 0.5);
                    float3 from = Before(a, b, c, 0.035), q, n, m;
                    q = r < 0 ? Before(a, b, c, -0.9 * r) : PnArmAt(r, hand, b.w, i, from);
                    n = r < -0.011 ? Before(a, b, c, -0.9 * (r + 0.011)) : PnArmAt(r + 0.011, hand, b.w, i, from);
                    m = r < 0.011 ? Before(a, b, c, -0.9 * (r - 0.011)) : PnArmAt(r - 0.011, hand, b.w, i, from);
                    float4 clip = TransformObjectToHClip(q), c1 = TransformObjectToHClip(n), c0 = TransformObjectToHClip(m);
                    float2 d = (c1.xy / c1.w - c0.xy / c0.w) * _ScreenParams.xy;
                    d /= max(length(d), 1e-4);
                    float px = PnPixels(clip), thick = _River.y * max(1, _Kept.y * 0.74) * lerp(0.4, 1, _Kept.w), wide = max(3 * thick * px, 1.7 * dots);
                    float depth = PnNearer(clip, q, r < 0 ? 0.02 : r < 0.72 ? 0.08 : 0.20);
                    clip.z = depth;
                    clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                    o.positionCS = clip;
                    o.at = float4(v.pos.z * wide / px, 0, px, 0);
                    o.light = float4(on * lerp(1, 0.45, saturate((r - 0.72) / 0.28)), 0, 2, r);
                    return o;
                }

                float p = v.pos.y < 99 ? v.pos.y : 2.6 + (v.pos.y - 100) * (_PnShow.z - 2.6), step_ = max(0.012, 0.3 * v.more.x);
                PnBed bed, other;
                float2 way, way1;
                float3 q = Place(a, b, c, p, bed, way).xyz, n = Place(a, b, c, p + step_, other, way1).xyz;
                float keeps = a.w;
                float3 z0 = Drawn(q, way, b, c, keeps), z1 = Drawn(n, way1, b, c, keeps);
                float4 clip = TransformObjectToHClip(z0), c1 = TransformObjectToHClip(z1);
                float2 d = (c1.xy / c1.w - clip.xy / clip.w) * _ScreenParams.xy;
                d /= max(length(d), 1e-3);
                float px = PnPixels(clip), band = 0.36 * _River.x * bed.wide / 100, wide = max(max(2.2 * band, 3 * _River.y) * px, 1.7 * dots);
                // what stays goes no further than the hand: there its way over the finger takes it up
                float past = 1 - smoothstep(b.z + 0.006, b.z + 0.052, way.y), left = 1 - keeps * past;
                float room = clamp(px * bed.wide * _River.x / 100 / PnDot(), 0.10, 1);
                float fade = smoothstep(_Fade.x, _Fade.y, way.y) * bed.light * exp(-max(way.y - 2.6, 0) / _Fade.z) * lerp(1, 1 - smoothstep(_Spring.y - 0.15, _Spring.y + 0.02, way.y), _Spring.z);
                float light = fade * _Fade.w * _Calm[(int)(a.y + 0.5)] * lerp(0.75, 1.2, c.y) * _PnShow.x * left * PnUnder(clip, 0.55);
                float near = keeps * exp(-pow(abs(max(0, way.y - b.z) / 2.6), 1.6)) * (1 - past) * lerp(1, 1 - smoothstep(_Spring.y - 0.35, _Spring.y - 0.05, way.y), _Spring.z);
                clip.z = PnNearer(clip, z0, max(bed.near, near * 0.02));
                clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = float4(v.pos.z * wide / px, way.y, px, bed.wide);
                o.light = float4(light * room, light, near * _Kept.x * _PnShow.x, 0);
                o.mixed = _Spring.z * smoothstep(_Spring.y - 1.35, _Spring.y - 0.30, way.y);
                return o;
            }

            // a line of light so thick (one sigma, metres), never thinner than half a pixel: then it loses light instead
            float Line(float x, float sigma, float px)
            {
                float least = 0.55 * PnDot() / px, s = max(sigma, least);
                return exp(-0.5 * x * x / (s * s)) * sigma / s;
            }

            // what stays, from close to the eye: a ribbon of fine ones
            float Ribbon(float x, float along, float chance, float sigma, float px)
            {
                float close = saturate((px - 520) / 500), one = Line(x, sigma, px), many = 0;
                if (close <= 0) return one;
                for (int k = 0; k < 5; k++)
                {
                    float h = PnHash(float2(chance * 97, k + 3));
                    many += Line(x - ((k + 0.5) / 5 - 0.5) * 3.6 * sigma - 0.0009 * sin(along * 26 + h * 6.28), 0.30 * sigma, px) * (0.5 + 1.0 * h);
                }

                return lerp(one, many, close);
            }

            float Wave(float q, float sharp) { return pow(saturate(0.5 - 0.5 * cos(6.2831853 * q)), sharp); }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.at.x, u = i.at.y, px = i.at.z, sigma = _River.y;
                if (i.light.z > 1.5)
                {
                    float run = frac(i.light.w * 2.2 - i.own.y - PnRun(_Run.y * 1.4)), pulse = run * run * run * smoothstep(1.0, 0.86, run) * 1.4;
                    float thick = sigma * max(1, _Kept.y * 0.74) * lerp(0.4, 1, _Kept.w), on = i.light.x * (0.34 + 0.95 * pulse);
                    return half4((PN_MIND * 0.96 + 0.02) * Ribbon(x, i.light.w * 0.6, i.own.y, thick, px) * on + (PN_MIND * 0.60 + 0.32) * Line(x, sigma * 0.4, px) * on * 0.40 * (1 - 0.7 * saturate((px - 520) / 500)), 0);
                }

                float often = lerp(0.34, 0.60, i.own.y), pulse = Wave(u * often + i.own.z + PnRun(_Run.x * often), 7);
                float3 tier = lerp(PnTier(i.own.x) * 0.95 + 0.02, _Mix.rgb, i.mixed);
                float band = 0.36 * _River.x * i.at.w / 100, s = sigma;
                float3 c = tier * exp(-0.5 * x * x / (band * band)) * (0.052 + 0.05 * pulse) * i.light.y;
                float ropes = round(sigma / 0.003);
                if (ropes >= 2)
                {
                    // a heavy strand is a rope of fine ones
                    float D = _River.x * i.at.w / 100, sum = 0;
                    for (int k = 0; k < min(ropes, 6); k++)
                    {
                        float h = PnHash(float2(i.own.y * 97, k + 3)), g = PnHash(float2(i.own.z * 61, k + 11));
                        float at = ((k + 0.5) / ropes - 0.5) * 1.02 * D + D * 0.10 * sin(u * lerp(1.2, 2.6, h) + g * 6.28), f = lerp(0.24, 0.50, g);
                        sum += (0.10 + 0.85 * Wave(u * f + h + PnRun(_Run.x * f), 9)) * lerp(0.5, 1.3, g) * Line(x - at, 0.003, px);
                    }

                    c += tier * sum * i.light.x;
                }
                else
                {
                    // from close up it opens into fine ones
                    float close = saturate((px * _River.x / 100 - 22) / 60);
                    float one = Line(x, sigma, px) * (0.040 + 0.50 * pulse), many = 0;
                    if (close > 0)
                    {
                        for (int k = 0; k < 7; k++)
                        {
                            float h = PnHash(float2(i.own.y * 97, k + 3)), g = PnHash(float2(i.own.z * 61, k + 11)), f = lerp(0.24, 0.50, h);
                            float at = ((k + 0.5) / 7 - 0.5) * 0.95 * _River.x / 100 + 0.0012 * sin(u * lerp(3, 7, h) + g * 6.28);
                            many += (0.05 + 1.1 * Wave(u * f + g + PnRun(_Run.x * f), 11)) * (0.3 + 0.9 * g * g) * Line(x - at, 0.0010, px);
                        }
                    }

                    c += tier * lerp(one, many * 0.75, close) * i.light.x;
                }

                float keeps = i.light.z;
                if (keeps > 0)
                {
                    float3 kept = PN_KEPT * Ribbon(x, u, i.own.y, sigma * lerp(1.05, _Kept.y, keeps), px) * (0.44 + 0.62 * pulse);
                    c = lerp(c, 0, saturate(keeps)) + kept * keeps;
                }

                return half4(c, 0);
            }
            #endif
            ENDHLSL
        }
    }
}
