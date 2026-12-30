// People as lights on the ground they own. Every light is one place in a lattice of single persons: from afar a light
// stands for many and is one of them; closer, the others light up between; at the end one light is one person, a blue head. Its colour is
// what its height says: what that person owns, dark grey through pale grey to gold (FrWealth).
Shader "Why/FrPeople"
{
    Properties
    {
        _Near ("Lattice round the focus (1) or whole lands (0)", Float) = 0
        _Level ("Lattice level (a cell holds 4^level people)", Float) = 9
        _Origin ("Lattice cell under the focus, half the lattice in cells", Vector) = (0, 0, 0, 0)
        _Focus ("Tile of the lattice", Float) = -1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-150" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrPeople"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha   // from afar light adds itself (alpha 0); a person covers who stands behind them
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
            #include "FrPower.hlsl"
            #include "WhyHeadSide.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Near;
                float _Level;
                float4 _Origin;
                float _Focus;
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
                float4 uv : TEXCOORD0;   // corner, size in px, how much a light has become a standing figure
                nointerpolation float3 kind : TEXCOORD1;   // how strongly a head shines, whether it owns much, how much it covers what is behind it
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
                    // the farthest first: two colours that lie on each other would add up to a third
                    float3 ahead = TransformWorldToObjectDir(-UNITY_MATRIX_V[2].xyz);
                    if (abs(ahead.x) > abs(ahead.z)) cell = cell.yx;
                    if (ahead.x > 0) cell.x = -1 - cell.x;
                    if (ahead.z > 0) cell.y = -1 - cell.y;
                    cell += (int2)round(_Origin.xy);
                    // the one of four that also stands for the cell above is drawn by the level above
                    int2 up = (int2)floor(cell * 0.5);
                    if (all(FrChild(up, level + 1) == cell)) return Nothing(o);
                }
                else start = (int)round(_Level);

                int2 c = cell;
                for (int k = start; k > 0; k--) c = FrChild(c, k);

                float t = _FrShow.w, side = _FrZone[tile].w;
                float2 j = float2(FrHash(c.x, c.y, 7u), FrHash(c.x, c.y, 8u));
                float turn = 6.2832 * j.x + t * (0.12 + 0.25 * j.y);
                float2 m = (c + 0.5 + (j - 0.5) * 0.86 + 0.12 * float2(cos(turn), sin(turn))) * side;

                float4 q = _FrTile[tile];
                float2 xz = q.xy + m;
                float dots = FrDots(), px = dots * (_Near > 0.5 ? FrPixelNear(xz) : FrPixel(float3(xz.x, 0.1, xz.y)));
                // a level lights up as its people come to stand a few pixels apart
                float apart = _FrCrowd.x * exp2(level) / px;
                float fade = smoothstep(1.7, 3.4, apart);
                if (_Near > 0.5) fade *= saturate(5 - 5 * max(abs(v.pos.x + 0.5), abs(v.pos.y + 0.5)) / _Origin.z);
                if (fade <= 0) return Nothing(o);
                float2 r = FrRank(tile, m, _Near > 0.5 ? FrFine(xz) : px);
                if (r.y < 0) return Nothing(o);
                int zone = (int)round(_FrZone[tile].x);
                float steps = FrSteps(zone, r.x);

                float own = side / px;                                   // one person's patch in pixels
                float figure = saturate((own - 8) / 6);
                float tall = 0.84 + 0.26 * FrHash(c.x, c.y, 10u);
                float size = max(1.1, own * lerp(0.40, 0.66 * tall, figure));
                float3 p = float3(xz.x, FrHeight(steps), xz.y);
                // whoever owns more than the ground reaches drifts free of it, the further the higher: a cloud over the peaks
                float free = p.y - FrHeight(FrGroundSteps(zone, r.x));
                float way = 6.2832 * FrHash(c.x, c.y, 11u);
                p.xz += max(0, free) * (0.15 + 0.75 * FrHash(c.x, c.y, 12u)) * float2(cos(way), sin(way));
                float3 ws = TransformObjectToWorld(FrGlobePos(p));
                // stand clear of the ground's facets: a step of about one patch toward the eye
                ws += normalize(_WorldSpaceCameraPos - ws) * side * 1.2;
                float4 cs = TransformWorldToHClip(ws);
                float2 off = v.corner * size;                             // in pixels of a screen 1080 high
                off.y += size * 0.94 * figure;                            // a figure stands on its feet
                cs.xy += off * dots * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * cs.w;
                // a head stands in front of the slope that rises behind it: in depth alone it comes toward the eye by twice its height
                if (figure > 0)
                {
                    float4 clear = TransformWorldToHClip(ws + normalize(_WorldSpaceCameraPos - ws) * (2 * size * px * figure));
                    cs.z = clear.z / clear.w * cs.w;
                }
                #if UNITY_REVERSED_Z
                cs.z += 2e-4 * cs.w;
                #else
                cs.z -= 2e-4 * cs.w;
                #endif
                o.posCS = cs;

                // gold: who owns a million, or, where one asks who holds power, who lives in a land that holds most of it
                float high = lerp(FrOwner(steps), step(2.6, _FrHold[zone]), _FrHeld);
                float3 col = FrLit(zone, steps);
                float wake = 0.72 + 0.28 * sin(6.2832 * (j.y + t * (0.05 + 0.13 * j.x)));
                // from afar one light is as many people everywhere, so it is as bright everywhere: a crowd is bright because it is many
                float afar = FrAfar(), rich = saturate(steps / 2.6);
                float power = lerp(0.40 + 0.36 * rich, 0.66, afar) + high * (0.18 + 0.85 * saturate((steps - 3) * 0.6));
                float2 light = FrLight(tile, m, 0.22, 2.6);
                power *= wake * lerp(1, 2.0, saturate(own / 10)) * light.x * lerp(1, 0.2 + 0.8 * light.y, 0.5 + 0.5 * afar) * lerp(1, 1.3, afar);
                power *= lerp(steps < 0 ? 0.5 : 1, 1, afar);
                // under a raised sea people are still there, faint through the water
                float under = FrUnder(steps) * _FrSea.y;
                col = lerp(col, dot(col, float3(0.25, 0.55, 0.20)) * float3(0.85, 0.95, 1.15), under * 0.40);
                power *= lerp(1 + 0.6 * _FrSea.y, 0.34, under);
                float haze = 1 - FrHaze(ws);
                o.color = float4(col * power, fade * haze * _FrZone[tile].y * _FrShow.x * _FrShow.y * FrSure(tile, r.y));
                o.uv = float4(v.corner, size, figure);
                o.kind = float3(clamp(power, 0.55, 1.25), high, smoothstep(1.2, 3.2, own) * fade * haze * _FrShow.x * _FrShow.y);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv.xy;
                float dotMark = saturate(1.35 - 1.35 * length(p) * length(p));
                // close up a light is a person: a head from the side that looks the way time runs, the mind in it, and every head is blue. What
                // they own lies only round it, as a rim: grey, or gold and broader for who owns much
                float edge = 1.4 / max(i.uv.z, 1), owns = i.kind.y, bright = i.kind.x;
                const float high = 1.45, foot = -0.94;
                float2 q = (p - float2(0, foot)) / high;
                float outline = WhyHeadSide(q) * high;
                float headIn = 1 - smoothstep(-edge, edge, outline), mindIn = 1 - smoothstep(-edge, edge, WhyHeadMind(q) * high);
                // four blues from the deep shade at the neck and the back to the pale one where the lamp falls, upper left
                float lamp = saturate(0.20 + 0.90 * q.y - 0.55 * q.x);
                float3 skin = lerp(float3(0.012, 0.035, 0.20), float3(0.045, 0.14, 0.72), smoothstep(0.0, 0.45, lamp));
                skin = lerp(skin, float3(0.11, 0.34, 1.0), smoothstep(0.42, 0.72, lamp));
                skin = lerp(skin, float3(0.45, 0.70, 1.0), smoothstep(0.75, 1.0, lamp));
                skin = lerp(skin, float3(0.18, 0.50, 1.12), mindIn * headIn);
                // the edge of the head pale, and just outside it the light of what they own
                float around = exp(-pow(outline / max(lerp(0.05, 0.12, owns), 1.5 * edge), 2));
                float lip = headIn * around, hold = (1 - headIn) * around;
                float glow = 0.16 * (1 - i.kind.z) * saturate(1 - length(p * float2(1.25, 0.95)));
                float3 body = skin * (bright * headIn) + float3(0.36, 0.66, 1.0) * (0.9 * bright * lip) + i.color.rgb * (hold * lerp(1.0, 1.6, owns) + glow);
                float shape = max(headIn, hold), a = lerp(dotMark, max(shape, glow), i.uv.w);
                float3 light = lerp(i.color.rgb * dotMark, body, i.uv.w);
                shape = lerp(dotMark, shape, i.uv.w);
                clip(a - 0.004);
                return float4(light * i.color.a, saturate(i.kind.z * shape));
            }
            ENDHLSL
        }
    }
}
