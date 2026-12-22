// The lives of the United States on the two bands of the smv view (SmvStage): every line is a life that rises and falls with its
// social market value over the base line of its band, women near, men far. A life is a row of _Lives (years, value, and its place
// across the stream), so the same mesh also lies down into the stream (_Fold 1), where the lives of highest value run at the middle.
// One material draws the lines, another (_Points) one point of light on every line that lives it again and again on the flow clock.
Shader "Why/Stage"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Points ("Points instead of lines", Range(0, 1)) = 0
        _Px ("Pixels per pixel at 1080p", Float) = 1
        _Size ("Line width or point radius, px", Float) = 1
        _Fold ("Lies in the stream", Range(0, 1)) = 0
        _Stage ("Base rho of women, of men | data y and rho per value", Vector) = (0.12, 0.8, 1, 1)
        _Stream ("The stream: how far it is moved in rho, height", Vector) = (0, 0.7, 0, 0)
        [HDR] _Women ("Women", Color) = (0.36, 0.58, 1, 1)
        [HDR] _Men ("Men", Color) = (0.17, 0.36, 1, 1)
        [NoScaleOffset] _Lives ("Lives: arc, years ago, value + 2 for every eighth of a child, rho", 2D) = "black" {}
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
            Name "WhyStage"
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
                float _Alpha;
                float _Points;
                float _Px;
                float _Size;
                float _Fold;
                float4 _Stage;
                float4 _Stream;
                float4 _Women;
                float4 _Men;
                float4 _Lives_TexelSize;
            CBUFFER_END

            TEXTURE2D(_Lives);

            struct Attributes
            {
                float3 pos : POSITION;    // row * 8 + 4 for a man + corner, place along the life (a point: cycles a second), highlight id
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float3 corner : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Read(int row, int column, out float child)
            {
                float4 at = LOAD_TEXTURE2D_LOD(_Lives, int2(clamp(column, 0, (int)_Lives_TexelSize.z - 1), row), 0);
                float eighths = floor(at.z * 0.5);
                at.z -= 2.0 * eighths;
                child = eighths * 0.125;
                return at;
            }

            // arc, years ago, value, rho of a life at a place along it, and how much of a child it is there
            float4 LifeAt(int row, float along, out float child)
            {
                float t = saturate(along) * (_Lives_TexelSize.z - 1.0), childA, childB, unused;
                int column = min((int)t, (int)_Lives_TexelSize.z - 2);
                t -= column;
                float4 a = Read(row, column, childA), b = Read(row, column + 1, childB);
                float4 at = WhyCurve(Read(row, column - 1, unused), a, b, Read(row, column + 2, unused), t);
                at.y = lerp(a.y, b.y, t);
                at.z = max(at.z, 0.0);
                child = lerp(childA, childB, t);
                return at;
            }

            float4 Place(float4 at, float man, out float sLin)
            {
                float2 band = float2(_Stream.y + _Stage.z * at.z, lerp(_Stage.x, _Stage.y, man) + _Stage.w * at.z);
                float2 stream = float2(_Stream.y, at.w + _Stream.x);
                float2 p = lerp(band, stream, _Fold);
                return TransformWorldToHClip(WhyMomentToWorld(at.x, at.y, p.x, p.y, sLin));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                uint code = (uint)(IN.pos.x + 0.5), corner = code & 3u;
                int row = (int)(code >> 3);
                float man = (float)((code >> 2) & 1u), side = (float)(corner & 1u) * 2.0 - 1.0;
                float along = _Points > 0.5 ? frac(WhyFlowCycles(IN.pos.y) + frac(row * 0.6180339887)) : IN.pos.y;
                float child;
                float4 at = LifeAt(row, along, child);

                float sLin, unused, glow, alphaMul, revealGlow;
                float4 c = Place(at, man, sLin);
                WhyHighlight(IN.pos.z, glow, alphaMul);
                float lit = saturate(glow - 1.0);
                // the more others seek a life out, the brighter it is; childhood shows only where someone points at it
                float value = saturate(at.z * 1.25);
                float band = (_Points > 0.5 ? lerp(0.3, 0.95, value) : lerp(0.09, 0.40, value * value)) * lerp(1.0, max(0.5 * lit, _Points > 0.5 ? 0.25 : 0.0), child);
                float a = lerp(band, lerp(0.17, 0.15, child), _Fold);
                a *= _Alpha * WhyFocusFade(sLin) * alphaMul * WhyReveal(at.x, at.w, IN.pos.z, 0, revealGlow);
                if (_Points > 0.5) a *= saturate(along * 10.0) * saturate((1.0 - along) * 10.0);
                if (a < 0.003 || c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.color = 0;
                    OUT.corner = 0;
                    return OUT;
                }

                float2 px = 2.0 / _ScreenParams.xy * c.w;
                float size = _Size * _Px * (1.0 + 0.35 * lit);
                if (_Points > 0.5)
                {
                    float drawn = max(size, 0.9) + 0.7;
                    float2 k = float2(side, (float)(corner >> 1) * 2.0 - 1.0);
                    c.xy += k * drawn * px;
                    OUT.corner = float3(k, 0);
                    a *= saturate(size / 0.9);
                }
                else
                {
                    float step = 0.35 / (_Lives_TexelSize.z - 1.0);
                    float4 b = Place(LifeAt(row, along - step, unused), man, unused), d = Place(LifeAt(row, along + step, unused), man, unused);
                    float2 way = (d.xy / max(d.w, 1e-3) - b.xy / max(b.w, 1e-3)) * _ScreenParams.xy;
                    way /= max(length(way), 1e-4);
                    float drawn = max(size, 1.0) + 1.0;
                    c.xy += float2(-way.y, way.x) * side * 0.5 * drawn * px;
                    OUT.corner = float3(side * drawn, max(size, 1.0), -1);
                    a *= saturate(size);
                }

                float4 tint = lerp(_Women, _Men, man);
                OUT.posCS = c;
                // in the stream the lines run close: there they stay a deeper blue, so that many of them are not white
                OUT.color = float4(tint.rgb * lerp(1.0, float3(0.5, 0.7, 1.0), _Fold) * (1.0 + lerp(0.5, 0.25, _Fold) * (glow - 1.0)) * revealGlow, tint.a * a);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                if (IN.corner.z < -0.5) return half4(IN.color.rgb, IN.color.a * saturate(0.5 * (IN.corner.y + 1.0) - 0.5 * abs(IN.corner.x)));
                float r = saturate(1.0 - length(IN.corner.xy));
                return half4(IN.color.rgb, IN.color.a * r * r * (3.0 - 2.0 * r) * 1.4);
            }
            ENDHLSL
        }
    }
}
