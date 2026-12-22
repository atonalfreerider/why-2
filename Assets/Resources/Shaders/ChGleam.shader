// The soft light that stands behind a crown: hardly any behind a farm, a halo behind a firm that earns much with few people, and that is what
// makes the peak the peak. One for each lobe, in the colour of the leaves on top; what is gold adds its own warm light, near by it only.
// It ends before the next crown, and lies behind the leaves it belongs to, but at the peak over them too, for there they are lamps.
Shader "Why/ChGleam"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChGleam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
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
            #include "WhyFate.hlsl"

            #define CH_SOFT 5.0     // how far the light goes, in steps in each of which it falls to half

            struct Attributes
            {
                float3 at : POSITION;       // the middle of the lobe among the leaves of its thing
                float4 of : TEXCOORD0;      // node, how far the lobe reaches, which corner, how many lobes there are
                float4 rank : TEXCOORD1;    // how high its leaves lie among all, how near to where the wood comes in, which part of all they are, chance
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // 1 at the edge of the light; where the lobe ends, across and up
                nointerpolation half3 colour : TEXCOORD1;
                nointerpolation half4 gold : TEXCOORD2;     // and how much of the light lies over the leaves themselves
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.of.x + 0.5);
                float4 leaves = ChainLeaves(i);
                if (leaves.x < 0.5 || _ChShow.x <= 0) return o;
                ChNode n = ChainNode(i);
                bool root = leaves.w > 0.5;
                float light = ChStands(n.glow) * ChGrown(n.level) * saturate(leaves.x / 5) * ChainSure(i, 2), sun = leaves.z * (root ? 0.45 : 1), leaf = ChainGrain(i).x;
                // as much of it as there are leaves on the twigs; where the people stand in front it steps back with them
                light *= LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FILL), 0).x * (1 - 0.8 * _ChCrown.w);
                float3 room = float3(n.reach, n.tall, n.reach), c = n.at + v.at * room, eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c);
                float px;
                ChainClip(c, px);
                // faint in the colour of the lobe; strong in the one colour of the crown, that of its top where it is rich, so that no two of them mix to white
                float rich = saturate(leaves.y / max(leaves.x, 1e-3)), full = sun * sun * sun;
                int most = n.works.z >= max(n.works.x, n.works.y) || rich > 0.3 && n.works.z > 0.1 ? 2 : n.works.x >= n.works.y ? 0 : 1;
                bool gold = v.rank.y * leaves.x < leaves.y;
                float peak = ChPeak(sun, most);
                // every leaf adds its own: a crown of five shines less than one of three hundred, but at the peak a few are enough
                float all = max(leaves.x, lerp(1, 60, peak)), far = sqrt(all) + 5.5, strong = 2.3 * all * min(1, pow(160 / all, 0.6)) / (far * far) * lerp(1, lerp(0.10, 0.06, peak), smoothstep(2, 8, leaf * px));
                float each = light * ChHaze(TransformObjectToHClip(c).w) / pow(max(v.of.w, 1), 0.45);
                // the light of the top above, that of gold below, where its leaves are
                float top = lerp(1, saturate(0.35 + 1.3 * v.rank.x), rich);
                float3 col = (gold ? CH_GLEAM_GOLD * 0.03 : ChLeafTier(ChWhich(n.works, min(v.rank.x, 0.9999))) * 0.055) * _ChCrown.y;
                col += ChLeafLit(most) * _ChCrown.y * _ChCrown.y * (strong * lerp(0.34 * full, lerp(1.70, 0.46 * full, saturate(3 * rich)), peak) * (1 - 0.6 * rich) * top);
                float3 warm = CH_GLEAM_GOLD * _ChCrown.z * (strong * full * 0.42 * rich * (2 - top));
                // the pads are cut bodies now: only a breath of this light is left round them, or they would be haze
                col *= each * 0.42;
                warm *= each * 0.55;
                if (max(max(col.r, warm.r), max(col.g, col.b)) < 0.003 || n.reach <= 1e-4) return o;
                float3 right = normalize(cross(float3(0, 1, 0), -eye)), up = cross(-eye, right);
                // a handful of leaves that is not the peak has no lamp of its own, and nobody shines onto the next
                float gap = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HEAP), 0).w, soft = lerp(2.9, 4.0, peak * saturate(1 - 3 * rich)) * leaf * CH_SOFT;
                soft = min(soft, max(2.5 * leaf, lerp(0.55, 1, peak) * gap));
                soft = min(soft, lerp(0.7 * n.reach + leaf, soft, saturate(max(peak, (leaves.x - 6) / 24))));
                float wide = v.of.y * n.reach * 0.93, high = v.of.y * lerp(n.tall * CH_LOBE_FLAT, n.reach, abs(eye.y)) * 0.88;
                float2 corner = v.of.z < 0.5 ? float2(0, 2) : v.of.z < 1.5 ? float2(-1.7321, -1) : float2(1.7321, -1);
                // behind the whole crown: its leaves stand clear before it; but where they are lamps themselves the light lies over them too
                bool over = peak > 0.5 && rich < 0.25;
                o.positionCS = TransformObjectToHClip(c + eye * (over ? 1.1 : -0.9) * n.reach + right * corner.x * (wide + soft) + up * corner.y * (high + soft));
                o.at = float4(corner, wide / (wide + soft), high / (high + soft));
                o.colour = col;
                o.gold = half4(warm, over ? 0.22 : 1);
                return o;
            }

            // no kink where it begins: one would see the lobe as a disc
            float Falls(float far) { return exp(-far * far / (0.45 + far)); }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.at.xy);
                clip(1 - r);
                // from the edge of the lobe outwards, softly at first, then less and less; that of gold ends sooner
                float2 to = i.at.xy / max(r, 1e-4);
                float edge = 0.72 * dot(to * to, i.at.zw), far = CH_SOFT * saturate((r - edge) / (1 - edge));
                float3 c = (i.colour * (Falls(far) - Falls(CH_SOFT)) + i.gold.rgb * (Falls(2 * far) - Falls(2 * CH_SOFT))) * lerp(i.gold.a, 1, smoothstep(0.4, 1.2, r / edge));
                // a little chance keeps so soft a light from showing steps
                return half4(max(0, c + (ChHash(i.positionCS.xy) - 0.5) * 0.004 * saturate(20 * max(c.r, max(c.g, c.b)))), 0);
            }
            ENDHLSL
        }
    }
}
