// The three crowds among the heads of the graph of causes (CauseGraph/CgHeads.cs, order S42): a head made of many small heads (an organisation,
// a state), and a head of bright shards that is not there for long (a swarm of agents). One mesh each, one draw. The small heads take the light of
// the large one as much as their own, so that the large form reads first. Light and colours as a head's (WhyHeadLight.hlsl).
Shader "Why/CgHead"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhyCgHead"
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "WhyFacet.hlsl"
            #include "WhyHeadLight.hlsl"

            float4 _CgTier;    // the tier's colour
            float4 _CgLook;    // how much of its light it has, how much light lies on it, 1 a swarm, how far the small heads are turned on their own
            float4 _CgSpan;    // of the large head, metres: foot, top, middle of its breadth along z
            float4 _CgMore;    // how far it has fallen (what it stands on was taken away), how freely a swarm scatters, 1 floors

            struct Attributes
            {
                float3 pos : POSITION;      // about the middle of its small head (or shard), metres
                float4 corner : TEXCOORD0;  // barycentric, what it is (0 a small head, 1 the dark inside, 2 an eye of the large head, 3 a small head's eye, 4 a ledge)
                float4 place : TEXCOORD1;   // where it belongs on the large head, its own chance
                float3 big : TEXCOORD2;     // the large head's normal there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                float3 big : TEXCOORD2;
                nointerpolation float3 own : TEXCOORD3;    // chance, kind, how far it has flown
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Spin(float3 v, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float3(c * v.x + s * v.z, v.y, -s * v.x + c * v.z);
            }

            // four numbers that have nothing to do with each other, from the one chance of a piece
            float4 Hash4(float x)
            {
                return frac(sin(x * float4(127.1, 311.7, 74.7, 269.5) + float4(1.3, 2.9, 4.1, 5.7)) * 43758.5453);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float chance = v.place.w, kind = v.corner.w, gone = 0;
                float3 at = v.place.xyz, p = v.pos, big = v.big;
                float high = _CgSpan.y - _CgSpan.x;
                float4 h = Hash4(chance);
                if (_CgLook.z < 0.5 && (kind < 0.5 || kind > 1.5 && kind < 3.5)) p = Spin(p, _CgLook.w);
                if (_CgLook.z > 0.5)
                {
                    // together for seven seconds of eleven, then apart and about, and back; each a little after another
                    float t = frac(WhyFlowCycles(1.0 / 11.0) - 0.07 * chance);
                    gone = smoothstep(0.70, 0.80, t) * (1.0 - smoothstep(0.90, 1.0, t));
                    // one in six never settles: they are on the wing round the head all the time
                    if (frac(chance * 47.9) < 0.17 && kind < 0.5) gone = max(gone, 0.62);
                    gone *= _CgMore.y;
                    // each its own way round: angle, how far out (at most 0.55 of the height, CgHeads.Broad), how high and how its path is
                    // tilted are all drawn apart from each other; four speeds, both ways round
                    float speed = h.w < 0.25 ? 0.11 : h.w < 0.5 ? 0.16 : h.w < 0.75 ? 0.21 : 0.27;
                    float a = WHY_TWO_PI * ((frac(h.w * 7.0) < 0.5 ? -1.0 : 1.0) * WhyFlowCycles(speed) + h.x);
                    float radius = (0.14 + 0.36 * sqrt(h.y)) * high, up = (h.z - 0.5) * 0.66 * high, tilt = (frac(h.w * 13.0) - 0.5) * 1.1;
                    float3 middle = float3(0, 0.5 * (_CgSpan.x + _CgSpan.y), _CgSpan.z);
                    float3 about = middle + float3(cos(a) * radius, up + sin(a) * sin(tilt) * radius, sin(a) * cos(tilt) * radius);
                    at = lerp(at + big * 0.006 * high * sin(WHY_TWO_PI * (WhyFlowCycles(0.7) + chance * 3.0)), about, gone);
                    // on the wing it tumbles
                    p = Spin(p, gone * a * 2.0);
                    big = normalize(lerp(big, Spin(big, a), gone));
                    // the inside goes where the shards go: it has nothing to hide then
                    if (kind > 0.5 && kind < 1.5) p *= 1.0 - _CgMore.y * smoothstep(0.0, 0.25, smoothstep(0.68, 0.76, t) * (1.0 - smoothstep(0.93, 1.0, t)));
                }
                else
                {
                    // one after another nods, hardly to be seen
                    at.y += 0.004 * high * sin(WHY_TWO_PI * (WhyFlowCycles(0.21) + chance * 5.0)) * step(kind, 0.5);
                }

                // what it stood on was taken away: it comes apart, each piece out and down, and the inside and the ledges go
                float fallen = _CgMore.x;
                if (fallen > 0.0)
                {
                    bool piece = kind < 0.5 || kind > 1.5 && kind < 3.5;
                    if (piece)
                    {
                        at += fallen * high * ((0.04 + 0.12 * h.y) * v.big + float3(0.0, -(0.03 + 0.22 * h.z * h.z), 0.0));
                        p = Spin(p, fallen * (h.x - 0.5) * 5.0) * (1.0 - 0.3 * fallen);
                    }
                    else p *= 1.0 - fallen;
                }

                float3 w = TransformObjectToWorld(at + p);
                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                float3 bv = TransformWorldToViewDir(TransformObjectToWorldNormal(big), true);
                o.big = float3(bv.x, bv.y, -bv.z);
                o.corner = v.corner.xyz;
                o.own = float3(chance, kind, gone);
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float chance = i.own.x, kind = i.own.y, gone = i.own.z;
                float3 big = normalize(i.big), eye = normalize(-i.at);
                // of a shard or a facet seen from behind nothing is turned about: the large head's side decides
                float turned = saturate(1.0 - abs(dot(big, eye)) * 2.6);
                float large = WhyFacetTone(big, i.at, float3(0, 0, 0), 0.5, 0);
                float bright = lerp(0.16, 1.0, _CgLook.x) * (1.0 + 0.35 * _CgLook.y) * (1.0 - 0.7 * _CgMore.x);
                float floors = _CgMore.z;
                float3 tier = _CgTier.rgb, pale = WhyHeadPale(tier);
                if (kind > 0.5 && kind < 1.5)
                {
                    float3 inside = (tier * (0.015 + 0.08 * large) + tier * 0.10 * turned) * (1.0 - 0.6 * floors);
                    return half4(inside * bright, 1);
                }

                if (kind > 3.5) return half4((tier * (0.16 + 0.50 * large) + pale * 0.06) * bright, 1);

                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), chance, 0.5);
                float edge = WhyFacetEdge(i.corner, float3(0, 0, 0), 1.0, _CgLook.z > 0.5 ? 0.45 : 0.08);
                float both = lerp(large, tone, 0.55) * (0.60 + 0.85 * chance);
                // in floors every head is lit alike, and as the large head is turned there, so that the large form reads too
                both = lerp(both, large * 0.75 + tone * 0.25, floors);
                both = lerp(both, tone * 1.5 + 0.15, gone);
                float run = frac(WhyFlowCycles(0.13) + chance * 3.1);
                float lit = smoothstep(0.0, 0.06, run) * (1.0 - smoothstep(0.06, 0.18, run)) * 0.5;
                float3 c = WhyHeadFace(tier, both * (_CgLook.z > 0.5 ? 1.25 : 1.0), edge * 0.5, lit);
                c += pale * turned * 0.30 * (1.0 - gone) * (1.0 - floors);
                // in floors each small head is drawn by its outline: a pale line round each side (the first corner of its faces is the middle
                // of a side); those on the far side of the large head stand back
                if (floors > 0.5 && kind < 0.5)
                {
                    float out_ = 1.0 - i.corner.x;
                    float line_ = smoothstep(1.0 - max(fwidth(out_) * 2.2, 0.16), 1.0, out_);
                    c = lerp(c, pale, line_ * 0.85);
                    c *= lerp(0.30, 1.0, smoothstep(-0.25, 0.25, dot(big, eye)));
                }
                // the eyes of the large head: the palest of them
                if (kind > 1.5) c = lerp(c, pale * (kind > 2.5 ? 0.95 : 1.25), (1.0 - gone) * (1.0 - _CgMore.x));
                return half4(c * bright, 1);
            }
            ENDHLSL
        }
    }
}
