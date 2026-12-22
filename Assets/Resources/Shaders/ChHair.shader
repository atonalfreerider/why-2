// A hairline from a name to the thing it names, where the name had to stand a little way off (ChainNamesLayer.cs).
Shader "Why/ChHair"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 at : POSITION;       // the middle of the thing
                float4 ends : TEXCOORD0;    // from there: at its shore, at the name, px
                float2 of : TEXCOORD1;      // corner, how bright
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation float light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float end = v.of.x < 1.5 ? 0 : 1, side = fmod(v.of.x, 2) < 0.5 ? -1 : 1, broad = 1.6 * max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float2 way = v.ends.zw - v.ends.xy, along = way / max(length(way), 1e-3);
                float2 off = lerp(v.ends.xy, v.ends.zw, end) + float2(-along.y, along.x) * side * broad;
                float4 clip = TransformObjectToHClip(v.at);
                clip.xy += off * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.at = float2(side * 1.6, end);
                o.light = v.of.y;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(float3(0.30, 0.33, 0.40) * 0.42 * i.light * exp(-2.6 * i.at.x * i.at.x) * lerp(1, 0.6, i.at.y), 0);
            }
            ENDHLSL
        }
    }
}
