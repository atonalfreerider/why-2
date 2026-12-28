// A band of light (PersonWheel.Band): so many strands side by side along a bent way, each a solid strip turned to the eye, with packets of light
// that run toward its end. The gold from somebody's plates of a firm's crown into their head; a line on the chart of all work from one place to another.
// With no strands it is a dark veil: what stands behind the chart goes to nothing.
Shader "Why/PnBand"
{
    Properties
    {
        _P0 ("From", Vector) = (0, 0, 0, 0)
        _P1 ("Bent by", Vector) = (0, 0, 0, 0)
        _P2 ("Bent by", Vector) = (0, 0, 0, 0)
        _P3 ("To", Vector) = (0, 0, 0, 0)
        _Wide ("Breadth at the start and at the end, how far it has come, its length", Vector) = (0.1, 0.1, 1, 1)
        _Hue ("Colour and light", Vector) = (1, 0.68, 0.22, 1)
        _Strands ("How many side by side; 0: a veil", Float) = 8
        _Src ("Blend", Float) = 1
        _Dst ("Blend", Float) = 0
        _Depth ("Writes depth", Float) = 1
        _Test ("Depth test", Float) = 4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+12" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Blend [_Src] [_Dst]
            ZWrite [_Depth]
            ZTest [_Test]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _P0, _P1, _P2, _P3, _Wide, _Hue;
                float _Strands, _Src, _Dst, _Depth, _Test;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;   // strand, place along it (0 to 1), side; for a veil: across and up, -1 to 1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;   // along (0 to 1), across the strand (-1 to 1), how brightly of its own
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Way(float t)
            {
                float s = 1 - t;
                return s * s * s * _P0.xyz + 3 * s * s * t * _P1.xyz + 3 * s * t * t * _P2.xyz + t * t * t * _P3.xyz;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if (_Strands < 0.5)
                {
                    o.positionCS = TransformObjectToHClip(v.pos);
                    return o;
                }

                float t = min(v.pos.y, _Wide.z);
                float3 q = Way(t), along = Way(min(t + 0.01, 1)) - Way(max(t - 0.01, 0));
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float3 side = normalize(cross(along, eye - q) + 1e-7);
                float wide = lerp(_Wide.x, _Wide.y, t), one = wide / _Strands;
                // a gap between any two, so that one can count them
                q += side * ((v.pos.x - 0.5 * (_Strands - 1)) * one + v.pos.z * one * (_Strands > 1.5 ? 0.37 : 0.5));
                o.positionCS = TransformObjectToHClip(q);
                o.at = float3(t, v.pos.z, PnHash(float2(v.pos.x, 4.7)));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_Strands < 0.5) return half4(_Hue.rgb, _Hue.a);
                // packets run toward the end, one behind the other, the strands nearly together
                float run = frac(i.at.x * _Wide.w * 2.2 - PnRun(0.55) + i.at.z * 0.18);
                float pulse = smoothstep(0, 0.45, run) * (1 - smoothstep(0.55, 0.8, run));
                float round_ = 1 - 0.35 * i.at.y * i.at.y;
                float3 c = _Hue.rgb * (0.55 + 0.45 * pulse) * round_;
                return half4(c * _Hue.a * _PnShow.x, 1);
            }
            ENDHLSL
        }
    }
}
