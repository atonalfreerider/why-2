// The sign "this small spot, enlarged" between two sizes of space (SpaceWedges.cs lays it out): dark red glass cut into facets, bright edges,
// ribs that stand across it, one for each ten times, and the small diamond on the larger body. The light starts at the diamond and takes the
// ribs one after the other to the large picture, once every six seconds, so that one can count them.
Shader "Why/SpaceWedge"
{
    Properties
    {
        _Beat ("Seconds since the light left the spot", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhySpaceWedge"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Beat;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;       // in the world
                float4 tier : TEXCOORD0;     // the colour (linear), how much of the wedge is there
                float4 a : TEXCOORD1;        // of a line: pixels across from its middle, half its breadth; tone; solidity
                float4 b : TEXCOORD2;        // kind (0 glass, 1 line, 2 rib, 3 diamond, 4 its dark frame), which rib (of a line 1 on, 0 none), ribs, along
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 tier : TEXCOORD0;
                float4 a : TEXCOORD1;
                nointerpolation float3 b : TEXCOORD2;
                float along : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = TransformWorldToHClip(v.pos);
                o.tier = v.tier;
                o.a = v.a;
                o.b = v.b.xyz;
                o.along = v.b.w;
                return o;
            }

            // lit from its moment on, all held so that they can be counted, and out together
            float Counts(float moment, float beat)
            {
                return smoothstep(moment, moment + 0.3, beat) * (1.0 - smoothstep(5.2, 5.8, beat));
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float kind = i.b.x, there = saturate(i.tier.a);
                clip(there - 0.004);

                if (kind < 0.5)
                {
                    // glass: dark, so that it reads against the blades, and a face of red in it
                    float3 rgb = WhyFacetLight(i.tier.rgb, i.a.z, 0.0, 0.0);
                    float solid = i.a.w * there * smoothstep(0.0, 0.12, i.along);
                    return half4(rgb * there, solid);
                }

                if (kind < 1.5)
                {
                    float d = abs(i.a.x) / max(i.a.y, 0.5);
                    float cover = exp(-d * d * 1.3) * there;
                    float lit = i.b.y > 0.5 ? Counts(0.6 * i.b.y, _Beat) : 0.0;
                    float3 rgb = WhyFacetLight(i.tier.rgb, 0.0, i.a.z * (i.b.y > 0.5 ? 0.8 + 0.5 * lit : 1.0), lit * 1.2);
                    return half4(rgb * cover, 0.8 * cover);
                }

                if (kind < 2.5)
                {
                    float lit = Counts(0.6 * (i.b.y + 1.0), _Beat);
                    float3 rgb = WhyFacetLight(i.tier.rgb, i.a.z * (0.8 + 0.9 * lit), 0.0, lit * 0.8) + 0.10 * lit * float3(1.0, 0.45, 0.25);
                    return half4(rgb * there, there);
                }

                if (kind < 3.5)
                {
                    float lit = Counts(0.0, _Beat);
                    return half4(i.tier.rgb * i.a.z * (1.15 + 0.9 * lit) * there, there);
                }

                return half4(float3(0.012, 0.002, 0.003) * there, 0.92 * there);
            }
            ENDHLSL
        }
    }
}
