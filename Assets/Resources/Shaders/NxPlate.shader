// Everything of the river of "What next" is cut from facets (Docs/handoff/forms.md). What is known lies west of the curtain: every
// strand a flat bundle of arrow-shaped plates, edge to edge, with light that runs from plate to plate. What may come lies east of it
// as roads: the ways of a strand sorted by where they end up, each road as broad as the share of the ways that go there (half between
// the ends of the inner range, fifteen in a hundred on either side up to the ends of the outer one, one in ten beyond). Its plates come
// apart, grow shorter and tilt with the years. What came is closed again, and turns white where it left the range. The small streams
// (causes, what somebody said, the two rivers of a stop) are cut the same way. NextGpu.cs makes the mesh and writes the tables.
Shader "Why/NxPlate"
{
    Properties
    {
        _Counts ("Plates of a road, pieces of what came, length of a plate of the river, pieces of a stream", Vector) = (22, 40, 0.26, 72)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyNext.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Counts;
            CBUFFER_END

            float _NxTrying;    // how far the roads of the one strand are open that the eye is on (NextGpu.cs)

            struct Attributes
            {
                float3 pos : POSITION;      // in its plate: along 0 to 1, across -1 to 1 (0: the ridge), 1 behind it
                float4 what : TEXCOORD0;    // strand or small stream, road (0 far below to 4 far above), number of the plate, what it is
                float3 corner : TEXCOORD1;
                float3 turns : TEXCOORD2;   // of each side: 1 a long edge, 0.5 an end, 0 a ridge
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                  // as the eye sees it, z away from it
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 tier : TEXCOORD3;  // colour, the facet's own chance
                nointerpolation float4 more : TEXCOORD4;  // light that runs over it, white, how bright, how bright its edges
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float3 PALE = float3(0.80, 0.86, 1);
            // what holds a thing back: without colour
            static const float3 ASH = float3(0.30, 0.34, 0.42);

            // one plate lights as the last goes out, as on a circuit (1229 times in the clock's round)
            float Runs(float phase)
            {
                float d = frac(_NxShow.w * 1229.0 / 4096.0 - phase);
                return smoothstep(0.0, 0.11, d) * exp(-d * 7.0);
            }

            float Sway(float chance) { return sin(6.2831853 * (_NxShow.w * floor(200 + 260 * chance) / 4096.0 + chance * 7.0)); }

            // a plate is shown or left out whole: one corner left out alone would draw the others toward it, as a wire
            bool Unshown(float3 a, float3 b) { float x = 0.5 * (a.x + b.x); return x > _NxShow.x || x < _NxShow.y; }

            // a cut plate from one place to another: half its breadth, how far its ridge stands out, and its arrow point toward the end
            float3 Plate(float3 a, float3 b, float wide, float ridge, float thick, float roll, float3 pos)
            {
                float3 f = b - a;
                float len = max(length(f), 1e-5);
                f /= len;
                float3 across = normalize(cross(f, float3(0, 0, -1)) + float3(0, 1e-5, 0)), front = cross(across, f);
                float c = cos(roll), s = sin(roll);
                float3 ac = across * c + front * s, fr = front * c - across * s;
                float mid = 1.0 - abs(pos.y), tip = min(0.75 * wide, 0.45 * len);
                return lerp(a, b, pos.x) + ac * pos.y * wide + f * mid * tip + fr * (mid * ridge * wide - pos.z * thick);
            }

            // the middle of an arm, and what a lane holds there: its height over the arm's lane, at one of the knots
            float Lane(int s, int road, float knot, out float mid)
            {
                float4 range = NxArmAt(2 * s, knot), run = NxArmAt(2 * s + 1, knot);
                mid = run.w;
                // the middle of the fifteen in a hundred on either side; the one in ten beyond lies half as far again past the end
                float off = road == 0 ? range.x - 0.55 * (range.y - range.x) : road == 1 ? 0.5 * (range.x + range.y) : road == 2 ? run.w :
                    road == 3 ? 0.5 * (range.z + range.w) : range.w + 0.55 * (range.w - range.z);
                return off - run.w;
            }

            // the roads are sorted at every fifth year and run straight from one of these knots to the next
            void Sorted(int s, int road, float on, out float mid, out float off)
            {
                float each = _NxTime.w <= 6.5 ? 2.0 / _NxTime.w : 5.0 / _NxTime.w, from = floor(on / each) * each;
                from = min(from, max(0, ceil(1.0 / each - 0.001) - 1) * each);
                float to = min(1.0, from + each), f = saturate((on - from) / max(1e-4, to - from)), m0, m1;
                float o0 = Lane(s, road, from, m0), o1 = Lane(s, road, to, m1);
                mid = lerp(m0, m1, f);
                off = lerp(o0, o1, f);
            }

            // how much one asks about a strand: 1 it has the stage, or the pointer is on it
            float Asked(NxStrand k) { return smoothstep(1.03, 1.30, k.glow); }

            // while nothing is asked, the roads of one strand after the other open (NextGpu.cs says whose)
            float Tried(int s) { return LOAD_TEXTURE2D_LOD(_NxStrand, int2(s, 3), 0).x; }

            // all of the roads of a strand, side by side: as broad as it is thick, and broad enough to be read when one asks about it
            float Breadth(float radius, float asked) { return lerp(2.0 * radius, max(2.6 * radius, 0.58), asked); }

            // how much is left of one that has stepped back
            float Stays(NxStrand k) { return smoothstep(0.10, 0.55, k.glow); }

            // one facet, one colour, each tier in its true share; closed plates take theirs in runs, or a strand would be a checkerboard
            float Share(float run, float seed) { return frac(run * 0.6180340 + NxHash(float2(seed, 2.3))); }

            struct Cut
            {
                float3 p;
                float3 tier;
                float own, lit, white, bright, edges;
            };

            bool River(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5), i = (int)(v.what.z + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return false;
                NxStrand k = NxLoad(s);
                float len = _Counts.z, x0 = _NxEnds.x + i * len, cut = _NxTime.x;
                if (x0 >= cut - 0.02) return false;
                float mx = min(x0 + 0.5 * len, cut);
                NxRiver m = NxRiverAt(mx);
                float2 am = NxPastAt(s, m.year);
                if (0.5 * m.radius * (sin(am.y) - sin(am.x)) < 0.0015) return false;
                // the joint this corner belongs to; its arrow point is its own, so that the next plate fits into it
                float joint = min(x0 + v.pos.x * len, cut), mid = 1.0 - abs(v.pos.y);
                NxRiver r = NxRiverAt(joint);
                float2 a = NxPastAt(s, r.year);
                float half = 0.5 * r.radius * (sin(a.y) - sin(a.x));
                // the arrow point of the last one ends at the curtain
                float x = min(joint + mid * min(0.9 * half, 0.4 * len), cut);
                // before the first year that was measured the plates come apart and grow small: nothing closed stands where nothing is known
                float thin = NxThin(mx), unknown = saturate(m.early / 2.5), gap = 0.93 - 0.55 * unknown;
                x = lerp(mx, x, 1.0 - 0.6 * unknown);
                float turn = 0.5 * (a.x + a.y) + NxTwist(x) + 0.5 * (a.y - a.x) * v.pos.y * gap * thin;
                float out_ = r.radius + mid * min(0.55 * half, 0.085) + 0.02 * unknown * Sway(NxHash(float2(i, s)));
                o.p = float3(x, _NxEnds.z + r.bed.x, r.bed.y) + out_ * float3(0, sin(turn), -cos(turn));
                o.tier = NxTier(k, Share(floor((i + 5.0 * NxHash(float2(s, 8.8))) / 5.0), s));
                o.own = NxHash(float2(s + 0.5, i + (v.pos.y > 0 ? 0.5 : 0)));
                o.lit = Runs(i * 0.085 + NxHash(float2(s, 9.1)));
                // the youngest years are the brightest
                o.bright = _NxRun.w * thin * exp(-1.5 * m.early) * (0.20 + 0.80 * saturate(k.glow)) * min(1.25, max(0.8, k.glow)) * lerp(0.62, 1.0, smoothstep(cut - 6.0, cut, x));
                // the river's own back and belly: there the form turns
                float outer = v.pos.y > 0 ? smoothstep(1.25, 1.5, a.y) : smoothstep(1.25, 1.5, -a.x);
                o.edges = 0.22 + 0.78 * outer;
                return true;
            }

            bool CutFace(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return false;
                NxStrand k = NxLoad(s);
                float x = _NxTime.x;
                NxRiver r = NxRiverAt(x);
                float2 a = NxPastAt(s, r.year);
                if (a.y - a.x < 0.012) return false;
                float turn = 0.5 * (a.x + a.y) + 0.5 * (a.y - a.x) * (2.0 * v.pos.x - 1.0) * 0.90;
                float deep = v.pos.y > 0.5 ? r.radius : 0.10 * r.radius;
                o.p = float3(x + 0.004, _NxEnds.z + r.bed.x + r.radius * sin(turn) * (v.pos.y > 0.5 ? 1.0 : 0.985), r.bed.y - deep * cos(turn));
                o.tier = NxTier(k, NxHash(float2(s, 4.4)));
                o.own = NxHash(float2(s, 1.7));
                o.lit = 0.35 + 0.5 * Runs(NxHash(float2(s, 9.1)) + 0.085 * ((x - _NxEnds.x) / _Counts.z));
                o.bright = _NxRun.w * NxThin(x) * (0.20 + 0.80 * saturate(k.glow));
                o.edges = 0.9;
                return true;
            }

            bool Road(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5), road = (int)(v.what.y + 0.5), i = (int)(v.what.z + 0.5), most = (int)(_Counts.x + 0.5);
                if (s >= (int)(_NxRun.z + 0.5) || i >= most + (road == 2 ? 3 : 0)) return false;
                NxStrand k = NxLoad(s);
                float stays = Stays(k) * k.there, asked = Asked(k), tried = Tried(s), shown = max(asked, tried);
                bool middle = road == 2;
                // at rest a strand is one road, all its ways together
                if (stays <= 0.02 || !middle && shown <= 0.02) return false;
                // plates grow shorter and stand further apart with the years; past the year that is told only single small ones go on
                float u0 = (float)i / most, u1 = (float)(i + 1) / most, t0, t1;
                bool past = i >= most;
                if (past)
                {
                    t0 = 1.0 + 0.040 * (i - most) + 0.012;
                    t1 = t0 + 0.016 - 0.003 * (i - most);
                    if (t0 > _NxTime.z + 0.02) return false;
                }
                else
                {
                    t0 = u0 * (1.35 - 0.35 * u0);
                    float next = u1 * (1.35 - 0.35 * u1);
                    t1 = lerp(t0, next, 1.0 - lerp(0.04, 0.40, smoothstep(0.05, 0.95, t0)));
                }
                float tm = 0.5 * (t0 + t1), on = min(tm, 1.0);
                float4 run = NxArmAt(2 * s + 1, on);
                if (run.y <= 1e-4) return false;

                // the five roads stand side by side at the curtain: together they are the strand
                const float share[5] = { 0.10, 0.15, 0.50, 0.15, 0.10 };
                const float stack[5] = { -0.45, -0.325, 0.0, 0.325, 0.45 };
                // opened, every road is as broad as its share of the ways; closed, the middle one carries them all
                float whole = max(Breadth(run.y, asked), 0.46 * tried), wide = whole * (middle ? lerp(1.0, share[2], shown) : share[road] * shown);
                float mid, off, mid0, off0, mid1, off1;
                Sorted(s, road, on, mid, off);
                Sorted(s, road, min(t0, 1.0), mid0, off0);
                Sorted(s, road, min(t1, 1.0), mid1, off1);
                float part;
                float3 a = NxLaneAt(k, t0, part), b = NxLaneAt(k, t1, part);
                float beside = (stack[road] * whole + (road - 2) * 0.010) * shown;
                a.y += mid0 + off0 * shown + beside;
                b.y += mid1 + off1 * shown + beside;
                // the open ones come to the front, over the others
                float z = 0.035 * abs(road - 2) + 0.0017 * s - 0.30 * tried;
                a.z += z;
                b.z += z;

                float3 h = float3(NxHash(float2(31 * s + road, i + 0.3)), NxHash(float2(31 * s + road, i + 0.7)), NxHash(float2(31 * s + road, i + 1.9)));
                float loose = smoothstep(0.08, 0.95, tm) * (middle ? 0.65 : 1.0);
                // beyond where the middle can be told its road is broken and strewn over the inner range
                float untold = middle ? smoothstep(k.sure - 0.02, k.sure + 0.08, on) : 0;
                if (untold > 0)
                {
                    float4 range = NxArmAt(2 * s, on);
                    float strew = untold * (h.x - 0.5) * 0.55 * (range.z - range.y);
                    a.y += strew;
                    b.y += strew;
                    wide *= 1.0 - 0.55 * untold;
                    loose = max(loose, untold);
                }
                // and where not even the range is known they go, one after the other
                if (k.lost && h.z > NxKnowing(k, on)) return false;

                float drift = 0.022 * loose * Sway(h.z);
                a.y += drift;
                b.y += drift;
                float nod = (h.y - 0.5) * 0.5 * loose * (b.x - a.x);
                a.y -= nod;
                b.y += nod;

                float front = NxFront(k), h0 = tm * _NxTime.w;
                float ran = _NxRun.y * smoothstep(0.03, -0.03, on - front / _NxTime.w) * step(0.01, front);
                float small = stays * (past ? 0.45 : 1.0) * (1.0 - 0.22 * loose);
                // what came has a dark room round it
                if (ran > 0)
                {
                    float3 lane = NxLaneAt(k, on, part);
                    float near_ = abs(0.5 * (a.y + b.y) - lane.y - NxArmAt(2 * s + 1, on).x);
                    small *= lerp(1.0, smoothstep(0.3 * whole, 0.3 * whole + 0.05 + 0.5 * wide, near_), ran * lerp(0.6, 1.0, asked));
                }
                if (small < 0.03 || wide < 0.001) return false;
                float thick = 0.030;
                o.p = Plate(a, b, 0.5 * wide * small, lerp(0.75, 0.55, loose), thick, (h.x - 0.5) * 1.5 * loose * (1.0 - 0.5 * untold), v.pos);
                if (Unshown(a, b)) return false;
                o.tier = NxTier(k, Share(floor((i + road) / 3.0), s));
                o.own = frac(h.z * 3.1 + (v.pos.y > 0 ? 0.31 : 0));
                o.lit = Runs(on * 1.6 + 0.37 * s) * (middle ? 0.9 : 0.5) + 0.40 * tried;
                float kept = middle ? 1.0 : (abs(road - 2) == 1 ? 0.85 : 0.70) * shown;
                // what did not happen steps back once one knows what did
                o.bright = _NxRun.w * NxThin(o.p.x) * kept * min(1.2, k.glow) * lerp(0.92, 0.68, loose) * lerp(1.0, k.fate > 0 ? 0.55 : 0.24, ran) * (past ? 0.5 : 1.0) * (1.0 - 0.45 * untold)
                    // while the roads of one are open the others wait
                    * (1.0 - 0.68 * _NxTrying * (1.0 - saturate(2.0 * tried)));
                o.edges = middle ? 0.75 : 0.65;
                return true;
            }

            bool Came(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5), i = (int)(v.what.z + 0.5), most = (int)(_Counts.y + 0.5);
                if (s >= (int)(_NxRun.z + 0.5) || i >= most) return false;
                NxStrand k = NxLoad(s);
                float front = NxFront(k) / _NxTime.w, stays = Stays(k) * k.there, asked = Asked(k);
                float t0 = (float)i / most;
                if (front < 0.004 || stays <= 0.02 || t0 >= front) return false;
                float t1 = min((float)(i + 1) / most, front), tm = 0.5 * (t0 + t1), part;
                float3 a = NxLaneAt(k, t0, part), b = NxLaneAt(k, t1, part);
                float4 r0 = NxArmAt(2 * s + 1, t0), r1 = NxArmAt(2 * s + 1, t1);
                a.y += r0.x;
                b.y += r1.x;
                a.z -= 0.09;
                b.z -= 0.09;
                // as broad as the road of the middle would be for the same amount
                float h = tm * _NxTime.w, ending = NxEnding(k, h);
                float wide = lerp(1.0, 0.34, asked) * r1.z + 0.09 * asked;
                float burn = NxBurn(k, h), head = exp(-(front - tm) * _NxTime.w * _NxTime.y * 4.0) * saturate(min(_NxTime.w, k.known) - _NxRun.x);
                o.p = Plate(a, b, wide * stays * lerp(0.35, 1.0, ending), 0.7, 0.05, 0, v.pos);
                if (Unshown(a, b)) return false;
                o.tier = NxTier(k, Share(floor(i / 5.0), s));
                o.own = NxHash(float2(s + 0.5, i + (v.pos.y > 0 ? 0.5 : 0)));
                o.lit = Runs(tm * 1.8 + NxHash(float2(s, 9.1))) * 0.8 + 1.6 * head + 0.35;
                o.white = 0.86 * burn;
                o.bright = _NxRun.y * _NxRun.w * NxThin(o.p.x) * min(1.2, k.glow) * (0.35 + 0.65 * ending) * (1.0 - 0.45 * NxHeld(k)) * (1.0 + 0.3 * burn);
                o.edges = 0.55 + 0.45 * burn;
                return true;
            }

            // where the arm would run if nothing changed: small steel strokes, for what one asks about
            bool Level(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5), i = (int)(v.what.z + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return false;
                NxStrand k = NxLoad(s);
                float asked = Asked(k) * k.there;
                if (asked <= 0.05) return false;
                float t0 = 0.22 + 0.78 * i / 28.0, part;
                float3 a = NxLaneAt(k, t0, part), b = NxLaneAt(k, t0 + 0.011, part);
                a.z += 0.14;
                b.z += 0.14;
                o.p = Plate(a, b, 0.008 * asked, 0.4, 0.004, 0, v.pos);
                if (Unshown(a, b)) return false;
                o.tier = float3(0.42, 0.50, 0.66);
                o.own = 0.5;
                o.lit = Runs(t0 * 1.6) * 0.6;
                o.bright = _NxRun.w * NxThin(o.p.x) * asked * 1.1;
                o.edges = 0.3;
                return true;
            }

            float4 Way(int stream, int what) { return LOAD_TEXTURE2D_LOD(_NxWay, int2(what, stream), 0); }

            // a small stream: closed plates where it has happened, plates apart and tilted where it may come, strokes where it is a thread
            bool Stream(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5), i = (int)(v.what.z + 0.5), most = (int)(_Counts.w + 0.5);
                float4 tiers = Way(s, 4), more = Way(s, 5);
                float light = Way(s, 2).w, r = Way(s, 0).w;
                int colour = (int)(more.w + 0.5);
                if (light <= 0.003 || colour == 2) return false;
                bool loose = Way(s, 3).w > 0.5, thread = colour == 3 || r < 0.05, falls = colour == 4;
                // a broad one has three rows of plates, a narrow one has one row of half as many
                int rows = r > 0.3 && !falls ? 3 : 1, row = (int)((uint)i % (uint)rows), columns = rows == 3 ? (int)((uint)most / 3u) : (int)((uint)most / (colour == 1 ? 6u : r < 0.16 ? 4u : 2u));
                i = (int)((uint)i / (uint)rows);
                if (i >= columns) return false;
                float u0 = (float)i / columns, u1 = (float)(i + 1) / columns;
                float3 h = float3(NxHash(float2(s + 3.1, i + 41 * row)), NxHash(float2(s + 7.7, i + 41 * row)), NxHash(float2(s + 9.9, i + 41 * row)));
                if (falls)
                {
                    // what is lost falls, one shard after the other
                    u0 = frac(u0 + _NxShow.w * 920.0 / 4096.0);
                    u1 = u0 + 0.7 / columns + 0.03 * h.x;
                }
                float tm = 0.5 * (u0 + u1), t0 = u0, t1 = min(1.0, u1);
                // what may come stands apart, the further the more
                float apart = loose && !thread && !falls ? smoothstep(0.0, 0.85, tm) : 0;
                if (loose && !falls) t1 = lerp(u0, u1, thread ? 0.45 : 0.90 - 0.45 * apart);
                else if (colour == 1) t1 = lerp(u0, u1, 1.0 - 0.45 * smoothstep(0.2, 1.0, tm));
                float3 along, along2;
                float r0, r1, rm;
                float3 a = NxStreamAt(s, t0, along, r0), b = NxStreamAt(s, t1, along2, r1), c = NxStreamAt(s, tm, along, rm);
                float comes = NxComes(more.x, tm), ends = smoothstep(1.0, 1.0 - max(1e-3, more.y), tm);
                float grows = lerp(0.12, 1.0, comes) * lerp(colour == 1 ? 0.3 : 0.05, 1.0, ends);
                float wide = (thread ? max(0.008, rm) : rm) * grows;
                if (falls)
                {
                    float3 strew = float3(h.x - 0.5, h.y - 0.5, h.z - 0.5) * rm * 1.6;
                    // wholly in front of the body it breaks from: a shard sunk in it shows only its rim, a wire
                    strew.z -= 1.4 * rm + 0.05;
                    a += strew;
                    b += strew;
                    wide = rm * (0.18 + 0.26 * h.y) * grows;
                }
                if (rows == 3)
                {
                    float3 across = float3(0, (row - 1) * 0.665 * wide, 0);
                    a += across;
                    b += across;
                    // the rows lie on a round body
                    a.z += 0.12 * wide * abs(row - 1);
                    b.z += 0.12 * wide * abs(row - 1);
                    wide *= 0.318 * (1.0 - 0.22 * apart);
                }
                if (apart > 0)
                {
                    float3 drift = float3((h.y - 0.5) * 0.10 * apart, 0.025 * apart * Sway(h.z) + (h.x - 0.5) * 0.09 * apart, 0);
                    a += drift;
                    b += drift;
                    wide *= 1.0 - 0.25 * apart;
                }
                if (falls)
                {
                    // a shard is longer than it is broad, however short its share of the way: else only its bent end shows, as a wire
                    if (grows < 0.4) return false;
                    float3 middle = 0.5 * (a + b);
                    a = middle - along * (1.1 * wide);
                    b = middle + along * (1.1 * wide);
                }
                // what runs out to the east goes with the river
                o.p = Plate(a, b, wide * saturate(4.0 * light), 0.65, min(0.035, wide), thread ? 0 : (h.x - 0.5) * (falls ? 1.8 : 1.5 * apart), v.pos);
                if (Unshown(a, b)) return false;
                float share = Share(floor(i / 5.0) + 7.0 * row, s);
                float3 tier = share < tiers.x ? NX_MATTER : share < tiers.y ? NX_LIFE : share < tiers.z ? NX_MIND : NX_GOLD;
                if (tiers.z <= 0) tier = float3(0.30, 0.41, 0.58);
                if (colour == 3) tier = PALE;
                // what holds a thing back leaves in its colours and goes out to ash, one plate after the other
                else if (colour == 1 && tiers.z > 0) tier = h.z < smoothstep(0.05, 0.55, tm) ? ASH : tier;
                o.tier = tier;
                o.own = frac(h.z * 3.1 + (v.pos.y > 0 ? 0.31 : 0));
                o.lit = Runs(tm * 1.7 * (1.0 + 2.0 * step(0.35, r)) + 0.23 * s + 0.11 * row) * 0.9;
                o.bright = min(1.15, light) * lerp(0.35, 1.0, comes) * lerp(0.45, 1.0, ends) * (1.0 - 0.28 * apart) * (falls ? 1.25 : 0.88);
                o.edges = thread ? 0.25 : 0.55;
                return true;
            }

            // a cut stone: where somebody said it would be, and where reality left its cloud
            bool Stone(Attributes v, inout Cut o)
            {
                int s = (int)(v.what.x + 0.5);
                float4 at = Way(s, 0), more = Way(s, 5);
                float light = Way(s, 2).w;
                if ((int)(more.w + 0.5) != 2 || light <= 0.01) return false;
                float turn = 6.2831853 * frac(_NxShow.w * 256.0 / 4096.0 + 0.17 * s), c = cos(turn), q = sin(turn);
                float3 p = v.pos * at.w * 0.85 * (0.4 + 0.6 * saturate(light));
                p = float3(p.x * c + p.z * q, p.y, p.z * c - p.x * q);
                // tipped a little toward the eye, so that four of its faces are seen
                p = float3(p.x, p.y * 0.94 - p.z * 0.34, p.z * 0.94 + p.y * 0.34);
                o.p = at.xyz + p;
                o.tier = PALE;
                o.own = NxHash(float2(v.what.y, s));
                o.lit = 0.45 + 0.35 * sin(6.2831853 * (_NxShow.w * 1229.0 / 4096.0 + v.what.y * 0.125));
                o.bright = min(1.1, light);
                o.edges = 1.0;
                return true;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int kind = (int)(v.what.w + 0.5);
                Cut c = (Cut)0;
                bool there;
                if (kind == 0) there = River(v, c);
                else if (kind == 1) there = CutFace(v, c);
                else if (kind == 2) there = Road(v, c);
                else if (kind == 3) there = Came(v, c);
                else if (kind == 4) there = Level(v, c);
                else if (kind == 5) there = Stream(v, c);
                else there = Stone(v, c);
                if (!there || c.bright <= 0.004) return o;
                // under the words it goes dark, but no corner of a plate is left out
                c.bright *= NxUnder(NxUp(c.p));
                float3 world = TransformObjectToWorld(c.p), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(view.x, view.y, -view.z);
                o.corner = v.corner;
                o.turns = v.turns * c.edges;
                o.tier = float4(c.tier, c.own);
                o.more = float4(c.lit, c.white, c.bright, c.edges);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.tier.a, 0.75) + 0.10;
                float edge = WhyFacetEdge(i.corner, i.turns, 1.1, 0.03) * saturate(2.0 * i.more.w);
                float3 colour = WhyFacetLight(i.tier.rgb, tone, edge, i.more.x);
                colour = lerp(colour, PALE * (0.55 * tone + 0.10 + 0.55 * edge) * (1.0 + 0.6 * i.more.x), i.more.y);
                return half4(colour * i.more.z, 1);
            }
            ENDHLSL
        }
    }
}
