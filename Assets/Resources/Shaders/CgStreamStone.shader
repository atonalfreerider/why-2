// The stones of the streams (CauseGraph/CgStreams.cs): the gorge of cut shards about the narrow place (dark, edged with light, its walls gold where
// there is room to stand, broken where a giant may give the good away), small grey stones for those who sell, gold plates for the rings of the
// proposals. Every corner is given in the frame of its stream: along it, across it, in depth. Light as in CgStone.shader.
Shader "Why/CgStreamStone"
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
            #include "CgStreamCommon.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;       // from the middle of the stone, in the frame of the stream, units
                float3 normal : NORMAL;
                float4 corner : TEXCOORD0;   // barycentric, what it is (0 wall, 1 seller, 2 ring, 3 splinter)
                float4 beyondA : TEXCOORD1;  // the normal of the facet beyond the side opposite to corner x; a chance of the facet's own
                float3 beyondB : TEXCOORD2;
                float3 beyondC : TEXCOORD3;
                float4 of : TEXCOORD4;       // the body it stands at, its good, the body's whole radius, the side of the stream (-1, 1)
                float4 middle : TEXCOORD5;   // its middle in the frame of the stream; how broken
                float4 look : TEXCOORD6;     // how much gold, how bright, how much it is a wall of the narrow place
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float4 outline : TEXCOORD2;
                nointerpolation float4 look : TEXCOORD3;   // what it is, how much it shows, gold, wall
                nointerpolation float3 more : TEXCOORD4;   // light on its body, how bright, broken
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 along, across;
            float side;

            float3 World(float3 v) { return along * v.x + across * (v.y * side) + float3(0, 0, v.z); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int body = (int)(v.of.x + 0.5), good = (int)(v.of.y + 0.5), kind = (int)(v.corner.w + 0.5);
                float grown = CgsGrown(body, v.of.z), from = kind == 1 ? 0.75 : kind == 2 ? 0.6 : 0.30;
                float size = smoothstep(from, from + 0.25, grown);
                if (size <= 0.001) { o.positionCS = float4(0, 0, 0, 0); return o; }
                float shows = min(CgsShown(body), CgsShown(good));   // a ring goes dark with its stream
                // what steps back behind a chosen one is not drawn at all: dark chips before the bright stream look like holes. Under the pointer all
                // keep their size (their light there is 0.42). What was taken away stays as dark rock and falls.
                float gone = CgsGone(good), back = smoothstep(0.17, 0.40, min(CgRow(body, 2).x, CgRow(good, 2).x));
                size *= lerp(back, 0.6, saturate(gone * 2.0));
                shows *= 1.0 - 0.8 * gone;
                if (size <= 0.001) { o.positionCS = float4(0, 0, 0, 0); return o; }

                float3 g = CgRow(good, 0).xyz, base = CgRow(body, 0).xyz;
                CgsWay(g, along, across);
                side = v.of.w;
                float3 middle = v.middle.xyz;
                // upright the streams stand close: there the rocks and sellers are cut smaller, until their throat is looked at or pointed at
                float cut = kind != 2 && _ScreenParams.x < _ScreenParams.y ? lerp(0.6, 1.0, saturate(CgRow(good, 1).w * 2.5)) : 1.0;
                size *= cut;
                if (kind == 0 || kind == 3) middle *= cut;
                float chance = frac(v.middle.x * 37.1 + v.middle.y * 91.7 + v.middle.z * 53.3), broken = v.middle.w;
                if (kind == 0) middle += broken * 0.018 * float3(sin(WHY_TWO_PI * (WhyFlowCycles(0.05) + chance)), sin(WHY_TWO_PI * (WhyFlowCycles(0.07) + chance * 3.0)), 0);
                if (kind == 3)
                {
                    // a shard that has come loose: out it drifts, smaller and smaller, and another comes
                    float far = frac(WhyFlowCycles(0.045) + chance);
                    middle += float3(0.20 * (chance - 0.5), 0.34, 0) * far;
                    size *= saturate(far * 6.0) * (1.0 - far * 0.7);
                }

                float3 w = base + World(middle + v.pos * size) * CG_UNIT;
                // the walls stand as far apart as the throat is broad
                if (kind == 0 || kind == 3) w += across * (side * v.of.z);
                float3 eye = normalize(_WorldSpaceCameraPos - w), view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.positionCS = TransformWorldToHClip(w);
                o.corner = v.corner.xyz;
                float front = dot(World(v.normal), eye) > 0 ? 1 : 0;
                o.outline = float4(
                    front * smoothstep(0.10, -0.03, dot(World(v.beyondA.xyz), eye)),
                    front * smoothstep(0.10, -0.03, dot(World(v.beyondB), eye)),
                    front * smoothstep(0.10, -0.03, dot(World(v.beyondC), eye)), v.beyondA.w);
                o.look = float4(kind, shows * CgNear(o.positionCS.w), v.look.x, v.look.z);
                o.more = float3(CgRow(body, 1).w, v.look.y, broken);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.outline.w, 0.55), lit = i.more.x, gold = i.look.z, wall = i.look.w;
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float3 away = i.corner / max(fwidth(i.corner), 1e-6) / one, near3 = exp(-away * away / 1.5) * saturate(i.outline.xyz * 1.3);
                float rim = max(near3.x, max(near3.y, near3.z)), edge = max(WhyFacetEdge(i.corner, i.outline.xyz, 1.2, 0.20), rim);
                const float3 steel = float3(0.20, 0.25, 0.36), pale = float3(0.52, 0.60, 0.78), wealth = float3(1.0, 0.60, 0.13);
                int kind = (int)(i.look.x + 0.5);
                float face = 0.07 + 1.2 * tone;
                float3 c;
                if (kind == 2)
                {
                    float b = i.more.y * (1.0 + 0.7 * lit);
                    c = wealth * (0.22 + 0.75 * face + 1.1 * edge) * b + 0.08 * edge * b;
                }
                else if (kind == 1)
                {
                    c = float3(0.42, 0.45, 0.52) * (0.85 * face + 0.7 * edge) * (1.0 + 0.8 * lit);
                }
                else
                {
                    // the rock is dark steel; where one can keep something its walls and rims are gold
                    c = steel * face * 0.55 + lerp(pale, wealth * 1.9, gold) * edge * (0.42 + 0.55 * gold * wall);
                    c += wealth * gold * wall * (0.45 + 1.25 * tone);
                    c += wealth * gold * gold * 0.16 * face;
                    c *= 1.0 + 0.9 * lit;
                }

                return half4(c * i.look.y, 1);
            }
            ENDHLSL
        }
    }
}
