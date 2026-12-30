// The links of the graph of causes (CauseGraph/CgDraw.cs): ribbons that rise from what bears to what rests on it, in the colour of the one at each end.
// A light runs along them from cause to effect. A corner knows only the numbers of its two ends; places and light stand in the tables (CgTable.hlsl).
Shader "Why/CgLink"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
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
                float4 colour : TEXCOORD0;
                float3 edge : TEXCOORD1;                 // px across, half the breadth, how far along in world units
                nointerpolation float4 look : TEXCOORD2; // light on it, dashes, chance, its length
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Curve(float3 a, float3 b, float h, float t)
            {
                float u = 1 - t;
                return u * u * u * a + 3 * u * u * t * (a + float3(0, h, 0)) + 3 * u * t * t * (b - float3(0, h, 0)) + t * t * t * b;
            }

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
                float there = saturate(min(CgRow(a, 2).w, CgRow(b, 2).w) * 90.0) * look.x;   // (a body that another part draws keeps its size there)
                if (there <= 0.002) { o.positionCS = float4(0, 0, 0, 0); return o; }

                // from the skin of the one to the skin of the other, up out of the lower and up into the higher
                float far = distance(A.xyz, B.xyz), h = form.x * (0.42 * abs(B.y - A.y) + 0.10 * far), t = v.pos.x, step = 1.0 / 18.0;
                float3 p = Curve(A.xyz, B.xyz, h, t), before = Curve(A.xyz, B.xyz, h, max(0, t - step)), after = Curve(A.xyz, B.xyz, h, min(1, t + step));
                float4 c = TransformWorldToHClip(p);
                if (c.w < _ProjectionParams.y) { o.positionCS = float4(0, 0, 0, 0); return o; }
                float2 way = Screen(TransformWorldToHClip(after)) - Screen(TransformWorldToHClip(before));
                float l = length(way);
                way = l > 1e-3 ? way / l : float2(0, 1);
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0), width = look.z * one, thin = saturate(width);
                float halfW = max(width, 1.0) * 0.5 + 1.0;
                c.xy += float2(-way.y, way.x) * v.pos.y * halfW * 2.0 / _ScreenParams.xy * c.w;
                o.positionCS = c;
                float4 ca = CgRow(a, 1), cb = CgRow(b, 1);
                float bright = min(CgRow(a, 2).x, CgRow(b, 2).x);
                o.colour = float4(lerp(ca.rgb, cb.rgb, smoothstep(0.25, 0.75, t)), there * thin * bright * lerp(CgNear(c.w), 1.0, saturate(look.y)));
                o.edge = float3(v.pos.y * halfW, max(width, 1.0) * 0.5, t * far);
                o.look = float4(look.y, look.w, v.link.w, far);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float cover = saturate(i.edge.y + 0.5 - abs(i.edge.x)), lit = i.look.x;
                if (i.look.y > 0)
                {
                    float d = frac(i.edge.z / i.look.y), px = max(fwidth(i.edge.z / i.look.y), 1e-5);
                    cover *= saturate(min(d, 0.55 - d) / px + 0.5);
                }

                // the light runs at one speed on all of them, a train of sparks about 1.6 units apart
                float run = frac(i.edge.z * 0.62 - WhyFlowCycles(0.22) + i.look.z), spark = pow(run, 18.0);
                float a = i.colour.a * cover;
                float3 c = i.colour.rgb * (0.85 + 0.9 * lit) + spark * (i.colour.rgb * 2.2 + 0.25) * (0.35 + 1.4 * lit);
                return half4(c * a, a * 0.55);
            }
            ENDHLSL
        }
    }
}
