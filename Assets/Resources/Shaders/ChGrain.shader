// The trace of light in the air behind the tree, so that its limbs stand before something. Additive, one soft patch that always looks at us.
Shader "Why/ChGrain"
{
    Properties
    {
        _Boost ("Light", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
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
            #include "WhyTree.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Boost;
            CBUFFER_END

            struct Attributes
            {
                float3 at : POSITION;       // the middle of the patch
                float4 corner : TEXCOORD0;  // corner, half its breadth and height in units
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                nointerpolation half3 light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float px, light = _Boost * _ChShow.x;
                // it always looks at us; three corners, far enough apart to hold all of it
                float3 to = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - v.at), right = normalize(cross(to, float3(0, 1, 0)) + float3(1e-4, 0, 0));
                o.positionCS = light > 0 ? ChainClip(v.at + (right * v.corner.x * v.corner.z + cross(right, to) * v.corner.y * v.corner.w), px) : float4(0, 0, -10, 1);
                o.corner = v.corner.xy;
                o.light = float3(0.0014, 0.0017, 0.0021) * light;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float d = dot(i.corner, i.corner);
                clip(1 - d);
                // a grain finer than the steps a screen can show, or one would see where each of them ends
                return half4(max(0, i.light * (1 - d) * (1 - d) + 0.0003 * (ChHash(i.positionCS.xy + 0.5) - 0.5)), 1);
            }
            ENDHLSL
        }
    }
}
