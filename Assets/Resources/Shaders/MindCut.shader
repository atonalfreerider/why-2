// Forms cut from facets for the older economy scene (Docs/handoff/forms.md): the bowls of what somebody wants, the blades of what
// they fear, roads and streams of cut plates, piles, rings and splinters. Flat faces, each in one colour and one tone by WhyFacet.hlsl,
// taken as the eye sees it so that the lamp stays at the upper left; light on the sides where a form turns, and light that runs along
// a road or a stream. Solid: it hides what is behind it. Cut.cs makes the meshes.
Shader "Why/MindCut"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "MindCut"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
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

            // of one renderer: how much of it is there, how bright, and its highlight id
            float4 _Cut;

            struct Attributes
            {
                float3 pos : POSITION;
                float4 colour : COLOR;       // linear; a: how much of it is there
                float4 corner : TEXCOORD0;   // barycentric, the facet's own chance
                float4 turns : TEXCOORD1;    // the sides where the form turns (x opposite to corner x), light of the face itself
                float4 flow : TEXCOORD2;     // place along the road in pulses, pulses a second, how bright they are, how much the other sides show
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;       // as the eye sees it
                float3 corner : TEXCOORD1;
                nointerpolation float4 colour : TEXCOORD2;
                nointerpolation float4 turns : TEXCOORD3;
                float4 flow : TEXCOORD4;
                nointerpolation float chance : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float glow, others;
                WhyHighlight(_Cut.z, glow, others);
                float3 w = TransformObjectToWorld(v.pos);
                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.positionCS = TransformWorldToHClip(w);
                o.corner = v.corner.xyz;
                o.chance = v.corner.w;
                o.colour = float4(v.colour.rgb, saturate(v.colour.a * _Cut.x * others));
                o.turns = v.turns;
                o.flow = v.flow;
                if (o.colour.a <= 0.003) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.chance, 0.55);
                float edge = WhyFacetEdge(i.corner, i.turns.xyz, 1.15, i.flow.w);
                // the light that runs along a road: one pulse for each whole number of flow.x, a third of the way long
                float run = frac(i.flow.x - WhyFlowCycles(i.flow.y));
                float lit = smoothstep(0.0, 0.12, run) * (1.0 - smoothstep(0.12, 0.34, run)) * i.flow.z;
                float3 c = WhyFacetLight(i.colour.rgb, i.turns.w + 0.75 * tone, edge * 0.8, lit) * _Cut.y;
                float a = i.colour.a;
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
}
