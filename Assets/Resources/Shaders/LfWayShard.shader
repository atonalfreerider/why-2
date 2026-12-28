// The hundred lives that walk a way ahead (WayLayer): one small cut splinter each, all in one mesh. Where each is, how large and how bright
// is written by the CPU into two arrays; here it is only put there, turned slowly, and lit with the app's one light (WhyFacet.hlsl).
Shader "Why/LfWayShard"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+5" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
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
            #include "WhyFacet.hlsl"

            float4 _LfAt[100];     // where it is, how large
            float4 _LfLook[100];   // its tier's colour, how bright

            struct Attributes
            {
                float3 pos : POSITION;       // a splinter one unit long, its nose toward +x
                float3 corner : TEXCOORD0;
                float2 who : TEXCOORD1;      // which life, the facet's own chance
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float4 tier : TEXCOORD2;
                nointerpolation float own : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 About(float3 p, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1 - c);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.who.x + 0.5);
                float a = frac(i * 0.6180339), b = frac(i * 0.7548777);
                // each rolls about its own length and nods a little, at its own pace: a flock, not a pattern
                float3 p = About(v.pos, float3(1, 0, 0), 6.2831853 * (WhyFlowCycles(0.05 + 0.07 * a) + b));
                p = About(p, float3(0, 0, 1), 0.45 * sin(6.2831853 * (WhyFlowCycles(0.09 + 0.05 * b) + a)) + (b - 0.5) * 0.5);
                p = About(p, float3(0, 1, 0), 0.6 * sin(6.2831853 * (WhyFlowCycles(0.06 + 0.04 * a) + b)));
                float3 world = TransformObjectToWorld(_LfAt[i].xyz + p * _LfAt[i].w), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(view.x, view.y, -view.z);
                o.corner = v.corner;
                o.tier = _LfLook[i];
                o.own = v.who.y;
                if (_LfAt[i].w <= 0.001) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.own, 0.6);
                float edge = WhyFacetEdge(i.corner, float3(1, 1, 1), 1.1, 1);
                float b = i.tier.a;
                // one that pays its own way shines from within; one that does not is a dark stone with a thin edge
                float3 colour = WhyFacetLight(i.tier.rgb, (tone + 0.55 * saturate(b - 0.5)) * b * 1.5, edge * b * 0.6, 0);
                colour += i.tier.rgb * saturate(b - 0.72) * (0.9 + 1.4 * tone);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
