// The stem under a crown seen from near while one looks ahead: the same crystal as all wood of the tree, eight flat faces, each of one tier
// in its true share, and what is paid lights its pieces one after the other, falling. Where it goes into the ground it spreads.
Shader "Why/ChFateWood"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+18" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFateWood"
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
            #include "ChSap.hlsl"

            float4 _FaShow; // how much of it is there, how bright; 1: it grows down from the crown, 0: up out of the ground
            float4 _FaIs;   // what it works on: matter, life

            struct Attributes
            {
                float4 at : POSITION;       // on its bark; how thick it is there
                float4 way : NORMAL;        // where the bark looks; turn round it, 0 to 1
                float4 along : TEXCOORD0;   // x: which joint of it, 0 at the foot; w: units from the ground
                float4 of : TEXCOORD1;      // its own number, how thick it is on the whole, how far up it is, 0 to 1 (1.5: a limb it divides into, 2: a twig), how much light falls there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                  // w: turn round it
                float4 on : TEXCOORD1;                  // joints, units from the ground
                nointerpolation float2 of : TEXCOORD2;  // its own number, light
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                float up = v.of.z, there = saturate((_FaShow.x * 1.5 - lerp(0.35 * up, 1 - up, _FaShow.z)) * 2.5), px;
                if (there <= 0) return o;
                // thin at first
                float3 c = v.at.xyz - normalize(v.way.xyz) * v.at.w * (1 - there);
                o.positionCS = ChainClip(c, px);
                o.at = float4(TransformObjectToWorld(c), v.way.w);
                o.on = float4(v.along.x, v.along.w, 0, 0);
                o.of = float2(v.of.x, v.of.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 works = float3(_FaIs.xy, max(0, 1 - _FaIs.x - _FaIs.y)), eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at.xyz, eye);
                float turn = i.at.w * 8, face = floor(turn), f = turn - face, key = i.of.x;
                int3 counts = ChCounts(works, 8);
                int k = (int)face & 7, tier = ChFaceTier(k, 8, counts), beside = ChFaceTier((k + (f < 0.5 ? 7 : 1)) & 7, 8, counts);
                // a face has one tone from foot to crown, each piece only a shade of its own
                float own = saturate(ChHash(float2(k + 0.5, key)) + 0.22 * (ChHash(float2(k + 0.5, floor(i.on.x) + key)) - 0.5));
                float tone = 0.07 + WhyFacetTone(n, i.at.xyz, eye, own, 0.3) * (0.45 + 1.1 * own) + 0.16 * own * own;
                // the sides of a face: bright where two tiers meet; and the joint between two pieces, faint
                float side = min(f, 1 - f) / max(fwidth(turn), 1e-5), joint = min(frac(i.on.x), 1 - frac(i.on.x)) / max(fwidth(i.on.x), 1e-5);
                float edge = max(exp(-side * side) * (beside != tier ? 0.85 : 0.24), exp(-joint * joint) * 0.10);
                // what is paid falls down in it: piece after piece lights, the upper one first
                float v = frac(_ChShow.w * 0.28 + (floor(i.on.x) + 0.37 * k) / 6 + key * 0.13), lit = 0.9 * smoothstep(0, 0.34, v) * (1 - v) * (1 - v) * 2;
                float3 c = WhyFacetLight(ChTier(tier), tone, edge, lit) * 0.76 * i.of.y;
                return half4(c * _FaShow.y + 0.0012, 1);
            }
            ENDHLSL
        }
    }
}
