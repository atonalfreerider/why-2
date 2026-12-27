// The roots of "Narrow places" (NarrowLayer.cs): from the neck over the ground to the throats within reach, cut like crystal, as thick as one is
// close to those who lead there; a thread of plates where one is not. A slow light runs from the neck outward along each.
Shader "Why/LfNarrowRoot"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-55" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LfNarrowRoot"
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "WhyFacet.hlsl"
            #include "LfNarrow.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;
                float4 about : TEXCOORD0;   // place, units from the neck, chance, -
                float3 bary : TEXCOORD1;
                float3 turns : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 bary : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float3 face : TEXCOORD3;   // place, units from the neck of this piece, chance
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToWorld(v.pos);
                // they grow out from the neck
                o.positionCS = v.about.y <= _NwThere * _NwThere * 30.0 - 0.5 ? TransformWorldToHClip(o.at) : float4(0, 0, -10, 1);
                o.bary = v.bary;
                o.turns = v.turns;
                o.face = v.about.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int p = clamp((int)(i.face.x + 0.5), 0, LF_PLACES - 1);
                float4 now = _NwNow[p];
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, i.face.z, 0.5);
                float edge = WhyFacetEdge(i.bary, i.turns, 1.0, 0.08);
                // a light that goes out from the neck, slowly, one piece after the other
                float run = frac(i.face.y * 0.045 - WhyFlowCycles(0.22));
                float lit = smoothstep(0.0, 0.08, run) * (1.0 - smoothstep(0.08, 0.30, run));
                float3 c = WhyFacetLight(LF_MIND, 0.16 + 0.85 * tone, edge * 0.65, lit * 0.9) + LF_PALE * lit * 0.10;
                return half4(c * now.x * (1.0 + 0.6 * now.z), 1);
            }
            ENDHLSL
        }
    }
}
