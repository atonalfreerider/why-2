// The limbs of the tree of causes (CauseGraph/CgDraw.cs): from every body to the nearest thing it cannot do without. Solid, so that they hide each other
// and are hidden by the stones; two faces and a ridge, broad at the foot and narrow at the tip, as a bough is. What is thinner is drawn by Why/CgLink.
Shader "Why/CgBranch"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+112" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyCommon.hlsl"
            #include "CgTable.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;    // how far along (0..1), side (-1, 1)
                float4 link : TEXCOORD0;  // its two ends, its number, a chance of its own
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 colour : TEXCOORD0;               // its colour here, how bright
                float4 edge : TEXCOORD1;                 // across (-1..1), how far that side turns to the lamp, how far along (0..1), the same in world units
                nointerpolation float3 look : TEXCOORD2; // light on it, chance, how many pieces
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float2 Screen(float4 c) { return c.xy / max(c.w, 1e-4) * 0.5 * _ScreenParams.xy; }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int k = (int)(v.link.z + 0.5);
                float4 look = CgLinkRow(k, 0), form = CgLinkRow(k, 1);
                int a = (int)(v.link.x + 0.5), b = (int)(v.link.y + 0.5);
                float4 A = CgRow(a, 0), B = CgRow(b, 0);
                float there = saturate(min(CgRow(a, 2).w, CgRow(b, 2).w) * 90.0) * saturate(look.x * 25.0);
                if (there <= 0.02) { o.positionCS = float4(0, 0, 0, 0); return o; }

                float far = distance(A.xyz, B.xyz), h = form.x * (0.42 * abs(B.y - A.y) + 0.10 * far), t = v.pos.x, step = 1.0 / 18.0;
                float3 p = CgCurve(A.xyz, B.xyz, h, t), before = CgCurve(A.xyz, B.xyz, h, max(0, t - step)), after = CgCurve(A.xyz, B.xyz, h, min(1, t + step));
                float4 c = TransformWorldToHClip(p);
                if (c.w < _ProjectionParams.y) { o.positionCS = float4(0, 0, 0, 0); return o; }
                float2 way = Screen(TransformWorldToHClip(after)) - Screen(TransformWorldToHClip(before));
                float l = length(way);
                way = l > 1e-3 ? way / l : float2(0, 1);
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0), broad = look.z * lerp(1.45, 0.62, sqrt(t)) * there * one, halfW = max(broad, 1.15 * one) * 0.5;
                float2 aside = float2(-way.y, way.x);
                #if UNITY_UV_STARTS_AT_TOP
                aside.y = aside.y;
                #endif
                c.xy += aside * v.pos.y * halfW * 2.0 / _ScreenParams.xy * c.w;
                o.positionCS = c;
                float bright = min(CgRow(a, 2).x, CgRow(b, 2).x) * lerp(0.07, 1.0, saturate(look.x / 0.55)) * saturate(broad / (1.15 * one));
                o.colour = float4(lerp(CgRow(a, 1).rgb, CgRow(b, 1).rgb, smoothstep(0.25, 0.75, t)), bright * lerp(CgNear(c.w), 1.0, saturate(look.y)));
                float up = _ProjectionParams.x < 0 ? -1 : 1;
                o.edge = float4(v.pos.y, dot(float2(aside.x, aside.y * up), normalize(float2(-0.62, 0.62))), t, t * far);
                o.look = float3(look.y, v.link.w, 18.0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float lit = i.look.x, soft = max(fwidth(i.edge.x), 1e-4);
                // two faces with a ridge between them; the one that turns to the lamp is bright, each piece a little different, as if cut
                float to = i.edge.x * i.edge.y, ridge = smoothstep(-soft, soft, to + 0.12);
                float piece = frac(sin(floor(i.edge.z * i.look.z) * 12.9898 + i.look.y * 78.233) * 43758.5453);
                float tone = lerp(0.20, 0.74, ridge) * (0.78 + 0.44 * piece);
                float run = frac(i.edge.w * 0.62 - WhyFlowCycles(0.22) + i.look.y), spark = pow(run, 18.0);
                float3 c = i.colour.rgb * tone * (1.0 + 1.1 * lit) + spark * (i.colour.rgb * 1.5 + 0.12) * (0.30 + 1.4 * lit);
                return half4(c * i.colour.a, 1);
            }
            ENDHLSL
        }
    }
}
