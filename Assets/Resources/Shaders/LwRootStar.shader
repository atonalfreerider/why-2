// E8 on its Coxeter plane, a lace of 6,720 lines. They are drawn once into a picture of their own, twice as fine as the screen and exactly on its
// pixels, where whiteness adds up as the eye counts it; the screen then shows that picture. So the lace stays fine at every size, does not run
// together to a grey disc, and is drawn anew only when it moved.
Shader "Why/LwRootStar"
{
    Properties
    {
        _MainTex("Picture", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+31" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "LwWhite.hlsl"
        #include "LwRootRoom.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
        float4 _LwStar;     // the light of one line, points of the picture to a pixel, how much of it shows, how much brighter it is under the pointer
        float4 _LwPart;     // how much of the picture is used, across and up
        CBUFFER_END
        float _WhyE8Hdr;    // optional HDR bloom boost during Genesis opening (0 = normal)
        ENDHLSL

        Pass
        {
            Name "LwRootStar"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 pos : POSITION;      // a square of size one round its middle
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 at : TEXCOORD1;      // where on the screen
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.pos);
                o.at = LwRootAt(o.positionCS);
                o.uv = (v.pos.xy + 0.5) * _LwPart.xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // (between the threads of the lace it stays dark)
                float raw = saturate(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r);
                float white = pow(raw, 1.35) * (1.0 + _LwStar.w);
                float seen = _LwStar.z * LwRootRoom(i.at);
                float3 rgb = LwWhite(white) * (1.0 + max(_WhyE8Hdr, 0.0) * (0.45 + 1.85 * raw));
                return half4(rgb * seen, saturate(white) * seen);
            }
            ENDHLSL
        }

        Pass
        {
            // into the picture: one unit is one of its points
            Name "LwRootLace"
            Tags { "LightMode" = "LwRootLace" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            struct Attributes
            {
                float3 pos : POSITION;
                float4 out_ : TEXCOORD0;    // which way it grows broad, to which side, 0 a line 1 a point
                float4 what : TEXCOORD1;    // whiteness, half the breadth of a point
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 d : TEXCOORD0;       // from its middle, half its breadth, whiteness
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                bool dot_ = v.out_.w > 0.5;
                float3 p = mul(UNITY_MATRIX_M, float4(v.pos, 1.0)).xyz;
                float2 way = mul((float3x3)UNITY_MATRIX_M, float3(v.out_.xy, 0)).xy;
                float unit = length(mul((float3x3)UNITY_MATRIX_M, float3(1, 0, 0))), broad = dot_ ? max(v.what.y * unit, 0.8 * _LwStar.y) : 0.5, reach = broad + 1.0;
                float2 corner = dot_ ? v.out_.xy : way / max(unit, 1e-6) * v.out_.z;
                p.xy += corner * reach;
                o.d = float4(dot_ ? corner * reach : float2(v.out_.z * reach, 0), broad, dot_ ? v.what.x : saturate(v.what.x * _LwStar.x * _LwStar.y));
                o.positionCS = TransformWorldToHClip(p);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(1, 1, 1, saturate(i.d.z + 0.5 - length(i.d.xy)) * i.d.w);
            }
            ENDHLSL
        }
    }
}
