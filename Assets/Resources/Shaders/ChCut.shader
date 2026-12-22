// What a stop leaves to see in the tree. The open wood where a limb was cut through: the end of every fibre in it, glowing in the
// colour it had. What still ran in it drips out there (CH_DRIPS). A dotted outline of light where a crown hung (CH_DOTS). And the rings
// of steel round the necks that a state can close (CH_CLAMP): two arms with their hinge behind the wood, open until it shuts them.
// And a soft shade under the names of a stop, so that they can be read where leaves hang or fall behind them (CH_SHADE).
Shader "Why/ChCut"
{
    Properties
    {
        _Light ("Light", Float) = 1
        [HideInInspector] _Dst ("Blend with what is there", Float) = 0
        [HideInInspector] _Solid ("Writes depth", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+21" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChCut"
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_Dst]
            ZWrite [_Solid]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ CH_DOTS CH_DRIPS CH_CLAMP CH_SHADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChSap.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Light;                       // of the dots and the drops; of the rings: half as wide as the smallest, pixels; of the shades: how large a pixel of the letters is
            CBUFFER_END

            #define CH_ENDS 48
            #define CH_CLAMPS 16
            #define CH_SHADES 8
            float4 _ChEnds[CH_ENDS];                // limb (-1: none), 1 if it ends at who is paid, how much it shines, how far it is cut
            float4 _ChClamps[CH_CLAMPS];            // limb, how far along it, light (0: none), how far it is shut
            float4 _ChShade[CH_SHADES];             // where a name stands in the world, how dark it is under it
            float4 _ChShadeBox[CH_SHADES];          // the middle of its letters from there, and half their size: half screens

            struct Attributes
            {
                float3 at : POSITION;       // open wood: which end, from its middle (0) to its bark (1), turn round it. Dots: a place on the outline, which dot. Drips: which end, which drop, chance
                float4 of : TEXCOORD0;      // dots: thing, corner. Drips: corner. Rings: round from the hinge (0) to the front (1), turn round the bar, how thick it is, beyond its end. Shades: corner
                float2 arm : TEXCOORD1;     // rings: which one, which of its arms (-1, 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 on : TEXCOORD0;
                float3 place : TEXCOORD1;
                float3 normal : TEXCOORD2;
                nointerpolation float4 is : TEXCOORD3;
                nointerpolation float4 works : TEXCOORD4;
                float pixels : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // a place on a limb, which way it runs there toward who is paid, what lies behind it, and half its breadth: as its wood has them (ChWood.shader)
            float3 Limb(int link, ChLink l, ChWood w, float4 ends, float t, out float3 d, out float3 back, out float r)
            {
                ChSapOf p = ChainSap(link);
                float room;
                float4 q = ChHold(p, link, t, ends.xy, d, room);
                back = cross(normalize(cross(d, p.hold)), d);
                r = ChBreadth(p, link, w.thick, q.w, lerp(ChWrist(p, q.w), 1, max(ChainCut(l.from), ChainCut(l.to))), room);
                return q.xyz;
            }

            // between which places it stands where a stop has cut it through, as its wood has it; away: how far they lie behind its middle, -1 to 1
            float2 Stands(int link, ChLink l, ChWood w, float4 ends, float away)
            {
                float open = 0;
                return ChSpan(ChainSap(link), link, l, w, ends, away, open);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ChShow.x <= 0) return o;
            #if defined(CH_DOTS)
                int i = (int)(v.of.x + 0.5);
                ChNode n = ChainNode(i);
                float gone = 1 - min(n.made, n.paid), light = _Light * smoothstep(0.03, 0.30, gone) * lerp(0.45, 1, gone) * saturate((n.glow - 0.5) * 2);
                if (light <= 0.01 || n.reach <= 1e-4) return o;
                float3 view = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - n.at), right = normalize(cross(float3(0, 1, 0), -view));
                float px, screen = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float4 clip = ChainClip(n.at + right * v.at.x * n.reach + float3(0, v.at.y * n.tall, 0), px);
                // never closer to each other than one can tell them apart: of a small crown only every second, fourth or eighth stands
                float level = max(0, log2(96 * 7.0 * screen / max(1, 3.1416 * (n.reach + n.tall) * px))), every = exp2(floor(level));
                float stays = frac(v.at.z / every + 1e-4) > 0.01 ? 0 : frac(v.at.z / (2 * every) + 1e-4) > 0.01 ? 1 - frac(level) : 1;
                if (stays <= 0.01) return o;
                float2 corner = v.of.y < 0.5 ? float2(-1, -1) : v.of.y < 1.5 ? float2(3, -1) : float2(-1, 3);
                clip.xy += corner * 1.55 * screen * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.on = float4(corner, 0, 0);
                float3 tier = ChGrainOf(n.works, min(ChHash(float2(v.at.z, i)), 0.9999));
                o.is = float4((tier * 0.8 + 0.2) * light * stays * _ChShow.x, 1);
            #elif defined(CH_CLAMP)
                float4 is = _ChClamps[(int)(v.arm.x + 0.5)];
                if (is.z <= 0) return o;
                int link = (int)(is.x + 0.5);
                ChLink l = ChainLink(link);
                ChWood w = ChainWood(link);
                float4 ends = ChainEnds(link);
                float px, r, shut = smoothstep(0, 1, is.w), t = is.y;
                float3 up, back, q = Limb(link, l, w, ends, t, up, back, r);
                ChainClip(q, px);
                float one = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080) / px;
                float wall = max(0.13 * r, 0.15 * _Light * one), tall = max(0.34 * r, lerp(0.21, 0.36, shut) * _Light * one), thin = saturate((16 - r / one) / 12);
                // shut it holds what is left of a limb that was cut, just over where that ends; a way that is only closed it holds where it stood open
                q = Limb(link, l, w, ends, lerp(t, max(0.3, Stands(link, l, w, ends, 0).y - (1.15 * r + 1.3 * tall) / max(w.length, 1e-4)), smoothstep(0, 1, ChainCut(l.from))), up, back, r);
                up = -up;
                float3 front = -back;
                // it leans toward the viewer, so that one sees it is a ring and no bar: round thin wood, where it is small, the more; shut, only as far as it has to
                float sees = dot(up, normalize(TransformWorldToObject(_WorldSpaceCameraPos) - q));
                up = normalize(up + front * lerp(lerp(0.42, 1.05, thin), clamp(0.40 - sees, 0.10, 0.45), shut));
                front = normalize(front - up * dot(front, up));
                float3 side = cross(up, front);
                float wide = lerp(max(1.3 * r + 1.6 * wall, _Light * one), max(1.10 * r + wall, max(7, 0.72 * _Light) * one), shut), s, c, s2, c2;
                sincos(v.of.x * lerp(2.92, 3.08, shut), s, c);
                sincos(0.36 * (1 - shut), s2, c2);
                float2 out_ = float2(s, -c), on = float2(c, s), p = out_ * wide + on * v.of.w * wall;
                // each arm swings about the hinge
                p.y += wide;
                p = float2(c2 * p.x + s2 * p.y, c2 * p.y - s2 * p.x);
                p.y -= wide;
                out_ = float2(c2 * out_.x + s2 * out_.y, c2 * out_.y - s2 * out_.x);
                on = float2(c2 * on.x + s2 * on.y, c2 * on.y - s2 * on.x);
                // it is open to the side, so that one arm passes before the wood: one sees that it goes round
                float2x2 turns;
                sincos(lerp(1.15, 0.2, shut), s2, c2);
                turns = float2x2(c2, s2, -s2, c2);
                p = mul(turns, float2(p.x * v.arm.y, p.y));
                out_ = mul(turns, float2(out_.x * v.arm.y, out_.y));
                on = mul(turns, float2(on.x * v.arm.y, on.y));
                sincos(6.2831853 * v.of.y, s, c);
                float2 cut = float2(sign(c) * sqrt(abs(c)), sign(s) * sqrt(abs(s))) * v.of.z;
                p += out_ * wall * cut.x;
                float2 n = out_ * c / wall * v.of.z + on * v.of.w / wall;
                o.place = q + side * p.x + front * p.y + up * tall * cut.y;
                o.normal = side * n.x + front * n.y + up * s / tall * v.of.z;
                o.positionCS = ChainClip(o.place, o.pixels);
                o.is = float4(is.z * w.light * ChHaze(o.positionCS.w), 0, 0, 0);
            #elif defined(CH_DRIPS)
                // what still ran in the wood above falls out of its open end, as long as there is any
                float4 end = _ChEnds[(int)(v.at.x + 0.5)];
                if (end.x < -0.5 || end.y < 0.5 || end.z <= 0) return o;
                int link = (int)round(end.x);
                ChLink l = ChainLink(link);
                ChWood w = ChainWood(link);
                float4 ends = ChainEnds(link);
                float swell = pow(max(ends.z, 1e-5) / 0.002, 0.55), runs = l.bought * (1 - smoothstep(0.1, 1, w.dry)) * end.w;
                float turn = _ChShow.w * 0.37 + v.at.z + 0.07 * ChHash(float2(v.at.y, link)), falls = frac(turn), which = floor(turn);
                float2 chance = float2(ChHash(float2(v.at.y + which * 1.7, link + 0.5)), ChHash(float2(v.at.y + which * 2.3, link + 7.5)));
                if (chance.x > runs) return o;
                float x = chance.y * 1.6 - 0.8, r, px;
                float3 d, back, q = Limb(link, l, w, ends, Stands(link, l, w, ends, -0.6).y, d, back, r);
                q += float3(x * r, -0.55 * sqrt(1 - x * x) * r - 0.72 * swell * falls * falls, -0.6 * r);
                if (q.y < _ChLeaf.x) return o;
                float4 clip = ChainClip(q, px);
                float screen = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), broad = clamp(0.006 * swell * px, 1.1 * screen, 1.8 * screen);
                float2 corner = v.of.y < 0.5 ? float2(-1, -1) : v.of.y < 1.5 ? float2(3, -1) : float2(-1, 3);
                clip.xy += corner * float2(broad, broad * (1 + 4.5 * falls)) * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.on = float4(corner, 0, 0);
                float3 tier = ChGrainOf(ChainNode(l.from).works, min(ChHash(float2(v.at.y + which * 3.1, link)), 0.9999));
                o.is = float4((tier + 0.08) * 1.6 * smoothstep(0, 0.06, falls) * pow(1 - falls, 1.3) * w.light * _Light * _ChShow.x, 1);
            #elif defined(CH_SHADE)
                int i = (int)(v.at.x + 0.5);
                float4 at = _ChShade[i], box = _ChShadeBox[i], clip = TransformWorldToHClip(at.xyz);
                if (at.w <= 0 || clip.w <= 0) return o;
                float2 soft = float2(30, 20) * _Light * 2 / _ScreenParams.xy, reach = box.zw + soft;
                clip.xy += (box.xy + v.of.xy * reach) * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                clip.z = 0.9999 * UNITY_NEAR_CLIP_VALUE * clip.w;
                o.positionCS = clip;
                o.on = float4(v.of.xy * reach, box.zw) / soft.xyxy;
                o.is = float4(0, 0, 0, at.w);
            #else
                int e = (int)(v.at.x + 0.5), link = (int)round(_ChEnds[e].x);
                float4 end = _ChEnds[e];
                if (end.x < -0.5 || end.z <= 0) return o;
                ChLink l = ChainLink(link);
                ChWood w = ChainWood(link);
                float4 ends = ChainEnds(link);
                float a = 6.2831853 * v.at.z, r;
                float2 stands = Stands(link, l, w, ends, sin(a) * v.at.y);
                float3 d, back, q = Limb(link, l, w, ends, end.y > 0.5 ? stands.y : stands.x, d, back, r);
                o.place = q + (cross(d, back) * cos(a) + back * sin(a)) * r * v.at.y;
                o.positionCS = ChainClip(o.place, o.pixels);
                o.on = float4(cos(a) * v.at.y, sin(a) * v.at.y, r / max(ends.z, 1e-5), r);
                o.is = float4(end.z, link, w.light * ChHaze(o.positionCS.w), 0);
                o.works = float4(w.works, 0);
            #endif
                return o;
            }

            // the ends of the fibres, side by side as they fit: the light and the colour of the nearest one. many: how many lie between the middle and the bark
            float3 Ends(float2 p, float many, float3 works, float key)
            {
                const float2 cell = float2(1, 1.7320508);
                p *= many;
                float4 c = floor(float4(p, p - float2(0.5, 1)) / cell.xyxy) + 0.5, h = float4(p - c.xy * cell, p - (c.zw + 0.5) * cell);
                bool one = dot(h.xy, h.xy) < dot(h.zw, h.zw);
                float2 off = one ? h.xy : h.zw, id = one ? c.xy : c.zw + 0.5;
                float chance = ChHash(id + key), own = ChHash(id + key + 37);
                return ChGrainOf(works, min(chance, 0.9999)) * (0.30 + 1.5 * own * own) * exp(-dot(off, off) * 9);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(CH_DOTS) || defined(CH_DRIPS)
                float d = dot(i.on.xy, i.on.xy);
                clip(1 - d);
                return half4(i.is.rgb * (1 - d) * 1.6, 1);
            #elif defined(CH_SHADE)
                return half4(0, 0, 0, i.is.w * (1 - smoothstep(0, 1, length(max(0, abs(i.on.xy) - i.on.zw)))));
            #elif defined(CH_CLAMP)
                float3 v = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                // smooth steel shows what is round it: light over it, dark under it
                float sky = smoothstep(-0.35, 0.85, reflect(-v, n).y), shines = pow(saturate(dot(n, normalize(CH_LAMP + v))), 30);
                float3 c = CH_STEEL * (0.045 + 0.46 * sky * sky) + float3(0.85, 0.92, 1) * (0.75 * shines + 0.10 * pow(1 - saturate(dot(n, v)), 3));
                return half4(c * i.is.x * saturate(_ChShow.x * 4), 1);
            #else
                float out_ = length(i.on.xy), many = max(2, i.on.z), level = max(0, log2(3.4 * many / max(1, i.on.w * i.pixels))), lower = floor(level);
                float3 c = lerp(Ends(i.on.xy, many * exp2(-lower), i.works.xyz, i.is.y), Ends(i.on.xy, many * exp2(-lower - 1), i.works.xyz, i.is.y), level - lower);
                // a ring for every so many years, brighter toward the bark, where the sap ran; the bark itself is a dark ring round it
                float turn = atan2(i.on.y, i.on.x), wave = out_ + 0.022 * sin(2 * turn + i.is.y) + 0.014 * sin(5 * turn + 2 * i.is.y), rings = clamp(i.on.w * i.pixels / 5, 2, 7);
                float year = frac(wave * rings), bark = smoothstep(0.90, 0.97, out_), sap = (0.55 + 0.75 * out_ * out_) * lerp(1.25, 0.28, smoothstep(0.55, 0.95, year) * (1 - smoothstep(0.95, 1, year)));
                c *= sap * 3.2 * i.is.x;
                c = lerp(c, 0.006, bark) * min(1.2, i.is.z);
                return half4(c * saturate(_ChShow.x * 4), 1);
            #endif
            }
            ENDHLSL
        }
    }
}
