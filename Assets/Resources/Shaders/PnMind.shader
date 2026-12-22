// The mind in a head: a cut stone of twenty-eight shards, pointed to where they look (PersonMind.cs). Dark blue by itself, with a quiet play from shard to shard; a shard takes
// the colour of what runs through it; what stays lights a round of it whose area is the money, gold in the middle beyond what pay brings. Where
// that round is larger than the stone, it goes on behind it as a flat light of twelve wedges. Ahead of the brow of the one who is looked at
// lie slivers of light, so that one sees from behind which way the head looks.
Shader "Why/PnMind"
{
    Properties
    {
        _Shine ("Radius of what stays and of its gold (parts of the stone's), how much it shines, how much of it is there", Vector) = (0, 0, 0, 1)
        _Dst ("Blend", Float) = 0
        _Depth ("Writes depth", Float) = 1
        _Halo ("1: the light behind the stone; 2: the light ahead of the brow", Float) = 0
        _Looks ("How much light falls ahead of the brow", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+15" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_Dst]
            ZWrite [_Depth]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Shine;
                float _Dst, _Depth, _Halo, _Looks;
            CBUFFER_END

            float4 _Shards[28]; // colour of what passes through, how brightly

            struct Attributes
            {
                float3 pos : POSITION;    // parts of the stone's radius
                float4 about : TEXCOORD0; // shard, corner, 0 its face, 1 a wall of it, 2 the light behind; ahead of the brow: sliver, across, how far, side
                float3 way : TEXCOORD1;   // ahead of the brow: the way its row runs
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 own : TEXCOORD1;
                float3 corner : TEXCOORD2;
                nointerpolation float2 about : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if (_Halo > 1.5)
                {
                    // a ray that turns its flat to the eye
                    float3 at = TransformObjectToWorld(v.pos), to = TransformObjectToWorldDir(v.way);
                    float3 side = normalize(cross(to, _WorldSpaceCameraPos - at) + 1e-6);
                    at += side * v.about.y * length(UNITY_MATRIX_M._m00_m10_m20);
                    o.positionCS = TransformWorldToHClip(at);
                    o.own = float3(v.about.w, v.about.z, v.about.x);
                    if (_Looks <= 0.01) o.positionCS = float4(2, 2, 2, 1);
                    return o;
                }

                int corner = (int)(v.about.y + 0.5);
                o.about = v.about.xz;
                o.corner = float3(corner == 0, corner == 1, corner == 2);
                if (_Halo > 0.5)
                {
                    // flat toward the eye, as large as what stays
                    float reach = max(_Shine.x, 0) * length(UNITY_MATRIX_M._m00_m10_m20);
                    float3 middle = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                    // behind the head, so that it is seen only round it
                    float far = 1.9 * length(UNITY_MATRIX_M._m00_m10_m20), by = 1 + far / max(-middle.z, 0.1);
                    o.positionCS = TransformWViewToHClip(float3((middle.xy + v.pos.xy * reach) * by, middle.z * by));
                    o.own = v.pos;
                    if (_Shine.x < 1.15 || _Shine.z <= 0.001) o.positionCS = float4(2, 2, 2, 1);
                    return o;
                }

                o.at = TransformObjectToWorld(v.pos);
                o.own = v.pos;
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 gold = PN_GOLD, warm = PN_MIND * 0.90 + 0.10;
                float show = _Shine.w * _PnShow.x;
                if (_Halo > 1.5)
                {
                    // soft at its sides, fainter the further off; a light goes out along it from the brow, and toward its end it comes apart
                    float far = i.own.y, ray = i.own.z;
                    float run = frac(PnRun(0.55) - far * 0.9 + ray * 0.31);
                    float pulse = smoothstep(0.0, 0.16, run) * exp(-run * 5.0);
                    float soft = saturate(1 - i.own.x * i.own.x);
                    float apart = lerp(1.0, 0.35 + 0.65 * smoothstep(0.2, 0.8, abs(frac(far * 4.0 - PnRun(0.55) * 4.0 + ray * 0.37) - 0.5) * 2.0), smoothstep(0.45, 0.75, far));
                    float3 c = lerp(PN_MIND, float3(0.85, 0.92, 1.0), 0.55) * (0.34 + 0.55 * pulse);
                    float fade = smoothstep(0.0, 0.06, far) * (1 - smoothstep(0.35, 1.0, far));
                    return half4(c * soft * soft * fade * apart * _Looks * _PnShow.x, 0);
                }

                if (_Halo > 0.5)
                {
                    float q = length(i.own.xy), wedge = PnHash(float2(i.about.x, 3.1));
                    // inside the hexagon of the outline the light is flat, with a rim that says how large it is
                    float rim = exp(-pow((1 - i.corner.x - 0.965) / 0.03, 2));
                    float3 c = PN_MIND * (0.015 + 0.110 * wedge * wedge) + warm * 0.09 * rim;
                    c = lerp(c, gold * (0.04 + 0.22 * wedge * wedge), step(q * _Shine.x, _Shine.y));
                    return half4(c * _Shine.z * show, 0);
                }

                int shard = (int)(i.about.x + 0.5);
                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                float chance = PnHash(float2(shard, 5.7)), deep = PnHash(float2(2.3, shard)), wall = i.about.y;
                float tone = WhyFacetTone(n, i.at, eye, chance, 0.8);
                float edge = WhyFacetEdge(i.corner, wall > 0.5 ? float3(0, 0, 0) : float3(1, 1, 1), 1.0, 0.12) * (wall > 0.5 ? 0.25 : 0.25);

                // by itself: one shard after another, slowly. It is seen through the dark glass of the head, so it is brighter than a body;
                // some shards are deep and some clear, as in a stone
                float quiet = pow(saturate(sin(6.2831853 * (PnRun(0.17) + chance * 7.3))), 12);
                float3 c = WhyFacetLight(PN_MIND, (0.05 + tone * 1.2) * (0.20 + 1.7 * deep * deep) * (wall > 0.5 ? 0.22 : 1), edge * 1.6, 0);

                // what stays: everything within so far of the middle, seen from the eye
                float3 from = TransformWorldToObject(eye), way = normalize(-from);
                float d = length(i.own - way * dot(i.own, way));
                float stays = _Shine.x > 0.001 ? smoothstep(_Shine.x + 0.04, _Shine.x - 0.04, d) * _Shine.z : 0;
                float rich = _Shine.y > 0.001 ? smoothstep(_Shine.y + 0.04, _Shine.y - 0.04, d) : 0;
                // lit from within, every shard its own strength, so that it stays a stone
                float3 kept = lerp(warm, gold, rich) * (0.08 + 0.85 * chance * chance + 0.75 * tone) * (wall > 0.5 ? 0.30 : 1);
                c = lerp(c, kept + c * 0.3, stays);
                // the play goes on over what stays
                c += lerp(float3(0.45, 0.72, 1.0), gold, rich) * quiet * (wall > 0.5 ? 0.3 : 1.3);

                // and what passes through
                float4 s = _Shards[shard];
                c = lerp(c, s.rgb * (0.45 + 1.1 * tone) + 0.06, s.w);
                return half4(c * show, 1);
            }
            ENDHLSL
        }
    }
}
