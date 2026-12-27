// A crown from near while one looks ahead (Chain/Fate/ChainFateStage.cs). A plate that is sure is whole; the less sure it is, the more of it
// crumbles into grains, and these drift outward and go out. A plate and its grains together never shine more than the plate is sure, so that
// a crown has as much light as is sure to stay. Beyond the last plate of today the same goes on, so that the crown ends nowhere. In one mesh:
// the plates, the loose grains, today's edge as a rim of fine light, and the plates that are lost, which sink and go out. Drawn a second
// time over the field, thin, it is one single future: so many plates as that one had, a dotted edge of its own, and at its end all go out.
Shader "Why/ChFateCrown"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+20" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFateCrown"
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

            float4 _FaCrown;    // half its breadth, half its height, how large a leaf is, how many it has today
            float4 _FaIs;       // what it works on: matter, life; which part of its leaves is gold; the row of its chances
            float4 _FaShow;     // how much of it is there, how bright, today's edge, how far one looks ahead (0 to 1)
            float4 _FaFall;     // how low the ground is, how far from the stem the fallen lie; which way it is turned (cosine, sine)
            float4 _FaGone;     // of the leaves that are lost in ten years the part that has let go: now, half a second ago, one, one and a half
            float4 _FaDust;     // grains for each leaf of today, for each that may still come; how much of the field is there
            float4 _FaOne;      // one single future: how large it is, how much of its gold is left, seconds since it ended (less than 0: it has not), how much of it one sees (0: this is the field)

            // of a single future that ends (ChainFatePlay): so long its leaves let go one after another, so long each falls; in the field a leaf falls for one and a half seconds
            #define FA_LETS_GO 1.8
            #define FA_FALLS 1.4

            struct Attributes
            {
                float4 at : POSITION;       // where it is, within 1 of the middle for a leaf of today; which leaf, counted in the leaves of today
                float4 way : NORMAL;        // where it looks; how much of the sky it sees
                float4 of : TEXCOORD0;      // which corner, and what (0 plate, 1 grain, 2 rim, 3 lost); place in the mosaic, or of a grain on its plate (of the rim: which grain, and how far the next one is); chance
                float4 rank : TEXCOORD1;    // how high it hangs among all; its place among the gold ones; the chance of its leaf; the lamp, or how sure it must be to be there
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // along, across; how whole it is; pixels along half of it (0: a grain)
                nointerpolation half4 colour : TEXCOORD1;   // and how the light falls on its two halves
                nointerpolation half4 shine : TEXCOORD2;    // gold: how much it shines, and where the light lies on it; chance; how solid it is as a whole
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Its place among its own kind. x: its place among all leaves of today (up to 1), or how many times as many there would have to be for it to come.
            float Placed(float x, bool gold)
            {
                float share = _FaIs.z;
                return x > 1 ? x : gold ? x / max(share, 1e-3) : (x - share) / max(1 - share, 1e-3);
            }

            // how sure a leaf is in the year one looks at; today all that are there are sure, and no others are there
            float Sure(float x, bool gold)
            {
                float today = x <= 1 ? 1 : 0;
                return _FaShow.w <= 0 ? today : lerp(today, ChainKind((int)(_FaIs.w + 0.5), Placed(x, gold), gold, _FaIs.z), smoothstep(0, 0.04, _FaShow.w));
            }

            // whether a leaf is there in the one future that is played
            float There(float x, bool gold)
            {
                float kept = max(_FaOne.y, 0.05), left = lerp(1, kept, _FaIs.z);
                return saturate((_FaOne.x - Placed(x, gold) * (gold ? left / kept : left)) * max(_FaCrown.w * 0.16, 6) + 0.5);
            }

            // the part of a leaf of this chance that still sits there whole; the rest of what is sure is dust
            float Whole(float sure) { return sure * smoothstep(0.20, 0.90, sure); }

            // from the crown, however it is turned, to the stage, where the lamp is
            float3 Turned(float3 v) { return float3(_FaFall.z * v.x + _FaFall.w * v.z, v.y, _FaFall.z * v.z - _FaFall.w * v.x); }

            // how far a leaf that is lost has fallen, 0 to 1, by the part of them that had let go in the last moments
            float Fallen(float its)
            {
                float4 g = _FaGone;
                if (its > g.x) return 0;
                return saturate((its > g.y ? (g.x - its) / max(g.x - g.y, 1e-5) : its > g.z ? 1 + (g.y - its) / max(g.y - g.z, 1e-5) : its > g.w ? 2 + (g.z - its) / max(g.z - g.w, 1e-5) : 3) / 3);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                bool one = _FaOne.w > 0;
                int code = (int)(v.of.x + 0.5), what = code >> 2, corner = code & 3;
                if (_FaShow.x <= 0 || one && (what == 1 || what > 2)) return o;
                float leaf = _FaCrown.z, chance = v.rank.z, scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), px;
                float3 room = float3(_FaCrown.x, _FaCrown.y, _FaCrown.x) * _FaShow.x, luck = ChLuck(chance), way = normalize(v.way.xyz), c = v.at.xyz * room;
                float3 works = float3(_FaIs.xy, max(0, 1 - _FaIs.x - _FaIs.y));
                bool gold = v.rank.y < _FaIs.z;
                float x = v.at.w, sure = one ? There(x, gold) : Sure(x, gold) * _FaDust.z, own = frac(chance * 13.7);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c), col = ChLeafTier(ChWhich(works, min(saturate(v.rank.x / max(1 - _FaIs.z, 1e-3)), 0.9999)));
                ChainClip(c, px);

                if (what == 1 || what == 2)
                {
                    float there, size, strength;
                    if (what == 2)
                    {
                        // an edge: grains as far apart as the eye still tells them from a line, before all that is loose; today's is pale, that of a single future has its own colour
                        float grown = one ? sqrt(max(_FaOne.x, 0)) : 1, dense = v.of.z * room.x * grown * px / ((one ? 6.0 : 5.0) * scale);
                        c *= grown;
                        eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c);
                        there = dense < 1 && floor((v.of.y + 1) * dense) <= floor(v.of.y * dense) ? 0 : one ? _FaOne.w * saturate(1 - _FaOne.z) : _FaShow.z;
                        c += eye * (one ? 1.4 : 1.2) * room.x;
                        ChainClip(c, px);
                        size = (one ? 1.5 : 1.2) * scale / px;
                        strength = (one ? 2.2 : 1.25) * (0.8 + 0.2 * ChSway(luck.y, floor(3 + 6 * luck.x)));
                        col = one ? col : float3(0.80, 0.86, 1.0);
                    }
                    else
                    {
                        // Dust: a little larger where the leaf was large, never a dot. So many grains of a leaf are there that they cover the part of it that is dust.
                        float3 its = ChLuck(v.of.w), look, a, b;
                        ChBlade(way, eye, luck, 0, a, b, look);
                        float across = leaf * px / scale, mean = clamp(0.105 * across, 1.05, 1.55), covers = (x > 1 ? _FaDust.y : _FaDust.x) * 3.14 * mean * mean / max(2.75 * across * across, 1);
                        float much = 1.35 * (sure - Whole(sure)) / max(covers, 1e-3), t = ChBeat(v.of.w), far = pow(saturate(1 - sure), 1.3);
                        there = smoothstep(0, 0.05, much - v.rank.w) * smoothstep(0, 0.20, t) * (1 - smoothstep(0.70, 1, t));
                        // outward, to and fro, the further the less sure its leaf is; then it goes out and starts anew
                        float3 swirl = its.zxy * 2 - 1 + 0.45 * sin(its.yzx * 6.2831853 + _ChShow.w * floor(its * 7 + 5) * 6.2831853 / 64);
                        c += (x > 1 ? 0 : (a * v.of.y + b * v.of.z) * leaf * 1.62) + far * leaf * (normalize(way + v.at.xyz) * (1.0 + 3.4 * its.y) * (0.2 + 0.8 * t) + 1.5 * swirl);
                        size = clamp(leaf * lerp(0.06, 0.14, its.x), lerp(0.80, 1.20, its.x) * scale / px, lerp(1.0, 2.0, its.x * its.x) * scale / px);
                        strength = (0.50 + 0.75 * its.z) * (0.80 + 0.20 * ChSway(its.y, floor(3 + 7 * its.x))) * clamp(much, 1, 1.5);
                        col = gold ? CH_LEAF_GOLD : col;
                    }

                    if (there <= 0.02) return o;
                    o.positionCS = TransformObjectToHClip(c);
                    o.colour = half4(ChInk(col * ChShown(strength * _FaShow.y * 1.35)), 0);
                    float2 at = corner == 0 ? float2(0, 2) : float2(corner == 1 ? -1.7321 : 1.7321, -1);
                    o.at = float4(at, 1, 0);
                    o.shine.w = 1;
                    o.positionCS.xy += at * size * sqrt(there) * px * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * o.positionCS.w;
                    return o;
                }

                // how far one that is lost has sunk: one after the other they let go, and then each sinks by the clock and goes out
                float down = what == 3 ? Fallen(v.of.w) : one && _FaOne.z > 0 ? saturate((_FaOne.z - FA_LETS_GO * frac(chance * 29.3)) / FA_FALLS) : 0;
                float whole = what == 3 ? (down > 0 ? 1 - smoothstep(0.5, 1, down) : 0) : one ? sure : Whole(sure), solid = one ? lerp(0.62, 0.95, down) * _FaOne.w : 1;
                if (whole <= 0.02) return o;
                if (one) c += eye * 1.3 * room.x * (1 - down);

                // its three corners on the shell, drawn in a little toward its middle
                float many = max(_FaCrown.w, 1), spread = CH_DISH_REACH * sqrt(many), angle = 1.5707963 + 2.0943951 * corner, si, co;
                float up = frac(v.of.z / 0.8660254 + 0.1) < 0.25 ? 1 : -1;
                sincos(angle, si, co);
                float2 cell = v.of.yz, at = float2(co, si), disc = cell / spread, p = (cell + 0.57735 * 0.86 * up * at) / spread;
                float3 d = (ChDish(p) - ChDish(disc)) * room * (what == 3 ? 1 : lerp(0.7, 1, whole));
                if (down > 0)
                {
                    float3 axis = normalize(float3(luck.y - 0.5, 0.4 * (luck.x - 0.5), luck.z - 0.5) + float3(1e-3, 0, 0));
                    float turn = (1.0 + 2.2 * luck.x) * sqrt(down), ts, tc;
                    sincos(turn, ts, tc);
                    d = d * tc + cross(axis, d) * ts + axis * dot(axis, d) * (1 - tc);
                    float deep = room.y * (0.8 + 0.9 * luck.y) + 2 * leaf;
                    c += float3(0.2 * (luck.x - 0.5) * room.x, -deep * down * down, 0.15 * (luck.z - 0.5) * room.x);
                }
                else if (what == 0) c += pow(saturate(1 - whole), 1.5) * leaf * 0.5 * (normalize(way + v.at.xyz) + luck.zxy * 2 - 1);

                o.positionCS = TransformObjectToHClip(c + d);
                o.at = float4(at, whole, max(length(d) * px / scale, 1));

                float wind = ChWind(c), sway = ChSway(luck.x, floor(4 + 5 * luck.y)) * wind;
                float3 face = normalize(way + 0.55 * (luck - 0.5));
                float day = ChLight(Turned(face), float2(v.way.w, v.rank.w), 0.2) * (0.70 + 0.60 * own);
                float strength = day * (0.95 + 0.45 * _FaShow.y) * 1.25;
                if (gold)
                {
                    float lit = saturate(1.15 * day), dull = 0.22 + 0.78 * own, beat = frac(luck.x + _ChShow.w * floor(3 + 5 * luck.y) / 64);
                    float glint = 0.9 * luck.z * luck.z * luck.z * lit + 1.2 * exp(-pow((beat - 0.5) * 26, 2)) * own, full = dull * (0.30 + 0.70 * lit);
                    col = lerp(lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, saturate(1.5 * full)), CH_LEAF_GLINT, saturate(0.75 * glint));
                    strength = 0.16 + 1.50 * full + 1.3 * glint;
                    o.shine.xy = half2(1 - smoothstep(0, 0.4, down), 1.3 * (luck.y - 0.5) + 0.9 * sway);
                }

                strength *= 1 - 0.35 * down;
                o.colour.rgb = ChInk(col * ChShown(strength * _FaShow.y)) + 0.0016;
                o.colour.a = 0;
                o.shine.zw = half2(chance, solid);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.at.w < -0.5) return half4(i.colour.rgb, 1);
                if (i.at.w <= 0)
                {
                    float r = length(i.at.xy), a = saturate((1 - r) / max(fwidth(r), 1e-4) + 0.25);
                    clip(a - 0.1);
                    return half4(i.colour.rgb * lerp(1.2, 0.55, r * r), a);
                }

                // a triangle: how far within its sides a place is, its corners 1 from the middle
                float u = i.at.x, v = i.at.y, d = 0.5 - max(-v, max(dot(i.at.xy, float2(0.8660254, 0.5)), dot(i.at.xy, float2(-0.8660254, 0.5)))), a = 1;
                if (i.at.z < 0.985)
                {
                    // it crumbles: a mosaic of grains, of which so many are there; each for that part of its time
                    float cells = max(i.at.w / 2.3, 3), edge = saturate(1 - 2 * d);
                    float2 g = float2(u, v) * cells, cell = floor(g), to = g - cell - 0.5;
                    float its = ChHash(cell + i.shine.z * 97), left = i.at.z * (1.06 - 0.16 * edge * edge), t = frac(its + _ChShow.w * floor(180 + 90 * ChHash(cell.yx + 3.1)) / 4096);
                    float r = length(to + 0.24 * (float2(its, ChHash(cell + 7.7)) - 0.5) * (1 - left)), grain = saturate((lerp(0.46, 0.86, left * left) - r) * max(i.at.w / cells, 1) + 0.5);
                    a = min(a, grain) * step(t, left);
                }

                a *= i.shine.w;
                clip(a - 0.04);
                // one flat face in one tone; only its sides are lit
                float rim = exp(-max(0, d) / max(fwidth(d), 1e-4) * 0.8), tone = 0.82 + 0.6 * rim;
                float across = (0.75 * u + 1.7 * v - i.shine.y) * 3.6;
                tone = lerp(tone, tone * 0.72 + 0.85 * exp(-across * across), i.shine.x);
                return half4(i.colour.rgb * tone, a);
            }
            ENDHLSL
        }
    }
}
