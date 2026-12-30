// The streams of what swarms buy (CauseGraph/CgStreams.cs): strands of light from a fear or a want, through the narrow place, to those who sell it
// today; and the gold thread from a proposal's ring home to the person's want for food. A corner knows the numbers of the bodies at its ends; where
// they are stands in the table, so the strands follow them and grow with them without any work of the app. Behind the throat as many strands turn
// gold as small sellers really take money there; the others run thin.
Shader "Why/CgStream"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "CgStreamCommon.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;    // how far along (0..1), side (-1, 1)
                float4 ends : TEXCOORD0;  // from which body, to which, the whole radius (of the throat, or of the ring), a chance
                float4 lane : TEXCOORD1;  // its lane in the throat (across, depth), its seller along and across
                float4 kind : TEXCOORD2;  // 0 a strand, 0.25 one that brings its seller money, 1 a thread; a chance; how much runs; its seller in depth (a thread: its ring's place in the row)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 colour : TEXCOORD0;
                float4 edge : TEXCOORD1;                 // px across, half the breadth, how far along in world units, how near the growing tip
                nointerpolation float2 look : TEXCOORD2; // chance, thread
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Bez(float3 a, float3 b, float3 c, float3 d, float t)
            {
                float u = 1 - t;
                return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
            }

            // where on its way: 0 at its drive, 0.62 in the throat, 1 with its seller
            #define THROAT 0.62

            struct Way { float3 from, c1, c2, throat, c3, c4, end, across; float thread; };

            float3 At(Way w, float t, float chance, float flow)
            {
                if (w.thread > 0.5) return Bez(w.from, w.c1, w.c2, w.end, t);
                float3 p = t < THROAT ? Bez(w.from, w.c1, w.c2, w.throat, t / THROAT) : Bez(w.throat, w.c3, w.c4, w.end, (t - THROAT) / (1 - THROAT));
                // none runs dead straight, and all draw together in the throat
                float narrow = exp(-(t - THROAT) * (t - THROAT) / 0.012);
                float wave = sin(WHY_TWO_PI * ((2.0 + 2.0 * chance) * t + chance * 7.0 - flow));
                return p + w.across * (wave * 0.055 * CG_UNIT * (1 - narrow) * saturate(t * 5));
            }

            float2 Screen(float4 c) { return c.xy / max(c.w, 1e-4) * 0.5 * _ScreenParams.xy; }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int a = (int)(v.ends.x + 0.5), b = (int)(v.ends.y + 0.5);
                float chance = v.ends.w, t = v.pos.x, whole = v.ends.z;
                Way w = (Way)0;
                w.thread = step(0.5, v.kind.x);
                float paid = (1 - w.thread) * step(0.1, v.kind.x);
                float grown, shown, bright, lit, gone;
                float3 colour;
                w.from = CgRow(a, 0).xyz;
                if (w.thread > 0.5)
                {
                    w.end = CgRow(b, 0).xyz;
                    float sag = 0.20 * distance(w.from, w.end) + 0.4;
                    w.c1 = w.from + float3(0, -sag, 0);
                    w.c2 = w.end + float3(0, -sag * 1.3, 0);
                    w.across = float3(0, 1, 0);
                    grown = CgsGrown(a, whole);
                    shown = min(CgsShown(a), CgsShown((int)(v.lane.x + 0.5)));
                    lit = CgRow(a, 1).w;
                    bright = v.kind.z;
                    colour = float3(1.0, 0.66, 0.20);
                    gone = max(CgsGone(a), CgsGone((int)(v.lane.x + 0.5)));
                    // beyond the third ring a thread shows only of the one pointed at or chosen
                    if (v.kind.w > 2.5) shown *= step(0.6, lit);
                }
                else
                {
                    float3 g = CgRow(b, 0).xyz, along, across;
                    CgsWay(g, along, across);
                    float3 z = float3(0, 0, 1), lane = across * v.lane.x + z * v.lane.y;
                    w.throat = g + lane * (whole * 0.82);
                    w.end = g + (along * v.lane.z + across * v.lane.w + z * v.kind.w) * CG_UNIT;
                    // it leaves its drive a little aside, heads for the mouth of the gorge and runs straight through
                    w.from += (lane * 0.10 + float3(v.kind.y - 0.5, chance - 0.5, 0) * 0.10) * CG_UNIT;
                    float reach = distance(w.from, g);
                    w.c1 = w.from + (normalize(g - w.from + 1e-5) * 0.12 + along * 0.22 + across * (v.kind.y - 0.5) * 0.22) * reach;
                    w.c2 = w.throat - along * min(reach * 0.45, 1.5 * CG_UNIT) + lane * (0.16 * CG_UNIT);
                    float behind = v.lane.z * CG_UNIT;
                    w.c3 = w.throat + along * (behind * 0.48);
                    w.c4 = w.end - along * (behind * 0.36);
                    w.across = across;
                    grown = CgsGrown(b, whole);
                    shown = CgsShown(b);
                    lit = CgRow(b, 1).w;
                    bright = v.kind.z;
                    colour = CgRow(a, 1).rgb;
                    gone = CgsGone(b);
                }

                // it grows from where it starts to the throat and on
                float tip = grown * 1.35 - 0.35 * frac(chance * 13.7);
                float there = w.thread > 0.5 ? saturate((grown - 0.7) * 4.0) : saturate((tip - t) * 8.0);
                if (grown <= 0.001 || (w.thread > 0.5 && there <= 0)) { o.positionCS = float4(0, 0, 0, 0); return o; }

                // what was taken away takes its trade along: the streams break off at the throat and fall
                if (w.thread < 0.5 && t > THROAT) there *= 1.0 - saturate(gone * 2.0);
                shown *= 1.0 - saturate(gone * 1.25);
                float flow = WhyFlowCycles(0.055), step = 1.0 / 32.0;
                float3 p = At(w, t, chance, flow);
                p.y -= gone * gone * t * 1.2 * CG_UNIT;
                float4 c = TransformWorldToHClip(p);
                if (c.w < _ProjectionParams.y) { o.positionCS = float4(0, 0, 0, 0); return o; }
                float2 way = Screen(TransformWorldToHClip(At(w, min(1, t + step), chance, flow))) - Screen(TransformWorldToHClip(At(w, max(0, t - step), chance, flow)));
                float l = length(way);
                way = l > 1e-3 ? way / l : float2(0, 1);
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                // seen from far the strands would run into one mass: then only some are drawn, faint up to the mouth of the gorge
                float near_ = saturate((CG_UNIT * 0.5 * _ScreenParams.y * abs(UNITY_MATRIX_P._m11) / c.w / one - 170.0) / 130.0);
                if (w.thread < 0.5 && lit < 0.2 && frac(chance * 7.31) > lerp(0.4, 1.0, near_)) { o.positionCS = float4(0, 0, 0, 0); return o; }
                float width = (w.thread > 0.5 ? 1.2 : 0.75 + 0.55 * bright) * one * (1.0 + 0.8 * lit), thinner = saturate(width);
                float halfW = max(width, 1.0) * 0.5 + 1.0;
                c.xy += float2(-way.y, way.x) * v.pos.y * halfW * 2.0 / _ScreenParams.xy * c.w;
                o.positionCS = c;
                // faint where it leaves the drive, full from the mouth of the gorge on, soft where it ends
                float fade = w.thread > 0.5 ? 0.45 * bright : lerp(0.025, lerp(0.30, 0.55, smoothstep(0.56, 0.68, t)), smoothstep(0.26, 0.58, t)) * (1 - 0.45 * smoothstep(0.80, 1.0, t));
                if (w.thread < 0.5) fade *= lerp(lerp(0.35, 1.0, near_), 1.0, smoothstep(0.45, 0.62, t));
                if (w.thread < 0.5)
                {
                    float sold = smoothstep(THROAT - 0.03, THROAT + 0.08, t);
                    colour = lerp(colour, float3(1.0, 0.66, 0.20), sold * paid);
                    // what brings nothing runs dry: each strand ends somewhere on its way to the seller
                    float dry = THROAT + 0.05 + 0.16 * frac(chance * 5.77);
                    fade *= lerp(1.0, lerp(0.75, 1.25, paid), sold) * lerp(1.0 - 0.94 * smoothstep(dry, dry + 0.12, t), 1.0, paid);
                }
                o.colour = float4(colour * (w.thread > 0.5 ? 1.0 : 1.0 + 0.7 * lit), there * thinner * shown * fade * lerp(CgNear(c.w), 1.0, lit));
                o.edge = float4(v.pos.y * halfW, max(width, 1.0) * 0.5, t * distance(w.from, w.end) * 1.15, grown < 0.999 && w.thread < 0.5 ? saturate(1 - (tip - t) * 6) : 0);
                o.look = float2(chance, w.thread);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float cover = saturate(i.edge.y + 0.5 - abs(i.edge.x));
                // light runs along every one, from cause to effect
                float run = frac(i.edge.z * 0.55 - WhyFlowCycles(0.30) + i.look.x), spark = pow(run, 14.0);
                float a = i.colour.a * cover;
                float3 white = i.look.y > 0.5 ? float3(0.3, 0.22, 0.08) : float3(0.10, 0.20, 0.45);
                float3 c = i.colour.rgb * (0.95 + 1.6 * i.edge.w) + spark * (i.colour.rgb * 1.6 + white);
                // laid over one another they grow no brighter than one of them: where much runs they fill, and never burn white
                return half4(c * a, a * 0.85);
            }
            ENDHLSL
        }
    }
}
