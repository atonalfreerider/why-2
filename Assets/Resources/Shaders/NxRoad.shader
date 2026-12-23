// "Next year" (NextYear): fifteen lanes on one flat picture that faces the viewer. Roads of cut plates of what is known, the blade past which
// everything is guessed, three loose runs to a gate, the gate and what flies into it; the head of "Why" that looks along them, its mind and
// its beam. One look for all of it (WhyFacet.hlsl): a facet is one tier, pure; light on the few edges that are meant; light that runs from
// plate to plate.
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

            float4 _YearRoad[16]; // for each lane: the flash as what came lands in its gate
            float4 _YearWave;     // the lane that is looked at, how far across the light has run, how strongly
            float _YearPx;        // one pixel of the first view, in the world

            struct Attributes
            {
                float3 pos : POSITION;
                float4 corner : TEXCOORD0; // barycentric, what it is part of
                float4 turns : TEXCOORD1;  // lit sides, lane
                float4 more : TEXCOORD2;   // chance, how far across (its own x), tier and light of the sides that only divide, brightness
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
                float3 pos = v.pos;
                o.corner = v.corner.xyz;
                o.turns = v.turns.xyz;

                // the lane that is looked at: a light runs across it, road, runs and gate, and what it has passed stays brighter
                bool looked = road < 15 && abs(_YearWave.x - road) < 0.5;
                float wave = 0, passed = 0;
                if (looked)
                {
                    float x = (along - _YearWave.y) / 0.45;
                    wave = _YearWave.z * exp(-x * x);
                    passed = _YearWave.z * smoothstep(-0.2, 0.2, _YearWave.y - along);
                }

                if (kind == 1 || kind == 3)
                {
                    lit = 0.22 * Runs(PnRun(0.22) - along * 0.09 - road * 0.381966) + 1.2 * wave;
                    if (looked) bright *= 1.0 + 0.20 * _YearWave.z;
                }
                else if (kind == 9 || kind == 11)
                {
                    // the gate is what is looked at: it lights as the light arrives
                    lit = 0.9 * wave;
                    bright *= 1.0 + 0.75 * passed;
                }
                else if (kind == 2)
                {
                    // what is not yet is never quite still
                    pos.y += 1.3 * _YearPx * sin(6.2831853 * PnRun(0.22) + chance * 6.2831853);
                    lit = 0.35 * Runs(PnRun(0.19) - chance);
                }
                else if (kind == 4) lit = 2.2 * _YearRoad[road].x;
                else if (kind == 6) lit = 0.35 * Runs(PnRun(0.2) - chance);
                else if (kind == 7) lit = 1.6 * Runs(PnRun(0.3) - chance);
                else if (kind == 10) lit = 0.45 * Runs(PnRun(0.12) + v.pos.y * 0.11);

                o.look = float4(tier, chance, quiet, kind);
                o.lit = float2(bright, lit);
                o.at = TransformObjectToWorld(pos);
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int kind = (int)(i.look.w + 0.5);
                int which = (int)(i.look.x + 0.5);
                // the blade belongs to no tier: it has the pale light of the curtain of the other tabs
                float3 tier = which == 3 ? float3(0.62, 0.72, 0.88) : PnTier(i.look.x), eye = _WorldSpaceCameraPos;
                if (kind == 8)
                {
                    // the beam: thin light, brightest at the eye and along its middle
                    float a = saturate(i.corner.x);
                    return half4(tier * (0.025 + 0.26 * a * a) * _Show, 0);
                }

                float3 n = WhyFacetNormal(i.at, eye);
                float tone = WhyFacetTone(n, i.at, eye, i.look.y, kind == 9 || kind == 10 ? 0.35 : 0.5), edge = WhyFacetEdge(i.corner, i.turns, kind == 6 ? 1.7 : 1.15, i.look.z);
                if (kind == 6)
                {
                    // the far side of the skull first, faintly: the near panes let it through
                    if (_Cull > 0.5 && _Cull < 1.5) return half4(tier * (0.012 + 0.03 * tone + 0.14 * edge) * _Show, 0);
                    // dark glass: the stone behind it shows
                    // the outline is what says head: brow, nose, lips and chin
                    float3 g = WhyFacetLight(tier, 0.10 + 0.75 * tone, edge * 1.6, i.lit.y * 0.4) + float3(0.16, 0.30, 0.55) * edge * edge;
                    return half4(g * _Show, 0.58 * _Show);
                }

                float3 c;
                if (kind == 7) c = WhyFacetLight(tier, 0.30 + 1.3 * tone * (0.4 + 1.4 * i.look.y), 0.3 * edge, i.lit.y); // a stone, not a net of its edges
                else if (kind == 5) c = tier * (0.08 + 0.34 * tone) * i.lit.x; // missed: dark in its own colour (its white edge is drawn round it)
                else if (kind == 9 || kind == 11) c = which == 3 ? float3(0.78, 0.80, 0.85) * i.lit.x : tier * i.lit.x * (0.30 + 1.0 * tone + 0.9 * i.lit.y) + 0.06 * edge * i.lit.x;
                else if (kind == 10) c = tier * i.lit.x * (0.10 + 0.85 * tone + 0.5 * i.lit.y) + tier * edge * 0.18;
                else if (kind == 2) c = WhyFacetLight(tier, (0.45 + 0.8 * tone) * i.lit.x, edge, i.lit.y); // what is guessed floats: light of its own
                else c = WhyFacetLight(tier, (0.16 + tone) * i.lit.x, edge * saturate(i.lit.x), i.lit.y);
                return half4(c * _Show, 1);
            }
            ENDHLSL
        }
    }
}
