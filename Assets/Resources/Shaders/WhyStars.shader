// Points of light in plain object space beside the graph: the most followed people in the clouds over the present
// (PopularCloudsLayer). Each is a soft disc of so many pixels that faces the viewer, smaller from afar, and breathes slowly on the
// flow clock in its own time.
Shader "Why/Stars"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Px ("Pixels per pixel at 1080p", Float) = 1
        [HDR] _Color ("Color", Color) = (0.62, 0.78, 1.15, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyStars"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float _Px;
                float4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 p : TEXCOORD0;     // corner.xy, radius px, highlight id
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float2 corner : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float4 c = TransformObjectToHClip(IN.pos);
                float glow, alphaMul;
                WhyHighlight(IN.p.w, glow, alphaMul);
                float a = _Color.a * _Alpha * alphaMul;
                if (a < 0.004 || c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.color = 0;
                    OUT.corner = 0;
                    return OUT;
                }

                float unit = length(UNITY_MATRIX_M._m00_m10_m20) * abs(UNITY_MATRIX_P[1][1]) * 0.5 * _ScreenParams.y / (c.w * _Px);  // pixels of the cloud's radius
                float breath = sin((WhyFlowCycles(0.15) + frac(fmod(IN.p.w, 1024.0) * 0.6180339887)) * WHY_TWO_PI);
                float radius = IN.p.z * _Px * clamp(unit / 380.0, 0.5, 1.25) * (1.0 + 0.08 * breath) * lerp(1.0, 1.4, saturate(glow - 1.0));
                float drawn = max(radius, 0.9) + 0.7;
                c.xy += IN.p.xy * drawn * 2.0 / _ScreenParams.xy * c.w;
                OUT.posCS = c;
                OUT.color = float4(_Color.rgb * (1.0 + 0.35 * (glow - 1.0)), a * saturate(radius / 0.9) * (0.9 + 0.1 * breath));
                OUT.corner = IN.p.xy;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float r = saturate(1.0 - length(IN.corner));
                return half4(IN.color.rgb, IN.color.a * (0.75 * smoothstep(0.35, 0.65, r) + 0.45 * r * r));
            }
            ENDHLSL
        }
    }
}
