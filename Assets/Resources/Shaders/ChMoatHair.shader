// A hairline from a name to the cup it speaks of, where the name had to stand a little way off (ChainMoatNames.cs).
Shader "Why/ChMoatHair"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatHair"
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
                float3 at : POSITION;       // the place the name is pinned to
                float4 ends : TEXCOORD0;    // from there: the edge of the cup, the end of the letters, px
                float2 of : TEXCOORD1;      // which corner, how much is seen of it
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 on : TEXCOORD0;      // across, along
                nointerpolation float light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (v.of.y <= 0) return o;
                float along = v.of.x < 1.5 ? 0 : 1, side = fmod(v.of.x, 2) < 0.5 ? -1 : 1, broad = 1.6 * max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float2 way = normalize(v.ends.zw - v.ends.xy + 1e-4), off = lerp(v.ends.xy, v.ends.zw, along) + float2(-way.y, way.x) * side * broad;
                o.positionCS = TransformObjectToHClip(v.at);
                o.positionCS.xy += off * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * o.positionCS.w;
                o.on = float2(side * 1.6, along);
                o.light = v.of.y;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(float3(0.126, 0.139, 0.168) * i.light * exp(-2.6 * i.on.x * i.on.x) * lerp(1, 0.6, i.on.y), 0);
            }
            ENDHLSL
        }
    }
}
