// A body cut from flat facets (Docs/handoff/forms.md; meshes from Life/LifeFiguresMesh.cs): living things, the walking
// bodies of the early humans, the Sun and the planets, the loose shards of the galaxy and the cloud. Each facet has one
// colour and one tone, light lies on the outline and the ridges only, and it runs from facet to facet in steps. The outline is
// found here, not drawn: a side is lit when the facet beyond it has turned away from the eye (every corner carries the
// normals beyond its two sides, which a skinned mesh turns along with it). Bodies stand where a layer sets them down (object
// space, _At says where on the graph that is, for the tour and the lens); they hide what is behind them.
Shader "Why/Figure"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _At ("Where it stands on the graph (u, y, rho; w below zero: nowhere)", Vector) = (0, 0, 0, 0)
        _Keep ("Light kept while the tour points elsewhere", Range(0, 1)) = 0
        _Lift ("It stands this many of its own units before what is behind it", Float) = 0
        _Light ("Light from (world direction), depth of the night side", Vector) = (0, 1, 0, 0)
        _Beat ("Beats a second of what swings (tails, wings)", Float) = 0.2
        _Spin ("Turns a second about the body's own up axis", Float) = 0
        _Run ("The light that runs over the facets: rounds a second, share of a round it takes to cross, start, strength", Vector) = (0.2, 0.45, 0, 1)
        _Boil ("Facets that change their tone: depth, changes a second", Vector) = (0, 0.3, 0, 0)
        _Self ("How much it shines by itself instead of taking the lamp's light", Range(0, 1)) = 0
        _Edge ("Breadth of the lines (px at 1080p), light of the sides that only divide, differences between facets, floor of the tone", Vector) = (1.15, 0.09, 0.55, 0.07)
        [HDR] _Crack ("Light of the open seams", Color) = (0, 0, 0, 0)
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhyFigure"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Alpha;
                float4 _At;
                float _Keep;
                float _Lift;
                float4 _Light;
                float _Beat;
                float _Spin;
                float4 _Run;
                float4 _Boil;
                float _Self;
                float4 _Edge;
                float4 _Crack;
                float _ZWrite;
                float _Cull;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float3 beyondA : NORMAL;       // the normal beyond the side opposite to the next corner
                float4 beyondB : TANGENT;      // and beyond the one after it
                float4 color : COLOR;          // the tier's colour (linear), the facet's own chance
                float4 corner : TEXCOORD0;     // which corner of its facet, and the facet's light
                float4 ridge : TEXCOORD1;      // the lit ridge of each side (x lies opposite to the first corner), the facet's solidity
                float4 swing : TEXCOORD2;      // how far this corner swings, and how late
                float4 drift : TEXCOORD3;      // what flies loose: its way over one round, rounds a second
                float4 info : TEXCOORD4;       // place on the circuit of light, highlight id, start of its round, unused
                float4 orbit : TEXCOORD5;      // what circles: radius, height, turn, turns a second (radius 0: stands still)
                float4 seam : TEXCOORD6;       // the open seam along each side
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float3 at : TEXCOORD0;                      // as the eye sees it: x right, y up, z away
                float3 corner : TEXCOORD1;
                float3 outline : TEXCOORD2;
                nointerpolation float4 color : TEXCOORD3;   // rgb, own chance
                nointerpolation float4 ridge : TEXCOORD4;   // per side, intensity
                nointerpolation float4 face : TEXCOORD5;    // alpha, order, unused, unused
                nointerpolation float3 seam : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 AboutUp(float3 v, float c, float s)
            {
                return float3(v.x * c - v.z * s, v.y, v.x * s + v.z * c);
            }

            float Away(float3 n, float3 eye)
            {
                return smoothstep(0.10, -0.02, dot(normalize(TransformObjectToWorldNormal(n)), eye));
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 pos = v.pos, na = v.beyondA, nb = v.beyondB.xyz, way2 = v.drift.xyz;
                float fade = 1.0;
                if (v.orbit.x > 0)
                {
                    float s, c;
                    sincos((v.orbit.z + WhyFlowCycles(v.orbit.w)) * WHY_TWO_PI, s, c);
                    // the shard's own frame: x outward, z along its way
                    pos = AboutUp(pos, c, s) + float3(c * v.orbit.x, v.orbit.y, s * v.orbit.x);
                    na = AboutUp(na, c, s);
                    nb = AboutUp(nb, c, s);
                }
                else if (_Spin > 0)
                {
                    float s, c;
                    sincos(WhyFlowCycles(_Spin) * WHY_TWO_PI, s, c);
                    pos = AboutUp(pos, c, s);
                    na = AboutUp(na, c, s);
                    nb = AboutUp(nb, c, s);
                    way2 = AboutUp(way2, c, s);
                }

                pos += v.swing.xyz * sin(WHY_TWO_PI * WhyFlowCycles(_Beat) + v.swing.w);
                if (v.drift.w > 0)
                {
                    float way = frac(v.info.z + WhyFlowCycles(v.drift.w));
                    pos += way2 * way;
                    fade = smoothstep(0.0, 0.18, way) * (1.0 - smoothstep(0.65, 1.0, way));
                }

                float3 w = TransformObjectToWorld(pos);
                float4 cs = TransformWorldToHClip(w);
                float scale = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                if (_Lift > 0)
                {
                    float4 before = TransformWorldToHClip(w + normalize(_WorldSpaceCameraPos - w) * scale * _Lift);
                    if (before.w > 1e-3) cs.z = before.z / before.w * cs.w;
                }

                float3 eye = normalize(_WorldSpaceCameraPos - w);
                float a = Away(na, eye), b = Away(nb, eye);
                o.outline = v.corner.x > 0.5 ? float3(0, a, b) : v.corner.y > 0.5 ? float3(b, 0, a) : float3(a, b, 0);
                o.corner = v.corner.xyz;

                float sLin;
                WhyToWorld(_At.xyz, sLin);
                float glow, others;
                WhyHighlight(v.info.y, glow, others);
                glow = 1.0 + 0.22 * (glow - 1.0);
                others = max(others, _Keep);
                float revealGlow;
                // (_At.w below zero: it belongs to no moment of the graph, and neither the tour's focus nor the drawing of time hides it)
                float there = _At.w < 0 ? 1.0 : WhyFocusFade(sLin) * WhyReveal(_At.x, _At.z, 0.0, 0.0, revealGlow);
                float alpha = saturate(v.ridge.w * _Alpha * _Color.a * others * there * fade);
                if (alpha <= 0.002) { o.posCS = float4(0, 0, -10, 1); return o; }

                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.posCS = cs;
                o.color = v.color;
                o.ridge = float4(v.ridge.xyz, v.corner.w * glow);
                o.face = float4(alpha, v.info.x, 0, 0);
                o.seam = v.seam.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float own = i.color.a;
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), own, _Edge.z);
                tone = tone * (1.0 - _Edge.w) + _Edge.w;
                // what shines by itself has no shadow side; it is only a little darker where it turns away, so that it stays round
                if (_Self > 0) tone = lerp(tone, (0.35 + 0.75 * saturate(dot(n, -normalize(i.at)))) * (0.55 + 0.9 * own), _Self);
                if (_Light.w > 0)
                {
                    float3 from = TransformWorldToViewDir(normalize(_Light.xyz), true);
                    tone *= lerp(1.0, 0.12 + 1.15 * smoothstep(-0.30, 0.70, dot(n, float3(from.x, from.y, -from.z))), _Light.w);
                }
                // boiling: each facet brightens and darkens in its own time, over a second or more
                if (_Boil.x > 0) tone *= 1.0 + _Boil.x * sin(WHY_TWO_PI * (WhyFlowCycles(_Boil.y * (0.6 + 0.8 * frac(own * 7.31))) + own * 3.17));

                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float edge = WhyFacetEdge(i.corner, i.ridge.xyz, _Edge.x, _Edge.y);
                // the outline and the ridges stay, however small the facets become
                float3 away = i.corner / max(fwidth(i.corner), 1e-6) / one, near = exp(-away * away / (_Edge.x * _Edge.x));
                float3 kept = near * max(saturate(i.outline * 1.4), i.ridge.xyz * 0.55);
                edge = max(edge, max(kept.x, max(kept.y, kept.z)));

                // the light that runs over the body: a facet lights as the one behind it goes out
                float lit = 0.0;
                if (_Run.w > 0)
                {
                    float x = frac(WhyFlowCycles(_Run.x) - i.face.y * _Run.y + _Run.z);
                    lit = smoothstep(0.0, 0.09, x) * (1.0 - smoothstep(0.10, 0.24, x)) * _Run.w;
                }

                // a light below zero: the matte dark a flat body lies on, with no line on it
                if (i.ridge.w < 0) return half4(i.color.rgb * (0.5 + tone) * i.face.x, i.face.x);
                float3 col = WhyFacetLight(i.color.rgb * _Color.rgb * i.ridge.w, tone, edge, lit);
                float3 open = near * i.seam;
                float3 wide = exp(-away * away / (_Edge.x * _Edge.x * 14.0)) * i.seam;
                float crack = max(open.x, max(open.y, open.z)) + 0.20 * max(wide.x, max(wide.y, wide.z));
                col += _Crack.rgb * crack * (0.85 + 0.5 * lit);

                float a = i.face.x;
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
