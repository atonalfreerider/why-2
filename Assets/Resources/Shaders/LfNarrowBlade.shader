// The blades of the inlet in "Narrow places" (NarrowLayer.cs): closed bodies of flat facets, thin at
// their edges, lit as every cut form (WhyFacet.hlsl). Within reach the blue of the mind, held by others steel. The edge that looks into a
// throat shines the more the narrower it is: what stays narrow keeps shining.
Shader "Why/LfNarrowBlade"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LfNarrowBlade"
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
                float4 about : TEXCOORD0;   // place, -, chance, along the chord
                float4 bary : TEXCOORD1;    // barycentric, the face (-1 toward the throat)
                float4 turns : TEXCOORD2;   // the sides where the form turns, height on the blade
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 bary : TEXCOORD1;
                float2 on : TEXCOORD2;                       // along the chord, height
                nointerpolation float4 face : TEXCOORD3;     // place, -, chance, face
                nointerpolation float3 turns : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // they rise from the ground, the front ones first
                float3 pos = v.pos;
                float away = abs(_NwPlace[clamp((int)(v.about.x + 0.5), 0, LF_PLACES - 1)].x) / 3.14159265;
                float up = smoothstep(0.0, 1.0, _NwThere * 1.6 - 0.6 * away);
                pos.y = LF_GROUND + (pos.y - LF_GROUND) * up;
                o.at = TransformObjectToWorld(pos);
                o.positionCS = up > 0.01 ? TransformWorldToHClip(o.at) : float4(0, 0, -10, 1);
                o.bary = v.bary.xyz;
                o.on = float2(v.about.w, v.turns.w);
                o.face = float4(v.about.xyz, v.bary.w);
                o.turns = v.turns.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int p = clamp((int)(i.face.x + 0.5), 0, LF_PLACES - 1);
                float4 place = _NwPlace[p], now = _NwNow[p];
                bool reach = place.w > 0.5;
                float3 tier = reach ? LF_MIND : LF_STEEL;
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, i.face.z, 0.85);
                float dim = now.x;
                // the dark wall between two places: plain, no light of its own
                if (i.face.y > 0.5) return half4(tier * (0.008 + 0.05 * tone) * dim + 0.002, 1);

                float t = i.on.x, h = i.on.y;
                // the face that looks into the throat takes more of the light than the back
                float side = i.face.w < 0 ? 1.0 : 0.62;
                // the air runs in along the blade, a facet lights as the last goes out
                float run = frac(t * 0.8 - WhyFlowCycles(0.16) + p * 0.37);
                float lit = reach ? smoothstep(0.55, 0.75, run) * (1.0 - smoothstep(0.75, 1.0, run)) * 0.22 * now.y : 0.0;
                float body = (reach ? 0.09 + 0.95 * tone : 0.06 + 0.55 * tone) * side * lerp(0.62, 1.05, h) * lerp(0.75, 1.05, smoothstep(0.0, 0.8, t));
                float edge = WhyFacetEdge(i.bary, i.turns, 1.5, 0.10);
                float3 c = WhyFacetLight(tier, body * (1.0 + 0.35 * now.z), edge * (reach ? 0.75 + 0.45 * now.z : 0.34 + 0.5 * now.z), lit);
                // the lip of the throat, the last cut of the blade: the narrower it stands, the brighter. What stays narrow keeps shining
                float lip = smoothstep(0.85, 0.89, t), narrow = smoothstep(0.15, 0.85, now.y);
                if (reach)
                {
                    c = lerp(c, LF_PALE * (0.30 + 0.85 * tone + 0.5 * edge), lip * narrow);
                    c += LF_PALE * smoothstep(0.45, 0.9, t) * narrow * 0.10 * h;
                }
                else c += LF_STEEL * lip * narrow * (0.12 + 0.25 * edge);
                return half4(c * dim, 1);
            }
            ENDHLSL
        }
    }
}
