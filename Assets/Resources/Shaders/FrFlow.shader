// What moves over the frontier, and the paths it takes: packets between two places of the lands (money, goods, attention,
// force) and thin threads. Both ends are places of tiles, so a flow stays on the ground in every year and at every zoom.
Shader "Why/FrFlow"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Boost ("Brightness", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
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
                float _SrcBlend;
                float _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 a : POSITION;      // from: tile, u, v (2025 size), steps (-99: on the ground)
                float4 b : TEXCOORD0;     // to
                float4 t : TEXCOORD1;     // place on the path 0..1 (a packet's at time 0), laps a second, size px, size in world units
                float4 q : TEXCOORD2;     // rise (0 straight, 1 along the ground then up, 2 down then along the ground, 3 along the ground), arc in steps, bow in world units, clearance in steps
                float4 c : TEXCOORD3;     // corner x, corner y, kind (0 dot, 1 streak, 2 thread), pulses a second along a thread
                float4 color : COLOR;     // colour, brightness
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;    // corner, kind, half length against half width
                float2 along : TEXCOORD1; // place on the path, pulses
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
                float s = kind == 2 ? v.t.x : frac(v.t.x + v.t.y * _FrShow.w);
                float3 p = Along(s, a, b, v);
                float e = 0.012;
                float3 n = Along(min(s + e, 1), a, b, v), l = Along(max(s - e, 0), a, b, v);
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
                if (kind == 2) off = side * v.c.x * size * 0.5;
                else
                {
                    stretch = kind == 1 ? 3.2 : 1;
                    off = dir * v.c.x * size * stretch + side * v.c.y * size;
                }
                c.xy += off / scr * c.w;
                #if UNITY_REVERSED_Z
                c.z += 1.5e-4 * c.w;
                #else
                c.z -= 1.5e-4 * c.w;
                #endif
                o.posCS = c;
                // packets come up at the source and go down at the goal
                float ends = kind == 2 ? 1 : smoothstep(0, 0.06, s) * (1 - smoothstep(0.93, 1, s));
                int ta = (int)round(v.a.x), tb = (int)round(v.b.x);
                float light = max(_FrZone[ta].y, _FrZone[tb].y);
                float haze = 1 - FrHaze(TransformObjectToWorld(p));
                o.color = float4(v.color.rgb * v.color.a * _Boost, _Alpha * ends * light * haze * _FrShow.x);
                o.uv = float4(v.c.xy, kind, stretch);
                o.along = float2(s, v.c.w);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a;
                if (i.uv.z > 1.5)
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
                return float4(i.color.rgb, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
