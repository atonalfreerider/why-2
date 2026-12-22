// The frontier's terrain: height = what the people standing there own, one contour for every ten times more.
Shader "Why/FrGround"
{
    Properties
    {
        _Near ("Close patch (1) or whole lands (0)", Float) = 0
        _Focus ("Tile of the close patch", Float) = -1
        _Other ("Tile of the other close patch, across the water", Float) = -1
        _Patch ("Close patch: half side, share of even spacing, cells a side", Vector) = (0, 0, 0, 0)
        _Hole ("Half side of the square left to a finer patch: on its tile, on the other tile", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Near;
                float _Focus;
                float _Other;
                float4 _Patch;
                float4 _Hole;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;   // place in the tile or in the close patch (-1..1, -1..1), tile
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 h : TEXCOORD2;     // steps, coast distance, tile, rank
                float2 m : TEXCOORD3;     // place in the tile
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int tile;
                float2 m;
                float cell;
                if (_Near > 0.5)
                {
                    // a square round the focus, its cells even in the middle and wider outward: about even on the screen
                    tile = (int)round(_Focus);
                    float2 e = v.pos.xy;
                    float2 off = _Patch.x * (_Patch.y * e + (1 - _Patch.y) * e * e * e);
                    m = _FrView.xy + off - _FrTile[tile].xy;
                    float2 wide = _Patch.y + 3 * (1 - _Patch.y) * e * e;
                    cell = 1.4 * _Patch.x / _Patch.z * max(wide.x, wide.y);
                }
                else
                {
                    tile = (int)round(v.pos.z);
                    m = v.pos.xy * _FrTile[tile].z * _FrTile[tile].w;
                    cell = 0.006;
                }

                float4 q = _FrTile[tile];
                int zone = (int)round(_FrZone[tile].x);
                float3 p = float3(q.x + m.x, 0, q.y + m.y);
                float fine = max(_Near > 0.5 ? FrPixelNear(p.xz) : FrPixel(p), cell * 0.25);
                float2 r0 = FrRank(tile, m, fine);
                float steps = FrGroundSteps(zone, r0.x);
                float2 rx = FrRank(tile, m + float2(cell, 0), fine);
                float2 rz = FrRank(tile, m + float2(0, cell), fine);
                float y = FrHeight(steps);
                float dx = FrHeight(FrGroundSteps(zone, rx.x)) - y, dz = FrHeight(FrGroundSteps(zone, rz.x)) - y;
                // off the coast the ground runs out under shallow water
                float off = min(0, r0.y);
                p.y = y + off * 0.8 * _FrLook.x;
                o.normal = normalize(float3(-dx, cell, -dz));
                o.posWS = TransformObjectToWorld(p);
                o.posCS = TransformWorldToHClip(o.posWS);
                o.h = float4(steps, r0.y, tile, r0.x);
                o.m = m;
                return o;
            }

            void FrCut(Varyings i)
            {
                int tile = (int)round(i.h.z);
                clip(i.h.y + 0.055);
                if (_FrShow.z > 0)
                {
                    float l = log2(max(length(fwidth(i.m)), 1e-8) * 1.7);
                    int2 fine = (int2)floor(i.m * exp2(-floor(l))), wide = (int2)floor(i.m * exp2(-floor(l) - 1));
                    clip(lerp(FrHash(fine.x, fine.y, 41u), FrHash(wide.x, wide.y, 42u), frac(l)) - 0.78 * _FrShow.z);
                }
                float2 away = abs(i.m + _FrTile[tile].xy - _FrView.xy);
                float hole = tile == (int)round(_Focus) ? _Hole.x : tile == (int)round(_Other) ? _Hole.y : 0;
                if (hole > 0) clip(max(away.x, away.y) - hole * 0.985);
            }
        ENDHLSL

        Pass
        {
            Name "FrGround"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #if defined(SHADER_API_MOBILE)
            #define FR_CROWD_LEVELS 1
            #else
            #define FR_CROWD_LEVELS 2
            #endif

            // The people beyond the close lights, painted on the ground: the light of the levels that stand a few pixels apart there.
            // Their distance is taken on the screen, so they stay round however the ground leans.
            float3 FrCrowd(float2 m, float h)
            {
                float2 gx = ddx(m), gy = ddy(m);
                float det = gx.x * gy.y - gx.y * gy.x;
                det = abs(det) < 1e-16 ? 1e-16 : det;
                float px = sqrt(abs(det)), one = _FrCrowd.x;
                float3 lit = 0, worker = lerp(float3(0.30, 0.50, 1.0), float3(0.30, 0.34, 0.66), smoothstep(0.05, -0.4, h));
                int top = (int)ceil(log2(3.4 * px / one));
                for (int k = 0; k < FR_CROWD_LEVELS; k++)
                {
                    int level = max(top - k, 0);
                    float side = one * exp2(level);
                    float up = smoothstep(1.7, 3.4, side / px);
                    int2 c = (int2)floor(m / side - 0.5);
                    for (int n = 0; n < 4; n++)
                    {
                        int2 q = c + int2(n & 1, n >> 1);
                        float2 j = float2(FrHash(q.x, q.y, (uint)level + 201u), FrHash(q.x, q.y, (uint)level + 231u));
                        float2 d = (q + 0.5 + (j - 0.5) * 0.86) * side - m;
                        float2 s = float2(d.x * gy.y - d.y * gy.x, gx.x * d.y - gx.y * d.x) / det;
                        float wake = 0.72 + 0.28 * sin(6.2832 * (j.y + _FrShow.w * (0.05 + 0.13 * j.x)));
                        float3 own = FrOwner(h, FrHash(q.x, q.y, (uint)level + 261u)) > 0.5 ? float3(1.0, 0.68, 0.22) : worker;
                        lit += own * (up * wake * saturate(1.35 - 1.1 * dot(s, s)));
                    }
                }
                return lit;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int tile = (int)round(i.h.z);
                // the seabed ends a little off the coast
                clip(i.h.y + 0.055);
                if (_FrShow.z > 0)
                {
                    // what has not happened yet is loose: the ground comes apart into grains, about the same size on the screen at every zoom
                    float l = log2(max(length(fwidth(i.m)), 1e-8) * 1.7);
                    int2 fine = (int2)floor(i.m * exp2(-floor(l))), wide = (int2)floor(i.m * exp2(-floor(l) - 1));
                    clip(lerp(FrHash(fine.x, fine.y, 41u), FrHash(wide.x, wide.y, 42u), frac(l)) - 0.78 * _FrShow.z);
                }
                float2 away = abs(i.m + _FrTile[tile].xy - _FrView.xy);
                float square = max(away.x, away.y);
                // a finer patch covers the square inside
                float hole = tile == (int)round(_Focus) ? _Hole.x : tile == (int)round(_Other) ? _Hole.y : 0;
                if (hole > 0) clip(square - hole * 0.985);

                float h = i.h.x, coast = i.h.y;
                float3 n = normalize(i.normal);
                float3 sun = normalize(float3(-0.62, 0.52, -0.38));
                float lam = saturate(dot(n, sun));
                float sky = 0.5 + 0.5 * n.y;
                float2 light = FrLight(tile, i.m, 0.12, 1.9);
                float afar = FrAfar(), crest = light.x * lerp(1, 0.25 + 0.75 * light.y, 0.5 + 0.5 * afar);
                lam = lerp(lam, 0.52, 0.8 * afar);                      // from afar the mesh is too coarse to shade: the sun is in the map
                float3 c = FrTint(h) * (0.10 + 0.22 * sky + 1.75 * pow(abs(lam), 1.35)) * crest;
                // from afar most people are too small to draw one by one: the ground carries their light, and the richer the brighter
                float rich = saturate(h / 2.6);
                c += lerp(float3(0.22, 0.42, 1.0), float3(1.0, 0.62, 0.18), smoothstep(2.6, 3.3, h)) * ((0.035 + 0.20 * rich * rich + 0.22 * saturate((h - 2.7) * 0.6)) * crest * afar * step(0, coast));

                // a contour for every ten times more money; the one at a million is where the high ground begins
                float w = max(fwidth(h), 1e-5);
                float line0 = abs(frac(h + 0.5) - 0.5);
                float level = round(h);
                float on = 1 - smoothstep(0.7 * w, 1.5 * w, line0);
                float room = saturate(1.4 - 4.5 * w);                   // no lines where they would merge into a slab
                float gold = step(2.5, level);
                float3 lc = lerp(float3(0.16, 0.30, 0.80), float3(1.0, 0.66, 0.22), gold);
                float strong = level == 3 ? 1.5 : 0.75;
                c += on * room * lc * 0.36 * strong * step(0.5, level) * step(0, coast);

                // closer, finer lines come up between them: a tenth, a hundredth, a thousandth of a step
                float part = 0.1;
                for (int k = 0; k < 4; k++)
                {
                    float gap = part / w;                                // pixels from one line to the next
                    float up = saturate(gap / 14 - 1) * saturate(6 - gap / 60);
                    if (up > 0)
                    {
                        float d = abs(frac(h / part + 0.5) - 0.5) * gap;
                        c += (1 - smoothstep(0.4, 1.3, d)) * up * lerp(float3(0.16, 0.30, 0.80), float3(1.0, 0.66, 0.22), smoothstep(2.6, 3.1, h)) * 0.075 * step(0, coast);
                    }
                    part *= 0.1;
                }

                if (_FrCrowd.z > 0 && coast > 0)
                {
                    float beyond = tile == (int)round(_FrCrowd.w) ? smoothstep(0.72, 1.0, square / max(_FrCrowd.y, 1e-6)) : 1;
                    if (beyond > 0)
                    {
                        float power = (0.30 + 0.34 * saturate(h / 2.6) + 1.0 * saturate((h - 2.7) * 0.6)) * (h < 0 ? 0.5 : 1);
                        c += FrCrowd(i.m, h) * (power * beyond * _FrCrowd.z * crest);
                    }
                }

                // the shore: the line where people own nothing and owe nothing, and a glow under the water round the land
                // from afar the coast is all inlets: a hair of light there, a band close up
                float shore = 1 - smoothstep(lerp(0.8, 0.35, afar), lerp(2.2 + 1.2 * _FrSea.y, 1.25, afar), abs(h - _FrSea.x) / w);
                float under = FrUnder(h) * _FrSea.y;
                c *= 1 + 0.7 * _FrSea.y * (1 - under);
                c = lerp(c, dot(c, float3(0.3, 0.5, 0.2)) * float3(0.05, 0.13, 0.40) + float3(0.001, 0.003, 0.010), under * 0.93);
                c += shore * float3(0.12, 0.30, 0.62) * lerp(0.55, lerp(2.2, 1.2, afar), _FrSea.y) * step(0, coast);
                // where the viewer wants to stand: a second shore, up on the land
                float goal = (1 - smoothstep(1.0, 2.8, abs(h - _FrSea.w) / w)) * step(1e-3, _FrSea.w) * step(0, coast);
                c = lerp(c, float3(1.5, 1.6, 1.9), goal);
                float deep = step(TransformWorldToObject(i.posWS).y, FrHeight(_FrSea.x));
                c += deep * step(coast, 0) * exp(coast * 48) * float3(0.24, 0.62, 1.45) * (1 - 0.8 * _FrSea.y);

                c *= _FrZone[tile].y;
                c = lerp(c, float3(0.012, 0.013, 0.018), FrHaze(i.posWS));
                return float4(c * _FrShow.x + float3(0.012, 0.013, 0.018) * (1 - _FrShow.x), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragNormals
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 fragNormals(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                FrCut(i);
                float3 n = normalize(TransformObjectToWorldNormal(i.normal));
                return half4(PackNormalWSToTexture(n), 0);
            }
            ENDHLSL
        }
    }
}
