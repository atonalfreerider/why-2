// The people inside the streams, as points: each drifts along its stream toward the present on the flow clock, so the streams run
// at every moment. A point knows its stream (a row of _Paths), its place across it and its phase; the vertex shader reads where the
// stream is at that moment of the point's way, so the whole crowd is one draw call that costs the CPU nothing (CrowdLayer).
Shader "Why/Crowd"
{
    Properties
    {
        [HDR] _Women ("Women (west side)", Color) = (0.34, 0.56, 1, 1)
        [HDR] _Men ("Men (east side)", Color) = (0.16, 0.33, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Share ("Share of the points shown", Range(0, 1)) = 1
        _SizePx ("Point size px", Float) = 2.4
        _Y ("Height of the layer", Float) = 0.7
        [NoScaleOffset] _Paths ("Streams: arc, years ago, center, half width | density", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyCrowd"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyMoments.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Women;
                float4 _Men;
                float _Alpha;
                float _Share;
                float _SizePx;
                float _Y;
                float4 _Paths_TexelSize;
            CBUFFER_END

            TEXTURE2D(_Paths);

            struct Attributes
            {
                float3 pos : POSITION;    // stream row, place across (-1 west .. 1 east), phase
                float4 p : TEXCOORD0;     // corner.xy, highlight id, cycles a second
                float2 q : TEXCOORD1;     // threshold (a point shows where the density is above it), size factor
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float2 corner : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float t = frac(IN.pos.z + WhyFlowCycles(IN.p.w)) * (_Paths_TexelSize.z - 1.0);
                int column = min((int)t, (int)_Paths_TexelSize.z - 2), row = (int)(IN.pos.x * 2.0 + 0.5);
                float f = t - column;
                float4 at = lerp(LOAD_TEXTURE2D_LOD(_Paths, int2(column, row), 0), LOAD_TEXTURE2D_LOD(_Paths, int2(column + 1, row), 0), f);
                float density = lerp(LOAD_TEXTURE2D_LOD(_Paths, int2(column, row + 1), 0).x, LOAD_TEXTURE2D_LOD(_Paths, int2(column + 1, row + 1), 0).x, f);

                // a point grows in where its stream has room for it and goes where it has not
                float shown = saturate((density * _Share - IN.q.x) * 12.0);
                float sLin, glow, alphaMul, revealGlow;
                float4 c = TransformWorldToHClip(WhyMomentToWorld(at.x, at.y, _Y, at.z + at.w * IN.pos.y, sLin));
                WhyHighlight(IN.p.z, glow, alphaMul);
                float a = _Alpha * shown * WhyFocusFade(sLin) * alphaMul * WhyReveal(at.x, at.z, IN.p.z, 0, revealGlow);
                if (a < 0.004 || c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.color = 0;
                    OUT.corner = 0;
                    return OUT;
                }

                float radius = 0.5 * _SizePx * IN.q.y * (0.5 + 0.5 * shown);
                float small = saturate(radius);
                radius = max(radius, 1.0) + 0.5;
                c.xy += IN.p.xy * radius * 2.0 / _ScreenParams.xy * c.w;
                float4 tint = IN.pos.y < 0 ? _Women : _Men;
                OUT.posCS = c;
                OUT.color = float4(tint.rgb * (1.0 + 0.4 * (glow - 1.0)) * revealGlow, tint.a * a * small);
                OUT.corner = IN.p.xy;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float r = saturate(1.0 - length(IN.corner));
                return half4(IN.color.rgb, IN.color.a * r * r * (3.0 - 2.0 * r));
            }
            ENDHLSL
        }
    }
}
