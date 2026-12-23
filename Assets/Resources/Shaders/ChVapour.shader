// What is in the air over the tree: gold that rises from the crowns where money turns gold and runs along the ring to those who own,
// loans and new shares that rain back, the threads by which someone who steers holds firms (ChainPlumesLayer.cs), and the white
// vapour of being seen (ChainSeenLayer.cs). Everything is a short streak of light on a way that is worked out here, from the nodes'
// table and the ring; but the rising gold is cut: a splinter of two flat faces that points up, brighter the nearer it is to the ring,
// so that a still picture says which way it goes.
Shader "Why/ChVapour"
{
    Properties
    {
        _Boost ("Light", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyRing.hlsl"

            #define HA_THREADS 8
            #define HA_SOURCES 16
            #define HA_WORDS 9
            #define HA_NAMES 32
            #define HA_WHITE float3(0.88, 0.93, 1.0)

            float4 _HaFrom[HA_SOURCES];    // from where gold rises: the node (-1: nowhere), and up to which part of all grains they are its own
            float4 _HaAir2;                // how far on its way the gold comes (1: into the ring); the place of who is picked, half its breadth, steel
            float4 _HaHold[HA_THREADS];    // what the picked one holds: the node, how much, how far the thread has come
            float4 _HaCloud;               // the white cloud beside the ring: where, and how high it stands
            float4 _HaWords[HA_WORDS];     // the words at the ring: their middle and half their size, parts of the screen from its lower left corner
            float4 _HaNames[HA_NAMES];     // the names in the picture, the same way

            CBUFFER_START(UnityPerMaterial)
                float _Boost;
            CBUFFER_END

            struct Attributes
            {
                float4 at : TEXCOORD0;      // four times the kind, and the corner; whose; where on the way; size in pixels
                float4 more : TEXCOORD1;    // three numbers of its own, and its light
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 on : TEXCOORD0;      // along the streak and across it, in sizes; its length; 0: one stroke, below 0: a breath of mist, above 0: a splinter
                nointerpolation half3 light : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // A way given as whoever looks sees it: to the right, up, away.
            float3 Seen(float3 p) { return float3(p.x * _HaTurn.x + p.z * _HaTurn.y, p.y, p.z * _HaTurn.x - p.x * _HaTurn.y); }

            float3 Curve(float3 a, float3 b, float3 c, float3 d, float q)
            {
                float p = 1 - q;
                return p * p * p * a + 3 * p * p * q * b + 3 * p * q * q * c + q * q * q * d;
            }

            // Gold on its way: off a golden leaf, up to the side of the ring it stands under, and along the ring to those who own
            // (own.z: which dollar of the year's profit it is, below 0 on the left side).
            #define HA_JOINS 0.60
            // the part of its time in which a drop falls; then it has landed, and waits
            #define HA_FALLS 0.72
            float3 Rise(ChNode n, float3 own, float chance, float q)
            {
                float a = 6.2831853 * own.y, wide = own.x * (0.30 + 0.55 * sqrt(saturate(n.gold)));
                float3 leaf = n.at + float3(n.reach * wide * cos(a), n.tall * (0.55 * wide * sin(3 * a) - 0.05), n.reach * (wide * sin(a) - 0.20));
                float joins = HaPart(0.92 * atan2(HaAside(leaf), 0.55) + 0.06 * sin(40 * chance));
                float up = saturate(q / HA_JOINS), on = smoothstep(0.52, 1, q), over = pow(smoothstep(0.02, 1, up), 1.5);
                float lands = (own.z < 0 ? -1 : 1) * HaLands(abs(own.z));
                float3 ring = HaAt(lerp(joins, lands, on), lerp(0.06, 0.02, on) * sin(57 * chance), lerp(0.055, 0.03, on) * (sin(91 * chance) + 0.4));
                // over its crown it draws together, as smoke does, and winds up to the ring in one
                leaf.xz = lerp(leaf.xz, n.at.xz, 0.75 * smoothstep(0, 0.45, up));
                float3 p = float3(lerp(leaf.x, ring.x, over), lerp(leaf.y, ring.y, 1 - pow(1 - up, 1.25)), lerp(leaf.z, ring.z, over));
                float sway = 0.12 * sin(3.14159265 * up), phase = 2.6 * p.y - HaTurns(9) + 0.6 * own.x + 1.7 * n.at.x;
                p.x += sway * (sin(phase) + 0.35 * sin(2.3 * phase + 9 * chance));
                p.z += sway * cos(phase);
                return p;
            }

            // Where on a crown a loan or new shares land.
            float3 Lands(ChNode n, float3 own)
            {
                float r = 0.95 * own.y, wide = max(n.reach, 0.16);
                return n.at + float3(wide * r * cos(own.z), n.tall * (0.80 - 0.55 * r * r), wide * r * sin(own.z));
            }

            // On their way down: from the rim of the ring over it, never out of the flame, where gold arrives, and then straight down.
            float3 Drop(float3 d, float chance, float q)
            {
                float aside = HaAside(d), from = max(abs(aside), 0.40 + 0.55 * chance);
                float3 a = HaAt((aside < 0 ? -1 : 1) * HaPart(asin(min(0.98, from / _HaMid.w))), 0, -0.03);
                // toward whoever looks only as far as it has fallen: seen from below it would rise over the ring first
                float fell = pow(max(q, 0), 1.45);
                float2 side = float2(_HaTurn.x, -_HaTurn.y), away = side.yx * float2(-1, 1);
                float2 on = lerp(dot(a.xz, side), dot(d.xz, side), smoothstep(0, 0.34, q)) * side + lerp(dot(a.xz, away), dot(d.xz, away), fell) * away;
                return float3(on.x, lerp(a.y, d.y, fell), on.y);
            }

            // A thread from who steers down to a firm.
            float3 Hold(ChNode n, float3 own, float q)
            {
                // it comes to the crown from the side, clear of the name over it
                float3 a = HaAt(_HaAir2.y, -0.185 * _HaMid.w, -_HaAir2.z), beside = float3(_HaTurn.x, 0, -_HaTurn.y) * (HaAside(a) < HaAside(n.at) ? -1 : 1);
                float3 d = n.at + beside * 0.75 * n.reach + float3(0, 0.15 * n.tall, 0);
                float high = max(0.25, a.y - d.y);
                // and from right over it in a wider bow
                float bow = 0.6 * saturate(1.3 - abs(HaAside(a) - HaAside(n.at)) / 0.6);
                float3 p = Curve(a, a - float3(0, 0.55 * high, 0) + beside * bow, d + beside * (0.35 + 0.7 * bow + n.reach) + float3(0, 0.45 * high, 0), d, q);
                float wide = 0.008 + 0.040 * q * (1 - q) + 0.5 * n.reach * smoothstep(0.90, 1, q);
                p.xz += own.x * wide * float2(cos(own.y), sin(own.y));
                p.x += 0.018 * sin(8 * q - HaTurns(7) + own.z) * q * (1 - q) * 4;
                return p;
            }

            // in whole numbers: a sine gives a corner another value in every cell it belongs to
            float Chance(float2 p)
            {
                uint2 i = (uint2)(int2)(p + 8192);
                uint h = i.x * 1597334677u ^ i.y * 3812015801u;
                h = (h ^ (h >> 15)) * 2246822519u;
                return (h >> 8) * (1.0 / 16777216.0);
            }

            float Uneven(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f *= f * (3 - 2 * f);
                return lerp(lerp(Chance(i), Chance(i + float2(1, 0)), f.x), lerp(Chance(i + float2(0, 1)), Chance(i + 1), f.x), f.y);
            }

            // Being seen: it comes off whoever is looked at like steam, thick at first, in wisps that curl, are torn and are gone; own.z
            // says how high it comes. What is left of it leans toward the cloud. w: how much of it is there.
            #define HA_WISPS 6
            float4 Mist(ChNode n, float3 own, float q)
            {
                float of = own.y * HA_WISPS / 6.2831853, wisp = floor(of), turn = 6.2831853 * (of - wisp), phase = 2.4 * wisp + 1.3 * n.at.x;
                float up = own.z * q * (1.7 - 0.7 * q), far = own.x * lerp(0.40 * n.reach, 0.04 + 0.13 * own.z, smoothstep(0, 0.6, q));
                float3 p = n.at + float3(0.60 * n.reach * cos(phase) + far * cos(turn), 0.45 * n.tall + up, 0.60 * n.reach * sin(phase) + far * sin(turn));
                p.xz += (0.04 + 0.22 * up) * smoothstep(0, 0.3, up) * float2(sin(3.4 * up - HaTurns(4) + phase), cos(2.9 * up - HaTurns(5) + 1.7 * phase));
                p += Seen(float3(0.42 * up * up, 0, 0));
                float torn = smoothstep(0.34, 0.72, Uneven(float2(7.3 * wisp + 3 * n.at.x + 1.5 * cos(turn), 4.2 * up - 1.1 * _ChShow.w)));
                return float4(p, lerp(1, 1.5 * torn, smoothstep(0.10, 0.45, q)) * pow(saturate(1 - q), 1.7));
            }

            // The little that stays: a few threads that drift from the same places to the cloud beside the ring and rise into it from below.
            float3 Stays(ChNode n, float3 own, float q)
            {
                float strand = floor(2 * own.z), of = own.y + HaTurns(11);
                float3 end = _HaCloud.xyz + Seen(float3(0.45 * own.x * cos(own.y), _HaCloud.w * (0.08 + 0.30 * frac(2 * own.z)), 0.45 * own.x * sin(own.y)));
                float3 a = n.at + float3(0.5 * n.reach * cos(2.1 * strand + n.at.x), 0.5 * n.tall, 0.5 * n.reach * sin(2.1 * strand + n.at.x));
                float3 p = Curve(a, a + Seen(float3(0.25, 0.55 + 0.15 * strand, -0.2)), end - Seen(float3(0.7, 0.75, 0.1)), end, q);
                float loose = (0.012 + 0.035 * q) * own.x;
                p += float3(loose * cos(of), 0.05 * sin(7 * q - HaTurns(6) + 2 * strand) * smoothstep(0, 0.2, q) + 0.6 * loose * sin(of), loose * sin(of));
                return p;
            }

            // 0 behind one of the words, 1 beside it.
            float Off(float4 word, float2 p)
            {
                float2 d = (abs(p - word.xy) - word.zw) * _ScreenParams.xy / max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                return word.z > 0 ? smoothstep(4, 16, max(d.x, d.y)) : 1;
            }

            float Beside(float4 at)
            {
                float2 p = 0.5 + 0.5 * at.xy / at.w * float2(1, _ProjectionParams.x > 0 ? 1 : -1);
                float clear = 1;
                int j;
                for (j = 0; j < HA_WORDS; j++) clear = min(clear, Off(_HaWords[j], p));
                for (j = 0; j < HA_NAMES; j++) clear = min(clear, Off(_HaNames[j], p));
                return clear;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int code = (int)(v.at.x + 0.5), kind = code >> 2, corner = code & 3, whose = (int)(v.at.y + 0.5);
                float2 c = float2(corner >> 1, corner & 1) * 2 - 1;   // tail or head, left or right
                float3 own = v.more.xyz, colour = HA_FLAME, head = 0, tail = 0;
                float light = v.more.w, u = v.at.z, thin = 0.0068, dots = 0, chance = frac(u * 1013.7), rising = 0;
                float3 ahead = 0;
                if (kind == 0)
                {
                    // whose grain it is: every golden leaf sends up as many
                    int from = -1;
                    for (int j = HA_SOURCES - 1; j >= 0; j--) from = chance < _HaFrom[j].y ? j : from;
                    if (from < 0 || _HaFrom[from].x < 0 || _HaAir.x <= 0) return o;
                    ChNode n = ChainNode((int)(_HaFrom[from].x + 0.5));
                    chance = frac(chance * 7919);
                    float q = HaWay(u, 10 + 5 * chance), left = n.made * n.paid;
                    head = tail = Rise(n, own, chance, q);
                    ahead = Rise(n, own, chance, min(1, q + 0.02));
                    // on the ring it is a grain again among the grains of the ring
                    rising = 1 - smoothstep(HA_JOINS - 0.02, HA_JOINS + 0.16, q);
                    float up = saturate(q / HA_JOINS), on = saturate((q - HA_JOINS) / (1 - HA_JOINS));
                    // faint where it leaves its crown, the brighter the nearer it comes to the ring
                    light = (0.80 + 0.20 * light) * smoothstep(0, 0.06, q) * (q < HA_JOINS ? 0.22 + 1.05 * pow(up, 1.4) : lerp(1.27, 1.1, on) * smoothstep(1, 0.86, on)) * _HaAir.x;
                    // what is no longer earned does not rise; and in a year nobody looked up nothing arrives
                    light *= (frac(chance * 31) < left ? 1 : 0) * (1 - smoothstep(_HaAir2.x - 0.20, _HaAir2.x, q - 0.3 * smoothstep(0.75, 1, _HaAir2.x)));
                }
                else if (kind == 1)
                {
                    // it falls, and where it lands some of it springs up again (light: ten times which piece of that, from 1, and its light)
                    if (_HaAir.y <= 0) return o;
                    ChNode n = ChainNode(whose);
                    float way = HaWay(u, 2.7 + 1.3 * chance), q = saturate(way / HA_FALLS), t = saturate((way - HA_FALLS) / 0.15), piece = floor(light / 10);
                    float3 d = Lands(n, own);
                    light -= 10 * piece;
                    if (piece < 0.5)
                    {
                        float3 a = Drop(d, chance, 0);
                        head = Drop(d, chance, q);
                        tail = Drop(d, chance, max(0, q - (0.10 + 0.09 * chance) * (0.35 + 0.9 * q) / max(0.2, distance(a, d))));
                        light *= (0.45 + 1.25 * q) * smoothstep(0.14, 0.36, q) * step(way, HA_FALLS) * _HaAir.y;
                    }
                    else
                    {
                        float a = 2.0944 * piece + 9 * chance, before = max(0, t - 0.22);
                        head = d + float3(0.11 * t * cos(a), 0.30 * (t - t * t), 0.11 * t * sin(a));
                        tail = d + float3(0.11 * before * cos(a), 0.30 * (before - before * before), 0.11 * before * sin(a));
                        light *= pow(1 - t, 1.4) * step(HA_FALLS, way) * _HaAir.y;
                    }
                }
                else if (kind == 3)
                {
                    float4 h = _HaHold[whose];
                    if (_HaAir.z <= 0 || h.y <= 0) return o;
                    ChNode n = ChainNode((int)(h.x + 0.5));
                    float q = HaWay(u, 11);
                    head = Hold(n, own, q);
                    tail = Hold(n, own, max(0, q - 0.012));
                    colour = _HaAir2.w > 0.5 ? CH_STEEL : HA_FLAME;
                    light *= (0.95 - 0.62 * q) * smoothstep(0, 0.02, q) * smoothstep(1, 0.95, q) * step(q, h.z) * (0.45 + 0.55 * h.y) * _HaAir.z;
                }
                else if (_HaAir.w <= 0) return o;
                else if (kind == 5 || kind == 6)
                {
                    ChNode n = ChainNode(whose);
                    float q = HaWay(u, kind == 5 ? 3.2 + 1.2 * chance : 8);
                    float4 mist = kind == 5 ? Mist(n, own, q) : float4(Stays(n, own, q), smoothstep(1, 0.86, q));
                    head = mist.xyz;
                    tail = kind == 5 ? Mist(n, own, max(0, q - 0.012)).xyz : head;
                    colour = HA_WHITE;
                    thin = v.at.w > 5 ? 0.0110 : 0.0068;
                    dots = v.at.w > 5 ? -1 - 30 * frac(77 * u) : 0;
                    light *= smoothstep(0, 0.05, q) * mist.w * _HaAir.w;
                }
                else if (kind == 7)
                {
                    // one who is watched: a light of the cloud, which trembles; the world looks here and there
                    head = _HaCloud.xyz + Seen(float3(own.x, own.y * _HaCloud.w, own.z)) + 0.03 * float3(sin(HaTurns(7) + 40 * u), 0.8 * sin(HaTurns(6) + 57 * u), cos(HaTurns(9) + 23 * u));
                    tail = head;
                    colour = HA_WHITE;
                    thin = v.at.w > 5 ? 0.0110 : 0.0070;
                    dots = v.at.w > 5 ? -1 - 30 * frac(77 * u) : 0;
                    light *= (0.66 + 0.34 * sin(HaTurns(2 + 2 * frac(9 * u)) + 77 * u)) * _HaAir.w;
                }
                else if (kind == 9)
                {
                    // the cloud evaporates as well: at its rim it comes apart and is gone
                    float q = HaWay(u, 3.5 + 2 * chance);
                    float3 rim = float3(own.x, 0, own.z) / max(0.05, length(own.xz));
                    head = _HaCloud.xyz + Seen(float3(own.x, own.y * _HaCloud.w, own.z) + rim * 0.55 * q + float3(0.10 * sin(5 * q + 40 * u), 0.42 * q, 0));
                    tail = head;
                    colour = HA_WHITE;
                    light *= smoothstep(0, 0.12, q) * pow(1 - q, 1.6) * _HaAir.w;
                }
                else if (kind == 8)
                {
                    // the very little that condenses: a drop out of the white, which is money when it lands
                    ChNode n = ChainNode(whose);
                    float q = HaWay(u, 5), fall = saturate((q - 0.3) / 0.68), before = max(0, fall - 0.07);
                    float3 over = n.at + float3(0.6 * n.reach * own.x * cos(own.y), 0.7 * n.tall, 0.6 * n.reach * own.x * sin(own.y));
                    head = over + float3(0, own.z * (1 - fall * fall), 0);
                    tail = over + float3(0, own.z * (1 - before * before), 0);
                    colour = lerp(HA_WHITE, ChTier(n.works.z > max(n.works.x, n.works.y) ? 2 : n.works.y > n.works.x ? 1 : 0) * 0.8 + 0.2, smoothstep(0.25, 0.8, fall));
                    light *= smoothstep(0, 0.25, q) * smoothstep(1, 0.97, q) * _HaAir.w;
                }

                float px, back;
                float4 a = ChainClip(head, px), z = ChainClip(tail, back);
                // but for the lights of the watched, beside which their own names stand
                [branch] if (kind != 7) light *= Beside(a);
                [branch] if (kind == 0)
                {
                    // a splinter: it points up, and leans a little the way it goes
                    float further;
                    float4 b = ChainClip(ahead, further);
                    float2 going = (b.xy / b.w - a.xy / a.w) * _ScreenParams.xy, upward = float2(0, _ProjectionParams.x > 0 ? 1 : -1);
                    float2 way = normalize(upward + 0.55 * float2(going.x / max(length(going), 1e-4), 0)), side = float2(way.y, -way.x) * upward.y;
                    float one = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), size = saturate((v.more.w - 0.5) / 1.1);
                    float long_ = max(6.0 * one, 0.052 * px) * lerp(0.75, 1.30, size) * lerp(0.30, 1, rising);
                    a.xy += (way * c.x * long_ + side * c.y * long_ * 0.46) * 2 / _ScreenParams.xy * a.w;
                    light *= 0.62 * _ChShow.x;
                    if (light > 0.002 && a.w > 0.01) o.positionCS = a;
                    o.on = float4(c.x, c.y, 0, 1);
                    o.light = colour * light * _Boost;
                    return o;
                }

                float least = v.at.w * max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), size = v.at.w * thin * px;
                light *= min(1, pow(abs(size / least), 1.2)) * _ChShow.x;
                size = max(size, least);
                float2 along = (a.xy / a.w - z.xy / z.w) * _ScreenParams.xy * 0.5;
                float far = length(along);
                along = far > 0.01 ? along / far : float2(0, 1);
                float2 off = (along * c.x + float2(-along.y, along.x) * c.y) * size * 1.35;
                float4 clip = c.x > 0 ? a : z;
                clip.xy += off * 2 / _ScreenParams.xy * clip.w;
                // a longer streak is the same light, drawn out
                light /= 1 + 0.10 * far / size;
                if (light > 0.002 && a.w > 0.01 && z.w > 0.01) o.positionCS = clip;
                o.on = float4(c.x > 0 ? far / size + 1.35 : -1.35, c.y * 1.35, far / size, dots);
                o.light = colour * light * _Boost;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                [branch] if (i.on.w > 0.5)
                {
                    // cut as the head of an arrow: a long point above, two barbs below with a notch between them, and two flat faces, the
                    // left one turned to the light (a drop, round below, would read as falling)
                    float x = i.on.x, y = abs(i.on.y), inside = min(0.5 * (1 - x) - y, x + 0.45 + 0.55 * y);
                    float there = saturate(inside / max(fwidth(inside), 1e-4) + 0.5);
                    clip(there - 0.01);
                    return half4(i.light * there * (i.on.y < 0 ? 1.0 : 0.48), 0);
                }

                float at = clamp(i.on.x, 0, i.on.z);
                float2 d = float2(i.on.x - at, i.on.y);
                float a = (exp(-2.6 * dot(d, d)) - 0.03) * (i.on.z > 0 ? lerp(0.25, 1, saturate(at / max(i.on.z, 1e-3))) : 1);
                if (i.on.w < 0)
                {
                    // mist is torn into wisps, and has no edge; it is grained, or the frame would lose the blue of so little light
                    float2 p = float2(1.5 * d.x, 2.1 * d.y) + float2(i.on.w - 0.4 * _ChShow.w, 3.7 * i.on.w);
                    a = max(0, exp(-2.2 * dot(d, d)) - 0.06) * smoothstep(0.18, 0.95, 0.62 * Uneven(p) + 0.38 * Uneven(2.7 * p + 9)) * 4 * Chance(i.positionCS.xy + 97 * i.on.w);
                }

                clip(a);
                return half4(i.light * a, 0);
            }
            ENDHLSL
        }
    }
}
