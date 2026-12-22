// Where the tree comes from: three thin bands, matter, life and mind, that run in over the ground from far behind at the left and become
// the ground the tree stands on. All of it is short grains of light under way; a grain knows its band and its place there, and
// everything else is worked out here (ChainPastLayer.cs).
Shader "Why/ChPast"
{
    Properties
    {
        _ChPast ("Where the bands come from in x and z, half the breadth of the ground", Vector) = (-17, 7, 6.6, 0)
        _ChPast2 ("How bright all of it is", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyTree.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ChPast, _ChPast2;
            CBUFFER_END

            struct Attributes
            {
                float3 at : POSITION;       // which band, how far along, how far to the side
                float2 grain : TEXCOORD0;   // how bright, corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation float4 light : TEXCOORD1;   // colour, how long the grain is for its breadth
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Place(int band, float u, float side, out float light)
            {
                // over the ground to where the soil begins, then on in it
                float w = _ChPast.z;
                float3 A = float3(_ChPast.x, 0, _ChPast.y), E = float3(-0.80 * w, 0, 0.05);
                float3 B = A + float3(0.40 * (E.x - A.x), 0, -0.45 * _ChPast.y), C = E + float3(-0.42 * (E.x - A.x), 0, 0.10 * _ChPast.y);
                float t = min(1, u / 0.70), v = 1 - t, on = max(0, (u - 0.70) / 0.30);
                float3 p = v * v * v * A + 3 * v * v * t * B + 3 * v * t * t * C + t * t * t * E;
                float3 g = 3 * v * v * (B - A) + 6 * v * t * (C - B) + 3 * t * t * (E - C);
                float3 across = normalize(float3(-g.z, 0, g.x) + float3(0, 0, 1e-4));
                float mid = band == 0 ? -0.15 : band == 1 ? 0 : 0.14, wide = band == 0 ? 0.050 : band == 1 ? 0.040 : 0.030, apart = 1 - smoothstep(0.55, 1, t);
                p += across * (mid * (0.6 + v) * apart + wide * side * (0.4 + 0.6 * apart));
                float y = band == 0 ? -0.04 : band == 1 ? 0.022 : 0.060;
                // matter sinks to the roots, life stays on the ground, mind goes on to the trunk
                p.x += on * (band == 0 ? 0.50 : band == 1 ? 0.62 : 0.76) * w;
                y += band == 0 ? -0.45 * on * on * (1 + 0.3 * side) : band == 2 ? 0.08 * on * on : 0;
                float wave = 0.022 * sin(1.7 * p.x + 0.5) + 0.012 * sin(4.3 * p.x + 1);
                light = smoothstep(0, 0.45, u) * (1 - smoothstep(0.80, 1, u));
                return float3(p.x, y + wave * smoothstep(0.6, 1, t) + 0.012 * side + _ChLeaf.x, p.z);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                float which = floor(v.at.x + 0.5), show = _ChPast2.x;
                if (show < 0.004) return o;
                // time comes nearer: every grain is on its way
                float u = frac(v.at.y + _ChShow.w * 40 / 4096.0), light, next;
                float3 p = Place((int)which, u, v.at.z, light), q = Place((int)which, u + 0.004, v.at.z, next);
                float pixels, ahead, fine = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float4 clip = ChainClip(p, pixels), to = ChainClip(q, ahead);
                if (clip.w < 0.05 || to.w < 0.05) return o;
                float2 way = (to.xy / to.w - clip.xy / clip.w) * _ScreenParams.xy * 0.5;
                way.y *= _ProjectionParams.x < 0 ? -1 : 1;
                float2 along = way / max(length(way), 1e-5), across = float2(-along.y, along.x);
                // where one looks along the bands their grains crowd: so much less light has each
                light *= saturate(1.5 * length(way) / max(length(q - p) * pixels, 1e-4) - 0.35);
                float broad = 0.72 * fine, half01 = clamp(0.045 * pixels, 1.0 * fine, 7 * fine);
                float2 corner = v.grain.y < 0.5 ? float2(-1, -1) : v.grain.y < 1.5 ? float2(3, -1) : float2(-1, 3);
                float2 off = along * corner.x * (half01 + broad) + across * corner.y * broad;
                clip.xy += off * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.at = corner;
                o.light = float4(ChTier((int)which) * light * v.grain.x * show, half01 / broad);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // a line of light with round ends
                float longer = i.light.w, x = max(0, abs(i.at.x) * (longer + 1) - longer);
                float far = x * x + i.at.y * i.at.y;
                return half4(i.light.rgb * exp(-2.4 * far) * (abs(i.at.x) < 1.6 && far < 2.5 ? 1 : 0), 0);
            }
            ENDHLSL
        }
    }
}
