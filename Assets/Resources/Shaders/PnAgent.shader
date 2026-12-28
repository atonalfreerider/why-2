// The agents of a mind (PersonAgents.cs): splinters cut from flat facets, the thin threads they draw and the soft shines about them. One
// shader for both of its meshes: the facets write depth, the rest is added light. Places are metres of the stage.
Shader "Why/PnAgent"
{
    Properties
    {
        _Src ("Blend from", Float) = 1
        _Dst ("Blend to", Float) = 0
        _Depth ("Writes depth", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+17" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_Depth]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFacet.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;
                float4 first : TEXCOORD0;  // a facet: its corner, 0; a thread: side, breadth in pixels, -, 1; a shine: corner, radius in pixels, 2
                float4 second : TEXCOORD1; // a facet: which sides are lit, its chance; a thread: the way it runs
                float4 colour : COLOR;     // the colour and how brightly
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float4 first : TEXCOORD1;
                nointerpolation float4 second : TEXCOORD2;
                float4 colour : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.first = v.first;
                o.second = v.second;
                o.colour = v.colour;
                o.at = TransformObjectToWorld(v.pos);
                o.positionCS = TransformWorldToHClip(o.at);
                float flipped = _ProjectionParams.x < 0 ? -1.0 : 1.0;
                if (v.first.w > 1.5)
                {
                    // a shine: a square of so many pixels about its place, toward the eye
                    float2 off = v.first.xy * v.first.z * 2.0 / _ScreenParams.xy * o.positionCS.w;
                    off.y *= flipped;
                    o.positionCS.xy += off;
                }
                else if (v.first.w > 0.5)
                {
                    // a thread: broadened across its way on the screen
                    float4 next = TransformWorldToHClip(TransformObjectToWorld(v.pos + v.second.xyz));
                    float2 way = (next.xy / max(next.w, 1e-4) - o.positionCS.xy / max(o.positionCS.w, 1e-4)) * _ScreenParams.xy;
                    way = dot(way, way) < 1e-6 ? float2(1, 0) : normalize(way);
                    float2 across = float2(-way.y, way.x) * v.first.x * v.first.y;
                    o.positionCS.xy += across * 2.0 / _ScreenParams.xy * o.positionCS.w;
                }

                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.first.w > 1.5)
                {
                    float q = dot(i.first.xy, i.first.xy);
                    return half4(i.colour.rgb * i.colour.a * max(0, exp(-3.5 * q) - 0.03), 0);
                }

                if (i.first.w > 0.5)
                {
                    float x = i.first.x;
                    return half4(i.colour.rgb * i.colour.a * exp(-3.2 * x * x), 0);
                }

                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                float tone = WhyFacetTone(n, i.at, eye, i.second.w, 0.7);
                float edge = WhyFacetEdge(i.first.xyz, i.second.xyz, 1.6, 0.12);
                // the thing they make is a body like any other: lit on its faces, its edges quiet
                if (i.first.w > 0.2) return half4(WhyFacetLight(i.colour.rgb, 0.30 + 1.15 * tone, edge * 0.8, 0.12) * i.colour.a, 1);
                // a splinter carries its own light, so that it is seen small: the face at least, and the lit edge white at its heart
                float3 c = WhyFacetLight(i.colour.rgb, 0.42 + 1.35 * tone, edge * 1.4, 0.35) + float3(0.75, 0.86, 1.0) * (edge * edge);
                return half4(c * i.colour.a, 1);
            }
            ENDHLSL
        }
    }
}
