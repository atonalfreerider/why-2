// The loose light of a look ahead, round every crown: what its leaves of today crumble into where they may be gone, and what may still come
// beyond them, leaf after leaf as the crown would get them if it grew. What is likelier than not is a leaf like the others; the rest is light
// that drifts outward, the more of it the more open the future of that thing is. And from near by today's edge, a rim of grains that never
// dissolves, so that more and less can be told apart.
Shader "Why/ChFate"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+11" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFate"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"
            #include "WhyFate.hlsl"

            struct Attributes
            {
                float4 at : POSITION;       // where it is, within 1 of the middle for a leaf of today; how large it is beside a leaf, or how far the next one of the rim is
                float4 way : NORMAL;        // where it looks; how much of the sky it sees
                float2 of : TEXCOORD0;      // node and which corner; which leaf it is, counted in the leaves of today (less than 0: the rim, and how many grains it has)
                float4 rank : TEXCOORD1;    // how high it hangs among all; its place among the gold ones; chance; how sure it must be to be there, or where on the rim
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                      // on it: along, across; 1: a leaf, 0: a grain
                nointerpolation half4 colour : TEXCOORD1;   // and how the light falls on the two halves of a leaf
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ChShow.x <= 0 || _ChAhead.x <= 0) return o;
                int code = (int)(v.of.x + 0.5), i = code >> 2, corner = code & 3;
                float4 leaves = ChainLeaves(i);
                ChNode n = ChainNode(i);
                if (n.reach <= 1e-4 || leaves.x <= 0) return o;
                float leaf = ChainGrain(i).x, chance = v.rank.z, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), px = 1;
                float3 luck = ChLuck(chance), c = n.at + v.at.xyz * float3(n.reach, n.tall, n.reach), way = normalize(v.way.xyz);
                float light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y) * ChGrown(n.level) * abs(2 * _ChFallen.z - 1), there, size, strength;
                bool gold = v.rank.y * max(leaves.x, 1e-3) < leaves.y;
                float3 col = gold ? CH_LEAF_GOLD : ChLeafTier(ChWhich(n.works, min(v.rank.x, 0.9999)));
                ChainClip(c, px);
                if (light <= 0.004) return o;
                if (v.of.y < 0)
                {
                    // pale grains, as far apart as the eye still tells them from a line, from however far one looks; only from near, where one sees the leaves too
                    float k = floor(v.rank.w * -v.of.y), dense = v.at.w * n.reach * px / (4.2 * scale);
                    if (dense < 1 && floor((k + 1) * dense) <= floor(k * dense)) return o;
                    // none of its own leaves hides it
                    there = _ChAhead.x * _ChAhead.z * smoothstep(0, 0.12, _ChAhead.y) * smoothstep(7, 13, n.reach * px / scale);
                    c += normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c) * 0.9 * n.reach;
                    size = 1.05 * scale / px;
                    strength = 1.35 * (0.75 + 0.25 * ChSway(luck.y, floor(3 + 6 * luck.x)));
                    col = lerp(col, float3(0.80, 0.86, 1.0), 0.80);
                }
                else
                {
                    // of a leaf of today there is as much loose light as it may be gone; of one that may still come, as much as it is sure
                    bool own = v.of.y < 1;
                    float sure = ChainKind(i, v.of.y, gold, saturate(leaves.y / max(leaves.x, 1e-3))), solid = own ? 0 : smoothstep(0.42, 0.58, sure);
                    there = _ChAhead.x * smoothstep(0, 0.02, _ChAhead.y) * smoothstep(0, 0.05, (own ? 1 - sure : sure) - v.rank.w);
                    if (there <= 0) return o;
                    // it drifts outward, goes out and starts anew; round a crown of a few pixels the field is as wide as one can see
                    float open = ChOpen(i), t = ChBeat(chance), far = sqrt(v.of.y), drift = own ? ChAway(i, sure, n.reach, px) * (0.15 + 0.85 * t) : (n.reach * 0.20 + 7 * scale / px * open) * (t - 0.4);
                    there *= lerp(smoothstep(0, 0.25, t) * (1 - smoothstep(0.70, 1, t)), 1, solid);
                    c += way * ((1 - solid) * drift + max(0, 17 * scale / px - 1.73 * n.reach) * open * saturate((far - 1) / 0.73));
                    c += (1 - solid) * n.reach * 0.05 * sin(luck * 6.2831853 + _ChShow.w * floor(luck.yzx * 7 + 5) * 6.2831853 / 64);
                    ChainClip(c, px);
                    float full = gold ? 1.6 * _ChCrown.z : _ChCrown.y, dust = lerp(0.24, 0.80, open) * (0.50 + 1.5 * luck.x * luck.x) * (0.80 + 0.20 * ChSway(luck.y, floor(3 + 6 * luck.x))) * (1 + 0.8 * leaves.z);
                    strength = full * lerp(dust, ChDay(way, v.at.xyz / max(far, 1), v.way.w, leaves.z, luck.x), solid);
                    size = lerp(max(leaf * 0.26, lerp(0.70, 1.25, luck.y * luck.y * luck.y) * lerp(0.90, 1.12, open) * scale / px), max(leaf * 1.35 * v.at.w, 1.05 * scale / px), solid);
                    float blade = leaf * 1.02 * 1.62;
                    if (solid > 0.5 && blade * px > 3.2 * scale)
                    {
                        // from near it is a leaf like those of the tree
                        float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c), a, b, look;
                        ChBlade(way, eye, luck, 0, a, b, look);
                        float2 on = corner == 0 ? float2(2.1, 0) : float2(-1.05, corner == 1 ? 0.76 : -0.76);
                        o.positionCS = TransformObjectToHClip(c + (a * on.x + b * on.y) * blade * sqrt(there));
                        o.at = float3(on, 1);
                        o.colour = half4(ChSeen(col, strength, light, o.positionCS.w), dot(b, CH_LAMP) * (dot(look, eye) < 0 ? -1 : 1));
                        return o;
                    }
                }

                if (there * light <= 0.004) return o;
                o.positionCS = TransformObjectToHClip(c);
                o.colour = half4(ChSeen(col, strength, light, o.positionCS.w), 0);
                float2 at = corner == 0 ? float2(0, 2) : float2(corner == 1 ? -1.7321 : 1.7321, -1);
                o.at = float3(at, 0);
                o.positionCS.xy += at * size * sqrt(there) * px * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * o.positionCS.w;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.at.z > 0.5)
                {
                    float u = i.at.x, v = i.at.y, w = 0.50 * (1 - pow(min(abs(u), 1), 1.7)) * (1 - 0.18 * u), d = min(w - abs(v), 1 - abs(u)), whole = saturate(d / max(fwidth(d), 1e-4) + 0.5);
                    clip(whole - 0.04);
                    float rib = v / 0.055;
                    return half4(i.colour.rgb * (0.60 + 0.62 * exp(-rib * rib) + 0.40 * pow(saturate(abs(v) / max(w, 1e-3)), 6)) * (1 + 0.30 * i.colour.a * (v > 0 ? 1 : -1)), whole);
                }

                float r = length(i.at.xy), a = saturate((1 - r) / max(fwidth(r), 1e-4) + 0.25);
                clip(a - 0.1);
                return half4(i.colour.rgb * lerp(1.2, 0.40, smoothstep(0.30, 0.95, r)), a);
            }
            ENDHLSL
        }
    }
}
