// Our own thread: the matter that became us, in flat plates along our own line (SpaceThread.cs). White hot, wide and loose at the Big Bang, close and
// red by the time of the Earth, then on to the present. The plates flow toward the present; a light runs over them.
Shader "Why/SpaceThread"
{
    Properties
    {
        _Color ("Matter", Color) = (1, 0.13, 0.075, 1)
        [HDR] _Hot ("Matter at the Big Bang", Color) = (1.5, 0.95, 0.62, 1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Wide ("Half its breadth (units): from the Earth on, more at the Big Bang, on the human road; how fast it narrows (SpaceThread.Wide)", Vector) = (0, 0, 0, 1)
        _Under ("How much of its light it keeps under people", Range(0, 1)) = 0.6
        _Loose ("How loose it is at the Big Bang, how fast that ends; how hot, how fast that ends", Vector) = (1, 4.5, 1, 7)
        _Gain ("Light of a facet, of an edge, differences between facets, light of the run", Vector) = (3, 1.1, 0.6, 1.4)
        _Spacing ("Units from plate to plate", Float) = 0.15
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhySpaceThread"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "WhySpace.hlsl"
            #include "WhyFacet.hlsl"

            #define HOMES 8
            #define ROUND 128.0
            #define PLATES 160.0

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Hot;
                float _Alpha;
                float4 _Wide;
                float _Under;
                float4 _Loose;
                float4 _Gain;
                float _Spacing;
                float _Earth;      // how far along the clock the Earth forms (units from the Big Bang)
                float4 _Run;       // how far the plates have run on (share of the way to the next), whole plates
            CBUFFER_END

            float4 _Homes[HOMES];  // from which arc on our matter was in which body, that body's highlight id

            struct Attributes
            {
                float3 pos : POSITION;      // corner of the plate, -1 to 1: along, up, outward
                float4 which : TEXCOORD0;   // plate, lane, face, corner of the face
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float4 a : TEXCOORD2;   // own chance, heat, light, how much
                float along : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Chance(float2 p)
            {
                float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float lane = v.which.y, own = fmod(v.which.x - _Run.y + 2.0 * ROUND, ROUND);
                
                // from where the picture's line begins, or, where that is far off (on the way out of a closer look), from around the middle of the picture on
                float reach = PLATES * _Spacing, from = max(_WhySpaceRange.x, min(-0.5 * reach, _WhySpaceRange.y - reach));
                float along = from + (v.which.x - 1.0 + _Run.x + 0.29 * lane) * _Spacing;
                if (along > _WhySpaceRange.y + _Spacing) { o.posCS = float4(0, 0, -10, 1); return o; }
                float u = WhySpaceArcAt(along), ya = WhyYearsAgo(u);
                // 0 at the Big Bang, 1 when the Earth forms
                float t = WhyBaseSigma(u, ya) / _Earth;
                float loose = _Loose.x * exp(-_Loose.y * t), hot = _Loose.z * exp(-_Loose.w * t);
                float wide = _Wide.x + _Wide.y * exp(-_Wide.w * t);
                float under = smoothstep(1.0, 1.9, t);
                wide = lerp(wide, _Wide.z, under);

                // the lanes beside the middle one are there only while the thread is loose
                float size = lane < 0.5 ? 1.0 : smoothstep(0.03, 0.35, loose) * lerp(0.5, 1.0, Chance(float2(own, 3.0 + lane)));
                float c1 = Chance(float2(own, 11.0 + 7.0 * lane)), c2 = Chance(float2(own, 12.0 + 7.0 * lane)), c3 = Chance(float2(own, 13.0 + 7.0 * lane));
                float3 stretch = float3(_Spacing * lerp(1.15, 0.6, loose), wide * lerp(0.45, 0.6, c1), wide * lerp(0.8, 1.05, c2)) * size;
                if (lane > 0.5) stretch.yz *= 0.62;
                float3 p = v.pos * stretch;

                // each lies a little turned about the thread; loose ones tumble
                float turn = (c1 - 0.5) * lerp(0.9, 6.28, saturate(loose * 1.5)), s1, k1;
                sincos(turn + loose * WHY_TWO_PI * WhyFlowCycles(0.04) * (c2 > 0.5 ? 1.0 : -1.0), s1, k1);
                p.yz = float2(p.y * k1 - p.z * s1, p.y * s1 + p.z * k1);
                sincos((c3 - 0.5) * 2.4 * loose, s1, k1);
                p.xz = float2(p.x * k1 - p.z * s1, p.x * s1 + p.z * k1);
                float side = lane < 0.5 ? 0.0 : (lane - 2.0) * 0.75 + (c3 - 0.5) * 0.7;
                float3 off = float3((c1 - 0.5) * 0.5 * _Spacing * loose, (c2 - 0.5) * wide * loose, side * wide * (0.6 + loose));

                along += p.x + off.x;
                float2 on = WhyOnPath(along, p.z + off.z);
                float3 w = float3(on.x, p.y + off.y, on.y);

                float id = _Homes[0].y;
                [loop] for (int i = 1; i < HOMES; i++) if (u <= _Homes[i].x) id = _Homes[i].y;
                float glow, others;
                WhyHighlight(id, glow, others);
                float there = _Alpha * WhyFocusFade(along) * others, lead = 0.0;
                if (_WhyReveal.w > 0.5)
                {
                    float d = _WhyReveal.x - (along + _WhyWarpA.x), w1 = max(_WhyReveal.y, 1e-4);
                    there *= saturate((d + w1) / w1);
                    lead = _WhyReveal.z * (d >= 0.0 ? exp(-d / max(_WhyReveal2.z, 1e-4)) : exp(-d * d / (w1 * w1)));
                }
                else there *= 1.0 - _WhyBack;

                o.posCS = TransformWorldToHClip(w);
                o.at = w;
                o.corner = v.which.w < 0.5 ? float3(1, 0, 0) : v.which.w < 1.5 ? float3(0, 1, 0) : float3(0, 0, 1);
                float run = frac(along * 0.16 - WhyFlowCycles(0.09));
                run *= run;
                o.a = float4(Chance(float2(own * 8.0 + v.which.z, 5.0 + lane)), saturate(hot), 1.0 + 0.25 * (min(glow, 8.0) - 1.0) + 0.6 * lead + _Gain.w * run * run * run * run, there);
                o.a.z *= lerp(1.0, _Under, under);
                o.along = along;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float there = saturate(i.a.w);
                clip(there - 0.002);
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, i.a.x, _Gain.z) + 0.10;
                float edge = WhyFacetEdge(i.corner, float3(1, 1, 1), 0.9, 1.0);
                float3 tier = lerp(_Color.rgb, _Hot.rgb, i.a.y);
                float3 rgb = WhyFacetLight(tier, tone * _Gain.x * (1.0 + 1.2 * i.a.y), edge * _Gain.y, 0.0) * i.a.z;
                float solid = smoothstep(0.0, 0.3, there);
                return half4(rgb * there, solid);
            }
            ENDHLSL
        }
    }
}
