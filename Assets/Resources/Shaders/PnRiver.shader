// The river of value: a hundred strands of light, each a part of a hundred of the money that runs past somebody in a year. It comes from the
// crown at the height of the head, as broad as the money is, bright, its packets of light running to the head; ahead of the person the strands
// draw together into a cord, go through the head, open again behind it half as broad and half as bright, run away and are gone. So one sees
// what comes in and what goes on. Those that stay end in the mind and run from there down the arms into the hands, under the scales of a moat. A strand is a strip
// turned to the eye, made of straight pieces; its way is worked out here from a few numbers, so a handle moves it at once. The same strips,
// each with four places of its own (PN_THREADS), are what made somebody, running into the nape, and the ways of money outside the river.
Shader "Why/PnRiver"
{
    Properties
    {
        _River ("Breadth, thickness of a strand, metres ahead where it draws together, whether it runs through a ring of blades (-1: it only runs by)", Vector) = (1.66, 0.0021, 1.5, 0)
        _Ring ("How far ahead the ring is, its radius, how high its middle is over the river's", Vector) = (1.4, 0.4, 0, 0)
        _Fade ("Behind the head: gone at, whole at; metres to a third far off; light", Vector) = (-1.5, -0.2, 22, 0.6)
        _Spring ("Springs from the heads of those who pay: from, to, how much; 1: whoever stands hides what goes on behind the head", Vector) = (2.2, 3.6, 0, 1)
        _Mix ("Colour before it is sorted", Vector) = (0.5, 0.5, 0.5, 0)
        _Kept ("Light of what stays, its thickness, how far it has come down the arm, how bright one of many is there", Vector) = (1, 1.35, 1, 1)
        _Calm ("Light of the three tiers", Vector) = (0.70, 1.0, 1.05, 0)
        _Armour ("1: scales lie round the forearms", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PN_THREADS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _River, _Ring, _Fade, _Spring, _Mix, _Kept, _Calm;
                float _Armour;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;      // strand, place along it (metres upstream of the head; from 100 on a part of the far way; below -50 a part of the arm), side
                float4 more : TEXCOORD0;    // x is the step to the next place
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // across it in metres, along it in metres, pixels of a metre, breadth of its glow
                float4 light : TEXCOORD1;                   // of the strand, of its band, how much it is gold, place along the arm
                nointerpolation float4 own : TEXCOORD2;     // tier, chance, chance, which strand
                float mixed : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #define NOWHERE float4(2, 2, 2, 1)
            #define PN_CORD 0.07        // metres: the radius of the cord that goes through a head
            #define PN_CLEAR 0.27       // metres from the middle that the river keeps free behind the head, as broad as shoulders
            #define PN_PIECE 0.36       // metres of one straight piece of a strand
            #define PN_BACK 1.68        // the first place behind the head; places lie a third of a piece apart

            float _PnRoadOver;    // 1 while the roads ahead are looked at
            TEXTURE2D_FLOAT(_PnThread); // a column a way: 0 to 3 its four places, 4 colour and light, 5 thickness, kind (0 a cause, 1 money), chance, how far it has come

            float3 Bend(float3 a, float3 b, float3 c, float3 d, float t)
            {
                float s = 1 - t;
                return s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
            }

            // a strand's own place in the round of the cord: across from where it rests, up and down from a chance of its own
            float2 Cord(float rest, float chance)
            {
                float x = clamp(rest * 2, -0.98, 0.98);
                return float2(x, (chance * 2 - 1) * sqrt(1 - x * x));
            }

            // the kinks between straight pieces
            float2 Kink(float id, float p, float chance)
            {
                float f = (p + PN_BACK) / PN_PIECE + floor(chance * 3) / 3, k = floor(f);
                f -= k;
                float2 a = float2(PnHash(float2(id, k + 40)), PnHash(float2(k + 47, id))), b = float2(PnHash(float2(id, k + 41)), PnHash(float2(k + 48, id)));
                return lerp(a, b, f) - 0.5;
            }

            // where a strand is, p metres upstream of the head; cord: how much it is drawn into the cord; gold: how much a blade has caught it
            float3 Place(int i, float4 a, float4 c, float4 e, float p, out PnBed bed, out float cord, out float gold)
            {
                bed = PnCourseAt(p);
                float s = a.x * _River.x, ring = _River.w;
                float2 at = float2(s, 0), own = Cord(a.x, a.z) * PN_CORD;
                gold = 0;
                if (ring < -0.5)
                {
                    // past somebody who owns a slice of the firm it only runs by: its way says where (PersonRiverLayer), nothing is drawn together
                    cord = 0;
                }
                else if (p >= 0)
                {
                    float2 middle = float2(0, _Ring.z);
                    if (ring > 0.5)
                    {
                        // through the ring it runs as a round stream
                        at = lerp(at, middle + Cord(a.x, a.z) * _Ring.y * 0.80, smoothstep(_Ring.x + _River.z, _Ring.x + 0.08, p));
                        // what a blade catches is drawn out to it, and from there it goes into the mind
                        float2 blade = middle + e.xy;
                        at = lerp(at, blade, a.w * smoothstep(_Ring.x + 0.9, _Ring.x, p));
                        gold = a.w * smoothstep(_Ring.x + 0.05, _Ring.x - 0.05, p);
                    }

                    // the turn into the cord begins far ahead and gently, over several pieces: no strand breaks in one corner
                    cord = smoothstep(ring > 0.5 ? _Ring.x - 0.05 : _River.z + 1.3, 0.12, p);
                    at = lerp(at, own, cord);
                }
                else
                {
                    // behind the head it leaves level, parted into two that pass beside the neck and only sink beyond the shoulders:
                    // seen from anywhere it is the head it runs through, never the trunk
                    float back = -p, parted = smoothstep(0.0, 0.55, back);
                    // the two go on apart from each other: straight back they would come to lie over the breast for whoever looks a little from the side
                    // no corner anywhere behind the head: what begins at a distance begins round
                    float beyond = 0.5 * (back - 0.22 + sqrt((back - 0.22) * (back - 0.22) + 0.06));
                    // and no more than half as broad as it came: what goes on is not to be taken for what comes in
                    float wide = 0.72 * PN_CLEAR + 0.09 * beyond + abs(a.x) * lerp(0.08, 0.22 * _River.x, smoothstep(0.10, 1.6, back));
                    float2 gone = float2((a.x < 0 ? -1 : 1) * wide, own.y * 0.9 + 0.05 * smoothstep(0.1, 0.5, back) - 0.34 * smoothstep(0.35, 1.5, back));
                    at = lerp(own, gone, parted);
                    cord = 1 - parted;
                }

                // straight pieces with small kinks, not in the cord and not far off; behind the head smooth curves
                at += Kink(i, p, a.z) * 0.022 * (1 - cord) * (1 - smoothstep(2.0, 2.6, p)) * (1 - gold) * smoothstep(0.0, 0.3, p);
                float3 q = bed.at + bed.side * at.x * bed.wide;
                q.y += at.y;
                // spring from the heads of those who pay
                float g = _Spring.z * smoothstep(_Spring.x, _Spring.y, p);
                q.x = lerp(q.x, c.w + own.x * 0.5, g);
                q.y = lerp(q.y, c.z + own.y * 0.5, g);
                // and through the head of everyone who works for them
                int n = (int)_PnRocks;
                for (int k = 0; k < n; k++)
                {
                    float4 r = _PnRock[k];
                    float u = (p - r.y) / 0.42, pull = exp(-u * u) * (1 - smoothstep(0.20, 0.52, abs(s - r.x))) * r.z;
                    q.xy = lerp(q.xy, float2(r.x, r.w) + own, pull);
                }

                return q;
            }

            // a strand is made of straight pieces: its way is worked out where they meet, and runs straight from there to there
            float3 Straight(int i, float4 a, float4 c, float4 e, float p, out PnBed bed, out float cord, out float gold)
            {
                // behind the head no pieces: smooth curves, not the corners of bent wire
                if (p <= 0) return Place(i, a, c, e, p, bed, cord, gold);
                float ph = floor(a.z * 3) / 3, f = (p + PN_BACK) / PN_PIECE + ph, k = floor(f + 0.001);
                // far off the pieces are too small to tell
                bool far = p > 2.5;
                float t = far ? 0 : saturate(f - k), from = far ? p : (k - ph) * PN_PIECE - PN_BACK, to = far ? p : from + PN_PIECE;
                PnBed other;
                float cord1, gold1;
                float3 q0 = Place(i, a, c, e, from, bed, cord, gold), q1 = Place(i, a, c, e, to, other, cord1, gold1);
                bed.wide = lerp(bed.wide, other.wide, t);
                bed.light = lerp(bed.light, other.light, t);
                bed.near = lerp(bed.near, other.near, t);
                cord = lerp(cord, cord1, t);
                gold = lerp(gold, gold1, t);
                float3 q = lerp(q0, q1, t);
                // behind the head it bends softly, not in the corner of two straight pieces; and so does the curtain that falls to an owner who sleeps
                float soft = max(1 - smoothstep(0.0, 0.22, p), saturate(_Ring.w * 2) * smoothstep(1.0, 1.35, p) * (far ? 0 : 1));
                if (soft > 0.001)
                {
                    float cord2, gold2;
                    q = lerp(q, Place(i, a, c, e, p, other, cord2, gold2), soft);
                }

                return q;
            }

            #if defined(PN_THREADS)
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = NOWHERE;
                int i = (int)(v.pos.x + 0.5);
                float4 hue = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 4), 0), kind = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 5), 0);
                if (hue.w < 0.002) return o;
                float3 a = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 0), 0).xyz, b = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 1), 0).xyz, c = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 2), 0).xyz, e = LOAD_TEXTURE2D_LOD(_PnThread, int2(i, 3), 0).xyz;
                float t = v.pos.y, t1 = t + 0.01;
                float3 q = Bend(a, b, c, e, t), n = Bend(a, b, c, e, t1);
                if (kind.y < 0.5)
                {
                    float f = lerp(5, 11, kind.z), w = 0.012 * (1 - 0.9 * t);
                    q.y += w * sin(t * f + kind.z * 40);
                    n.y += w * sin(t1 * f + kind.z * 40);
                }

                float4 clip = TransformObjectToHClip(q), c1 = TransformObjectToHClip(n);
                float2 d = (c1.xy / c1.w - clip.xy / clip.w) * _ScreenParams.xy;
                d /= max(length(d), 1e-4);
                float px = PnPixels(clip), wide = max(3 * kind.x * px, 1.7 * PnDot());
                clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = float4(v.pos.z * wide / px, t, px, kind.x);
                o.light = float4(hue.w * _PnShow.x * PnUnder(clip, 0.6), kind.y, kind.w, 0);
                o.own = float4(hue.rgb, kind.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float least = 0.55 * PnDot() / i.at.z, s = max(i.at.w, least), t = i.at.y, chance = i.own.w;
                float a = exp(-0.5 * i.at.x * i.at.x / (s * s)) * i.at.w / s, light;
                if (i.light.y < 0.5)
                {
                    float run = frac(t * lerp(1.6, 2.6, chance) - PnRun(lerp(0.16, 0.24, frac(chance * 7))) + chance * 5);
                    light = (0.12 + 0.88 * smoothstep(0.08, 0.62, t)) * (1 - smoothstep(0.95, 1, t)) * (0.075 + 0.30 * pow(run, 9)) * lerp(0.5, 1.4, frac(chance * 13));
                }
                else
                {
                    float run = frac(t * 3 - PnRun(0.33) + chance);
                    light = (0.05 + 0.10 * t + 1.1 * pow(run, 26)) * smoothstep(0, 0.05, t) * (1 - smoothstep(0.97, 1, t));
                }

                light *= 1 - smoothstep(i.light.z - 0.06, i.light.z + 0.001, t);
                return half4(i.own.rgb * a * light * i.light.x, 0);
            }
            #else
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = NOWHERE;
                int i = (int)(v.pos.x + 0.5);
                float4 a = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 0), 0), b = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 1), 0), c = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 2), 0), e = LOAD_TEXTURE2D_LOD(_PnStrand, int2(i, 3), 0);
                float dots = PnDot();
                o.own = float4(a.y, a.z, c.y, i);
                if (v.pos.y < -50)
                {
                    // the way of a strand that stays: out of the mind, down the nape, over shoulder, elbow and wrist into the palm
                    if (a.w < 0.004) return o;
                    float r = v.pos.y + 100, on = a.w * _Kept.x * _Kept.w * _PnShow.x * (1 - smoothstep(_Kept.z - 0.08, _Kept.z + 0.001, r)) * smoothstep(0.0, 0.04, r);
                    int hand = (int)(c.x + 0.5);
                    float3 start = float3(Cord(a.x, a.z) * PN_CORD, 0);
                    float3 q = PnArmAt(r, hand, b.w, i, start), n = PnArmAt(r + 0.011, hand, b.w, i, start), m = PnArmAt(r - 0.011, hand, b.w, i, start);
                    float4 clip = TransformObjectToHClip(q), c1 = TransformObjectToHClip(n), c0 = TransformObjectToHClip(m);
                    float2 d = (c1.xy / c1.w - c0.xy / c0.w) * _ScreenParams.xy;
                    d /= max(length(d), 1e-4);
                    float px = PnPixels(clip), thick = _River.y * max(1, _Kept.y * 0.9) * lerp(0.5, 1, _Kept.w), wide = max(3 * thick * px, 1.7 * dots);
                    // seen through the glass of the head and through arms and hands, not through the trunk: down the nape it lies just under the back.
                    // On the forearm it runs under the scales where there are any, and comes out in the palm
                    float fore = _Armour > 0.5 ? 0.030 : lerp(0.09, 0.048, smoothstep(0.62, 0.80, r));
                    clip.z = PnNearer(clip, q, r < 0.42 ? lerp(0.15, 0.062, smoothstep(0.06, 0.16, r)) : r < 0.57 ? 0.09 : fore);
                    clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                    o.positionCS = clip;
                    o.at = float4(v.pos.z * wide / px, 0, px, 0);
                    o.light = float4(on, 0, 2, r);
                    o.mixed = smoothstep(0.0, 0.12, r);
                    return o;
                }

                float p = v.pos.y < 99 ? v.pos.y : 2.6 + (v.pos.y - 100) * (_PnShow.z - 2.6), step_ = max(0.012, 0.3 * v.more.x);
                PnBed bed, other;
                float cord, cord1, gold, gold1;
                float3 q = Straight(i, a, c, e, p, bed, cord, gold), n = Straight(i, a, c, e, p + step_, other, cord1, gold1);
                float4 clip = TransformObjectToHClip(q), c1 = TransformObjectToHClip(n);
                float2 d = (c1.xy / c1.w - clip.xy / clip.w) * _ScreenParams.xy;
                d /= max(length(d), 1e-3);
                float px = PnPixels(clip), band = 0.36 * _River.x * bed.wide / 100 * (1 - 0.7 * cord), wide = max(max(2.2 * band, 3 * _River.y) * px, 1.7 * dots);
                // what stays goes no further than the head
                float left = lerp(1, smoothstep(-0.02, 0.10, p), a.w);
                // where it only runs by, what stays of it is in the gold band and not here
                if (_River.w < -0.5) left = 1 - a.w;
                float room = clamp(px * bed.wide * _River.x / 100 / dots, 0.10, 1);
                float fade = smoothstep(_Fade.x, _Fade.y, p) * bed.light * exp(-max(p - 2.6, 0) / _Fade.z) * lerp(1, 1 - smoothstep(_Spring.y - 0.15, _Spring.y + 0.02, p), _Spring.z);
                // drawn together a hundred lie over one another: each gives less light there; what will stay shines a little stronger as it comes
                float stronger = 1 + a.w * (0.5 + 0.9 * smoothstep(2.8, 0.5, p));
                float light = fade * _Fade.w * _Calm[(int)(a.y + 0.5)] * lerp(0.75, 1.2, c.y) * _PnShow.x * left * lerp(1, 0.30, cord) * stronger * PnUnder(clip, 0.55);
                // over the roads ahead it gives a third (PersonFieldLayer): nothing competes with them
                light *= lerp(1, 0.33, _PnRoadOver * smoothstep(0.15, 0.55, p) * (1 - smoothstep(3.6, 5.2, p)));
                // where it goes through the head it is seen through it
                float u_ = p / 0.2;
                // past the head, whoever stands hides it: drawn as if it were beyond them, from whatever side one looks
                if (_River.w > -0.5) clip.z = PnNearer(clip, q, lerp(max(bed.near, 0.16 * exp(-u_ * u_)), -(2.4 * max(-p, 0) + 0.9), _Spring.w * smoothstep(0.05, 0.20, -p)));
                clip.xy += float2(-d.y, d.x) * v.pos.z * wide * 2 / _ScreenParams.xy * clip.w;
                // behind the head half the light: it has been, and runs away
                if (_River.w > -0.5) light *= lerp(1, 0.5, smoothstep(0.02, -0.30, p));
                o.positionCS = clip;
                o.at = float4(v.pos.z * wide / px, p, px, band);
                o.light = float4(light * room, light, gold, 0);
                o.mixed = _Spring.z * smoothstep(_Spring.y - 1.35, _Spring.y - 0.30, p);
                return o;
            }

            // a line of light so thick (one sigma, metres), never thinner than half a pixel: then it loses light instead
            float Line(float x, float sigma, float px)
            {
                float least = 0.55 * PnDot() / px, s = max(sigma, least);
                return exp(-0.5 * x * x / (s * s)) * sigma / s;
            }

            // what stays, from close to the eye: a ribbon of fine ones
            float Ribbon(float x, float along, float chance, float sigma, float px)
            {
                float close = saturate((px - 520) / 500), one = Line(x, sigma, px), many = 0;
                if (close <= 0) return one;
                for (int k = 0; k < 5; k++)
                {
                    float h = PnHash(float2(chance * 97, k + 3));
                    many += Line(x - ((k + 0.5) / 5 - 0.5) * 3.6 * sigma, 0.30 * sigma, px) * (0.5 + 1.0 * h);
                }

                return lerp(one, many, close);
            }

            // a packet of light: it comes on over one piece and goes out over the next two
            float Packet(float q) { return smoothstep(0, 0.14, q) * (1 - smoothstep(0.14, 0.52, q)); }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.at.x, u = i.at.y, px = i.at.z, sigma = min(_River.y, 0.0042), broad = min(1, 1.7 / _River.x);
                if (i.light.z > 1.5)
                {
                    // down the arm the packets run outward
                    float k = floor(i.light.w * 24 + i.own.z), pulse = Packet(frac(PnRun(0.62) - k / 7 + i.own.y * 0.3));
                    float thick = sigma * max(1, _Kept.y * 0.9) * lerp(0.5, 1, _Kept.w), on = i.light.x * (0.26 + 0.95 * pulse) * (1 - 0.55 * saturate((px - 520) / 500));
                    float3 hue = lerp(PnTier(i.own.x) * 0.95 + 0.02, PN_KEPT, i.mixed);
                    return half4(hue * Ribbon(x, i.light.w * 0.6, i.own.y, thick, px) * on + (PN_MIND * 0.60 + 0.32) * Line(x, sigma * 0.4, px) * on * 0.45 * (1 - 0.7 * saturate((px - 520) / 500)), 0);
                }

                // straight pieces, each of one tone, parted by a notch
                float f = (u + PN_BACK) / PN_PIECE + floor(i.own.y * 3) / 3, piece = floor(f), in_ = f - piece;
                float tone = 0.45 + 1.1 * PnHash(float2(i.own.w, piece + 3)), notch = lerp(1, smoothstep(0.0, 0.085, min(in_, 1 - in_)), saturate(px * 0.012 - 0.6));
                // the packets of the strands go nearly together, so that one sees them come toward the head: each a comet, its front first
                float inward = smoothstep(-0.25, 0.20, u), pulse = Packet(frac(piece / 9 + PnRun(0.34) + i.own.z * lerp(1.0, 0.24, inward)));
                float3 tier = lerp(PnTier(i.own.x) * 0.95 + 0.02, _Mix.rgb, i.mixed);
                float gold = i.light.z;
                tier = lerp(tier, PN_GOLD, gold);
                float band = i.at.w;
                float3 c = tier * exp(-0.5 * x * x / max(band * band, 1e-8)) * (0.040 + lerp(0.05, 0.10, inward) * pulse) * i.light.y * broad * lerp(0.6, 1, inward);
                float thick = sigma * (1 + 1.1 * gold) * lerp(0.62, 1.0 + 0.9 * pulse, inward);
                c += tier * Line(x, thick, px) * ((0.11 * tone + lerp(0.55, 1.05, inward) * pulse) * notch * (0.45 + 0.55 * broad) + 0.5 * gold) * i.light.x;
                return half4(c, 0);
            }
            #endif
            ENDHLSL
        }
    }
}
