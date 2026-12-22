// What moves over the frontier, and the paths it takes: packets between two places of the lands (money, goods, attention,
// force) and thin threads. Both ends are places of tiles, so a flow stays on the ground in every year and at every zoom.
Shader "Why/FrFlow"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Boost ("Brightness", Float) = 1
        _Gold ("How much of what is gold shows", Range(0, 1)) = 1
        _Cover ("How much of what lies behind it hides, against its light (0: light adds up)", Range(0, 4)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrFlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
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

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float _Boost;
                float _Gold;
                float _Cover;
                float _SrcBlend;
                float _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 a : POSITION;      // from: tile, u, v (2025 size), steps (-99: on the ground)
                float4 b : TEXCOORD0;     // to
                float4 t : TEXCOORD1;     // place on the path 0..1 (a packet's at time 0), laps a second, size px, size in world units
                float4 q : TEXCOORD2;     // rise (0 straight, 1 along the ground then up, 2 down then along the ground, 3 along the ground), arc in steps, bow in world units, clearance in steps
                float4 c : TEXCOORD3;     // corner x; corner y (a thread: how far aside it runs, in world units; a river: how loose it hangs, 0..1); kind (0 dot, 1 streak, 2 thread, 3 river); pulses a second along it (a packet: how far aside it goes)
                float4 color : COLOR;     // colour, brightness; a river has what it carries instead: the shares of matter and of life, and the tier it shows while it is thin
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;    // corner, kind, half length against half width
                float2 along : TEXCOORD1; // place on the path, pulses
                float shine : TEXCOORD2;  // a river's brightness
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 End(float4 e)
            {
                int tile = (int)round(e.x);
                float2 m = e.yz * _FrTile[tile].w;
                float steps = e.w;
                if (steps < -50)
                {
                    float2 r = FrRank(tile, m, FrPixelNear(_FrTile[tile].xy + m));
                    steps = FrGroundSteps((int)round(_FrZone[tile].x), r.x);
                }
                return FrPlace(tile, m, steps);
            }

            float3 Along(float s, float3 a, float3 b, Attributes v)
            {
                float3 p = lerp(a, b, s);
                float mid = 4 * s * (1 - s);
                float2 d = b.xz - a.xz;
                float l = max(length(d), 1e-5);
                p.xz += float2(-d.y, d.x) / l * (v.q.z * mid);
                p.y += FrHeight(v.q.y) * mid;
                int rise = (int)round(v.q.x);
                if (rise > 0)
                {
                    int tile = (int)round(v.a.x);
                    float2 r = FrRank(tile, p.xz - _FrTile[tile].xy, FrPixelNear(p.xz));
                    float ground = max(0, FrHeight(FrGroundSteps((int)round(_FrZone[tile].x), r.x)));
                    float w = rise == 1 ? smoothstep(0.45, 1.0, s) : rise == 2 ? 1 - smoothstep(0.0, 0.55, s) : 0;
                    float high = rise == 1 ? b.y : a.y;
                    p.y = lerp(ground, max(high, ground), w) + FrHeight(v.q.w) * (0.35 + 0.65 * mid);
                }
                return p;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 a = End(v.a), b = End(v.b);
                int kind = (int)round(v.c.z);
                float s = kind >= 2 ? v.t.x : frac(v.t.x + v.t.y * _FrShow.w);
                float3 p = Along(s, a, b, v);
                float e = 0.012;
                bool line_ = kind >= 2;   // a ribbon is cut into ways that run on past their ends
                float3 n = Along(line_ ? s + e : min(s + e, 1), a, b, v), l = Along(line_ ? s - e : max(s - e, 0), a, b, v);
                float4 c = TransformWorldToHClip(TransformObjectToWorld(p));
                float4 cn = TransformWorldToHClip(TransformObjectToWorld(n)), cl = TransformWorldToHClip(TransformObjectToWorld(l));
                if (c.w < 1e-4)
                {
                    o.posCS = float4(0, 0, -10, 1);
                    return o;
                }
                float2 scr = _ScreenParams.xy * 0.5;
                float2 dir = cn.xy / max(cn.w, 1e-4) * scr - cl.xy / max(cl.w, 1e-4) * scr;
                float dl = length(dir);
                dir = dl > 1e-3 ? dir / dl : float2(1, 0);
                float2 side = float2(-dir.y, dir.x);
                float pxPerUnit = abs(UNITY_MATRIX_P[1][1]) * scr.y / c.w;
                float size = max(v.t.z * FrDots() + v.t.w * pxPerUnit, 0.6);
                float2 off;
                float stretch = 1;
                if (kind == 3) off = side * v.c.x * size;   // twice as wide as the river: room for its glow
                else if (kind == 2) off = side * (v.c.x * size * 0.5 + v.c.y * pxPerUnit);
                else
                {
                    stretch = kind == 1 ? 3.2 : 1;
                    off = dir * v.c.x * size * stretch + side * (v.c.y * size + v.c.w * pxPerUnit);
                }
                c.xy += off / scr * c.w;
                #if UNITY_REVERSED_Z
                c.z += 1.5e-4 * c.w;
                #else
                c.z -= 1.5e-4 * c.w;
                #endif
                o.posCS = c;
                // packets come up at the source and go down at the goal
                float ends = kind >= 2 ? 1 : smoothstep(0, 0.06, s) * (1 - smoothstep(0.93, 1, s));
                int ta = (int)round(v.a.x), tb = (int)round(v.b.x);
                float light = max(_FrZone[ta].y, _FrZone[tb].y);
                float haze = 1 - FrHaze(TransformObjectToWorld(p));
                if (kind != 3 && v.color.r > 0.5 && v.color.g > 0.4 && v.color.b < 0.5) light *= _Gold;
                o.color = float4(kind == 3 ? v.color.rgb : v.color.rgb * v.color.a * _Boost, _Alpha * ends * light * haze * _FrShow.x);
                o.uv = float4(v.c.xy, kind, kind == 3 ? size / FrDots() : stretch);
                o.shine = v.color.a * _Boost;
                o.along = float2(s, v.c.w);
                return o;
            }

            // The grains a current is made of, n side by side and up to 2 m in one way unit, in points of the screen. Loose: a head with a short tail, off
            // its lane, large or small. Dense: small, alike and close. Those in between come up with "closer", so that none jumps as one comes near.
            // m goes with the powers of two and way may jump by whole numbers, as the clock does.
            float Grains(float v, float n, float run, float m, float closer, float px, float unit, float loose, int t)
            {
                float x = v * n, id = floor(x), y = (run + FrHash((int)id, t, (uint)n)) * 2 * m, g = floor(y), turn = g - 2 * m * floor(g / (2 * m)), cell = unit / (2 * m);
                int k = (int)(turn * 2048 / m);
                float own = FrHash(k, (int)id, (uint)n * 3 + t), other = FrHash(k, (int)id, (uint)n * 5 + t + 40);
                float2 q = float2((x - id - 0.5 - 0.7 * loose * (own - 0.5)) * px / n, (y - g - lerp(0.5, 0.74, loose) - 0.3 * (other - 0.5)) * cell);
                float r = lerp(1.35 + 0.5 * own, 1.1 + 1.7 * own * own, loose);
                if (q.y < 0) q.y *= r / lerp(r, clamp(0.36 * cell, r, 5 * r), loose);
                return (0.5 + 0.5 * other) * exp(-dot(q, q) / (r * r)) * lerp(1, closer, turn - 2 * floor(0.5 * turn));
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a;
                float3 rgb = i.color.rgb;
                if (i.uv.z > 2.5)
                {
                    // A river of several kinds: red, green and blue currents side by side, each as wide as its share and dark at its edges, so that no
                    // pixel has a colour of nobody's. While it is thin it has one colour, its own; wider, it opens into them. What hangs loose is a flight
                    // of grains, wide, with night between them; what is dense is a crowd of them, close, between two banks. From afar one is dotted, one a line.
                    float2 share = i.color.rg;
                    bool flies = i.uv.y > 0.01;
                    float loose = flies ? 1 : 0, spread = flies ? 1.6 : 1, own = i.color.b, x = 2 * i.uv.x / spread, u = clamp(0.5 + 0.5 * x, 1e-3, 0.999), wide = i.uv.w * spread, open = smoothstep(15, 28, wide);
                    float2 cut = lerp(own < 0.5 ? 1 : own < 1.5 ? float2(0, 1) : 0, float2(share.x, share.x + share.y), open);
                    int t = u < cut.x ? 0 : u < cut.y ? 1 : 2;
                    float2 bed = t == 0 ? float2(0, cut.x) : t == 1 ? cut : float2(cut.y, 1);
                    float room = max(bed.y - bed.x, 1e-3), v = saturate((0.5 + 0.5 * x - bed.x) / room), px = max(room * wide, 1), d = 2 * v - 1, way = i.along.x * 12;
                    float hump = saturate(1 - d * d), unit = 1 / max(fwidth(way) * FrDots(), 1e-6);
                    float many = log2(clamp(px / (flies ? 9 : 4.5), 1, 15.9)), n = exp2(floor(many)), every = log2(clamp(unit / (flies ? 24 : 9), 1, 1000)), m = exp2(floor(every));
                    float run = way - _FrShow.w * i.along.y, closer = smoothstep(0.4, 1, frac(every));
                    float grains = lerp(Grains(v, n, run, m, closer, px, unit, loose, t), Grains(v, 2 * n, run, m, closer, px, unit, loose, t), smoothstep(0.5, 1, frac(many)));
                    if (flies) a = lerp(0.10, 0.04, smoothstep(3, 14, px)) * hump + 1.25 * grains * saturate(4 * hump);
                    else
                    {
                        float bank = exp(-pow((abs(x) - 0.94) / max(0.03, 1.1 / wide), 2));
                        a = lerp(0.9 * hump, (0.13 + 0.8 * grains) * saturate(3 * hump) + 0.30 * bank, smoothstep(5, 13, wide));
                    }
                    float3 c = FrTierLight(t);
                    rgb = lerp(dot(c, float3(0.25, 0.55, 0.20)).xxx, c, 0.88) * i.shine;
                }
                else if (i.uv.z > 1.5)
                {
                    a = saturate(1.6 - 1.6 * abs(i.uv.x));
                    // light running along a thread shows which way it goes
                    if (i.along.y != 0)
                    {
                        float ph = frac(i.along.x * 3 - _FrShow.w * i.along.y);
                        a *= 0.55 + 1.3 * exp(-ph * 7) * smoothstep(0, 0.06, ph); // a soft front
                    }
                }
                else if (i.uv.z > 0.5)
                {
                    // a streak: bright head, fading tail
                    float head = saturate(1.3 - 1.3 * length(float2(max(0, i.uv.x - 0.55) * i.uv.w, i.uv.y)));
                    a = head * saturate(0.55 + 0.55 * i.uv.x) * saturate(1.2 - abs(i.uv.y));
                    a *= a;
                }
                else a = saturate(1.35 - 1.35 * dot(i.uv.xy, i.uv.xy));
                clip(a - 0.004);
                a *= i.color.a;
                return float4(rgb * a, saturate(_Cover * a * max(rgb.r, max(rgb.g, rgb.b))));
            }
            ENDHLSL
        }
    }
}
