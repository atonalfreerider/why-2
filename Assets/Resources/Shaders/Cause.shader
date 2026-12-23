// The chain of causes (CausesLayer): arcs from cause to effect and the turning points they join, in world space, as
// screen-space quads of one mesh. A light runs along the chain; when a turning point is touched, light runs in from its
// causes and then out to its effects.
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
            Blend SrcAlpha One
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

            float4 _CauseHead;    // the light on the chain: how far along it (px), length of its tail (px), strength, pixels per reference pixel
            float4 _CauseBeat;    // the touched point's beat: how far the light has come from the causes (0..1), toward the effects (0..1), strength

            struct Attributes
            {
                float3 pos : POSITION;
                float3 prev : TEXCOORD0;
                float3 next : TEXCOORD1;
                float4 a : TEXCOORD2;   // side (a point's corner x), width px (a point's radius), 0: an arc, 1: a point; a point's corner y
                float4 b : TEXCOORD3;   // along the arc px, length px, place on the chain px (-1: beside it), 0 at rest, 1 a cause's arc, 2 an effect's, 3 the touched point
                float4 color : COLOR;   // linear, a: strength
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 at : TEXCOORD0;     // across px, half the width px, 0 arc / 1 point, a point's corner y px
                float4 along : TEXCOORD1;  // as b
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // the light needs room beside a thin line
            #define ARC_REACH 9.0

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
                float unit = max(_CauseHead.w, 0.25);
                OUT.color = IN.color;
                OUT.color.a *= 1.0 - _WhyHush;   // at a stop among the sizes of space the line of time steps back
                OUT.along = IN.b;
                if (c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.at = 0;
                    return OUT;
                }

                if (IN.a.z > 0.5)
                {
                    // a turning point: a square with room for its halo
                    float reach = (IN.a.y * 5.0 + 6.0) * unit;
                    float2 corner = float2(IN.a.x, IN.a.w) * reach;
                    c.xy += corner * 2.0 / scr * c.w;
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
                float halfW = ARC_REACH * unit;
                c.xy += nrm * IN.a.x * halfW * miter * 2.0 / scr * c.w;
                OUT.posCS = c;
                OUT.at = float4(IN.a.x * halfW, IN.a.y * 0.5 * unit, 0, 0);
                return OUT;
            }

            // a light at the head of a fading tail: d px behind the head, e px beside the line
            float Light(float d, float e, float tail, float unit)
            {
                float side = exp(-e * e / (2.2 * unit * unit));
                float trail = d >= 0 ? exp(-d / tail) * side : 0;
                float r2 = (d * d + e * e) / (unit * unit);
                return trail * 1.5 + exp(-r2 / 7.0) * 3.2 + exp(-sqrt(r2) / 3.4) * 0.35;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float unit = max(_CauseHead.w, 0.25);
                float3 hue = IN.color.rgb;
                float role = IN.along.w;
                if (IN.at.z > 0.5)
                {
                    float r = length(float2(IN.at.x, IN.at.w));
                    float rad = IN.at.y;
                    // it flares as the light arrives, and glows on
                    float d = _CauseHead.x - IN.along.z;
                    float flare = IN.along.z >= 0 ? _CauseHead.z * (d >= 0 ? exp(-d / (_CauseHead.y * 1.4)) : exp(d / (5.0 * unit))) : 0;
                    if (role > 2.5) flare = max(flare, _CauseBeat.z * _CauseBeat.x * (1.0 - _CauseBeat.y));
                    rad *= 1.0 + 0.35 * flare;
                    float core = saturate(rad + 0.5 - r);
                    float halo = exp(-r / (rad * 1.15 + 0.6 * unit)) * (0.30 + 1.1 * flare);
                    float edge = saturate((IN.at.y * 5.0 + 6.0 * unit - r) / (4.0 * unit));
                    float3 rgb = lerp(hue, max(max(hue.r, hue.g), hue.b).xxx, 0.55 + 0.35 * flare) * core * (1.5 + 1.8 * flare) + hue * halo * edge;
                    return half4(rgb, IN.color.a);
                }

                float e = abs(IN.at.x);
                float cover = saturate(IN.at.y + 0.5 - e);
                float light = 0;
                if (IN.along.z >= 0) light = _CauseHead.z * Light(_CauseHead.x - IN.along.z - IN.along.x, e, _CauseHead.y, unit);
                if (role > 0.5 && role < 2.5)
                {
                    float at = role < 1.5 ? _CauseBeat.x : _CauseBeat.y;
                    float on = at > 0.001 && at < 0.999 ? 1.0 : 0.0;
                    light = max(light, _CauseBeat.z * on * Light(at * IN.along.y - IN.along.x, e, max(IN.along.y * 0.35, 30.0 * unit), unit));
                }

                float3 white = max(max(hue.r, hue.g), hue.b).xxx;
                return half4(hue * cover + lerp(hue, white, 0.5) * light, IN.color.a);
            }
            ENDHLSL
        }
    }
}
