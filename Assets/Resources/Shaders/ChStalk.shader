// From close by every leaf has a stalk: it comes out of the shade within its lobe, as the ribs of an umbrella do.
Shader "Why/ChStalk"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+9" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChStalk"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"
            #include "WhyFate.hlsl"

            struct Attributes
            {
                float4 at : POSITION;       // as in ChLeaf.shader; how far the leaf is from the middle of its lobe
                float4 way : NORMAL;
                float2 of : TEXCOORD0;
                float4 rank : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : TEXCOORD0;   // and how much of it there is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int code = (int)(v.of.x + 0.5), i = code >> 2, corner = code & 3;
                float leaf = ChainGrain(i).x, px;
                ChNode n = ChainNode(i);
                float3 room = float3(n.reach, n.tall, n.reach), way = normalize(v.way.xyz), middle = 0.58 * way * v.at.w * room;
                // a short one: over the breadth of a large lobe they would be threads in the air
                middle = n.at + v.at.xyz * room - middle * min(1, 5 * leaf / max(length(middle), 1e-5));
                ChainClip(middle, px);
                float near = smoothstep(5.5, 11.0, leaf * px);
                if (near <= 0 || _ChShow.x <= 0) return o;
                float4 leaves = ChainLeaves(i);
                float3 luck = ChLuck(v.rank.z);
                ChFate f = ChFateOf(i, n, v.of.y, v.at, way, v.rank.z, luck, leaf, leaves.w > 0.5);
                float there = f.loose > 0 || f.back > 0 ? 0 : f.whole * ChGrown(n.level) * near * smoothstep(0.9, 1, ChainSure(i, v.rank.y, leaves));
                if (there <= 0.02) return o;
                float size = leaf * 1.02 * sqrt(f.whole * _ChCrown.x), wind = ChWind(f.at), turn = ChSway(luck.x, floor(4 + 5 * luck.y)) * wind;
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - f.at), a, b, look;
                ChBlade(way, eye, luck, turn, a, b, look);
                float3 foot = f.at + (a * turn + b * ChSway(luck.z, floor(3 + 4 * luck.x)) * wind) * size * 0.55 - a * size * 1.55;
                float3 side = normalize(cross(foot - middle, eye)) * (0.035 * leaf + 0.35 / px);
                o.positionCS = TransformObjectToHClip(corner == 0 ? middle + side : corner == 1 ? middle - side : foot + 0.3 * side);
                float light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y), day = ChLight(ChFaces(way, v.at.xyz), float2(v.way.w, v.rank.w), v.at.y);
                float3 col = ChFaded(v.rank.y * max(leaves.x, 1e-3) < leaves.y ? CH_LEAF_AMBER : ChLeafTier(ChWhich(n.works, min(v.rank.x, 0.9999))), light);
                o.colour = half4(ChInk(col * ChShown((corner == 2 ? 0.45 : 0.06) * (0.25 + day) * light * _ChCrown.y * ChHaze(o.positionCS.w))) + 0.0012, corner == 2 ? there : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.colour.a - 0.02);
                return half4(i.colour.rgb, i.colour.a);
            }
            ENDHLSL
        }
    }
}
