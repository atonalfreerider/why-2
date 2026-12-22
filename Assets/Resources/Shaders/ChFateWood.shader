// The stem under a crown seen from near while one looks ahead: the same bark as all wood of the tree, and what is paid falls down in it.
// Where it goes into the ground it spreads.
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
                float4 along : TEXCOORD0;   // the way it runs, up; units from the ground
                float4 of : TEXCOORD1;      // its own number, how thick it is on the whole, how far up it is, 0 to 1 (1.5: a limb it divides into, 2: a twig), how much light falls there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 way : TEXCOORD0;                 // w: turn
                float4 eye : TEXCOORD1;                 // w: units from the ground
                float4 side : TEXCOORD2;                // toward greater turns; w: units across from the middle of the side one sees
                float4 of : TEXCOORD3;                  // its own number, thick on the whole, thick here, light
                float2 px : TEXCOORD4;                  // pixels of a unit; how far up it is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                float up = v.of.z, there = saturate((_FaShow.x * 1.5 - lerp(0.35 * up, 1 - up, _FaShow.z)) * 2.5);
                if (there <= 0) return o;
                float3 n = normalize(v.way.xyz), d = normalize(v.along.xyz), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - v.at.xyz);
                // thin at first
                float3 c = v.at.xyz - n * v.at.w * (1 - there);
                o.positionCS = ChainClip(c, o.px.x);
                o.px.y = up;
                o.way = float4(n, v.way.w);
                o.eye = float4(eye, v.along.w);
                float3 seen = normalize(eye - d * dot(eye, d));
                o.side = float4(cross(d, n), v.at.w * dot(n, cross(d, seen)));
                o.of = float4(v.of.x, v.of.y, v.at.w, v.of.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.way.xyz), v = normalize(i.eye.xyz), works = float3(_FaIs.xy, max(0, 1 - _FaIs.x - _FaIs.y));
                float s = i.eye.w, key = i.of.x, thick = i.of.y, near = 2.4, u = ChWind(i.way.w, s * near, key), pixels = i.px.x;
                // the strands of so near a stem are as fine as those of a limb seen from there
                ChBarkOf b = ChBark(u, s * near, thick * near, works, key, max(fwidth(u), 1e-5), max(fwidth(s) * near, 1e-5), pixels / near * i.of.z / max(thick, 1e-5));
                float3 bent = normalize(n + normalize(i.side.xyz) * b.lean * 0.75);
                float up = max(0, dot(bent, CH_LAMP)), rim = 1 - saturate(dot(bent, v)), day = 0.10 + 0.80 * up * up + 0.75 * rim * rim * rim;
                float3 c = b.tier * day * b.tone * 0.085 * i.of.w;
                if (i.px.y < 1.75)
                {
                    // where it goes into the ground, grains of the ground lie on it
                    float2 grain = floor(i.positionCS.xy / (2 * max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080)));
                    float soil = i.px.y <= 1 ? smoothstep(0.034, 0.010, s) : 0, its = ChHash(grain);
                    if (its < soil) c = its < 0.40 * soil ? ChTier(ChHash(grain + 7.7) < 0.5 ? 0 : 1) * (0.05 + 0.30 * ChHash(grain + 3.3)) : 0;
                    else if (dot(n, v) > 0)
                    {
                        // what is paid falls down in it, one drop after the other, each in a thread of its own
                        ChSapOf o = (ChSapOf)0;
                        o.fallen = _ChShow.w * 0.5;
                        o.band = 0.86 * i.of.z;
                        o.sap = works;
                        float3 falls = ChStream(o, u, s * 4.5, i.side.w, i.of.z, thick, 1, key, 0.80, pixels).xyz * min(1, i.of.w);
                        c = c * (1 + 0.8 * falls.z) * (1 - saturate(1.2 * falls.x)) + ChLight(falls.y, falls.x * 1.9);
                    }
                }

                return half4(c * _FaShow.y + 0.0012, 1);
            }
            ENDHLSL
        }
    }
}
