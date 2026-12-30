// Subtle dark ocean sphere + cool-steel latitude/longitude graticule + atmospheric rim visible while the
// West-to-East topology map is wrapped as a 3D globe (_FrGlobe.x > 0). Fades smoothly to zero as it unwraps flat.
Shader "Why/FrGlobeOcean"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-250" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrGlobeOcean"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float g = saturate(_FrGlobe.x);
                float spin = _FrGlobe.y * g;
                float R = (_FrGlobe.z - 0.025) * lerp(0.86, 1.0, g);
                float s, c;
                sincos(spin, s, c);
                float3 p = v.pos;
                float3 rot = float3(p.x * c + p.z * s, p.y, -p.x * s + p.z * c);
                float3 center = float3(0.35, _FrGlobe.z * 0.92, 0.05 - 0.15);
                float3 localPos = center + rot * R;
                o.posWS = TransformObjectToWorld(localPos);
                o.posCS = TransformWorldToHClip(o.posWS);
                o.normalWS = normalize(TransformObjectToWorldNormal(rot));
                o.uv = v.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float g = smoothstep(0.74, 0.98, _FrGlobe.x);
                clip(g - 0.005);
                float3 n = normalize(i.normalWS);
                float3 view = normalize(GetCameraPositionWS() - i.posWS);
                float ndv = saturate(dot(n, view));
                float rim = pow(1.0 - ndv, 2.8);

                // Deep dark oceanic obsidian with subtle sapphire sheen
                float3 ocean = lerp(float3(0.004, 0.007, 0.014), float3(0.012, 0.024, 0.048), ndv * 0.7);
                // Soft latitude/longitude graticule (12 meridians, 6 parallels) + equator highlight
                float2 grid = abs(frac(float2(i.uv.x * 12.0, i.uv.y * 6.0) + 0.5) - 0.5);
                float2 fw = max(fwidth(float2(i.uv.x * 12.0, i.uv.y * 6.0)), 1e-4);
                float2 lines = 1.0 - smoothstep(0.8 * fw, 2.0 * fw, grid);
                float grat = max(lines.x, lines.y) * 0.11;
                float eq = (1.0 - smoothstep(0.004, 0.010, abs(i.uv.y - 0.5))) * 0.18;

                float3 col = ocean + float3(0.18, 0.36, 0.62) * (grat + eq) + float3(0.18, 0.44, 0.88) * (rim * 0.85);
                return float4(col * _FrShow.x, g * _FrShow.x);
            }
            ENDHLSL
        }
    }
}
