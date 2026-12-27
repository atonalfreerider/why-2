// A formula of a law standing in the world (CausesLayer.Formulas): a quad of a size on screen about a point in the world,
// its letters cut from the atlas of formulas (alpha only), on a dark ground that follows the letters' own shape.
Shader "Why/LwFormula"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "black" {}
        _Cut ("The formula in the atlas", Vector) = (0, 0, 1, 1)
        _Ground ("The ground round its letters", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+320"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyLwFormula"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            // each formula has its own: in the material's block, or the batcher draws all with the first one's
            CBUFFER_START(UnityPerMaterial)
            float4 _Cut;      // the formula in the atlas: left, bottom, right, top (0..1)
            float4 _Ground;   // how far the ground reaches round a letter, in atlas units (x, y), and how dense it is
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float2 uv : TEXCOORD0;     // in the atlas
                float2 off : TEXCOORD1;    // from the point, in pixels of the screen
                float4 color : COLOR;      // linear, a: strength
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float4 c = TransformWorldToHClip(IN.pos);
                // where the picture is drawn upside down into a texture, up is down in clip space
                c.xy += IN.off * float2(1, _ProjectionParams.x) * 2.0 / _ScreenParams.xy * c.w;
                OUT.posCS = c;
                OUT.color = IN.color;
                OUT.color.a *= 1.0 - _WhyHush;
                OUT.uv = IN.uv;
                return OUT;
            }

            // nothing outside the formula: its neighbours in the atlas are others
            float Ink(float2 uv, float bias)
            {
                float2 inside = step(_Cut.xy, uv) * step(uv, _Cut.zw);
                return SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, uv, bias).a * inside.x * inside.y;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float letter = saturate((Ink(IN.uv, -0.4) - 0.08) * 1.25);
                float ground = 0;
                for (int i = 0; i < 8; i++)
                {
                    float s, c;
                    sincos(i * 0.7853982, s, c);
                    float2 d = float2(c, s) * _Ground.xy;
                    ground = max(ground, max(Ink(IN.uv + d, 1.0), Ink(IN.uv + d * 0.5, 1.0)));
                }

                ground = saturate(ground * 3.0) * _Ground.z;
                float3 dark = float3(0.004, 0.0045, 0.007);
                float a = max(letter, ground);
                return half4(lerp(dark, IN.color.rgb, letter), a * IN.color.a);
            }
            ENDHLSL
        }
    }
}
