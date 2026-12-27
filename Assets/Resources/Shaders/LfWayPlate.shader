// The cut plates of "Your life": the roads of the ways ahead (WayLayer) and the solid road that leads here (CameLayer). Positions are
// written by the CPU; here a plate that lies loose drifts a little, one light runs from plate to plate toward the years, and the facets take
// the app's one light (WhyFacet.hlsl). Colour: the pure colour of the tier; alpha: how bright the whole plate stands.
Shader "Why/LfWayPlate"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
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

            struct Attributes
            {
                float3 pos : POSITION;
                float4 color : COLOR;
                float3 corner : TEXCOORD0;   // barycentric
                float3 turns : TEXCOORD1;    // 1 for a side where the form turns
                float4 about : TEXCOORD2;    // how far into the years (dates), the plate's own chance, how far it drifts, how much light runs
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                    // as the eye sees it, z away from it
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 tier : TEXCOORD3;  // colour, brightness
                nointerpolation float3 about : TEXCOORD4; // chance, running light, -
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.pos;
                p.y += v.about.z * sin(6.2831853 * (WhyFlowCycles(0.09) + v.about.y));
                float3 world = TransformObjectToWorld(p), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(view.x, view.y, -view.z);
                o.corner = v.corner;
                o.turns = v.turns;
                o.tier = v.color;
                // one lights as the last goes out, from the brow toward the years
                float d = frac(WhyFlowCycles(0.28) - v.about.x * 0.085);
                o.about = float3(v.about.y, smoothstep(0.0, 0.10, d) * exp(-d * 7.0) * v.about.w, 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.about.x, 0.55);
                // what looks up is the road's face: lit more than its sides
                tone = tone * 1.15 + 0.62 * saturate(n.y * 1.25) * (0.65 + 0.7 * i.about.x) + 0.04;
                float edge = WhyFacetEdge(i.corner, i.turns, 1.25, 0.10);
                float3 colour = WhyFacetLight(i.tier.rgb, tone * i.tier.a, edge * saturate(0.35 + 0.65 * i.tier.a), i.about.y);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
