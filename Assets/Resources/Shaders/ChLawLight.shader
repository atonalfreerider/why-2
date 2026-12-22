// The seed that hangs where a law can be seen at work, as a thistle sends them out: fine down that opens upward, a stalk, a body in the
// colours of what its thing works on, and a breath of light round it. Its size is in pixels, near and far: it is seen, it does not shine.
Shader "Why/ChLawLight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+31" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"

            float4 _ClWait;    // where its middle is, how bright
            float4 _ClWaitWay; // how far it leans; the pointer is over it; grains along a hair; a number of its own
            float4 _ClWaitOf;  // what its thing works on: matter, life, knowledge

            // the pale of down in a side light: neither the white of being seen nor gold
            #define CL_DOWN float3(0.80, 0.80, 0.70)
            #define CL_BODY 14
            #define CL_STALK 16
            #define CL_HAIRS 22

            struct Attributes
            {
                float3 pos : POSITION; // which grain: 0 the breath, then the body, the stalk, the hairs; its corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation half4 colour : TEXCOORD1; // w: a grain, or the breath
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ClWait.w <= 0.002) return o;
                int i = (int)(v.pos.x + 0.5);
                float px, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), flip = _ProjectionParams.x < 0 ? -1 : 1, over = _ClWaitWay.y, own = _ClWaitWay.w;
                float r = (_ScreenParams.y > _ScreenParams.x ? 27 : 15) * scale * (1 + 0.10 * over), size, light, si, co;
                sincos(_ClWaitWay.x + 0.10 * (ChHash(float2(own, 1.7)) - 0.5), si, co);
                // pixels from its middle, along the way it hangs and across it
                float2 up = float2(si, co), aside = float2(co, -si), q;
                float3 col = CL_DOWN;
                bool breath = i == 0;
                i -= 1;
                if (breath)
                {
                    q = -0.2 * r * up;
                    size = 3.4 * r;
                    light = 0.075;
                }
                else if (i < CL_BODY)
                {
                    float b = 2.0 * i / (CL_BODY - 1) - 1;
                    q = -(1.05 + 0.24 * (b + 1)) * r * up + aside * (0.11 * r * (ChHash(float2(i, own)) - 0.5));
                    col = ChTier((int)ChWhich(_ClWaitOf.xyz, (i + 0.5) / CL_BODY)) * 0.9 + 0.08;
                    size = 0.13 * r;
                    light = 0.95 * (1 - 0.6 * b * b);
                }
                else if (i < CL_BODY + CL_STALK)
                {
                    q = -(1.05 * (i - CL_BODY) / (CL_STALK - 1)) * r * up;
                    size = max(0.95 * scale, 0.055 * r);
                    light = 0.20;
                }
                else
                {
                    i -= CL_BODY + CL_STALK;
                    uint each = max(2u, (uint)_ClWaitWay.z), h = (uint)i / each, k = (uint)i - h * each;
                    float t = lerp(0.10, 1, k / (each - 1.0)), e = 0.10 + 0.95 * sqrt((h + 0.5) / CL_HAIRS), a = h * 2.39996 + 6.2832 * ChHash(float2(own, 3.1)) + 0.35 * ChSway(own, 4);
                    // a little bent down at their ends, each a little longer or shorter than the next
                    float2 way = up * cos(e) + aside * (cos(a) * sin(e));
                    q = (way * t - up * (0.10 * t * t)) * r * (0.92 + 0.16 * ChHash(float2(h, 5.3)));
                    bool tip = k == each - 1;
                    size = tip ? 0.090 * r : max(0.95 * scale, 0.052 * r);
                    light = (tip ? 0.50 : 0.21 * (0.30 + 0.70 * t * sqrt(t)) * 11.0 / each) * (0.78 + 0.30 * sin(a) * sin(e));
                }

                float4 clip = ChainClip(_ClWait.xyz, px);
                clip.xy += (q + v.pos.yz * size) * 2 / _ScreenParams.xy * float2(1, flip) * clip.w;
                o.positionCS = clip;
                o.at = v.pos.yz;
                o.colour = half4(col * light * _ClWait.w * (1 + 0.6 * over), breath ? 1 : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.at);
                return half4(i.colour.rgb * (i.colour.w > 0.5 ? exp(-6.5 * r * r) * saturate(1 - r) : smoothstep(1, 0.25, r)), 0);
            }
            ENDHLSL
        }
    }
}
