// The land that may come: grains on the water round every coast, as thick as the chance that there will be land in the year shown, each for a
// while one possible future and then another (FrontierFieldLayer).
Shader "Why/FrField"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-190" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrField"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"
            #include "FrPower.hlsl"

            // the side of a grain's cell at level 0, at the 2025 size
            #define FR_GRAIN 1e-4

            float _FrMaybe[FR_TILES];     // how far off its coast a tile's grains reach (2025 size)

            struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 posCS : SV_POSITION; float3 posWS : TEXCOORD0; float2 p : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posWS = TransformObjectToWorld(float3(v.pos.x, FrHeight(_FrSea.x) - 0.014 * _FrSea.z + 0.002, v.pos.z));
                o.posCS = TransformWorldToHClip(o.posWS);
                o.p = v.pos.xz;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float dots = FrDots();
                float2 gx = ddx(i.p) * dots, gy = ddy(i.p) * dots;
                float best = 0;
                int of = 0, n = (int)_FrReach.w;
                for (int t = 0; t < n; t++)
                {
                    float2 m = i.p - _FrTile[t].xy, over = max(abs(m) / _FrTile[t].w - _FrTile[t].z, 0);
                    if (max(over.x, over.y) >= _FrMaybe[t]) continue;
                    float coast = FrCoast(t, m), c = coast < -_FrMaybe[t] ? 0 : coast > 0 ? 0.5 : FrChance(t, coast);
                    if (c > best)
                    {
                        best = c;
                        of = t;
                    }
                }

                best *= _FrReach.x * (1 - _FrSea.y);
                clip(best - 0.004);
                float det = gx.x * gy.y - gx.y * gy.x;
                det = abs(det) < 1e-16 ? 1e-16 : det;
                float px = sqrt(abs(det)), sum = 0;
                int top = (int)ceil(log2(3.6 * px / FR_GRAIN));
                for (int k = 0; k < 2; k++)
                {
                    float side = FR_GRAIN * exp2(top - k), up = smoothstep(1.8, 3.6, side / px);
                    int2 c = (int2)floor(i.p / side - 0.5);
                    for (int g = 0; g < 4; g++)
                    {
                        int2 q = c + int2(g & 1, g >> 1);
                        uint h = FrBits(q.x, q.y, (uint)(top - k + 64) + 341u);
                        float2 d = (q + 0.5 + (float2(h & 1023u, h >> 10 & 1023u) / 1023.0 - 0.5) * 0.9) * side - i.p;
                        float2 s = float2(d.x * gy.y - d.y * gy.x, gx.x * d.y - gx.y * d.x) / det;
                        float dot_ = saturate(1.6 - 0.8 * dot(s, s));
                        if (dot_ <= 0) continue;
                        // one future after another
                        float age = _FrShow.w * 0.08984375 + (h >> 20) / 4095.0, f = frac(age);
                        float stays = step(FrHash(q.x + 7 * (int)((uint)floor(age) % 368u), q.y, (uint)(top - k + 64) + 373u), best);
                        sum += up * stays * dot_ * smoothstep(0, 0.10, f) * (1 - smoothstep(0.90, 1, f));
                    }
                }

                clip(sum - 0.01);
                // the colour of the median there: what most of its people would own on that ground
                int zone = (int)round(_FrZone[of].x);
                float3 c = FrLit(zone, FrSteps(zone, 0.301));
                float haze = 1 - FrHaze(i.posWS);
                return float4(c * (0.42 + 0.40 * best), saturate(sum) * haze * _FrZone[of].y * _FrShow.x);
            }
            ENDHLSL
        }
    }
}
