// The plates of those who try to get in, the plate that one of them sends across and the one it takes home, panels that fall from a worn
// ring, and drops of gold. Where each is and how it lies ChainMoatStage.cs writes down each frame.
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

            TEXTURE2D_FLOAT(_MoBits);   // for each a column: its middle, half its length; the way it points, what it is: a panel (1), a drop (2), a plate (3); the way it looks, light; its colour (as MoInk has them), its own number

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
                float3 along = normalize(b.xyz), n = c.xyz, across = normalize(cross(n, along));
                // a plate is a triangle with its corner the way it points; a panel is long and narrow; a drop is a streak
                o.place = a.xyz + a.w * (along * v.at.y + across * v.at.z * (b.w > 2.5 ? 1.0 : b.w > 1.5 ? 0.10 : 0.20));
                o.normal = normalize(n);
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
                float u = i.on.x, v = i.on.y, d, tone;
                if (i.on.z > 2.5)
                {
                    // a plate, with a fine light on its sides
                    d = min(u + 0.5, (1 - u) * 0.57735 - abs(v));
                    tone = 0.62 + 0.55 * ChHash(float2(i.own, 3.7)) + 0.9 * exp(-max(d, 0) / 0.07);
                }
                else if (i.on.z > 1.5)
                {
                    // a drop: all its light is in its head
                    d = min(1 - abs(v), 1 - abs(u));
                    tone = 0.10 + 1.9 * pow(saturate(0.5 + 0.5 * u), 2.2);
                }
                else
                {
                    d = min(1 - abs(v), 1 - abs(u));
                    tone = 0.62 + 0.4 * ChHash(float2(i.own, 3.7)) + 0.7 * exp(-max(d, 0) / 0.12);
                }

                float a = saturate(d / max(fwidth(d), 1e-4) + 0.5);
                clip(a - 0.02);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                float lit = dot(n, CH_LAMP);
                lit = max(lit, -0.45 * lit);
                float graze = 1 - abs(dot(n, eye)), day = i.on.z > 1.5 ? 0.8 : 0.10 + 1.25 * pow(max(0, lit), 1.4) + 0.30 * graze * graze * graze;
                // plates are as bright as on the tree wherever the lamp stands
                if (i.on.z > 2.5) day = 0.55 + 0.35 * day;
                float3 c = i.colour.rgb * day * tone * 0.45 * i.colour.a;
                return half4(ChInk(c) + 0.0012 * i.colour.a, a);
            }
            ENDHLSL
        }
    }
}
