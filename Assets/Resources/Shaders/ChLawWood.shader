// The stems and twigs of a law's plants: bark of strands, each in the colour of what it is made of, and what is paid falling down in
// it as light.
Shader "Why/ChLawWood"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+30" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawWood"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ CL_TWIG
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChLaw.hlsl"

            struct Attributes
            {
                float3 pos : POSITION; // which stem or twig; place along it; turn round it
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 normal : TEXCOORD0;                 // w: turn round it
                float4 place : TEXCOORD1;                  // w: units along it
                float4 runs : TEXCOORD2;                   // how much falls in it, how dry it is, pixels across it, how much of a pixel it fills
                nointerpolation float4 wood : TEXCOORD3;   // what it is made of; how many strands
                nointerpolation float4 its : TEXCOORD4;    // light, its own number, how far the bark has run down, units from knot to knot
                UNITY_VERTEX_OUTPUT_STEREO
            };

        #if defined(CL_TWIG)
            // the way of a bough, a branch or a twig: it leaves what it grows on nearly as that runs, and bends to where it ends
            struct ClWay { float3 from, bend, to; };

            float4 Twig(int k, int row) { return LOAD_TEXTURE2D_LOD(_ClTwig, int2(k, row), 0); }

            float3 ClOn(ClWay w, float x, out float3 d)
            {
                float y = 1 - x;
                d = normalize(y * (w.bend - w.from) + x * (w.to - w.bend) + float3(0, 1e-5, 0));
                return y * y * w.from + 2 * x * y * w.bend + x * x * w.to;
            }

            ClWay ClReach(ClPlant p, int k, float4 end, float3 from, float3 start, float bend)
            {
                ClWay w;
                w.from = from;
                w.to = p.top + float3(0, p.lift, 0) + end.xyz * float3(p.wide, p.high, 0.85 * p.wide);
                float3 way = w.to - from, luck = float3(ChHash(float2(k, 1.3)), ChHash(float2(k, 4.1)), ChHash(float2(k, 2.9))) - 0.5;
                float far = length(way) + 1e-5;
                w.bend = from + normalize(lerp(way / far, start, bend) + 0.45 * luck) * far * 0.52;
                return w;
            }

            ClWay ClBough(ClPlant p, int k, float4 end)
            {
                return ClReach(p, k, end, p.top + float3(end.x, 0, end.z) * 0.45 * p.r1 - float3(0, 0.35 * p.r1, 0), float3(0, 1, 0), 0.42);
            }

            ClWay ClWayOf(ClPlant p, int k, float4 end, float4 more)
            {
                ClWay w = (ClWay)0;
                if (more.z < -1.5)
                {
                    // it grows from a place of its own in the crown, away from the stem
                    float3 root = p.top + float3(0, p.lift, 0) + Twig(k, 2).xyz * float3(p.wide, p.high, 0.85 * p.wide);
                    w = ClReach(p, k, end, root, normalize(root - p.top + float3(0, 0.05, 0)), 0.30);
                }
                else if (more.z < 0) w = ClBough(p, k, end);
                else
                {
                    int a = (int)(more.z + 0.5);
                    float4 end1 = Twig(a, 0), more1 = Twig(a, 1);
                    float3 from, start;
                    ClWay on = (ClWay)0;
                    if (more1.z < 0) on = ClBough(p, a, end1);
                    else
                    {
                        int b = (int)(more1.z + 0.5);
                        from = ClOn(ClBough(p, b, Twig(b, 0)), more1.w, start);
                        on = ClReach(p, a, end1, from, start, 0.5);
                    }

                    from = ClOn(on, more.w, start);
                    w = ClReach(p, k, end, from, start, 0.5);
                }

                return w;
            }
        #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                if (_ClTime.y <= 0) return o;
                int k = (int)(v.pos.x + 0.5);
                float u = v.pos.y, r, s, px;
                float3 q, w;
            #if defined(CL_TWIG)
                if (k >= (int)_ClTime.w) return o;
                float4 end = Twig(k, 0), more = Twig(k, 1);
                int i = (int)(end.w + 0.5);
                ClPlant p = ClPlantOf(i);
                if (p.there <= 0.01 || p.wide <= 1e-3) return o;
                bool own = more.z < -1.5, bough = more.z < 0 && !own;
                float out01 = own ? smoothstep(0, 0.045, _ClTime.x - Twig(k, 2).w) : 1;
                if (out01 <= 0) return o;
                ClWay way = ClWayOf(p, k, end, more);
                q = ClOn(way, u * out01, w);
                r = p.r1 * lerp(more.x, more.y, u) * (bough ? 1 + 0.55 * exp(-u * 9) : 1);
                s = u * out01 * length(way.to - way.from);
                o.its = float4(p.light * (bough ? 0.80 : 0.52 + 0.30 * u + 0.18 * ChHash(float2(k, 4.7))), i * 7 + k, 0, 0);
                o.wood.w = bough ? 9 : more.x > 0.15 ? 6 : 3;
            #else
                int i = k;
                ClPlant p = ClPlantOf(i);
                if (p.there <= 0.01) return o;
                q = ClStem(p, i, u, w);
                r = ClBroad(p, i, u, 6.2831853 * v.pos.z) * min(1, p.there);
                s = u * length(p.top - p.foot);
                o.its = float4(p.light, i, p.slide, p.knots);
                o.wood.w = clamp(round(p.r0 / 0.0017), 6, 80);
            #endif
                o.wood.xyz = p.works;
                ChainClip(q, px);
                float least = 0.70 / px;
                o.runs = float4(p.sap, p.dry, 0, min(1, r / least));
                r = max(r, least);
                o.runs.z = r * px;
                float3 side = normalize(cross(w, float3(0.2, 0, 0.98))), back = cross(side, w);
                float a = 6.2831853 * v.pos.z;
                float3 n = side * cos(a) + back * sin(a), out_ = n * r;
            #if !defined(CL_TWIG)
                // roots run out to the sides rather than toward the viewer
                out_.z *= lerp(1, 0.5, exp(-s * 9));
            #endif
                o.normal = float4(n, v.pos.z);
                o.place = float4(q + out_, s);
                o.positionCS = TransformObjectToHClip(o.place.xyz);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            #if !defined(CL_TWIG)
                // at the ground its bark runs out into grains
                clip(i.place.w - 0.022 * ChHash(floor(i.positionCS.xy / ClPixels())));
            #endif
                float3 n = normalize(i.normal.xyz), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place.xyz);
                // strands of unlike breadth that wander as they climb
                float s = i.place.w + i.its.z, key = i.its.y * 13.1, a = 6.2831853 * i.normal.w;
                float turn = i.normal.w * i.wood.w + (0.011 * sin(3 * a + key) + 0.008 * sin(5 * a + 2 * key + 3 * s) + 0.005 * sin(8 * a - 4 * s)) * i.wood.w, cell = floor(turn), across = turn - cell - 0.5;
                cell = cell < 0 ? cell + i.wood.w : cell >= i.wood.w ? cell - i.wood.w : cell;
                // strands thinner than two pixels are seen as one surface, in what there is most of
                float thinner = fwidth(turn), fine = saturate(1.35 - 3 * thinner), local = 1 / max(thinner, 0.02);
                float3 most = i.wood.xyz * (thinner > 0.45 ? 1 : 0);
                float which = most.x + most.y + most.z <= 0 ? ChWhich(i.wood.xyz, ChHash(float2(cell, key))) : most.x >= max(most.y, most.z) ? 0 : most.y >= most.z ? 1 : 2;
                float3 col = ClInkOf((int)(which + 0.5));

                // bark: strands that lie beside each other, rough along their way
                float own = ChHash(float2(cell, key + 1.7)), rough = 0.45 + 0.75 * ChDrift(s * 13 + cell * 3.7, cell + key) + 0.40 * (ChDrift(s * 61 + cell * 1.3, cell + key + 5) - 0.5);
                // a broad strand is made of finer ones
                float many_ = max(2, floor(local / (3 * ClPixels()))), thin = ChDrift(s * 23 + 7 * own, floor((across + 0.5) * many_) + 3 * cell + key);
                rough *= lerp(1, 0.42 + 0.95 * thin, saturate((local / ClPixels() - 5) / 6));
                float dusk = ClDusk(i.place.y), grain = lerp(0.60, (0.52 + 0.48 * cos(6.2832 * across)) * rough * (0.45 + 1.0 * own), fine);
                float day = ChDay(n, eye), strength = 1.15 * day * grain;
            #if !defined(CL_TWIG)
                // it comes out of the ground, and its top lies under its crown
                strength *= 0.30 + 0.70 * smoothstep(0.0, 0.16, i.place.w);
                if (i.its.w > 0)
                {
                    // knots go round it one over the other: by them one sees that it runs
                    float knot = (frac(s / i.its.w + 0.37 * i.its.y) - 0.5) * i.its.w, thick = max(0.0050, 1.1 * fwidth(s)), below = knot + 1.9 * thick;
                    strength *= 1 - 0.62 * exp(-knot * knot / (thick * thick)) + 0.95 * exp(-below * below / (thick * thick));
                }
            #endif
                float golden = ClGolden(i.place.xyz, n) * (which > 1.5 ? 0.5 : 1);
                strength += 1.1 * golden * (0.35 + 0.65 * grain);
                col = lerp(col, CH_GLEAM_GOLD, saturate(0.45 * golden));
                col = lerp(col, dot(col, float3(0.35, 0.45, 0.30)).xxx * float3(0.95, 0.78, 0.62) * 0.75, saturate(i.runs.y));

                // what is paid falls in it, strand by strand
                float falls = ChHash(float2(cell, key + 3.3)), way = s * 1.7 + 1.5 * ChFlowOf(falls) + falls * 7.1, drop = frac(way), many = ChHash(float2(floor(way), cell + key));
                float head = pow(max(0, 1 - drop / 0.30), 1.8) * smoothstep(0, 0.035, drop);
                // a drop is a thread, however broad the strand is it runs in
                float thread = across * local / (min(0.30 * local, 1.5 * ClPixels()) * (0.45 + 0.55 * sqrt(head)));
                float runs = head * step(many, 0.55 * i.runs.x) * exp(-thread * thread) * saturate(2.2 - 4 * thinner) * saturate(dot(n, eye) * 1.7 - 0.1);
                float3 light = ChInk(saturate(col * ChShown(strength * i.its.x * dusk))) + 0.0016;
                light += (col * 1.9 + 0.16) * runs * i.its.x * dusk * 1.7 * (1 - i.runs.y);
                return half4(clamp(light, 0, 9) * i.runs.w * smoothstep(0, 0.5, _ClTime.y), 1);
            }
            ENDHLSL
        }
    }
}
