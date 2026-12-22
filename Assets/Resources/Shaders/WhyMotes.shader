// Points that live: grains that drift along a path, stars that circle, the skin of a turning body, the soft discs, rings and
// glows round them, and the soft shade behind a name (Motes.cs builds the meshes). In graph data space through the warp, or (_Raw) in object space for a
// body that a layer sets down on the graph. Colours are laid over one another, never added up, so a pile keeps its hue.
Shader "Why/Motes"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _SizeScale ("Size Scale", Float) = 1
        _Raw ("Object Space (no warp)", Float) = 0
        _HandoffFade ("Fade Out Before The Human Branch", Float) = 0
        _Spin ("Turns per second about the object's up axis", Float) = 0
        _Wave ("Density wave: arms, winding, strength, turns per second", Vector) = (0, 0, 0, 0)
        _Light ("Light from (world direction), depth of the night side", Vector) = (0, 1, 0, 0)
        _At ("Where an object-space body stands (u, y, rho)", Vector) = (0, 0, 0, 0)
        _Keep ("Light kept while the tour points elsewhere", Range(0, 1)) = 0
        _Burst ("Grains start fast and hang (share), scale of their way up", Vector) = (0, 1, 0, 0)
        _Sway ("A living body: height of the wave along it, waves per unit, lean at its top, beats per second", Vector) = (0, 0, 0, 0)
        _BySize ("Radii are sizes (log10 m): the law of space places them", Float) = 0
        _Lift ("An object-space body stands this many of its radii before what is behind it", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhyMotes"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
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
                float _SizeScale;
                float _Raw;
                float _HandoffFade;
                float _Spin;
                float4 _Wave;
                float4 _Light;
                float4 _At;
                float _Keep;
                float4 _Burst;
                float4 _Sway;
                float _BySize;
                float _Lift;
            CBUFFER_END

            // the kinds of Motes.cs
            #define GRAIN 0
            #define ORBIT 1
            #define SKIN 2
            #define DISC 3
            #define RING 4
            #define GLOW 5
            #define FLAT_DISC 6
            #define FLAT_RING 7
            #define FLAT_GLOW 8
            #define SHADE 9

            struct Attributes
            {
                float3 pos : POSITION;     // a grain's start; an orbit's radius, height, turn; a skin point; a disc's centre
                float3 hop : TEXCOORD0;    // a grain's way over one cycle; a shade's shift (px, px) and half its length (px)
                float4 p : TEXCOORD1;      // width px, width world, phase, id (a ring: line px, radius; a disc or glow: -, radius; a shade: half its height px)
                float2 q : TEXCOORD2;      // intensity, cycles per second
                float4 color : COLOR;
                float4 end : TEXCOORD3;    // a grain's colour where it arrives
                float4 k : TEXCOORD4;      // corner (0 or 1, twice), kind / 255, share of light added rather than laid over
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;                    // rgb, alpha
                float4 uv : TEXCOORD0;                   // corner, half line width (in radii), share added
                nointerpolation float kind : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float2 Turn(float2 v, float turns)
            {
                float s, c;
                sincos(turns * WHY_TWO_PI, s, c);
                return float2(v.x * c - v.y * s, v.x * s + v.y * c);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                int kind = (int)(v.k.z * 255.0 + 0.5);
                float2 corner = v.k.xy * 2.0 - 1.0;
                bool raw = _Raw > 0.5;
                float3 pos = v.pos;
                float4 color = v.color;
                float bright = v.q.x;
                float way = frac(v.p.z + (v.q.y > 0 ? WhyFlowCycles(v.q.y) : 0.0));
                bool lying = kind >= FLAT_DISC;
                bool shape = kind >= DISC;

                if (kind == GRAIN)
                {
                    float left = 1.0 - way;
                    pos += v.hop * float3(1, _Burst.y, 1) * lerp(way, 1.0 - left * left * left, _Burst.x);
                    color = lerp(v.color, v.end, way);
                }
                else if (kind == ORBIT)
                {
                    // a star circles at its own pace; the arms are a wave of crowding that turns slower, and stars light up
                    // as they pass through it
                    float at = frac(v.pos.z + way);
                    if (_Wave.x > 0)
                    {
                        float turn = _Wave.w > 0 ? WhyFlowCycles(_Wave.w) : 0.0;
                        float c = 0.5 + 0.5 * cos(WHY_TWO_PI * _Wave.x * (at - turn) - _Wave.y * log(max(v.pos.x, 0.02)));
                        float arm = c * c * c;
                        float grip = saturate((v.pos.x - 0.06) * 6.0);   // no arms inside the core
                        bright *= lerp(1.0, lerp(1.0 - _Wave.z, 1.0 + _Wave.z, arm), grip);
                        color.a *= lerp(1.0, lerp(1.0 - 0.72 * _Wave.z, 1.0, arm), grip);
                    }
                    pos = float3(0, v.pos.y, 0);
                    pos.xz = Turn(float2(v.pos.x, 0), at);
                }
                else if (_Spin > 0) pos.xz = Turn(pos.xz, WhyFlowCycles(_Spin));

                if (raw && _Sway.w > 0)
                {
                    // a wave runs through what swims or flies, what is rooted leans to and fro
                    float beat = WHY_TWO_PI * WhyFlowCycles(_Sway.w);
                    pos.y += _Sway.x * sin(WHY_TWO_PI * _Sway.y * pos.x + beat) * (0.35 + 0.65 * saturate(0.5 - 0.5 * pos.x));
                    pos.x += _Sway.z * sin(beat) * saturate(0.5 + 0.5 * pos.y);
                }

                float swing = 0;
                if (_BySize > 0.5)
                {
                    swing = max(WhySpaceSwing(pos.x, pos.z), 0);
                    pos.z = WhySpaceReach(swing);
                }

                float sLin;
                float3 w;
                float3 data = raw ? _At.xyz : pos;
                float scale = 1.0;
                if (raw)
                {
                    scale = length(TransformObjectToWorldDir(float3(0, 1, 0), false));
                    if (lying) pos.xz += corner * v.p.y * 1.08;
                    WhyToWorld(_At.xyz, sLin);
                    w = TransformObjectToWorld(pos);
                }
                else w = WhyToWorld(pos, sLin);

                float shade = 1.0;
                if (kind == SKIN)
                {
                    // the far side of a body is hidden by the body
                    float3 n = normalize(TransformObjectToWorldDir(pos, false));
                    float3 eye = normalize(_WorldSpaceCameraPos - w);
                    float facing = dot(n, eye);
                    if (facing < 0.03) { o.posCS = float4(0, 0, -10, 1); return o; }
                    color.a *= smoothstep(0.03, 0.22, facing);
                    shade = lerp(1.0, smoothstep(-0.25, 0.75, dot(n, normalize(_Light.xyz))), _Light.w);
                    // the skin shimmers a little, each point on its own beat
                    if (v.q.y > 0) shade *= 0.8 + 0.4 * abs(2.0 * way - 1.0);
                }

                float4 cs = TransformWorldToHClip(w);
                if (cs.w < 1e-3) { o.posCS = float4(0, 0, -10, 1); return o; }
                float res = _ScreenParams.y / 1080.0;
                float pxPerUnit = abs(UNITY_MATRIX_P[1][1]) * 0.5 * _ScreenParams.y / cs.w * scale;
                float weight = 1.0;
                float reach = 1.0;
                if (kind == SHADE)
                {
                    float2 half2 = float2(v.hop.z, v.p.x);
                    // up is up whichever way the picture is stored
                    cs.xy += (v.hop.xy * float2(1, sign(UNITY_MATRIX_P[1][1])) + corner * half2) * res * _SizeScale * 2.0 / _ScreenParams.xy * cs.w;
                    o.uv = float4(corner * half2 / v.p.x, half2.x / v.p.x - 1.0, 0);
                }
                else if (shape)
                {
                    // a disc, ring or glow: its radius is in the body's own units; a ring's line is in pixels
                    float radius = max(v.p.y * pxPerUnit, 0.5);
                    float stroke = kind == RING || kind == FLAT_RING ? (v.p.x * res) / radius : 0.0;
                    if (lying) reach = 1.08;
                    else
                    {
                        // round a ball: the circle in which the eye's own rays touch it, off the middle of the frame no circle on screen,
                        // and there as much narrower as the ball itself is drawn (MatterBodiesLayer.Set)
                        reach = 1.0 + stroke + 2.0 / radius;
                        float3 centre = TransformWorldToView(w);
                        float far2 = max(dot(centre, centre), 1e-8);
                        float3 ahead = centre / sqrt(far2), side = float3(0, 0, -1) + ahead * ahead.z;
                        side = dot(side, side) > 1e-6 ? normalize(side) : normalize(cross(float3(0, 1, 0), ahead));
                        float3 top = cross(ahead, side);
                        float3x3 set = (float3x3)GetObjectToWorldMatrix(), view = (float3x3)GetViewToWorldMatrix();
                        float whole = length(mul(mul(view, top), set)), slim = length(mul(mul(view, side), set)) / max(whole, 1e-8);
                        float ball = v.p.y * whole, cut = min(ball * ball / far2, 0.8);
                        cs = TransformWViewToHClip(centre * (1.0 - cut) + (side * corner.x * slim + top * corner.y) * (ball * sqrt(1.0 - cut) * reach));
                    }
                    o.uv = float4(corner * reach, 0.5 * stroke, v.k.w);
                }
                else
                {
                    float size = 0.5 * (v.p.x * res + v.p.y * pxPerUnit) * _SizeScale;
                    weight = saturate(size / 0.7);
                    size = max(size, 0.7);
                    cs.xy += corner * size * 2.0 / _ScreenParams.xy * cs.w;
                    o.uv = float4(corner, 0, v.k.w);
                }

                if (_Lift > 0)
                {
                    // a body on the rim of its shell is not cut by the shells inside it
                    float4 before = TransformWorldToHClip(w + normalize(_WorldSpaceCameraPos - w) * scale * _Lift);
                    if (before.w > 1e-3) cs.z = before.z / before.w * cs.w;
                }

                float glow, others;
                WhyHighlight(v.p.w, glow, others);
                glow = 1.0 + 0.22 * (glow - 1.0);
                others = max(others, _Keep);
                // what hides things keeps hiding them while the tour looks elsewhere
                if (kind == DISC || kind == FLAT_DISC || kind == SHADE) { glow = 1.0; others = 1.0; }
                float a = color.a * _Alpha * _Color.a * others * weight * WhyFocusFade(sLin);
                a *= lerp(1.0, WhyHandoffFade(data.x), _HandoffFade);
                if (!raw) a *= WhyTip(v.p.w, data.x);
                if (_BySize > 0.5) a *= WhySpaceThere(w, swing, WhyBaseSigma(data.x, WhyYearsAgo(data.x)));
                float revealGlow;
                a *= WhyReveal(data.x, data.z, raw ? 0.0 : v.p.w, 0.0, revealGlow);   // a body lights up when the growing edge comes by
                o.posCS = cs;
                o.color = float4(color.rgb * _Color.rgb * bright * shade * glow, a);
                o.kind = kind;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int kind = (int)(i.kind + 0.5);
                float r = length(kind == SHADE ? float2(max(abs(i.uv.x) - i.uv.z, 0.0), i.uv.y) : i.uv.xy);
                float soft = max(fwidth(r), 1e-4);
                float mask;
                if (kind == RING || kind == FLAT_RING) mask = saturate(0.5 + (max(i.uv.z, 0.5 * soft) - abs(r - 1.0)) / soft);
                else if (kind == DISC) mask = saturate(0.5 + (1.0 - r) / soft);
                else if (kind == FLAT_DISC) { float t = saturate((1.0 - r) / 0.28); mask = t * t * (3.0 - 2.0 * t); }
                else if (kind == SHADE) { float t = saturate(1.0 - r); mask = t * t * (3.0 - 2.0 * t); }
                else if (kind == GLOW || kind == FLAT_GLOW) { float t = saturate(1.0 - r); mask = t * t * t; }
                else mask = saturate(1.35 - 1.35 * r * r);
                float a = mask * i.color.a;
                clip(a - 0.002);
                return half4(i.color.rgb * a, a * (1.0 - i.uv.w));
            }
            ENDHLSL
        }
    }
}
