// The point everything came out of, at the opening of the graph (Genesis): a hard bright heart in a red glow. A quad that turns to
// the eye; its light is worked out, not painted, and a grain finer than one grey level keeps the glow from showing steps.
Shader "Why/SpaceFlash"
{
    Properties
    {
        [HDR] _Heart ("Heart", Color) = (1, 0.8, 0.62, 1)
        [HDR] _Glow ("Glow", Color) = (1, 0.17, 0.08, 1)
        _Light ("Light", Float) = 0
        _Size ("Radius of the heart, of the glow, as shares of the quad", Vector) = (0.022, 0.09, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Heart;
                float4 _Glow;
                float _Light;
                float4 _Size;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;     // a quad from -0.5 to 0.5
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float2 at : TEXCOORD0;     // 1 at the middle of the quad's sides
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 middle = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                middle.xy += v.pos.xy * length(UNITY_MATRIX_M._m00_m10_m20);
                o.posCS = TransformWViewToHClip(middle);
                o.at = v.pos.xy * 2.0;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.at), edge = saturate(1.0 - r);
                float heart = exp(-r * r / (_Size.x * _Size.x));
                float glow = edge * edge * pow(1.0 + r * r / (_Size.y * _Size.y), -1.2);
                float grain = (InterleavedGradientNoise(i.posCS.xy, 0) - 0.5) / 255.0;
                return half4(max(0.0, (_Heart.rgb * heart * 4.0 + _Glow.rgb * glow) * _Light + grain * glow * _Light), 0);
            }
            ENDHLSL
        }
    }
}
