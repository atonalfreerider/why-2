// What somebody owns (PersonWheel.cs): a ring of blades cut from facets, round their river like the wheel of a turbine. Each facet wholly one
// tier, light on the edges where it turns, a light that runs from blade to blade; where a blade has caught a strand it shines gold. Where the
// parts in a hundred are said it is a round cut into a hundred: theirs one gold slice, pulled out, the others one dark steel blue with fine
// edges, and nothing runs round it.
Shader "Why/PnRing"
{
    Properties
    {
        _At ("Its middle, metres; its radius", Vector) = (0, 0.7, 1.4, 0.4)
        _Look ("How much of it is there, turns in a second; the round of a hundred: parts that are theirs, how far they are pulled out", Vector) = (1, 0.035, 0, 0)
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
                float4 flat_ : TEXCOORD5;    // the round of a hundred: the place in its own plane before the slice was pulled, what it is part of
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
                o.flat_ = v.corner;
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            // the round of a hundred: a face, a rim and the walls of the cut. Lines are drawn by the angle, fine, and give out toward the middle
            float3 Cake(float4 p, bool theirs)
            {
                int what = (int)(p.w + 0.5);
                float r = length(p.xy), part = 6.2831853 / 100;
                float a = atan2(p.x, p.y) + 0.5 * _Look.z * part;
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                // the angle jumps at the back of the round: its breadth on the screen is taken from the place, not from the angle
                float unit = max(length(float2(length(ddx(p.xy)), length(ddy(p.xy)))) * 0.7071, 1e-6) * one;
                float f = frac(a / part), off = min(f, 1 - f) * part * r / unit;
                float cut = exp(-off * off / 0.34) * smoothstep(0.08, 0.90, r);
                float rim = exp(-pow((1 - r) / unit / 1.3, 2));
                float3 steel = float3(0.016, 0.032, 0.076), fine = float3(0.050, 0.100, 0.220), gold = float3(0.98, 0.55, 0.055);
                float3 c = theirs ? gold : steel;
                if (what == 0)
                {
                    // the eight are one slice: the cuts between them only so that they can be counted; its outline bright all round
                    c = theirs ? lerp(c, gold * 0.50, cut * step(0.5, min(a / part, 8))) : lerp(c, fine, cut);
                    float side = theirs ? exp(-pow(min(a, _Look.z * part - a) * r / unit / 1.3, 2)) : 0;
                    c = lerp(c, theirs ? float3(1.0, 0.82, 0.34) : fine * 1.5, max(rim, side));
                }
                else if (what == 1)
                {
                    // the rim of the cake: darker than its face, so that it has a thickness
                    c *= theirs ? 0.42 : 0.55;
                    c = lerp(c, theirs ? gold * 0.20 : fine * 0.55, exp(-off * off / 0.34) * 0.8);
                }
                else c = theirs ? gold * 0.24 : steel * 1.9;
                return c;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.own.w > 1.5) return half4(Cake(i.flat_, i.own.w > 2.5) * _PnShow.x, 1);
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

                float3 c = WhyFacetLight(tier, 0.12 + tone * 0.90, edge * 0.55, lit * 0.8);
                if (i.own.w < 0) c *= 0.7;
                c = lerp(c, PN_GOLD * (0.20 + 0.75 * tone + 0.35 * edge), saturate(gold * 1.15));
                return half4(c * _PnShow.x, 1);
            }
            ENDHLSL
        }
    }
}
