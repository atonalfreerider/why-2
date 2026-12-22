// The few leaves of those who try to get in, a leaf that one of them carries off, scales that fall from a worn rim, and drops of gold.
// Where each is and how it lies ChainMoatStage.cs writes down each frame.
Shader "Why/ChMoatBit"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+11" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatBit"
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
            #include "WhyMoat.hlsl"

            TEXTURE2D_FLOAT(_MoBits);   // for each a column: its middle, half its length; the way it points, what it is: a leaf (0), a scale (1), a drop (2); the way it looks, light; its colour (as MoInk has them), its own number

            struct Attributes
            {
                float3 at : POSITION;   // which, along it, across it (-1 to 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 on : TEXCOORD0;                      // along, across, what it is
                float3 normal : TEXCOORD1;
                float3 place : TEXCOORD2;
                nointerpolation float4 colour : TEXCOORD3;  // and its light
                nointerpolation float own : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.at.x + 0.5);
                float4 a = LOAD_TEXTURE2D_LOD(_MoBits, int2(i, 0), 0);
                if (a.w <= 1e-6) return o;
                float4 b = LOAD_TEXTURE2D_LOD(_MoBits, int2(i, 1), 0), c = LOAD_TEXTURE2D_LOD(_MoBits, int2(i, 2), 0), d = LOAD_TEXTURE2D_LOD(_MoBits, int2(i, 3), 0);
                float3 along = b.xyz, n = c.xyz, across = cross(n, along);
                // it is bent a little: along, and its two halves toward each other
                float bow = b.w > 1.5 ? 0 : 0.16 * (1 - v.at.y * v.at.y), fold = b.w > 1.5 ? 0 : -0.20 * abs(v.at.z);
                o.place = a.xyz + a.w * (along * v.at.y + across * v.at.z * (b.w > 1.5 ? 0.10 : b.w > 0.5 ? 0.72 : 0.52) + n * (bow - fold));
                o.normal = normalize(n + along * 0.30 * v.at.y + across * 0.38 * v.at.z);
                float px;
                o.positionCS = ChainClip(o.place, px);
                o.on = float3(v.at.y, v.at.z, b.w);
                o.colour = float4(d.x < 0 ? lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, 0.8) : MoInk((int)(d.x + 0.5)), c.w);
                o.own = d.w;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float u = i.on.x, v = i.on.y, wide, tone;
                if (i.on.z > 1.5)
                {
                    // a drop: all its light is in its head
                    wide = 1;
                    tone = 0.10 + 1.9 * pow(saturate(0.5 + 0.5 * u), 2.2);
                }
                else if (i.on.z > 0.5)
                {
                    // a scale: a flat root, a round tip
                    wide = u < 0 ? 0.92 + 0.08 * (1 + u) : sqrt(max(0, 1 - u * u));
                    float fibre = floor((v + 1) * 5);
                    tone = (0.55 + 0.6 * ChHash(float2(fibre, i.own))) * (0.55 + 0.45 * smoothstep(-1, 0.6, u)) * (1 + 1.2 * exp(-(wide - abs(v)) / 0.10));
                }
                else
                {
                    wide = 0.96 * (1 - pow(min(abs(u), 1), 1.7)) * (1 - 0.18 * u);
                    float rib = v / 0.11;
                    tone = 0.62 + 0.62 * exp(-rib * rib) + 0.40 * pow(saturate(abs(v) / max(wide, 1e-3)), 6);
                }

                float d = min(wide - abs(v), 1 - abs(u)), a = saturate(d / max(fwidth(d), 1e-4) + 0.5);
                clip(a - 0.02);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                float lit = dot(n, CH_LAMP);
                lit = max(lit, -0.45 * lit);
                float graze = 1 - abs(dot(n, eye)), day = i.on.z > 1.5 ? 0.8 : 0.10 + 1.25 * pow(max(0, lit), 1.4) + 0.30 * graze * graze * graze;
                float3 c = i.colour.rgb * day * tone * (0.70 + 0.60 * frac(i.own * 7.31)) * 0.62 * i.colour.a;
                return half4(ChInk(c) + 0.0012 * i.colour.a, a);
            }
            ENDHLSL
        }
    }
}
