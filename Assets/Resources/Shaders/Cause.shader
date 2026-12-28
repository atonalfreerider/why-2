// The chain of causes (CausesLayer): the turning points as beads on the curve of time, the stretches of the curve between a
// cause and its effect, and the short grey line from a formula to its bead, as screen-space quads in one world. A light runs
// along the curve; when a turning point is touched, light runs in from its causes and then out to its effects.
// Blended with the alpha multiplied in: a bead and a lit stretch carry a dark rim, so that they stand out on the thread too,
// and the light adds itself.
Shader "Why/Cause"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+300"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyCause"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"

            float4 _CauseHead;    // the light on the chain: how far along it (px), length of its tail (px), strength
            float _CauseUnit;     // pixels per reference pixel
            float4 _CauseBeat;    // the touched point's beat: how far the light has come from the causes (0..1), toward the effects (0..1), strength

            struct Attributes
            {
                float3 pos : POSITION;
                float3 prev : TEXCOORD0;
                float3 next : TEXCOORD1;
                float4 a : TEXCOORD2;   // side (a bead's corner x), width px (a bead's half width), 0 a stretch 1 a bead 2 a line, steady strength (corner y)
                float4 b : TEXCOORD3;   // along the stretch px, length px, place on the chain px (-1: beside it), 0 at rest, 1 the causes', 2 the effects', 3 the touched bead; a line's end from its bead px
                float4 color : COLOR;   // linear, a: strength
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 at : TEXCOORD0;     // across px, half the width px, kind, steady strength (a bead's corner y px)
                float4 along : TEXCOORD1;  // as b
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // the light needs room beside a thin line
            #define STRETCH_REACH 11.0

            float4 ClipNeighbor(float4 c, float4 n)
            {
                const float eps = 1e-3;
                if (n.w < eps && c.w > eps) n = lerp(c, n, (c.w - eps) / max(c.w - n.w, 1e-6));
                return n;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float4 c = TransformWorldToHClip(IN.pos);
                float2 scr = _ScreenParams.xy;
                float unit = max(_CauseUnit, 0.25);
                // where the picture is drawn upside down into a texture, up is down in clip space
                float2 up = float2(1, _ProjectionParams.x);
                OUT.color = IN.color;
                OUT.color.a *= 1.0 - _WhyHush;   // at a stop among the sizes of space the line of time steps back
                OUT.along = IN.b;
                if (c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.at = 0;
                    return OUT;
                }

                if (IN.a.z > 1.5)
                {
                    // the line to a formula: its corners in pixels from the bead
                    c.xy += IN.b.xy * up * 2.0 / scr * c.w;
                    OUT.posCS = c;
                    OUT.at = float4(IN.a.x * (IN.a.y * 0.5 + 1.0), IN.a.y * 0.5, 2, 0);
                    return OUT;
                }

                if (IN.a.z > 0.5)
                {
                    // a bead: a square with room for its halo
                    float reach = (IN.a.y * 3.0 + 5.0) * unit;
                    float2 corner = float2(IN.a.x, IN.a.w) * reach;
                    c.xy += corner * up * 2.0 / scr * c.w;
                    OUT.posCS = c;
                    OUT.at = float4(corner.x, IN.a.y * unit, 1, corner.y);
                    return OUT;
                }

                float4 cp = ClipNeighbor(c, TransformWorldToHClip(IN.prev));
                float4 cn = ClipNeighbor(c, TransformWorldToHClip(IN.next));
                float2 s = c.xy / c.w * 0.5 * scr;
                float2 d1 = s - cp.xy / max(cp.w, 1e-3) * 0.5 * scr;
                float2 d2 = cn.xy / max(cn.w, 1e-3) * 0.5 * scr - s;
                float l1 = length(d1), l2 = length(d2);
                d1 = l1 > 1e-4 ? d1 / l1 : (l2 > 1e-4 ? d2 / l2 : float2(1, 0));
                d2 = l2 > 1e-4 ? d2 / l2 : d1;
                float2 tng = d1 + d2;
                float tl = length(tng);
                tng = tl > 1e-4 ? tng / tl : d1;
                float2 nrm = float2(-tng.y, tng.x);
                float miter = 1.0 / max(dot(nrm, float2(-d1.y, d1.x)), 0.5);
                float halfW = STRETCH_REACH * unit;
                c.xy += nrm * IN.a.x * halfW * miter * 2.0 / scr * c.w;
                OUT.posCS = c;
                OUT.at = float4(IN.a.x * halfW, IN.a.y * 0.5 * unit, 0, IN.a.w);
                return OUT;
            }

            // a light at the head of a fading tail: d px behind the head, e px beside the line
            float Light(float d, float e, float tail, float unit)
            {
                float side = exp(-e * e / (5.0 * unit * unit));
                float trail = d >= 0 ? exp(-d / tail) * side : 0;
                float r2 = (d * d + e * e) / (unit * unit);
                return trail * 1.2 + exp(-r2 / 12.0) * 2.6 + exp(-sqrt(r2) / 4.0) * 0.3;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float unit = max(_CauseUnit, 0.25);
                float3 hue = IN.color.rgb;
                float strength = IN.color.a;
                float role = IN.along.w;
                if (IN.at.z > 1.5)
                {
                    float line_ = saturate(IN.at.y + 0.5 - abs(IN.at.x)) * strength;
                    return half4(hue * line_, line_);
                }

                if (IN.at.z > 0.5)
                {
                    float2 p = float2(IN.at.x, IN.at.w);
                    float rad = IN.at.y;
                    // it flares as the light arrives, and glows on
                    float d = _CauseHead.x - IN.along.z;
                    float flare = IN.along.z >= 0 ? _CauseHead.z * (d >= 0 ? exp(-d / (_CauseHead.y * 1.4)) : exp(d / (5.0 * unit))) : 0;
                    if (role > 2.5) flare = max(flare, _CauseBeat.z * _CauseBeat.x * (1.0 - _CauseBeat.y));
                    rad *= 1.0 + 0.3 * flare;
                    // a stone of six faces, lit from above, with a bright table and a dark rim round it
                    float2 q = abs(p);
                    float far = max(q.x, q.x * 0.5 + q.y * 0.866) * 1.05;
                    float body = saturate(rad + 0.5 - far);
                    float rim = saturate(rad + 2.2 * unit + 0.5 - far) - body;
                    float face = floor(atan2(p.y, p.x) / 1.0471976) * 1.0471976 + 0.5235988;
                    float fc, fs;
                    sincos(face, fs, fc);
                    float lit = 0.78 + 0.5 * dot(float2(fc, fs), float2(-0.45, 0.89));
                    float table = saturate(rad * 0.46 + 0.5 - far);
                    // the tier's own colour, no brighter than it is: the glow is for the light that passes
                    float3 own = hue / max(max(max(hue.r, hue.g), hue.b), 1.0);
                    float3 white = max(max(own.r, own.g), own.b).xxx;
                    float3 stone = lerp(own * lit, lerp(own, white, 0.6), table) * (1.0 + 2.0 * flare);
                    float halo = exp(-max(far - rad, 0) / (rad * 0.6 + unit)) * (0.04 + 1.3 * flare) * saturate((IN.at.y * 3.0 + 5.0 * unit - length(p)) / (4.0 * unit));
                    float3 rgb = stone * body + hue * halo * (1.0 - body);
                    return half4(rgb * strength, (body + rim * 0.92) * strength);
                }

                float e = abs(IN.at.x);
                float steady = IN.at.w;
                float cover = saturate(IN.at.y + 0.5 - e);
                float edge = saturate(IN.at.y + 2.0 * unit + 0.5 - e) - cover;
                float light = 0;
                if (IN.along.z >= 0) light = _CauseHead.z * Light(_CauseHead.x - IN.along.z - IN.along.x, e, _CauseHead.y, unit);
                if (role > 0.5 && role < 2.5)
                {
                    float at = role < 1.5 ? _CauseBeat.x : _CauseBeat.y;
                    float on = at > 0.001 && at < 0.999 ? 1.0 : 0.0;
                    light = max(light, _CauseBeat.z * on * Light(at * IN.along.y - IN.along.x, e, max(IN.along.y * 0.3, 30.0 * unit), unit));
                }

                float3 white = max(max(hue.r, hue.g), hue.b).xxx;
                // what stays lit is nearly white, a little of its tier's colour, and keeps a dark edge off the thread
                float3 kept = lerp(hue, white, 0.72) * (0.45 + 0.55 * steady);
                float a = steady * strength;
                float3 rgb = kept * cover * a + lerp(hue, white, 0.6) * light * strength;
                return half4(rgb, (cover + edge * 0.75) * a);
            }
            ENDHLSL
        }
    }
}
