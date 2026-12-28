// The white lines of the rules: the branches that leave E8, their stems and twigs. One flat drawing that faces the eye, so a line is simply made as
// broad as it must be on the screen: never thinner than a pixel, its edge soft over one pixel, whatever its size.
Shader "Why/LwRootStroke"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwRootStroke"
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
            #include "LwRootRoom.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _LwLook;     // pixels to a unit, how much of it shows, how far the root has grown
            float4 _LwHot;      // the question the pointer is on (-1 none), how dark the others are
            float4 _LwLit;      // two equations that shine: number and how much, number and how much
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 out_ : TEXCOORD0;    // which way it grows broad, to which side, half its breadth
                float4 what : TEXCOORD1;    // how far from E8 along the root, whiteness, question + 8 times the number of its equation, half its breadth at most (units of the app's words; 0: none)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 d : TEXCOORD0;       // from its middle in pixels, half its breadth, how far along the root, whiteness
                float3 at : TEXCOORD1;      // where on the screen
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float broad = v.out_.w * _LwLook.x;
                if (v.what.w > 0.0) broad = min(broad, v.what.w * _ScreenParams.y / max(_LwRootScreen.y, 1.0));
                broad = max(broad, 0.5);
                float reach = v.out_.z * (broad + 1.0);
                float3 p = v.pos;
                p.xy += v.out_.xy * reach / max(_LwLook.x, 1e-6);
                float item = floor((v.what.z + 0.5) / 8.0), question = v.what.z - 8.0 * item;
                float white = v.what.y * (_LwHot.x >= -0.5 && abs(question - _LwHot.x) > 0.5 ? _LwHot.y : 1.0);
                float lit = item < 0.5 ? 0.0 : max(abs(item - _LwLit.x) < 0.5 ? _LwLit.y : 0.0, abs(item - _LwLit.z) < 0.5 ? _LwLit.w : 0.0);
                o.d = float4(reach, broad, v.what.x, lerp(white, 1.0, lit));
                o.positionCS = TransformObjectToHClip(p);
                o.at = LwRootAt(o.positionCS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float cover = saturate(i.d.y + 0.5 - abs(i.d.x));
                float grown = saturate((_LwLook.z - i.d.z) / 26.0);
                // the tip that grows is white
                float tip = grown * saturate(1.0 - (_LwLook.z - i.d.z) / 110.0), white = lerp(i.d.w, 1.0, tip * 0.7);
                cover *= grown * _LwLook.y * LwRootRoom(i.at);
                return half4(LwWhite(white) * cover, white * cover);
            }
            ENDHLSL
        }
    }
}
