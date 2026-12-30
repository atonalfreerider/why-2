// The coast of a land that is pointed at or picked, thin coasts of another year to hold the lands against, and the lines from names on the
// water to their lands (FrontierCoastLayer). Lines a few pixels wide that lie on the sea.
Shader "Why/FrCoast"
{
    Properties
    {
        _Set ("0 the coasts as they are, 1 those of another year, 2 lines to names", Float) = 0
        _ZTest ("Hidden by what stands before it (4) or seen through it (8)", Float) = 4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-120" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrCoast"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Set;
                float _ZTest;
            CBUFFER_END

            #define LINES 24
            float4 _FrRim[2 * FR_TILES];  // by tile, first the coasts as they are, then those of another year: light, half width in pixels, growth against 2025, light of the glow round it
            float4 _FrLead[LINES];        // from x, z to x, z
            float _FrLeadLight[LINES];

            struct Attributes
            {
                float4 pos : POSITION;    // u, v (2025 size), tile, side of the line -1 or 1; or: which line, its end 0 or 1, -, side
                float2 way : TEXCOORD0;   // away from the land
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 line_ : TEXCOORD0; // pixels from its middle, half its width, light, light of its glow
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #define GLOW 9.0

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 how;
                float2 at, way;
                if (_Set > 1.5)
                {
                    int i = (int)round(v.pos.x);
                    float4 l = _FrLead[i];
                    how = float4(_FrLeadLight[i], 0.7, 1, 0);
                    at = lerp(l.xy, l.zw, v.pos.y);
                    way = l.zw - l.xy;
                    way = float2(-way.y, way.x) / max(length(way), 1e-6);
                }
                else
                {
                    int tile = (int)round(v.pos.z);
                    how = _FrRim[tile + (_Set > 0.5 ? FR_TILES : 0)];
                    at = _FrTile[tile].xy + v.pos.xy * how.z;
                    way = v.way;
                }
                o.posCS = float4(0, 0, -10, 1);
                if (max(how.x, how.w) <= 0.002) return o;
                float3 p = float3(at.x, FrHeight(_FrSea.x) + 0.003, at.y);
                float wide = how.y + (how.w > 0 ? GLOW : 1), px = FrPixel(FrGlobePos(p)) * FrDots();
                p.xz += way * (v.pos.w * wide * px);
                float3 ws = TransformObjectToWorld(FrGlobePos(p));
                o.posCS = TransformWorldToHClip(ws);
                o.line_ = float4(v.pos.w * wide, how.y, float2(how.x, how.w) * (_FrShow.x * (1 - FrHaze(ws)) * (1 - _FrSea.z)));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float off = abs(i.line_.x), far = off / (i.line_.y + GLOW);
                float a = i.line_.z * saturate(i.line_.y + 0.5 - off) + i.line_.w * pow(saturate(1 - far), 2.5);
                clip(a - 0.002);
                return float4(FR_STEEL, a);
            }
            ENDHLSL
        }
    }
}
