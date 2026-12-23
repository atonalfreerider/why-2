// The leaves of the tree: one for each billion dollars a year that stays with a thing, in the colour of what it works on, gold for
// what is more than an ordinary business earns. How bright: the money for each person at work there. A leaf is a shard: a rhombus
// folded along its middle, two flat faces of unlike tone, so that a pad glitters as one goes round it; from afar it is a small cut
// grain of the same shape, and there is no step between the two. When something stops, where a leaf is follows from the month
// alone: on its twig, on its way down, or on the ground.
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
            AlphaToMask On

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

            struct Attributes
            {
                float4 at : POSITION;       // where it is among the leaves of its thing, within 1 of their middle
                float4 way : NORMAL;        // where it looks; how much of the sky it sees
                float2 of : TEXCOORD0;      // node and which corner; how many leaves come before it
                float4 rank : TEXCOORD1;    // the part of all leaves that lie lower, that lie nearer to where the wood comes in; chance; the lamp
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // on the leaf: along, across; how much it is a blade; pixels along half of it
                nointerpolation half4 colour : TEXCOORD1;   // and how the light falls on its two halves
                nointerpolation half2 shine : TEXCOORD2;    // gold: how much it shines (below 0: it is none), and where the light lies on it
                nointerpolation half2 fold : TEXCOORD3;     // how bright its two halves are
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
                float chance = v.rank.z, leaf = ChainGrain(i).x;
                float3 luck = ChLuck(chance), way = normalize(v.way.xyz);
                bool root = leaves.w > 0.5, gold = v.rank.y * max(leaves.x, 1e-3) < leaves.y;
                ChFate f = ChFateOf(i, n, v.of.y, v.at, way, chance, luck, leaf, root);
                ChAhead(f, i, v.rank.y, leaves, v.way.xyz, luck, chance, n);
                f.whole *= ChGrown(n.level);
                if (f.whole <= 0) return o;

                ShLeaves(i, v.way.xyz, chance, luck, leaf, root, f.at, f.whole, f.loose, f.fresh);

                // a leaf right before the eye would hide the crown
                f.whole *= smoothstep(5, 18, length(TransformWorldToObject(_WorldSpaceCameraPos) - f.at) / leaf);
                if (f.whole <= 0) return o;
                float size = leaf * 1.02 * sqrt(f.whole * _ChCrown.x), px;
                float3 c = f.at;
                ChainClip(c, px);
                float down = saturate(f.loose * 1.02 - 0.02), air = f.loose > 0 ? 1 - smoothstep(0.92, 1, down) : 0;
                // in the air one sees that it is a leaf, from however far; on its way into the wood too
                float away = f.back > 0 ? sin(3.14159265 * min(f.back, 0.9)) : 0;
                size *= 1 + 0.45 * max(air, away) * smoothstep(6, 2, size * px);
                float near = max(smoothstep(1.2, 3.6, size * px), smoothstep(0, 0.06, down) * (f.loose > 0 ? 1 : 0)), grains = 1 - smoothstep(2, 4, size * px);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c);

                // the leaf: a grain that faces us, or a blade that looks out of its lobe
                float wind = ChWind(c), turn = ChSway(luck.x, floor(4 + 5 * luck.y)) * wind;
                float3 look, a, b;
                ChBlade(way, eye, luck, turn, a, b, look);
                float tumble = 1;
                if (f.loose > 0)
                {
                    float spin = 6.2832 * ((1.5 + 2.5 * luck.y) * down + luck.x) + air * 0.8 * ChSway(luck.z, 9), s, k, flatly = smoothstep(0.82, 1, down);
                    sincos(spin, s, k);
                    float3 side = b;
                    b = side * k + look * s;
                    look = look * k - side * s;
                    tumble = lerp(1, 0.45 + 0.9 * abs(k), air);
                    // it comes to lie on what lies there
                    look = normalize(lerp(look, normalize(f.bed) + 0.85 * (luck.zxy - 0.5), flatly));
                    a = normalize(a - look * dot(a, look));
                    b = cross(look, a);
                }

                float3 flatA = normalize(a - eye * dot(a, eye)), flatB = cross(eye, flatA);
                float grain = max(size * 1.20, 1.05 / px * min(1, f.whole * 2)), blade = size * 1.62;
                // a leaf that falls with a year is drawn out along its way, as the eye sees what moves: each tilted its own way
                float dropping = f.loose > 0 ? f.year * (1 - smoothstep(0.82, 1, down)) * smoothstep(0, 0.1, down) : 0;
                if (dropping > 0)
                {
                    float3 fall = float3(1.7 * (luck.x - 0.5), -1, 0);
                    fall = normalize(fall - eye * dot(fall, eye));
                    float wide = blade * lerp(1, 0.55 + 0.25 * tumble, dropping);
                    a = normalize(lerp(a, fall, dropping));
                    b = normalize(cross(eye, a)) * (wide / blade);
                    blade *= 1 + 1.1 * dropping * (0.4 + 1.2 * luck.z);
                }

                float2 at = corner == 0 ? lerp(float2(2, 0), float2(2.1, 0), near) : lerp(float2(-1, 1.7321), float2(-1.05, 0.76), near) * float2(1, corner == 1 ? 1 : -1);
                float3 along = lerp(flatA * grain * 1.20, a * blade, near), across = lerp(flatB * grain * 0.86, b * (dropping > 0 ? size * 1.62 : blade), near);
                if (f.loose <= 0) c += (a * turn + b * ChSway(luck.z, floor(3 + 4 * luck.x)) * wind) * size * 0.55;
                o.positionCS = TransformObjectToHClip(c + along * at.x + across * at.y);
                o.at = float4(at, near, blade * px);

                float sun = leaves.z * (root ? 0.45 : 1), own = frac(chance * 13.7), light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y);
                float day = ChLight(ChFaces(way, v.at.xyz), float2(v.way.w, v.rank.w), v.at.y), mine = lerp(0.68 + 0.64 * own, 0.78 + 0.44 * own, grains);
                // where the lamp strikes a leaf it flickers as it turns; what is its own comes after the light, so that the brightest crowns keep their leaves apart
                mine *= 1 + 0.5 * turn * day * light;
                int tier = ChWhich(n.works, min(v.rank.x, 0.9999));
                // at the peak a leaf of the mind is a small lamp itself: its shade is half as deep
                float peak = ChPeak(sun, tier), tone = ChTone(day, sun);
                float strength = lerp(tone, 1.15, 0.55 * peak * grains) * mine * (root ? 0.85 : 1) * lerp(1, 0.90, near) * lerp(1, 0.92, grains) * _ChCrown.y;
                float3 col = lerp(ChLeafTier(tier), ChLeafLit(tier), saturate(sun * sun * 1.2 * day + f.fresh + peak));
                o.shine.x = -1;
                if (gold)
                {
                    // gold: deep in the shade, warm in the light, a few leaves that catch the lamp, and now and then one that flashes
                    float lit = saturate(1.15 * day * mine), dull = 0.22 + 0.78 * own, beat = frac(luck.x + _ChShow.w * floor(3 + 5 * luck.y) / 64);
                    float glint = (0.9 * luck.z * luck.z * luck.z * lit + 1.2 * exp(-pow((beat - 0.5) * 26, 2)) * own) * light, full = dull * (0.30 + 0.70 * lit);
                    col = lerp(lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, saturate(1.5 * full)), CH_LEAF_GLINT, saturate(0.75 * glint));
                    strength = ChShown(0.16 + 1.50 * full + 1.3 * glint) * _ChCrown.z;
                    o.shine = half2(1 - smoothstep(0, 0.4, down), 1.3 * (luck.y - 0.5) + 0.9 * turn);
                }

                // the ring over the tree shines on them: each in its own colour, and a warm glint on those that look up to it
                float falls = HaFalls(c, normalize(way + 0.5 * (luck - 0.5)));
                strength *= (gold ? HaGolden() : 1) * (1 + 1.5 * falls);
                col = lerp(col, HA_FLAME, saturate((0.05 + 0.5 * luck.y * luck.y * luck.y) * falls * 0.30));
                strength *= 1 + 1.2 * f.fresh;
                float reached = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0).w;
                if (f.loose > 0)
                {
                    // on its way down it still has its colour; on the ground it is pale, and lit as the heap is
                    float lies = smoothstep(0.90, 1, down);
                    light = lerp(1, reached, _ChLeaf.y);
                    // what fell with a year lies there only a moment, and keeps enough of its light to be seen
                    strength = lerp(0.56 * tumble + 0.10 * f.year, (0.20 + 0.20 * own) * (0.55 + 0.75 * saturate(dot(normalize(f.bed), CH_LAMP))) * (1 + 0.8 * f.year), lies) * (root ? 0.5 : 1) * lerp(0.35, 1, _ChCrown.y);
                    col = lerp(col, dot(col, float3(0.30, 0.45, 0.25)) * float3(1.0, 0.86, 0.72) * 1.2, (0.50 - 0.30 * f.year) * lies);
                }

                // back in the wood it takes the wood's steel grey and goes out
                col = lerp(col, dot(col, float3(0.30, 0.45, 0.25)) * float3(0.85, 0.95, 1.2), 0.75 * smoothstep(0.55, 1, f.back));
                strength *= 1 - 0.75 * smoothstep(0.45, 1, f.back);

                col = ChFaded(col, ChHue(light, reached));
                o.colour.rgb = ChInk(col * ChKept(strength * light * ChAir(o.positionCS.w))) + 0.0016;
                o.colour.a = 1;
                // its two halves turn from each other; the one that looks more to the light is the brighter
                float3 front = dot(look, eye) < 0 ? -look : look, na = TransformObjectToWorldNormal(normalize(front + 0.85 * b)), nb = TransformObjectToWorldNormal(normalize(front - 0.85 * b));
                float ta = dot(na, normalize(WHY_FACET_LAMP)), tb = dot(nb, normalize(WHY_FACET_LAMP)), parts = clamp(3 * (ta - tb), -1, 1), both = saturate(0.5 * (ta + tb));
                parts = (parts < 0 ? -1 : 1) * max(abs(parts), 0.55);
                o.fold = half2(1 + 0.42 * parts, 1 - 0.42 * parts) * (0.72 + 0.62 * both);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float u = i.at.x, v = i.at.y, near = i.at.z;
                // a rhombus, widest a little behind its middle; from afar a shorter one that fills as much as a grain did
                float w = 0.56 * (u < -0.12 ? (u + 1) / 0.88 : (1 - u) / 1.12), blade = min(w - abs(v), 1 - abs(u)), grain = 1.12 - 0.80 * abs(u) - abs(v);
                float d = lerp(grain, blade, near), a = saturate(d / max(fwidth(d), 1e-4) + 0.5);
                clip(a - 0.02);
                // two flat halves; near by a fine light along the fold and along the outline, where it turns
                float half_ = v > 0 ? i.fold.x : i.fold.y, rib = exp(-v * v / 0.0008), rim = 1 - saturate(blade / max(1.3 * fwidth(blade), 1e-4)), tone;
                if (i.shine.x < 0) tone = half_ * (0.86 + 0.20 * rib) + 0.28 * rim * smoothstep(7, 14, i.at.w);
                else
                {
                    // light lies across a leaf of gold as on metal
                    float across = (0.75 * u + 1.7 * v - i.shine.y) * 3.6;
                    tone = half_ * (0.90 + 0.25 * rib);
                    tone = lerp(tone, tone * 0.72 + 0.85 * exp(-across * across), i.shine.x);
                }

                return half4(i.colour.rgb * lerp(0.93 * half_, tone, near), a);
            }
            ENDHLSL
        }
    }
}
