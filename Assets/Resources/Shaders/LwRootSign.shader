// The equations and the few words of the rules, white on clear. An equation can stand in two places: where it stood in the picture before (round the small
// E8, or in the whole drawing) and where it stands now; it goes out there and comes again here, so that no two cross on the way.
Shader "Why/LwRootSign"
{
    Properties
    {
        _MainTex("Letters", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+32" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwRootSign"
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
            #include "LwWhite.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _LwLook;     // how much of it shows, how far the root has grown, how much shows of what had no place before
            float4 _LwHot;      // the question the pointer is on (-1 none), how dark the others are, a question that is hidden (-1 none), 1 where the letters are drawn as distances
            float4 _LwLit;      // two equations that shine: number and how much, number and how much
            float4 _LwGo;       // how far from the place before to the place now (0 to 1), whether that place is the one it comes from
            CBUFFER_END

            #define SEEN 0.12   // the share of its way on which an equation is seen at each end

            struct Attributes
            {
                float3 pos : POSITION;
                float4 uv : TEXCOORD0;      // on the picture; whiteness; how far along the root
                float4 before : TEXCOORD1;  // where it stood, its whiteness there (-1: nowhere), question + 8 times its number
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                bool stood = v.before.z >= 0.0 && _LwGo.y > 0.5;
                float3 p = v.pos;
                float white = v.uv.z;
                if (stood)
                {
                    p.xy = lerp(v.before.xy, v.pos.xy, _LwGo.x);
                    white = _LwGo.x < 0.5 ? v.before.z * saturate(1.0 - _LwGo.x / SEEN) : white * saturate(1.0 - (1.0 - _LwGo.x) / SEEN);
                }
                else white *= saturate((_LwLook.y - v.uv.w) / 60.0) * _LwLook.z;
                float item = floor((v.before.w + 0.5) / 8.0), question = v.before.w - 8.0 * item;
                white *= _LwHot.x >= -0.5 && abs(question - _LwHot.x) > 0.5 ? _LwHot.y : 1.0;
                float lit = item < 0.5 ? 0.0 : max(abs(item - _LwLit.x) < 0.5 ? _LwLit.y : 0.0, abs(item - _LwLit.z) < 0.5 ? _LwLit.w : 0.0);
                white = lerp(white, 1.0, lit * step(0.001, white));
                if (_LwHot.z >= -0.5 && abs(question - _LwHot.z) < 0.5) white = 0;
                o.uv = float3(v.uv.xy, white);
                o.positionCS = white <= 0.0 ? float4(2, 2, 2, 1) : TransformObjectToHClip(p);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 a = ddx(i.uv.xy), b = ddy(i.uv.xy);
                float s;
                if (_LwHot.w > 0.5)
                {
                    // (letters of the app's font: each point says how far the edge is)
                    float d = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).a, soft = max(fwidth(d), 1e-4);
                    s = saturate((d - 0.5) / soft + 0.5);
                }
                else
                {
                    // four looks inside the pixel: thin strokes stay thin and whole, also where the letters are smaller than their picture
                    s = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv.xy + 0.125 * a + 0.375 * b, -1.2).a
                      + SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv.xy - 0.125 * a - 0.375 * b, -1.2).a
                      + SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv.xy + 0.375 * a - 0.125 * b, -1.2).a
                      + SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, i.uv.xy - 0.375 * a + 0.125 * b, -1.2).a;
                    s *= 0.25;
                }

                s *= _LwLook.x;
                return half4(LwWhite(i.uv.z) * s, i.uv.z * s);
            }
            ENDHLSL
        }
    }
}
