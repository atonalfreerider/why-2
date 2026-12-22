// The years ahead as roads (PersonRoads): cut slabs one behind the other, each road as broad as the share of the lives that go there, placed from
// a small table (a column for each road: from, to, breadth, what of it is beyond the gold line and widely known). What lies near is closed;
// toward the twentieth year the plates come apart, grow shorter and tilt. One road at a time is walked, and its plates light under the feet. The
// struts from the hands, the beam from the mind and the glow under the walker are only light, drawn with the same vertices' law by a second
// material. Metres of the stage: x to their right, y up, z ahead.
Shader "Why/PnRoad"
{
    Properties
    {
        _Origin ("The start plate, metres of the stage; how far old roads have given way to new ones", Vector) = (0, 0.02, 0.55, 1)
        _Shown ("Light, how far into the years they are open, night", Vector) = (1, 1.1, 0, 0)
        _Touch ("Share of the plates that light for what is touched", Vector) = (0, 0, 0, 0)
        _Walker ("Where the walker stands, the way it faces (radians)", Vector) = (0, 0, 0, 0)
        _Step ("Its stride, its height (0: none), how far ahead it is, how much the upper roads lean", Vector) = (0, 0.16, 0, 0)
        _Step2 ("How much of the start is beyond the gold line", Vector) = (0, 0, 0, 0)
        _Trail ("How much of the walked road's light is left", Vector) = (0, 0, 0, 0)
        _HandR ("The right palm, metres", Vector) = (0.45, 0.04, 0.4, 0)
        _HandL ("The left palm, metres", Vector) = (-0.55, 0.04, 0.3, 0)
        _Mind ("The head they think with, metres", Vector) = (0, 0.7, 0, 0)
        _Beam ("Where the beam falls, half its breadth", Vector) = (0, 0, 1, 0)
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+12" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Origin, _Shown, _Touch, _Walker, _Step, _Step2, _Trail, _HandR, _HandL, _Mind, _Beam;
            CBUFFER_END

            TEXTURE2D_FLOAT(_PnRoad);
            TEXTURE2D_FLOAT(_PnRoadWas);
            float _PnPath[8];      // the road that is walked, one slot for each interval
            float4 _PnBars[3];     // the cut bars at 5, 10 and 20 years: from, to across, ahead, there at all

            #define PN_FAR 1.7937  // metres ahead of the start at which the twentieth year lies (PersonRoads.Far)

            struct Attributes
            {
                float3 pos : POSITION;   // of a slab: across, level (1 ridge, -1 below), along; of the walker: metres of a figure one metre high
                float4 what : TEXCOORD0; // slot, number of the plate, how many there can be, what it is
                float3 corner : TEXCOORD1;
                float3 turns : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                  // as the eye sees it, z away from it
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 tier : TEXCOORD3;  // colour, chance of the facet's own
                nointerpolation float4 more : TEXCOORD4;  // light that runs over it, white edges, how bright in all, kind
                float2 soft : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Cell(Texture2D t, int slot, int row) { return LOAD_TEXTURE2D_LOD(t, int2(slot, row), 0); }

            float Thick(float far) { return lerp(0.017, 0.010, far); }

            // light that runs from plate to plate toward the years: one lights as the last goes out
            float Runs(float ahead, float phase)
            {
                float d = frac(PnRun(0.3) - ahead * 0.75 - phase);
                return smoothstep(0.0, 0.11, d) * exp(-d * 8.0);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int slot = (int)(v.what.x + 0.5), idx = (int)(v.what.y + 0.5), kind = (int)(v.what.w + 0.5);
                float3 q = 0, tier = PN_MIND;
                float lit = 0, white = 0, own = 0.5, bright = 1;
                bool joins = false;
                // at a door that looks elsewhere the roads are not there at all
                float present = smoothstep(0.20, 0.45, _Shown.x), much = lerp(0.55, 1.15, saturate((_Shown.x - 0.3) / 0.7)) * lerp(1.0, 0.28, _Shown.z) * _PnShow.x;
                o.corner = v.corner;
                o.turns = v.turns;

                if (kind == 0)
                {
                    uint k = (uint)slot / 42u, from = ((uint)slot / 7u) % 6u, to = (uint)slot % 7u;
                    float4 a = Cell(_PnRoad, slot, 0), b = Cell(_PnRoad, slot, 1), c = Cell(_PnRoad, slot, 2);
                    float4 a0 = Cell(_PnRoadWas, slot, 0), b0 = Cell(_PnRoadWas, slot, 1), c0 = Cell(_PnRoadWas, slot, 2);
                    float blend = saturate(_Origin.w * 1.3 - 0.3 * frac(slot * 0.618034));
                    blend = blend * blend * (3 - 2 * blend);
                    float wide = lerp(b0.x, b.x, blend);
                    if (wide <= 0.0005) return o;
                    // a road that is new or goes away keeps its place and only grows or thins
                    if (b0.x <= 0) { a0 = a; b0.yzw = b.yzw; c0 = c; }
                    if (b.x <= 0) { a = a0; b.yzw = b0.yzw; c = c0; }
                    a = lerp(a0, a, blend);
                    b.yzw = lerp(b0.yzw, b.yzw, blend);
                    b.y = round(b.y);
                    c = lerp(c0, c, blend);

                    // as many plates as fit on it, along its own length: they grow shorter and stand further apart with the years
                    float z0 = c.z, z1 = c.w, far = saturate(0.5 * (z0 + z1) / PN_FAR);
                    // a road that crosses is one ramp with hardly a joint; on a narrow road the joints are narrower too, so that it stays one line
                    bool crosses = b.y > 1.5 && b.y < 2.5;
                    joins = crosses;
                    float arc = length(float3(a.z - a.x, a.w - a.y, z1 - z0)), pitch = crosses ? 0.060 : lerp(0.108, 0.082, far);
                    float gap = lerp(0.011, 0.036, smoothstep(0.05, 0.9, far)) * (crosses ? 0.15 : lerp(0.12, 1.0, saturate(wide / 0.2)));
                    int most = (int)(v.what.z + 0.5), n = clamp((int)round(arc / pitch), 1, most);
                    if (idx >= n) return o;
                    // every road leaves its lane and arrives in the next one along them, never at a corner (PersonRoads.Along is the same)
                    float t = (idx + 0.5) / n, e = t * t * (3 - 2 * t), de = 6 * t * (1 - t);
                    float3 mid = float3(lerp(a.x, a.z, e), lerp(a.y, a.w, e), lerp(z0, z1, t));
                    mid.x += _Step.w * mid.z * smoothstep(0.15, 0.65, mid.y);
                    float3 f = normalize(float3((a.z - a.x) * de, (a.w - a.y) * de, max(1e-4, z1 - z0)));
                    float3 side = normalize(cross(float3(0, 1, 0), f)), up = cross(f, side);

                    float3 h = PnDice((uint)slot, (uint)idx + 3u);
                    // (a narrow road tumbles less, or it would be crumbs and no road)
                    float loose = smoothstep(0.35, 1.0, mid.z / PN_FAR) * (crosses ? 0.2 : lerp(0.3, 1.0, saturate(wide / 0.16)));
                    float roll = (h.x - 0.5) * 0.85 * loose, nod = (h.y - 0.5) * 0.55 * loose;
                    float3 rs = side * cos(roll) + up * sin(roll), ru = up * cos(roll) - side * sin(roll);
                    float3 rf = f * cos(nod) + ru * sin(nod);
                    ru = ru * cos(nod) - f * sin(nod);
                    mid += float3(0, 0.016 * loose * sin(6.2832 * (PnRun(0.07 + 0.05 * h.z) + h.z)), 0);

                    // the plates open toward the years, one after the other
                    float open = saturate((_Shown.y - mid.z / PN_FAR) * 7);
                    float halfW = 0.5 * wide * present * sqrt(open), halfL = 0.5 * max(0.012, arc / n - gap) * (1 - 0.22 * loose) * present * open;
                    if (halfL < 0.001) return o;
                    float level = v.pos.y > 0.5 ? min(0.050, 0.17 * wide) : v.pos.y < -0.5 ? -Thick(far) : 0;
                    float in_ = v.pos.y < -0.5 ? 1.0 : 0.0, bevel = min(0.010, 0.4 * halfW);
                    float across = v.pos.x * max(0.002, halfW - in_ * bevel), along = v.pos.z * max(0.002, halfL - in_ * min(bevel, 0.4 * halfL));
                    // each plate is an arrowhead toward the years, the more the broader the road
                    along += (0.5 - abs(v.pos.x)) * min(0.085, 0.42 * halfW);
                    q = _Origin.xyz + mid + rs * across + ru * level + rf * along;

                    // beyond the line where nine of ten earn less, so many of its plates as there are of its lives; widely known ones have white edges
                    float3 h2 = PnDice((uint)slot + 977u, (uint)idx * 2u + (v.what.w > kind ? 12u : 11u));
                    float gilt = lerp(b.z, b.w, e), famous = lerp(c.x, c.y, e);
                    tier = h2.x < gilt ? PN_GOLD : PN_MIND;
                    white = h2.y < famous ? 1 : 0;
                    // the two sides of the ridge are two tones
                    own = saturate(0.2 + 0.6 * h.z + (v.what.w - kind) * 1.4);

                    lit = 0.10 + 0.65 * Runs(mid.z, from * 0.13);
                    // what is touched: so many of the plates light up as its part is of all they put out, each in its own colour
                    if (h2.z < _Touch.x) lit += 1.3;
                    // a crossing is the smaller thing: it has no lit rails, and lies back until it is walked
                    if (crosses) bright = 0.50;
                    if (b.y > 2.5) { lit = 0; bright = lerp(0.75, 0.16, saturate(t * 1.2)); tier = PN_MIND; white = 0; }
                    if (abs(_PnPath[k] - slot) < 0.5)
                    {
                        // the road that is walked: each plate lights as it is stepped on and stays so for a moment
                        float back = _Step.z - mid.z;
                        float trod = smoothstep(-0.05, 0.02, back);
                        float fresh = trod * exp(-max(0, back) / 0.24);
                        lit += _Trail.x * (0.06 + trod * 0.12 + 2.0 * fresh);
                        white = max(white, _Trail.x * fresh * 0.8);
                        if (crosses) bright = lerp(bright, 1.0, _Trail.x);
                        bright *= 1 + 0.08 * _Trail.x;
                    }
                    else bright *= 1 - 0.18 * _Trail.x;
                }
                else if (kind == 1)
                {
                    float4 bar = _PnBars[slot];
                    float open = saturate((_Shown.y - bar.z / PN_FAR) * 7) * present;
                    if (bar.w < 0.5 || open <= 0.01) return o;
                    float mid = 0.5 * (bar.x + bar.y), halfW = 0.5 * (bar.y - bar.x) * open;
                    q = _Origin.xyz + float3(mid + v.pos.x * halfW, (v.pos.y < -0.5 ? -0.016 : v.pos.y > 0.5 ? 0.006 : 0) - 0.030, bar.z + v.pos.z * 0.014);
                    bright = 0.62;
                    tier = lerp(PN_MIND, PN_WHITE, 0.25);
                    lit = 0.30;
                }
                else if (kind == 2)
                {
                    float open = saturate(_Shown.y * 8) * present;
                    if (open <= 0.01) return o;
                    float in_ = v.pos.y < -0.5 ? 0.012 : 0;
                    q = _Origin.xyz + float3(v.pos.x * (0.34 - in_) * open, v.pos.y > 0.5 ? 0.016 : v.pos.y < -0.5 ? -0.03 : 0, v.pos.z * (0.065 - in_) - 0.035);
                    lit = 0.6 + 0.4 * Runs(0, 0);
                    float3 h3 = PnDice(3u, 5u);
                    tier = h3.x < _Step2.x ? PN_GOLD : PN_MIND;
                }
                else if (kind == 3)
                {
                    // three struts of light from each palm hold the first plates
                    uint strut = (uint)slot, hand = strut / 3u, j = strut % 3u;
                    float sx = hand == 0 ? 1.0 : -1.0;
                    float3 from = (hand == 0 ? _HandR.xyz : _HandL.xyz) + float3(0, 0.012, 0.015);
                    float3 to = _Origin.xyz + float3(sx * (0.32 - 0.13 * (float)j), -0.006, j == 0 ? 0.02 : j == 1 ? 0.19 : 0.09);
                    float3 p = lerp(from, to, v.pos.y), eye = TransformWorldToObject(_WorldSpaceCameraPos);
                    float3 side = normalize(cross(to - from, eye - p) + 1e-6);
                    q = p + side * v.pos.x * 0.0050;
                    float d = frac(PnRun(0.55) - (idx / v.what.z) * 0.75 - strut * 0.19);
                    float pulse = smoothstep(0.0, 0.16, d) * exp(-d * 4.5);
                    tier = lerp(PN_MIND, PN_WHITE, 0.35);
                    bright = (0.35 + 1.1 * pulse) * saturate(_Shown.y * 6) * present * (1 - _Shown.z) * _PnShow.x;
                    o.soft = float2(v.pos.x, 0);
                }
                else if (kind == 4)
                {
                    // the mind tries a road: a faint cut beam from the head to the stretch it is thinking of
                    bright = _Trail.y * present * _PnShow.x;
                    if (bright <= 0.01) return o;
                    q = v.pos.y > 0.5 ? _Mind.xyz : _Beam.xyz + float3(v.pos.x * _Beam.w, 0.004, v.pos.z * 0.10);
                    tier = PN_MIND;
                    bright *= ((uint)slot & 1u) == 0u ? 0.028 : 0.048;
                    o.soft = float2(v.pos.y, 0);
                }
                else if (kind == 5)
                {
                    bright = present * _PnShow.x;
                    if (_Step.y <= 0.001 || bright <= 0.01) return o;
                    q = _Walker.xyz + float3(v.pos.x * 0.11, 0.004, v.pos.z * 0.11);
                    tier = lerp(PN_MIND, PN_WHITE, 0.45);
                    bright *= 0.55 * _Step.y / 0.17;
                    o.soft = v.pos.xz;
                }
                else
                {
                    // the walker: legs swing about the hips, arms about the shoulders
                    int part = kind - 10;
                    if (_Step.y <= 0.001) return o;
                    float3 p = v.pos;
                    float sx = (part == 2 || part == 4) ? 1.0 : -1.0, phase = _Step.x + (sx > 0 ? 0 : 3.14159265);
                    if (part >= 2)
                    {
                        float swing = sin(phase) * (part >= 4 ? -0.60 : 0.55), c = cos(swing), s = sin(swing);
                        p = float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
                        p += part >= 4 ? float3(sx * 0.165, 0.79, 0) : float3(sx * 0.058, 0.47, 0);
                    }

                    p.y += 0.022 * abs(cos(_Step.x));
                    p *= _Step.y;
                    float cy = cos(_Walker.w), sy = sin(_Walker.w);
                    q = _Walker.xyz + float3(p.x * cy + p.z * sy, p.y, -p.x * sy + p.z * cy);
                    tier = part == 2 || part == 3 ? PN_MATTER : part == 1 ? PN_MIND : PN_LIFE;
                    own = 0.5;
                    lit = 1.1;
                    much = max(much, 0.95 * _PnShow.x);
                }

                float3 world = TransformObjectToWorld(q), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(view.x, view.y, -view.z);
                o.tier = float4(tier, own);
                float under = PnUnder(o.positionCS, kind >= 10 ? 0.0 : 0.62);
                o.more = float4(lit, white, bright * (kind < 3 || kind >= 10 ? much : 1) * under, joins ? 6 : kind);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                int kind = (int)(i.more.w + 0.5);
                if (kind == 3)
                {
                    float a = saturate(1 - i.soft.x * i.soft.x);
                    return half4(i.tier.rgb * i.more.z * a, 0);
                }

                if (kind == 4)
                {
                    // it thickens toward the road, thin at the head
                    float toward = 1.15 - i.soft.x;
                    return half4(i.tier.rgb * i.more.z * toward, 0);
                }

                if (kind == 5)
                {
                    float a = max(0, exp(-3.2 * dot(i.soft, i.soft)) - 0.04);
                    return half4(i.tier.rgb * i.more.z * a * 0.5, 0);
                }

                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.tier.a, 0.85);
                float edge = WhyFacetEdge(i.corner, i.turns, 1.15, 0.08) * (kind == 6 ? 0.3 : 1.0);
                float3 colour = WhyFacetLight(i.tier.rgb, tone + 0.03, edge * (1.0 + 0.3 * i.more.x), i.more.x);
                colour += PN_WHITE * edge * i.more.y * 0.75;
                return half4(colour * i.more.z, 1);
            }
            ENDHLSL
        }
    }
}
