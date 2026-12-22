// The stems of those who try to get in, and the wood under a cup: along places that ChainMoatStage.cs writes down each frame, the same
// crystal as the wood of the tree, eight flat faces, each of one tier in its true share. They come up out of the dark.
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
                float3 at = TransformObjectToWorld(i.place.xyz), eye = _WorldSpaceCameraPos, n = WhyFacetNormal(at, eye);
                float s = i.side.w, turn = i.normal.w * 8, f = frac(turn), piece = s / max(i.here.x * 5, 1e-4);
                int3 counts = ChCounts(i.of.xyz, 8);
                int k = (int)floor(turn) & 7, tier = ChFaceTier(k, 8, counts), beside = ChFaceTier((k + (f < 0.5 ? 7 : 1)) & 7, 8, counts);
                float own = saturate(ChHash(float2(k + 0.5, i.of.w)) + 0.22 * (ChHash(float2(k + 0.5, floor(piece) + i.of.w)) - 0.5));
                float tone = 0.07 + WhyFacetTone(n, at, eye, own, 0.3) * (0.45 + 1.1 * own) + 0.16 * own * own;
                float side = min(f, 1 - f) / max(fwidth(turn), 1e-5), edge = exp(-side * side) * (beside != tier ? 0.85 : 0.24);
                // money falls in it: piece after piece lights, the upper one first
                float v = frac((floor(piece) + i.run.z / max(i.here.x * 5, 1e-4)) / 5 + i.of.w * 0.13);
                float lit = i.run.y > 0 ? i.run.y * smoothstep(0, 0.34, v) * (1 - v) * (1 - v) * 2 : 0;
                float3 c = WhyFacetLight(ChTier(tier), tone, edge, min(lit, 2)) * 0.7 * i.place.w;
                return half4(c + 0.0008, 1);
            }
            ENDHLSL
        }
    }
}
