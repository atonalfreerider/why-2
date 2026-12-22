// Grains that run along the ways of the chain (ChainGpu.cs, ChainFlows): money down, goods up. A grain of money is there as long as
// its buyer works, a grain of goods as long as its maker does; in a narrow place the stream draws together and runs faster.
Shader "Why/ChFlow"
{
    Properties
    {
        _Boost ("Light", Float) = 1
        _Narrow ("How far a gate draws the stream together", Float) = 0.8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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
            #include "WhyChain.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Boost;
                float _Narrow;
            CBUFFER_END

            struct Attributes
            {
                float3 none : POSITION;
                float4 at : TEXCOORD0;      // link, place on the way at time 0, rounds a second (below 0: from the maker up), size in pixels
                float4 lane : TEXCOORD1;    // across the stream, size in units, corner
                float4 tint : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                half3 light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int id = (int)(v.at.x + 0.5);
                ChLink l = ChainLink(id);
                float t = frac(v.at.y + _ChShow.w * v.at.z);
                float3 p = ChainWay(id, t).xyz, q = ChainWay(id, t + 0.02).xyz;
                float3 along = normalize(q - p + 1e-5), side = normalize(cross(along, float3(0, 0, 1)) + 1e-5), back = cross(side, along);
                // the gate lies in the middle of the way
                float gate = 1 - _Narrow * l.gate * exp(-pow((t - 0.5) / 0.13, 2));
                p += (side * v.lane.x + back * v.lane.y) * gate;
                float pixels;
                float4 clip = ChainClip(p, pixels);
                float size = max(v.at.w * _ScreenParams.y / 1080, v.lane.z * pixels);
                float2 corner = v.lane.w < 0.5 ? float2(-1, -1) : v.lane.w < 1.5 ? float2(-1, 3) : float2(3, -1);
                clip.xy += corner * size * 2 / _ScreenParams.xy * clip.w;
                bool up = v.at.z < 0;
                float runs = saturate(up ? l.made : l.bought);
                float show = l.glow * smoothstep(0, 0.04, t) * smoothstep(1, 0.96, t) * _ChShow.x * step(v.at.y * 0.999, runs);
                o.positionCS = show > 0.003 ? clip : float4(2, 2, 2, 1);
                o.corner = corner;
                o.light = v.tint.rgb * v.tint.a * show * _Boost;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float d = dot(i.corner, i.corner);
                float a = exp(-3.2 * d) - 0.04;
                clip(a);
                return half4(i.light * a, 0);
            }
            ENDHLSL
        }
    }
}
