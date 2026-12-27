// What is light on a law's stage: what falls through the air as money or rain, and the glow round gold.
Shader "Why/ChLawGrain"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawGrain"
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
            #include "ChLaw.hlsl"

            float4 _ClWords; // where the words at the top left end on the screen, to the right and below: nothing falls over them
            float4 _ClGrain; // nothing, how many grains fall, how many glows there are, the first column of the glows

            struct Attributes
            {
                float3 pos : POSITION; // which grain; its corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                    // on the grain; 0 round, 1 a streak, 2 a glow
                nointerpolation half3 colour : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Of(int i, int row) { return LOAD_TEXTURE2D_LOD(_ClFall, int2(i, row), 0); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                float show = _ClTime.y;
                if (show <= 0) return o;
                int i = (int)(v.pos.x + 0.5);
                float2 corner = v.pos.yz;
                float px, scale = ClPixels();
                float h1 = ChHash(float2(i, 1.1)), h2 = ChHash(float2(i, 2.3)), h3 = ChHash(float2(i, 3.7)), h4 = ChHash(float2(i, 5.9));
                float flip = _ProjectionParams.x < 0 ? -1 : 1;
                o.at.xy = corner;
                // the ground is facets (Why/ChLawGround): no grains of it are drawn any more
                if (i < (int)_ClGrain.y)
                {
                    int many = (int)_ClEarth.w;
                    if (many < 1) return o;
                    int g = (int)((uint)i % (uint)many);
                    float4 a = Of(g, 0), b = Of(g, 1), c = Of(g, 2), d = Of(g, 3);
                    if (h2 >= c.y) return o;
                    // down from where it comes, faster and faster, and thinner toward its end or broader
                    float speed = round(c.z * (0.75 + 0.5 * h3) * 4096) / 4096, s = frac(h1 + _ChShow.w * speed), s2 = saturate(s - c.w * (0.6 + 0.8 * h4));
                    // most of it in the middle, less and less toward its sides
                    float3 off = float3(ChHash(float2(i, 7.1)) + ChHash(float2(i, 10.9)) - 1, 0, 2 * ChHash(float2(i, 8.3)) - 1), p[2];
                    float at2[2] = { s, s2 };
                    // what is thrown rather than poured flies as high as it happens to
                    float3 bend = d.xyz * (c.w < 0.02 ? 0.25 + 0.95 * ChHash(float2(i, 9.7)) : 1);
                    for (int k = 0; k < 2; k++)
                    {
                        float x = at2[k], fall = lerp(x, x * x, 0.55), bow = 4 * x * (1 - x);
                        p[k] = lerp(a.xyz, b.xyz, float3(x, fall, x)) + bend * bow + off * lerp(a.w, b.w, x);
                    }

                    float4 here = ChainClip(p[0], px), there = ChainClip(p[1], px);
                    float2 h = here.xy / here.w, l = there.xy / there.w, on = 0.5 + 0.5 * float2(l.x, max(h.y * flip, l.y * flip)), way = (h - l) * _ScreenParams.xy * float2(1, flip);
                    float far = length(way);
                    way = far > 1e-3 ? way / far : float2(0, 1);
                    float2 across = float2(-way.y, way.x);
                    float broad = scale * d.w * (0.7 + 0.6 * h4), long_ = max(far, broad * 2);
                    float2 middle = 0.5 * (h + l), shift = way * corner.y * 0.5 * long_ + across * corner.x * broad;
                    o.positionCS = float4((middle + shift * 2 / _ScreenParams.xy * float2(1, flip)) * here.w, here.z, here.w);
                    o.at.z = 1;
                    float3 col = c.x > 2.5 ? CH_GLEAM_GOLD * 1.15 : ChTier((int)(c.x + 0.5));
                    o.colour = col * show * (0.35 + 0.9 * h4) * smoothstep(0, max(0.06, Of(g, 4).x), s) * smoothstep(1, 0.93, s) * 0.85 * smoothstep(-0.01, 0.05, max(on.x - _ClWords.x, _ClWords.y - on.y));
                    return o;
                }

                i -= (int)_ClGrain.y;
                {
                    float4 a = Of((int)_ClGrain.w + i, 0), c = Of((int)_ClGrain.w + i, 2);
                    if (c.y <= 0.002 || a.w <= 0) return o;
                    float4 clip = ChainClip(a.xyz, px);
                    clip.xy += corner * a.w * px * 2 / _ScreenParams.xy * float2(1, flip) * clip.w;
                    o.positionCS = clip;
                    o.at.z = 2;
                    float3 col = c.x > 2.5 ? CH_GLEAM_GOLD : ChTier((int)(c.x + 0.5));
                    o.colour = col * c.y * show * (0.94 + 0.06 * ChSway(i * 0.3, 6));
                    return o;
                }
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.at.xy;
                if (i.at.z > 1.5)
                {
                    float r = dot(q, q);
                    return half4(i.colour * pow(saturate(1 - r), 4), 0);
                }

                if (i.at.z > 0.5) return half4(i.colour * exp(-q.x * q.x * 3.5) * saturate(0.55 + 0.45 * q.y) * smoothstep(1, 0.8, abs(q.y)), 0);
                return half4(i.colour * smoothstep(1, 0.35, length(q)), 0);
            }
            ENDHLSL
        }
    }
}
