// The bodies of the graph of causes (CauseGraph/CgDraw.cs): cut stones, one draw for all. A corner knows only the number of its body; where that is,
// how large, its colour and its light stand in the table _CgNode. Light as in WhyFacet.hlsl, taken as the eye sees it, so that the lamp stays at the
// upper left while a hand turns the graph. A fear is a dark stone with a bright rim, a want a full one: hue only says what a thing is made of.
Shader "Why/CgStone"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+110" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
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
            #include "CgTable.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;       // from the middle of the stone, about 1 long
                float3 normal : NORMAL;
                float4 corner : TEXCOORD0;   // barycentric, the body's number
                float4 beyondA : TEXCOORD1;  // the normal of the facet beyond the side opposite to corner x; a chance of the facet's own
                float3 beyondB : TEXCOORD2;
                float3 beyondC : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float4 outline : TEXCOORD2; // per side whether it turns away; the facet's chance
                nointerpolation float4 colour : TEXCOORD3;  // the body's colour, its light
                nointerpolation float3 look : TEXCOORD4;    // how bright, how hollow, what else
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Turned(float3 p, float s, float c, float s2, float c2)
            {
                p = float3(c * p.x + s * p.z, p.y, c * p.z - s * p.x);
                return float3(p.x, c2 * p.y - s2 * p.z, s2 * p.y + c2 * p.z);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.corner.w + 0.5);
                float4 place = CgRow(i, 0), colour = CgRow(i, 1), look = CgRow(i, 2);
                if (place.w <= 1e-5) { o.positionCS = float4(0, 0, 0, 0); return o; }

                // each turns slowly about an axis of its own, so that its facets glint one after another
                float own = frac(i * 0.6180339887), s, c, s2, c2;
                sincos(WHY_TWO_PI * (WhyFlowCycles(0.006 + 0.012 * own) + own), s, c);
                sincos(1.1 * own - 0.4, s2, c2);
                float3 w = place.xyz + Turned(v.pos, s, c, s2, c2) * place.w, eye = normalize(_WorldSpaceCameraPos - w);
                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.positionCS = TransformWorldToHClip(w);
                o.corner = v.corner.xyz;
                float front = dot(Turned(v.normal, s, c, s2, c2), eye) > 0 ? 1 : 0;
                o.outline = float4(
                    front * smoothstep(0.10, -0.03, dot(Turned(v.beyondA.xyz, s, c, s2, c2), eye)),
                    front * smoothstep(0.10, -0.03, dot(Turned(v.beyondB, s, c, s2, c2), eye)),
                    front * smoothstep(0.10, -0.03, dot(Turned(v.beyondC, s, c, s2, c2), eye)), v.beyondA.w);
                o.colour = colour;
                o.look = float3(look.x * CgNear(o.positionCS.w), look.y, look.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.outline.w, 0.55), lit = i.colour.w, bright = i.look.x, hollow = i.look.y;
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float3 away = i.corner / max(fwidth(i.corner), 1e-6) / one, near3 = exp(-away * away / 1.5) * saturate(i.outline.xyz * 1.3);
                float rim = max(near3.x, max(near3.y, near3.z)), edge = max(WhyFacetEdge(i.corner, i.outline.xyz, 1.2, 0.20), rim);
                // a hollow one keeps its edges and loses its faces
                // hard light: a face turns bright or stays in the dark, and one that throws the lamp back into the eye flares
                float3 back = reflect(normalize(i.at), n);
                float flare = pow(saturate(dot(back, normalize(WHY_FACET_LAMP))), 14.0) * (1 - hollow);
                float face = lerp(0.055 + 1.75 * tone + 0.55 * flare, 0.025 + 0.10 * tone, hollow);
                float3 c = i.colour.rgb * (0.80 * face * (1.0 + 1.3 * lit) + edge * lerp(0.50, 1.15, hollow) * (0.8 + 0.9 * lit)) * bright;
                // the brightest edges of a lit one go to white, a little
                c += (0.05 * edge * (0.5 + 2.0 * lit) + 0.10 * flare) * bright + i.colour.rgb * rim * hollow * 0.4 * bright;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
