// What may come for one person: 800 possible lives of theirs, each a few dozen loose grains that run along their own way into the years.
// Away from the person lie the years, up lies what they keep (one metre: ten times as much, level with the heart: as much as today), to the
// side is only room. Where many lives run it is dense, where few it is thin: that density is the chance. A grain also belongs to one thing
// they put out; when that fails, or the life ends or loses its work, it falls into the river and goes out.
Shader "Why/PnField"
{
    Properties
    {
        _From ("The front of the chest, metres; how far old lives have given way to new ones", Vector) = (0, 0.27, 0.16, 1)
        _Field ("Light, size of a grain, how far into the years it has opened, night", Vector) = (1, 0.0022, 1, 0)
        _Lit ("Which output is touched (-1: none), how much, grains a second, which is posts", Vector) = (-1, 0, 0.05, 9)
        _Hue ("Colour of what is touched", Vector) = (1, 1, 1, 0)
        _HandR ("The right hand, metres; night light of what goes on", Vector) = (0.45, 0.04, 0.4, 1.25)
        _HandL ("The left hand, metres; metres a step of ten is high", Vector) = (-0.55, 0.04, 0.3, 1)
        _Sleep ("The heart of the one who has lain down; how far they lie", Vector) = (1.6, 0.1, 0.4, 0)
        _Marks ("Light of the points that lie across at 5, 10 and 20 years; light of the soft body of the field, its size; the near bank, metres to the right of the chest", Vector) = (0, 0.012, 0.05, 0.9)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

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
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _From, _Field, _Lit, _Hue, _HandR, _HandL, _Sleep, _Marks;
            CBUFFER_END

            #define PN_YEARS 20
            TEXTURE2D_FLOAT(_PnLives);     // lives across, years up: height, side, gold, how much of it is there
            TEXTURE2D_FLOAT(_PnLivesWas);
            TEXTURE2D_FLOAT(_PnFates);     // the year in which a firm closes, posts stop, something made once fails, a slice is worth nothing
            float _PnShares[16];           // where the part of each output ends, adding up to 1
            float _PnSharesWas[16];
            float4 _PnKinds[16];           // of each output: springs from (0 heart, 1 right hand, 2 left hand), pays while asleep, which fate (0 none), -
            float4 _PnPulls[3];            // a place that grows: its way from the chest (x and y for one metre ahead), how much it draws

            struct Attributes
            {
                float3 pos : POSITION;   // life, phase, corner (from 10 on: one of the few large soft grains that give the field its body)
                float4 more : TEXCOORD0; // chance that says which output, side, up, light
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 at : TEXCOORD0;
                nointerpolation float3 colour : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Ahead(float year) { return 1.9 * (0.24 + 0.76 * log(1 + 1.4 * year) / 2.70805); }

            float YearAt(float ahead) { return (exp((ahead / 1.9 - 0.24) / 0.76 * 2.70805) - 1) / 1.4; }

            float4 Life(int life, float year)
            {
                int y = min((int)year, PN_YEARS - 1);
                float t = year - y;
                t = t * t * (3 - 2 * t) * 0.5 + t * 0.5;
                float4 now = lerp(LOAD_TEXTURE2D_LOD(_PnLives, int2(life, y), 0), LOAD_TEXTURE2D_LOD(_PnLives, int2(life, y + 1), 0), t);
                float4 was = lerp(LOAD_TEXTURE2D_LOD(_PnLivesWas, int2(life, y), 0), LOAD_TEXTURE2D_LOD(_PnLivesWas, int2(life, y + 1), 0), t);
                // each life comes over in its own moment
                float k = saturate(_From.w * 1.6 - 0.6 * frac(life * 0.618034));
                return lerp(was, now, k * k * (3 - 2 * k));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(2, 2, 2, 1);
                int life = (int)(v.pos.x + 0.5), k = 0;
                const float now = 0.456, far = 2.2515;
                bool soft = v.pos.z > 5;
                float turn = soft ? v.pos.z - 10 : v.pos.z;
                float2 corner = turn < 0.5 ? float2(-1, -1) : turn < 1.5 ? float2(-1, 3) : float2(3, -1);
                if (life >= 900)
                {
                    // the years: points across, level with the heart, which is as much as today; then down to the near bank, where the year stands
                    if (_Marks.x < 0.004) return o;
                    float a = Ahead(life == 900 ? 5 : life == 901 ? 10 : 20), s = v.pos.y, broad = 0.06 + 0.80 * (a - now) / (far - now);
                    float3 m = float3(_From.x + lerp(-broad, _Marks.w, s), lerp(_From.y, 0.03, smoothstep(0.55, 1, s)), _From.z + a);
                    float4 at = TransformObjectToHClip(m);
                    float e = 0.95 * PnDot();
                    at.xy += corner * e * 2 / _ScreenParams.xy * at.w;
                    o.positionCS = at;
                    o.at = corner;
                    o.colour = PN_WHITE * (_Marks.x * smoothstep(0, 0.2, s) * _PnShow.x * smoothstep(a, a + 0.1, _Field.z * far));
                    return o;
                }

                float swap = step(frac(life * 0.618034 + v.more.x), _From.w), c = v.more.x;
                [loop] for (k = 0; k < 13; k++) if (c < (swap > 0.5 ? _PnShares[k] : _PnSharesWas[k])) break;
                float4 kind = _PnKinds[k];

                // it runs at an even speed; the years lie closer the further they are
                float run = frac(v.pos.y + PnRun(_Lit.z * lerp(0.8, 1.2, frac(life * 0.7548777)))), ahead = far * run, year = max(0, YearAt(ahead));
                if (run > _Field.z) return o;
                float4 l = Life(life, min(year, PN_YEARS - 0.001));
                float wide = 0.035 + 0.30 * pow(saturate((ahead - now) / (far - now)), 0.8), high = l.x * _HandL.w;
                float3 q = _From.xyz + float3(l.y * wide + v.more.y * 0.012, high + v.more.z * (0.010 + 0.022 * run), ahead);

                // where something grows, more of the lives that can get there do, and lean that way
                float s = frac(v.more.x * 7.13 + life * 0.381966);
                for (int j = 0; j < 3; j++)
                {
                    float4 p = _PnPulls[j];
                    if (s < p.w)
                    {
                        float g = smoothstep(0.35, 1.0, run);
                        q.x += (_From.x + p.x * ahead - q.x) * g * 0.72;
                        q.y += p.y * ahead * g * 0.55;
                        break;
                    }

                    s -= p.w;
                }

                // out of the hands or the heart into the field
                float3 source = kind.x < 0.5 ? _From.xyz + float3(v.more.y, v.more.z, 0) * 0.030 : (kind.x < 1.5 ? _HandR.xyz : _HandL.xyz) + float3(v.more.y, v.more.z, 0) * 0.016;
                // off a palm it goes forward over the water and rises into the field on its way; out of the chest it is in it at once
                bool palm = kind.x > 0.5;
                float born = saturate(ahead / lerp(palm ? 1.15 : now + 0.25, now + 0.80, _Sleep.w));
                source = lerp(source + float3(0, 0, ahead * (palm ? 0.85 : 0.25)), _Sleep.xyz + float3(v.more.y, v.more.z, 0) * 0.024 + float3(0, ahead * 0.5, 0), _Sleep.w);
                q = lerp(source, q, born * born * (3 - 2 * born));

                float fate = kind.z < 0.5 ? 99 : LOAD_TEXTURE2D_LOD(_PnFates, int2(life, 0), 0)[(int)(kind.z - 0.5)];
                float falls = max(1 - l.w, saturate((year - fate) * 0.9)), light = v.more.w;
                float3 colour = PN_MIND * 0.80 + 0.16;
                colour = lerp(colour, PN_GOLD * 1.15, smoothstep(0.0, 0.22, l.z));
                // what is seen and not paid goes up as vapour (PnVapour.shader), not into the years
                if (abs(k - _Lit.w) < 0.5) light *= 0.25;

                q.y = lerp(q.y, 0.004, falls * falls);
                light *= saturate((1 - falls) * 1.6) * (q.y < 0 ? 0.55 * exp(q.y * 5) : 1);
                light *= smoothstep(0.0, 0.05, run) * smoothstep(1.0, 0.90, run) * smoothstep(_Field.z, _Field.z - 0.08, run);
                // at night only what works alone goes on
                light *= lerp(1, kind.y > 0.5 ? _HandR.w : 0.03, _Field.w);
                // now and then a whole life lights up
                float beat = frac(life * 0.7548777 + PnRun(1.0 / 26)), glint = exp(-pow((beat - 0.5 - 0.10 * (run - 0.5)) * 95, 2));
                light *= 1 + 5 * glint;
                float touched = abs(k - _Lit.x) < 0.5 ? 1 : 0;
                colour = lerp(colour, _Hue.rgb, touched * _Lit.y);
                light *= lerp(1, touched > 0.5 ? 2.1 : 0.42, _Lit.y);
                light *= _Field.x * _PnShow.x;
                if (light < 0.003) return o;
                float4 clip = TransformObjectToHClip(q);
                float px = PnPixels(clip), want = (soft ? _Marks.z * (0.5 + 0.8 * run) : _Field.y * (1 + 0.5 * glint)) * px;
                // close to the eye it stays a grain and does not swell; the soft ones give way
                if (!soft) want = min(want, 2.3 * PnDot());
                else light *= smoothstep(1500, 500, px);
                float size = max(want, 0.95 * PnDot());
                // the soft ones give a body only where the lives are many
                light *= soft ? _Marks.y * smoothstep(0.12, 0.35, run) * smoothstep(0.55, 0.18, abs(l.x)) : saturate((want * want) / (size * size) * 0.75 + 0.25);
                light *= PnUnder(clip, 0.8);
                clip.xy += corner * size * 2 / _ScreenParams.xy * clip.w;
                o.positionCS = clip;
                o.at = corner;
                o.colour = colour * light;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float a = exp(-2.6 * dot(i.at, i.at)) - 0.03;
                clip(a);
                return half4(i.colour * a, 0);
            }
            ENDHLSL
        }
    }
}
