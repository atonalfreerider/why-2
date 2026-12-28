// The row of all years (ChainYearsLayer.cs): every year's Tree as a few flat plates and limbs in its own colours and gold, one ground
// line under all, and faint strands from a thing to itself in the next year. A vertex knows where it stands in the Tree seen alone and
// where in the row; _YrTree says for each year how far it has gone from the one to the other. Plates take their light as all cut forms do.
Shader "Why/ChYears"
{
    Properties
    {
        _YrSrc ("", Float) = 1
        _YrDst ("", Float) = 0
        _YrWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChYears"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_YrSrc] [_YrDst]
            ZWrite [_YrWrite]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"

            float4 _YrTree[8];  // x of its middle in the row; how far it stands there (0: as seen alone); how bright; how much of it is there
            float4 _YrRow;      // size of the row; height of its ground; time; by so much its heights are drawn out from the ground
            float _YrFloor;     // the ground in a law's space
            float4 _YrGround;   // the ground line: left end, right end, height, half its thickness
            float _YrLit;       // the thing that is pointed at, in every year; -1: none

            struct Attributes
            {
                float3 at : POSITION;       // alone (a strand: where it starts, in its law's space)
                float3 to : TEXCOORD0;      // in the row: the middle it belongs to, in its law's space (a strand: where it ends)
                float4 of : TEXCOORD1;      // tree, node, tier, chance (a strand: how far along)
                float4 more : TEXCOORD2;    // corner of its face (a strand: side, breadth, share), kind
                float3 off : TEXCOORD3;     // how far it lies from its middle
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 bary : TEXCOORD1;
                nointerpolation float4 of : TEXCOORD2;  // tier, chance, kind, how much light
                float2 along : TEXCOORD3;              // how far along a strand, and across it
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // heights are drawn out from the ground up only: the roots keep theirs
            float3 Rowed(int tree, float3 p)
            {
                float up = p.y - _YrFloor;
                return float3(_YrTree[tree].x + _YrRow.x * p.x, _YrRow.y + _YrRow.x * up * (up > 0 ? _YrRow.w : 1), _YrRow.x * p.z);
            }

            float3 Bezier(float3 a, float3 b, float t)
            {
                float3 c = a + float3(0.45 * (b.x - a.x), 0, 0), d = b - float3(0.45 * (b.x - a.x), 0, 0);
                float u = 1 - t;
                return u * u * u * a + 3 * u * u * t * c + 3 * u * t * t * d + t * t * t * b;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int kind = (int)(v.more.w + 0.5), tree = (int)(v.of.x + 0.5), node = (int)(v.of.y + 0.5);
                float3 p;
                float light = 1;
                if (kind == 4)
                {
                    // the dark wood stands only in the row: it comes with the ground line
                    p = Rowed(tree, v.to) + _YrRow.x * v.off;
                    o.of = float4(v.of.z, v.of.w, kind, _YrTree[7].z);
                }
                else if (kind == 3)
                {
                    p = float3(lerp(_YrGround.x, _YrGround.y, v.at.x), _YrGround.z + v.at.y * _YrGround.w, 0.05);
                    light = _YrTree[7].z;
                    o.of = float4(v.of.z, v.of.w, kind, light);
                }
                else if (kind == 2)
                {
                    float t = v.of.w;
                    float3 a = Rowed(tree, v.at), b = Rowed(tree + 1, v.to), here = Bezier(a, b, t), next = Bezier(a, b, min(t + 0.02, 1)), last = Bezier(a, b, max(t - 0.02, 0));
                    float2 along = normalize(next.xy - last.xy + float2(1e-5, 0)), across = float2(-along.y, along.x);
                    // narrow where it leaves a crown: the strands come from between the plates
                    float wide = 0.5 * v.more.y * _YrRow.x * (0.35 + 0.65 * sin(3.14159 * clamp(t, 0.05, 0.95)));
                    p = here + float3(across * v.more.x * wide, 1.8 * _YrRow.x);
                    light = min(_YrTree[tree].z * _YrTree[tree].w, _YrTree[tree + 1].z * _YrTree[tree + 1].w) * _YrTree[7].w;
                    light *= _YrLit > -0.5 ? (abs(node - _YrLit) < 0.5 ? 5.0 : 0.3) : 1;
                    o.along = float2(t + tree, v.more.x);
                    o.of = float4(v.of.z, v.more.z, kind, light);
                }
                else
                {
                    float3 row = Rowed(tree, v.to) + _YrRow.x * v.off;
                    p = lerp(v.at, row, _YrTree[tree].y);
                    float lit = _YrLit > -0.5 ? (abs(node - _YrLit) < 0.5 ? 1.7 : lerp(1, 0.45, _YrTree[tree].y)) : 1;
                    o.of = float4(v.of.z, v.of.w, kind, _YrTree[tree].z * lit);
                    o.along = float2(_YrTree[tree].w, v.to.y);
                }

                o.at = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.at);
                o.bary = v.more.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int tier = (int)(i.of.x + 0.5), kind = (int)(i.of.z + 0.5);
                float time = _YrRow.z;
                if (kind == 2)
                {
                    // light runs slowly from the older year to the younger
                    float run = frac(i.along.x * 0.8 - time * 0.07), pulse = exp(-pow((run - 0.5) / 0.12, 2));
                    float soft = 1 - i.along.y * i.along.y;
                    float3 col = ChInk(ChLeafTier(tier) * (0.05 + 0.08 * pulse) * soft);
                    return half4(col * i.of.w, 1);
                }

                if (kind >= 3)
                {
                    // not there before its light is: without it, it would be a black strip through what stands behind
                    float there = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                    clip(i.of.w - 0.001 - there * 0.999);
                }

                if (kind == 4)
                {
                    float3 look = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                    float side = saturate(dot(look, normalize(WHY_FACET_LAMP)));
                    return half4(ChInk(float3(0.34, 0.41, 0.54) * (0.04 + 0.045 * side * side)), 1);
                }

                if (kind == 3)
                {
                    float3 ground = tier == 0 ? CH_LEAF_MATTER * 0.10 : CH_LEAF_LIFE * 0.16;
                    return half4(ChInk(ground) * i.of.w, 1);
                }

                // a tree that is only coming in is there in part: every other point of it, ever more
                if (i.along.x < 0.999)
                {
                    float dither = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                    clip(i.along.x - dither);
                }

                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                float key = saturate(dot(n, normalize(WHY_FACET_LAMP))), own = i.of.y;
                // a slow ripple of light climbs each tree
                float climb = frac(time / 9 + 0.13 * own) * 9 - i.along.y, ripple = exp(-pow(climb / 0.35, 2));
                float edge = WhyFacetEdge(i.bary, 1, 1.1, 1);
                float strength = (0.34 + 0.62 * key * key) * (0.72 + 0.56 * own) * (1 + 0.45 * ripple);
                if (kind == 1) strength *= 0.55;
                float3 col = ChLeafTier(min(tier, 2));
                if (tier == 3)
                {
                    float full = saturate((0.4 + 0.75 * key) * (0.6 + 0.6 * own));
                    col = lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, full);
                    strength = 0.6 + 0.6 * full + 0.3 * ripple;
                }

                float3 c = ChInk(col * ChKept(strength * min(i.of.w, 1.0)) * max(1.0, i.of.w * 0.8));
                return half4(c + (kind == 0 ? edge * 0.20 : edge * 0.06) * c, 1);
            }
            ENDHLSL
        }
    }
}
