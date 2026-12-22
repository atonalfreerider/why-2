// Loose points of the person's stage that stand for something one can count, each worked out from its own number: golden points over a head
// for what no body can hold (PN_RING: one for what a cashier keeps in a year), the vapour of a post that rises to its views and rains back
// (PN_POST), and the sky of everybody who is seen, one point for a thousand accounts, as high as their followers in steps of ten (PN_STARS),
// over a haze without points for all who have fewer than a thousand: nobody counted them (PN_HAZE).
// And what wears a moat down, at both hands (PN_WEAR): technology as cold light that falls from above, the ground and the rules as a
// heave from below; what they loosen falls from the fingertips and the rim into the water.
Shader "Why/PnVapour"
{
    Properties
    {
        _At ("Gold: middle of the ring, its radius. Post: how far it drifts, how high its views stand. Stars: from, to, depth from, to", Vector) = (0, 1.6, 0, 0.62)
        _Src ("Where it rises; how many there are, or when it is on top", Vector) = (0, 0.3, 0, 0)
        _Look ("Radius of a point (stars: how many there are), light, how far it has come, number of the first point", Vector) = (0.002, 1, 1, 0)
        _More ("Gold: to the right for the eye (x, z). Post: seconds since it was sent (below 0: all the time), seconds it lasts, width, seen from afar. Wear: how high it falls from, how far round a hand, light of what falls off, -", Vector) = (1, 0, 0, 0)
        _Hue ("Wear: colour of the rim. There _At is the right hand and what wears it (1 technology, 2 the ground, 3 rivals, 4 rules), _Src the left hand and 1 where there is a rim", Vector) = (1, 1, 1, 0)
        _RimR ("Wear: middle of the right rim, its radius", Vector) = (0, 0, 0, 0.05)
        _RimL ("Wear: middle of the left rim, its radius", Vector) = (0, 0, 0, 0.05)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+12" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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
            #pragma multi_compile_local PN_RING PN_POST PN_STARS PN_WEAR PN_HAZE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _At, _Src, _Look, _More, _Hue, _RimR, _RimL;
            CBUFFER_END

            float4 _PnTip[10];  // the fingertips, left and right
            float4 _PnFame[12]; // from the most followers to the fewest: how many points have more (a logarithm), and how many followers that is

            struct Attributes
            {
                float3 pos : POSITION; // number, corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                nointerpolation float3 colour : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float2 Bell(float2 u) { return sqrt(-2 * log(max(u.x, 1e-5))) * float2(cos(6.2831853 * u.y), sin(6.2831853 * u.y)); }

            // where in the sky they gather: x, and their followers (a logarithm)
            float Banks(float x, float f) { return PnNoise(float2(x * 0.9, f * 5.1) + 3) + 0.6 * PnNoise(float2(x * 2.6, f * 10)) + 0.35 * PnNoise(float2(x * 7.9, f * 23)); }

            // the sky thins out toward its two ends
            float Ends(float x) { return smoothstep(0, 1.2, min(x - _At.x, _At.y - x)); }

            // the followers (a logarithm) of the one whom so many points stand above
            float Followers(float rank)
            {
                int k = 0;
                [loop] for (k = 0; k < 10; k++) if (rank < _PnFame[k + 1].x) break;
                float4 a = _PnFame[k], b = _PnFame[k + 1];
                return lerp(a.y, b.y, saturate((rank - a.x) / max(1e-4, b.x - a.x)));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int i = (int)(v.pos.x + 0.5) + (int)(_Look.w + 0.5);
                float3 h = PnDice((uint)i, 1), g = PnDice((uint)i, 7), k = PnDice((uint)i, 13), q, colour;
                float light, radius = _Look.x, halo = 0, tall = 1, least = 0.62, quiet = 0.65;

                #if defined(PN_RING)
                if (i >= _Src.w) return o;
                bool few = _Src.w < 60;
                float rises = 1;
                float R = _At.w, run;
                float3 X = float3(_More.x, 0, _More.y), F = float3(-_More.y, 0, _More.x), Y = F * 0.9135 + float3(0, 0.4067, 0), N = cross(X, Y);
                float2 b1 = Bell(g.xy), b2 = Bell(k.xy);
                if (!few && h.x < 0.18)
                {
                    // the way up: five arms that open into the ring
                    float t = frac(pow(max(h.y, 1e-4), 0.9) + PnRun(0.045)), rr = 0.020 + R * pow(smoothstep(0.34, 1, t), 1.5), th = floor(h.z * 5) * 1.2566 + 0.5 + t * 2.4;
                    if (t > _Look.z) return o;
                    q = _Src.xyz + pow(max(t, 1e-4), 0.85) * (_At.xyz - _Src.xyz) + (X * cos(th) + Y * sin(th)) * rr + float3(b1, b2.x) * (0.007 + 0.016 * t);
                    run = 0.8;
                }
                else
                {
                    float turn = PnRun(1.0 / 90), a = 6.2831853 * ((few ? (i + 0.5) / max(1, _Src.w) : h.y) + turn), thin = h.z < 0.82 ? 1 : 0;
                    float r = R * (1 + (few ? 0 : b1.x * lerp(0.060, 0.014, thin)));
                    if (_Look.z < 0.5 + 0.5 * frac(a / 6.2831853)) return o;
                    q = _At.xyz + (X * cos(a) + Y * sin(a)) * r + N * (few ? 0 : b1.y * lerp(0.030, 0.009, thin));
                    if (few)
                    {
                        // a handful: a string of beads that rises from the shoulder in one bow, never a ring round a head; from whoever sleeps straight out of the chest
                        float n = max(6, _Src.w), on = frac(n * PnRun(0.018)), t = (i + on) / n, wide = 1 - _More.z;
                        q = _Src.xyz + X * (0.235 * wide + 0.15 * t * t) + float3(0, 0.02 + 0.10 * _More.z + 0.80 * t, 0) + F * 0.05 * t;
                        rises = smoothstep(0, 0.10, t) * smoothstep(1, 0.62, t) * (i + 1.5 > _Src.w ? smoothstep(1, 0.5, on) : 1);
                    }

                    float wave = cos((few ? h.z * 9 : a * 4.5) - 6.2831853 * PnRun(0.11));
                    run = few ? 0.8 + 0.2 * wave : 0.55 + 0.45 * wave * wave;
                }

                colour = PN_GOLD;
                light = _Look.y * run * (few ? rises : 0.55 + 0.9 * g.z);
                halo = few ? 0.10 : 0;

                #elif defined(PN_POST)
                float up = _Src.w, t;
                if (_More.x < 0) t = frac(h.x + PnRun(1 / max(1, _More.y)));
                else t = (_More.x - h.x * h.x * 1.6) / max(0.1, _More.y);
                if (t <= 0 || t >= 1) return o;
                float s = min(t / up, 1.6), top = _At.w * (0.80 + 0.24 * h.y), rise = saturate(t / up), fall = saturate((t - up) / (1 - up));
                float2 b1 = Bell(g.xy), b2 = Bell(k.xy);
                float wide = (0.006 + 0.150 * pow(max(s, 1e-4), 1.8)) * _More.z;
                q = _Src.xyz + float3(_At.x, 0, _At.z) * pow(max(s, 1e-4), 1.25) * 0.62;
                q.y = lerp(_Src.y, top, 1 - (1 - rise) * (1 - rise));
                bool stays = h.z < 0.05, rain = h.z > 0.62;
                if (!stays) q.y -= (top + 0.02) * pow(max(fall, 1e-4), rain ? 1.75 : 3.2) * (rain ? 1 : 0.35);
                q += float3(b1.x, 0.45 * b1.y * (1 - fall), b2.x * 0.8) * wide;
                // the air moves it in slow curls
                float2 e = float2(q.x * 1.9 + q.z * 0.8, q.y * 1.5 - q.z * 0.9);
                q += float3(PnNoise(e + float2(0, _WhyFlowTime * 0.11)), 0.6 * PnNoise(e.yx + float2(7, _WhyFlowTime * 0.09)), PnNoise(e * 1.3 + 3)) * 0.30 * wide;
                float mist = exp(-2.4 * t) * smoothstep(0, 0.03, t);
                light = _Look.y * (rain ? lerp(mist, 0.75 * (1 - fall * 0.6), fall > 0 ? 1 : 0) * (fall > 0 ? 0.55 : 1) : mist * (1 - 0.7 * fall)) * (0.35 + 0.9 * g.z) * smoothstep(1.0, 0.93, t);
                if (stays) light = _Look.y * 0.9 * smoothstep(0, 0.03, t) * smoothstep(1, 0.7, t);
                if (q.y < 0) return o;
                tall = rain && fall > 0.02 ? 1 + 7 * sqrt(fall) : 1;
                colour = PN_WHITE;

                #elif defined(PN_WEAR)
                bool right = (i & 1) == 1;
                float3 hand = right ? _At.xyz : _Src.xyz, tip = _PnTip[(right ? 5 : 0) + (int)(h.z * 4.999)].xyz;
                float4 rim = right ? _RimR : _RimL;
                float2 b1 = Bell(g.xy), b2 = Bell(k.xy);
                q = tip;
                colour = 0;
                light = 0;
                if (_At.w < 1.5 && i < 2)
                {
                    // technology, as on the Tree: the soft light of a shaft over each hand
                    q = hand + float3(0, 0.62 * _More.x, 0);
                    radius = 0.62 * _More.y;
                    tall = 0.62 * _More.x / radius;
                    colour = float3(0.16, 0.38, 1.0);
                    light = _Look.y * (0.115 + 0.02 * sin(_WhyFlowTime * 0.9 + 2.4 * i));
                }
                else if (h.x < 0.40)
                {
                    // what is worn away: from the worn side of the rim, and off the fingers, into the water and away with it
                    bool cup = _Src.w > 0.5 && k.z < 0.6;
                    float t = frac(h.y + PnRun(lerp(0.13, 0.24, g.z))), a = (right ? 0.88 : 2.26) + 0.6 * b1.x, drop = 0.34 * t * t;
                    if (cup) q = rim.xyz + float3(cos(a), 0, -0.35 * abs(sin(a))) * rim.w * (1 + 0.6 * t);
                    q += float3(b2.x * (0.003 + 0.020 * t), (cup ? 0 : 0.010) + b2.y * 0.004 - drop, b1.y * (0.003 + 0.016 * t));
                    float under = saturate(-q.y / 0.10);
                    q.z -= 0.36 * under * under;
                    q.y = max(q.y, 0.004);
                    colour = (cup ? _Hue.rgb : PN_MIND) * 0.85 + 0.12;
                    light = _Look.y * _More.z * smoothstep(0, 0.05, t) * (1 - t) * (0.4 + 1.0 * k.y);
                }
                else if (_At.w < 1.5)
                {
                    // and drops that fall through it, most of them faint, and strike a spark from a finger or go past
                    if (h.x > 0.52) return o;
                    float t = frac(h.y + PnRun(lerp(0.34, 0.62, g.z))), fall = min(1, t / 0.84), after = saturate((t - 0.84) / 0.16), own = g.x * g.x;
                    float3 off = float3(cos(6.2831853 * k.x), 0, sin(6.2831853 * k.x)) * sqrt(k.y) * _More.y * 0.62, to = k.z < 0.55 ? tip : hand + off;
                    q = lerp(to + 0.8 * off + float3(0, _More.x * (0.9 + 0.5 * g.y), 0), to, fall * (0.55 + 0.45 * fall));
                    colour = lerp(float3(0.20, 0.45, 1.0), 1, 0.05 + 0.35 * own * own);
                    light = _Look.y * (0.16 + 1.5 * own * own) * (after > 0 ? (k.z < 0.55 ? 1.8 : 0) * (1 - after) * (1 - after) : smoothstep(0, 0.25, fall) * (0.35 + 0.65 * fall));
                    radius *= after > 0 ? 1.5 + 1.5 * after : 1;
                    tall = after > 0 ? 1 : 4 + 9 * g.y * g.y;
                }
                else if (_At.w < 2.5 || _At.w > 3.5)
                {
                    // the ground: the water heaves under the hand, green above and red beneath; or a state's rules, of steel
                    float far = _More.y * 3.2, r = sqrt(h.y) * far, th = 6.2831853 * h.z, near = 1 - r / far;
                    float wave = pow(saturate(0.5 + 0.5 * cos(6.2831853 * (r / far * 1.5 + PnRun(0.15)))), 3);
                    bool above = k.x > 0.5;
                    q = float3(hand.x, 0, hand.z) + float3(cos(th), 0, sin(th)) * r;
                    q.y = 0.006 + (0.02 + 0.13 * wave) * near + (above ? 0.014 : 0) + 0.004 * b2.x;
                    colour = _At.w > 3.5 ? _Hue.rgb : above ? PN_LIFE * 0.9 + 0.05 : PN_MATTER * 0.95 + 0.05;
                    light = _Look.y * (0.12 + 0.9 * wave) * near * (0.4 + 0.9 * g.z);
                }

                #elif defined(PN_HAZE)
                // two triangles, the plane they all stand in: what is seen there is worked out for each pixel
                float2 part = i == 0 ? float2(v.pos.y == 1, v.pos.y == 2) : float2(v.pos.y != 1, v.pos.y != 2);
                q = float3(lerp(_At.x, _At.y, part.x), lerp(_Src.x, _Src.y, part.y), 0);
                o.positionCS = TransformObjectToHClip(q);
                o.at = q;
                o.colour = PN_WHITE * _Look.y * _PnShow.x;
                return o;

                #else
                // everybody who is seen
                if (i >= _Look.x) return o;
                float rank = log10(i + 0.5), f = Followers(rank), low = smoothstep(4.9, 3.1, f);
                float2 b1 = Bell(g.xy);
                q.x = lerp(_At.x, _At.y, h.x);
                q.z = lerp(_At.z, _At.w, h.y);
                float n = Banks(q.x, f);
                q.y = 0.65 + 0.94 * (f - 2) + low * low * (0.25 * PnNoise(float2(q.x * 0.9, 41)) + 0.05 * b1.x);
                q.x += 0.10 * sin(_WhyFlowTime * 0.05 + h.z * 6.28) * low;
                if (q.y > _Src.w || q.y < _Src.z) return o;
                float pareto = min(5, pow(max(1e-4, 1 - h.z), -1 / 2.4) - 1), base = f < 3.5 ? lerp(0.026, 0.085, (f - 3) * 2) : f < 4 ? lerp(0.085, 0.28, (f - 3.5) * 2) : f < 5 ? lerp(0.28, 0.50, f - 4) : f < 6 ? lerp(0.50, 1.05, f - 5) : f < 7 ? lerp(1.05, 2.4, f - 6) : lerp(2.4, 3.4, saturate(f - 7));
                light = _Look.y * base * (0.40 + 0.80 * pareto) * lerp(1, smoothstep(-0.55, 0.9, n) * 1.9, low);
                // mist is as fine as a pixel, stars are not
                least = f < 4 ? 0.62 : f < 5 ? lerp(0.62, 1.35, f - 4) : f < 6 ? lerp(1.35, 1.9, f - 5) : lerp(1.9, 3.0, saturate(f - 6));
                radius = 0;
                float beat = 0.85 + 0.15 * sin(_WhyFlowTime * (0.7 + h.x) + h.y * 40);
                light *= beat * Ends(q.x);
                quiet = 0.88;
                halo = f > 5 ? min(0.08 * light, 0.14) : 0;
                colour = PN_WHITE;
                #endif

                light *= _PnShow.x;
                if (light < 0.002) return o;
                float4 clip = TransformObjectToHClip(q);
                float px = PnPixels(clip), want = radius * px, size = max(want, least * PnDot());
                light *= (radius > 0 ? saturate(want * want / (size * size) * 0.92 + 0.08) : 1) * PnUnder(clip, quiet);
                float2 corner = v.pos.y < 0.5 ? float2(-1, -1) : v.pos.y < 1.5 ? float2(-1, 3) : float2(3, -1);
                float grow = halo > 0 ? 5 : 1.6;
                clip.xy += corner * float2(1, tall) * size * grow * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = float3(corner * grow, halo);
                o.colour = colour * light;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(PN_HAZE)
                // under a thousand followers it thins out; over that it is the light of all the points too fine to be seen
                float x = i.at.x + 0.12 * sin(_WhyFlowTime * 0.05), f = (i.at.y - 0.65) / 0.94 + 2, low = smoothstep(4.9, 3.1, f), g = f - low * low * (0.27 * PnNoise(float2(x * 0.9, 41)) + 0.10 * PnNoise(float2(x * 2.7, 17)));
                float thin = g < 3 ? pow(max(0, 1 - (3 - g) / 1.3), 1.5) : pow(10, -0.55 * (g - 3));
                // and it has no edge: where its plane ends there is nothing of it left
                thin *= smoothstep(_Src.x, _Src.x + 0.25, i.at.y) * smoothstep(_Src.y, _Src.y - 1.1, i.at.y);
                float light = 0.080 * thin * (0.07 + 1.8 * smoothstep(-0.40, 1.0, Banks(x, g))) * Ends(i.at.x);
                // loose grain, as long as one could see it
                float2 cell = i.at.xy / 0.012, c = floor(cell);
                float grain = 0.74 + 1.1 * PnKnot((int2)c) * exp(-5 * dot(cell - c - 0.5, cell - c - 0.5));
                light *= lerp(1, grain, saturate(1.6 - length(fwidth(cell))));
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(i.colour * light * PnUnder(TransformObjectToHClip(i.at), 0.80), 0);
                #else
                float d = dot(i.at.xy, i.at.xy), a = max(0, exp(-1.6 * d) - 0.017);
                if (i.at.z > 0) a += i.at.z * max(0, exp(-0.16 * d) - 0.02);
                return half4(i.colour * a, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
