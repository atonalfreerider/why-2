// The strata of the human footprint as bodies that grow through time (FootprintLayer): people above the life they farm above the
// matter they dig. A body is a horn along the path of time whose cross-section is its quantity; its outline is drawn, its inside is
// points that drift toward the present, each in the sector of its kind (cattle, cropland, ores), and food and metal rise as points
// from the lower bodies to the people. A kind is two rows of _Paths, so everything is one draw call that costs the CPU nothing.
Shader "Why/Strata"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Show ("Shown: people, farm, minerals, wild", Vector) = (1, 1, 1, 0)
        _Rise ("What rises: food, metal", Vector) = (1, 1, 0, 0)
        _Px ("Pixels per pixel at 1080p", Float) = 1
        [HDR] _People ("People", Color) = (0.20, 0.42, 1, 1)
        [HDR] _Life ("Farmed life", Color) = (0.16, 1, 0.22, 1)
        [HDR] _Matter ("Matter", Color) = (1, 0.10, 0.06, 1)
        [NoScaleOffset] _Paths ("Kinds: arc, years ago, radius, sector start | sector share, density, y, rho", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyStrata"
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
            #include "WhyMoments.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float4 _Show;
                float4 _Rise;
                float _Px;
                float4 _People;
                float4 _Life;
                float4 _Matter;
                float4 _Paths_TexelSize;
            CBUFFER_END

            TEXTURE2D(_Paths);

            #define KIND_POINT 0
            #define KIND_BODY 1
            #define KIND_MOUTH 2
            #define KIND_RISER 3

            struct Attributes
            {
                float3 pos : POSITION;    // row of the kind, way along (a point: phase), place across (sector 0..1 | side | angle | a riser's phase)
                float4 p : TEXCOORD0;     // corner.xy, highlight id, cycles a second
                float4 q : TEXCOORD1;     // point: threshold, size, radius share | mouth: radius share | riser: row it rises to, size, row it passes through (-1: none); kind
                float2 s : TEXCOORD2;     // stratum (0 people, 1 farm, 2 minerals, 3 wild), what rises (1 food, 2 metal)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 corner : TEXCOORD0;    // place in the mark, its half width px, kind
                UNITY_VERTEX_OUTPUT_STEREO
            };

            void PathAt(int row, float along, out float4 a, out float4 b)
            {
                float t = saturate(along) * (_Paths_TexelSize.z - 1.0);
                int column = min((int)t, (int)_Paths_TexelSize.z - 2);
                a = lerp(LOAD_TEXTURE2D_LOD(_Paths, int2(column, row * 2), 0), LOAD_TEXTURE2D_LOD(_Paths, int2(column + 1, row * 2), 0), t - column);
                b = lerp(LOAD_TEXTURE2D_LOD(_Paths, int2(column, row * 2 + 1), 0), LOAD_TEXTURE2D_LOD(_Paths, int2(column + 1, row * 2 + 1), 0), t - column);
            }

            // the center of a body, the way out of the clock there, and its radius in the world
            float3 Center(float4 a, float4 b, out float3 away, out float radius, out float sLin)
            {
                float unused;
                float3 c = WhyMomentToWorld(a.x, a.y, b.z, b.w, sLin);
                away = normalize(WhyMomentToWorld(a.x, a.y, b.z, b.w + 0.01, unused) - c);
                radius = a.z * _WhyWarpA.w;
                return c;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                int row = (int)(IN.pos.x + 0.5), kind = (int)(IN.q.w + 0.5), stratum = (int)(IN.s.x + 0.5);
                float cycle = WhyFlowCycles(IN.p.w);
                float along = kind == KIND_POINT ? frac(cycle + IN.pos.y) : IN.pos.y;
                float4 a, b;
                PathAt(row, along, a, b);
                float3 away;
                float radius, sLin, unused, glow, alphaMul, revealGlow;
                float3 center = Center(a, b, away, radius, sLin);
                const float3 up = float3(0, 1, 0);
                float4 tint = stratum == 0 ? _People : stratum == 2 ? _Matter : _Life;
                float shown = stratum == 0 ? _Show.x : stratum == 1 ? _Show.y : stratum == 2 ? _Show.z : _Show.w;
                WhyHighlight(IN.p.z, glow, alphaMul);
                float alpha = _Alpha * shown * alphaMul * WhyFocusFade(sLin) * WhyReveal(a.x, b.w, IN.p.z, 0, revealGlow) * saturate(a.z * 1e4);
                float3 world = center, other = center;
                float size = 1.0;
                if (kind == KIND_POINT)
                {
                    float angle = (a.w + b.x * IN.pos.z) * WHY_TWO_PI;
                    world += (up * cos(angle) + away * sin(angle)) * radius * IN.q.z;
                    float room = saturate((b.y - IN.q.x) * 14.0);
                    alpha *= room * lerp(0.35, 0.95, IN.q.z);
                    size = IN.q.y * _Px * (0.6 + 0.4 * room);
                }
                else if (kind == KIND_MOUTH)
                {
                    float angle = IN.pos.z * WHY_TWO_PI;
                    world += (up * cos(angle) + away * sin(angle)) * radius * IN.q.x;
                }
                else if (kind == KIND_RISER)
                {
                    float4 a2, b2, a3, b3;
                    PathAt((int)(IN.q.x + 0.5), IN.pos.y, a2, b2);
                    PathAt((int)(IN.q.z + 0.5), IN.pos.y, a3, b3);
                    float3 away2;
                    float radius2;
                    float3 from = center + up * radius, to = Center(a2, b2, away2, radius2, unused) - up * radius2;
                    // a streak: its head goes from body to body, its tail follows
                    const float tail = 0.11;
                    float head = frac(cycle + IN.pos.z) * (1.0 + tail), s = saturate(IN.p.y > 0 ? head : head - tail);
                    world = lerp(from, to, s);
                    other = lerp(from, to, saturate(IN.p.y > 0 ? head - tail : head));
                    // what the farm takes up on the way is inside it, not in front of it
                    float free = saturate((abs(world.y - b3.z * _WhyWarpA.w) / max(a3.z * _WhyWarpA.w, 1e-4) - 1.0) * 5.0);
                    alpha *= (IN.s.y > 1.5 ? _Rise.y : _Rise.x) * (IN.p.y > 0 ? 0.8 : 0.0) * (IN.q.z < 0.0 ? 1.0 : free);
                    size = IN.q.y * _Px;
                }

                float4 c = TransformWorldToHClip(world);
                bool shape = kind == KIND_BODY || kind == KIND_MOUTH;
                if (!shape && ((alpha < 0.003 && kind != KIND_RISER) || c.w < 1e-3))
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.color = 0;
                    OUT.corner = 0;
                    return OUT;
                }

                float2 px = 2.0 / _ScreenParams.xy * c.w;
                if (shape)
                {
                    float halfPx = radius * abs(UNITY_MATRIX_P._m11) * 0.5 * _ScreenParams.y / max(c.w, 1e-2);
                    if (kind == KIND_BODY)
                    {
                        // the outline of a round body runs one radius to each side of its middle, as the eye sees it
                        float step = 1.0 / (_Paths_TexelSize.z - 1.0);
                        float4 a0, b0, a1, b1;
                        PathAt(row, along - step, a0, b0);
                        PathAt(row, along + step, a1, b1);
                        float4 c0 = TransformWorldToHClip(WhyMomentToWorld(a0.x, a0.y, b0.z, b0.w, unused));
                        float4 c1 = TransformWorldToHClip(WhyMomentToWorld(a1.x, a1.y, b1.z, b1.w, unused));
                        float2 way = (c1.xy / max(c1.w, 1e-3) - c0.xy / max(c0.w, 1e-3)) * _ScreenParams.xy;
                        way /= max(length(way), 1e-4);
                        halfPx = max(halfPx, 0.6);
                        c.xy += float2(-way.y, way.x) * IN.pos.z * (halfPx + 1.0) * px;
                        OUT.corner = float4(IN.pos.z * (halfPx + 1.0), 0, halfPx, KIND_BODY);
                    }
                    else OUT.corner = float4(IN.q.x * halfPx, 0, halfPx, KIND_MOUTH);
                }
                else if (kind == KIND_RISER)
                {
                    float4 o = TransformWorldToHClip(other);
                    float2 way = (o.xy / max(o.w, 1e-3) - c.xy / c.w) * _ScreenParams.xy * (IN.p.y > 0 ? -1.0 : 1.0);
                    way /= max(length(way), 1e-4);
                    c.xy += float2(-way.y, way.x) * IN.p.x * (size + 0.6) * px;
                    OUT.corner = float4(IN.p.x * (size + 0.6), 0, size, KIND_RISER);
                }
                else
                {
                    float drawn = max(size, 0.9) + 0.7;
                    c.xy += IN.p.xy * drawn * px;
                    OUT.corner = float4(IN.p.xy, 0, KIND_POINT);
                    alpha *= saturate(size / 0.9);
                }

                OUT.posCS = c;
                OUT.color = float4(tint.rgb * (1.0 + 0.45 * (glow - 1.0)) * revealGlow, tint.a * alpha);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                if (IN.corner.w < 0.5)
                {
                    float r = saturate(1.0 - length(IN.corner.xy));
                    return half4(IN.color.rgb, IN.color.a * r * r * (3.0 - 2.0 * r) * 1.3);
                }

                float w = IN.corner.z, v = abs(IN.corner.x);
                if (IN.corner.w > 2.5) return half4(IN.color.rgb, IN.color.a * saturate(w + 0.5 - v));
                // an end disc is seen from the side: its rim keeps its width where the disc is narrow
                float along = max(length(float2(ddx(IN.corner.x), ddy(IN.corner.x))), 1e-3);
                float lineWidth = saturate(1.25 - abs((v - w) / along + 0.6)), inside = saturate(w - v + 0.5);
                float rim = v / max(w, 1e-3);
                float a = 0.85 * lineWidth + inside * (IN.corner.w > 1.5 ? 0.05 : 0.05 + 0.13 * rim * rim * rim * rim);
                return half4(IN.color.rgb, IN.color.a * a);
            }
            ENDHLSL
        }
    }
}
