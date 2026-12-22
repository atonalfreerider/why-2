// What pushes the field, coming from its own side (ChainShift.cs, ChainShiftLayer.cs). From above: light that falls on those it lifts and
// strikes sparks from their leaves. From below: the ground breaks, throws up earth, and the shock runs up through the wood of all that stand
// on it, red, and breaks out of the crowns of those it sinks. By a state's hand: a level band of steel that comes in from the side of that
// state, before the tree, and closes round the necks of those it sinks or runs under those it lifts. And where something new will stand once the tree has gone on, the
// leaves it will have gather in the air. One mesh of grains does it all; what a grain is follows from its number, from the kind of the push
// and from the seconds since it began.
Shader "Why/ChShift"
{
    Properties
    {
        _Boost ("Light", Float) = 1
        _Push ("Which of the pushes", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyTree.hlsl"
            #include "ChShift.hlsl"

            #define SH_THINGS 16
            #define SH_LIMBS 32
            #define SH_NAMES 7
            #define SH_BUDS 24
            #define SH_RAIN 3.1     // units a second that light falls
            #define SH_SHOCK 2.6    // and that the shock runs through wood
            #define SH_CREEPS 0.16  // and that the filings creep along a band of steel that holds

            // of each push its own part
            float4 _ShThing[SH_PUSHES * SH_THINGS]; // whom it reaches: the node (-1: none), up to which part of all grains they are its own, how strongly (above 0 it lifts, below 0 it sinks), when it comes there
            float4 _ShPlace[SH_PUSHES * SH_THINGS]; // of one that is still to come: where it will stand, and how far it will reach (0: it stands already)
            float4 _ShLimb[SH_PUSHES * SH_LIMBS];   // the wood it runs through: the link, up to which part, how strongly, how far its lower end lies from where the ground broke
            float4 _ShName[SH_NAMES];   // names that stand in the light: at which place, and half their width, pixels (0: none)
            float4 _ShBeside[SH_NAMES]; // how far beside that place its middle is, pixels of a screen 1080 high
            float4 _ShFrom;             // from how high light falls; half the breadth of the ground

            // what is still to come: where it will stand and how far it will reach; matter, life and knowledge, and half its height (below 0: it will
            // stand in the ground); seconds since a push called it (below 0: not yet), which kind of push, up to which part of all grains, from which side
            float4 _ShBud[SH_BUDS], _ShBudOf[SH_BUDS], _ShBudAt[SH_BUDS];
            float4 _ShBuds;             // how much of them is left

            CBUFFER_START(UnityPerMaterial)
                float _Boost, _Push;
            CBUFFER_END

            int Mine() { return (int)(_Push + 0.5); }

            struct Attributes
            {
                float4 a : TEXCOORD0;   // four times its number and the corner; the part of all grains before it; two numbers of chance
                float4 b : TEXCOORD1;   // four more
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 on : TEXCOORD0;      // along the streak and across it, in sizes; its length
                nointerpolation float4 light : TEXCOORD1;   // w: how much it covers what is behind it; below 0 it is the soft light of a shaft, and how far that has moved
                float4 name0 : TEXCOORD2;   // pixels from the middle of each name
                float4 name1 : TEXCOORD3;
                float4 name2 : TEXCOORD4;
                float2 name3 : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct Grain
            {
                float3 head, tail;
                float3 colour;
                float light, size, units;   // size: half its breadth, pixels of a screen 1080 high, or units where that is more
                float body;                 // light adds to what is behind it (0), a grain of something covers it (1), so that colours never mix; below 0: a shaft of light
            };

            float Of2(float x) { return x * x; }

            float Gauss(float a, float b) { return sqrt(-2 * log(max(1e-4, 1 - a))) * cos(6.2831853 * b); }

            int Whose(float part)
            {
                int at = -1;
                for (int j = SH_THINGS - 1; j >= 0; j--) at = part < _ShThing[Mine() * SH_THINGS + j].y ? j : at;
                return at;
            }

            // whom it reaches, where it stands or will stand
            ChNode Whom(int j)
            {
                float4 of = _ShThing[Mine() * SH_THINGS + j], will = _ShPlace[Mine() * SH_THINGS + j];
                ChNode n = ChainNode((int)(of.x + 0.5));
                if (will.w > 0)
                {
                    n.at = will.xyz;
                    n.reach = will.w;
                    n.tall = 0.45 * will.w;
                }

                return n;
            }

            // ---- from above

            void Rain(int number, float4 a, float4 b, float4 when, inout Grain g)
            {
                float T = when.x;
                if (number < SH_THINGS)
                {
                    // the soft light of the whole shaft
                    float4 of = _ShThing[Mine() * SH_THINGS + number];
                    if (of.x < 0 || of.z <= 0) return;
                    ChNode n = Whom(number);
                    bool under = n.at.y < _ChLeaf.x;
                    g.units = 1.25 * max(n.reach, 0.07) + 0.05;
                    float top = _ShFrom.x, foot = (under ? _ChLeaf.x : n.at.y + 0.3 * n.tall) + 0.6 * g.units, come = saturate(T * SH_RAIN / max(0.5, top - foot)), gone = when.y < 0 ? 0 : saturate(when.y * _ShSwift[Mine()] * SH_RAIN / max(0.5, top - foot));
                    float share = of.y - (number > 0 ? _ShThing[Mine() * SH_THINGS + number - 1].y : 0);
                    g.head = float3(n.at.x, lerp(top, foot, come), n.at.z + 0.05);
                    g.tail = float3(n.at.x, lerp(top, foot, gone), n.at.z + 0.05);
                    g.size = 6;
                    g.colour = CH_MIND;
                    g.light = (under ? 0.4 : 1) * min(0.22, 0.07 + 0.8 * share) / (0.75 + 1.2 * g.units) * of.z * when.z * (0.35 + 0.65 * come) * (1 - gone);
                    g.body = -1 - 6.2831853 * frac(0.27 * T + 0.37 * number);
                    return;
                }

                int j = Whose(a.y);
                if (j < 0) return;
                float4 of = _ShThing[Mine() * SH_THINGS + j];
                if (of.x < 0 || of.z <= 0) return;
                ChNode n = Whom(j);
                float wide = 1.06 * max(n.reach, 0.07), top = _ShFrom.x, leaves = when.y < 0 ? 1 : 1 - smoothstep(0.3, 2, when.y * _ShSwift[Mine()]);
                if (b.w < 0.15)
                {
                    // where it strikes: a spark on the leaves
                    float t = T - of.w - 0.2 * a.z;
                    if (t < 0 || when.y > 0.9) return;
                    float beat = t * (0.7 + 0.8 * a.w) + a.z, k = floor(beat), f = beat - k, turn = 6.2831853 * ChHash(float2(k, 91 * a.w)), r = sqrt(ChHash(float2(k + 7, 53 * a.z)));
                    g.head = g.tail = n.at + float3(wide * r * cos(turn), n.tall * (0.25 + 0.85 * sqrt(max(0, 1 - r * r))), -abs(wide * r * sin(turn)) - 0.01);
                    g.head.y += 0.05 * f;
                    g.light = 1.5 * of.z * when.z * pow(1 - f, 3) * smoothstep(0, 0.06, f) * leaves * (when.y < 0 ? 1 : 1 - when.y / 0.9);
                    g.size = 1.05;
                    g.units = 0.008;
                    g.colour = lerp(CH_MIND, 1, 0.5);
                    return;
                }

                float first = 0.02 + 1.3 * b.x, v = SH_RAIN * (0.72 + 0.56 * b.y), t = T - first;
                if (t < 0) return;
                // it falls again and again, each time in another place
                float r0 = ChHash(float2(number * 0.37, 5.1)), way0 = max(0.4, top - n.at.y), every = way0 / v + 0.12, c = floor(t / every), x = t - every * c;
                if (when.y >= 0 && x < when.y) return;  // it would have begun after the end
                // in the middle of a shaft more than at its edge, and close together in veils
                float turn = 6.2831853 * frac(a.z + 0.618034 * c), r = 1.12 * sqrt(1 - sqrt(1 - frac(r0 + 0.754878 * c))), across = r * cos(turn);
                r = min(1.2, length(float2(across - 0.10 * sin(8.5 * across + 2.4 * j + 0.12 * T), r * sin(turn)))) * (r > 0 ? 1 : 0);
                float3 hit = n.at + float3(wide * r * cos(turn), n.tall * (0.10 + 0.85 * sqrt(max(0, 1 - r * r))), wide * r * sin(turn));
                bool under = n.at.y < _ChLeaf.x;
                if (under) hit.y = _ChLeaf.x + ShSoil(hit.x, hit.z) + 0.03;
                float3 from = float3(hit.x + 0.40 * (hit.x - n.at.x), top + 0.5 * a.w, hit.z);
                bool ray = b.z > 0.90;
                float way = from.y - hit.y, len = ray ? 0.5 + 0.6 * a.w : 0.035 + 0.13 * b.z * b.z, head = min(x * v, way), tail = clamp(x * v - len, 0, way);
                if (tail >= way) return;
                g.head = lerp(from, hit, head / way);
                g.tail = lerp(from, hit, tail / way);
                float down = head / way, own = a.w * a.w;
                g.light = of.z * when.z * leaves * (under ? 0.6 : 1) * (ray ? 0.10 : 0.12 + 0.50 * own * own) * smoothstep(0, 0.12, down) * (0.34 + 0.86 * down) * (head >= way ? 1.6 : 1);
                g.size = ray ? 0.75 : 0.86 + 0.36 * own * own;
                g.units = ray ? 0.004 : 0.0056;
                g.colour = lerp(CH_MIND, 1, 0.05 + 0.16 * own * own);
            }

            // ---- from below

            void Shock(int number, float4 a, float4 b, float4 when, inout Grain g)
            {
                float T = when.x, end = when.y < 0 ? 1 : 1 - smoothstep(0, 1.6, when.y * _ShSwift[Mine()]);
                g.body = 1;
                float4 broke = _ShBreak[Mine()];
                float share = frac(number * 0.7548777);
                if (share < 0.44)
                {
                    // the ground itself, denser and brighter where it breaks
                    float aside = a.z < 0.66 ? (a.w < 0.5 ? -1 : 1) * -log(max(1e-3, 1 - b.x)) * 0.8 * broke.z : (2 * b.x - 1) * _ShFrom.y - broke.x;
                    float x = broke.x + aside, d = abs(aside), side = abs(x) / _ShFrom.y;
                    if (side >= 1) return;
                    bool life = b.y < 0.46;
                    float z = 0.10 * Gauss(b.z, b.w) - 0.06, near = exp(-d / broke.z), come = smoothstep(0, 0.9, broke.w - d), high = min(1, broke.y / 0.1);
                    float off = (0.006 + (life ? 0.012 : 0.030) * near * come * high) * Gauss(a.z * 1.6 - floor(a.z * 1.6), a.w);
                    g.head = float3(x, _ChLeaf.x + ShSoil(x, z) + ShHeave(x) + (life ? 0.026 : -0.042 - 0.03 * near * come * high) + off, z);
                    g.tail = g.head;
                    g.light = (0.12 + 1.45 * near) * come * (1 - side * side) * (0.25 + 0.9 * b.w * b.w) * end * when.z * (0.75 + 0.25 * sin(6.2831853 * (b.z + T * 0.7)));
                    g.colour = life ? CH_LIFE : CH_MATTER;
                    g.size = 0.78;
                    g.units = 0.0040;
                    return;
                }

                if (share < 0.54)
                {
                    // earth that is thrown up and falls back
                    float every = 1.25 + 1.1 * b.x, t = T - 0.12 - 0.75 * a.z * a.z, c = floor(t / every), x = t - every * c;
                    if (t < 0 || when.y >= 0 && x < when.y) return;
                    float p = ChHash(float2(c, 71 * a.w)), q = ChHash(float2(c + 3, 37 * b.y)), most = exp(-c * every / 1.7);
                    // most of it at the first blow, a little as long as it lasts
                    if (p > 0.22 + 0.78 * most) return;
                    float aside = 0.42 * broke.z * Gauss(q, a.w), up = (0.75 + 1.45 * b.z) * exp(-abs(aside) / (0.7 * broke.z)) * (0.62 + 0.5 * most) * (0.6 + 0.4 * when.z);
                    float3 v = float3(0.7 * (b.y - 0.5) + 0.25 * sign(aside), up, 0.5 * (p - 0.7)), at = float3(broke.x + aside, _ChLeaf.x + ShSoil(broke.x + aside, 0) + 0.02, -0.04);
                    float before = max(0, x - 0.045), high = v.y * x - 1.55 * x * x;
                    if (high < -0.03) return;
                    g.head = at + float3(v.x * x, high, v.z * x);
                    g.tail = at + float3(v.x * before, v.y * before - 1.55 * before * before, v.z * before);
                    g.light = 0.95 * when.z * smoothstep(-0.03, 0.05, high) * (0.4 + 0.8 * b.w);
                    g.colour = b.w < 0.30 ? CH_LIFE : CH_MATTER;
                    g.size = 0.7 + 0.7 * b.x * b.x;
                    g.units = 0.005;
                    return;
                }

                if (share < 0.60)
                {
                    // where it arrives at those it sinks, it breaks out of the wood into the crown
                    int j = Whose(a.y);
                    if (j < 0) return;
                    float4 of = _ShThing[Mine() * SH_THINGS + j];
                    if (of.x < 0 || of.z >= 0) return;
                    float x = T - of.w - 0.22 * b.x, c = floor(x / SH_AGAIN);
                    if (x < 0) return;
                    x -= SH_AGAIN * c;
                    if (x > 1.8 || when.y >= 0 && x < when.y) return;
                    ChNode n = Whom(j);
                    float r = 1.15 * pow(abs(a.z), 0.4), turn = 6.2831853 * a.w, up = 2 * b.y - 1, wide = sqrt(1 - up * up);
                    float3 from = ChainFoot((int)(of.x + 0.5)).xyz, to = n.at + float3(n.reach * wide * cos(turn), n.tall * up, n.reach * wide * sin(turn)) * r;
                    g.head = lerp(from, to, 1 - exp(-3.6 * x));
                    g.tail = lerp(from, to, 1 - exp(-3.6 * max(0, x - 0.05)));
                    g.light = (c > 0 ? 0.6 : 1.5) * -of.z * when.z * smoothstep(0, 0.06, x) * exp(-2.3 * x) * (0.35 + 0.95 * b.w * b.w);
                    g.colour = CH_MATTER;
                    g.size = 0.8 + 0.6 * b.z * b.z;
                    g.units = 0.0056;
                    return;
                }

                // The shock in the wood: a dense head that runs up, and where it has gone by the wood still glows a little. As long as the push
                // is on it comes again, weaker.
                int l = -1;
                for (int k = SH_LIMBS - 1; k >= 0; k--) l = a.y < _ShLimb[Mine() * SH_LIMBS + k].y ? k : l;
                if (l < 0) return;
                float4 limb = _ShLimb[Mine() * SH_LIMBS + l];
                if (limb.x < 0) return;
                int link = (int)(limb.x + 0.5);
                ChWood w = ChainWood(link);
                if (w.thick <= 0) return;
                float4 ends = ChainEnds(link);
                float c = floor(T / SH_AGAIN), x = T - SH_AGAIN * c, behind = -0.34 * log(max(0.02, b.z)), runs = SH_SHOCK * x - behind - limb.w;
                bool rides = runs > 0 && runs < w.length && (when.y < 0 || x > when.y);
                float s = rides ? runs : w.length * a.z, passed = SH_SHOCK * T - limb.w - s;
                if (passed <= 0) return;
                float t = 1 - s / max(w.length, 1e-3);
                float3 at = ChainWayAt(link, t, ends.xy).xyz, d = normalize(ChainWayAt(link, t + 0.02, ends.xy).xyz - ChainWayAt(link, t - 0.02, ends.xy).xyz + 1e-6);
                float broad = 1.15 * w.thick * ChainGirth(t, w.length, ChainLink(link).gate, ends.w, ends.z);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - at), aside = normalize(cross(d, eye));
                float across = clamp(0.55 * Gauss(a.w, b.x), -1.25, 1.25);
                g.head = at + aside * across * broad + eye * (1.1 * broad * sqrt(max(0.05, 1 - min(1, across * across))) + 0.004);
                g.tail = g.head + d * (rides ? 0.050 : 0.018) * (0.6 + b.y);
                float own = b.w * b.w, glows = 0.5 + 0.5 * sin(6.2831853 * (3 * b.x + T * (0.25 + 0.3 * b.y)));
                g.light = abs(limb.z) * end * when.z * (rides ? (c > 0 ? 0.75 : 1.55) * exp(-1.1 * behind) * (0.45 + 0.9 * own) : (0.14 + 0.42 * exp(-0.55 * passed)) * smoothstep(0, 0.1, passed) * (0.30 + 0.75 * own) * (0.55 + 0.45 * glows));
                g.colour = CH_MATTER;
                g.size = rides ? 0.85 + 0.6 * b.x * b.x : 0.66 + 0.5 * b.x * b.x;
                g.units = rides ? 0.0056 : 0.0044;
            }

            // ---- by a state's hand

            // The band has come to a neck: one half of it goes round before it, the other behind it, and it draws together. It hangs a little lower
            // on the side one sees. along: units since it touched; lane: how high over the middle of the band; before: -1 on the side one sees, 1 behind.
            float3 Collar(float3 neck, float r, float side, float along, float lane, float before)
            {
                float turn = max(0, along) / r, wide = r * (1 + 0.5 * exp(-2.2 * turn)), z = before * wide * cos(turn);
                return neck + float3(-side * wide * sin(turn), lane + 0.42 * z, z);
            }

            // Under a crown that it lifts the band lies like a palm under a bowl. along: 0 under its middle; depth: before or behind that.
            float3 Palm(ChNode n, float side, float along, float lane, float depth)
            {
                float3 half0 = float3(max(n.reach, 0.075) + 0.02, 1.05 * max(n.tall, 0.4 * n.reach) + 0.03, 0.9 * max(n.reach, 0.075) + 0.02);
                float x = along / half0.x, wide = sqrt(max(0, 1 - depth * depth)), y = max(wide * exp(-1.1 * x * x), sqrt(max(0, wide * wide - x * x)) + 0.03);
                return n.at + float3(-side * along, 0.25 * n.tall - 0.8 * half0.y * y + lane + 0.24 * along * (along < 0 ? 1 : 0.5), half0.z * depth);
            }

            struct Strip
            {
                float3 neck;            // what it closes on
                float r, lane, before;  // how closely; which of its three lanes, and on which side of it
                float far, begins;      // how far the wrist is; how far before its end it begins to close
                float2 own;
                bool sinks;
            };

            // The way of one filing from the wrist, where all of it comes in as one level band, to what it closes on: together at first, then each
            // strip for itself, before the tree.
            float3 Along(Strip o, ChNode n, float4 hand, float along)
            {
                float side = hand.x, at = max(along, -o.begins);
                float3 to = o.sinks ? Collar(o.neck, o.r, side, at, o.lane, o.before) : Palm(n, side, at, o.lane, o.before);
                if (along >= -o.begins) return to;
                float3 from = float3(side * hand.z, hand.y + 0.30 * (to.y - hand.y) + 1.5 * o.lane + 0.010 * o.own.x, -0.50 - 0.08 * o.own.y);
                float u = saturate((along + o.far) / max(1e-3, o.far - o.begins)), e = u * u * (3 - 2 * u), s = sin(3.14159265 * u);
                return float3(lerp(from.x, to.x, u), lerp(from.y, to.y, e) + 0.020 * sin(4.2 * u - 1.3 * _ShWhen[Mine()].x) * s, lerp(from.z, to.z, e * e) - 0.14 * s);
            }

            void Steel(int number, float4 a, float4 b, float4 when, inout Grain g)
            {
                float4 hand = _ShBreak[Mine()];     // its side, how high it comes in, how far out that is
                float side = hand.x, T = when.x, ends = when.y < 0 ? 1 : 1 - smoothstep(0, 1.4, when.y * _ShSwift[Mine()]);
                int j = Whose(a.y);
                if (j < 0) return;
                float4 of = _ShThing[Mine() * SH_THINGS + j], foot = ChainFoot((int)(max(0, of.x) + 0.5));
                if (of.x < 0) return;
                ChNode n = Whom(j);
                Strip o;
                bool passes = of.w > 900;   // it reaches nobody
                o.sinks = of.z < 0 && !passes;
                o.own = float2(Gauss(b.y, b.z), 2 * b.x - 1);
                float since = T - (passes ? 0.6 + 0.115 * abs(n.at.x - side * hand.z) : of.w);
                o.r = clamp(1.75 * foot.w, 0.05, max(0.05, 0.5 * n.reach)) * (1 + 0.8 * exp(-1.8 * max(0, since)));
                o.neck = foot.xyz - float3(0, ChainMore((int)(of.x + 0.5)).x + 0.2 * o.r, 0);
                o.lane = (floor(3 * a.w) - 1) * clamp(0.42 * o.r, 0.026, 0.036) + 0.006 * o.own.x;
                o.before = o.sinks ? (b.x < 0.5 ? -1 : 1) : lerp(-0.85, 0.55, b.x);
                float reach = max(n.reach, 0.075), to = o.sinks ? 4.6 * o.r : 1.15 * reach + 0.12;
                o.begins = o.sinks ? 0 : 1.25 * reach + 0.30;
                o.far = max(abs((o.sinks ? o.neck.x : n.at.x) - side * hand.z), o.begins + 0.3);
                // its end comes in fast and closes slowly; behind that the band is whole from the wrist on, and its filings creep along it
                float takes = max(0.2, T - since), u = saturate(T / takes), front = since < 0 ? -o.far - o.begins * u + o.far * (1 - (1 - u) * (1 - u)) : -o.begins + (to + o.begins) * (1 - exp(-2.6 * since));
                float all = o.far + to, whole = frac(a.z + SH_CREEPS * T / all), along = -o.far + all * whole;
                // more of them where it closes than on the way
                along = b.w < 0.34 ? -o.begins + (to + o.begins) * frac(3.7 * b.w + whole) : along;
                if (along > front) return;
                float len = along < -o.begins ? 0.16 + 0.24 * b.y : o.sinks ? 0.4 * o.r : 0.06;
                g.head = Along(o, n, hand, along);
                g.tail = Along(o, n, hand, max(-o.far, along - len));
                // matt; now and then a filing turns to the lamp
                float glint = pow(0.5 + 0.5 * sin(6.2831853 * (7 * b.z + T * (0.10 + 0.16 * b.y))), 14), grain = 0.55 + 0.45 * b.z + 0.5 * glint;
                float way = saturate((along + o.far) / o.far), light = (0.30 + 0.16 * way) * smoothstep(0, 0.16, way) * (1 + 1.3 * exp(-3.5 * (front - along)) * (since < 1 ? 1 : 0));
                // round a neck it is a band of metal: where it looks to the lamp it shines, and turned away it is dark
                float2 looks = (g.head.xz - o.neck.xz) / o.r;
                if (along > 0 && o.sinks) light = 0.24 + 0.85 * Of2(max(0, dot(looks, normalize(CH_LAMP.xz))));
                if (passes) light *= 1 - smoothstep(0.30, 0.62, way);
                g.light = when.z * ends * (0.6 + 0.4 * abs(of.z)) * light * grain;
                g.colour = lerp(float3(0.66, 0.66, 0.67), 1, 0.25 * glint);
                g.body = 0.8;
                g.size = 0.80;
                g.units = 0.0046;
            }

            // ---- what is still to come

            void Buds(float4 a, float4 b, inout Grain g)
            {
                int j = -1;
                for (int k = SH_BUDS - 1; k >= 0; k--) j = a.y < _ShBudAt[k].z ? k : j;
                if (j < 0) return;
                float4 at = _ShBud[j], of = _ShBudOf[j], since = _ShBudAt[j];
                float t = since.x - 0.9 * b.x * b.x;
                if (t <= 0 || at.w <= 0) return;
                bool root = of.w < 0;
                float r = sqrt(a.z), turn = 6.2831853 * a.w, come = 1 - exp(-3.4 * t), up = sqrt(max(0, 1 - r * r));
                float3 dome = float3(at.w * r * cos(turn), abs(of.w) * (root ? (b.y < 0.5 ? -1 : 1) * up * b.z : lerp(-0.25, 0.95, b.z) * up), at.w * r * sin(turn));
                float3 from = since.y < 0.5 ? float3(0, 0.75, 0) : since.y < 1.5 ? float3(0, -0.55, 0) : float3(0.8 * since.w, 0, 0);
                g.head = at.xyz + dome * (0.45 + 0.55 * come) + from * (1 - come);
                g.tail = g.head + from * 0.10 * (1 - come);
                float twinkle = pow(0.5 + 0.5 * sin(6.2831853 * (b.w * 5 + t * (0.35 + 0.5 * b.y))), 5);
                g.light = _ShBuds.x * smoothstep(0, 0.12, t) * (0.34 + 0.55 * b.w * b.w + 0.80 * twinkle) * (1 + 1.6 * exp(-2.5 * t));
                g.colour = ChGrainOf(of.xyz, frac(b.y * 7.3));
                g.size = 1.05;
                g.units = 0.0066;
                g.body = 1;
            }

            float2 NamePlace(int k)
            {
                float4 at = TransformObjectToHClip(_ShName[k].xyz);
                return at.xy / max(at.w, 0.05) * _ScreenParams.xy * 0.5 + _ShBeside[k].xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * _ShAll.y;
            }

            // light keeps away from a name, so that it can be read
            float Clear(float2 from, int k)
            {
                float2 d = max(abs(from) - float2(_ShName[k].w, 4 * _ShAll.y), 0) / (12 * _ShAll.y);
                return _ShName[k].w <= 0 ? 1 : lerp(0.10, 1, smoothstep(0, 1, length(d)));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int code = (int)(v.a.x + 0.5), number = code >> 2, corner = code & 3;
                bool buds = Mine() >= SH_PUSHES;
                float4 when = buds ? float4(0, -1, 1, 3) : _ShWhen[Mine()];
                if (when.x < 0 || _ChShow.x <= 0.01) return o;
                Grain g;
                g.head = g.tail = 0;
                g.colour = 0;
                g.light = g.body = 0;
                g.size = 1;
                g.units = 0;
                if (buds) Buds(v.a, v.b, g);
                else if (when.w < 0.5) Rain(number, v.a, v.b, when, g);
                else if (when.w < 1.5) Shock(number, v.a, v.b, when, g);
                else Steel(number, v.a, v.b, when, g);
                if (g.light <= 0.002) return o;

                float2 c = float2(corner >> 1, corner & 1) * 2 - 1;   // tail or head, left or right
                float px, back, screen = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float4 a = ChainClip(g.head, px), z = ChainClip(g.tail, back);
                if (a.w < 0.05 || z.w < 0.05) return o;
                float least = g.size * screen, size = max(least, g.units * px), light = g.light * _ChShow.x * _Boost;
                float2 along = (a.xy / a.w - z.xy / z.w) * _ScreenParams.xy * 0.5;
                float far = length(along);
                along = far > 0.01 ? along / far : float2(0, 1);
                float2 off = (along * c.x + float2(-along.y, along.x) * c.y) * size * 1.35;
                float4 clip = c.x > 0 ? a : z;
                clip.xy += off * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.on = float3(c.x > 0 ? far / size + 1.35 : -1.35, c.y * 1.35, far / size);
                o.light = float4(g.colour * light * ChHaze(clip.w), g.body > 0 ? g.body * saturate(2.5 * light) : g.body);
                // a streak of light may run right through a name, all others are shorter than one
                float2 px0 = (when.w < 0.5 ? clip.xy / clip.w : a.xy / a.w) * _ScreenParams.xy * 0.5;
                o.name0 = float4(px0 - NamePlace(0), px0 - NamePlace(1));
                o.name1 = float4(px0 - NamePlace(2), px0 - NamePlace(3));
                o.name2 = float4(px0 - NamePlace(4), px0 - NamePlace(5));
                o.name3 = px0 - NamePlace(6);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float at = clamp(i.on.x, 0, i.on.z);
                float2 d = float2(i.on.x - at, i.on.y);
                float a = exp(-2.6 * dot(d, d)) - 0.03;
                clip(a);
                // the light of a shaft hangs like a curtain, in folds that wander slowly; of a drop the head is the brightest
                if (i.light.w < 0)
                {
                    float fold = 0.5 + 0.5 * sin(8.5 * i.on.y + 1.1 * sin(0.42 * i.on.x + i.light.w)), fine = 0.5 + 0.5 * sin(21 * i.on.y - 1.4 * sin(0.27 * i.on.x + 2 * i.light.w));
                    a *= (0.22 + 0.78 * fold * fold * (0.45 + 0.55 * fine)) * (0.35 + 0.65 * at / max(i.on.z, 1e-3));
                }
                else a *= lerp(1, Of2(at / max(i.on.z, 1e-3)) * 1.25, saturate(0.16 * i.on.z));
                a *= Clear(i.name0.xy, 0) * Clear(i.name0.zw, 1) * Clear(i.name1.xy, 2) * Clear(i.name1.zw, 3) * Clear(i.name2.xy, 4) * Clear(i.name2.zw, 5) * Clear(i.name3, 6);
                return half4(i.light.rgb * a, saturate(1.15 * a * max(0, i.light.w)));
            }
            ENDHLSL
        }
    }
}
