// The curtain of "What next": a beam of thin light where the river is cut, at the year one turned to, with a ring round the cut. What
// one could know then lies west of it. Dust sinks along it; it brightens when it is held. Short strokes on the ground mark where it can
// stand: the years in which a forecast was made. Beside its foot a small measure: as high as "twice as much" is in this river.
Shader "Why/NxCurtain"
{
    Properties
    {
        _Held ("Held or pointed at 0..1", Float) = 0
        _High ("Foot, top, half its depth", Vector) = (0.4, 6.8, 1.5, 0)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyNext.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Held;
                float4 _High;
            CBUFFER_END

            struct Attributes
            {
                float3 none : POSITION;
                float4 at : TEXCOORD0;      // corner and three chances; the second below 0: a piece of the sheet (-1), the ring (-2), the beam (-3), a mark on the ground (-4, its number), a stroke of the measure (-5, which)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 p : TEXCOORD0;       // place across and along, which piece, how high on the screen
                half3 light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float3 PALE = float3(0.62, 0.78, 1);

            float4 _NxStand[32];        // where the light can stand: x, how brightly it is marked
            float4 _NxMark;             // the measure: x, its foot, its top, how much of it is there

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float x = _NxVeil.x, high = _High.y - _High.x, pixels;
                float2 bed = NxBed(x);
                float open = _NxVeil.y * saturate((_NxShow.x - x) / 1.2) * saturate((x - _NxShow.y) / 1.2 + step(_NxShow.y, -900));
                if (v.at.y < 0)
                {
                    float2 c = float2(fmod(v.at.x, 2) * 2 - 1, floor(v.at.x / 2));
                    if (v.at.y > -1.5)
                    {
                        // a hair behind the face of the cut, which lies in the same plane
                        float3 at = float3(x - 0.02, _High.x + c.y * high, bed.y + c.x * _High.z);
                        o.positionCS = TransformObjectToHClip(at);
                        o.p = float4(c, 1, NxUp(at));
                        o.light = PALE * open * (0.012 + 0.03 * _Held);
                    }
                    else if (v.at.y > -2.5)
                    {
                        float r = NxPastAt(NX_STRANDS, _NxKnown.z).x + 0.075 * v.at.x;
                        float3 at = float3(x + 0.006, _NxEnds.z + bed.x + r * sin(v.at.z), bed.y - r * cos(v.at.z));
                        o.positionCS = TransformObjectToHClip(at);
                        o.p = float4(v.at.x, 0, 2, NxUp(at));
                        o.light = PALE * open * _NxVeil.z * (0.55 + 0.75 * _Held) * (1 - _NxKnown.w * smoothstep(-0.15, 0.35, -cos(v.at.z)));
                    }
                    else if (v.at.y < -3.5)
                    {
                        bool measure = v.at.y < -4.5;
                        int i = (int)(v.at.z + 0.5);
                        float4 own = measure ? _NxMark : _NxStand[i];
                        float light = measure ? own.w : own.y * open;
                        float3 at = measure ? float3(own.x, i == 0 ? lerp(own.y, own.z, c.y) : i == 1 ? own.y : own.z, bed.y) : float3(own.x, 0.36 + 0.13 * c.y, NxBed(own.x).y);
                        if (light < 0.004 || own.x > _NxShow.x || own.x < _NxShow.y) return o;
                        float4 clip = NxClip(at, pixels);
                        // the upright strokes are thin, the measure's ends lie flat
                        float2 px = measure && i > 0 ? float2(c.x * 5, (c.y * 2 - 1) * 2.4) : float2(c.x * 2.4, 0);
                        clip.xy += px * NxDots() * 2 / _ScreenParams.xy * clip.w;
                        o.positionCS = clip;
                        o.p = float4(measure && i > 0 ? (c.y * 2 - 1) * 2.4 : c.x * 2.4, 0.5, 4, NxUp(at));
                        o.light = PALE * light;
                    }
                    else
                    {
                        float3 at = float3(x + 0.006, _High.x + c.y * high, bed.y);
                        float4 clip = NxClip(at, pixels);
                        clip.x += c.x * 9 * NxDots() * 2 / _ScreenParams.x * clip.w;
                        o.positionCS = clip;
                        o.p = float4(c.x * 9, c.y, 3, NxUp(at));
                        o.light = PALE * open * (0.42 + 0.7 * _Held);
                    }
                    return o;
                }

                // dust, denser near the beam
                float fall = frac(v.at.y - _NxShow.w * floor(30 + 60 * v.at.w) / 4096), side = v.at.z * 2 - 1;
                side *= side * side;
                float3 p = float3(x + 0.03 * sin(40 * v.at.w), _High.x + fall * high, bed.y + side * _High.z);
                float4 clip = NxClip(p, pixels);
                float2 corner = v.at.x < 0.5 ? float2(-1, -1) : v.at.x < 1.5 ? float2(-1, 3) : float2(3, -1);
                clip.xy += corner * max(0.95 * NxDots(), 0.0075 * pixels) * 2 / _ScreenParams.xy * clip.w;
                float edge = (1 - side * side) * smoothstep(0, 0.16, fall) * smoothstep(1, 0.80, fall);
                o.positionCS = open * edge > 0.003 ? clip : float4(2, 2, 2, 1);
                o.p = float4(corner, 0, NxUp(p));
                o.light = PALE * open * edge * 0.34 * (0.4 + v.at.w) * (1 + 1.3 * _Held);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int piece = (int)round(i.p.z);
                float a;
                if (piece == 1) a = exp(-9 * i.p.x * i.p.x) * (1 - i.p.x * i.p.x);
                else if (piece == 2) a = exp(-26 * i.p.x * i.p.x) + 0.14 * exp(-4 * i.p.x * i.p.x) * (1 - i.p.x * i.p.x);
                else if (piece == 3)
                {
                    float d = i.p.x / NxDots();
                    a = exp(-1.1 * d * d) + 0.10 * exp(-0.07 * d * d);
                }
                else if (piece == 4) a = exp(-1.3 * i.p.x * i.p.x);
                else
                {
                    a = exp(-3.2 * dot(i.p.xy, i.p.xy)) - 0.04;
                    clip(a);
                }
                if (piece == 1 || piece == 3) a *= smoothstep(0, 0.20, i.p.y) * smoothstep(1, 0.86, i.p.y);
                return half4(i.light * a * NxUnder(i.p.w), 0);
            }
            ENDHLSL
        }
    }
}
