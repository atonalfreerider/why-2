// The lights of the rules: a small cut light that runs out of E8 to an equation, or from the equation of a law that is shown through E8 into the Big
// Bang and along the path, the trace it leaves there, the glow where that law began to rule, and the glow behind an equation. Added to what is there.
Shader "Why/LwRootLight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+400" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwRootLight"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LwRootRoom.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;      // in the world
                float3 next : NORMAL;       // of a trace: the next place along it
                float4 corner : TEXCOORD0;  // across, along (-1 to 1), size in the world, 0 a light 1 a trace 2 a glow
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 corner : TEXCOORD0;
                float4 color : TEXCOORD1;
                float2 at : TEXCOORD2;      // where on the screen
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformWorldToView(v.pos);
                if (v.corner.w < 0.5) p.xy += v.corner.xy * v.corner.z;
                else // a trace, or a glow between two places
                {
                    float3 d = TransformWorldToView(v.next) - p;
                    float2 across = normalize(float2(-d.y, d.x) + float2(1e-6, 0));
                    p.xy += across * v.corner.x * v.corner.z;
                }

                o.positionCS = TransformWViewToHClip(p);
                o.at = LwRootAt(o.positionCS);
                o.corner = float3(v.corner.xy, v.corner.w);
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float k;
                if (i.corner.z < 0.5)
                {
                    // a cut stone of light: a bright diamond in a soft ring
                    float d = abs(i.corner.x) + abs(i.corner.y), r = dot(i.corner.xy, i.corner.xy);
                    k = smoothstep(0.42, 0.34, d) * (0.9 + 0.5 * step(i.corner.x * i.corner.y, 0.0)) + 0.34 * exp(-r * 5.0) * saturate(1.0 - r);
                }
                else if (i.corner.z > 1.5)
                {
                    // behind an equation: gone before its edge, on every side
                    float2 r = saturate(1.0 - i.corner.xy * i.corner.xy);
                    k = r.x * r.x * smoothstep(0.0, 0.75, r.y);
                }
                else k = exp(-i.corner.x * i.corner.x * 4.0) * (1.0 - smoothstep(0.7, 1.0, abs(i.corner.x)));
                return half4(i.color.rgb * i.color.a * k * LwRootRoom(i.at), 0);
            }
            ENDHLSL
        }
    }
}
