// What a law's plants wear: flat triangle plates, the scales of a cup, the thorns that states throw at each other, a coin. Where a piece is
// follows from the moment of the play alone: on its twig, on its way to the ground or to another's crown, or lying there.
Shader "Why/ChLawBlade"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+20" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLawBlade"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChLaw.hlsl"

            struct Attributes
            {
                float3 pos : POSITION; // which blade; where on it: along (-1 to 1), across (-1 to 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                     // along, across; its chance; pixels along half of it
                nointerpolation half4 colour : TEXCOORD1;  // and how the light falls on its two halves
                nointerpolation half4 shine : TEXCOORD2;   // gold: how much it shines, where the light lies on it; its shape; how broad it is, of its length
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Of(int i, int row) { return LOAD_TEXTURE2D_LOD(_ClBlade, int2(i, row), 0); }

            float3 Home(ClPlant p, float3 at, bool fixed_) { return p.top + (fixed_ ? at : float3(0, p.lift, 0) + at * float3(p.wide, p.high, 0.85 * p.wide)); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int i = (int)(v.pos.x + 0.5);
                float show = _ClTime.y, t = _ClTime.x;
                if (i >= (int)_ClTime.z || show <= 0) return o;
                float4 a = Of(i, 0), b = Of(i, 1), c = Of(i, 2), d = Of(i, 3), e = Of(i, 4), f = Of(i, 5);
                int plant = (int)(a.w + 0.5), shape = (int)(f.y + 0.5);
                ClPlant p = ClPlantOf(plant);
                float3 luck = ChLuck(c.w), way = normalize(b.xyz);
                float open = saturate((t - d.x) / 0.05 + (d.x < 0 ? 1 : 0)), there = open * open * (3 - 2 * open) * (1 + 0.25 * sin(3.14159 * open));
                if (d.w > 0) there *= 1 - smoothstep(d.w, d.w + 0.05, t);
                float s = d.y > 1.5 ? 0 : saturate((t - d.y) / max(d.z - d.y, 1e-3));
                // a leaf of a heap lies on the others until it goes
                // a panel of a moat's ring stands where it is put, as a scale does
                bool panel = shape == 5, scale = shape == 1 || panel, thorn = shape == 2, coin = shape == 3, rests = shape == 4, plate = shape == 6, flies = e.w > -0.5;
                if (rests) shape = 0;
                float3 at = coin ? a.xyz : Home(p, a.xyz, scale), to = at, ahead = 0;
                // a plate of a crown is as large as its share of the bowl, so that the plates lie edge to edge however broad the crown is
                float light = p.light, dry = p.dry, size = f.x * (scale ? 1 : plate ? p.wide : p.leaf);
                // where on its bowl it lies: there it is turned as the bowl is
                float2 bowl = a.xz * float2(1, 0.944444);
                there *= s > 0 ? 1 : p.there * step(1e-4, scale ? 1 : p.wide);
                if (s > 0)
                {
                    // where it goes: to the ground, or into the crown of another
                    if (flies)
                    {
                        ClPlant q = ClPlantOf((int)(e.w + 0.5));
                        to = Home(q, e.xyz, thorn);
                        light = lerp(light, q.light, s);
                        dry = lerp(dry, q.dry, s);
                        size = lerp(size, f.x * (plate ? q.wide : q.leaf), s);
                        bowl = lerp(bowl, e.xz * float2(1, 0.944444), s);
                    }
                    else
                    {
                        to = e.xyz + float3(0, ClGround(e.x).x + _ClMoves.x, 0);
                        light = lerp(light, 1, smoothstep(0, 0.2, s));
                        dry *= 1 - 0.6 * s;
                    }

                    float3 from = at;
                    if (thorn)
                    {
                        // a throw: it flies the way it points
                        float x = s, y = s + 0.02;
                        at = lerp(from, to, x) + float3(0, 4 * f.z * x * (1 - x), 0);
                        ahead = lerp(from, to, y) + float3(0, 4 * f.z * y * (1 - y), 0) - at;
                    }
                    else if (flies)
                    {
                        float x = s * s * (3 - 2 * s), lose = sin(3.14159 * s);
                        at = lerp(from, to, x) + float3(0, 4 * f.z * x * (1 - x), 0);
                        at += lose * 0.10 * float3(sin(6.2832 * (luck.x + 1.6 * s)), 0.5 * sin(6.2832 * (luck.y + 2.1 * s)), sin(6.2832 * (luck.z + 1.4 * s)));
                    }
                    else at = coin ? lerp(from, to, s * s) : ChDown(from, to, s, luck);
                }

                size *= there * show;
                if (size <= 1e-4) return o;
                float air = s > 0 ? (1 - smoothstep(0.90, 1, s)) * smoothstep(0, 0.08, s) : 0, lies = s > 0 && !flies ? smoothstep(0.88, 1, s) : rests ? max(1 - smoothstep(0, 0.12, s), smoothstep(0.88, 1, s)) : 0;
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - at), look, along, across;
                float wind = ChWind(at), turn = ChSway(luck.x, floor(4 + 5 * luck.y)) * wind, high = f.w;
                if (panel)
                {
                    // flat, its length outward in the plane of its ring, which is tipped by as much as f.w says
                    look = normalize(float3(0, 1, -high));
                    along = way;
                    across = normalize(cross(look, along));
                }
                else if (scale)
                {
                    // up along the wall of the cup, which runs nearly level at its foot
                    look = way;
                    along = normalize(float3(normalize(a.xz + 1e-5) * -way.y, max(length(way.xz), 1e-3)).xzy + 0.20 * way);
                    across = normalize(cross(look, along));
                    look = cross(along, across);
                }
                else if (plate)
                {
                    // flat in its bowl, its point to the back or to the front, as the plates of the tree lie (Why/ChLeaf)
                    // a crown much broader than high lies in a shallower bowl (Flattest in LawPlay.cs)
                    float2 rise = float2(2 * CL_HOLLOW * bowl.x, (CL_TIP + 2 * CL_HOLLOW * bowl.y) / CL_DEEP) * saturate(2.4 * p.high / max(p.wide, 1e-4));
                    look = normalize(float3(-rise.x, 1, -rise.y));
                    along = high * normalize(float3(0, rise.y, 1));
                    across = normalize(cross(look, along));
                }
                else ChBlade(way, eye, luck, turn, along, across, look);
                if (thorn)
                {
                    along = normalize(s > 0 && s < 1 ? ahead : way);
                    across = normalize(cross(eye, along));
                    look = cross(along, across);
                }
                else if (s > 0 || rests)
                {
                    float spin = 6.2832 * (1.2 + 2.2 * luck.y) * s * (luck.z < 0.5 ? -1 : 1) + air * 0.8 * ChSway(luck.z, 9), si, co;
                    sincos(spin * (flies ? sin(3.14159 * s) : 1), si, co);
                    float3 side = across;
                    across = side * co + look * si;
                    look = look * co - side * si;
                    if (lies > 0)
                    {
                        // on the ground it lies flat, and leans on the others
                        float3 rest = normalize(0.70 * eye + float3(1.5 * (luck.x - 0.5), 0.58, 0.5 * (luck.y - 0.5))), on = normalize(float3(luck.z - 0.5, 0.25 * (luck.y - 0.5), 0.5 * (luck.x - 0.5)));
                        look = normalize(lerp(look, rest, lies));
                        along = normalize(lerp(along, on, lies));
                    }

                    across = normalize(cross(look, along));
                    along = cross(across, look);
                }

                if (coin)
                {
                    // round on the screen wherever it lies, and turning over as it falls
                    along = normalize(TransformWorldToObjectDir(UNITY_MATRIX_V[1].xyz)) * max(abs(cos(12.5664 * s)), 0.12);
                    across = normalize(TransformWorldToObjectDir(UNITY_MATRIX_V[0].xyz));
                    look = eye;
                }

                light *= coin ? 1 : ClDusk(at.y);
                float half_ = 0.5 * size, u = v.pos.y, w = v.pos.z, px;
                if (!thorn && !coin && !rests && s <= 0) at += (along * turn + across * ChSway(luck.z, floor(3 + 4 * luck.x)) * wind) * size * (scale || plate ? 0 : 0.09);
                float broad = scale ? f.z : thorn ? 0.155 : coin ? 1 : 0.866;
                float3 q = at + along * (u * half_) + across * (w * broad * (scale ? size * 0.5 : half_));
                // a plate is flat; a scale is bent round
                if (scale && !panel) q += look * (-0.07 * w * w * broad * size);
                if (thorn) q += across * (0.07 * (1 - u * u) * half_ * (luck.x < 0.5 ? -1 : 1));
                o.positionCS = ChainClip(q, px);
                o.at = float4(u, w, luck.x, half_ * px);

                // the light
                float own = frac(c.w * 13.7), day;
                if (panel) day = 0.40 + 0.30 * abs(dot(look, CH_LAMP));
                // one tone for each plate, by how it faces the lamp and a chance of its own
                else if (plate && s <= 0) day = 0.16 + 0.55 * pow(saturate(dot(normalize(look + 0.45 * (luck - 0.5)), CH_LAMP)), 2);
                else if (scale) day = 0.10 + 1.15 * pow(max(0, dot(look, CH_LAMP)), 1.4) + 0.42 * pow(max(0, 1 - abs(dot(look, eye))), 3);
                else day = ChLight(way, lerp(b.w, 0.9, p.open), lerp(high, 0.3, p.open));
                float falls = abs(dot(look, CH_LAMP));
                day = lerp(lerp(day, 0.34 + 0.30 * falls, air), 0.10 + 0.66 * falls * falls, lies) * (0.72 + 0.56 * own);
                day *= 1 + 0.4 * turn * day;
                bool after = t >= c.z;
                int kind = (int)((after ? c.y : c.x) + 0.5);
                float3 col = ClInkOf(kind);
                float strength = day * (scale ? 1.9 : 2.3), blink = 1 + 1.6 * exp(-abs(t - c.z) * 60) * (c.x != c.y ? 1 : 0);
                if (kind == 3)
                {
                    float lit = saturate(1.35 * day + 0.10), beat = frac(luck.x + _ChShow.w * floor(3 + 5 * luck.y) / 64);
                    float glint = 0.8 * luck.z * luck.z * luck.z * lit + 0.9 * exp(-pow((beat - 0.5) * 26, 2)) * own, full = (0.30 + 0.70 * own) * (0.28 + 0.72 * lit);
                    col = lerp(lerp(CH_LEAF_AMBER, CH_LEAF_GOLD, saturate(1.7 * full)), CH_LEAF_GLINT, saturate(0.7 * glint));
                    strength = 0.26 + 1.75 * full + 1.2 * glint;
                }

                // blue stays blue in the light of gold: half of it is enough there
                float golden = kind == 3 ? 0 : ClGolden(at, normalize(look * sign(dot(look, eye)) + 0.4 * way)) * (kind == 2 ? 0.5 : 1);
                strength += 1.1 * golden;
                col = lerp(col, CH_GLEAM_GOLD, saturate(0.42 * golden));
                col = lerp(col, dot(col, float3(0.35, 0.45, 0.30)).xxx * float3(0.95, 0.72, 0.52) * 0.8, saturate(dry));
                o.colour.rgb = ChInk(saturate(col * ChShown(strength * blink * light) * smoothstep(0, 0.5, show))) + 0.0016;
                o.colour.a = dot(across, CH_LAMP) * (dot(look, eye) < 0 ? -1 : 1);
                o.shine = half4(kind == 3 ? 1 - saturate(dry) : kind == 4 ? 0.6 : 0, 1.3 * (luck.y - 0.5) + 0.9 * turn + 1.6 * s, shape, broad);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float u = i.at.x, v = i.at.y, px = i.at.w, d, tone, shape = i.shine.z;
                float2 mirror = float2(v > 0 ? 1 : -1, abs(v));
                if (shape > 5.5)
                {
                    // a plate: flat, one tone, a fine light on its sides
                    float x = 0.866 * v;
                    d = 0.5 - max(-u, 0.5 * u + 0.866 * abs(x));
                    tone = 0.86 + 0.42 * exp(-max(0, d) / max(fwidth(d), 1e-4) * 0.9) * smoothstep(3.0, 8.0, px);
                    float across = (0.75 * u + 1.7 * x - i.shine.y) * 3.0;
                    tone = lerp(tone, tone * (0.72 + 0.62 * exp(-across * across)), i.shine.x);
                }
                else if (shape < 0.5)
                {
                    // a triangle in one tone, its point the way it points, with a fine light on its sides
                    float x = 0.866 * v;
                    d = 0.5 - max(-u, 0.5 * u + 0.866 * abs(x));
                    tone = 0.80 + 0.55 * exp(-max(0, d) / max(fwidth(d), 1e-4) * 0.8) + 0.06 * u;
                    tone *= 1 + 0.30 * i.colour.a;
                    float across = (0.75 * u + 1.7 * x - i.shine.y) * 3.0;
                    tone = lerp(tone, tone * (0.78 + 0.62 * exp(-across * across)), i.shine.x);
                }
                else if (shape < 1.5)
                {
                    // a scale: bent round, dark where it comes out from behind the one below, with a bright rim all along its tip
                    float edge = 1 - clamp(i.shine.w, 0.5, 1.15) * (1 - sqrt(max(0, 1 - mirror.y * mirror.y))), up = edge - u, fibre = ChHash(float2(floor((v + 1) * 6 + 0.6 * u), i.at.z * 37));
                    d = min(up, 1 - mirror.y);
                    float deep = smoothstep(-0.75, 0.70, u + 0.20 * mirror.y), off = max(0, min(up, 1.5 * (1 - mirror.y)));
                    tone = (0.62 + 0.45 * lerp(0.5, fibre, smoothstep(9, 20, px))) * (0.08 + 0.92 * deep) * (1 - 0.62 * v * v) + 1.05 * deep * exp(-off / max(0.10, 1.7 / px)) + 0.18 * deep * exp(-v * v * 60);
                    tone *= 1 + 0.40 * i.colour.a * v;
                }
                else if (shape > 4.5)
                {
                    // a panel: one tone, a fine light on its edges where there is room for it
                    float broad = i.shine.w;
                    float2 from = float2(1 - abs(u), 1 - abs(v)) / max(fwidth(i.at.xy), 1e-5);
                    d = min(1 - abs(u), (1 - abs(v)) * broad);
                    tone = 0.74 + 0.9 * (1 - smoothstep(0.4, 1.6, min(from.x, from.y))) * smoothstep(2.0, 5.0, px);
                }
                else if (shape > 2.5)
                {
                    // a coin: a raised rim, and a small triangle struck into its face
                    float r = length(float2(u, v)), lit = dot(float2(v, u), float2(-0.46, 0.89)) / max(r, 1e-3), fine = smoothstep(6, 12, px);
                    float2 q = float2(0.82 * v + 0.57 * u, 0.82 * u - 0.57 * v);
                    float struck = smoothstep(-0.03, 0.05, 0.22 - max(-q.y, 0.5 * q.y + 0.866 * abs(q.x)));
                    d = 1 - r;
                    tone = lerp(0.66 + 0.26 * u - 0.14 * v, 0.95 + 0.75 * lit, smoothstep(0.74, 0.82, r)) - 0.34 * fine * exp(-pow((r - 0.75) / 0.05, 2));
                    tone += fine * struck * (q.x < 0 ? 0.62 : 0.16);
                }
                else
                {
                    // a thorn: broadest behind its middle, a long point before; one side of it in the light
                    float x = saturate(0.5 * (u + 1)), w = min(pow(x / 0.15, 0.75), pow((1 - x) / 0.85, 1.15));
                    d = w - mirror.y;
                    tone = (v < 0 ? 1.7 : 0.42) * (0.72 + 0.5 * x) + 0.8 * exp(-pow(v / 0.10, 2));
                }

                float a = saturate(d / max(fwidth(d), 1e-4) + 0.5);
                clip(a - 0.02);
                return half4(min(i.colour.rgb * clamp(tone, 0, 3.2), 9), a);
            }
            ENDHLSL
        }
    }
}
