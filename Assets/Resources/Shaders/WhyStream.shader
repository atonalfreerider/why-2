// The streams of the human layer: a dark body with a fine boundary outline, in graph data space (SurfaceMeshBuilder's bands). The
// outline and the light just inside it are measured in pixels from the band's own edges, so a stream looks the same at every zoom,
// and streams are blended, never added: where many run side by side the blue stays blue.
Shader "Why/Stream"
{
    Properties
    {
        [HDR] _Color ("Outline", Color) = (0.15, 0.36, 1, 1)
        [HDR] _Body ("Body", Color) = (0.010, 0.026, 0.15, 0.7)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Outline ("Outline width px", Float) = 1.2
        _Glow ("Light inside the outline: reach px, strength", Vector) = (14, 0.14, 0, 0)
        _Seam ("Calm line between women and men: half width px, depth", Vector) = (0, 0, 0, 0)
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
            Name "WhyStream"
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
            #include "WhyCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Body;
                float _Alpha;
                float _Outline;
                float4 _Glow;
                float4 _Seam;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 p : TEXCOORD0;   // id, intensity, across (0 west .. 1 east), unused
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;      // light (highlight, growth, the stream's own), alpha
                float across : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float sLin;
                OUT.posCS = TransformWorldToHClip(WhyPlace(IN.pos, 0, sLin));
                float glow, alphaMul, revealGlow;
                WhyHighlight(IN.p.x, glow, alphaMul);
                float reveal = WhyReveal(IN.pos.x, IN.pos.z, IN.p.x, 0, revealGlow);
                // the outline of a picked stream brightens, but by less than a line does: it is long and there are two of it
                OUT.color = float4((IN.color.rgb * IN.p.y * revealGlow) * (1.0 + 0.3 * (glow - 1.0)),
                                   IN.color.a * _Alpha * WhyFocusFade(sLin) * alphaMul * reveal);
                OUT.across = IN.p.z;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float x = IN.across;
                float perPx = max(length(float2(ddx(x), ddy(x))), 1e-6);
                float wide = 1.0 / perPx;                      // the band's width in pixels
                float d = min(x, 1.0 - x) * wide;              // pixels from the nearer edge
                float inside = saturate(d);                    // the band's own edge, anti-aliased inward
                float outline = inside * saturate(_Outline + 1.0 - d);
                float light = exp(-d / max(_Glow.x, 1e-3)) * _Glow.y;

                // between the two halves a band wide enough to show them keeps a calm line
                float seam = 1.0 - _Seam.y * saturate(wide / 24.0 - 0.6) * saturate(_Seam.x + 0.5 - abs(x - 0.5) * wide);

                float3 body = _Body.rgb + _Color.rgb * light;
                float bodyAlpha = saturate(_Body.a + light * 0.5) * inside * seam;
                float lineAlpha = outline * _Color.a * saturate(wide * 0.5);
                float a = lerp(bodyAlpha, 1.0, lineAlpha);
                float3 rgb = lerp(body * bodyAlpha, _Color.rgb, lineAlpha) / max(a, 1e-4);
                return half4(rgb * IN.color.rgb, a * IN.color.a);
            }
            ENDHLSL
        }
    }
}
