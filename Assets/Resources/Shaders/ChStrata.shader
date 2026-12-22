// The ground under the tree, cut open (ChainWoodLayer.Soil): flat facets of life over facets of matter, and below them a few layers of
// slivers. It is spread as broad as the tree stands there, waves a little, goes softly toward both sides, and a slow light runs from face
// to face. It adds to what is behind it, so that the roots show through.
Shader "Why/ChStrata"
{
    Properties
    {
        _Broad ("Half the breadth of the ground", Float) = 6.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyTree.hlsl"
            #include "ChShift.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Broad;
            CBUFFER_END

            struct Attributes
            {
                float3 at : POSITION;       // -1 to 1 from side to side, how high over the ground, how far back
                float3 way : NORMAL;        // where the face looks
                float4 of : TEXCOORD0;      // corner, tier, how bright, chance
                float4 side : TEXCOORD1;    // how much light the side opposite each corner shows
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 bary : TEXCOORD0;
                nointerpolation float3 turns : TEXCOORD1;
                nointerpolation float4 colour : TEXCOORD2;  // the tier, and how much of it there is
                nointerpolation float2 tone : TEXCOORD3;    // toward the light; the light that runs over it
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int corner = (int)(v.of.x + 0.5);
                o.bary = float3(corner == 0, corner == 1, corner == 2);
                o.turns = v.side.xyz;
                float px, light = _ChShow.x * v.of.z;
                float3 at = v.at;
                float side = 1 - at.x * at.x, deep = max(0, -at.y - 0.08), x = at.x * _Broad;
                at.x = x;
                at.y += 0.022 * sin(1.7 * x + 1.02 * at.z + 0.5) + 0.012 * sin(4.3 * x + 1) + min(deep, 0.4) * (0.14 * sin(1.3 * x + 3 * deep) + 0.05 * sin(3.7 * x - 5 * deep));
                light *= side * sqrt(side) * sqrt(_Broad / 6.6);
                // it steps back a little too when something is picked
                light *= lerp(1, 0.5, _ChLeaf.y);
                ShGround(x, deep, at.y, light);
                float3 world = TransformObjectToWorld(at + float3(0, _ChLeaf.x, 0));
                // a light that goes through it from one face to the next: each lights as the last goes out
                float way = frac((v.at.x * _Broad * 3.0 - _ChShow.w * 1.6 + v.of.w * 0.6) / 17);
                o.tone = float2(WhyFacetTone(TransformObjectToWorldNormal(v.way), world, _WorldSpaceCameraPos, v.of.w, 1), smoothstep(0.00, 0.06, way) * (1 - smoothstep(0.06, 0.18, way)));
                o.positionCS = TransformObjectToHClip(at + float3(0, _ChLeaf.x, 0));
                int tier = (int)(v.of.y + 0.5);
                o.colour = float4(ChTier(tier), light * ChHaze(o.positionCS.w) * (tier == 0 ? 2.1 : 0.85));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = WhyFacetEdge(i.bary, i.turns, 0.7, 0.05);
                float3 c = i.colour.rgb * (0.016 + 0.20 * i.tone.x + 0.34 * edge + 0.10 * i.tone.y) + 0.05 * edge * i.tone.x;
                return half4(c * i.colour.a, 0);
            }
            ENDHLSL
        }
    }
}
