// What is light on a law's stage: the grains of its ground, what falls through the air as money or rain, and the glow round gold.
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
            float4 _ClGrain; // how many grains the ground has, how many fall, how many glows there are, the first column of the glows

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
                int feet = (int)_ClFeet.y;
                if (i < feet)
                {
                    // grass and crumbs of earth along the roots of everything large that stands here
                    int large = max(1, (int)_ClFeet.x), who = (int)((uint)i % (uint)large);
                    ClPlant p = ClPlantOf(who);
                    if (_ClEarth.z <= 0 || p.there <= 0.01 || h4 * feet > 4600 * p.r0 * large) return o;
                    float a = 3.14159 * (1.5 + 1.3 * (h1 - 0.5)), own = frac(h4 * 50), more = frac(h3 * 50);
                    bool grass = more < 0.66;
                    float high = grass ? 0.008 + 0.030 * h3 * h3 : 0.002;
                    float3 at = p.foot + ClSide(a) * float3(1, 1, 0.5) * ClBroad(p, who, 0, a) * min(1, p.there) * (1.0 + 0.8 * h2 * h2 * h2) + float3(0, high, -0.012);
                    float strength = (0.16 + 0.80 * own * own) * p.there * (1 - 0.6 * ClShade(at)) * (1 - 0.5 * h2 * h2 * h2) * ClDeep(at.y);
                    o.colour = ((grass ? CH_LIFE * 0.8 : CH_MATTER) * strength + CH_GLEAM_GOLD * ClGolden(at, float3(0, 1, 0)) * (0.10 + 0.6 * own) * ClDeep(at.y)) * show;
                    float4 clip = ChainClip(at, px);
                    clip.xy += corner.yx * (scale * (0.75 + 0.5 * own) + float2(0, high * px)) * 2 / _ScreenParams.xy * float2(1, flip) * clip.w;
                    o.positionCS = clip;
                    return o;
                }

                i -= feet;
                if (i < (int)_ClGrain.x)
                {
                    // the ground: a green skin over red earth that lies in layers, cut open toward the viewer
                    float side = 2 * h1 - 1, edge = 1 - smoothstep(0.62, 1, abs(side)), wide = 1;
                    bool skin = h3 < 0.20, under = h3 > 0.58;
                    float3 at = float3(side * _ClEarth.x, 0, 0);
                    float strength, own = frac(h3 * 50);
                    if (skin)
                    {
                        at.z = -0.24 + 0.03 * h2;
                        at.y = 0.007 * (h4 - 0.4) + 0.004 * sin(at.x * 7);
                        strength = (0.45 + 0.75 * own) * edge;
                    }
                    else if (under)
                    {
                        // the deeper, the thinner and darker
                        float layer = floor(pow(h2, 1.35) * 7), deep = layer / 7;
                        at.z = -0.24;
                        at.y = -0.018 - 0.245 * deep + (0.006 + 0.007 * deep) * sin(at.x * (3.1 + layer) + layer * 9) + 0.007 * (h4 - 0.5) + (own > 0.8 ? 0.03 * (h4 - 0.5) : 0);
                        strength = (0.16 + 0.75 * own * own) * edge * (1 - 0.80 * deep);
                        wide = 2.2 + 2.6 * h4;
                    }
                    else
                    {
                        at.z = lerp(-0.22, _ClEarth.y, h2 * h2 * 0.5 + h2 * 0.5);
                        at.y = 0.010 * own + 0.004 * sin(at.x * 7 + at.z * 5);
                        strength = (0.13 + 0.50 * h4 * h4) * edge * (1 - 0.6 * h2);
                    }

                    // where the wood grows and one goes up with it the ground is left behind
                    strength *= _ClEarth.z * smoothstep(-0.45, 0, _ClMoves.x);
                    bool green = skin || !under && own < 0.55;
                    if (_ClRift.y > 0)
                    {
                        float off = at.x - _ClRift.x;
                        at.x += sign(off) * _ClRift.y * exp(-abs(off) / (3 * _ClRift.y));
                        at.y -= 0.5 * _ClRift.y * exp(-abs(off) / (0.8 * _ClRift.y)) * (under ? 0.2 : 1);
                        strength *= 1 + 2.4 * exp(-abs(off) / (1.6 * _ClRift.y)) * saturate(_ClRift.y * 30);
                    }

                    at.y += ClGround(at.x).x * (under ? exp(at.y * 5) : 1) + _ClMoves.x;
                    if (strength <= 0.01) return o;
                    float golden = ClGolden(at, float3(0, 1, 0)) * (under ? 0.25 : 1);
                    strength *= 1 - 0.75 * ClShade(at) * (under ? 0.4 : 1);
                    float3 col = green ? CH_LIFE * 0.8 : CH_MATTER;
                    o.colour = (col * strength + CH_GLEAM_GOLD * golden * (0.25 + 1.3 * h4)) * show;
                    float4 clip = ChainClip(at, px);
                    float size = scale * (0.80 + 0.55 * h4) + 0.0012 * px * h4;
                    clip.xy += corner.yx * float2(wide, 1) * size * 2 / _ScreenParams.xy * float2(1, flip) * clip.w;
                    o.positionCS = clip;
                    return o;
                }

                i -= (int)_ClGrain.x;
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
