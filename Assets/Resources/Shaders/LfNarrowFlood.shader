// The flood round the inlet of "Narrow places" (NarrowLayer.cs): what everybody can make. Loose dark shards of the mind's blue drift in from all
// sides, slower and denser toward the ring, turn aside at the blades, pile up before them and slip through where it stands open. Every shard is
// worked out here from four chances and the flow clock: one draw call, nothing on the processor.
Shader "Why/LfNarrowFlood"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-70" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LfNarrowFlood"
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
                float3 pos : POSITION;      // of a shard: x across, y up, z along
                float4 luck : TEXCOORD0;    // where it comes from, when, how high, how large
                float3 bary : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 bary : TEXCOORD1;
                nointerpolation float4 face : TEXCOORD2;   // light of the whole, chance, how near the ring, clear of the line of time
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float angle = (v.luck.x * 2.0 - 1.0) * 3.14159265;

                // the slot it comes to
                int count = (int)(_NwRing.y + 0.5), k = 0;
                float off = 10.0;
                for (int i = 0; i < count; i++)
                {
                    float d = angle - _NwPlace[i].x;
                    d -= 6.2831853 * floor(d / 6.2831853 + 0.5);
                    if (abs(d) < abs(off)) { off = d; k = i; }
                }

                float4 place = _NwPlace[k], now = _NwNow[k];
                float open = place.z, chance = LfChance(v.luck.w * 17.0 + v.luck.y * 31.0);
                bool leaks = chance < lerp(0.035, 0.80, open * open);
                float rate = 1.0 / (17.0 + 11.0 * LfChance(v.luck.y * 7.3));
                float age = frac(WhyFlowCycles(rate) + v.luck.y);
                const float APPROACH = 0.58;
                float radius, q;
                if (age < APPROACH)
                {
                    q = age / APPROACH;
                    radius = 25.5 + 19.0 * pow(saturate(1.0 - q), 1.6);
                }
                else
                {
                    q = (age - APPROACH) / (1.0 - APPROACH);
                    if (leaks) radius = lerp(25.5, 8.0, q);
                    else
                    {
                        float stop = 19.5 + 8.0 * LfChance(v.luck.w * 5.1 + v.luck.x * 3.0);
                        radius = lerp(25.5, stop, smoothstep(0.0, 0.55, q)) + 0.18 * sin(q * 23.0 + v.luck.x * 40.0);
                    }
                }

                // it rushes in as the picture comes
                radius += (1.0 - _NwThere) * 16.0;

                // it turns aside at the blades: within their walls inside the ring, and against them before it
                float t = saturate((_NwRing.z - radius) / (_NwRing.z - _NwRing.w));
                // (the face that looks into the throat stands a little before the wall: a shard keeps its own breadth from it)
                float blade = LfWall(t, place.y);
                float wall = max(blade - _NwRing.x * (0.17 + 0.16 * LfChance(v.luck.x * 57.0)), blade * 0.35);
                float aside = clamp(off, -wall, wall);
                // what would end between two slots stays there, clear of the backs of their blades
                if (!leaks && radius > 23.0 && abs(off) > _NwRing.x * 0.8) aside = sign(off) * max(abs(off), blade + _NwRing.x * 0.12);
                float a = place.x + lerp(off, aside, smoothstep(31.0, 24.5, radius));

                float h = v.luck.z;
                float high = lerp(0.5 + h * h * 3.2, 0.8 + h * h * 9.0, smoothstep(25.0, 44.0, radius));
                float3 centre = LfPolar(radius, a, LF_GROUND + high);

                float there = smoothstep(0.0, 0.09, age) * (leaks ? smoothstep(8.0, 14.0, radius) : 1.0 - smoothstep(0.90, 1.0, age));
                if (place.w < 0.5 && radius < 16.0) there *= smoothstep(11.0, 16.0, radius);
                there *= smoothstep(0.0, 0.6, _NwThere);
                float size = (0.30 + 0.56 * v.luck.w * v.luck.w) * there;

                // it points the way it goes, and tumbles a little
                float3 along = -LfPolar(1.0, a, 0.0), across = float3(along.z, 0, -along.x), up = float3(0, 1, 0);
                float turn = 0.5 * sin(WHY_TWO_PI * WhyFlowCycles(0.07) + v.luck.x * 31.0) + (v.luck.z - 0.5) * 0.9;
                float c = cos(turn), s = sin(turn);
                float3 x = across * c + up * s, y = up * c - across * s;
                float3 w = centre + (x * v.pos.x + y * v.pos.y + along * v.pos.z) * size;
                o.at = TransformObjectToWorld(w);
                o.positionCS = TransformWorldToHClip(o.at);
                if (there <= 0.02) o.positionCS = float4(0, 0, -10, 1);
                o.bary = v.bary;
                o.face = float4(now.x, LfChance(v.luck.x * 13.0 + v.luck.z), smoothstep(36.0, 24.0, radius), LfAbove(TransformWorldToHClip(TransformObjectToWorld(centre))));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, i.face.y, 0.8);
                float edge = WhyFacetEdge(i.bary, float3(1, 1, 1), 0.9, 0);
                float3 c = LF_MIND * (0.022 + 0.17 * tone + 0.05 * edge) * lerp(0.55, 1.15, i.face.z);
                clip(i.face.w - 0.02);
                return half4(c * i.face.x * i.face.w + 0.002, 1);
            }
            ENDHLSL
        }
    }
}
