// The stone that hangs where a law can be seen at work. A law is a cut stone here as it is in the roots under the Big Bang: it hangs with its
// point down like a plumb, turns slowly, and one facet after another takes the light, each in the colour of what its thing works on. A breath of
// light lies round it. Its size is in pixels, near and far: it is seen, it does not shine.
Shader "Why/ChLawLight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+31" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawLight"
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
            #include "WhyLeaf.hlsl"
            #include "WhyFacet.hlsl"

            float4 _ClWait;    // where its middle is, how much of it is there
            float4 _ClWaitWay; // how far it leans; the pointer is over it; nothing; a number of its own
            float4 _ClWaitOf;  // what its thing works on: matter, life, knowledge

            // six facets above its girdle and six long ones below, seen a little from above
            #define CL_SIDES 6
            #define CL_ROUND 0.52
            #define CL_GIRDLE 0.34
            #define CL_TOP 0.86
            #define CL_POINT -1.42
            #define CL_ABOVE 0.30

            struct Attributes
            {
                float3 pos : POSITION; // which piece: 0 the breath, with its corner; then the facets, the upper ones first, with the number of the corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                // in a facet: how near each of its corners is; in the breath: the place, from -1 to 1
                nointerpolation half4 colour : TEXCOORD1; // of a facet its pure colour, of the breath its light; w: how much of it is there
                nointerpolation half3 light : TEXCOORD2;  // the tone; the light that runs over it; 1: the breath
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // a corner of a facet, turned and seen from above: x to the right, y up, z toward who looks
            float3 Corner(int side, int corner, bool upper, float turned)
            {
                float3 p = float3(0, upper ? CL_TOP : CL_POINT, 0);
                if (corner > 0)
                {
                    float a = 6.2831853 * (side + corner - 1) / CL_SIDES + turned, s, c;
                    sincos(a, s, c);
                    p = float3(CL_ROUND * c, CL_GIRDLE, CL_ROUND * s);
                }

                float sa, ca;
                sincos(CL_ABOVE, sa, ca);
                return float3(p.x, p.y * ca - p.z * sa, p.y * sa + p.z * ca);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ClWait.w <= 0.002) return o;
                int i = (int)(v.pos.x + 0.5);
                float px, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), flip = _ProjectionParams.x < 0 ? -1 : 1, over = _ClWaitWay.y, own = _ClWaitWay.w;
                float r = (_ScreenParams.y > _ScreenParams.x ? 29 : 17) * scale * (1 + 0.12 * over), si, co;
                sincos(_ClWaitWay.x + 0.10 * (ChHash(float2(own, 1.7)) - 0.5), si, co);
                float2 q;
                if (i == 0)
                {
                    q = v.pos.yz * 3.6 * r;
                    o.at = float3(v.pos.yz, 0);
                    o.colour = half4((ChTier(0) * _ClWaitOf.x + ChTier(1) * _ClWaitOf.y + ChTier(2) * _ClWaitOf.z) * (0.10 + 0.08 * over), _ClWait.w);
                    o.light = half3(0, 0, 1);
                }
                else
                {
                    int f = i - 1, side = f % CL_SIDES, corner = (int)(v.pos.y + 0.5);
                    bool upper = f < CL_SIDES;
                    // it turns once in eight seconds
                    float turned = 6.2831853 * (_ChShow.w * 4 / 32 + ChHash(float2(own, 7.9)));
                    float3 a = Corner(side, 0, upper, turned), b = Corner(side, 1, upper, turned), c = Corner(side, 2, upper, turned), n = normalize(cross(b - a, c - a));
                    if (dot(n, a + b + c) < 0) n = -n; // the middle lies inside it
                    if (n.z <= 0.01) return o; // it looks away
                    float3 at = corner == 0 ? a : corner == 1 ? b : c;
                    q = (at.x * float2(co, -si) + at.y * float2(si, co)) * r;
                    o.at = corner == 0 ? float3(1, 0, 0) : corner == 1 ? float3(0, 1, 0) : float3(0, 0, 1);
                    o.colour = half4(ChTier(ChWhich(_ClWaitOf.xyz, (side + 0.5) / CL_SIDES)), _ClWait.w);
                    float tone = WhyFacetTone(float3(n.xy, -n.z), 0, float3(0, 0, -1), ChHash(float2(f, own)), 0.4);
                    o.light = half3(tone, 0.55 * over + 0.45 * saturate(ChSway((side + (upper ? 0 : 0.5)) / CL_SIDES, 8)), 0);
                }

                float4 clip = ChainClip(_ClWait.xyz, px);
                clip.xy += q * 2 / _ScreenParams.xy * float2(1, flip) * clip.w;
                o.positionCS = clip;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.light.z > 0.5)
                {
                    float r = length(i.at.xy);
                    return half4(i.colour.rgb * (exp(-6.5 * r * r) * saturate(1 - r) * i.colour.w), 0);
                }

                // the girdle turns the form, the sides between two facets only a little
                float edge = WhyFacetEdge(i.at, float3(1, 0, 0), 0.9, 0.35);
                return half4(1.35 * WhyFacetLight(i.colour.rgb, 0.16 + i.light.x, edge, i.light.y) * i.colour.w, i.colour.w);
            }
            ENDHLSL
        }
    }
}
