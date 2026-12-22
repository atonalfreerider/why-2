// Drawn once the blades of space stand (WhySpaceBlade): they hide one another, but nothing that is drawn after them. Where a blade
// is, the depth goes back to the far end, so that bodies, strands, names and the lands lie over the blades they stand on.
Shader "Why/SpaceDepth"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-298" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhySpaceDepth"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite On
            ZTest Always
            Cull Off
            Stencil
            {
                Ref 64
                ReadMask 64
                WriteMask 64
                Comp Equal
                Pass Zero
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;   // on the screen itself, -1..1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = float4(v.pos.xy, UNITY_RAW_FAR_CLIP_VALUE, 1);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
