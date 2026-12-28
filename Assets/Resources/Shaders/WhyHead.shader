// Heads (Heads/Head.cs, shapes from Data/frontier/heads.json): a face, solid and dark, with light on its hard sides and where it turns away;
// a vault of glass one can see into from every side; eyes, two small stones with the light of the mind, never white; and in the vault the mind, a
// stone of shards that light one after another, the brightest thing in a head. Light as in WhyFacet.hlsl, taken as the eye sees it, so that the lamp
// stays at the upper left wherever the camera looks from.
Shader "Why/Head"
{
    Properties
    {
        [HideInInspector] _Part ("0 face, neck, ears and eyes; 1 the glass of the vault; 2 the mind", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhyHead"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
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
            #include "WhyHeadLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Part, _ZWrite;
            CBUFFER_END

            // of one head (Head.cs)
            float4 _HdTier;        // the tier's colour, a chance of the head's own
            float4 _HdLook;        // how much of it is there, the light of the face, of the mind, awake
            float4 _HdKept;        // what stays: its radius and that of its gold (parts of the mind's), how much it shines; the light that climbs
            float4 _HdGaze;        // where the pupils go, metres of the head; how much of the face is still living matter; how much smoother it is than a grown one (0 not)
            float _HdId;
            float4 _HdShards[28];  // colour of what passes through, how brightly

            // (the picture's curve of light draws strong colour toward white, so the mind's own colour has little red and green)
            #define HD_MIND float3(0.035, 0.24, 1.0)
            #define HD_PALE float3(0.50, 0.76, 1.0)
            #define HD_GOLD float3(1.0, 0.68, 0.22)

            struct Attributes
            {
                float3 pos : POSITION;      // metres of the head; of the mind, parts of its ellipsoid
                float3 normal : NORMAL;     // this facet's
                float4 corner : TEXCOORD0;  // barycentric, what it is
                float4 hard : TEXCOORD1;    // the hard sides (x opposite to corner x), the facet's own chance
                float3 beyondA : TEXCOORD2; // the normal of the facet beyond each side
                float3 beyondB : TEXCOORD3;
                float3 beyondC : TEXCOORD4;
                float4 about : TEXCOORD5;   // shard, wall of it, pupil; of the face and glass, how far from the mind among its facets
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                  // as the eye sees it: x right, y up, z away
                float3 corner : TEXCOORD1;
                float3 rest : TEXCOORD2;                // metres of the head
                nointerpolation float4 hard : TEXCOORD3;
                nointerpolation float4 outline : TEXCOORD4; // per side, whether it turns away; whether one sees its front
                nointerpolation float4 face : TEXCOORD5;    // kind, shard, wall, alpha
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Away(float3 n, float3 eye) { return smoothstep(0.10, -0.03, dot(normalize(TransformObjectToWorldNormal(n)), eye)); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float glow, others;
                WhyHighlight(_HdId, glow, others);
                float alpha = saturate(_HdLook.x * others);
                float3 pos = v.pos;
                if (v.about.z > 0.5) pos.xy += _HdGaze.xy;
                float3 w = TransformObjectToWorld(pos);
                float3 eye = normalize(_WorldSpaceCameraPos - w);
                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.positionCS = TransformWorldToHClip(w);
                o.corner = v.corner.xyz;
                o.rest = pos;
                o.hard = v.hard;
                o.outline = float4(Away(v.beyondA, eye), Away(v.beyondB, eye), Away(v.beyondC, eye),
                    dot(normalize(TransformObjectToWorldNormal(v.normal)), eye) > 0 ? 1 : 0);
                // of the mind the shard; of everything else how far it lies from the mind
                o.face = float4(v.corner.w, v.corner.w > 4.5 ? v.about.x : v.about.w, v.about.y, alpha);
                if (alpha <= 0.002) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int kind = (int)(i.face.x + 0.5);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float chance = i.hard.w, a = i.face.w, front = i.outline.w;
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), chance, 0.45);

                // sides: the hard ones make the face, those where it turns away make the outline, the rest only divide
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float3 away = i.corner / max(fwidth(i.corner), 1e-6) / one, near3 = exp(-away * away / 1.3);
                float3 outline = saturate(i.outline.xyz * front * 1.3), hard = i.hard.xyz * front;
                float smoother = _HdGaze.w;
                float3 turns = max(outline, hard * 0.75 * (1.0 - smoother));
                float edge = WhyFacetEdge(i.corner, turns, 1.15, 0.07);
                float3 kept = near3 * max(outline, hard * 0.50 * (1.0 - smoother));
                edge = max(edge, max(kept.x, max(kept.y, kept.z)));
                // a forebear's face: blue as far from the mind as the mind has grown, living matter beyond
                float3 tier = kind != 5 && i.face.y > 1.0 - _HdGaze.z ? HD_LIFE : _HdTier.rgb;

                // it breathes light
                float breath = 1.0 + 0.07 * sin(WHY_TWO_PI * (WhyFlowCycles(0.11) + _HdTier.w));
                float run = frac(WhyFlowCycles(0.13) - i.rest.y * 1.7 + _HdTier.w);
                float lit = smoothstep(0.0, 0.10, run) * (1.0 - smoothstep(0.10, 0.30, run)) * 0.45 * _HdKept.w;

                if (_Part > 1.5)
                {
                    // the mind: a stone, some shards deep and some clear; one after another lights
                    int shard = (int)(i.face.y + 0.5);
                    float wall = i.face.z;
                    float deep = frac(shard * 0.6180339 + 0.21), t = WhyFacetTone(n, i.at, float3(0, 0, 0), frac(chance * 7.3), 0.7);
                    // deep shards and clear ones, as in the stone of one person (PnMind.shader), and brighter: a few are nearly white with light
                    // a jewel, not a cap: most shards dark and deep, some full of the mind's colour, a few pale with light, side by side
                    float3 c = WhyFacetLight(lerp(HD_MIND, HD_PALE, smoothstep(0.66, 0.9, deep)), (0.25 + 1.7 * t) * (0.30 + 4.2 * deep * deep * deep), edge * 1.7, 0);
                    c += float3(0.30, 0.75, 1.0) * (0.35 + 0.9 * t) * smoothstep(0.78, 0.98, deep) + float3(0.0, 0.012, 0.07);
                    float awake = _HdLook.w;
                    float quiet = pow(saturate(sin(WHY_TWO_PI * (WhyFlowCycles(lerp(0.05, 0.16, awake)) + chance * 7.3 + _HdTier.w))), 10);
                    c = lerp(c * 0.45, c, awake) + HD_PALE * quiet * lerp(0.35, 0.85, awake);
                    if (wall > 0.5) c *= 0.22;

                    // what stays: everything within so far of the middle, seen from the eye
                    if (_HdKept.x > 0.001)
                    {
                        float3 from = TransformWorldToObject(_WorldSpaceCameraPos), way = normalize(-from);
                        float d = length(i.rest - way * dot(i.rest, way));
                        float stays = smoothstep(_HdKept.x + 0.05, _HdKept.x - 0.05, d) * _HdKept.z;
                        float rich = _HdKept.y > 0.001 ? smoothstep(_HdKept.y + 0.05, _HdKept.y - 0.05, d) : 0;
                        // saturated, and facet by facet unlike: washed out and even it reads as a pale cap, not a stone with light in it
                        float3 warm = lerp(HD_MIND + float3(0.0, 0.02, 0.03), HD_GOLD, rich) * (0.12 + 1.3 * chance * chance + 0.8 * t) * (wall > 0.5 ? 0.3 : 1);
                        c = lerp(c, warm + c * 0.2, stays);
                    }

                    // a few shards are nearly white with light, the jewel one sees from far
                    c += float3(0.38, 0.72, 0.9) * (0.35 + 0.65 * t) * smoothstep(0.80, 0.86, deep) * awake * (wall > 0.5 ? 0.15 : 1);

                    float4 s = _HdShards[shard];
                    c = lerp(c, s.rgb * (0.6 + 1.2 * t) + 0.08, s.w);
                    c *= _HdLook.z * breath;
                    return half4(c * a, a);
                }

                if (_Part > 0.5)
                {
                    // the glass of the vault: its near panes about a tenth, their edges lit; the far side faint behind the mind
                    // the vault is paler than the face: one sees into it
                    float3 pale = WhyHeadPale(tier);
                    if (front > 0.5)
                    {
                        float3 c = pale * (0.045 + 0.13 * tone) + pale * edge * (0.60 + 0.5 * lit);
                        return half4(c * _HdLook.y * breath * a, 0.10 * a);
                    }

                    float3 behind = tier * (0.02 + 0.08 * tone) + tier * edge * 0.12;
                    return half4(behind * _HdLook.y * a, 0);
                }

                if (front < 0.5)
                {
                    // seen from inside, through the vault: dark, so that the mind stands out
                    return half4(tier * (0.012 + 0.05 * tone) * a, a);
                }

                // the face; neck and ears quieter. It stays dark beside the mind
                float quietness = kind == 3 ? 0.78 : kind == 4 ? 0.7 : 1.0;
                // facets that look different ways must read as different: the dark ones darker, the lit ones clearly lit
                float side = lerp(WhyFacetTone(n, i.at, float3(0, 0, 0), chance, 0.7), 0.5, 0.6 * smoother);
                float3 col = WhyHeadFace(tier, (0.04 + 0.96 * side) * _HdLook.y * quietness, edge * _HdLook.y * quietness, lit) * breath;
                if (kind == 2)
                {
                    // the eyes: the light of the mind, pale on a blue face, never white; asleep the lids are closed over them, as the face
                    float3 open = HD_PALE * (0.45 + 0.8 * tone * tone + 0.35 * chance) * breath + HD_PALE * edge * 0.3;
                    col = lerp(col * 1.1, open, _HdLook.w);
                }

                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
