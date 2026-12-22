// Space as the wheel of a radial compressor (ExpansionGridLayer): every size we know by name is a blade that peels off our own line and sweeps
// outward, cut from a few flat facets (WhyFacet.hlsl): a lip outside its rim, a ridge along it, a foot that lies behind. The facets run outward
// along the blades and grow as they go, each by the same factor: that is what space does here. The mesh only says which blade, which facet and which
// corner of it; the law (WhySpace.hlsl) places it, so the same blades serve every view. SpaceSight.cs says the same on the processor.
Shader "Why/SpaceBlade"
{
    Properties
    {
        _Color ("The red of matter", Color) = (1, 0.048, 0.028, 1)
        _Ground ("The dark a blade is made of", Color) = (0.012, 0.013, 0.018, 1)
        _Alpha ("Light of the whole; the blades stay as solid", Range(0, 1)) = 1
        _Quiet ("Behind another story: 1 = dark facets", Range(0, 1)) = 0
        _Rim ("Draws the lit edges, not the blades", Float) = 0
        _Form ("Angle a blade reaches down at its root, at its tip (radians), e-folds over which it narrows, breadth of its lip (a share of how far out)", Vector) = (1.35, 0.40, 1.9, 0.07)
        _Sculpt ("How far the ridge stands out (a share of how far out), e-folds the foot lies behind, so much more at the tip", Vector) = (0.07, 0.6, 1.3, 0)
        _Cells ("E-folds a facet is long, -, line (px), facets run out so far", Vector) = (0.3, 0, 0.8, 0)
        _Gain ("Light of the faces, of the edges, how much facets differ, light of the lip", Vector) = (1.45, 1.25, 0.4, 1.3)
        _Ends ("E-folds after which a blade ends", Float) = 3.4
        _Run ("The light that runs along time: how far it is (units of the path), its tail, its strength, the breadth of its head", Vector) = (0, 1.2, 0, 0.3)
        _Hover ("The blade under the pointer: its size, how much it is lit", Vector) = (-99, 0, 0, 0)
        _Dims ("Dimming an e-fold", Float) = 0.06
        _Blade ("While the graph grows: units a foot is later than its rim at most, share of its age, light of the edge", Vector) = (0.4, 0.05, 0.9, 0)
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 1
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "WhyCommon.hlsl"
    #include "WhySpace.hlsl"
    #include "WhyFacet.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Color;
        float4 _Ground;
        float _Alpha;
        float _Quiet;
        float _Rim;
        float4 _Form;
        float4 _Sculpt;
        float4 _Cells;
        float4 _Gain;
        float _Ends;
        float4 _Run;
        float4 _Hover;
        float _Dims;
        float4 _Blade;
        float _ZWrite;
        float4 _Probe;
    CBUFFER_END

    // how far each blade has peeled off our line (0 to 1, from the smallest)
    #define WHY_BLADES 16
    float _WhySpaceOpen[WHY_BLADES];
    // the share of its light each has: less for a bare one beside those that carry a body (ExpansionGridLayer)
    float _WhySpaceLit[WHY_BLADES];

    #define SPAN _WhySpaceFade.w
    #define ROWS 3.0            // facets from the rim of a blade down to its foot (BladeForm.Rows)

    struct Attributes
    {
        // size (log10 m), which facet along (halves in every other row), which row: -1 the outer edge of its lip, 0 its rim, ROWS its foot
        float3 pos : POSITION;
        // the blade's rank; highlight id; of a facet: which corner, else the side of the line (-1, 1); whole number of the facet along, or the end
        // of the line's piece (0, 1)
        float4 p : TEXCOORD0;
        float3 other : TEXCOORD1;  // of a line: its other end (along, row), how strong it is
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 posCS : SV_POSITION;
        float4 a : TEXCOORD0;      // e-folds since birth, row, how much of it there is, share of its light
        float4 b : TEXCOORD1;      // -, side (px), half width (px), how it stands to what is pointed at
        nointerpolation float4 c : TEXCOORD2;   // its size, the facet's own number, how far the running light is past it
        float3 way : TEXCOORD3;    // along the path (units from the focus); while the graph grows: units behind the edge of the growing blade; strength of a line
        float3 at : TEXCOORD4;     // in the world
        float3 corner : TEXCOORD5; // share of each corner of the facet
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float Px() { return max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0); }

    float2 Screen(float3 w)
    {
        float4 c = TransformWorldToHClip(w);
        return c.xy / max(c.w, 1e-3) * 0.5 * _ScreenParams.xy;
    }

    float Reaches(float swing) { return lerp(_Form.x, _Form.y, smoothstep(0.0, _Form.z, swing)); }

    // where a corner of a blade stands in the world. along: facets from the root; row: from the rim
    float3 Corner(float size, float along, float row, float open, out float swing, out float u, out float sLin, out float rho)
    {
        float born = WhySpaceBorn(size), free = size > _WhySpaceSize.z ? 1.0 : 0.0;
        float from = free > 0.5 ? _WhySpaceRange.x : max(born, _WhySpaceRange.x), full = min(born + _Ends, _WhySpaceRange.y);
        float to = from + max(full - from, 0.0) * open, t = max(row, 0.0) / ROWS, x = max(along, 0.0);
        // the greatest leave the Big Bang all at once, as fast as space then grew: there they are cut finest
        x = free > 0.5 ? x * x / (x + 3.0) * 1.35 : x;
        float growth = from + x * _Cells.x - _Sculpt.y * t * smoothstep(0.0, 3.0, x);
        growth = clamp(growth, from, max(to - _Sculpt.z * _Sculpt.y * t, from));
        u = WhySpaceArcAt(growth);
        swing = WhySpaceSwing(u, size);
        rho = WhySpaceReach(swing);
        float stands = saturate(swing * 1.5), angle = Reaches(swing) * t * open, lip = row < -0.5 ? _Form.w * stands : 0.0;
        float out1 = 1.0 + lip + (row > 0.5 && row < 1.5 ? _Sculpt.x * stands : 0.0);
        float3 w = WhyToWorld(float3(u, 0, rho * out1 * cos(angle)), sLin);
        w.y -= rho * _WhyWarpB.w * (sin(angle) + lip * 0.35);
        return w;
    }

    Varyings vert(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

        int rank = clamp((int)(v.p.x + 0.5), 0, WHY_BLADES - 1);
        float open = _WhySpaceOpen[rank], size = v.pos.x, row = v.pos.z, run = frac(_Cells.w);
        float along = v.pos.y - 1.0 + run;
        float swing, u, sLin, rho;
        float3 w = Corner(size, along, row, open, swing, u, sLin, rho);
        float born = WhySpaceBorn(size);
        if (open <= 0.001 || min(born + _Ends, _WhySpaceRange.y) <= max(born, _WhySpaceRange.x)) { o.posCS = float4(0, 0, -10, 1); return o; }

        float sigma = WhyBaseSigma(u, WhyYearsAgo(u));
        float there = WhyFocusFade(sLin) * smoothstep(0.0, 0.12, swing) * exp(-_Dims * max(swing, 0)) * WhySpaceThere(w, swing, sigma);
        float path = lerp(sigma - _WhyWarpA.x, sLin, saturate(_WhyWarpA.z));
        o.way.x = path;

        // while the graph grows a blade ends in an edge: its rim runs ahead, its foot follows, and the farther out the later
        o.way.y = 1.0;
        if (_WhyReveal.w > 0.5)
        {
            float uBorn = WhySpaceArcAt(max(born, _WhySpaceRange.x)), age = max(_WhyReveal.x - WhyBaseSigma(uBorn, WhyYearsAgo(uBorn)), 0.0);
            float longer = 1.0 + rho * _WhyWarpB.w / _WhyBaseB.z;   // a turn of the clock is that much longer out there
            o.way.y = _WhyReveal.x - sigma - WHY_SPACE_LATE * rho - min(_Blade.x, _Blade.y * age) / longer * pow(max(row, 0.0) / ROWS, 0.67);
        }
        else there *= 1.0 - _WhyBack;

        float4 c = TransformWorldToHClip(w);
        if (c.w < 1e-3) { o.posCS = float4(0, 0, -10, 1); return o; }
        float glow = 1.0, others = 1.0;
        WhyHighlight(v.p.y, glow, others);
        glow = clamp(glow, 1.0, 12.0);
        float pointed = abs(size - _Hover.x) < 0.01 ? _Hover.y : 0.0;

        o.b = float4(1.0, 0, 0, others * (1.0 + 0.08 * (glow - 1.0) + 0.7 * pointed));
        if (_Rim > 0.5)
        {
            // a piece of an edge from one corner to the next, straight, with square ends that meet
            float s2, u2, l2, r2, back = v.p.w > 0.5 ? -1.0 : 1.0;
            float3 w2 = Corner(size, v.other.x - 1.0 + run, v.other.y, open, s2, u2, l2, r2);
            float2 way = (Screen(w2) - Screen(w)) * back;
            float l = length(way);
            way = l > 1e-4 ? way / l : float2(1, 0);
            float half2 = (0.55 + 0.6 * v.other.z + 0.6 * pointed) * Px();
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
            o.way.z = v.other.z;
        }
        else
        {
            o.corner = v.p.z < 0.5 ? float3(1, 0, 0) : v.p.z < 1.5 ? float3(0, 1, 0) : float3(0, 0, 1);
        }

        // the light that runs along time goes from facet to facet: one takes it for all its corners (the first vertex speaks for the triangle)
        float past = _Run.x - path;
        o.posCS = c;
        o.a = float4(swing, row, there, _WhySpaceLit[rank]);
        o.c = float4(size, fmod(v.p.w - 2.0 * floor(_Cells.w) + 256.0, 128.0), _Run.z * (past > 0 ? exp(-past / _Run.y) : exp(-past * past / (_Run.w * _Run.w))), 0);
        o.at = w;
        return o;
    }

    float Chance(float2 p)
    {
        float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
        q += dot(q, q.yzx + 33.33);
        return frac((q.x + q.y) * q.z);
    }

    // the room (px at 1080p) down one facet: how far apart two rows stand
    float Room(float row) { return 1.0 / max(length(float2(ddx(row), ddy(row))), 1e-6) / Px(); }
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
                float there = saturate(i.a.z), stands = clamp(i.b.w, 0.0, 6.0), px1 = Px();
                clip(there - 0.002);   // as dark as this no eye sees an edge

                float whole = 1.0, lead = 0.0;
                if (_WhyReveal.w > 0.5)
                {
                    float behind = i.way.y / max(fwidth(i.way.y), 1e-7) / px1;
                    clip(behind);
                    whole = saturate(behind / 1.5);
                    lead = exp(-(behind - 1.5) * (behind - 1.5) * 0.64) * _Blade.z;
                    stands *= 1.0 + _WhyReveal.z * exp(-i.way.y / max(_WhyReveal2.z, 1e-4));
                }

                float calm = 1.0 - 0.72 * _Quiet, lit = i.c.z * (1.0 - 0.8 * _Quiet);
                if (_Rim > 0.5)
                {
                    float d = abs(i.b.y) / max(i.b.z, 0.5);
                    float line2 = exp(-d * d * 1.6) * there * whole;
                    float strong = i.way.z * smoothstep(0.0, 0.9, i.a.x);
                    float edge = line2 * strong * stands * _Gain.y * calm * (1.0 - 0.4 * _Quiet);
                    float3 glowing = max(WhyFacetLight(_Color.rgb, 0.0, edge, lit) - 0.006, 0.0);
                    return half4((glowing * _Alpha + lead * line2 * _Color.rgb) * i.a.w, 0);
                }

                // flat: one tone for the whole facet, by the light it turns to
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float own = Chance(float2(i.c.y + 13.0 * floor(i.a.y + 1.0), i.c.x * 7.0 + 3.0));
                bool lip = i.a.y < -0.001;
                // the ridge folds a blade: the band above it takes the light, the one under it lies in its shade and fades toward the foot
                float fall = i.a.y > 1.001 ? lerp(0.5, 0.25, (i.a.y - 1.0) * 0.5) : 1.0;
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, own, _Gain.z);
                tone = (tone + 0.07) * _Gain.x * (lip ? _Gain.w : 1.0);
                float edge = WhyFacetEdge(i.corner, float3(0, 0, 0), 1.0, 0.07 * calm) + lead * fall;
                float3 rgb = WhyFacetLight(_Color.rgb, tone * fall * calm * stands, edge * stands, lit * 0.7);
                float solid = whole * smoothstep(0.0, 0.35, there) * smoothstep(0.0, 0.2, _Alpha);
                return half4(rgb * there * whole * _Alpha * i.a.w + _Ground.rgb * solid, solid);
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
                float there = saturate(i.a.z);
                clip(there - 0.2);
                return float4(i.c.x, Room(i.a.y), i.a.y, there);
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
