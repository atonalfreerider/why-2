// The thin grey lines from the icons over the fan of the blades to the moment on our own line that each of them stands for, and a white bead where one
// ends (SpaceLeads.cs). A light runs down one after the other.
Shader "Why/SpaceLead"
{
    Properties
    {
        _Width ("Breadth of a line, radius of a bead (px at 1080p), how far off the icon it begins (its radii, px)", Vector) = (1.5, 3.6, 1, 2)
        _Grey ("Light of a line, of a bead, how much of a line there is, more where it is pointed at", Vector) = (0.74, 0.95, 0.55, 0.45)
        _Runs ("The light that runs: rounds a second, share of a round it takes, length of its tail (share of the line)", Vector) = (0.05, 0.1, 0.22, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "WhySpaceLead"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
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

            #define LEADS 16

            CBUFFER_START(UnityPerMaterial)
                float4 _Width;
                float4 _Grey;
                float4 _Runs;
            CBUFFER_END

            float4 _From[LEADS];   // an icon's middle, its radius
            float4 _To[LEADS];     // the place on our line, how much of the line there is
            float _Lit[LEADS];
            float _Count;

            struct Attributes
            {
                float3 pos : POSITION;    // which, along, to the side
                float2 kind : TEXCOORD0;  // 1 for the bead
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 a : TEXCOORD0;     // across (px; of a bead both ways), along (share, or px), half breadth or radius (px), bead
                nointerpolation float3 b : TEXCOORD1;   // how much, pointed at, which
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.pos.x + 0.5);
                if (i >= (int)_Count) { o.posCS = float4(0, 0, -10, 1); return o; }
                float4 icon = _From[i], end = _To[i];
                float px = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float4 c0 = TransformWorldToHClip(icon.xyz), c1 = TransformWorldToHClip(end.xyz);
                if (c0.w < 1e-3 || c1.w < 1e-3) { o.posCS = float4(0, 0, -10, 1); return o; }
                float2 s0 = c0.xy / c0.w * 0.5 * _ScreenParams.xy, s1 = c1.xy / c1.w * 0.5 * _ScreenParams.xy, way = s1 - s0;
                float whole = length(way), rim = icon.w * abs(UNITY_MATRIX_P[1][1]) * 0.5 * _ScreenParams.y / c0.w * _Width.z + _Width.w * px;
                float bead = v.kind.x, lit = _Lit[i];
                float4 c;
                if (bead > 0.5)
                {
                    float r = _Width.y * px * (1.0 + 0.5 * lit), reach = r + 1.5;
                    float2 q = float2(v.pos.y * 2.0 - 1.0, v.pos.z) * reach;
                    c = c1;
                    c.xy += q * 2.0 / _ScreenParams.xy * c.w;
                    o.a = float4(q, r, 1);
                }
                else
                {
                    if (whole <= rim + 2.0) { o.posCS = float4(0, 0, -10, 1); return o; }
                    way /= whole;
                    float half2 = 0.5 * _Width.x * px * (1.0 + 0.7 * lit), reach = half2 + 1.5, t = v.pos.y;
                    c = t < 0.5 ? lerp(c0, c1, rim / whole) : c1;
                    c.xy = (t < 0.5 ? s0 + way * rim : s1) * 2.0 / _ScreenParams.xy * c.w;
                    c.xy += float2(-way.y, way.x) * v.pos.z * reach * 2.0 / _ScreenParams.xy * c.w;
                    o.a = float4(v.pos.z * reach, t, half2, 0);
                }

                o.posCS = c;
                o.b = float3(end.w * (1.0 - _WhyBack), lit, i);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.a.w > 0.5)
                {
                    float a = saturate(i.a.z + 0.5 - length(i.a.xy)) * i.b.x;
                    return half4(_Grey.yyy * a, a);
                }

                float round1 = frac(WhyFlowCycles(_Runs.x) - i.b.z / max(_Count, 1.0)) / _Runs.y, behind = round1 * (1.0 + _Runs.z) - i.a.y;
                float runs = behind > 0.0 && behind < _Runs.z ? 1.0 - behind / _Runs.z : 0.0;
                float strong = saturate(_Grey.z + _Grey.w * max(i.b.y, runs)), line1 = saturate(i.a.z + 0.5 - abs(i.a.x)) * strong * i.b.x;
                float light = lerp(_Grey.x, 1.0, max(i.b.y, runs));
                return half4(light.xxx * line1, line1);
            }
            ENDHLSL
        }
    }
}
