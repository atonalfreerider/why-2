// Grains of light at fixed places in the room of the chain. Additive; as large on every screen. With CH_SOIL they are the ground:
// spread as broad as the tree stands there, waving a little, gone softly toward both sides, a slow light passing through them. With
// CH_BEHIND there is but one: the trace of light in the air behind the tree, so that its limbs stand before something.
Shader "Why/ChGrain"
{
    Properties
    {
        _Boost ("Light", Float) = 1
        _Broad ("Half the breadth of the ground", Float) = 6.6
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
            #pragma multi_compile_local _ CH_SOIL CH_BEHIND
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyTree.hlsl"
            #include "ChShift.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Boost, _Broad;
            CBUFFER_END

            struct Attributes
            {
                float3 at : POSITION;       // over the ground; of the ground itself: -1 to 1 from side to side, how high, how far back
                float4 corner : TEXCOORD0;  // corner, radius in pixels of a screen 1080 high, in units
                float4 light : TEXCOORD1;   // w: chance
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                nointerpolation half3 light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float px, light = _Boost * _ChShow.x;
                float3 at = v.at;
            #if defined(CH_BEHIND)
                // it always looks at us; three corners, far enough apart to hold all of it
                float3 to = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - at), right = normalize(cross(to, float3(0, 1, 0)) + float3(1e-4, 0, 0));
                o.positionCS = light > 0 ? ChainClip(at + (right * v.corner.x * v.corner.z + cross(right, to) * v.corner.y * v.corner.w), px) : float4(0, 0, -10, 1);
                o.corner = v.corner.xy;
                o.light = float3(0.0014, 0.0017, 0.0021) * light;
                return o;
            #endif
            #if defined(CH_SOIL)
                float side = 1 - at.x * at.x, deep = max(0, -at.y - 0.08), x = at.x * _Broad, turn = 6.2831853 / 4096 * _ChShow.w;
                at.x = x;
                at.y += 0.022 * sin(1.7 * x + 1.02 * at.z + 0.5) + 0.012 * sin(4.3 * x + 1) + min(deep, 0.4) * (0.14 * sin(1.3 * x + 3 * deep) + 0.05 * sin(3.7 * x - 5 * deep));
                light *= side * sqrt(side) * sqrt(_Broad / 6.6) * (1 + 0.55 * sin(1.1 * x + 230 * turn + 2 * v.light.w) * sin(0.7 * x - 170 * turn) + 0.30 * sin(6.2831853 * v.light.w + 900 * turn));
                // it steps back a little too when something is picked
                light *= lerp(1, 0.5, _ChLeaf.y);
                ShGround(x, deep, at.y, light);
            #endif
                float4 clip = ChainClip(at + float3(0, _ChLeaf.x, 0), px);
                float size = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080) * v.corner.z + v.corner.w * px, seen = max(size, 0.9);
                clip.xy += v.corner.xy * seen * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                o.positionCS = clip;
                o.corner = v.corner.xy;
                o.light = v.light.rgb * light * ChHaze(clip.w) * (size * size) / (seen * seen);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float d = dot(i.corner, i.corner);
                clip(1 - d);
            #if defined(CH_BEHIND)
                // a grain finer than the steps a screen can show, or one would see where each of them ends
                return half4(max(0, i.light * (1 - d) * (1 - d) + 0.0003 * (ChHash(i.positionCS.xy + 0.5) - 0.5)), 1);
            #endif
                return half4(i.light * (1 - d) * 2, 1);
            }
            ENDHLSL
        }
    }
}
