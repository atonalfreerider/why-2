// The frontier's sea. It rests at level zero, where people own nothing (under it lies debt); raised to an amount of money it
// leaves dry only those who own more.
Shader "Why/FrSea"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-200" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrSea"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 posCS : SV_POSITION; float3 posWS : TEXCOORD0; float2 p : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // at true height the lands lie flat on the water: it gives way a little
                o.posWS = TransformObjectToWorld(float3(v.pos.x, FrHeight(_FrSea.x) - 0.014 * _FrSea.z, v.pos.z));
                o.posCS = TransformWorldToHClip(o.posWS);
                o.p = v.pos.xz;
                o.uv = v.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float d = distance(i.posWS, GetCameraPositionWS());
                float px = d / _FrView.w;
                float t = _FrShow.w;
                // two slow swells, drawn only where a pixel can hold them
                float a = FrNoise(i.p * 3.1 + float2(t * 0.020, t * 0.013), 5) * saturate(0.10 / max(px, 1e-6) - 1);
                float b = FrNoise(i.p * 13.0 + float2(-t * 0.05, t * 0.04), 6) * saturate(0.024 / max(px, 1e-6) - 1);
                float swell = saturate(0.5 + 0.8 * a + 0.5 * b);
                float3 c = lerp(float3(0.0035, 0.0065, 0.0165), float3(0.0085, 0.0165, 0.0400), swell * swell);
                // the water has no rim: it thins out into the dark on every side
                float edge = 1 - smoothstep(0.60, 1.0, length((i.uv - 0.5) * 2));
                // raised, the water is clear enough to see who stands under it
                return float4(c, lerp(0.90, 0.55, _FrSea.y) * edge * _FrShow.x);
            }
            ENDHLSL
        }
    }
}
