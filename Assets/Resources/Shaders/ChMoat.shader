// The cups of the tree seen from afar: dark wood in bands of what they are made of, and one thin lit line, the rim. The nearer one comes
// the more of their scales can be told apart. ChainMoatLayer.cs says where each stands and how deep it is.
Shader "Why/ChMoat"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+6" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoat"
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

            TEXTURE2D_FLOAT(_MoCups); // for each cup a column: foot, height of a row; way up, rows; breadth, neck, kinds, wear; side, own number, light, rim; node, grey

            struct Attributes
            {
                float3 at : POSITION;   // which cup, how far up its wall (0 to 1), how far round (0 to 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 on : TEXCOORD0;                      // rows up from the foot, how far round, pixels of a row, how many rows are gone here
                float3 normal : TEXCOORD1;
                float3 place : TEXCOORD2;
                nointerpolation float4 cup : TEXCOORD3;     // rows, scales round it, kinds, its own number
                nointerpolation float4 light : TEXCOORD4;   // the wood, the rim, grey, node
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.at.x + 0.5);
                float4 a = LOAD_TEXTURE2D_LOD(_MoCups, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_MoCups, int2(i, 1), 0);
                if (b.w <= 0.02 || a.w <= 0) return o;
                float4 d = LOAD_TEXTURE2D_LOD(_MoCups, int2(i, 2), 0), e = LOAD_TEXTURE2D_LOD(_MoCups, int2(i, 3), 0), f = LOAD_TEXTURE2D_LOD(_MoCups, int2(i, 4), 0);
                MoCup c;
                c.foot = a.xyz; c.row = a.w; c.up = b.xyz; c.rows = b.w; c.wide = d.x; c.neck = d.y; c.kinds = d.z; c.worn = d.w; c.side = e.x; c.seed = e.y;
                float turn = 6.2831853 * v.at.z, worn = c.worn > 0 ? MoWorn(c, turn) : 0, px;
                float up = v.at.y * max(0.05, c.rows - worn);
                o.place = MoPlace(c, up, turn, 0.10 * c.row, o.normal);
                o.positionCS = ChainClip(o.place, px);
                o.on = float4(up, v.at.z, px * c.row, worn);
                o.cup = float4(c.rows, MoRound(c), c.kinds, c.seed);
                o.light = float4(e.z * ChHaze(o.positionCS.w), e.w, f.y, f.x);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float rows = i.cup.x, m = i.cup.y, seed = i.cup.w, top = rows - i.on.w, v = i.on.x, k = floor(v), f = v - k, all = max(1, ceil(rows - 1e-3));
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                bool inside = dot(n, eye) < 0;
                float fine = smoothstep(2.6, 6.5, i.on.z), px = max(fwidth(v), 1e-4);

                // which scale lies on top here: the tip of the row below, or this row's own
                float q0 = i.on.y * m + MoShift(k - 1, seed), q1 = i.on.y * m + MoShift(k, seed), x0 = frac(q0) * 2 - 1, x1 = frac(q1) * 2 - 1;
                float tip = 0.50 * (1 - abs(x0));
                bool over = k >= 1 && f < tip;
                float row = over ? k - 1 : k, x = over ? x0 : x1, id = floor(over ? q0 : q1), up = over ? 1 + f : f, edge = over ? tip - f : 1, shade = over ? 0 : f - tip;
                id -= m * floor(id / m);
                float own = ChHash(float2(id + 0.5, row + seed * 7)), grain = ChHash(float2(floor((x + 1) * 3) + 7 * id, row + seed));
                float tone = (0.72 + 0.56 * own) * (x < 0 ? 1.18 : 0.80) * (1 - 0.72 * exp(-max(0, shade) / 0.20) * (up < 1 ? 1 : 0)) * (1 + 0.8 * exp(-edge / 0.09)) * (0.34 + 0.66 * smoothstep(0.10, 1.10, up));
                tone = lerp(0.62, tone, fine);
                float3 bent = normalize(n + cross(n, float3(0, 1, 0)) * (x < 0 ? 0.34 : -0.34) * fine + float3(0, (0.10 + 0.25 * saturate(up - 1)) * fine, 0));

                int kind = MoKind(i.cup.z, min(row, all - 1), all);
                float3 c = MoInk(kind);
                // some of its fibres are of what the thing itself works on
                float3 works = ChainNode((int)(i.light.w + 0.5)).works;
                if (fine > 0 && ChHash(float2(floor((x + 1) * 4) + 13 * id, row * 3 + seed)) < 0.13 * fine) c = ChLeafTier(ChWhich(works, own));
                float lit = max(0, dot(bent, CH_LAMP)), rim = 1 - abs(dot(n, eye));
                float day = 0.06 + 1.30 * pow(lit, 1.5) + 0.48 * rim * rim * rim;
                c = c * day * tone * 0.36 * i.light.x * (inside ? 0.28 : 1);

                // the rim: the one bright line of it, a pixel and a half broad from however far
                float wide = max(1.5 * px, 0.10), line_ = 1 - smoothstep(0.35 * wide, wide, top - v);
                float3 lip = MoInk(MoKind(i.cup.z, all - 1, all)) * 0.86 + 0.10;
                c = lerp(c, lip * i.light.y * (inside ? 0.45 : 1) * (0.75 + 0.25 * own * fine), saturate(line_));
                c = ChFaded(c, 1 - i.light.z);
                return half4(ChInk(c) + 0.0016 * i.light.x, 1);
            }
            ENDHLSL
        }
    }
}
