// The ground as the shaders find it, at the places a picture gives as (tile, x, z, number): FrontierLandCheck holds it against the code's.
Shader "Why/FrCheck"
{
    Properties { _MainTex ("Places", 2D) = "black" {} }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            TEXTURE2D_FLOAT(_MainTex);

            struct Input { float4 at : POSITION; float2 uv : TEXCOORD0; };

            float4 Vert(Input v) : SV_POSITION { return float4(v.uv * 2 - 1, 0.5, 1); }

            float4 Frag(float4 pos : SV_POSITION) : SV_Target
            {
                float4 p = LOAD_TEXTURE2D_LOD(_MainTex, (int2)pos.xy, 0);
                return float4(FrRank((int)(p.x + 0.5), p.yz, 1e-7), p.w, 1);
            }
            ENDHLSL
        }
    }
}
