// The ground both crowns stand on while one looks ahead: grains of green over grains of red. And the veil that lets the tree behind step back.
Shader "Why/ChFateGround"
{
    Properties
    {
        _Src ("Source", Float) = 1
        _Dst ("Destination", Float) = 0
        _Write ("Depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+16" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFateGround"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_Write]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ CH_VEIL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"

            float4 _FaShow; // how much of it is there, how bright

            struct Attributes
            {
                float3 at : POSITION;
                float4 of : TEXCOORD0;      // which corner, tier, chance, how large
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation half3 colour : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
            #if defined(CH_VEIL)
                if (_FaShow.x > 0) o.positionCS = TransformObjectToHClip(v.at);
            #else
                float there = saturate(_FaShow.x * 2.2 - abs(v.at.x) * 0.5 - 0.3 * v.of.z), px, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                if (there <= 0) return o;
                o.positionCS = ChainClip(v.at, px);
                o.at = v.of.x < 0.5 ? float2(0, 2) : float2(v.of.x < 1.5 ? -1.7321 : 1.7321, -1);
                o.positionCS.xy += o.at * v.of.w * scale * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * o.positionCS.w;
                float seen = 0.85 + 0.15 * ChSway(v.of.z, floor(2 + 5 * v.of.z));
                o.colour = ChInk(ChLeafTier((int)(v.of.y + 0.5)) * ChShown((0.22 + 0.75 * frac(v.of.z * 7.7)) * seen)) * there * _FaShow.y;
            #endif
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(CH_VEIL)
                return half4(0.0016, 0.0018, 0.0026, _FaShow.x);
            #else
                float r = length(i.at);
                clip(1 - r);
                return half4(i.colour * lerp(1.2, 0.5, r * r), 1);
            #endif
            }
            ENDHLSL
        }
    }
}
