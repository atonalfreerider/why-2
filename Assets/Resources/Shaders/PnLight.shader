// Single lights of the person's stage: the round light of what stays, whose area is the money; what lies in the hollow of a hand; the small
// lights of what else they put out; soft halos. One mesh, a light a corner row; where and what each is stands in three rows of numbers.
Shader "Why/PnLight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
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
            #include "WhyPerson.hlsl"

            #define PN_LIGHTS 256
            float4 _PnAt[PN_LIGHTS];   // place, radius in metres
            float4 _PnHue[PN_LIGHTS];  // colour, or for what lies in a hand the way that faces; what it is: 0 a pool, 1 in a hand, 2 a shine, 3 a small light, 4 a ring, 5 a wave on the water
            float4 _PnMore[PN_LIGHTS]; // light, how much of it is gold (radius, a part of its own), nearer to the eye by, chance

            struct Attributes
            {
                float3 pos : POSITION; // which light, corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;
                nointerpolation float4 hue : TEXCOORD1;
                nointerpolation float4 more : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // round grains, one in every cell: how much of one is here, and its chances
            float Grain(float2 p, float cells, float turn, out float3 k)
            {
                float2 g = float2(p.x * cos(turn) - p.y * sin(turn), p.x * sin(turn) + p.y * cos(turn)) * cells, c = floor(g);
                k = PnDice((uint)(int)(c.x + 4096), (uint)(int)(c.y + 4096) + (uint)(turn * 1000));
                g = g - c - 0.5 - 0.30 * (k.yz * 2 - 1);
                return exp(-dot(g, g) * 11);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.pos.x + 0.5);
                float4 a = _PnAt[i];
                o.positionCS = float4(2, 2, 2, 1);
                o.hue = _PnHue[i];
                o.more = _PnMore[i];
                if (a.w <= 0 || o.more.x <= 0.001) return o;
                float4 clip = TransformObjectToHClip(a.xyz);
                float px = PnPixels(clip), kind = o.hue.w, more = kind < 1.5 ? 1.7 : 1.0, radius = max(a.w, 1.2 * PnDot() / px);
                float2 q = v.pos.yz;
                if (kind > 0.5 && kind < 1.5 || kind > 4.5 && kind < 5.5)
                {
                    // it lies in the hand, or on the water round somebody
                    float3 n = kind > 4.5 ? float3(0, 1, 0) : normalize(o.hue.xyz), x = normalize(cross(float3(0, 0, 1), n)), z = cross(n, x);
                    clip = TransformObjectToHClip(a.xyz + (x * q.x + z * q.y * (kind > 4.5 ? o.more.w : 1)) * radius * more);
                    clip.z = PnNearer(clip, a.xyz, o.more.z);
                }
                else
                {
                    clip.z = PnNearer(clip, a.xyz, o.more.z);
                    float2 off = q * float2(1, kind > 6.5 ? 0.42 : 1) * radius * more * px * 2 / _ScreenParams.xy * clip.w;
                    off.y *= sign(_ProjectionParams.x);
                    clip.xy += off;
                }

                o.positionCS = clip;
                o.at = float4(q * more, radius, px);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float q = length(i.at.xy), kind = i.hue.w, on = i.more.x;
                if (kind < 1.5)
                {
                    // what stays: a ball of round grains; beyond the line of gold the rest lies in its middle as gold.
                    // The grains keep their size on the screen: when one comes nearer there are more of them.
                    float round_ = max(i.at.z * i.at.w, 1), soft = 1.4 / round_, dots = PnDot(), step_ = log2(max(3, round_ / (3.1 * dots))), whole = floor(step_), c0 = exp2(whole), t = step_ - whole, rich = i.more.y;
                    float in_ = 1 - smoothstep(0.93 - soft, 1.0 + soft, q), ball = sqrt(saturate(1 - q * q)), core = exp(-q * q / 0.16), rim = exp(-pow((0.94 - q) / (0.06 + soft), 2));
                    float3 blue = (PN_MIND * 0.96 + 0.035) * (0.34 * ball + (rich > 0.001 ? 0.16 : 1.10) * core + 0.05 + 0.13 * rim), gold = PN_GOLD * (0.36 * ball + 0.66 * exp(-q * q / max(1e-4, 0.16 * rich * rich)) + 0.12);
                    float3 c = lerp(blue, gold, rich > 0.001 ? smoothstep(1.12, 0.86, q / rich) : 0) * 0.40;
                    for (int j = 0; j < 4; j++)
                    {
                        // two layers of grains of each of two sizes, that give way to one another as it comes nearer
                        float3 k;
                        float g = Grain(i.at.xy, c0 * (j < 2 ? 1 : 2), 0.4 + 1.13 * j + i.more.w * 0.1, k) * (j < 2 ? 1 - t : t);
                        float shine = 0.62 + 0.50 * cos(6.2831853 * (k.y * 3 + PnRun(0.21))), au = rich > 0.001 ? step(q, rich * sqrt(0.55 + 0.9 * k.z)) : 0;
                        c += lerp(blue, gold, au) * g * shine * (0.35 + 1.5 * k.x * k.x);
                    }

                    c *= in_;
                    c += lerp(PN_MIND, PN_GOLD, 0.5 * step(0.001, rich)) * 0.15 * exp(-1.7 * q * q) * (1 - 0.4 * in_);
                    if (rich < 0.001) c += (PN_MIND * 0.6 + 0.36) * 0.50 * exp(-q * q / 0.030);
                    return half4(c * on * _PnShow.x, 0);
                }

                float a;
                if (kind > 6.5)
                {
                    // a flat ring of grain: more than a body holds
                    float w = max(0.075, 1.3 * PnDot() / max(i.at.z * i.at.w, 1)), r = (q - 0.80) / w, g = PnHash(floor(float2(atan2(i.at.y, i.at.x) * 9 + i.more.w, q * 9)));
                    a = exp(-r * r) * (0.75 + 0.55 * g) + 0.10 * exp(-2.5 * q * q);
                    return half4(i.hue.rgb * a * on * _PnShow.x, 0);
                }

                if (kind > 5.5)
                {
                    // a machine: loose grain of matter that turns round a core of knowledge
                    float turn = atan2(i.at.y, i.at.x) + 6.2831853 * PnRun(0.05) * (1.4 - q), cells = 11;
                    float2 c = float2(turn * 3.2, q * cells);
                    float h = PnHash(floor(c) + i.more.w * 17), g = PnHash(floor(c * 1.7) + 5);
                    float3 body = (PN_MATTER * 0.95 + 0.03) * (0.25 + 1.1 * h * g) * (1 - smoothstep(0.80, 1.0, q + 0.12 * h)) * (0.45 + 0.8 * q);
                    float3 mind = (PN_MIND * 0.9 + 0.08) * (0.5 + 0.9 * g) * (1 - smoothstep(0.30, 0.56, q)) * 1.5;
                    return half4((body * smoothstep(0.35, 0.6, q) + mind) * on * _PnShow.x, 0);
                }

                if (kind < 2.5) a = max(0, exp(-4 * q * q) - 0.02);                                   // a soft glow
                else if (kind < 3.5) a = exp(-24 * q * q) + 0.10 * max(0, exp(-3.2 * q * q) - 0.05);  // a small light with its shine
                else if (kind > 4.5)
                {
                    // a ring that runs out over the water from where somebody stands in it
                    float w = max(0.022, 1.0 * PnDot() / max(i.at.z * i.at.w, 1)), r = (q - 0.93) / w;
                    a = exp(-r * r) * (0.45 + 0.55 * PnHash(floor(float2(atan2(i.at.y, i.at.x) * 34, 3))));
                }
                else
                {
                    // a ring one can take hold of, or that stands for what could be
                    float w = max(0.05, 1.1 * PnDot() / max(i.at.z * i.at.w, 1)), r = (q - 0.82) / w;
                    a = exp(-r * r) + i.more.y * exp(-q * q / 0.03);
                }

                return half4(i.hue.rgb * a * on * _PnShow.x, 0);
            }
            ENDHLSL
        }
    }
}
