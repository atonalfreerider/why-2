// The mountain of causes: every body a pool of money with an uneven shore and the rock under it, dark and solid, with the light of the
// work done there on it as grains: mind on top, life in the middle, matter at the base. What is kept beyond the ordinary lies in the
// middle of the pool, on the same scale, in gold. Built by ChainMountain.cs.
Shader "Why/ChRock"
{
    Properties
    {
        _Walls ("Light on the walls", Float) = 1
        _Water ("Light on the water", Float) = 1
        _Shade ("Light that shows the rock itself", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyMountain.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Walls;
                float _Water;
                float _Shade;
            CBUFFER_END

            struct Attributes
            {
                float3 at : POSITION;       // direction, steps under the shore (-1: the shore itself, -2: the middle of the water), node
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 rock : TEXCOORD0;    // from the middle, sideways and in depth; steps fallen; the way over the surface from the shore
                float4 up : TEXCOORD1;      // where the surface looks, and its height
                nointerpolation float4 works : TEXCOORD2;   // matter, life, mind; how bright
                nointerpolation float4 pool : TEXCOORD3;    // radius, the part that is gold, how much still runs, node
                nointerpolation float4 phase : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                ChNode n = ChainNode((int)(v.at.z + 0.5));
                ChPool b = ChPoolOf(n);
                float drop = 0, e = -b.r;
                float3 p = b.at;
                if (v.at.y > -1.5) p = ChRockAt(b, n.phase, v.at.x, v.at.y, drop, e);
                float w = saturate(frac(max(v.at.y, 0)) / _ChRock.z), steep = 6 * w * (1 - w) * _ChRock.x / (_ChRock.z * _ChRock.y);
                o.positionCS = TransformObjectToHClip(p);
                if (b.at.y < 0 || _ChShow.x * n.glow < 0.003) o.positionCS = float4(2, 2, 2, 1);
                o.rock = float4(p.xz - b.at.xz, drop, drop * _ChRock.x + e);
                o.up = float4(normalize(float3(sin(v.at.x) * steep, 1, -cos(v.at.x) * steep)), p.y);
                o.works = float4(n.works, n.glow * _ChShow.x);
                o.pool = float4(b.r, n.gold, b.left, v.at.z);
                o.phase = n.phase;
                return o;
            }

            // ripples: long to the side, slow
            float Ripple(float2 p, float own)
            {
                float t = _ChShow.w / 4096.0;
                float a = SAMPLE_TEXTURE2D(_ChNoise, sampler_LinearRepeat, p * float2(0.13, 0.28) + float2(own * 0.37 + 37 * t, own * 0.71)).r;
                float b = SAMPLE_TEXTURE2D(_ChNoise, sampler_LinearRepeat, p * float2(0.36, 0.78) + float2(own * 0.13 - 61 * t, own * 0.29)).r;
                return saturate((0.6 * a + 0.4 * b) * 11);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(i.up.w);
                float2 at = i.rock.xy;
                float drop = i.rock.z, r = i.pool.x, left = i.pool.z, own = i.pool.w, bright = i.works.w;
                float a = atan2(at.x, -at.y), far = length(at), shore = r * ChOutline(i.phase, a), px = max(fwidth(far), 1e-6);
                int most = ChMain(i.works.xyz);
                float3 tier = ChTier(most), c;
                if (far < shore && drop < 0.01)
                {
                    // the water: what still runs has drawn back to the low side of its bed
                    float grown = sqrt(left);
                    float2 q = at + float2(0, 0.9 * (1 - grown) * r);
                    float qa = atan2(q.x, -q.y), edge = max(r * grown, 1e-5) * ChOutline(i.phase, qa), u = length(q) / edge;
                    float back = saturate(0.5 - 0.5 * cos(qa) * u), k = edge / px;
                    float2 fine = max(abs(ddx(at)), abs(ddy(at)));
                    if (u < 1 && left > 0.02)
                    {
                        float gold = sqrt(saturate(i.pool.y / max(left, 1e-3) - (1 - left) / max(left, 1e-3)));
                        float3 deep = tier * (0.010 + 0.030 * back * back);
                        float grains = ChGrains(at, fine, 0.45, own * 7.1);
                        float lie = 0.05 + 0.55 * pow(Ripple(at, own), 1.5) * (0.35 + 0.65 * back) + 0.22 * exp(-(1 - u) * k / 5);
                        c = deep + tier * grains * lie;
                        if (u < gold) c = CH_GOLD * (0.05 + ChGrains(at, fine, 0.8, own * 3.3) * (0.55 + 0.6 * exp(-(gold - u) * k / 3)));
                        // the shore line, brighter toward the viewer
                        c += tier * (0.62 + 0.38 * cos(qa)) * 1.3 * smoothstep(1.6, 0.6, (1 - u) * k);
                    }
                    else c = tier * 0.004;
                    c *= bright * _Water;
                }
                else
                {
                    float3 up = normalize(i.up.xyz);
                    float lit = saturate(-0.5 * up.z + 0.75 * up.y), near = exp(-0.9 * drop);
                    c = float3(0.0006, 0.0007, 0.0011) + float3(0.30, 0.34, 0.50) * 0.0065 * _Shade * lit * sqrt(saturate(i.up.w / 1.2)) * (0.25 + 0.75 * exp(-0.30 * drop));
                    c += tier * 0.0035 * near * bright * _Shade;
                    // grains: thick on the first step, below it only dust
                    float2 on = float2(a * (r + 0.3), i.rock.w), fine = max(abs(ddx(on)), abs(ddy(on)));
                    fine.x = min(fine.x, 0.2);
                    float rib = SAMPLE_TEXTURE2D(_ChNoise, sampler_LinearRepeat, float2(a * (r + 0.3) * 0.62 + own * 0.17, i.rock.w * 0.07 + own * 0.41)).r;
                    float much = drop < 1.02 ? 1 : 0.55 * exp(-0.55 * (drop - 1)) + 0.03;
                    float strong = (drop < 1.02 ? 0.16 : 0.10 * exp(-0.5 * (drop - 1))) * (0.30 + 0.70 * saturate(rib * 9 + 0.25)) * (1 - 0.55 * up.y * step(0.5, drop));
                    c += ChTier(ChLayer(i.works.xyz, drop)) * ChGrains(on, fine, 0.6 * much, own * 5.3 + 2) * strong * 1.6 * bright * _Walls;
                }

                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
