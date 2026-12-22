// The stems of those who try to get in, and the wood under a cup: tubes along places that ChainMoatStage.cs writes down each frame, with
// the same bark as the tree. They come up out of the dark.
Shader "Why/ChMoatStem"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+21" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatStem"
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
            #pragma multi_compile_local _ CH_LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChSap.hlsl"

            TEXTURE2D_FLOAT(_MoStems);  // a row for each stem: its places from the root to the tip, and half its breadth there
            float4 _MoStemsAre[2];      // how many places a stem has; how far up the screen (0 to 1) it is dark, and from where it has all its light | how far round a name it is dark
            float4 _MoNames[4];         // where a name stands, and half its size, -1 to 1 over the screen
            float4 _MoNamed;            // how much of each name is there
            float4 _MoOf[16];           // what it is made of, its own number
            float4 _MoRun[16];          // how bright it is, how bright the money in it, how far that has fallen, how long the stem is

            struct Attributes
            {
                float3 at : POSITION;   // which stem, which of its places, how far round
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 normal : TEXCOORD0;                  // w: how far round
                float4 side : TEXCOORD1;                    // w: units from the root
                float4 place : TEXCOORD2;                   // w: light
                float4 here : TEXCOORD3;                    // half its breadth, units across from the middle of the side we see, whether it faces us, pixels of a unit
                nointerpolation float4 of : TEXCOORD4;
                nointerpolation float4 run : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.at.x + 0.5), k = (int)(v.at.y + 0.5), last = (int)_MoStemsAre[0].x - 1;
                o.of = _MoOf[i];
                o.run = _MoRun[i];
                if (o.run.x <= 0) return o;
                float4 q = LOAD_TEXTURE2D_LOD(_MoStems, int2(k, i), 0);
                float3 a = LOAD_TEXTURE2D_LOD(_MoStems, int2(max(k - 1, 0), i), 0).xyz, b = LOAD_TEXTURE2D_LOD(_MoStems, int2(min(k + 1, last), i), 0).xyz;
                float3 d = normalize(b - a + 1e-7), side = normalize(cross(d, float3(0.02, 0, 1))), back = cross(side, d), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - q.xyz);
                eye = normalize(eye - d * dot(eye, d));
                float turn = 6.2831853 * v.at.z, px, along = v.at.y / last;
                float3 n = side * cos(turn) + back * sin(turn);
                ChainClip(q.xyz, px);
                float r = max(q.w, 0.75 / px);
                o.place = float4(q.xyz + n * r, o.run.x * smoothstep(0, 0.42, along) * ChHaze(1));
                o.normal = float4(n, v.at.z);
                o.side = float4(back * cos(turn) - side * sin(turn), along * o.run.w);
                o.here = float4(r, r * dot(n, cross(d, eye)), dot(n, eye), px);
                o.positionCS = ChainClip(o.place.xyz, px);
                float2 seen = float2(o.positionCS.x, sign(_ProjectionParams.x) * o.positionCS.y) / max(o.positionCS.w, 1e-4);
                o.place.w *= smoothstep(_MoStemsAre[0].y, _MoStemsAre[0].z, 0.5 + 0.5 * seen.y);
                // behind the names of others it is dark, or nobody could read them
                for (int j = 0; j < 4 && i > 0; j++)
                {
                    float2 off = (abs(seen - _MoNames[j].xy) - _MoNames[j].zw) / _MoStemsAre[1].xy;
                    o.place.w *= 1 - 0.92 * _MoNamed[j] * (1 - smoothstep(0, 1, max(off.x, off.y)));
                }

                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place.xyz), n = normalize(i.normal.xyz);
                float s = i.side.w, u = ChWind(i.normal.w, 6 * s, i.of.w), thick = i.here.x;
                // its bark is as fine as that of the tree: strands as broad as a few pixels
                ChBarkOf b = ChBark(u, 6 * s, 6 * thick, i.of.xyz, i.of.w, max(fwidth(u), 1e-5), max(6 * fwidth(s), 1e-5), i.here.w / 6);
                float3 bent = normalize(n + normalize(i.side.xyz) * b.lean * 0.55);
                float up = max(0, dot(bent, CH_LAMP)), graze = 1 - abs(dot(bent, v)), day = 0.17 + 1.05 * up * up + 0.50 * graze * graze * graze;
                float3 c = b.tier * day * b.tone * 0.115 * i.place.w;
                if (i.run.y > 0 && i.here.z > 0)
                {
                    ChSapOf o = (ChSapOf)0;
                    o.fallen = i.run.z;
                    o.band = 0.55 * thick;
                    o.sap = i.of.xyz;
                    float much = i.run.y * smoothstep(0, 0.4, i.place.w / max(i.run.x, 1e-4));
                    float3 falls = ChStream(o, u, s, i.here.y, thick, thick, 1, i.of.w, 0.45 * i.run.w, i.here.w).xyz;
                    c = c * (1 + 0.9 * falls.z * much) * (1 - saturate(1.5 * falls.x * much)) + ChLight(falls.y, falls.x * much);
                }

                return half4(c + 0.0008, 1);
            }
            ENDHLSL
        }
    }
}
