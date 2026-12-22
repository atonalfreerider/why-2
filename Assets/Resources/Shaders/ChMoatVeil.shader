// The night that falls over the tree while one moat is seen from near: what was drawn before it stays only as a breath, and what comes
// after it stands before all of that. A second one, laid over the crown alone, takes away what of it would run under the words.
Shader "Why/ChMoatVeil"
{
    Properties
    {
        _Depth("Clears the depth", Float) = 1
        _Test("Depth test", Float) = 8
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+400" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatVeil"
            Tags { "LightMode" = "UniversalForward" }
            Blend Zero SrcColor
            ZWrite [_Depth]
            ZTest [_Test]
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _MoVeil;     // how much stays of what lies under it; if the third is not 0, where on the screen all of it stays (0 to 1); how much of that at the foot of the screen, where words stand
            float4 _MoBehind;   // the middle of what is seen from near, 0 to 1, and how far round it the night is deepest, heights of the screen
            float4 _MoWords;    // the middle of the words beside it and half of what they cover, 0 to 1: behind them the night is deeper still
            float4 _MoOver;     // the same for its name and the word under that
            float4 _MoClear;    // half the breadth and the height that stay clear, how softly it ends, heights of the screen; without such a place: from where up to where the foot goes

            struct Attributes
            {
                float3 corner : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 on : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(v.corner.xy, UNITY_RAW_FAR_CLIP_VALUE, 1);
                o.on = float2(v.corner.x, v.corner.y * sign(_ProjectionParams.x)) * 0.5 + 0.5;
                return o;
            }

            // 1 behind some words, 0 a little way off
            float Behind(float2 on, float4 words)
            {
                float2 d = max(abs(on - words.xy) - words.zw, 0);
                d.x *= _ScreenParams.x / _ScreenParams.y;
                return smoothstep(0.08, 0, length(d));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float stays = _MoVeil.x;
                if (_MoVeil.z != 0)
                {
                    float2 d = i.on - _MoVeil.yz;
                    d.x *= _ScreenParams.x / _ScreenParams.y;
                    float out_ = max(smoothstep(_MoClear.x, _MoClear.x + _MoClear.z, abs(d.x)), smoothstep(_MoClear.y, _MoClear.y + _MoClear.z, d.y));
                    stays = lerp(1, stays, out_);
                }
                else
                {
                    float2 d = i.on - _MoBehind.xy;
                    d.x *= _ScreenParams.x / _ScreenParams.y;
                    // as deep as the whole night is: at first there is none
                    float deep = lerp(1, 0.07, smoothstep(1, 0.6, length(d / max(_MoBehind.zw, 1e-3))) * (1 - stays));
                    deep *= lerp(1, 0.25, max(Behind(i.on, _MoWords), Behind(i.on, _MoOver)) * (1 - stays));
                    stays *= lerp(_MoVeil.w, 1, smoothstep(_MoClear.x, _MoClear.y, i.on.y)) * deep;
                }

                return half4(stays.xxx, 1);
            }
            ENDHLSL
        }
    }
}
