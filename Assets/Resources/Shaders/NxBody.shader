// The dark bodies under the grains of "What next": they hide what lies behind them, take a little light on their skin, and have an
// outline; a thin one glows by itself, so that it is as solid as a thick one. The river, cut open where the curtain stands, a round arm
// for every strand as far as reality has run, and the small streams that are solid.
Shader "Why/NxBody"
{
    Properties
    {
        _Grow ("Outline in pixels (0: the body itself)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyNext.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Grow;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float3 none : POSITION;
                float4 at : TEXCOORD0;      // strand (-1: the river, 100 on: a small stream), place along, turns round, 0 the skin or 1 to 2 from the cut's edge in
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 p : TEXCOORD0;       // place, strand
                float4 n : TEXCOORD1;       // skin's direction, what is left of it here
                float3 r : TEXCOORD2;       // the river: height in its round -1 to 1, year, on the cut; an arm: how strongly it burns
                float4 q : TEXCOORD3;       // how much it glows by itself, how much light is left; turns round it, place along with the current
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // what has gone dark hides nothing: the body dissolves as its light goes, its line before it, or the far side of the line would show
            float Left(float light) { return _Grow > 0 ? smoothstep(0.45, 0.85, light) : smoothstep(0, 0.4, light); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int s = (int)round(v.at.x);
                float sn = sin(6.2831853 * v.at.z), cs = cos(6.2831853 * v.at.z), thick;
                float3 p, n;
                o.q = float4(0.10, 1, v.at.z, 0);
                if (s >= 100)
                {
                    float light = LOAD_TEXTURE2D_LOD(_NxWay, int2(2, s - 100), 0).w, loose = LOAD_TEXTURE2D_LOD(_NxWay, int2(3, s - 100), 0).w;
                    if (light < 0.01 || loose > 0.5) return o;
                    float4 more = LOAD_TEXTURE2D_LOD(_NxWay, int2(5, s - 100), 0);
                    float3 along;
                    p = NxStreamAt(s - 100, v.at.y, along, thick);
                    // it comes out of the dark, and ends in a round head, or cut open; a thick one goes on into the dark, and so does one that
                    // ends softly. Its skin turns with the water
                    float soft = more.y <= 0 ? 0 : NxThick(s - 100) ? 1 : saturate((more.y - 0.05) / 0.15);
                    float head = more.y <= 0 ? 0 : saturate((v.at.y - 1 + more.y) / more.y) * (1 - soft), comes = NxComes(more.x, v.at.y), in01 = saturate(v.at.w - 1);
                    o.q.z = v.at.z - NxTurned(s - 100, p.x);
                    o.q.w = NxRuns(s - 100, p.x);
                    thick *= lerp(0.6, 1, comes) * sqrt(saturate(1 - head * head));
                    n = NxRound(along, v.at.z);
                    p += 0.97 * thick * (1 - in01) * n;
                    if (v.at.w > 0.5) n = normalize(lerp(n, along, v.at.w >= 1 ? 1 : 0));
                    o.r = float3(cs * thick * (1 - in01), sn * thick * (1 - in01), v.at.w >= 1 ? 1 : 0);
                    // where it has gone dark it hides nothing
                    float lit = comes * (soft > 0 ? lerp(1, smoothstep(1, 1 - more.y, v.at.y), soft) : 1);
                    o.n.w = min(1, 1.4 * light) * Left(lit);
                    o.q.y = min(1.2, light) * lit;
                }
                else if (s < 0)
                {
                    float x = lerp(_NxEnds.x, _NxTime.x, v.at.y), in01 = saturate(v.at.w - 1);
                    NxRiver r = NxRiverAt(x);
                    // it fades in and out with its grains, and pales before the first year that was measured
                    float thin = NxThin(x);
                    thick = r.radius * 0.985;
                    n = float3(0, sn, -cs);
                    p = float3(x, _NxEnds.z + r.bed.x, r.bed.y) + thick * (1 - in01) * n;
                    if (v.at.w > 0.5) n = normalize(lerp(n, float3(1, 0, 0), v.at.w >= 1 ? 1 : 0));
                    o.r = float3(sn * (1 - in01), r.year, v.at.w >= 1 ? 1 : 0);
                    o.n.w = _NxRun.w * thin;
                    o.q.y = exp(-0.55 * r.early) * thin;
                    o.q.w = 0.9 * x - 0.31 * _NxShow.w;
                }
                else
                {
                    if (s >= (int)(_NxRun.z + 0.5)) return o;
                    NxStrand k = NxLoad(s);
                    float front = NxFront(k);
                    if (front < 0.02 || k.there < 0.5) return o;
                    // the last rings close a round head where reality has come to
                    float round0 = min(NxArmAt(2 * s + 1, front / _NxTime.w).z / _NxTime.y, 0.5 * front), last = saturate((v.at.y - 0.88) / 0.12);
                    float h = v.at.y < 0.88 ? v.at.y / 0.88 * (front - round0) : front - round0 * (1 - sin(1.5707963 * last));
                    float thin = NxThin(_NxTime.x + h * _NxTime.y), part, ahead = h / _NxTime.w;
                    float3 lane = NxLaneAt(k, ahead, part);
                    float4 run = NxArmAt(2 * s + 1, ahead);
                    float2 round2 = NxCut(k, run.z, part) * 0.965 * cos(1.5707963 * last);
                    n = normalize(float3(0, sn * round2.y, -cs * round2.x) + 1e-5);
                    p = lane + float3(0, run.x + round2.x * sn, -round2.y * cs);
                    // one that has stepped back hides nothing, nor does one that has gone dark
                    float ending = NxEnding(k, h);
                    o.n.w = _NxRun.y * _NxRun.w * smoothstep(0.06, 0.5, k.glow) * thin * Left(ending);
                    thick = lerp(k.high, run.z, part);
                    // what left its cloud burns, what held steps back
                    float burn = NxBurn(k, h);
                    o.r = float3(burn, 0, 0);
                    o.q.y = NxNear(p.z) * thin * ending * (1 + 1.1 * burn) * (1 - 0.5 * NxHeld(k));
                    o.q.z = v.at.z - NxWound(p.x, s);
                    o.q.w = 1.6 * p.x - 0.31 * _NxShow.w;
                }

                float pixels;
                float4 clip = NxClip(p, pixels);
                if (s >= 0) o.q.x = lerp(0.34, 0.07, saturate((thick * pixels / NxDots() - 4) / 30));
                o.q.y *= NxUnder(NxUp(p));
                if (_Grow > 0)
                {
                    float2 scr = _ScreenParams.xy * 0.5 / NxDots(), d = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldDir(n)).xy * scr;
                    float l = length(d);
                    if (l > 1e-5) clip.xy += d / l * _Grow / scr * clip.w;
                    // the line stands a little behind its body, or it would show through where the skin folds
                    float3 ws = TransformObjectToWorld(p);
                    float4 behind = TransformWorldToHClip(ws + normalize(ws - GetCameraPositionWS()) * 0.10);
                    clip.z = behind.z / max(behind.w, 1e-5) * clip.w;
                }
                o.positionCS = clip;
                o.p = float4(p, s);
                o.n.xyz = n;
                return o;
            }

            // the layer of the river at an angle: they lie above one another in order
            int Layer(float angle, float year)
            {
                int lo = 0, hi = (int)(_NxRun.z + 0.5) - 1;
                [loop] for (int i = 0; i < 7 && lo < hi; i++)
                {
                    int mid = (lo + hi) >> 1;
                    if (angle > NxPastAt(mid, year).y) lo = mid + 1;
                    else hi = mid;
                }
                return lo;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // it comes and goes through a fine screen, so it needs no sorting
                clip(i.n.w - 0.02 - 0.96 * frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) * step(i.n.w, 0.98));
                int s = (int)round(i.p.w);
                bool small = s >= 100;
                float3 eye = normalize(NxEye() - i.p.xyz), n = normalize(i.n.xyz), tint, silk = 0;
                float angle = asin(clamp(i.r.x, -1, 1)), glow = clamp(i.q.y, 0, 2.6), kept = saturate(i.q.x), wide = fwidth(i.q.z), skin = fwidth(angle);
                if (small)
                {
                    float colour = LOAD_TEXTURE2D_LOD(_NxWay, int2(5, s - 100), 0).w;
                    float3 works = LOAD_TEXTURE2D_LOD(_NxWay, int2(4, s - 100), 0).xyz;
                    tint = colour > 0.5 ? float3(0.40, 0.47, 0.58) : NxMost(works);
                    int kin = (int)round(LOAD_TEXTURE2D_LOD(_NxWay, int2(6, s - 100), 0).w);
                    if (_Grow <= 0 && i.r.z < 0.5) silk = NxSilk(i.q.z, NxFibres(s - 100), i.q.w, wide, 100 + kin, kin, works);
                }
                else
                {
                    bool river = s < 0;
                    if (i.r.z < 0.5) angle -= NxTwist(i.p.x);
                    if (river) s = Layer(angle, i.r.y);
                    NxStrand k = NxLoad(s);
                    tint = NxMost(k.works);
                    if (!river) angle = 0;
                    if (_Grow <= 0 && i.r.z < 0.5)
                    {
                        float2 bed = NxPastAt(s, i.r.y);
                        float room = max(1e-3, bed.y - bed.x);
                        silk = river ? NxWater((angle - bed.x) / room, skin / room, i.p.x, s, k) : NxSilk(i.q.z, k.threads, i.q.w, wide, s + 0.5, s, k.works);
                    }
                    glow *= min(1.2, k.glow);
                    if (!river)
                    {
                        tint = lerp(tint, 1, 0.5 * saturate(i.r.x));
                        silk = lerp(silk, dot(silk, 0.45), 0.55 * saturate(i.r.x));
                    }
                }

                if (_Grow > 0) return half4(tint * (small ? 0.30 : 0.24) * glow, 1);
                float front = saturate(dot(n, eye)), rim = 1 - front, key = saturate(dot(n, normalize(float3(-0.35, 0.80, -0.48))));
                float3 dark = float3(0.0014, 0.0018, 0.0032) * min(1, 4 * glow), c = dark + tint * (0.003 + 0.09 * rim * rim * rim + kept * (0.045 + 0.10 * front + 0.30 * key * key)) * glow;
                c += silk * (0.16 + 0.20 * front + 0.45 * key * key) * glow;
                if (i.r.z > 0.5)
                {
                    // the cut: every thread of the river ends here in a point of light, so one sees how much there is of each
                    float2 q = (small ? i.r.xy : i.p.yz - float2(_NxEnds.z + NxBed(i.p.x).x, NxBed(i.p.x).y)) * float2(27, 15), cell = floor(q);
                    float all = 0;
                    for (int a = 0; a < 4; a++)
                    {
                        float2 at = cell + (float2(a & 1, a >> 1) * (2 * step(0.5, frac(q)) - 1));
                        float2 d = q - at - 0.5 - 0.5 * (float2(NxHash(at), NxHash(at + 17.3)) - 0.5);
                        float own = NxHash(at + 5.1);
                        all += exp(-7 * dot(d, d)) * (0.14 + 1.5 * own * own * own) * (0.75 + 0.45 * sin(6.2831853 * (own * 9 + _NxShow.w * 512 / 4096)));
                    }
                    c = dark + tint * (0.02 + 0.85 * all) * glow;
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
