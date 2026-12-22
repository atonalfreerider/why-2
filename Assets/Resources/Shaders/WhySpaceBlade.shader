// Space opening inside space, as the wheel of a radial compressor (ExpansionGridLayer): every size we know by name is a blade that peels off our
// own line and sweeps outward, cut from flat facets with lit edges; between two of them stands a small fin for every power of ten that lies
// between their sizes, as splitter blades stand between the full ones. The facets run outward along the blades and grow as they go, each by the
// same factor: that is what space does here. The mesh only says which blade, which facet and which corner of it; the law (WhySpace.hlsl) places it,
// so the same blades serve every view and peel off anew when one view turns into another.
Shader "Why/SpaceBlade"
{
    Properties
    {
        [HDR] _Color ("Light", Color) = (1, 0.06, 0.035, 1)
        [HDR] _Hot ("Light where it is strongest", Color) = (1, 0.17, 0.09, 1)
        _Ground ("The dark a blade is made of", Color) = (0.012, 0.013, 0.018, 1)
        _Alpha ("Light of the whole; the blades stay as solid", Range(0, 1)) = 1
        _Quiet ("Behind another story: 1 = no fins, quiet facets", Range(0, 1)) = 0
        _Rim ("Draws the lit edges, not the blades", Float) = 0
        _Between ("Light of the edge of a fin, of its facets", Vector) = (0.42, 0.7, 0, 0)
        _Gap ("Room (px) at which a fin begins to show, and is all there", Vector) = (16, 60, 0, 0)
        _Cells ("E-folds a facet is long, room (px) at which one splits, line (px), facets run out so far", Vector) = (0.25, 60, 0.8, 0)
        _Weave ("Light of a facet, of its edges, of its finer edges, of a blade's own edge at rest", Vector) = (0.62, 0.13, 0.08, 1.0)
        _Shade ("Fall of light down the blade, how much facets differ, how much light comes from the side, glow under the edge (px)", Vector) = (0.9, 0.55, 1.0, 10)
        _Form ("Angle a blade reaches down at its root, at its tip (radians), e-folds over which it narrows, breadth of its top (a share of how far out)", Vector) = (1.35, 0.40, 1.9, 0.11)
        _Fin ("Angle a fin reaches down, e-folds after which it begins, breadth of its top, e-folds earlier that it ends", Vector) = (0.10, 0.45, 0.035, 0.8)
        _Rake ("E-folds the foot of a blade lies behind its top", Float) = 0.6
        _Ends ("E-folds after which a blade ends", Float) = 3.3
        _Run ("The light that runs along time: how far it is (units of the path), its tail (units), its strength", Vector) = (0, 1.2, 0, 0)
        _RunLight ("What it adds to a facet, to an edge", Vector) = (1.9, 0.9, 0, 0)
        _Hover ("The blade under the pointer: its size, how much it is lit", Vector) = (-99, 0, 0, 0)
        _Dims ("Dimming an e-fold", Float) = 0.06
        _Lamp ("Where the light comes from", Vector) = (-0.75, 0.35, -0.55, 0)
        _Blade ("While the graph grows: units a foot is later than its top at most, share of its age, light of the edge", Vector) = (0.4, 0.05, 0.9, 0)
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
        float4 _Shade;
        float4 _Form;
        float4 _Fin;
        float _Rake;
        float _Ends;
        float4 _Run;
        float4 _RunLight;
        float4 _Hover;
        float _Dims;
        float4 _Lamp;
        float4 _Blade;
        float _ZWrite;
        float4 _Probe;
    CBUFFER_END

    // The names that stand on edges just now (SpaceNames): size of the blade, where along the path, half the stretch it lights (units), its light.
    #define WHY_SPACE_NAMES 12
    float4 _WhySpaceNames[WHY_SPACE_NAMES];
    float _WhySpaceNameCount;

    #define SPAN _WhySpaceFade.w
    #define ROWS 3.0            // facets from the top of a blade down to its foot (ExpansionGridLayer.Rows)

    struct Attributes
    {
        float3 pos : POSITION;     // size (log10 m), which facet along (halves in every other row), which row: -1 the outer edge of its top, 0 its top, ROWS its foot
        float4 p : TEXCOORD0;      // 1 = a blade, 0 = a fin; highlight id; of a facet: which corner, else the side of the line (-1, 1); whole number of the facet along, or the end of the line's piece (0, 1)
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 posCS : SV_POSITION;
        float4 a : TEXCOORD0;      // e-folds since birth, angle down from the top, how much of it there is, room for a fin
        float4 b : TEXCOORD1;      // bright, side (px), half width (px), light by what is pointed at
        nointerpolation float2 size : TEXCOORD2;   // its size, the facet's own number
        float2 way : TEXCOORD3;    // along the path (units from the focus); while the graph grows: units behind the edge of the growing blade
        float3 at : TEXCOORD4;     // in the world
        float3 corner : TEXCOORD5; // share of each corner of the facet
        float2 grid : TEXCOORD6;   // facets along, rows down
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float Px() { return max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0); }

    float2 Screen(float3 w)
    {
        float4 c = TransformWorldToHClip(w);
        return c.xy / max(c.w, 1e-3) * 0.5 * _ScreenParams.xy;
    }

    float Reaches(float swing, float bright) { return bright > 0.5 ? lerp(_Form.x, _Form.y, smoothstep(0.0, _Form.z, swing)) : _Fin.x; }

    // a corner of the lattice in the world. along: facets from the root; row: from the top
    float3 Corner(float size, float along, float row, float bright, out float swing, out float angle, out float u, out float sLin, out float rho)
    {
        float born = WhySpaceBorn(size), free = size > _WhySpaceSize.z ? 1.0 : 0.0;
        float from = free > 0.5 ? _WhySpaceRange.x : max(born, _WhySpaceRange.x), to = min(born + _Ends - (bright > 0.5 ? 0.0 : _Fin.w), _WhySpaceRange.y);
        float t = max(row, 0.0) / ROWS, x = max(along, 0.0);
        // the greatest leave the Big Bang all at once, as fast as space then grew: there they are cut finest
        x = free > 0.5 ? x * x / (x + 3.0) * 1.35 : x;
        float growth = from + x * _Cells.x + (bright > 0.5 ? 0.0 : _Fin.y) - _Rake * t * smoothstep(0.0, 3.0, x);
        growth = clamp(growth, from, max(to - 1.3 * _Rake * t, from));
        u = WhySpaceArcAt(growth);
        swing = WhySpaceSwing(u, size);
        rho = WhySpaceReach(swing);
        angle = Reaches(swing, bright) * t;
        float top = row < 0.0 ? 1.0 + (bright > 0.5 ? _Form.w : _Fin.z) * saturate(swing * 1.5) : 1.0;
        float3 w = WhyToWorld(float3(u, 0, rho * top * cos(angle)), sLin);
        w.y -= rho * _WhyWarpB.w * (sin(angle) + (top - 1.0) * 0.35);
        return w;
    }

    Varyings vert(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

        float size = v.pos.x, bright = v.p.x, row = v.pos.z, run = frac(_Cells.w), along = v.pos.y - 1.0 + run;
        float swing, angle, u, sLin, rho;
        float3 w = Corner(size, along, row, bright, swing, angle, u, sLin, rho);
        float born = WhySpaceBorn(size);
        if (min(born + _Ends, _WhySpaceRange.y) <= max(born, _WhySpaceRange.x)) { o.posCS = float4(0, 0, -10, 1); return o; }

        float sigma = WhyBaseSigma(u, WhyYearsAgo(u));
        float there = WhyFocusFade(sLin) * smoothstep(0.0, 0.12, swing) * exp(-_Dims * max(swing, 0)) * WhySpaceThere(w, swing, sigma);
        o.way.x = lerp(sigma - _WhyWarpA.x, sLin, saturate(_WhyWarpA.z));

        // while the graph grows a blade ends in an edge: its top runs ahead, its foot follows, and the farther out the later
        o.way.y = 1.0;
        if (_WhyReveal.w > 0.5)
        {
            float uBorn = WhySpaceArcAt(max(born, _WhySpaceRange.x)), age = max(_WhyReveal.x - WhyBaseSigma(uBorn, WhyYearsAgo(uBorn)), 0.0);
            float longer = 1.0 + rho * _WhyWarpB.w / _WhyBaseB.z;   // a turn of the clock is that much longer out there
            o.way.y = _WhyReveal.x - sigma - WHY_SPACE_LATE * rho - min(_Blade.x, _Blade.y * age) / longer * pow(angle / 0.9, 0.67);
        }
        else there *= 1.0 - _WhyBack;

        float room = 1.0;
        if (bright < 0.5)
        {
            // a fin opens once there is room for it, and never behind another story
            float3 rim = WhyToWorld(float3(u, 0, rho)), next = WhyToWorld(float3(u, 0, WhySpaceRho(u, size + 1.0)));
            room = smoothstep(_Gap.x, _Gap.y, length(Screen(next) - Screen(rim)) / Px()) * (1.0 - _Quiet);
        }

        float4 c = TransformWorldToHClip(w);
        if (c.w < 1e-3) { o.posCS = float4(0, 0, -10, 1); return o; }
        float glow, others;
        WhyHighlight(v.p.y, glow, others);
        glow = clamp(glow, 1.0, 12.0);
        float pointed = abs(size - _Hover.x) < 0.01 ? _Hover.y : 0.0;
        o.b = float4(bright, 0, 0, others * (1.0 + (_Rim > 0.5 ? 0.3 : 0.1) * (glow - 1.0) + (_Rim > 0.5 ? 0.9 : 0.55) * pointed));
        if (_Rim > 0.5)
        {
            // a piece of the edge from one corner to the next, straight, with square ends that meet
            float s2, a2, u2, l2, r2, back = frac(v.p.w * 0.5) > 0.2 ? -1.0 : 1.0;
            bool tip = v.p.w > 1.5;
            float3 w2 = Corner(size, along + (tip ? 0.0 : back), row + (tip ? back : 0.0), bright, s2, a2, u2, l2, r2);
            float2 way = (Screen(w2) - Screen(w)) * back;
            float l = length(way);
            way = l > 1e-4 ? way / l : float2(1, 0);
            float half2 = ((bright > 0.5 ? (tip ? 1.0 : row > 0.5 ? 0.7 : 1.3) : 0.7) + 0.5 * pointed) * Px();
            float reach = half2 + 1.5;
            c.xy += (float2(-way.y, way.x) * v.p.z - way * back * 0.35) * reach * 2.0 / _ScreenParams.xy * c.w;
            // a hair before its own blade
            #if UNITY_REVERSED_Z
            c.z *= 1.004;
            #else
            c.z -= 0.002 * (c.z + c.w);
            #endif
            o.b.y = v.p.z * reach;
            o.b.z = half2;
        }
        else o.corner = v.p.z < 0.5 ? float3(1, 0, 0) : v.p.z < 1.5 ? float3(0, 1, 0) : float3(0, 0, 1);

        o.posCS = c;
        o.a = float4(swing, row > 0.0 ? angle : row, there, room);
        o.size = float2(size, fmod(v.p.w - 2.0 * floor(_Cells.w) + 256.0, 128.0));
        o.at = w;
        o.grid = float2(along, row);
        return o;
    }

    // the room (px at 1080p) of a facet: the side of a square as large as two of them
    float Room(float2 grid)
    {
        float2 dx = ddx(grid), dy = ddy(grid);
        return 1.0 / sqrt(max(abs(dx.x * dy.y - dx.y * dy.x), 1e-9)) / Px();
    }

    float Chance(float2 p)
    {
        float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
        q += dot(q, q.yzx + 33.33);
        return frac((q.x + q.y) * q.z);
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

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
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
                    // where a name stands its edge is lit
                    int names = (int)_WhySpaceNameCount;
                    [loop] for (int k = 0; k < WHY_SPACE_NAMES; k++)
                    {
                        if (k >= names) break;
                        float4 n = _WhySpaceNames[k];
                        float off = (i.way.x - n.y) / max(n.z, 1e-3);
                        if (abs(i.size.x - n.x) < 0.01) rest += n.w * exp(-off * off * 2.0);
                    }

                    if (i.grid.y > 0.5) rest *= 0.42;   // the foot of a blade
                    float line2 = exp(-d * d * 1.6) * strong * room * there * whole * tone * rest;
                    return half4(lerp(_Color.rgb, _Hot.rgb, saturate(line2 * 1.4 - 0.2)) * line2 * 1.35 * _Alpha, 0);
                }

                // flat: one light for the whole facet
                float3 n = normalize(cross(ddy(i.at), ddx(i.at)) + 1e-9), eye = normalize(_WorldSpaceCameraPos - i.at);
                if (dot(n, eye) < 0) n = -n;
                float lamp = saturate(dot(n, normalize(_Lamp.xyz))), side = 1.0 - saturate(dot(n, eye));
                float own = Chance(float2(i.size.y + 13.0 * floor(i.grid.y + 1.0), i.size.x * 7.0 + 3.0));
                bool top = i.grid.y < 0.0;
                float down = max(i.grid.y, 0.0) / ROWS, fall = exp(-_Shade.x * down * down * 2.2 - 0.35 * down);
                float facet = (0.045 + _Shade.z * lamp * lamp * lamp + 0.10 * side * side) * lerp(1.0, 0.35 + 1.3 * own, _Shade.y) * fall;
                if (top) facet = 0.70 + 0.55 * lamp + 0.45 * own;

                // its edges: how many pixels to each, and the finer ones as one comes nearer
                float3 slope = max(fwidth(i.corner), 1e-6), away = i.corner / slope / px1;
                float w = _Cells.z, wide = Room(i.grid);
                float slim = smoothstep(4.0, 14.0, wide);
                float3 near3 = exp(-away * away / (w * w));
                float lines = max(near3.x, max(near3.y, near3.z)) * slim, fine = 0.0;
                [loop] for (int lev = 1; lev < 7; lev++)
                {
                    float k = exp2((float)lev), open = smoothstep(_Cells.y * 1.6, _Cells.y * 3.2, wide / k * 2.0);
                    if (open <= 0) break;
                    float3 q = abs(i.corner * k - round(i.corner * k)) / k / slope / px1;
                    float3 e = exp(-q * q / (w * w));
                    fine = max(fine, max(e.x, max(e.y, e.z)) * open / lev);
                }

                float edge = top ? 1e3 : i.a.y / max(length(float2(ddx(i.a.y), ddy(i.a.y))), 1e-6) / (_Shade.w * px1);
                float under = exp(-edge) * 0.30 * strong + lead * fall;
                float calm = 1.0 - 0.75 * _Quiet;
                float shine = (facet * _Weave.x * (1.0 - 0.45 * _Quiet) + (lines * _Weave.y + fine * _Weave.z) * fall * calm + under) * lerp(_Between.y, 1.0, bright) * (1.0 + _RunLight.x * run * (0.4 + 0.6 * own));
                shine *= there * tone;
                float solid = room * whole * smoothstep(0.0, 0.35, there) * smoothstep(0.0, 0.2, _Alpha);
                float3 rgb = lerp(_Color.rgb, _Hot.rgb, saturate(shine * 1.2 - 0.1)) * shine;
                return half4(rgb * room * whole * _Alpha + _Ground.rgb * solid, solid);
            }
            ENDHLSL
        }

        // which blade stands at a pixel, and how much room its facets have, for the check that SpaceSight.cs sees the same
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
                float there = saturate(i.a.z) * saturate(i.a.w);
                clip(there - 0.2);
                return float4(i.size.x, Room(i.grid), max(i.a.y, 0.0), there);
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
