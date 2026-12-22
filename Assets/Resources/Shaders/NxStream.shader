// The small streams of "What next": causes that run into an arm or leave it, what somebody said would come, and the two rivers of a
// stop of the past, side by side: what the engine said would be lost, and what was. NextStreams.cs says where each one runs.
Shader "Why/NxStream"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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
            #include "WhyNext.hlsl"

            struct Attributes
            {
                float3 who : POSITION;      // stream, corner, its rank among the stream's grains 0 to 1
                float4 way : TEXCOORD0;     // place along, three chances
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                half4 light : TEXCOORD1;    // colour, 1: a glow
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // what holds a thing back: as bright as what lifts it, but without colour
            static const float3 ASH = float3(0.36, 0.40, 0.47);

            float4 Of(int stream, int what) { return LOAD_TEXTURE2D_LOD(_NxWay, int2(what, stream), 0); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int s = (int)(v.who.x + 0.5);
                float4 tiers = Of(s, 4), more = Of(s, 5);
                float light = Of(s, 2).w;
                if (light <= 0.003 || v.who.z > more.z) return o;
                bool loose = Of(s, 3).w > 0.5;

                // the first ones are soft lights the same way apart along it: together a glow
                bool star = more.w > 1.5 && more.w < 2.5, white = more.w > 2.5, glow = v.who.z < 0;
                float t = glow ? -v.who.z : frac(v.way.x + tiers.w * _NxShow.w), r, r2, pixels, pixels2;
                float3 along, along2, p = NxStreamAt(s, t, along, r), eye = normalize(NxEye() - p);
                float comes = NxComes(more.x, t), size;
                float2 corner = v.who.y < 0.5 ? float2(-1, -1) : v.who.y < 1.5 ? float2(-1, 3) : float2(3, -1), px;
                float4 clip;
                r *= lerp(0.6, 1, comes);
                light *= star ? 1 : comes * smoothstep(1, 1 - max(1e-3, more.y), t);
                float fibres = NxFibres(s), fibre = floor(v.way.y * fibres);
                int kin = (int)round(Of(s, 6).w);
                if (glow)
                {
                    if (r < 0.02 || white || star && -v.who.z > 0.05) return o;
                    float apart = distance(NxStreamAt(s, min(1, t + 0.02), along2, r2), p) / 0.02 / 24;
                    r = star ? 0.24 : loose ? 1.05 * r + 0.06 : r + 0.20;
                    // longer where the next one is further off: a thin one is no row of beads
                    float far = star ? r : max(r, 1.35 * apart);
                    light *= star ? 0.05 : (loose ? 0.060 : 0.085) * min(1.5, apart / far);
                    clip = NxClip(p, pixels);
                    float2 dir = NxAlong(clip, NxClip(p + along * 0.03, pixels2));
                    px = (dir * corner.x * far + float2(-dir.y, dir.x) * corner.y * r) * pixels;
                }
                else
                {
                    // solid water keeps to the skin in threads, loose grain fills the round
                    float own = NxHash(float2(100 + kin, fibre)), turn = loose ? v.way.y : (NxThreadAt(fibre, 100 + kin) + 0.2 * (v.way.z - 0.5)) / fibres, run = NxRuns(s, p.x);
                    float3 n = NxRound(along, turn + (loose ? 0 : NxTurned(s, p.x)));
                    p += n * r * (loose ? sqrt(v.way.z) * (1 + 0.25 * step(0.93, v.way.w)) : 1 + 0.06 * step(0.93, v.way.w));
                    if (star)
                    {
                        // where somebody said it would be: a small ball of light, bright in its middle
                        float far = v.way.x * v.way.x * (v.way.w > 0.8 ? 2.4 : 1);
                        p = Of(s, 0).xyz + normalize(v.way.yzw * 2 - 1 + 1e-3) * far * Of(s, 0).w;
                        light *= exp(-1.8 * far) * (0.8 + 0.3 * sin(6.2831853 * (v.way.y + 120.0 / 4096 * _NxShow.w)));
                    }
                    else if (loose) light *= 0.70 * (0.7 + 0.4 * sin(6.2831853 * (v.way.w + 90.0 / 4096 * _NxShow.w * (1 + floor(3 * v.way.z)))));
                    else light *= NxLit(n, eye) * (0.45 + 2.2 * own * own) * step(-0.25, dot(n, eye)) * (0.8 + 0.6 * NxWander(run, 31 * (100 + kin) + fibre));

                    clip = NxClip(p, pixels);
                    float2 dir = NxAlong(clip, NxClip(p + along * 0.03, pixels2));
                    // no two alike
                    float some = frac(v.way.z * 53.1);
                    size = max(1.1 * NxDots(), 0.0088 * pixels) * (loose ? (some > 0.975 ? 1.8 : some > 0.84 ? 1.25 : 0.88) : 0.8 + 0.45 * v.way.w);
                    if (loose) light *= some > 0.975 ? 1.7 : some > 0.84 ? 1.3 : 0.85;
                    px = dir * corner.x * size * (loose ? 1.1 : 3) + float2(-dir.y, dir.x) * corner.y * size;
                }

                light *= NxUnder(NxUp(p));
                if (light <= (glow ? 0.0005 : 0.004)) return o;
                clip.xy += px / (_ScreenParams.xy * 0.5) * clip.w;
                if (star)
                {
                    // it stands where it was said to stand, and no other arm hides it
                    float4 near = TransformObjectToHClip(p + eye * 1.6);
                    clip.z = near.z / near.w * clip.w;
                }

                float share = loose ? v.way.w : NxShare(kin, fibre);
                float3 tier = share < tiers.x ? NX_MATTER : share < tiers.y ? NX_LIFE : share < tiers.z ? NX_MIND : NX_GOLD;
                o.positionCS = clip;
                o.corner = corner;
                if (glow) tier = NxMost(tiers.xyz);
                // what falls off an arm leaves it in its colours; on the way down one grain after the other goes out to ash. A line without tiers is steel
                if (star) tier = 1;
                else if (white) tier = float3(0.80, 0.86, 1);
                else if (more.w > 0.5) tier = tiers.z <= 0 ? float3(0.30, 0.41, 0.58) : loose ? lerp(0.42 * tier, float3(0.085, 0.10, 0.13), step(frac(v.way.w * 7.31), smoothstep(0.08, 0.55, t))) : ASH;

                o.light = half4(tier * light, glow ? 1 : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float a = exp(-3.2 * dot(i.corner, i.corner)) - 0.04;
                clip(a);
                // a faint glow would show steps: a little noise hides them
                a *= lerp(1, 0.75 + 0.5 * frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))), i.light.w);
                return half4(i.light.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
