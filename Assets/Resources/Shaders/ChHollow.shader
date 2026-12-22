// What lies within a lobe of leaves: the shade between them, in the deep colour of the leaves in front of it, so that one does not look
// through a crown into the dark. It goes with the leaves, as they fall and while the year turns. As one comes near and they stand apart
// it is only darkness between them, and in a small crown, which would show it for a thing of its own, nothing at all. It is drawn after
// them and after the people, like a veil that gets thinner.
Shader "Why/ChHollow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-70" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChHollow"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite On
            ZTest LEqual
            Cull Back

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
                float3 at : POSITION;       // the middle of the lobe among the leaves of its thing
                float3 way : NORMAL;        // from there to this corner, as a part of how far it reaches
                float4 of : TEXCOORD0;      // node, how far the lobe reaches, how many there are, chance
                float4 seen : TEXCOORD1;    // how much of the sky and of the lamp it sees; the part of all leaves that lie lower, that lie nearer to where the wood comes in
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 way : TEXCOORD0;                     // from the middle of the lobe, in leaves; and the part that lies lower
                half4 light : TEXCOORD1;                    // how bright; how solid; more than 0 where the leaves are gold; how much it turns to us
                nointerpolation half3 works : TEXCOORD2;
                nointerpolation half3 stand : TEXCOORD3;    // chance, how much it has stepped back, how near one is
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
                ChNode n = ChainNode(i);
                float leaf = ChainGrain(i).x, folk = n.people / CH_EACH;
                // a crowd of people that has no leaves: its lights lie over a faint body
                bool crowd = leaves.x < 0.01;
                if ((crowd ? folk < 4 : leaves.x < 3) || _ChShow.x <= 0) return o;
                float4 count = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0), fill = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FILL), 0);
                if (crowd) count.z = 6;
                float left = smoothstep(0.15, 0.85, fill.x), grown = ChGrown(n.level);
                float3 room = crowd ? ChCrowd(n, leaf, false) : float3(n.reach, n.tall, n.reach), c = n.at + v.at * room;
                float px;
                ChainClip(c, px);
                float solid = left * grown * smoothstep(3, 6, count.z) * smoothstep(0.30, 0.95, ChainSure(i, v.seen.w, leaves)), many = crowd ? 8 * folk : leaves.x, small = 1 - smoothstep(150, 500, many), seen = leaf * px;
                float whole = lerp(lerp(1, 0.36, smoothstep(6, 14, seen)) * (1 - smoothstep(34, 62, seen)), 1 - smoothstep(2.6, 6.0, seen), small), deep = lerp(1, crowd ? 0.62 : 0.34, smoothstep(2.5, 8, seen));
                // it hides what is behind it: so little of it that one sees through is nothing
                if (solid * whole <= 0.10 || room.x <= 1e-4) return o;
                float3 out_ = v.way * v.of.y * (crowd ? 1.08 : lerp(0.66, 0.84, smoothstep(60, 700, many))) * solid, at = c + out_ * room, eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - at);
                // the way its outside looks there
                float3 looks = normalize(v.way / max(room * float3(CH_LOBE_BROAD * CH_LOBE_BROAD, CH_LOBE_FLAT * CH_LOBE_FLAT, CH_LOBE_BROAD * CH_LOBE_BROAD), 1e-5));
                o.positionCS = TransformObjectToHClip(at);
                o.way = float4(v.way * room * v.of.y / max(leaf, 1e-5), v.seen.z);
                bool root = leaves.w > 0.5;
                float light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y), sun = crowd ? 0 : leaves.z * (root ? 0.45 : 1);
                // where much money comes to few people the light of the leaves fills it
                float day = 0.36 * ChLight(ChFaces(normalize(v.way), v.at + out_), v.seen.xy, v.at.y + out_.y) * (1.30 + 1.9 * sun * sun);
                o.light = half4(day * (root ? 0.8 : 1) * light * lerp(1.7, 1, light) * (crowd ? 1 : _ChCrown.y) * ChAir(o.positionCS.w) * deep, whole * (crowd ? 0.80 : 1), crowd ? -1 : leaves.y - v.seen.w * leaves.x, dot(looks, eye));
                o.works = n.works;
                o.stand = half3(v.of.w, ChHue(light, count.w), crowd ? 0 : smoothstep(4, 10, seen));
                return o;
            }

            // soft spots, as large as leaves
            float Spots(float3 p)
            {
                float3 c = floor(p), f = p - c;
                f = f * f * (3 - 2 * f);
                float4 low = float4(ChHash(c.xy + c.z * 17.3), ChHash(c.xy + float2(1, 0) + c.z * 17.3), ChHash(c.xy + float2(0, 1) + c.z * 17.3), ChHash(c.xy + float2(1, 1) + c.z * 17.3));
                float4 high = float4(ChHash(c.xy + c.z * 17.3 + 17.3), ChHash(c.xy + float2(1, 0) + c.z * 17.3 + 17.3), ChHash(c.xy + float2(0, 1) + c.z * 17.3 + 17.3), ChHash(c.xy + float2(1, 1) + c.z * 17.3 + 17.3));
                float4 at = lerp(low, high, f.z);
                float2 row = lerp(at.xz, at.yw, f.x);
                return lerp(row.x, row.y, f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float spot = Spots(i.way.xyz * 0.75 + 40 + 9 * i.stand.x);
                // soft where it turns from the eye: it has no edge
                float there = saturate(i.light.y * (1.5 - 0.5 * spot)) * smoothstep(0.02, 0.40, i.light.w);
                clip(there - 0.20 * i.light.y);
                float3 c = i.light.z > 0 ? CH_LEAF_AMBER : ChLeafTier(ChWhich(i.works, clamp(i.way.w + 0.30 * (spot - 0.5), 0, 0.9999)));
                c = ChFaded(c, i.stand.y);
                return half4(ChInk(c * ChShown(i.light.x * lerp(0.35 + 1.3 * spot, 0.12 + 3.2 * spot * spot * spot, i.stand.z) * (i.light.z > 0 ? 1.7 : 1))) + 0.0012, there);
            }
            ENDHLSL
        }
    }
}
