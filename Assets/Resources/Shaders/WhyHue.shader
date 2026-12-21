// The last step before bloom and the tonemapper: light that has piled up keeps its hue. Lines and dots are added together, so where
// thousands of blue lives overlap the sum runs far past what a screen can show, and clipping it channel by channel turns blue into
// white: the colour that says which level you are looking at is lost exactly where most is happening. Here the brightest channel is
// compressed and the other two follow it, so density reads as brightness and the hue stays (see Docs/REVIEW.md, one hue per level).
Shader "Hidden/Why/Hue"
{
    Properties { }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "WhyHue"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // knee (below it nothing changes), ceiling (what the brightest channel tends to), where light starts to whiten, how much
            float4 _WhyHue;

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float4 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, IN.texcoord, 0);
                c.rgb = max(c.rgb, 0);
                float m = max(c.r, max(c.g, c.b));
                float knee = _WhyHue.x, room = max(_WhyHue.y - knee, 1e-3);
                if (m > knee)
                {
                    float over = m - knee;
                    // rises like a logarithm, so ten times the light is still visibly brighter than the light itself
                    float to = knee + room * (1.0 - 1.0 / (1.0 + over / (room * 1.6)));
                    c.rgb *= to / m;
                    // the very densest light warms toward white, a little: a star, not a paint pot
                    float hot = saturate((m - _WhyHue.z) / (_WhyHue.z * 6.0));
                    c.rgb = lerp(c.rgb, to.xxx, hot * _WhyHue.w);
                }

                return half4(c.rgb, c.a);
            }
            ENDHLSL
        }
    }
}
