// Somebody who holds up a crown while one looks ahead, coloured as everybody is who stands in the river of the *Person* view: the legs that
// carry are matter, the body is life, head and hands are knowledge; fine specks on a dark skin with light at its edge. No face. (Until the body
// of that view takes its place: Chain/Fate/ChainFateBody.cs.)
Shader "Why/ChFateBody"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+18" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFateBody"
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

            float4 _FaShow; // how much of it is there, how bright

            struct Attributes
            {
                float4 at : POSITION;       // in heights of the person, from the ground under the raised hand; how far along an arm, 0 to 1
                float4 way : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;
                float3 way : TEXCOORD1;
                float3 eye : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_FaShow.x <= 0) return o;
                // it breathes
                float3 c = v.at.xyz + v.way.xyz * 0.0022 * ChSway(0.3, 8) * smoothstep(0.5, 0.75, v.at.y) * smoothstep(0.92, 0.80, v.at.y);
                o.positionCS = TransformObjectToHClip(c);
                o.at = v.at;
                o.way = v.way.xyz;
                o.eye = TransformWorldToObject(_WorldSpaceCameraPos) - c;
                return o;
            }

            float3 Chance(float3 cell)
            {
                float a = ChHash(cell.xy + 17.3 * cell.z), b = ChHash(cell.zx + 9.1 * cell.y);
                return float3(a, b, frac(a * 7.31 + b * 3.7));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.way), v = normalize(i.eye);
                float px = max(length(float2(length(ddx(i.at.xyz)), length(ddy(i.at.xyz)))) * 0.7071, 1e-6), grain = max(0.0058, 2.1 * px);
                float3 g = i.at.xyz / grain, cell = floor(g), its = Chance(cell), far = g - cell - 0.5 - 0.60 * (its - 0.5);
                clip(_FaShow.x * 1.04 - 0.02 - its.z);
                // the colours lie over each other as in the tree, one going over into the next grain by grain
                float h = i.at.y + 0.035 * (its.x - 0.5);
                int tier = i.at.w + 0.10 * (its.x - 0.5) > 0.20 ? 2 : h < 0.430 ? 0 : h < 0.852 ? 1 : 2;
                float lamp = max(0, dot(n, CH_LAMP)), up = max(0, n.y), rim = 1 - saturate(abs(dot(n, v)));
                float edge = rim * rim * rim, day = 0.05 + 0.75 * pow(lamp, 1.3) + 0.16 * up + 0.95 * edge;
                float speck = smoothstep(0.62, 0.20, length(far)), tone = (0.14 + 0.86 * speck) * (0.40 + 0.95 * its.y * sqrt(its.y));
                float3 c = ChLeafTier(tier) * (day * tone * 0.86 + 0.20 * edge * (0.3 + 0.8 * lamp));
                // a few of them shine
                c += (ChLeafTier(tier) * 0.9 + 0.1) * step(0.955, its.y) * speck * (0.10 + 0.55 * day) * (0.7 + 0.3 * ChSway(its.x, floor(3 + 6 * its.z)));
                return half4(ChInk(min(c, 0.95) * _FaShow.y) + 0.0014, 1);
            }
            ENDHLSL
        }
    }
}
