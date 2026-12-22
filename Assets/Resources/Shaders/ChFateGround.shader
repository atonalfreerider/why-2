// The ground both crowns stand on while one looks ahead: flat facets of life over facets of matter, cut as the ground under the tree is
// (Why/ChStrata). And the veil that lets the tree behind step back.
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
            #include "WhyFacet.hlsl"

            float4 _FaShow; // how much of it is there, how bright

            struct Attributes
            {
                float3 at : POSITION;
                float3 way : NORMAL;        // where the face looks
                float4 of : TEXCOORD0;      // which corner, tier, chance, how bright
                float4 side : TEXCOORD1;    // how much light the side opposite each corner shows
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 bary : TEXCOORD0;
                nointerpolation float3 turns : TEXCOORD1;
                nointerpolation half3 colour : TEXCOORD2;
                nointerpolation float2 tone : TEXCOORD3;    // toward the light; how much of it is there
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
                float there = saturate(_FaShow.x * 2.2 - abs(v.at.x) * 0.5 - 0.3 * v.of.z);
                if (there <= 0) return o;
                o.positionCS = TransformObjectToHClip(v.at);
                int corner = (int)(v.of.x + 0.5);
                o.bary = float3(corner == 0, corner == 1, corner == 2);
                o.turns = v.side.xyz;
                float3 world = TransformObjectToWorld(v.at);
                o.tone = float2(WhyFacetTone(TransformObjectToWorldNormal(v.way), world, _WorldSpaceCameraPos, v.of.z, 1), there * _FaShow.y * v.of.w);
                int tier = (int)(v.of.y + 0.5);
                o.colour = ChLeafTier(tier) * (tier == 0 ? 1.6 : 0.8);
            #endif
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(CH_VEIL)
                return half4(0.0016, 0.0018, 0.0026, _FaShow.x);
            #else
                float edge = WhyFacetEdge(i.bary, i.turns, 0.7, 0.05);
                float3 c = i.colour * (0.016 + 0.20 * i.tone.x + 0.34 * edge) + 0.04 * edge * i.tone.x;
                return half4(c * i.tone.y + 0.0012, 1);
            #endif
            }
            ENDHLSL
        }
    }
}
