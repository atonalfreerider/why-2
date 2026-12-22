// What somebody owns (PersonWheel.cs): a ring of blades cut from facets, round their river like the wheel of a turbine. Each facet wholly one
// tier, light on the edges where it turns, a light that runs from blade to blade; where a blade has caught a strand it shines gold. In the
// ring of a hundred the blades that are theirs are gold, the others dim in the colour of what the firm is made of, and no light runs.
Shader "Why/PnRing"
{
    Properties
    {
        _At ("Its middle, metres; its radius", Vector) = (0, 0.7, 1.4, 0.4)
        _Look ("How much of it is there, turns in a second", Vector) = (1, 0.035, 0, 0)
        _Tiers ("Share of matter, of matter and life", Vector) = (0.33, 0.66, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+12" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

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
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _At, _Look, _Tiers;
            CBUFFER_END

            float4 _PnCatch[16]; // where a strand is caught, in radii from the middle; how much

            struct Attributes
            {
                float3 pos : POSITION;       // radii from the middle, z along the river
                float4 corner : TEXCOORD0;   // where in its facet; its place in the order of colours
                float4 turns : TEXCOORD1;    // which sides turn; where its blade is in the round (below 0: a rim)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;       // in the world
                float2 ring : TEXCOORD1;     // in radii, as it stands now
                float3 corner : TEXCOORD2;
                nointerpolation float4 own : TEXCOORD3; // which sides turn, blade
                nointerpolation float share : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float a = 6.2831853 * PnRun(_Look.y), c = cos(a), s = sin(a);
                float3 q = float3(v.pos.x * c + v.pos.y * s, -v.pos.x * s + v.pos.y * c, v.pos.z), p = _At.xyz + q * _At.w;
                o.at = TransformObjectToWorld(p);
                o.ring = q.xy;
                o.corner = v.corner.xyz;
                o.own = v.turns;
                o.share = v.corner.w;
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float chance = PnHash(float2(i.share * 97, i.own.w * 31 + 3));
                clip(_Look.x * 1.02 - 0.01 - chance);
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float3 tier = i.share < _Tiers.x ? PN_MATTER : i.share < _Tiers.y ? PN_LIFE : PN_MIND;
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, chance, 0.8), edge = WhyFacetEdge(i.corner, i.own.xyz, 1.3, 0.10);
                // light runs from blade to blade: one lights as the last goes out
                float run = i.own.w < 0 ? 0 : frac(i.own.w * 3 - PnRun(0.42)), lit = smoothstep(0, 0.25, run) * (1 - smoothstep(0.25, 0.75, run));
                float gold = 0;
                for (int k = 0; k < 16; k++)
                {
                    float2 d = i.ring - _PnCatch[k].xy;
                    gold = max(gold, _PnCatch[k].z * exp(-dot(d, d) / 0.045));
                }

                if (i.own.w > 1.5)
                {
                    // the slice that is theirs, and the rest of the hundred: quiet, so that the slice is seen first
                    float3 d = i.own.w > 2.5 ? PN_GOLD * (0.55 + 0.75 * tone + 0.55 * edge) : WhyFacetLight(tier, 0.20 + tone * 0.55, edge * 0.45, 0);
                    return half4(d * _PnShow.x, 1);
                }

                float3 c = WhyFacetLight(tier, 0.12 + tone * 0.90, edge * 0.55, lit * 0.8);
                if (i.own.w < 0) c *= 0.7;
                c = lerp(c, PN_GOLD * (0.20 + 0.75 * tone + 0.35 * edge), saturate(gold * 1.15));
                return half4(c * _PnShow.x, 1);
            }
            ENDHLSL
        }
    }
}
