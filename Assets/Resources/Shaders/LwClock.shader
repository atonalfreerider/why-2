// "Old clocks" (Laws/Clocks): cut plates and planks on one flat picture that faces the viewer. One look for all of it (WhyFacet.hlsl): a facet
// is one tier, pure, or steel (the clock, the simple guess) or white (what was measured). What moves is told in the vertices: plates fall onto
// what came, planks grow with time, what may come is loose and darkens where it went astray. Nothing is built again while it runs.
Shader "Why/LwClock"
{
    Properties
    {
        _Show ("How much of it is there", Float) = 1
        _T ("The clock of the picture", Float) = 0
        _Hot ("What the pointer is on", Float) = -1
        _Unit ("One canvas unit on the stage", Float) = 0.006
        _Others ("The light the others keep while the pointer is on one", Float) = 0.62
    }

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
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            // all of it for each material: the overview and one clock are drawn in the flight together, each on a clock of its own
            CBUFFER_START(UnityPerMaterial)
                float _Show;
                float _T;       // the clock of the picture, seconds
                float _Hot;     // what the pointer is on (-1 nothing)
                float _Unit;    // one canvas unit on the stage
                float _Others;  // the light the others keep while the pointer is on one
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 corner : TEXCOORD0; // barycentric, how it moves
                float4 turns : TEXCOORD1;  // lit sides, tier
                float4 more : TEXCOORD2;   // chance, when it begins, when it darkens, brightness
                float4 from : TEXCOORD3;   // where it comes from (against where it ends), how much farther it drifts, id
                float4 other : TEXCOORD4;  // seconds it takes, white edge, not there before, a chance of its whole piece
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 look : TEXCOORD3; // tier, chance, white edge, brightness
                nointerpolation float2 lit : TEXCOORD4;  // light that runs over it, dark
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
                int move = (int)(v.corner.w + 0.5);
                float chance = v.more.x, begins = v.more.y, lasts = max(v.other.x, 0.001), bright = v.more.w, lit = 0, dark = 0;
                float3 pos = v.pos, comes = float3(v.from.xy, 0);
                float since = _T - begins, e = saturate(since / lasts);
                bool gone = false;
                if (move == 1) // grows out of its start
                {
                    gone = since < 0;
                    float s = e * e * (3 - 2 * e);
                    pos += comes * (1 - s);
                    lit = 0.9 * exp(-max(0, since - lasts) * 3.5) * step(0, since) + 0.20 * Runs(PnRun(0.20) - v.pos.x * 0.16);
                }
                else if (move == 2) // loose
                {
                    gone = since < 0;
                    float s = e * e * (3 - 2 * e);
                    pos += comes * (1 - s);
                    pos.y += 1.6 * (1 + v.from.z) * _Unit * sin(6.2831853 * (PnRun(0.16) + v.other.w));
                    pos.x += 0.8 * (1 + v.from.z) * _Unit * sin(6.2831853 * (PnRun(0.11) + v.other.w * 3.7));
                    lit = 0.35 * Runs(PnRun(0.17) - v.pos.x * 0.2);
                }
                else if (move == 3) lit = 0.75 * Runs(PnRun(0.14) + v.pos.y * 0.23 + v.pos.x * 0.031); // glints
                else if (move == 4) // falls into its place
                {
                    // faster and faster, and a small bounce where it lands
                    float fall = e * e;
                    gone = v.other.z > 0.5 && since < 0;
                    pos += comes * (1 - fall);
                    float after = since - lasts;
                    if (after > 0) pos.y += 7.0 * _Unit * abs(sin(after * 13.0)) * exp(-after * 6.0);
                    lit = (after > 0 ? 1.1 * exp(-after * 3.0) : 0) + 0.18 * Runs(PnRun(0.10) - chance * 0.3 - v.from.w * 0.07);
                }
                else if (move == 5)
                {
                    gone = since < 0;
                    lit = 0.6 * exp(-max(0, since) * 3.0) + 0.14 * Runs(PnRun(0.13) - chance);
                }
                else if (move == 6) // falls away
                {
                    float fall = e * e;
                    pos += comes * fall;
                    dark = e;
                    if (since < 0) pos.y += 1.2 * _Unit * sin(6.2831853 * (PnRun(0.16) + v.other.w));
                }
                else lit = 0.14 * Runs(PnRun(0.09) - chance);

                if (move == 2) dark = saturate((_T - v.more.z) / 0.5);
                if (_Hot > -0.5 && v.from.w > -0.5)
                {
                    if (abs(v.from.w - _Hot) < 0.5) { lit += 1.0; dark = 0; bright *= 1.25; }
                    else bright *= _Others;
                }
                // one that comes with its own: there only while the pointer is on that
                else if (v.from.w < -999.5) gone = abs(-1000 - v.from.w - _Hot) > 0.5;
                // one that is there only with its own: gone while the pointer is on another
                else if (_Hot > -0.5 && v.from.w < -1.5 && abs(-2 - v.from.w - _Hot) > 0.5) gone = true;

                o.corner = v.corner.xyz;
                o.turns = v.turns.xyz;
                o.look = float4(v.turns.w, chance, v.other.y, bright);
                o.lit = float2(lit, dark);
                o.at = TransformObjectToWorld(pos);
                o.positionCS = gone ? float4(0, 0, 0, 0) : TransformWorldToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int which = (int)(i.look.x + 0.5);
                // steel is grey blue (states, frames, the clock), white only what was measured
                float3 tier = which == 3 ? float3(0.30, 0.38, 0.55) : which == 4 ? float3(0.66, 0.70, 0.78) : PnTier(i.look.x);
                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                float tone = WhyFacetTone(n, i.at, eye, i.look.y, 0.5), edge = WhyFacetEdge(i.corner, i.turns, 1.1, 0.03);
                float bright = i.look.w * (1.0 - 0.68 * i.lit.y);
                float3 c = WhyFacetLight(tier, (0.30 + tone) * bright, edge * saturate(bright), i.lit.x * saturate(bright));
                // what was measured wears a white rim
                c = lerp(c, float3(0.92, 0.94, 0.98) * saturate(bright + 0.1), saturate(edge * i.look.z));
                return half4(c * _Show, 1);
            }
            ENDHLSL
        }
    }
}
