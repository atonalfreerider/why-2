// The plates of the crowns: one for each billion dollars a year that stays with a thing. A plate is a flat triangle, laid edge to edge
// with its neighbours into one thin shell (ChainPad.cs): knowledge in the middle, life round it, matter at the rim, in their true shares;
// gold innermost, for what is more than an ordinary business earns. How bright: the money for each person at work there. Each has one
// colour, its tone by how it faces the lamp and a chance of its own, so that a crown glitters as one goes round it, and a slow ripple of
// light runs out from where the branch holds it. When something stops, where a plate is follows from the month alone.
Shader "Why/ChLeaf"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLeaf"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"
            #include "ChShift.hlsl"
            #include "WhyFate.hlsl"
            #include "WhyRing.hlsl"

            // on the stage of one moat (ChainMoatCrown): 1, and how far the shell is lifted off the end of its stem, in heights of the crown
            float _ChStage, _ChLift;

            struct Attributes
            {
                float3 at : POSITION;       // its place in the flat mosaic, in sides of a plate; chance
                float2 of : TEXCOORD0;      // node and which corner; how many plates come before it, from the middle
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 bary : TEXCOORD0;
                nointerpolation half4 colour : TEXCOORD1;   // and how bright its edges are beside its face
                nointerpolation half3 shine : TEXCOORD2;    // gold: how much light lies across it, and where; how much the seams are lit
                float3 big : TEXCOORD3;                     // where it is in its large face
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ChShow.x <= 0) return o;
                int code = (int)(v.of.x + 0.5), i = code >> 2, corner = code & 3;
                float4 leaves = ChainLeaves(i);
                ChNode n = ChainNode(i);
                float chance = v.at.z, leaf = ChainGrain(i).x;
                float3 luck = ChLuck(chance);
                bool root = leaves.w > 0.5;
                ChFate f = ChFateOf(i, n, v.of.y, v.at.xy, chance, luck, root);

                // the way the shell looks there, and on which of its large faces that is
                float3 facet;
                float2 slope;
                float fold = ChFold(f.disc, facet, slope), flat = 0.75 * _ChStage;
                // there the crown is one bowl of plates over its limbs: lifted, so that they are seen, and hardly folded
                slope *= 1 - flat;
                f.at.y += (_ChLift - flat * fold) * f.room.y;
                float hx = (2 * CH_DISH_HOLLOW * f.disc.x + slope.x) * f.room.y, hz = (CH_DISH_TIP + 2 * CH_DISH_HOLLOW * f.disc.y + slope.y) * f.room.y;
                float3 way = normalize(float3(-CH_DISH_DEEP * hx, CH_DISH_DEEP * f.room.x, -hz) + float3(0, 1e-6, 0));
                bool gold = f.rank * max(leaves.x, 1e-3) < leaves.y;
                ChAhead(f, i, f.rank, leaves, way, luck, chance, n);
                f.whole *= ChGrown(n.level);
                if (f.whole <= 0) return o;

                ShLeaves(i, way, chance, luck, leaf, root, f.at, f.whole, f.loose, f.fresh);

                // a plate right before the eye would hide the crown
                f.whole *= smoothstep(5, 18, length(TransformWorldToObject(_WorldSpaceCameraPos) - f.at) / leaf);
                if (f.whole <= 0) return o;

                // its three corners on the shell, drawn in a little toward its middle, so that there is a gap between it and the next
                float px, side = f.room.x / (CH_DISH_REACH * sqrt(f.many));
                ChainClip(f.at, px);
                // from where one tells the plates apart; farther off they close into one face
                // (on the stage they stay apart as long as a gap can be seen at all)
                float apart = lerp(smoothstep(5, 15, side * px), smoothstep(2.5, 6, side * px), _ChStage), gap = lerp(1, 0.86, apart);
                // under the plates there are limbs now: a gap that is finer than a pixel or two would let them through
                gap = lerp(gap, lerp(1, 0.86, smoothstep(5, 11, side * px)), _ChStage);
                float up = frac(v.at.y / 0.8660254 + 0.1) < 0.25 ? 1 : -1, angle = 1.5707963 + 2.0943951 * corner, s_, c_;
                sincos(angle, s_, c_);
                float2 p = (v.at.xy + 0.57735 * gap * up * float2(c_, s_)) / (CH_DISH_REACH * sqrt(f.many));
                float3 d = (ChDish(p) - ChDish(f.disc)) * f.room;
                float3 face_;
                float2 slope_;
                d.y -= flat * (ChFold(p, face_, slope_) - fold) * f.room.y;
                d *= min(sqrt(f.whole), 1.2);
                float down = saturate(f.loose), away = max(down, f.back);
                if (away > 0)
                {
                    // loose it tilts, each its own way, and turns as it sinks
                    float3 axis = normalize(float3(luck.y - 0.5, 0.4 * (luck.x - 0.5), luck.z - 0.5) + float3(1e-3, 0, 0));
                    float turn = (1.0 + 2.2 * luck.x) * sqrt(away) * (luck.z < 0.5 ? -1 : 1), si, co;
                    sincos(turn, si, co);
                    d = d * co + cross(axis, d) * si + axis * dot(axis, d) * (1 - co);
                }

                o.positionCS = TransformObjectToHClip(f.at + d);
                o.bary = float3(corner == 0, corner == 1, corner == 2);

                // ---- its one colour
                float g = saturate(leaves.y / max(leaves.x, 1e-3));
                int tier = ChWhich(n.works, min(saturate((1 - f.rank) / max(1 - g, 1e-3)), 0.9999));
                float light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y), sun = leaves.z * (root ? 0.45 : 1), own = frac(chance * 13.7);
                float3 world = TransformObjectToWorld(f.at), eye = normalize(_WorldSpaceCameraPos - world);
                // where this corner lies in the large face of its plate
                float2 in_ = ChSkew(p) - facet.xy;
                o.big = facet.z > 0.5 ? float3(1 - in_.x, 1 - in_.y, in_.x + in_.y - 1) : float3(in_.x, in_.y, 1 - in_.x - in_.y);
                float2 its = facet.xy * float2(17.13, 5.71) + facet.z * 31.7;
                float3 large = float3(ChHash(its + 3.1), ChHash(its + 7.3), ChHash(its + 1.7));
                // from afar each large face has its own tone, near by each plate
                float3 look = normalize(TransformObjectToWorldNormal(way) + lerp(0.12, 0.45, apart) * (luck - 0.5) + lerp(0.40, 0.12, apart) * (large - 0.5));
                if (dot(look, eye) < 0) look = -look;
                float3 lamp = normalize(WHY_FACET_LAMP);
                float key = saturate(dot(look, lamp)), glitter = pow(saturate(dot(reflect(-eye, look), lamp)), 10);
                // a slow ripple runs out from the middle, where the branch holds it
                float wave = frac(_ChShow.w / 8 + n.phase.x * 0.1591549) * 2.2 - 0.6, ripple = exp(-pow((f.rank - wave) / 0.14, 2));
                float peak = ChPeak(sun, tier);
                float strength = (0.17 + 0.62 * key * key) * lerp(1, 0.66 + 0.68 * own, lerp(0.35, 1, apart)) * (0.80 + 0.55 * sun * sun) * (1 + 0.55 * ripple) + 0.45 * glitter * apart + 0.22 * peak;
                strength *= (0.62 + 0.76 * lerp(large.y, 0.5, 0.6 * apart)) * (root ? 0.75 : 1) * _ChCrown.y;
                float3 col = lerp(ChLeafTier(tier), ChLeafLit(tier), saturate(sun * sun * 1.2 * key + f.fresh + peak));
                o.shine = half3(0, 0, 0);
                if (gold)
                {
                    float beat = frac(luck.x + _ChShow.w * floor(3 + 5 * luck.y) / 64), glint = glitter + 1.1 * exp(-pow((beat - 0.5) * 26, 2)) * own;
                    float full = saturate((0.35 + 0.75 * key) * (0.55 + 0.65 * own));
                    col = lerp(lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, saturate(1.3 * full)), CH_LEAF_GLINT, saturate(0.55 * glint));
                    strength = ChShown(0.20 + 1.05 * full + 1.1 * glint + 0.35 * ripple) * _ChCrown.z;
                    o.shine.xy = half2(0.7, 1.3 * (luck.y - 0.5));
                }

                // the ring over the tree shines on them: each in its own colour, and a warm glint on those that look up to it
                float falls = HaFalls(f.at, normalize(way + 0.5 * (luck - 0.5)));
                strength *= (gold ? HaGolden() : 1) * (1 + 0.8 * falls);
                col = lerp(col, HA_FLAME, saturate((0.05 + 0.5 * luck.y * luck.y * luck.y) * falls * 0.25));
                strength *= 1 + 1.2 * f.fresh;
                float reached = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0).w;
                // what has come loose dims as it goes
                strength *= 1 - 0.35 * down;

                // back in the wood it takes the wood's steel grey and goes out
                col = lerp(col, dot(col, float3(0.30, 0.45, 0.25)) * float3(0.85, 0.95, 1.2), 0.75 * smoothstep(0.55, 1, f.back));
                strength *= 1 - 0.75 * smoothstep(0.45, 1, f.back);

                col = ChFaded(col, ChHue(light, reached));
                o.colour.rgb = ChInk(col * ChKept(strength * light * ChAir(o.positionCS.w))) + 0.0016;
                // at the rim the outline of the shell is lit, within it the edges only divide
                o.colour.a = (f.rank > 0.86 ? 0.8 : 0.24) * lerp(0.2, 1, apart);
                // the seams between the large faces, where the shell turns; near by the gaps between the plates say enough
                o.shine.z = f.many > 60 ? 1 - apart : 0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = WhyFacetEdge(i.bary, 1, 1.1, 1);
                float tone = 0.82;
                if (i.shine.x > 0)
                {
                    // light lies across a plate of gold as on metal
                    float across = (i.bary.y - i.bary.z + 0.4 * i.bary.x - i.shine.y) * 3.4;
                    tone = lerp(tone, 0.66 + 0.6 * exp(-across * across), i.shine.x);
                }

                float3 c = i.colour.rgb;
                float near = abs(min(i.big.x, min(i.big.y, i.big.z))), seam = i.shine.z * saturate(1.3 - near / max(fwidth(near), 1e-4));
                return half4(c * tone + (edge * i.colour.a * 0.85 + seam * 0.55) * c + edge * i.colour.a * 0.012, 1);
            }
            ENDHLSL
        }
    }
}
