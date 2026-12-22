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
            float4 _WdShow;     // how bright the wood is; 1: the screen is upright
            float _WdFork[16];  // where the stem forks, as a part of the way from the ground to the middle of the crown

            struct Attributes
            {
                float3 at : POSITION;       // a crown: a place in it, within 1 of its middle. A stem: round it, and which place of its way (0 to 2)
                float4 of : TEXCOORD0;      // which crown, 0 a crown or 1 a stem, a chance of the face, its corner
                float4 side0 : TEXCOORD1;   // a crown: where the face beyond the side opposite each corner looks; .w of the first: its tier.
                float4 side1 : TEXCOORD2;   // A stem: where in the crown its limb ends, its tier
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
                float3 place : TEXCOORD5;                   // where it is in the stage, to hide what stands below the ground
                UNITY_VERTEX_OUTPUT_STEREO
            };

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
                    float3 foot = base.xyz, middle = a.xyz;
                    float3 fork = lerp(foot, middle, _WdFork[c]);
                    fork.y = min(fork.y, middle.y - 1.15 * u.x);
                    // the limbs end inside the crown, and open with it
                    float3 tip = lerp(fork, middle + float3(v.side0.x * a.w, v.side0.y * u.x, 0), saturate(2.5 * u.w));
                    // it grows from the ground up
                    float grown = u.z * 2.0, s = min(v.at.y, grown);
                    float3 p = s < 1 ? lerp(foot, fork, s) : lerp(fork, tip, s - 1);
                    float3 dir = normalize((v.at.y < 1.5 && s <= 1 ? fork - foot : tip - fork) + float3(0, 1e-4, 0));
                    float3 side = normalize(cross(dir, float3(0, 0, 1))), back = cross(side, dir);
                    at = p + (side * v.at.x + back * v.at.z) * u.y;
                    // only the long edges show
                    o.turns = corner == 0 ? float3(0.0, 0.45, 0.0) : float3(0.45, 0.0, 0.0);
                }

                o.positionCS = TransformObjectToHClip(at);
                o.world = TransformObjectToWorld(at);
                float own = v.of.z;
                // it sinks into the dark towards the sides and at its feet; farther back it is darker
                float aside = abs(o.positionCS.x / max(o.positionCS.w, 1e-3));
                float fade = (1 - 0.82 * smoothstep(0.55, 1.02, aside)) * (1 - 0.07 * max(0, base.w - 3.5));
                // feet are lost in the dusk; more so upright, where many side by side would be a row of poles
                float feet = _WdShow.y > 0.5 ? 0.15 : 0.55;
                if (stem) fade *= feet + (1 - feet) * smoothstep(_ChLeaf.x + 0.1, _ChLeaf.x + 2.4, at.y);
                o.place = at;
                o.fade = fade * _WdShow.x * _ChShow.x * (1 - _ChAway);
                // a light that goes through it from one face to the next: each lights as the last goes out
                float way = frac((at.x * 0.9 + at.y * 0.4 - _ChShow.w * 0.9 + own * 1.4) / 14);
                o.face = float4(v.side0.w, own, smoothstep(0.00, 0.07, way) * (1 - smoothstep(0.07, 0.22, way)), stem ? 1 : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // the ground hides the feet: what the eye would see below the ground line of the Tree is not there
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float ahead = i.place.z - eye.z;
                if (ahead > 0.01 && eye.z < 0) clip(eye.y - (i.place.y - eye.y) * eye.z / ahead - _ChLeaf.x + 0.015);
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
