// Space opening inside space (ExpansionGridLayer): every power of ten is a shell round our own line, a dark solid surface open
// toward the viewer, lit along its rim, with cells woven into it. The mesh only says which shell, how far along it and how far round
// it a vertex is; the law (WhySpace.hlsl) places it, so the same shells serve every view and open again inside themselves
// when one view turns into another.
//
// The cells are square, run outward along the shell as fast as they are far from our line, as space does, and split into four
// where they are large enough on screen; the matter in them is points, carried along and drawn apart. A light runs along time through
// all shells at once, and in it one sees each of them open. Nothing here ever stands still.
Shader "Why/SpaceShell"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (1, 0.06, 0.035, 1)
        [HDR] _Hot ("Light where it is strongest", Color) = (1, 0.15, 0.08, 1)
        _Ground ("The dark a shell is made of", Color) = (0.012, 0.013, 0.018, 1)
        _Alpha ("Light of the whole; the walls stay as solid", Range(0, 1)) = 1
        _Quiet ("Behind another story: 1 = no lines running out, no shells between, the coarsest rungs only", Range(0, 1)) = 0
        _Rim ("Draws the rims, not the shells", Float) = 0
        _Between ("Light of the rim of a shell between two bright ones, of its cells", Vector) = (0.3, 0.75, 0, 0)
        _Gap ("Room (px) at which a shell between begins to show, and is all there", Vector) = (50, 150, 0, 0)
        _Cells ("Cells in a quarter circle, room (px) at which one splits, line (px), cells run out so far (modulo 64)", Vector) = (6, 26, 0.75, 0)
        _Matter ("Points of matter: share of the cells that hold one, radius (px), light, light of the smallest", Vector) = (0.72, 1.25, 1.5, 0.5)
        _Weave ("Light of the wall, of the lines running out, of the rungs across, of a rim at rest", Vector) = (0.085, 0.17, 0.3, 0.72)
        _Shade ("Fall of light into the shell, dark from, dark to (radians), glow under the rim (px)", Vector) = (1.7, 0.45, 1.05, 13)
        _Run ("The light that runs along time: how far it is (units of the path), its tail (units), its strength", Vector) = (0, 1.2, 0, 0)
        _RunLight ("What it adds to a wall, to a rim, its own edge", Vector) = (1.6, 0.9, 0.42, 0)
        _Hover ("The shell under the pointer: its size, how much it is lit", Vector) = (-99, 0, 0, 0)
        _Dims ("Dimming an e-fold", Float) = 0.06
        _Blade ("While the graph grows: units a wall is later than its rim at most, share of its age, light of the edge", Vector) = (0.4, 0.05, 0.9, 0)
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "WhyCommon.hlsl"
    #include "WhySpace.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Color;
        float4 _Hot;
        float4 _Ground;
        float _Alpha;
        float _Quiet;
        float _Rim;
        float4 _Between;
        float4 _Gap;
        float4 _Cells;
        float4 _Weave;
        float4 _Matter;
        float4 _Shade;
        float4 _Run;
        float4 _RunLight;
        float4 _Hover;
        float _Dims;
        float4 _Blade;
        float _ZWrite;
        float4 _Probe;
    CBUFFER_END

    // The names that stand on rims just now (SpaceNames): size of the shell, where along the path, half the stretch it lights (units), its light.
    #define WHY_SPACE_NAMES 12
    float4 _WhySpaceNames[WHY_SPACE_NAMES];
    float _WhySpaceNameCount;

    #define ROUND 1.4835        // 85 degrees: how far a shell reaches behind our line
    #define SPAN _WhySpaceFade.w

    struct Attributes
    {
        float3 pos : POSITION;     // size (log10 m), along the shell 0..1, round it 0..1
        float3 p : TEXCOORD0;      // 1 = a bright shell, 0 = one between; highlight id; side of a rim's line (-1, 1)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 posCS : SV_POSITION;
        float4 a : TEXCOORD0;      // e-folds since birth, angle round the shell, how much of it there is, room for one between
        float4 b : TEXCOORD1;      // bright, side (px), half width (px), light by what is pointed at
        nointerpolation float size : TEXCOORD2;
        float2 way : TEXCOORD3;    // along the path (units from the focus); while the graph grows: units behind the edge of the growing shell
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float Px() { return max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0); }

    float2 Screen(float3 w)
    {
        float4 c = TransformWorldToHClip(w);
        return c.xy / max(c.w, 1e-3) * 0.5 * _ScreenParams.xy;
    }

    Varyings vert(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

        float size = v.pos.x;
        float born = WhySpaceBorn(size);
        float from = size > _WhySpaceSize.z ? _WhySpaceRange.x : max(born, _WhySpaceRange.x);
        float to = min(born + SPAN, _WhySpaceRange.y);
        if (to <= from) { o.posCS = float4(0, 0, -10, 1); return o; }
        // the greatest leave the Big Bang all at once, as fast as space then grew: there they are cut finest
        float early = size > _WhySpaceSize.z ? 1.7 : 1.0;
        float growth = lerp(from, to, pow(saturate(v.pos.y), early));
        float u = WhySpaceArcAt(growth);
        float swing = WhySpaceSwing(u, size);
        float rho = WhySpaceReach(swing);
        float angle = ROUND * pow(abs(v.pos.z), 1.3);

        float sLin;
        float3 w = WhyToWorld(float3(u, 0, rho * cos(angle)), sLin);
        w.y -= rho * _WhyWarpB.w * sin(angle);

        float sigma = WhyBaseSigma(u, WhyYearsAgo(u));
        float there = WhyFocusFade(sLin) * smoothstep(0.0, 0.12, swing) * exp(-_Dims * max(swing, 0)) * WhySpaceThere(w, swing, sigma);
        o.way.x = lerp(sigma - _WhyWarpA.x, sLin, saturate(_WhyWarpA.z));

        // while the graph grows a shell ends in a blade: its rim runs ahead, its wall follows, and the farther out the later
        o.way.y = 1.0;
        if (_WhyReveal.w > 0.5)
        {
            float uBorn = WhySpaceArcAt(from), age = max(_WhyReveal.x - WhyBaseSigma(uBorn, WhyYearsAgo(uBorn)), 0.0);
            float longer = 1.0 + rho * _WhyWarpB.w / _WhyBaseB.z;   // a turn of the clock is that much longer out there
            o.way.y = _WhyReveal.x - sigma - WHY_SPACE_LATE * rho - min(_Blade.x, _Blade.y * age) / longer * pow(angle / 0.9, 0.67);
        }
        else there *= 1.0 - _WhyBack;

        float room = 1.0;
        if (v.p.x < 0.5)
        {
            // a shell between two bright ones opens once there is room for it, and never behind another story
            float3 rim = WhyToWorld(float3(u, 0, rho)), next = WhyToWorld(float3(u, 0, WhySpaceRho(u, size + 1.0)));
            room = smoothstep(_Gap.x, _Gap.y, length(Screen(next) - Screen(rim)) / Px()) * (1.0 - _Quiet);
        }

        float4 c = TransformWorldToHClip(w);
        if (c.w < 1e-3) { o.posCS = float4(0, 0, -10, 1); return o; }
        float glow, others;
        WhyHighlight(v.p.y, glow, others);
        glow = clamp(glow, 1.0, 12.0);
        float pointed = abs(size - _Hover.x) < 0.01 ? _Hover.y : 0.0;
        o.b = float4(v.p.x, 0, 0, others * (1.0 + (_Rim > 0.5 ? 0.3 : 0.1) * (glow - 1.0) + (_Rim > 0.5 ? 0.9 : 0.55) * pointed));
        if (_Rim > 0.5)
        {
            float back = v.pos.y > 0.5 ? -1.0 : 1.0;
            float u2 = WhySpaceArcAt(growth + back * min(0.03, 0.002 + 0.2 * (growth - from)));
            float2 along = (Screen(WhyToWorld(float3(u2, 0, WhySpaceRho(u2, size)))) - Screen(w)) * back;
            float l = length(along);
            along = l > 1e-4 ? along / l : float2(1, 0);
            float half2 = ((v.p.x > 0.5 ? 1.25 : 0.9) + 0.5 * pointed) * Px();
            float reach = half2 + 1.5;
            c.xy += float2(-along.y, along.x) * v.p.z * reach * 2.0 / _ScreenParams.xy * c.w;
            // a hair before its own shell
            #if UNITY_REVERSED_Z
            c.z *= 1.004;
            #else
            c.z -= 0.002 * (c.z + c.w);
            #endif
            o.b.y = v.p.z * reach;
            o.b.z = half2;
        }

        o.posCS = c;
        o.a = float4(swing, angle, there, room);
        o.size = size;
        return o;
    }

    // The cells at a pixel: q runs along the shell so that it grows by one where the shell's own radius fits once, so that cells even in (q, angle)
    // are square, and an even drift of q carries each outward as fast as it is far. Gives how q and the angle change over the screen, in cells
    // a pixel, and the room of a cell that has not split (px at 1080p).
    float Cells(float swing, float angle, out float q, out float2 dq, out float2 da)
    {
        float e = exp(swing), rate = _WhySpace.w, first = max(_WhySpace.x * _WhyWarpB.w * rate, 1e-4), cell = 1.5707963 / _Cells.x;
        q = (log(max(e - 1.0, 1e-6)) + log(max(1.0 - 1.0 / e, 1e-6)) / first + swing / (rate * _WhyBaseB.z)) / cell;
        dq = float2(ddx(q), ddy(q));
        da = float2(ddx(angle), ddy(angle)) / cell;
        return 1.0 / sqrt(max(length(dq) * length(da), 1e-12)) / Px();
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-300" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhySpaceShell"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off
            Stencil
            {
                Ref 64
                WriteMask 64
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            float3 Chance(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // where a pixel only grazes a thin triangle its middle lies outside it, and what is read there runs away
                float swing = clamp(i.a.x, 0.0, SPAN), there = saturate(i.a.z), bright = saturate(i.b.x), room = saturate(i.a.w), tone = clamp(i.b.w, 0.0, 6.0);
                float strong = lerp(_Between.x, 1.0, bright), px1 = Px();
                clip(there * room - 0.002);   // as dark as this no eye sees an edge

                float whole = 1.0, lead = 0.0;
                if (_WhyReveal.w > 0.5)
                {
                    float behind = i.way.y / max(fwidth(i.way.y), 1e-7) / px1;
                    clip(behind);
                    whole = saturate(behind / 1.5);
                    lead = exp(-(behind - 1.5) * (behind - 1.5) * 0.64) * strong * _Blade.z;
                    tone *= 1.0 + _WhyReveal.z * exp(-i.way.y / max(_WhyReveal2.z, 1e-4));
                }

                // the light that runs along time: a soft head, a long tail behind it
                float past = _Run.x - i.way.x;
                float run = _Run.z * (past > 0 ? exp(-past / _Run.y) : exp(-past * past / 0.004));

                if (_Rim > 0.5)
                {
                    float d = abs(i.b.y) / max(i.b.z, 0.5);
                    float rest = _Weave.w + _RunLight.y * run;
                    // where a name stands its rim is lit
                    int names = (int)_WhySpaceNameCount;
                    [loop] for (int k = 0; k < WHY_SPACE_NAMES; k++)
                    {
                        if (k >= names) break;
                        float4 n = _WhySpaceNames[k];
                        float off = (i.way.x - n.y) / max(n.z, 1e-3);
                        if (abs(i.size - n.x) < 0.01) rest += n.w * exp(-off * off * 2.0);
                    }

                    float line2 = exp(-d * d * 1.6) * strong * room * there * whole * tone * rest;
                    return half4(lerp(_Color.rgb, _Hot.rgb, saturate(line2 * 1.4 - 0.2)) * line2 * 1.35 * _Alpha, 0);
                }

                float angle = clamp(i.a.y, 0.0, ROUND), q;
                float2 dq, da2;
                float wide = Cells(swing, angle, q, dq, da2);
                float pxA = 1.0 / max(length(dq), 1e-6), pxB = 1.0 / max(length(da2), 1e-6);
                // by 64 cells the points repeat, so the count of cells may start again there and its seam never shows
                float along = q - _Cells.w, round2 = angle * _Cells.x / 1.5707963;
                float turn = dq.x * da2.y - dq.y * da2.x;
                // seen along the wall the lines that run out lie nearly on the rungs, and the two would draw one long hatching
                float square = saturate(abs(turn) * pxA * pxB);
                float out1 = smoothstep(0.2, 0.55, square) * (1.0 - _Quiet);
                turn = abs(turn) > 1e-9 ? 1.0 / turn : 0.0;
                float rungs = 0, rails = 0, matter = 0;
                [loop] for (int lev = 0; lev < 9; lev++)
                {
                    float n = exp2((float)lev);
                    float seen = smoothstep(_Cells.y * 0.42, _Cells.y * 0.95, wide / n);
                    if (seen <= 0) break;
                    float open = smoothstep(_Cells.y * 0.75, _Cells.y * 1.7, wide / n);
                    float slim = smoothstep(1.5, 5.0, min(pxA, pxB) / (n * px1));   // seen edge-on the lines would run together
                    open *= slim;
                    seen *= slim;
                    float da = abs(along * n - round(along * n)) * pxA / n, db = abs(round2 * n - round(round2 * n)) * pxB / n;
                    float w = _Cells.z * px1, faint = open / (1.0 + 0.25 * lev);
                    rungs = max(rungs, faint * (lev == 0 ? 1.0 : 1.0 - _Quiet) * exp(-da * da / (w * w)));
                    if (round(round2 * n) > 0.5) rails = max(rails, faint * out1 * exp(-db * db / (w * w)));

                    // a point of matter keeps its place in its cell: space carries it, and the points draw apart
                    float2 at = float2(along, round2) * n, home = floor(at);
                    float3 c1 = Chance(float3(home.x - 64.0 * n * floor(home.x / (64.0 * n)), home.y + 37.0 * lev, i.size * 7.0));
                    float3 c2 = Chance(float3(c1.xy * 511.0, home.y + 11.0));
                    if (turn != 0 && c1.z < _Matter.x)
                    {
                        float2 off = (at - home - (0.14 + 0.72 * c2.xy)) / n;
                        float2 px = float2(off.x * da2.y - off.y * dq.y, off.y * dq.x - off.x * da2.x) * turn;
                        float r = _Matter.y * px1 * (0.65 + 0.85 * c2.z);
                        matter = max(matter, lerp(_Matter.w * seen, 1.0, open) * seen * (0.3 + 0.7 * c2.z * c2.z) * exp(-dot(px, px) / (r * r)));
                    }
                }

                float fall = exp(-_Shade.x * angle);
                float dark = 1.0 - smoothstep(_Shade.y, _Shade.z, angle);
                float edge = angle / max(length(float2(ddx(angle), ddy(angle))), 1e-6) / (_Shade.w * px1);
                // where a shell turns away from the eye its own edge is no rim
                float under = exp(-edge) * 0.35 * strong * (1.0 - smoothstep(0.08, 0.35, angle)) + lead * fall * dark;
                float head = past / max(length(float2(ddx(i.way.x), ddy(i.way.x))), 1e-7) / px1;
                under += _RunLight.z * _Run.z * exp(-head * head * 0.12) * fall * dark * strong;
                float wall = (_Weave.x * (1.0 - 0.3 * _Quiet) * (0.12 + 0.88 * fall) + (rails * _Weave.y + rungs * _Weave.z) * fall * dark * lerp(_Between.y, 1.0, bright)) * (1.0 + _RunLight.x * run);
                float grains = matter * _Matter.z * sqrt(fall) * dark * lerp(0.6, 1.0, bright) * (1.0 + 0.5 * run);
                float shine = (wall * dark + under + grains) * there * tone;
                float solid = room * whole * smoothstep(0.0, 0.35, there) * step(0.001, dark) * smoothstep(0.0, 0.2, _Alpha);
                float3 rgb = lerp(_Color.rgb, _Hot.rgb, saturate(shine * 1.2 - 0.1)) * shine;
                rgb += float3(0.0, 0.16, 0.09) * matter * grains * there * tone;   // the brightest burn a little hotter
                return half4(rgb * room * whole * _Alpha + _Ground.rgb * solid, solid);
            }
            ENDHLSL
        }

        // which shell stands at a pixel, and how much room its cells have, for the check that SpaceSight.cs sees the same
        Pass
        {
            Name "WhySpaceSeen"
            Tags { "LightMode" = "WhySpaceSeen" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            float4 frag(Varyings i) : SV_Target
            {
                float there = saturate(i.a.z) * saturate(i.a.w), q;
                float2 dq, da;
                float wide = Cells(clamp(i.a.x, 0.0, SPAN), clamp(i.a.y, 0.0, ROUND), q, dq, da);
                clip(min(there - 0.2, _Shade.z - 0.1 - i.a.y));
                return float4(i.size, wide, i.a.y, there);
            }
            ENDHLSL
        }

        // the law at a grid of arcs and sizes, for the check that it is SpaceLaw.cs's
        Pass
        {
            Name "WhySpaceProbe"
            Tags { "LightMode" = "WhySpaceProbe" }
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex place
            #pragma fragment frag
            #pragma target 3.5

            struct Point
            {
                float4 posCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Point place(float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Point o;
                o.posCS = float4(uv * 2.0 - 1.0, 0.5, 1.0);
                o.uv = uv;
                return o;
            }

            float4 frag(Point i) : SV_Target
            {
                float u = lerp(_Probe.x, _Probe.y, i.uv.x), size = lerp(_Probe.z, _Probe.w, i.uv.y);
                return float4(u, size, WhySpaceRho(u, size), WhySpaceSwing(u, size));
            }
            ENDHLSL
        }
    }
}
