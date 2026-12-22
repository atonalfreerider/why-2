// A stand-in for the mind (PersonMindStandIn.cs): a cut stone of glass in the head, seen through it. Its faces are faint, its outline is lit,
// and a face takes the colour of the strand that goes through it.
Shader "Why/PnMindStandIn"
{
    Properties
    {
        _On ("How much of it is there", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _On;
            CBUFFER_END

            float4 _PnShard[80];

            struct Attributes
            {
                float3 pos : POSITION;
                float4 more : TEXCOORD0; // where in its face a corner lies, the face
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float face : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToWorld(v.pos);
                o.corner = v.more.xyz;
                o.face = v.more.w;
                // the head is dark glass to it: it is drawn before the skin that lies over it
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float4 near = TransformObjectToHClip(v.pos + normalize(eye - v.pos) * 0.16);
                o.positionCS = TransformObjectToHClip(v.pos);
                o.positionCS.z = near.z / near.w * o.positionCS.w;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                int face = (int)(i.face + 0.5);
                float own = PnHash(float2(face, 7)), tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, own, 0.8);
                float edge = WhyFacetEdge(i.corner, 0, 1.25, 0.9), rim = 1 - saturate(dot(n, normalize(_WorldSpaceCameraPos - i.at)));
                // by itself a quiet play of blue from shard to shard
                float play = pow(saturate(0.5 + 0.5 * sin(6.2831853 * (PnRun(0.13) + own * 3))), 6);
                float3 lit = _PnShard[face].rgb;
                float3 c = PN_MIND * (0.03 + 0.42 * tone + 0.30 * play) + (PN_MIND * 0.55 + 0.42) * edge * (0.45 + 0.8 * rim);
                c += lit * (0.55 + 0.90 * tone + 0.60 * edge);
                // dark glass: what lies behind it goes down, so that its facets are seen
                return half4(c * _On * _PnShow.x, 0.75 * _On * _PnShow.x);
            }
            ENDHLSL
        }
    }
}
