// Round the wood: a breath of darkness beside a limb, on whatever lies further back, so that one sees which passes before which, with
// a little of the light of its money in it; the limb itself where it is finer than a pixel; and the goods, small cut points that climb
// along its edge in steps, toward those who buy them.
Shader "Why/ChSap"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChSap"
            Tags { "LightMode" = "UniversalForward" }
            Blend One SrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ CH_GOODS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChSap.hlsl"

            #define CH_AIR 9.0      // pixels the dark beside a limb is broad
            #define CH_GLOW 26.0    // and the light of its sap
            #define CH_HAZE 0.45    // how much of that light: the forms are cut, not hazy

            struct Attributes
            {
                float3 pos : POSITION;      // slot; the air: place along it, side (-1 or 1; twice that: outside). Goods: which of them, corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // the air: pixels from the edge, units along the limb, how bright its sap, how dark it is. A grain: its corner, size, how much of it is there
                nointerpolation float4 colour : TEXCOORD1;  // the air: what is paid for, how far it has fallen. A grain: its colour
                nointerpolation float4 own : TEXCOORD2;     // the air: its chance, how much larger all is, pixels: how far the dark and the light reach
                nointerpolation float4 wood : TEXCOORD3;    // the air: what the limb is made of; the side it is on when the limb is broad enough to show more than one colour, else 0
                float2 fine : TEXCOORD4;                    // the air: pixels from the middle of the limb to its edge, how bright its bark
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int link = ChainSlot(v.pos.x);
                if (link < 0 || _ChShow.x <= 0) return o;
                ChWood w = ChainWood(link);
                if (w.light <= 0.02) return o;
                ChSapOf p = ChainSap(link);
                if (p.grown <= 0) return o;
                float4 ends = ChainEnds(link);
                float swell = ChSwell(ends.z), tip = 1 - p.grown, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), px, room;
                float3 d, eye = TransformWorldToObject(_WorldSpaceCameraPos);
            #if defined(CH_GOODS)
                if (p.goods <= 0.01) return o;
                // they stand apart by a quarter of a unit, each a little off, and climb as fast as the sap falls, one step after the other
                float own = ChHash(float2(v.pos.y, p.key + 0.5)), pace = 0.11, x = frac((v.pos.y + 0.7 * own) / 24 + p.fallen / 6) * 6 / pace;
                float s = pace * (floor(x) + smoothstep(0.45, 1, frac(x))) * swell, t = 1 - s / max(p.whole, 1e-4);
                if (t <= 0 || t < tip) return o;
                float4 q = ChHold(p, link, t, ends.xy, d, room);
                float r = ChBreadth(p, link, w.thick, s, ChWrist(p, s), room);
                float3 to = normalize(eye - q.xyz), across = normalize(cross(d, to));
                float3 c = q.xyz + across * (own < 0.5 ? -1 : 1) * r * 1.02 + to * r * 0.45;
                float4 clip = ChainClip(c, px);
                float size = max(0.0095 * swell * (0.7 + 0.6 * frac(own * 13.7)) * px, 1.8 * scale), there = p.goods * saturate(s / (0.12 * swell)) * saturate((p.whole - s) / (0.12 * swell)) * ChFlow(p.flow, 1);
                float2 corner = v.pos.z < 0.5 ? float2(-1, -1) : v.pos.z < 1.5 ? float2(3, -1) : float2(-1, 3);
                clip.xy += corner * (size + 1) * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.at = float4(corner * (size + 1) / size, size, there);
                float3 tier = ChGrainOf(p.sap, min(frac(own * 5.3), 0.9999));
                o.colour = float4((tier * 0.85 + 0.15) * 0.75 * w.light * ChHaze(clip.w) * _ChShow.x, 1);
                return o;
            #else
                float t = max(ChRings(link, v.pos.y), tip);
                float4 q = ChHold(p, link, t, ends.xy, d, room);
                float wrist = ChWrist(p, q.w), r = ChBreadth(p, link, w.thick, q.w, wrist, room) * (p.grown < 1 ? smoothstep(0, 0.12, t - tip) : 1);
                ChainClip(q.xyz, px);
                float3 to = normalize(eye - q.xyz), across = normalize(cross(d, to));
                float glow = ChShine(p, link) * ChFlow(p.flow, t) * (p.grown < 1 ? smoothstep(0.10, 0.35, t - tip) : 1) * w.light * ChHaze(_ChShow.z / px);
                // light that lies deep in broad wood does not reach out of it
                float seen = max(r, 0.75 / px), deep = max(0, seen - max(min(p.band, 1.02 * w.thick) * min(1, wrist), 1.2 / px)) * px / scale;
                glow *= p.band > 0 ? exp(-deep / 6) / max(wrist, 0.4) * saturate(q.w / (0.12 * swell)) * saturate((p.whole - q.w) / (0.12 * swell)) : 0;
                float dark = min(CH_AIR, 3 + 1.2 * r * px) * scale, light = CH_GLOW * clamp(px / 113, 0.6 * scale, 1.3 * scale), broad = glow > 0.05 ? light : dark, outside = abs(v.pos.z) > 1.5 ? 1 : 0;
                // further from the edge it lies further back: what is hardly behind the limb is hardly darkened
                float inside = r * px < 2 * CH_FINEST ? 0 : 0.7;
                float3 at = q.xyz + across * sign(v.pos.z) * (outside > 0 ? seen + broad / px : inside * seen) - to * outside * 1.6 * broad / px;
                o.at = float4(outside > 0 ? broad : (inside - 1) * seen * px, q.w, glow, w.light * saturate(r * px / 1.5) * saturate(_ChShow.x * 2 - 1));
                o.colour = float4(p.sap, p.fallen);
                o.own = float4(p.key, swell, dark, light);
                o.wood = float4(p.wood, min(p.band, w.thick) * px > 3.2 * scale ? sign(v.pos.z) : 0);
                o.fine = float2(r * px, w.light * p.tone * ChHaze(_ChShow.z / px) * saturate(_ChShow.x * 4));
                o.positionCS = ChainClip(at, px);
                return o;
            #endif
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if defined(CH_GOODS)
                // a cut point: a rhombus of two faces, the left one in the light
                float d = abs(i.at.x) * 1.15 + abs(i.at.y) * 0.85, a = saturate((1 - d) * i.at.z + 0.5) * i.at.w;
                clip(a - 0.01);
                return half4(i.colour.rgb * (i.at.x < 0 ? 1.15 : 0.45) * a, 1 - a);
            #else
                float far = max(0, i.at.x), dark = 1 - saturate(far / i.own.z), out_ = saturate(1 - far / i.own.w);
                float3 light = 0;
                ChSapOf o = (ChSapOf)0;
                o.sap = i.colour.xyz;
                o.fallen = i.colour.w;
                if (i.at.z > 0.01)
                {
                    float2 drops = ChHalo(o, i.at.y, i.own.x, i.own.y);
                    // beside a limb whose colours lie side by side it has the colour most of that side has, and beside any but the thinnest that of most of it
                    if (abs(i.wood.w) > 0.5) drops.y = ChSide(o, 0.35 * i.wood.w);
                    else if (i.fine.x > 2) drops.y = ChMost(o);
                    light = ChLight(drops.y, CH_HAZE * drops.x * i.at.z * 0.4 * (exp(-far / (0.11 * i.own.w)) + 0.10 * out_) * out_);
                }

                // what it shines on takes its colour, it does not mix with it
                float through = (1 - 0.72 * dark * dark * i.at.w) * (1 - saturate(2 * max(light.r, max(light.g, light.b))));
                float r = i.fine.x;
                if (r < CH_FINEST)
                {
                    float s = i.at.y, key = i.own.x, cover = saturate(r + 0.5 - abs(i.at.x + max(r, 0.75))) * min(1, 2 * r / (r + 0.5));
                    float2 drops = i.at.z > 0.01 ? ChDrops(o, s, -1, key, i.own.y) : 0;
                    float m = CH_GAIN * i.at.z * drops.x * ChEmber(o, s, 0, key, i.own.y).x * CH_THREAD;
                    float3 bark = (m > 0.05 ? ChTier((int)(drops.y + 0.5)) : ChGrainOf(i.wood.xyz, min(0.85 * ChDrift(s * 1.3 + key * 3.1, key + 3), 0.9999))) * 0.07 * i.fine.y;
                    light = lerp(light, bark * (1 - saturate(1.5 * m)) + ChLight(drops.y, m), cover);
                    through *= 1 - cover;
                }

                return half4(light, through);
            #endif
            }
            ENDHLSL
        }
    }
}
