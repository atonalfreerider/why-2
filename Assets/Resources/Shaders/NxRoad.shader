// The next year as roads of cut plates (NextYear): what is known closed, the year after loose, thin plates as far as eight of ten should fall,
// what came dropping into its place; the terraces under them, the head that looks along them, its mind and its beam. One look for all of
// it (WhyFacet.hlsl): a facet is one tier, pure; light on the few edges that are meant; light that runs from plate to plate.
Shader "Why/NxRoad"
{
    Properties
    {
        _Show ("How much of it is there", Float) = 1
        [HideInInspector] _Dst ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
        [HideInInspector] _Cull ("", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+100" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_Dst]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Show, _Dst, _ZWrite, _Cull;
            CBUFFER_END

            float4 _YearRoad[16]; // for each road: how far above its place what came still is, whether it is there, the flash, the forecast proven
            float4 _YearWave;     // the road that is looked at, how far along it the light has run (d), how strongly

            struct Attributes
            {
                float3 pos : POSITION;
                float4 corner : TEXCOORD0; // barycentric, what it is part of
                float4 turns : TEXCOORD1;  // lit sides, road
                float4 more : TEXCOORD2;   // chance, how far along the road (d), tier and light of the sides that only divide, brightness
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 look : TEXCOORD3; // tier, chance, quiet, kind
                nointerpolation float2 lit : TEXCOORD4;  // brightness, light that runs over it
                float fade : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // one facet lights as the last goes out
            float Runs(float phase)
            {
                float d = frac(phase);
                return smoothstep(0.0, 0.12, d) * exp(-d * 9.0);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int kind = (int)(v.corner.w + 0.5), road = (int)(v.turns.w + 0.5);
                float chance = v.more.x, along = v.more.y, tier = floor(v.more.z + 0.001), quiet = (v.more.z - tier) * 10.0, bright = v.more.w, lit = 0;
                float4 r = _YearRoad[road];
                float3 pos = v.pos;
                o.corner = v.corner.xyz;
                o.turns = v.turns.xyz;
                bool there = true;

                if (kind <= 4)
                {
                    // light runs along every road toward the year to come; along the one that is looked at a brighter one, once
                    lit = 0.22 * Runs(PnRun(0.22) - along * 0.035 - road * 0.381966);
                    if (abs(_YearWave.x - road) < 0.5)
                    {
                        float x = (along - _YearWave.y) / 1.9;
                        lit += _YearWave.z * (0.22 + 1.3 * exp(-x * x));
                        bright *= 1.0 + 0.18 * _YearWave.z;
                    }
                }

                if (kind == 2 || kind == 3)
                {
                    // what is not yet is never quite still
                    // (the plates of a range drift as one: apart, its pane would split)
                    pos.y += 0.012 * sin(6.2831853 * PnRun(0.16) + road * 2.4);
                    bright *= lerp(1.0, kind == 2 ? 0.22 : 0.55, r.w);
                    if (kind == 3) lit *= 0.4;
                }
                else if (kind == 4)
                {
                    there = r.y > 0.5;
                    pos.y += r.x;
                    lit += r.z * 2.4;
                }
                else if (kind == 5) lit = 0.18 * Runs(PnRun(0.09) - along * 0.02 - tier * 0.3 - chance * 0.2);
                else if (kind == 6) lit = 0.35 * Runs(PnRun(0.2) - chance);
                else if (kind == 7) lit = 1.6 * Runs(PnRun(0.3) - chance);

                o.look = float4(tier, chance, quiet, kind);
                o.lit = float2(bright, lit);
                o.fade = v.more.w;
                o.at = TransformObjectToWorld(pos);
                o.positionCS = there ? TransformWorldToHClip(o.at) : float4(2, 2, 2, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int kind = (int)(i.look.w + 0.5);
                float3 tier = PnTier(i.look.x), eye = _WorldSpaceCameraPos;
                if (kind == 8)
                {
                    // the beam: thin light, brightest at the eye and along its middle
                    float a = saturate(i.corner.x);
                    return half4(tier * (0.025 + 0.26 * a * a) * _Show, 0);
                }

                float3 n = WhyFacetNormal(i.at, eye);
                float tone = WhyFacetTone(n, i.at, eye, i.look.y, 0.55), edge = WhyFacetEdge(i.corner, i.turns, 1.15, i.look.z);
                if (kind == 6)
                {
                    // dark glass: the stone behind it shows
                    float3 c = WhyFacetLight(tier, 0.06 + 0.60 * tone, edge * 0.95, i.lit.y * 0.4);
                    return half4(c * _Show, 0.42 * _Show);
                }

                if (kind == 7) return half4(WhyFacetLight(tier, 0.30 + 1.3 * tone * (0.4 + 1.4 * i.look.y), edge, i.lit.y) * _Show, 1);
                // what came stays outlined, however dark it lies
                float3 c = WhyFacetLight(tier, (0.14 + tone) * i.lit.x, edge * (kind == 4 ? 1.0 : saturate(i.lit.x)), i.lit.y);
                return half4(c * _Show, 1);
            }
            ENDHLSL
        }
    }
}
