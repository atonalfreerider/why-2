// The work that is not drawn (ChainWoodland.cs): a wood in the dusk behind the Tree. Dark cut crowns on dark stems, flat faces of steel
// grey with only a trace of the three tiers, a soft light on the outline where a crown turns away, and nothing on it brighter than a
// quarter of the Tree. It sinks into the dark towards the sides of the picture and at its feet, and farther back it is darker. A slow
// light goes from face to face, so that it is never quite still.
Shader "Why/ChWoodland"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+30" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChWoodland"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"

            float4 _WdAt[16];   // the middle of each crown, half its breadth
            float4 _WdUp[16];   // half its height, half the breadth of its stem at the ground, how far the stem has grown, how far the crown has opened
            float4 _WdBase[16]; // where its stem stands; how far behind the Tree it is
            float4 _WdShow;     // how bright the wood is, the height of the ground

            struct Attributes
            {
                float3 at : POSITION;       // a crown: a place in it, within 1 of its middle. A stem: round it, and which place of its way (0 to 3)
                float4 of : TEXCOORD0;      // which crown, 0 a crown or 1 a stem, a chance of the face, its corner
                float4 side0 : TEXCOORD1;   // a crown: where the face beyond the side opposite each corner looks; .w of the first: its tier.
                float4 side1 : TEXCOORD2;   // A stem: the middle of the lobe it goes into, its tier
                float4 side2 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 bary : TEXCOORD1;
                float fade : TEXCOORD2;
                nointerpolation float3 turns : TEXCOORD3;
                nointerpolation float4 face : TEXCOORD4;    // its tier, its chance, the light that runs over it, 1: a stem
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // a place on the way of a stem, 0 at the ground to 3 in the lobe
            float3 Way(float3 foot, float3 knee, float3 fork, float3 tip, float s)
            {
                return s < 1 ? lerp(foot, knee, s) : s < 2 ? lerp(knee, fork, s - 1) : lerp(fork, tip, s - 2);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int c = (int)(v.of.x + 0.5), corner = (int)(v.of.w + 0.5);
                bool stem = v.of.y > 0.5;
                float4 a = _WdAt[c], u = _WdUp[c], base = _WdBase[c];
                if (_WdShow.x <= 0.004) return o;
                float3 room = float3(a.w, u.x, a.w) * max(u.w, 1e-3), at;
                o.bary = float3(corner == 0, corner == 1, corner == 2);
                if (!stem)
                {
                    if (u.w <= 0.02) return o;
                    at = a.xyz + v.at * room;
                    float3 eye = TransformWorldToObject(_WorldSpaceCameraPos) - at;
                    // the outline is where the face beyond a side looks away
                    float3 turns = float3(dot(v.side0.xyz / room, eye), dot(v.side1.xyz / room, eye), dot(v.side2.xyz / room, eye));
                    o.turns = turns <= 0 ? 1.0 : 0.10;
                }
                else
                {
                    if (u.z <= 0.01) return o;
                    float key = frac(c * 0.618);
                    float3 foot = base.xyz, middle = a.xyz;
                    float3 fork = lerp(foot, middle, 0.66);
                    fork.y = min(fork.y, middle.y - 1.25 * u.x);
                    fork.x += (key - 0.5) * 0.35 * a.w;
                    float3 knee = lerp(foot, fork, 0.38 + 0.30 * frac(key * 3.1));
                    knee.x += (frac(key * 7.3) - 0.5) * 0.9 * a.w;
                    float3 tip = middle + v.side0.xyz * float3(a.w, u.x, a.w) * u.w - float3(0, 0.12 * u.x, 0);
                    // it grows from the ground up
                    float grown = u.z * 3.0, s = min(v.at.y, grown);
                    float3 p = Way(foot, knee, fork, tip, s), dir = normalize(Way(foot, knee, fork, tip, min(floor(min(v.at.y, 2.999)) + 1, 3)) - Way(foot, knee, fork, tip, floor(min(v.at.y, 2.999))) + float3(0, 1e-4, 0));
                    float3 side = normalize(cross(dir, float3(0, 0, 1))), back = cross(side, dir);
                    at = p + (side * v.at.x + back * v.at.z) * u.y;
                    // only the long edges show
                    o.turns = corner == 0 ? float3(0.0, 0.35, 0.0) : float3(0.35, 0.0, 0.0);
                }

                o.positionCS = TransformObjectToHClip(at);
                o.world = TransformObjectToWorld(at);
                float own = v.of.z;
                // it sinks into the dark towards the sides and at its feet; farther back it is darker
                float aside = abs(o.positionCS.x / max(o.positionCS.w, 1e-3));
                float fade = (1 - 0.82 * smoothstep(0.55, 1.02, aside)) * (1 - 0.07 * max(0, base.w - 3.5));
                if (stem) fade *= smoothstep(_WdShow.y - 0.35, _WdShow.y + 0.8, at.y);
                o.fade = fade * _WdShow.x * _ChShow.x * (1 - _ChAway);
                // a light that goes through it from one face to the next: each lights as the last goes out
                float way = frac((at.x * 0.9 + at.y * 0.4 - _ChShow.w * 0.9 + own * 1.4) / 14);
                o.face = float4(stem ? v.side0.w : v.side0.w, own, smoothstep(0.00, 0.07, way) * (1 - smoothstep(0.07, 0.22, way)), stem ? 1 : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 normal = WhyFacetNormal(i.world, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(normal, i.world, _WorldSpaceCameraPos, i.face.y, 0.7);
                float edge = WhyFacetEdge(i.bary, i.turns, 0.9, 0.0);
                int tier = (int)(i.face.x + 0.5);
                float3 colour = lerp(float3(0.34, 0.41, 0.54), tier == 0 ? float3(0.75, 0.20, 0.16) : tier == 1 ? float3(0.18, 0.62, 0.30) : float3(0.22, 0.38, 0.90), 0.26);
                float strength = 0.018 + 0.058 * tone + 0.014 * i.face.z + 0.085 * edge;
                if (i.face.w > 0.5) strength *= 0.85;
                return half4(ChInk(colour * strength * i.fade) + 0.0012 * i.fade, 1);
            }
            ENDHLSL
        }
    }
}
