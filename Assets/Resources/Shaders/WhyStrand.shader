// The strands of matter and life: the polylines of LineMeshBuilder, laid over one another instead of added up, so that where
// many run together they keep their hue; each lets go past the body it leads to (WhyTips.hlsl). Light runs along every strand
// toward the present, each on its own beat, so nothing marches in step.
//
// A tree of strands (_Room above 0) is thinned to what can be read: a vertex colour then holds (root of the strand's room, last
// glow, belongs to a branch that ended, alpha), and a strand shows only where its room is wider than _Room pixels, brighter the
// more it has. Going closer opens finer strands. A highlighted branch opens twice as many; a highlighted few always show.
Shader "Why/Strand"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _WidthScale ("Width Scale", Float) = 1
        _Flow ("Light running along the strands", Float) = 0
        _FlowFreq ("Runs per arc", Float) = 14
        _FlowSpeed ("Runs per second", Float) = 0.12
        _FlowSharp ("Sharpness of a run's head", Float) = 10
        _HandoffFade ("Fade Out Before The Human Branch", Float) = 0
        _Raw ("Object Space (no warp)", Float) = 0
        _At ("Where an object-space line stands (u, y, rho)", Vector) = (0, 0, 0, 0)
        _GlowShare ("Share of a highlight's glow taken on", Range(0, 1)) = 0.3
        _Room ("Tree: room a strand needs to show, px (0 = off)", Float) = 0
        _Lost ("Tree: colour of what ended", Color) = (1, 1, 1, 1)
        _Heat ("Tree: colour of a last glow", Color) = (1, 0.3, 0.05, 1)
        _BeatRho ("The beat runs with the radius instead of the id", Float) = 0
        _BySize ("Radii are sizes (log10 m): the law of space places them", Float) = 0
        _TipSwing ("With sizes: e-folds at which a strand ends, the tip of its blade (0: with its shell)", Float) = 0
        _Leads ("While the graph grows: 1 runs at the very front whatever its highlight id, 2 grows out of the Big Bang in every direction", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhyStrand"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "WhySpace.hlsl"
            #include "WhyTips.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Alpha;
                float _WidthScale;
                float _Flow;
                float _FlowFreq;
                float _FlowSpeed;
                float _FlowSharp;
                float _HandoffFade;
                float _Raw;
                float4 _At;
                float _GlowShare;
                float _Room;
                float4 _Lost;
                float4 _Heat;
                float _BeatRho;
                float _BySize;
                float _Leads;
                float _TipSwing;
            CBUFFER_END

            #define WHY_ROOM_MAX 0.6   // LifeLayer.RoomMax
            #define WHY_TWIG 0.22      // the light of a strand that only just shows
            #define WHY_OPEN 1.9       // how many times more strands a highlighted branch shows

            struct Attributes
            {
                float3 pos : POSITION;
                float3 prev : TEXCOORD0;
                float3 next : TEXCOORD1;
                float4 p : TEXCOORD2;   // side, width px, width world, id
                float2 q : TEXCOORD3;   // intensity, flow (0..1 along time; 2 + distance along a path, LineMeshBuilder.AddFlowPath)
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float3 edge : TEXCOORD0;   // px across, half width px, phase along the strand
                float flow : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // a neighbour behind the camera is pulled to the near side along the segment
            float4 Near(float4 c, float4 n)
            {
                const float eps = 1e-3;
                if (n.w < eps && c.w > eps) n = lerp(c, n, (c.w - eps) / max(c.w - n.w, 1e-6));
                return n;
            }

            // 1 for a strand that is pointed at with few others, or always lit; 0 for one of a whole branch
            float Few(float id)
            {
                float few = 0;
                int count = (int)_WhyHiCount;
                [loop] for (int i = 0; i < 8; i++)
                {
                    if (i >= count) break;
                    float4 h = _WhyHi[i];
                    if (id >= h.x - 0.5 && id <= h.y + 0.5) few = max(few, h.w < 0.5 ? 1.0 : 1.0 - smoothstep(24.0, 90.0, h.y - h.x));
                }
                return few;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float swing = 0;
                if (_BySize > 0.5)
                {
                    swing = max(WhySpaceSwing(v.pos.x, v.pos.z), 0);
                    v.pos.z = WhySpaceReach(swing);
                    v.prev.z = WhySpaceRho(v.prev.x, v.prev.z);
                    v.next.z = WhySpaceRho(v.next.x, v.next.z);
                }

                float sLin;
                float3 world = WhyPlace(v.pos, _Raw, sLin);
                float4 c = TransformWorldToHClip(world);
                if (c.w < 1e-3) { o.posCS = float4(0, 0, -2, 1); return o; }
                float4 cp = Near(c, TransformWorldToHClip(WhyPlace(v.prev, _Raw)));
                float4 cn = Near(c, TransformWorldToHClip(WhyPlace(v.next, _Raw)));
                float3 data = v.pos;
                if (_Raw > 0.5) { data = _At.xyz; WhyToWorld(data, sLin); }

                float2 scr = _ScreenParams.xy;
                float2 s = c.xy / c.w * 0.5 * scr;
                float2 d1 = s - cp.xy / max(cp.w, 1e-3) * 0.5 * scr;
                float2 d2 = cn.xy / max(cn.w, 1e-3) * 0.5 * scr - s;
                float l1 = length(d1), l2 = length(d2);
                bool has1 = l1 > 1e-4, has2 = l2 > 1e-4;
                d1 = has1 ? d1 / l1 : float2(0, 0);
                d2 = has2 ? d2 / l2 : float2(0, 0);
                if (!has1) d1 = d2;
                if (!has2) d2 = d1;
                float2 tng = d1 + d2;
                float tl = length(tng);
                tng = tl > 1e-4 ? tng / tl : d1;
                float2 nrm = float2(-tng.y, tng.x);
                float miter = 1.0 / max(dot(nrm, float2(-d1.y, d1.x)), 0.35);
                if (!has1 && !has2) { nrm = float2(0, 1); miter = 1; }

                float pxPerUnit = abs(UNITY_MATRIX_P[1][1]) * 0.5 * scr.y / c.w;
                float width = (v.p.y * scr.y / 1080.0 + v.p.z * pxPerUnit) * _WidthScale;
                float room = 0, crowd = 1;
                if (_Room > 0)
                {
                    // how many times the room it needs a strand of the tree has: the more, the thicker and the brighter
                    room = v.color.r * v.color.r * WHY_ROOM_MAX * _WhyWarpB.w * pxPerUnit * 1080.0 / scr.y / _Room;
                    width *= lerp(0.7, 1.0, saturate((room - 1.0) / 6.0));
                    if (abs(v.next.z - v.prev.z) > 1e-3)
                    {
                        // where strands climb steeply they lie close together however much room they have along the radius
                        float4 out4 = TransformWorldToHClip(WhyPlace(v.pos + float3(0, 0, 0.02), _Raw));
                        float2 away = out4.xy / max(out4.w, 1e-3) * 0.5 * scr - s;
                        float across = abs(tng.x * away.y - tng.y * away.x) / max(length(away), 1e-4);
                        crowd = lerp(0.35, 1.0, smoothstep(0.5, 3.0, room * _Room * across));
                    }
                }
                float thin = saturate(width);
                width = max(width, 1.0);
                float halfW = width * 0.5 + 1.0;
                c.xy += nrm * v.p.x * halfW * miter * 2.0 / scr * c.w;
                o.posCS = c;

                float glow, others;
                WhyHighlight(v.p.w, glow, others);
                glow = 1.0 + _GlowShare * (glow - 1.0);
                float a = v.color.a * _Alpha * _Color.a * WhyFocusFade(sLin) * others * thin;
                a *= lerp(1.0, WhyHandoffFade(data.x), _HandoffFade);
                a *= WhyTip(v.p.w, data.x);
                if (_BySize > 0.5) a *= WhySpaceThere(world, swing, WhyBaseSigma(data.x, WhyYearsAgo(data.x)));   // it ends with its shell
                if (_BySize > 0.5 && _TipSwing > 0) a *= 1.0 - smoothstep(_TipSwing - 0.06, _TipSwing, swing);
                float revealGlow;
                float2 grows = _Leads > 1.5 ? float2(1.0 - length(float2(1.0 - data.x, data.z / _WhyBaseA.y)), 0.0) : data.xz;
                // a line on a shell grows in step with its rim and ends in the body that rides there, one after another the branches of everything else
                if (_BySize > 0.5) grows.y = (grows.y * WHY_SPACE_LATE + _WhyReveal.y) / max(_WhyReveal2.x, 1e-3);
                a *= WhyReveal(grows.x, grows.y, _Leads > 0.5 || _BySize > 0.5 ? 0.0 : v.p.w, 0.0, revealGlow);
                float3 tint = v.color.rgb * _Color.rgb;
                if (_Room > 0)
                {
                    bool pointed = glow > 1.01;
                    if (pointed) room *= WHY_OPEN;
                    float lit = smoothstep(1.0, 1.5, room) * lerp(WHY_TWIG, 1.0, pow(saturate((room - 1.0) / 6.0), 0.8)) * crowd;
                    a *= pointed ? max(lit, Few(v.p.w)) : lit;
                    tint = lerp(lerp(_Color.rgb, _Lost.rgb, v.color.b), _Heat.rgb, v.color.g);
                }

                o.color = float4(tint * v.q.x * glow * revealGlow, a);
                // stepped back (WhyReveal), a strand brighter than white would hardly show it: it goes down from white
                o.color.rgb /= lerp(1.0, max(1.0, max(o.color.r, max(o.color.g, o.color.b))), saturate(_WhyHush * 1.2));

                bool path = v.q.y >= 2.0;
                float beat = _BeatRho > 0 ? v.pos.z * _BeatRho : frac(v.p.w * 0.6180339887);
                o.edge = float3(v.p.x * halfW * miter, width * 0.5 * miter, path ? -(v.q.y - 2.0) : v.pos.x + beat);
                o.flow = (path ? 1.0 : v.q.y) * _Flow;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a = i.color.a * saturate(i.edge.y + 0.5 - abs(i.edge.x));
                float3 rgb = i.color.rgb;
                if (i.flow > 0)
                {
                    float head = pow(frac(i.edge.z * _FlowFreq + WhyFlowCycles(_FlowSpeed)), _FlowSharp);
                    rgb *= 1.0 + i.flow * head;
                    a = saturate(a * (1.0 + 0.6 * i.flow * head));
                }
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
