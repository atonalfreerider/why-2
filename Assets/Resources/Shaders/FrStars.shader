// What hangs in the air over the lands, made of points: a fortune is a cluster of gold specks, one a billion dollars, the
// followed are clusters of specks, one a million followers, each at the height of its number and, like the ground's lights, gold
// for the most seen and fading to grey (WhyFrontier.hlsl). The
// brightest speck in the middle is the person. From afar a cluster is one soft light, as bright as it has specks; close it
// opens into them. A mist of single specks stands for everyone else who is watched.
Shader "Why/FrStars"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Grey ("How far it has faded to grey, but for who is ahead of the others", Range(0, 1)) = 0
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Dust ("What is left of the specks round the hearts, and of the halos", Range(0, 1)) = 1
        _Kind ("0 specks of a cluster, 1 its glow, 2 mist", Float) = 0
        _Size ("Radius of a speck in world units, least and most px", Vector) = (0.0002, 0.9, 4, 0)
        _Apart ("World units between the specks of a cluster, px between them from which each has its full light", Vector) = (0.004, 4, 0, 0)
        _Glitter ("How much a speck glitters", Range(0, 1)) = 0.2
        _Glow ("Halo: width against the cluster, strength from afar and close, radius of a cluster with a full one", Vector) = (3.4, 0.7, 0.07, 0.04)
        _Follow ("Heights count followers (1) or money (0)", Float) = 0
        _Light ("Light of each cluster: r how much, g how far ahead of the others", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrStars"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            TEXTURE2D_FLOAT(_Light);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _Size;
                float4 _Glow;
                float4 _Apart;
                float _Alpha;
                float _Dust;
                float _Kind;
                float _Glitter;
                float _Follow;
                float _Grey;
            CBUFFER_END

            struct Attributes
            {
                float4 at : POSITION;      // tile, u, v (2025 size), steps
                float4 how : TEXCOORD0;    // corner 0..2, number of the cluster, chance 0..1, laps a second
                float4 place : TEXCOORD1;  // place in the cluster in world units, 0 for its heart; light of a speck from afar, light of a heart
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;     // corner, size in px, kind
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.posCS = float4(0, 0, -10, 1);
                int n = (int)round(v.how.y), kind = (int)round(_Kind);
                float2 light = kind == 2 ? float2(1, 0) : LOAD_TEXTURE2D_LOD(_Light, int2(n & 63, n >> 6), 0).rg;
                bool heart = kind == 0 && dot(v.place.xyz, v.place.xyz) == 0;
                // who is picked shines under every lens
                float flatStars = 1 - smoothstep(0.02, 0.22, _FrGlobe.x);
                float alpha = lerp(_Alpha, 1, light.y) * light.x * _FrShow.x * flatStars * (heart || kind == 2 ? 1 : lerp(_Dust, 1, light.y));
                // followers are no money: at true height the sky of the famous goes out
                if (_Follow > 0.5) alpha *= saturate(1 - 1.8 * _FrSea.z);
                int tile = (int)round(v.at.x);
                // over a land that has shrunk to a rock they would all stand on one spot, as a bar
                if (light.y <= 0) alpha *= smoothstep(0.15, 0.45, _FrTile[tile].w);
                if (alpha <= 0.002) return o;

                float t = _FrShow.w, chance = v.how.z;
                float3 p = TransformObjectToWorld(FrGlobePos(FrPlace(tile, v.at.yz * _FrTile[tile].w, v.at.w)));
                float turn = 6.2832 * (chance + t * v.how.w);
                // at true height a fortune is one light on its thread: its specks draw together and go out
                float gather = 1 - 0.9 * _FrSea.z;
                if (kind == 0 && !heart) alpha *= 1 - _FrSea.z;
                if (kind == 0)
                {
                    // every speck goes round its star in a plane of its own
                    float3 r = v.place.xyz;
                    float far = length(r);
                    float3 q = cross(r, float3(FrHash(n, (int)(chance * 4096), 3u) - 0.5, FrHash(n, (int)(chance * 4096), 4u) - 0.5, 0.31));
                    q *= far / max(length(q), 1e-7);
                    float s, c;
                    sincos(turn, s, c);
                    p += (r * c + q * s) * gather;
                }
                else if (kind == 2) p += float3(cos(turn), 0.6 * sin(turn * 2 + 6.2832 * chance), sin(turn)) * v.place.x;

                float4 cs = TransformWorldToHClip(p);
                if (cs.w < 1e-4) return o;
                float2 scr = _ScreenParams.xy * 0.5;
                float unit = abs(UNITY_MATRIX_P[1][1]) * scr.y / cs.w;      // px a world unit covers here
                // specks that run together share their light: a cluster gets no brighter by being far away
                float open = saturate(_Apart.x * unit / _Apart.y);
                float slow = 0.5 + 0.5 * sin(6.2832 * (chance * 7.31 + t * 3 * v.how.w));   // whole laps, so it joins up when the clock starts over
                float size, power;
                if (kind == 1)
                {
                    float full = saturate(v.place.x / _Glow.w);
                    size = v.place.x * _Glow.x * unit * (1 - 0.65 * _FrSea.z);
                    power = lerp(lerp(_Glow.y, _Glow.z, saturate(2 * open)), 0.9, _FrSea.z) * full * full * (0.9 + 0.1 * slow) * (1 + light.y);
                    // right by a cluster its halo would lie over the whole picture, and gold spread so thin is brown
                    power *= saturate(1.5 - 1.5 * size / scr.y);
                    if (power < 0.01 || size < 1) return o;
                }
                else
                {
                    size = heart ? clamp(3 * _Size.x * unit, _Size.y * (0.9 + 0.5 * v.place.w), 1.8 * _Size.z) : clamp(_Size.x * unit, _Size.y, _Size.z);
                    // few specks are bright and most are faint, as in a cluster of stars; from afar a small cluster is a faint one
                    float rare = frac(chance * 91.7);
                    power = kind == 2 ? 0.55 + 0.45 * rare : heart ? max(v.place.w, 1.2 * open * open) : max(open * lerp(v.place.w, 1, open), 0.03) * (0.4 + 1.2 * rare * rare * rare);
                    if (heart && _FrSea.z > 0)
                    {
                        // at true height the many are dust on the floor, and the few who rise from it shine
                        float tall = saturate((v.place.w - 0.75) / 1.3);
                        tall *= tall * tall;
                        size = lerp(size, _Size.y * (0.75 + 2.6 * tall), _FrSea.z);
                        power = lerp(power, 0.22 + 2.6 * tall, _FrSea.z);
                    }

                    power *= lerp(1, 0.5 + 0.35 * slow + 1.7 * pow(slow, 14), _Glitter) * (1 + light.y);
                }

                cs.xy += float2(v.how.x == 2 ? 3 : -1, v.how.x == 1 ? 3 : -1) * size / scr * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * cs.w;
                #if UNITY_REVERSED_Z
                cs.z += 1e-4 * cs.w;
                #else
                cs.z -= 1e-4 * cs.w;
                #endif
                o.posCS = cs;
                // the followed have the colour of their number, never so dark that their speck is lost, and no brighter than keeps it gold
                float3 base = _Follow > 0.5 ? FrSeen(max(v.at.w, 7.1)) : lerp(_Color.rgb, FrWealth(1.3), _Grey * saturate(1 - 2 * light.y));   // 7.1: a grey that still shows
                if (_Follow > 0.5) power = min(power, 1.1);
                // so dim the grading takes gold for orange: elsewhere a halo is paler than its specks
                o.color = float4(lerp(base, 1, kind == 1 && _Follow <= 0.5 ? 0.3 : 0) * power, alpha * (1 - FrHaze(p)));
                o.uv = float4(v.how.x == 2 ? 3 : -1, v.how.x == 1 ? 3 : -1, size, kind);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float d = dot(i.uv.xy, i.uv.xy);
                clip(1 - d);
                float a;
                if (i.uv.w > 0.5 && i.uv.w < 1.5)
                {
                    a = pow(saturate(1 - sqrt(d)), 4.5);
                }
                else a = lerp(saturate(1.4 - 1.4 * d), (1 - d) * (1 - d), saturate(i.uv.z * 0.4 - 0.6));
                return float4(i.color.rgb, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
