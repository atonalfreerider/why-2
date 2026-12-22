// The body under the leaves of a thing (ChainHull.cs): a dome of a few large flat faces, each of one tier, quite dark, with its rim and its
// outline lit, on which the shards stand. From far it carries the form of the pad; near by it is the dusk between them. It shrinks as the
// leaves fall and goes with its thing.
Shader "Why/ChHull"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+30" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChHull"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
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
                float3 at : POSITION;       // in the room of the pad, within 1 of its middle
                float3 way : NORMAL;        // where its face looks there
                float4 of : TEXCOORD0;      // node, the part of all faces that lie lower, chance, corner
                float4 side0 : TEXCOORD1;   // for the side opposite each corner: where the face beyond it looks; 1: the rim
                float4 side1 : TEXCOORD2;
                float4 side2 : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 bary : TEXCOORD0;
                nointerpolation float3 turns : TEXCOORD1;
                nointerpolation float4 colour : TEXCOORD2;  // the tier, and how bright
                nointerpolation float2 tone : TEXCOORD3;    // how much it is toward the light; how far off
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.of.x + 0.5), corner = (int)(v.of.w + 0.5);
                o.bary = float3(corner == 0, corner == 1, corner == 2);
                float4 leaves = ChainLeaves(i);
                ChNode n = ChainNode(i);
                if (leaves.x < 3 || _ChShow.x <= 0 || n.reach <= 1e-4) return o;
                float4 count = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_HANG), 0), fill = LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FILL), 0);
                float left = smoothstep(0.10, 0.85, fill.x), solid = left * ChGrown(n.level) * smoothstep(3, 6, count.z) * smoothstep(0.30, 0.95, ChainSure(i, 0.5, leaves));
                if (solid <= 0.05) return o;
                float px;
                ChainClip(n.at, px);
                // from so far that its leaves are only grains, it shows a little more, to carry the form; they still stand on it
                float seen = ChainGrain(i).x * px, far = smoothstep(8, 2.5, seen);
                float3 room = float3(n.reach, n.tall, n.reach), grow = room * lerp(0.35, 1, solid), at = n.at + v.at * grow;
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos) - at;
                float3 look = normalize(v.way / max(room, 1e-5));
                // the outline is where the face beyond a side looks away
                float3 turns = 0;
                float mine = dot(look, eye);
                float3 b0 = normalize(v.side0.xyz / max(room, 1e-5)), b1 = normalize(v.side1.xyz / max(room, 1e-5)), b2 = normalize(v.side2.xyz / max(room, 1e-5));
                turns.x = mine > 0 && dot(b0, eye) <= 0 ? 1 : 0.75 * v.side0.w;
                turns.y = mine > 0 && dot(b1, eye) <= 0 ? 1 : 0.75 * v.side1.w;
                turns.z = mine > 0 && dot(b2, eye) <= 0 ? 1 : 0.75 * v.side2.w;
                o.turns = turns;
                o.positionCS = TransformObjectToHClip(at);
                float3 world = TransformObjectToWorld(at), normal = TransformObjectToWorldNormal(look);
                float light = lerp(1, lerp(0.2, 1, ChStands(n.glow)), _ChLeaf.y);
                float3 tier = ChFaded(ChLeafTier(ChWhich(n.works, v.of.y)), ChHue(light, count.w));
                o.colour = float4(tier, light * _ChCrown.y * ChAir(o.positionCS.w) * (0.62 + 0.76 * v.of.z));
                o.tone = float2(WhyFacetTone(normal, world, _WorldSpaceCameraPos, v.of.z, 1), far);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = WhyFacetEdge(i.bary, i.turns, 0.8, 0.10), tone = i.tone.x, far = i.tone.y;
                // quite dark, so that the shards stand out; from afar brighter, for then it is what carries the form
                float strength = lerp(0.012, 0.065, far) + lerp(0.11, 0.31, far) * tone + edge * lerp(0.42, 0.34, far);
                return half4(ChInk(i.colour.rgb * strength * i.colour.a) + 0.0012, 1);
            }
            ENDHLSL
        }
    }
}
