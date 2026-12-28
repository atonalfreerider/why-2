// What the names, the ruler and the sea add to the land: a calm shade under every word, and the streams of the human branch
// that come ashore in the lands their people live on.
Shader "Why/FrRuler"
{
    Properties
    {
        _Stream ("Grains of the streams (1) or shades under words (0)", Float) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Grain ("Grain radius in pixels", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Z Test", Float) = 8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrRuler"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            #define FR_ROUTES 16
            #define FR_WORDS 48

            CBUFFER_START(UnityPerMaterial)
                float _Stream;
                float _Alpha;
                float _Grain;
                float _DstBlend;
                float _ZTest;
            CBUFFER_END

            float4 _FrFrom[FR_ROUTES];    // where a stream ends at Now: x, z, and its first bend
            float4 _FrTo[FR_ROUTES];      // its last bend, and its mouth
            float4 _FrRoute[FR_ROUTES];   // tile it comes ashore on, width at Now, width at the mouth, journeys a second
            float4 _FrWord[FR_WORDS];     // a word's place in frontier space, how dark its shade is
            float4 _FrWordBox[FR_WORDS];  // half its width and height, its offset from the place: screens

            struct Attributes
            {
                float4 a : POSITION;      // stream: route, phase, place across it -1..1, chance; shade: word
                float2 corner : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 uv : TEXCOORD0;      // grain: pixels from its middle, its radius; shade: place in it, half its size in soft rims
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Moves a clip-space point by pixels.
            float4 Shifted(float4 cs, float2 px)
            {
                cs.xy += px * 2 / _ScreenParams.xy * cs.w * float2(1, _ProjectionParams.x);
                return cs;
            }

            Varyings Shade(Attributes v, Varyings o)
            {
                int i = (int)round(v.a.x);
                float4 w = _FrWord[i], b = _FrWordBox[i];
                if (w.w <= 0.004) return o;
                o.posCS = TransformObjectToHClip(w.xyz);
                o.posCS.xy += (b.zw + v.corner * b.xy) * o.posCS.w * float2(1, _ProjectionParams.x);
                // the soft rim is as wide as at 1080 lines on every screen
                o.uv = float4(v.corner, b.xy * float2(0.5 * _ScreenParams.x / _ScreenParams.y * 1080 / 26, 540.0 / 14));
                o.color = float4(0.0012, 0.0018, 0.0036, w.w * _Alpha);
                return o;
            }

            Varyings Grain(Attributes v, Varyings o)
            {
                int i = (int)round(v.a.x);
                float4 a = _FrFrom[i], b = _FrTo[i], r = _FrRoute[i];
                if (r.w <= 0) return o;
                float t = frac(v.a.y + r.w * _FrShow.w), s = 1 - t;
                float2 p = s * s * s * a.xy + 3 * s * s * t * a.zw + 3 * s * t * t * b.xy + t * t * t * b.zw;
                float2 d = 3 * s * s * (a.zw - a.xy) + 6 * s * t * (b.xy - a.zw) + 3 * t * t * (b.zw - b.xy);
                float2 side = normalize(float2(-d.y, d.x) + 1e-6);
                // as narrow as the stream that feeds it, braided on open water, a delta at its mouth
                float lane = v.a.z, wide = lerp(r.y, r.z, t * t);
                float braid = 0.35 * sin(6.2832 * (1.7 * t + 0.6 * lane + 0.37 * i)) + 0.22 * sin(6.2832 * (3.1 * t - 1.3 * lane));
                p += side * wide * (lane + braid * saturate(4 * t) * saturate(3 * s));

                int tile = (int)round(r.x);
                float sea = FrHeight(_FrSea.x) + 0.012;
                float y = lerp(0.72 + 0.22 * v.a.w, sea, smoothstep(0, 0.34, t));
                float ashore = 1;
                float2 m = p - _FrTile[tile].xy;
                float square = _FrTile[tile].z * _FrTile[tile].w;
                if (max(abs(m.x), abs(m.y)) < square)
                {
                    // up the coast and into the land, where they become its lights
                    float2 k = FrRank(tile, m, FrPixel(float3(p.x, 0.1, p.y)));
                    if (k.y > -0.02) y = max(y, FrHeight(FrGroundSteps((int)round(_FrZone[tile].x), k.x)) + 0.012);
                    ashore = 1 - smoothstep(0.02, 0.26, k.y);
                }

                float show = smoothstep(0, 0.05, t) * (1 - smoothstep(0.94, 1, t)) * ashore * (0.35 + 0.65 * v.a.w);
                // a few larger drops among many small ones
                float big = _Grain * (0.75 + 0.75 * step(0.86, frac(v.a.w * 7.31)));
                o.posCS = Shifted(TransformObjectToHClip(float3(p.x, y, p.y)), v.corner * (big + 1));
                o.uv = float4(v.corner * (big + 1), big, 0);
                // steel, pale where it leaves the branch and quieter where it comes ashore: blue is the light of those who know
                o.color = float4(FR_STEEL * lerp(1.2, 0.73, smoothstep(0, 0.6, t)), show * _Alpha * _FrShow.x);
                return o;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = float4(0, 0, -2, 1);   // out of sight
                if (_Stream > 0.5) o = Grain(v, o);
                else o = Shade(v, o);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 c = i.color;
                if (_Stream > 0.5)
                {
                    c.a *= saturate(i.uv.z + 0.5 - length(i.uv.xy));
                }
                else
                {
                    // as dark all over the word, and out in a soft rim
                    float2 rim = smoothstep(0, 1, saturate((1 - abs(i.uv.xy)) * i.uv.zw));
                    c.a *= rim.x * rim.y;
                }

                return c;
            }
            ENDHLSL
        }
    }
}
