// Space as the wheel of a radial compressor (ExpansionGridLayer): every size we know by name is a blade that leaves our own line, runs with it for a
// while and then bends outward and back. A blade is a folded wall: flat panels (WhyFacet.hlsl) hang straight down from its bright rim and have no end; what
// ends is their light. The panels run outward along it and grow as they go, each by the same factor. Between two blades lie the lines of the sizes between
// them, as on logarithmic paper: two at ten and at a hundred times, so that one sees three steps of ten from blade to blade, and finer ones where they have
// room. The mesh only says which blade, which panel and how deep under the rim; the law (WhySpace.hlsl) places it, so the same blades serve every view.
// SpaceSight.cs says the same on the processor.
Shader "Why/SpaceBlade"
{
    Properties
    {
        _Color ("The red of matter", Color) = (1, 0.048, 0.028, 1)
        _Ground ("The dark a blade is made of", Color) = (0.012, 0.013, 0.018, 1)
        _Alpha ("Light of the whole; the blades stay as solid", Range(0, 1)) = 1
        _Quiet ("Behind another story: 1 = dark facets", Range(0, 1)) = 0
        _Rim ("Draws the lit edges and the lines between the blades, not the blades", Float) = 0
        _Part ("Of the blades: 0 all, 1 what stands whole and hides what is behind it, 2 what is about to go, and hides nothing", Float) = 0
        _Lip ("Breadth of the lip outside the rim (a share of how far out)", Float) = 0.05
        _Deep ("Down a blade: units in which its light falls off, by which power; where it goes out, where it is gone (units)", Vector) = (1.3, 0.6, 28, 100)
        _Lines ("Down a fold: by which power of the wall's light its own falls off. A fine line between two blades: px to the next (at 1080p) from which on it shows, at which it is whole; one of ten: from which on it shows", Vector) = (0.5, 9, 18, 3)
        _Between ("How strong the lines between two blades are: at ten and a hundred times; at two, three ... nine times; across, from line to line. Powers of ten from a blade to the next", Vector) = (0.65, 0.2, 0.24, 3)
        _Marks ("Across a wall at every so many units of its depth: they show from so far off, are whole from so far off (units)", Vector) = (25, 45, 0, 0)
        _Cells ("E-folds a panel is long, -, -, panels run out so far", Vector) = (0.25, 0, 0, 0)
        _Gain ("Light of the faces, of the edges, how much facets differ, light of the lip", Vector) = (1.7, 1.3, 1, 1.3)
        _Run ("A light goes out along each blade as the one on our line passes its root: where that one is (units of the path), e-folds a unit of its way, strength, tail (e-folds)", Vector) = (0, 0.4, 0, 0.55)
        _Hover ("The blade under the pointer: its size, how much it is lit", Vector) = (-99, 0, 0, 0)
        _Blade ("While the graph grows: units a wall is later by each e-fold of its depth at most, share of its age, light of the edge", Vector) = (0.12, 0.02, 0.9, 0)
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
        float _Part;
        float _Lip;
        float4 _Deep;
        float4 _Lines;
        float4 _Between;
        float4 _Marks;
        float4 _Cells;
        float4 _Gain;
        float4 _Run;
        float4 _Hover;
        float4 _Blade;
        float _ZWrite;
        float4 _Probe;
    CBUFFER_END

    // how far each blade has peeled off our line (0 to 1, from the smallest)
    #define WHY_BLADES 16
    float _WhySpaceOpen[WHY_BLADES];

    // the room the small rules have before the blades (RootsLayer): its middle and half its size in shares of the screen; there no blade shows; and how far
    // beside and over it they come back (shares of the screen's height), how much of all that
    float4 _WhySpaceKept, _WhySpaceKeptBy;

    struct Attributes
    {
        // size (log10 m), which panel along, how deep under the rim (units; below 0: the outer edge of its lip)
        float3 pos : POSITION;
        // the blade's rank; highlight id; of a facet: which corner, else the side of the line (-1, 1); whole number of the facet along, or the end
        // of the line's piece (0, 1)
        float4 p : TEXCOORD0;
        // of a facet: its row; of a line: its other end (along, deep), how strong it is; and if it lies between two blades the powers of ten to the next line (above 0),
        // or if it runs across from one size to the next those to its other end (below 0)
        float4 other : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 posCS : SV_POSITION;
        float4 a : TEXCOORD0;      // e-folds from its root, along the path (units from the focus), how it stands to what is pointed at, strength of a line
        float4 b : TEXCOORD1;      // side (px), half width (px); while the graph grows: units behind the edge of the growing blade, how much later by depth
        nointerpolation float4 c : TEXCOORD2;   // its size, the facet's own number, how far the running light is past it, its row
        float3 at : TEXCOORD3;     // in the world
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float Px() { return max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0); }

    // nearer to the plane of the eye than this (world units) a point has no place on the screen
    #define WHY_BEFORE_EYE 0.02

    // below this share a wall hides nothing behind it
    #define WHY_WHOLE 0.35

    float2 Screen(float4 c) { return c.xy / max(c.w, 1e-3) * 0.5 * _ScreenParams.xy; }
    float2 Screen(float3 w) { return Screen(TransformWorldToHClip(w)); }

    // where a corner of a blade stands in the world. along: panels from the root; deep: units under the rim. s: e-folds from the root
    // Each blade starts at 0 height at its own start point (s=0) and grows exponentially to 100m depth along its sweep, repeating per blade.
    float3 Corner(float size, float along, float deep, float open, out float s, out float path)
    {
        s = clamp(along * _Cells.x, 0.0, _WhySpace.w * open);
        float u = saturate(s / max(_WhySpace.w, 1e-4));
        float grow = (exp(3.5 * u) - 1.0) / (exp(3.5) - 1.0);
        float2 on = WhySpaceOn(size, s);
        float lip = deep < 0.0 ? _Lip * (on.y + 0.6 * _WhySpace.z * smoothstep(0.0, 0.1, u)) : 0.0;
        path = on.x;
        float2 p = WhyOnPath(path, on.y + lip);
        return float3(p.x, -max(deep, 0.0) * grow * open * open - 0.35 * lip, p.y);
    }

    Varyings vert(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

        int rank = clamp((int)(v.p.x + 0.5), 0, WHY_BLADES - 1);
        float open = _WhySpaceOpen[rank], size = v.pos.x, run = frac(_Cells.w);
        float s, path;
        float3 w = Corner(size, v.pos.y - 1.0 + run, v.pos.z, open, s, path);
        if (open <= 0.001) { o.posCS = float4(0, 0, -10, 1); return o; }

        // the other end of a line, and what it lies on: 0 a blade, above 0 between two of them, below 0 across from one size to the next
        float kind = _Rim > 0.5 ? v.other.w : 0.0, back = v.p.w > 0.5 ? -1.0 : 1.0;
        float4 c = TransformWorldToHClip(w), c2 = c;
        if (_Rim > 0.5)
        {
            // an end behind the eye is drawn forward along the line to just before it
            float s2, path2;
            float3 w2 = Corner(size - min(kind, 0.0) * back, v.other.x - 1.0 + run, v.other.y, open, s2, path2);
            c2 = TransformWorldToHClip(w2);
            if (max(c.w, c2.w) < WHY_BEFORE_EYE) { o.posCS = float4(0, 0, -10, 1); return o; }
            if (c.w < WHY_BEFORE_EYE)
            {
                float on = (WHY_BEFORE_EYE - c.w) / (c2.w - c.w);
                c = lerp(c, c2, on);
                w = lerp(w, w2, on);
                s = lerp(s, s2, on);
                path = lerp(path, path2, on);
            }
            else if (c2.w < WHY_BEFORE_EYE) c2 = lerp(c2, c, (WHY_BEFORE_EYE - c2.w) / (c.w - c2.w));
        }

        // while the graph grows a blade ends in an edge: its rim runs ahead, the wall under it follows, and the farther out the later; what lies between two
        // blades comes with the smaller, the later one of them
        if (_WhyReveal.w > 0.5)
        {
            float age = _WhyReveal.x - (WhySpaceStart(kind == 0.0 ? size : rank * _Between.w) + _WhyWarpA.x);
            o.b.z = age - WHY_SPACE_LATE * s;
            o.b.w = min(_Blade.x, _Blade.y * max(age, 0.0));
        }

        float glow = 1.0, others = 1.0;
        WhyHighlight(v.p.y, glow, others);
        glow = clamp(glow, 1.0, 12.0);
        float pointed = kind == 0.0 && abs(size - _Hover.x) < 0.01 ? _Hover.y : 0.0;

        o.a = float4(s, path, others * (1.0 + 0.08 * (glow - 1.0) + 0.7 * pointed), 0);
        if (_Rim > 0.5)
        {
            // a piece of an edge from one corner to the next, straight, with square ends that meet
            float strong = kind == 0.0 ? v.other.z : kind < 0.0 ? _Between.z : kind > 0.99 ? _Between.x : _Between.y, thick = strong;
            float2 here = Screen(c), way = (Screen(c2) - here) * back;
            float l = length(way);
            way = l > 1e-4 ? way / l : float2(1, 0);
            if (kind != 0.0)
            {
                // a line between two blades stands where it has room beside the next one: those of ten nearly always, so that one counts three steps from blade to blade
                float s3, path3;
                float room = abs(dot(Screen(Corner(size + max(kind, 0.0), v.pos.y - 1.0 + run + (kind < 0.0 ? 1.0 : 0.0), 0.0, open, s3, path3)) - here, float2(-way.y, way.x))) / Px();
                strong *= kind > 0.99 ? smoothstep(_Lines.w, _Lines.y + 1.0, room) : smoothstep(_Lines.y, _Lines.z, room);
            }
            else if (v.pos.z > 5.0 && v.pos.z == v.other.y) strong *= smoothstep(_Marks.x, _Marks.y, distance(w, _WorldSpaceCameraPos)); // close by they would be stray dashes

            if (strong < 0.004) { o.posCS = float4(0, 0, -10, 1); return o; }

            float half2 = (0.55 + 0.6 * thick + 0.6 * pointed) * Px();
            float reach = half2 + 1.5;
            c.xy += (float2(-way.y, way.x) * v.p.z - way * back * 0.35) * reach * 2.0 / _ScreenParams.xy * c.w;
            // a hair before its own blade
            #if UNITY_REVERSED_Z
            c.z *= 1.004;
            #else
            c.z -= 0.002 * (c.z + c.w);
            #endif
            o.b.xy = float2(v.p.z * reach, half2);
            o.a.w = strong;
        }

        // the light that goes out along a blade goes from facet to facet: one takes it for all its corners (the first vertex speaks for the triangle)
        float past = (_Run.x - WhySpaceStart(size)) * _Run.y - s;
        o.posCS = c;
        o.c = float4(size, fmod(v.p.w - 2.0 * floor(_Cells.w) + 256.0, 128.0), _Run.z * (past > 0 ? exp(-past / _Run.w) : exp(-past * past / 0.02)), v.other.x);
        o.at = w;
        return o;
    }

    float Chance(float2 p)
    {
        float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
        q += dot(q, q.yzx + 33.33);
        return frac((q.x + q.y) * q.z);
    }

    // none of a blade shows in the room the small rules have before it, and it comes back slowly round that room's corner (RootsLayer.Open)
    float Kept(float4 posCS)
    {
        float2 off = max((abs(GetNormalizedScreenSpaceUV(posCS) - _WhySpaceKept.xy) - _WhySpaceKept.zw) * float2(_ScreenParams.x / _ScreenParams.y, 1.0) / max(_WhySpaceKeptBy.xy, 1e-4) + _WhySpaceKeptBy.w, 0.0);
        float back = smoothstep(0.0, 1.0, length(off) - _WhySpaceKeptBy.w);
        return lerp(1.0, back * back, _WhySpaceKeptBy.z);
    }

    // the share of its light a blade keeps so deep under its rim (BladeForm.Light)
    float Light(float deep) { return pow(1.0 + deep / _Deep.x, -_Deep.y); }

    // how much of a blade is there at a place of it: the picture's own fades, and nothing where the last of its light is gone (BladeForm.There)
    float There(Varyings i, float deep)
    {
        return saturate(WhySpaceThere(i.at, i.a.y, i.a.x) * (1.0 - smoothstep(_Deep.z, _Deep.w, deep)) * (_WhyReveal.w > 0.5 ? 1.0 : 1.0 - _WhyBack));
    }

    // the room (px at 1080p) along one panel, outward: how far apart two folds stand
    float Room(float s) { return _Cells.x / max(length(float2(ddx(s), ddy(s))), 1e-6) / Px(); }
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
                float deep = max(-i.at.y, 0.0), there = There(i, deep) * Kept(i.posCS), stands = clamp(i.a.z, 0.0, 6.0), px1 = Px();
                // (as dark as 0.002 no eye sees an edge)
                clip(_Rim > 0.5 || _Part < 0.5 ? there - 0.002 : _Part < 1.5 ? there - WHY_WHOLE : min(there - 0.002, WHY_WHOLE - there));

                float whole = 1.0, lead = 0.0;
                if (_WhyReveal.w > 0.5)
                {
                    float grown = i.b.z - i.b.w * log(1.0 + deep), behind = grown / max(fwidth(grown), 1e-7) / px1;
                    clip(behind);
                    whole = saturate(behind / 1.5);
                    lead = exp(-(behind - 1.5) * (behind - 1.5) * 0.64) * _Blade.z;
                    stands *= 1.0 + _WhyReveal.z * exp(-grown / max(_WhyReveal2.z, 1e-4));
                }

                // the light of the rim falls down the wall, and never quite gives out before the wall is gone
                float fall = Light(deep), calm = 1.0 - 0.72 * _Quiet, lit = i.c.z * (1.0 - 0.8 * _Quiet);
                if (_Rim > 0.5)
                {
                    float d = abs(i.b.x) / max(i.b.y, 0.5);
                    float line2 = exp(-d * d * 1.6) * there * whole;
                    float strong = i.a.w * smoothstep(0.0, 0.12, i.a.x) * pow(fall, _Lines.x);
                    float edge = line2 * strong * stands * _Gain.y * calm * (1.0 - 0.4 * _Quiet);
                    // (the light that runs out along the blades takes the finer lines along less than their rims)
                    float3 glowing = max(WhyFacetLight(_Color.rgb, 0.0, edge, lit * i.a.w * i.a.w) - 0.006, 0.0);
                    return half4(glowing * _Alpha + lead * line2 * _Color.rgb, 0);
                }

                // flat: one tone for the whole facet, by the light it turns to
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float own = Chance(float2(i.c.y + 13.0 * i.c.w, i.c.x * 7.0 + 3.0));
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, own, _Gain.z);
                tone = (tone + 0.07) * _Gain.x * (i.c.w < 0.5 ? _Gain.w : 1.0);
                float3 rgb = WhyFacetLight(_Color.rgb, tone * calm * stands, lead * stands, lit * 0.7) * fall;
                float solid = whole * smoothstep(0.0, WHY_WHOLE, there) * smoothstep(0.0, 0.2, _Alpha);
                return half4(rgb * there * whole * _Alpha + _Ground.rgb * solid, solid);
            }
            ENDHLSL
        }

        // which blade stands at a pixel, and how much room its panels have, for the check that SpaceSight.cs sees the same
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
                float deep = max(-i.at.y, 0.0), there = There(i, deep) * Light(deep) * Kept(i.posCS);
                clip(there - 0.2);
                return float4(i.c.x, Room(i.a.x), i.c.w, there);
            }
            ENDHLSL
        }

        // the law at a grid of places on the blades of all sizes, for the check that it is SpaceLaw.cs's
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
                float s = lerp(_Probe.x, _Probe.y, i.uv.x), size = lerp(_Probe.z, _Probe.w, i.uv.y);
                return float4(s, size, WhySpaceOn(size, s));
            }
            ENDHLSL
        }
    }
}
