// The golden ring over the tree (ChainRingLayer.cs): everyone has the same length of it, and its body holds what they own, from a
// thread to a flame; inside it sit those who steer. It is cut into straight pieces and made of small cut points of light, each the
// same part of all wealth, that drift toward the flame from both sides and rise in it. All of it is placed here, so it glides, closes and turns without a new mesh, and
// when the year turns every grain goes along the ring to whoever owned it then.
Shader "Why/ChRing"
{
    Properties
    {
        _Boost ("Light", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WhyRing.hlsl"

        #define HA_EMBER float3(1.0, 0.36, 0.040)
        #define HA_DEEP float3(1.0, 0.37, 0.066)
        #define HA_STEEL float3(0.52, 0.60, 0.72)
        #define HA_ASH float3(0.72, 0.75, 0.82)
        #define HA_BEADS 24

        float4 _HaPick;                    // the class that is lit, from and to, and how bright the others stay; the light of the loose ring
        float4 _HaCut;                     // where the classes end; the radius of a grain in units
        float4 _HaBead[HA_BEADS];          // who steers: the place on the ring (below 0: to the left), how far in, the radius, steel
        float4 _HaLit[HA_BEADS];           // how bright; which part of its grains it needs, being smaller than in another year

        CBUFFER_START(UnityPerMaterial)
            float _Boost;
        CBUFFER_END

        // how far the ring has closed over a place: it comes from the poor end round to the rich end, on both sides; y: the bright tip of what closes
        float2 HaClosed(float place)
        {
            float on = saturate(_HaShow.y) * 1.04, past = on - (1 - place);
            return float2(smoothstep(0, 0.03, past), on < 1.02 && _HaShow.y > 0 ? exp(-pow(past / 0.03, 2)) : 0);
        }

        // how much a place is looked at when one class is
        float HaLooked(float place) { return place >= _HaPick.x && place <= _HaPick.y ? 1 + 0.6 * (1 - _HaPick.z) : _HaPick.z; }

        // where someone who steers sits
        float3 HaSeat(float4 b) { return HaAt(b.x, -b.y * _HaMid.w, 0.012 * sin(HaTurns(7) + 40 * b.x)); }

        // gold is deep where it is dark and pale where it is bright
        float3 HaGold(float light) { return light < 0.7 ? lerp(HA_EMBER, HA_FLAME, light / 0.7) : lerp(HA_FLAME, HA_PALE, saturate(0.35 * (light - 0.7))); }
        ENDHLSL

        // ---- those who steer have a dark body under their light, which hides what is behind them

        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 at : POSITION;       // the way out of the middle of the ball
                float2 who : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 away : TEXCOORD0;
                float3 eye : TEXCOORD1;
                nointerpolation float4 colour : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.who.x + 0.5);
                float4 b = _HaBead[i];
                float3 p = HaSeat(b) + v.at * b.z * 0.94;
                float light = _HaLit[i].x * _ChShow.x;
                o.positionCS = light > 0.004 ? TransformObjectToHClip(p) : float4(2, 2, 2, 1);
                o.away = p;
                o.eye = TransformWorldToObject(_WorldSpaceCameraPos) - p;
                o.colour = float4(b.w > 0.5 ? HA_STEEL : HA_FLAME, light);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // a stone of a few flat faces, each in one tone
                float3 at = TransformObjectToWorld(i.away), n = WhyFacetNormal(at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, at, _WorldSpaceCameraPos, 0.5, 0);
                return half4(i.colour.rgb * i.colour.w * (0.05 + 0.55 * tone) * _Boost, 1);
            }
            ENDHLSL
        }

        // ---- the grains

        Pass
        {
            Name "Grains"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define IS_BODY 0
            #define IS_FLAME 1
            #define IS_THREAD 2
            #define IS_SPARK 3
            #define IS_LOOSE 4
            #define IS_MARK 5
            #define IS_BEAD 6
            #define IS_GLOW 7
            #define IS_HEART 8

            struct Attributes
            {
                float3 at : POSITION;       // four times what it is a grain of, and the corner; its place (in the body: its dollar); how high in the body (0 to 1)
                float4 more : TEXCOORD0;    // to the inner or the outer side (-1 to 1), light, chance, size
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 corner : TEXCOORD0;
                nointerpolation half3 light : TEXCOORD1;
                nointerpolation half soft : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int code = (int)(v.at.x + 0.5), kind = code >> 2, k = code & 3;
                float part = v.at.y, u = v.at.z, side = v.more.x, light = v.more.y, chance = v.more.z, size = v.more.w;
                float place = abs(part), hand = part < 0 ? -1 : 1, show = _HaShow.x, high = _HaTurn.w, large = _HaTurn.z;
                float other = frac(chance * 57.31), third = frac(chance * 731.7);
                float glint = 0.80 + 0.20 * sin(HaTurns(3 + 4 * other) + 50 * chance), grain = _HaCut.w * large, softer = 1.1;
                // here and there one flashes
                glint += 2.2 * pow(saturate(sin(HaTurns(5 + 6 * third) + 90 * other)), 40);
                float3 p = 0, colour = 0;
                float2 closed = float2(1, 0);
                bool gold = true;
                // how many lie over each other here: light that piles up comes out paler, so its grains are deeper
                float piled = 0;
                if (kind == IS_BODY)
                {
                    // every grain is the same part of all wealth. It drifts toward the flame, goes out and begins again
                    float life = HaWay(13.7 * chance, 11 + 7 * other);
                    place = min(1, HaWhose(place) * exp(0.9 * (0.5 - life)));
                    light *= smoothstep(0, 0.16, life) * smoothstep(1, 0.84, life) * 3.5;
                    // it is cut through where a class ends
                    float unit = 3.14159265 * _HaMid.w, gap = max(1.3 * _ScreenParams.y / 1080 / max(40, _ChShow.z / _ChShow.y), 0.009 * large) / unit;
                    UNITY_UNROLL
                    for (int j = 0; j < 3; j++)
                    {
                        float d = place - _HaCut[j];
                        if (abs(d) < gap && _HaCut[j] > 0.02) place = _HaCut[j] + (d < 0 ? -gap : gap);
                    }

                    float bare = HaBare(place), r = HaThick(place), tall = 1 - (1 - high) * smoothstep(0.10, 0.45, bare);
                    float roll = HaTurns(9 + 5 * third) + 40 * chance;
                    float across = side * sqrt(max(0, 1 - u)) * 0.42 * r + 0.05 * r * sin(roll), up = (2.3 * u - 0.35) * tall * r + 0.05 * r * cos(roll);
                    p = HaAt(hand * place, across, up);
                    // a slow wave of light runs round to the rich end
                    light *= (0.82 + 0.30 * sin(9 * log(place + 0.004) + HaTurns(6))) * HaLooked(place) * _HaYear.z;
                    piled = smoothstep(0.015, 0.085, bare);
                    closed = HaClosed(place);
                }
                else if (kind == IS_FLAME)
                {
                    // the flame of the very few: grains rise in it, in strands that wind round each other
                    float rise = HaWay(u, 7 + 3 * other), t = pow(rise, 1.35), grown = smoothstep(0, 1, _HaShow.y - 1), tip = high * grown;
                    float wide = 0.060 * large * pow(saturate(1 - t), 0.8) * (1 + 0.20 * sin(8 * t - HaTurns(4)));
                    float wind = 6.2831853 * part + 3.2 * t - HaTurns(11), far = side * wide;
                    float sway = 0.024 * large * (sin(6 * t - HaTurns(5.3)) + 0.5 * sin(11 * t - HaTurns(3.4) + 1)) * t;
                    p = HaAt((far * sin(wind) + sway) / (3.14159265 * _HaMid.w), far * cos(wind), 0.02 * large + t * tip);
                    light *= (2.7 * pow(saturate(1 - t), 1.25) + 0.52) * smoothstep(0, 0.04, rise) * smoothstep(1, 0.90, rise) * HaLooked(0) * _HaYear.x;
                    closed.x = smoothstep(1.02, 1.3, _HaShow.y);
                    piled = 1 - 0.6 * t;
                    place = 0;
                }
                else if (kind == IS_HEART)
                {
                    // where the flame begins it is brightest
                    p = HaAt(part * large / (3.14159265 * _HaMid.w), side * large, 0.03 * large + u * large);
                    light *= HaLooked(0) * _HaYear.x;
                    closed.x = smoothstep(0.98, 1.4, _HaShow.y);
                    colour = HA_FLAME;
                    gold = false;
                }
                else if (kind == IS_THREAD)
                {
                    // what the others own would be too thin to see everywhere: a thread runs through all of it
                    // as broad as the poorer half's share of that year makes it
                    float breadth = clamp(HaBare(0.75) / 0.0050, 0.45, 2.4);
                    size *= sqrt(breadth);
                    float2 off = 0.0050 * breadth * large * float2(sin(50 * chance), cos(71 * chance));
                    p = HaAt(part, off.x, off.y);
                    light *= (1 - 0.65 * smoothstep(0.5, 0.2, place)) * (0.86 + 0.14 * sin(20 * place + HaTurns(8))) * HaLooked(place) * (place >= _HaPick.x ? 1 + 0.9 * (1 - _HaPick.z) : 1);
                    closed = HaClosed(place);
                }
                else if (kind == IS_SPARK)
                {
                    // a few leave the flame and go out
                    float life = HaWay(u, 5 + 5 * other), turn = 9 * chance + 3 * life;
                    float2 drift = 0.16 * life * large * float2(sin(turn), cos(turn));
                    p = HaAt((side * 0.05 * large + drift.x) / (3.14159265 * _HaMid.w), drift.y, high * (0.35 + 0.5 * third) + 0.55 * large * life);
                    light *= smoothstep(0, 0.1, life) * pow(1 - life, 1.6) * HaLooked(0) * _HaYear.x;
                    closed.x = smoothstep(1.4, 2, _HaShow.y);
                }
                else if (kind == IS_LOOSE)
                {
                    // nobody looked up who owned what: loose grains, the same all round
                    float wave = HaTurns(11) + 40 * chance;
                    p = HaAt(part + 0.006 * sin(wave), side * 0.030 + 0.012 * sin(wave + 3), u * 0.022 + 0.012 * cos(HaTurns(8) + 9 * chance));
                    show = _HaPick.w;
                    colour = lerp(HA_GOLD, HA_ASH, 0.55);
                    gold = false;
                }
                else if (kind == IS_BEAD)
                {
                    // the light on someone who steers: a ball of grains that turns slowly
                    int i = (int)(part + 0.5);
                    float4 b = _HaBead[i];
                    float a = 6.2831853 * u + HaTurns(23) * ((i & 1) == 0 ? 1 : -1), e = sqrt(max(0, 1 - side * side));
                    float3 away = float3(e * cos(a), side, e * sin(a));
                    p = HaSeat(b) + away * b.z;
                    // bright where it faces us and where the flame shines on it, dim along its edge: a pearl, no bubble
                    float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - p), fire = normalize(HaAt(0, 0, 0.3 * high) - p);
                    float face = saturate(dot(away, eye));
                    show = third < _HaLit[i].y ? _HaLit[i].x : 0;
                    light *= face * face * (1.0 + 1.3 * saturate(dot(away, fire)) + 0.5 * saturate(side));
                    if (b.w > 0.5)
                    {
                        colour = HA_STEEL;
                        gold = false;
                    }
                }
                else if (kind == IS_GLOW)
                {
                    // the breath of light round what is thick, along the whole ring, and round someone who steers (side: who, from 1)
                    int i = (int)(side - 0.5);
                    if (side > 0.5)
                    {
                        p = HaSeat(_HaBead[i]);
                        show = _HaLit[i].x;
                        size *= _HaBead[i].z;
                        light *= 0.9 + 0.1 * sin(HaTurns(5.3) + 9 * chance);
                        colour = _HaBead[i].w > 0.5 ? HA_STEEL : HA_FLAME;
                    }
                    else if (u > 0.001)
                    {
                        // round the flame
                        p = HaAt(part, 0, u * high);
                        light *= (0.92 + 0.08 * sin(HaTurns(5.3))) * HaLooked(0) * _HaYear.x;
                        size *= large;
                        colour = HA_GOLD;
                        closed.x = smoothstep(1.02, 1.6, _HaShow.y);
                    }
                    else
                    {
                        // along the ring: the wider and brighter the more somebody owns there
                        float r = HaThick(place), much = min(HaBare(place), 0.12);
                        p = HaAt(part, 0, 0.55 * r);
                        light *= (0.030 + 0.34 * much) * (0.92 + 0.08 * sin(HaTurns(5.3) + 8 * place)) * HaLooked(place);
                        size *= (0.088 + 1.5 * much) * large;
                        colour = HA_GOLD;
                        closed.x = HaClosed(place).x;
                    }

                    gold = false;
                    glint = 1;
                }
                else
                {
                    // from near a fine clasp round the ring where a class ends
                    float r = HaThick(place), tall = 1 - (1 - high) * smoothstep(0.10, 0.45, HaBare(place)), a = 6.2831853 * u;
                    p = HaAt(part, (0.42 * r + 0.026 * large) * cos(a), 0.80 * tall * r + (1.20 * tall * r + 0.030 * large) * sin(a));
                    colour = HA_PALE;
                    gold = false;
                    glint = 1;
                    show *= _HaShow.w;
                    closed = HaClosed(place);
                }

                float pixels;
                float4 clip = ChainClip(p, pixels);
                // from further off a grain is drawn no smaller than so many pixels, but fainter
                float least = size * max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), wide = size * grain * pixels;
                light *= show * glint;
                if (gold) colour = lerp(HaGold(light), HA_DEEP, piled);
                if (kind == IS_GLOW) wide = least = size * pixels;
                light *= min(1, pow(abs(wide / least), softer));
                wide = max(wide, least);
                float2 corner = k == 0 ? float2(-1, -1) : k == 1 ? float2(-1, 3) : float2(3, -1);
                clip.xy += corner * wide * 2 / _ScreenParams.xy * clip.w;
                // where one piece of the ring meets the next there is a fine dark joint, and each piece has its own tone
                if (kind == IS_BODY || kind == IS_THREAD)
                {
                    float on = place * HA_PIECES, f = frac(on), joint = min(f, 1 - f);
                    light *= (0.74 + 0.52 * ChHash(float2(floor(on) + 0.5, hand * 3 + 5))) * (on < 1 ? 1 : smoothstep(0.015, 0.075, joint));
                }

                light *= _ChShow.x * (closed.x + 1.4 * closed.y);
                o.positionCS = light > 0.0015 ? clip : float4(2, 2, 2, 1);
                o.corner = corner;
                o.light = colour * light * _Boost;
                o.soft = kind == IS_GLOW ? 1 : 0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // a cut point: a rhombus of two faces; the breath round what is thick stays soft
                float d = abs(i.corner.x) * 1.15 + abs(i.corner.y) * 0.85;
                float cut = saturate((1.05 - d) * 1.9) * (i.corner.x + i.corner.y > 0 ? 1.18 : 0.62);
                float a = i.soft > 0.5 ? exp(-3.2 * dot(i.corner, i.corner)) - 0.04 : cut;
                clip(a - 0.01);
                return half4(i.light * a, 0);
            }
            ENDHLSL
        }
    }
}
