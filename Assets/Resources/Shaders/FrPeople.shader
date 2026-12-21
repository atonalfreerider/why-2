// People as lights on the ground they own. Every light is one place in a lattice of single persons: from afar a light
// stands for many and is one of them; closer, the others light up between; at the end one light is one person.
Shader "Why/FrPeople"
{
    Properties
    {
        _Near ("Lattice round the focus (1) or whole lands (0)", Float) = 0
        _Level ("Lattice level (a cell holds 4^level people)", Float) = 9
        _Origin ("Lattice cell under the focus, half the lattice in cells", Vector) = (0, 0, 0, 0)
        _Focus ("Tile of the lattice", Float) = -1
        _Side ("Side of one person's patch", Float) = 0.00005
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-150" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrPeople"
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

            CBUFFER_START(UnityPerMaterial)
                float _Near;
                float _Level;
                float4 _Origin;
                float _Focus;
                float _Side;
            CBUFFER_END

            struct Attributes
            {
                float4 pos : POSITION;   // cell x, cell y (offset from the origin when near), tile, level this light holds
                float2 corner : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float3 uv : TEXCOORD0;   // corner, size in px
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // the child cell in which a cell's own person stands
            int2 FrChild(int2 c, int level)
            {
                uint h = FrBits(c.x, c.y, (uint)level + 101u);
                return c * 2 + int2(h & 1u, (h >> 1) & 1u);
            }

            Varyings Nothing(Varyings o)
            {
                o.posCS = float4(0, 0, -10, 1);
                return o;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int level = (int)round(_Near > 0.5 ? _Level : v.pos.w);
                int tile = (int)round(_Near > 0.5 ? _Focus : v.pos.z);
                int2 cell = (int2)round(v.pos.xy);
                int start = level;
                if (_Near > 0.5)
                {
                    cell += (int2)round(_Origin.xy);
                    // the one of four that also stands for the cell above is drawn by the level above
                    int2 up = (int2)floor(cell * 0.5);
                    if (all(FrChild(up, level + 1) == cell)) return Nothing(o);
                }
                else start = (int)round(_Level);

                int2 c = cell;
                for (int k = start; k > 0; k--) c = FrChild(c, k);

                float t = _FrShow.w;
                float2 j = float2(FrHash(c.x, c.y, 7u), FrHash(c.x, c.y, 8u));
                float turn = 6.2832 * j.x + t * (0.12 + 0.25 * j.y);
                float2 m = (c + 0.5 + (j - 0.5) * 0.86 + 0.12 * float2(cos(turn), sin(turn))) * _Side;

                float4 q = _FrTile[tile];
                float2 xz = q.xy + m;
                float px = _Near > 0.5 ? FrPixelNear(xz) : FrPixel(float3(xz.x, 0.1, xz.y));
                // a level lights up as its people come to stand a few pixels apart
                float apart = _Side * exp2(level) / px;
                float fade = smoothstep(1.7, 3.4, apart);
                if (_Near > 0.5) fade *= saturate(5 - 5 * max(abs(v.pos.x), abs(v.pos.y)) / _Origin.z);
                if (fade <= 0) return Nothing(o);
                float2 r = FrRank(tile, m, _Near > 0.5 ? FrFine(xz) : px);
                if (r.y < 0) return Nothing(o);
                int zone = (int)round(_FrZone[tile].x);
                float steps = FrSteps(zone, r.x);

                float own = _Side / px;                                  // one person's patch in pixels
                float size = max(1.0 + 0.45 * saturate(steps - 2.8), own * 0.40);
                float3 p = float3(xz.x, FrHeight(steps), xz.y);
                float3 ws = TransformObjectToWorld(p);
                // stand clear of the ground's facets: a step of about one patch toward the eye
                ws += normalize(_WorldSpaceCameraPos - ws) * _Side * 1.2;
                float4 cs = TransformWorldToHClip(ws);
                float2 off = v.corner * size;
                off.y += own > 7 ? size * 0.9 : 0;                        // a figure stands on its feet
                cs.xy += off * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * cs.w;
                #if UNITY_REVERSED_Z
                cs.z += 2e-4 * cs.w;
                #else
                cs.z -= 2e-4 * cs.w;
                #endif
                o.posCS = cs;

                float high = FrOwner(steps, FrHash(c.x, c.y, 9u));
                float3 col = lerp(float3(0.30, 0.50, 1.0), float3(1.0, 0.68, 0.22), high);
                col = lerp(col, float3(0.30, 0.34, 0.66), smoothstep(0.05, -0.4, steps));
                float wake = 0.72 + 0.28 * sin(6.2832 * (j.y + t * (0.05 + 0.13 * j.x)));
                float power = (0.30 + 0.34 * saturate(steps / 2.6) + 1.0 * saturate((steps - 2.7) * 0.6)) * wake;
                power *= lerp(1, 2.0, saturate(own / 10)) * FrCrest(tile, m, 0.22, 2.6) * lerp(1, 1.3, smoothstep(2, 7, _FrView.z));
                power *= steps < 0 ? 0.5 : 1;
                // under a raised sea people are still there, faint through the water
                float under = FrUnder(steps) * _FrSea.y;
                col = lerp(col, float3(0.12, 0.25, 0.66), under * 0.85);
                power *= lerp(1 + 0.5 * _FrSea.y, 0.30, under);
                float haze = 1 - FrHaze(ws);
                o.color = float4(col * power, fade * haze * _FrZone[tile].y * _FrShow.x * _FrShow.y);
                o.uv = float3(v.corner, size);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv.xy;
                float dotMark = saturate(1.35 - 1.35 * length(p) * length(p));
                // close up a light is a person: a head over a body
                float head = length(p - float2(0, 0.52)) - 0.23;
                float2 b = p - float2(0, clamp(p.y, -0.72, 0.02));
                float body = length(b * float2(1, 0.9)) - lerp(0.20, 0.33, saturate((p.y + 0.75) / 0.8));
                float edge = 1.5 / max(i.uv.z, 1);
                float person = 1 - smoothstep(-edge, edge, min(head, body));
                float a = lerp(dotMark, person, saturate((i.uv.z - 6) / 6));
                clip(a - 0.004);
                return float4(i.color.rgb, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
