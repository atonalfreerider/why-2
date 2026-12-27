// The ground of a law's stage: flat facets of life over facets of matter, as under the tree (Why/ChStrata) and under the look ahead
// (Why/ChFateGround). A wave runs through it, it breaks open, and it is left behind where the wood grows, as ChLaw.hlsl says.
Shader "Why/ChLawGround"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawGround"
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
            #include "ChLaw.hlsl"

            struct Attributes
            {
                float3 at : POSITION;   // where along the ground (-1 to 1), which row of corners (0 to 5), which facet
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 place : TEXCOORD0;
                nointerpolation float3 colour : TEXCOORD1;  // and in w below how much of it there is
                nointerpolation float there : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ClTime.y <= 0 || _ClEarth.z <= 0) return o;
                int facet = (int)v.at.z, row = (int)(frac(v.at.z) * 1000 + 0.5), corner = (int)(v.at.y + 0.5);
                float own = ChHash(float2(facet, 3.1)), jag = ChHash(float2(round(v.at.x * 977), v.at.y * 7 + 1.3)) - 0.5;
                // corners from the back of the green top (0) over its front edge (2) down to the foot of the red (5)
                float z[6] = { _ClEarth.y, 0.02, -0.24, -0.24, -0.24, -0.24 };
                float y[6] = { 0.0, 0.004, 0.0, -0.028, -0.085, -0.165 };
                float3 at = float3(v.at.x * _ClEarth.x, y[corner] + jag * (corner < 3 ? 0.012 : corner < 5 ? 0.016 : 0.045), z[corner]);
                float under = max(0, -at.y);
                if (_ClRift.y > 0)
                {
                    float off = at.x - _ClRift.x;
                    at.x += sign(off) * _ClRift.y * exp(-abs(off) / (3 * _ClRift.y));
                    at.y -= 0.5 * _ClRift.y * exp(-abs(off) / (0.8 * _ClRift.y)) * (corner > 2 ? 0.2 : 1);
                }
                at.y += ClGround(at.x).x * (corner > 2 ? exp(-under * 5) : 1) + _ClMoves.x;
                o.place = at;
                o.positionCS = TransformObjectToHClip(at);
                // the green is dim toward the back, the red darker the deeper it lies, and all of it goes out toward the sides
                bool green = row < 3;
                float deep = row < 2 ? 0.30 + 0.20 * row : row == 2 ? 1 : row == 3 ? 0.85 : 0.40;
                float ends = 1 - smoothstep(0.66, 1, abs(v.at.x + 0.02 * (own - 0.5)));
                o.colour = (green ? CH_LIFE * 0.55 : CH_MATTER * 0.9) * deep * (0.25 + 0.75 * own * own) * ends;
                // where the wood grows and one goes up with it the ground is left behind
                o.there = _ClEarth.z * smoothstep(-0.45, 0, _ClMoves.x) * _ClTime.y;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 col = i.colour * 0.30 * (1 - 0.6 * ClShade(i.place));
                col += CH_GLEAM_GOLD * ClGolden(i.place, float3(0, 1, 0)) * 0.06 * saturate(6 * dot(i.colour, 0.5));
                return half4(col * i.there + 0.0016, 1);
            }
            ENDHLSL
        }
    }
}
