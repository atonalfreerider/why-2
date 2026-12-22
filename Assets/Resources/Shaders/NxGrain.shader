// The grains of "What next": the water of the river and what could become of it. Solid grains run on the river's skin in fine
// threads, and on through the arms as far as reality has run. Loose grains are born at the curtain; each follows one way things could
// go, and the ways lie where the forecast puts them: eight tenths of an arm's loose light lies between the ends of its range, a quarter
// close to its middle. Past the year that is told only single grains go on. The last are large and faint: the glow along every arm
// and every layer; and a thread of dust where each arm would run if nothing changed.
Shader "Why/NxGrain"
{
    Properties
    {
        _Boost ("Light", Float) = 1
        _Crowd ("Solid grains, loose grains, grains to a unit of skin", Vector) = (40000, 30000, 600, 0)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyNext.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Boost;
                float4 _Crowd;
            CBUFFER_END

            struct Attributes
            {
                float3 who : POSITION;      // its number, corner, 0 solid, 1 loose; else its strand, corner, 2 glow of an arm, 3 of a layer, 4 dust on its lane
                float4 way : TEXCOORD0;     // place on the way at time 0, ways a second, two chances
                float4 own : TEXCOORD1;     // spreads from the middle, the possible way it keeps to (0: none, over 50: close to the middle), a chance, spreads to the back
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                half4 light : TEXCOORD1;    // colour, 1: a glow
                UNITY_VERTEX_OUTPUT_STEREO
            };

            struct Water
            {
                float3 at, n;
                float wide;        // the room its strand's skin has there
            };

            // a place on the river's skin: strand, how far up in its layer, off the skin, which side
            Water Skin(float x, int s, float up, float off, float side)
            {
                Water w;
                NxRiver r = NxRiverAt(x);
                float2 a = NxPastAt(s, r.year);
                float turn = lerp(a.x, a.y, up) + NxTwist(x);
                w.n = float3(0, sin(turn), side * cos(turn));
                w.at = float3(x, _NxEnds.z + r.bed.x, r.bed.y) + (r.radius + off * (1 + r.early)) * w.n;
                w.wide = (a.y - a.x) * r.radius * 1.5;
                return w;
            }

            // the middle of an arm's light: what is likely, and behind the head of what happens, what came
            float3 Middle(NxStrand k, int s, float on, float front, out float4 range, out float4 run, out float ran)
            {
                float part;
                range = NxArmAt(2 * s, on);
                run = NxArmAt(2 * s + 1, on);
                ran = _NxRun.y * smoothstep(0.02, -0.02, on - front / _NxTime.w) * step(0.01, front);
                return NxLaneAt(k, on, part) + float3(0, lerp(run.w, run.x, ran), 0);
            }

            // the soft lights along an arm (round what is likely, and round what came) and along a layer of the river
            Varyings Glow(Attributes v, Varyings o)
            {
                int s = (int)(v.who.x + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return o;
                NxStrand k = NxLoad(s);
                bool arm = v.who.z < 2.5;
                float on = frac(v.way.x + v.way.y * _NxShow.w), end = _NxTime.x + _NxTime.y * _NxTime.w, x = arm ? lerp(_NxTime.x, end, on) : lerp(_NxEnds.x, _NxTime.x, on), r, light, apart, along;
                if (x > _NxShow.x || x < _NxShow.y) return o;
                float3 at, next;
                if (arm)
                {
                    float4 range, run, range2, run2;
                    float ran, ran2, front = NxFront(k);
                    at = Middle(k, s, on, front, range, run, ran);
                    next = Middle(k, s, on + 0.5 / 40, front, range2, run2, ran2);
                    r = lerp(clamp(0.10 + 0.55 * (range.z - range.y), 0.15, 0.40), run.z + 0.17, ran);
                    apart = (end - _NxTime.x) / 40;
                    // longer where the next one is further off: no row of beads
                    along = max(r, 2.7 * length(next - at));
                    light = lerp(0.030 * NxKnowing(k, on) * (on > k.sure ? 0.6 : 1), 0.060 * (1 + 1.6 * NxBurn(k, on * _NxTime.w)) * (1 - 0.65 * NxHeld(k)), ran) * step(1e-4, run.y) * k.there * smoothstep(0.02, 0.26, on) * smoothstep(1, 0.90, on);
                }
                else
                {
                    NxRiver river = NxRiverAt(x);
                    float2 a = NxPastAt(s, river.year);
                    float turn = 0.5 * (a.x + a.y) + NxTwist(x), high = 0.5 * river.radius * (sin(a.y) - sin(a.x));
                    at = float3(x, _NxEnds.z + river.bed.x, river.bed.y) + 0.97 * river.radius * float3(0, sin(turn), -cos(turn));
                    next = at + float3(0.02, 0, 0);
                    r = along = clamp(1.3 * high, 0.34, 0.46);
                    apart = (_NxTime.x - _NxEnds.x) / 54;
                    light = 0.060 * min(1, high / 0.22) * exp(-0.42 * river.early) * smoothstep(1, 0.96, on);
                }
                // so bright that all of them together are as bright as one is meant to be
                light *= min(1.5, apart / along) * k.glow * _NxRun.w * NxUnder(NxUp(at)) * _Boost;
                if (light < 0.0005) return o;
                float pixels, pixels2;
                float4 clip = NxClip(at, pixels), clip2 = NxClip(next, pixels2);
                float2 scr = _ScreenParams.xy * 0.5, dir = NxAlong(clip, clip2);
                o.corner = v.who.y < 0.5 ? float2(-1, -1) : v.who.y < 1.5 ? float2(-1, 3) : float2(3, -1);
                clip.xy += (dir * o.corner.x * along + float2(-dir.y, dir.x) * o.corner.y * r) * pixels / scr * clip.w;
                o.positionCS = clip;
                o.light = half4(NxMost(k.works) * light, 1);
                return o;
            }

            // where the arm would run if nothing changed: dust that sinks a little, brighter when one asks about the arm alone
            Varyings Dust(Attributes v, Varyings o)
            {
                int s = (int)(v.who.x + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return o;
                NxStrand k = NxLoad(s);
                float on = v.way.x, part;
                float3 at = NxLaneAt(k, on, part) + float3(0, 0.012 * v.own.x, 0.012 * v.own.w);
                float light = k.there * lerp(0.16, 0.95, smoothstep(1.05, 1.3, k.glow)) * min(1, k.glow * 1.2) * smoothstep(0.30, 0.55, on) * (0.5 + 0.9 * v.way.z) *
                    (0.75 + 0.35 * sin(6.2831853 * (v.own.z + 120.0 / 4096 * _NxShow.w))) * _NxRun.w * NxUnder(NxUp(at)) * _Boost;
                if (light < 0.004 || at.x > _NxShow.x || at.x < _NxShow.y) return o;
                float pixels;
                float4 clip = NxClip(at, pixels);
                o.corner = v.who.y < 0.5 ? float2(-1, -1) : v.who.y < 1.5 ? float2(-1, 3) : float2(3, -1);
                clip.xy += o.corner * 0.92 * NxDots() / (_ScreenParams.xy * 0.5) * clip.w;
                o.positionCS = clip;
                o.light = half4(lerp(float3(0.62, 0.70, 0.85), NxMost(k.works), 0.25) * light, 0);
                return o;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                if (v.who.z > 3.5) return Dust(v, o);
                if (v.who.z > 1.5) return Glow(v, o);
                bool loose = v.who.z > 0.5;
                int number = (int)(v.who.x + 0.5);
                float4 who = LOAD_TEXTURE2D_LOD(_NxWho, int2(number & (NX_WHO - 1), loose ? 1 : 0), 0);
                int s = (int)(who.x + 0.5);
                if (s >= (int)(_NxRun.z + 0.5)) return o;
                NxStrand k = NxLoad(s);
                float all = _NxEnds.y - _NxEnds.x, on = frac(v.way.x + v.way.y * _NxShow.w);
                // the loose ones are born at the curtain; most of them early, where the ways are still close
                float x = loose ? _NxTime.x + on * (_NxEnds.y - _NxTime.x) : _NxEnds.x + on * all;
                float ahead = (x - _NxTime.x) / (_NxTime.y * _NxTime.w);
                // the river comes in and runs out with a frayed edge
                float fray = x + 0.9 * (v.own.z - 0.5);
                if (fray > _NxShow.x || fray < _NxShow.y) return o;

                // its thread in the water: fine ones side by side, a few grains run between them
                float threads = k.layer, place = v.own.z * threads, thread = floor(place);
                bool free = v.way.w > 0.88;
                float up = free ? v.own.z : (NxDrift(thread, x, s) + 0.24 * (frac(place) - 0.5)) / threads;
                float share = free ? v.way.z : NxShare(s, thread), seed = 31 * s + thread;
                // some of it is spray over the skin
                float over = frac(v.way.z * 7.13), off = over > 0.86 ? 0.015 + 0.9 * (over - 0.86) : 0.004;
                float side = frac(v.way.w * 11.7) < 0.84 ? -1 : 1;

                float3 at, next, n = float3(0, 0, -1);
                float light, wide = 1e3, size = 1, skin = 1, pale = 0;
                if (!loose && ahead <= 0)
                {
                    Water w = Skin(x, s, up, off, side);
                    at = w.at; n = w.n; wide = w.wide;
                    next = Skin(x + 0.03, s, up, off, side).at;
                    // light runs with the water, in every thread its own
                    float own = NxHash(float2(seed, 3.1));
                    light = (free ? 0.6 : 0.30 + 2.6 * own * own * own) * (0.80 + 0.75 * NxWander(1.1 * x - 0.31 * _NxShow.w, seed));
                    light *= over > 0.86 ? 0.35 : 1;
                    light *= exp(-0.42 * max(0, NxPlace(_NxKnown.x) - x));
                }
                else
                {
                    float part, h = ahead * _NxTime.w, front = NxFront(k);
                    float3 lane = NxLaneAt(k, ahead, part);
                    float4 range = NxArmAt(2 * s, ahead), run = NxArmAt(2 * s + 1, ahead);
                    if (!loose)
                    {
                        // solid only where it has happened, in a few threads round the arm
                        if (h > front || k.there < 0.5) return o;
                        // they wind round it as the strings of a rope do, on the threads its skin has
                        float t = floor(v.own.z * k.threads), turn = 6.2831853 * ((NxThreadAt(t, s + 0.5) + 0.16 * (v.way.w - 0.5)) / k.threads + NxWound(x, s));
                        seed = 31 * (s + 0.5) + t;
                        share = NxShare(s, t);
                        float2 r = NxCut(k, run.z, part) + (over > 0.90 ? 0.02 + 0.3 * (over - 0.90) : 0.003);
                        n = normalize(float3(0, sin(turn) * r.y, -cos(turn) * r.x));
                        at = lane + float3(0, run.x + r.x * sin(turn), -r.y * cos(turn));
                        float part2;
                        next = NxLaneAt(k, ahead + 0.008, part2) + float3(0, NxArmAt(2 * s + 1, ahead + 0.008).x + r.x * sin(turn), -r.y * cos(turn));
                        wide = 3.14 * (r.x + r.y);
                        float own = NxHash(float2(s + 0.5, t));
                        light = _NxRun.y * (0.75 + 2.6 * own * own) * (0.9 + 0.6 * NxWander(1.6 * x - 0.31 * _NxShow.w, seed)) * NxNear(lane.z);
                        light *= NxEnding(k, h + 0.03 * _NxTime.w * (v.way.z - 0.5));
                        // what left its cloud burns, what held steps back
                        float burn = NxBurn(k, h);
                        light *= (1 + 1.5 * burn) * (1 - 0.55 * NxHeld(k));
                        pale = 0.55 * burn;
                        // the head of what is happening
                        float head = (front - h) * _NxTime.y, going = saturate(min(_NxTime.w, k.known) - _NxRun.x);
                        light *= 1 + 3.7 * going * exp(-head * 6);
                        size = 1 + 0.5 * going * exp(-head * 6);
                    }
                    else
                    {
                        // only single grains go on past the year that is told
                        if (ahead > 1 + 0.05 * (v.way.z - 0.5) && (ahead > _NxTime.z || frac(v.way.z * 31.7) > 0.17)) return o;
                        // and fewer and fewer where nobody can say how far it may go
                        if (k.lost && frac(v.way.z * 17.3) > NxKnowing(k, ahead)) return o;
                        // how far from the middle this way lies. A quarter keeps close to the middle, where it is the number that is told; the
                        // others lie so that half of all is within the inner range, eight in ten within the outer; a way is not straight,
                        // it wanders among its neighbours
                        bool spine = v.own.y > 50 && !k.vague, along = v.own.y > 0.5 && !(v.own.y > 50 && k.vague);
                        float way = s * 41 + v.own.y, open = smoothstep(0, 0.16, ahead);
                        float z = spine ? 0 : along ? v.own.x + 0.42 * open * NxWander(ahead * 2.6 + 0.37 * v.own.y, way) + 0.022 * v.own.w : v.own.x;
                        float m = abs(z), inner = k.vague ? 0.6745 : 0.4307, outer = k.vague ? 1.2816 : 1.1108;
                        float2 reach = z < 0 ? run.w - range.yx : range.zw - run.w;
                        float off2 = m < inner ? m / inner * reach.x : m < outer ? lerp(reach.x, reach.y, (m - inner) / (outer - inner)) : reach.y + (m - outer) * (reach.y - reach.x) / (outer - inner);
                        float spread = min(0.62, 0.35 * (range.w - range.x)), back = spine ? 0.12 * v.own.w : along ? 1.9 * NxWander(0.7 * ahead + way * 0.77, way + 9) + 0.03 * v.own.w : v.own.w;
                        float turn = 6.2831853 * (along ? NxHash(float2(way, 2.2)) : v.own.z);
                        float2 r = NxCut(k, 0.25 * run.y, part) * (along ? 0.35 + 0.6 * NxHash(float2(way, 8.8)) : sqrt(v.way.w));
                        float up2 = spine ? 0.016 * v.own.x + 0.05 * open * NxWander(ahead * 3.7, way) : off2 * sign(z);
                        at = lane + float3(0, r.x * sin(turn) + run.w + up2, -r.y * cos(turn) + spread * back);
                        // it leaves the skin at the curtain and is on its own a little later
                        float leave = smoothstep(0, 0.10, ahead);
                        if (leave < 1) at = lerp(Skin(_NxTime.x, s, up, off, side).at + float3(x - _NxTime.x, 0, 0), at, leave);
                        next = at + float3(0.03, 0, 0);
                        // a way has one colour; the middle has all of them
                        share = along && !spine ? NxShare(s, v.own.y) : v.way.z;
                        skin = 1 - leave;
                        float breath = 0.78 + 0.40 * sin(6.2831853 * (v.own.z + 90.0 / 4096 * _NxShow.w * (1 + floor(3 * v.way.w))));
                        light = step(1e-4, run.y) * k.there * breath * (spine ? 1.15 : along ? 0.70 + 0.6 * NxHash(float2(way, 4.4)) : 0.8) * lerp(1.35, 0.85, sqrt(saturate(ahead))) * NxNear(at.z);
                        // no two alike: many fine ones, a few that are large, now and then a spark; the nearer the larger
                        float own = frac(v.way.z * 53.1);
                        size = (own > 0.975 ? 1.9 : own > 0.84 ? 1.3 : 0.86) * lerp(1.25, 0.9, saturate((at.z + 1.6) / 2.4));
                        light *= own > 0.975 ? 1.9 : own > 0.84 ? 1.3 : 0.8;
                        // the middle ends where it can no longer be told
                        light *= spine ? smoothstep(k.sure + 0.02, k.sure - 0.04, ahead) : 1;
                        // what did not happen steps back once one knows what did. Where reality left it, it stays as a pale ghost with a dark
                        // gap round what came
                        float ran = _NxRun.y * smoothstep(0.03, -0.03, ahead - front / _NxTime.w) * step(0.01, front), burn = NxBurn(k, _NxTime.w);
                        light *= lerp(1, lerp(lerp(0.50, 0.26, NxHeld(k)), spine ? 1.9 : 0.80, burn), ran);
                        light *= 1 - 0.92 * ran * burn * (1 - smoothstep(run.z + 0.06, run.z + 0.34, length((at - lane).yz - float2(run.x, 0))));
                        pale = max(0.70 * ran * burn, k.lost ? 0.75 * smoothstep(k.sure, k.sure + 0.15, ahead) : 0);
                        light *= smoothstep(_NxTime.z, _NxTime.z - 0.05, ahead);
                    }
                }

                // as many grains as the skin has room for
                float room = _Crowd.x * who.y / all;
                if (!loose && NxHash(float2(number, 7.3)) * room > _Crowd.z * wide) return o;

                float3 eye = normalize(NxEye() - at);
                light *= k.glow * _NxRun.w * lerp(0.60, NxLit(n, eye), skin) * NxUnder(NxUp(at)) * _Boost;
                if (light <= 0.004) return o;

                float pixels, pixels2;
                float4 clip = NxClip(at, pixels), clip2 = NxClip(next, pixels2);
                float2 scr = _ScreenParams.xy * 0.5, dir = NxAlong(clip, clip2);
                size *= max((loose ? 1.15 : 1.05) * NxDots(), 0.0088 * pixels) * (0.8 + 0.45 * v.way.w);
                float2 corner = v.who.y < 0.5 ? float2(-1, -1) : v.who.y < 1.5 ? float2(-1, 3) : float2(3, -1);
                float2 px = dir * corner.x * size * lerp(1, 3.4, skin) + float2(-dir.y, dir.x) * corner.y * size;
                clip.xy += px / scr * clip.w;
                o.positionCS = clip;
                o.corner = corner;
                // what burns goes toward white in its own colour, what was only possible toward ash
                float3 tint = NxTier(k, share);
                o.light = half4(lerp(tint, loose ? float3(0.42, 0.50, 0.64) : float3(1, 1, 1), pale) * light, 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float a = exp(-3.2 * dot(i.corner, i.corner)) - 0.04;
                clip(a);
                // a faint glow would show steps: a little noise hides them
                a *= lerp(1, 0.75 + 0.5 * frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))), i.light.w);
                return half4(i.light.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
