// The quiet lines of "Your life" (WayLayer): the lines of height behind everything and the light that goes with the hundred. Flat light,
// added, soft to its sides; drawn before the plates and the head, so that whatever stands there covers it.
Shader "Why/LfWayLine"
{
    Properties
    {
        _Light ("Colour and how strong", Vector) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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

            CBUFFER_START(UnityPerMaterial)
                float4 _Light;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float2 soft : TEXCOORD0;   // across the line -1..1, how much of it is there here
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 soft : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.pos);
                o.soft = v.soft;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float a = saturate(1 - i.soft.x * i.soft.x) * i.soft.y;
                return half4(_Light.rgb * _Light.a * a, 0);
            }
            ENDHLSL
        }
    }
}
