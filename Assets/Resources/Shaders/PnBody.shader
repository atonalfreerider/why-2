// Somebody: a net that is dark, so that it hides what is behind it, with an edge of light and fine specks on cloth and skin: matter at the
// feet, life in the middle, knowledge on top. What stays with them lights it from within. No face, nobody seen from the front. The places
// of all poses lie in one table; a vertex knows only its number, and the body glides between four poses.
Shader "Why/PnBody"
{
    Properties
    {
        _Rows ("First row of four poses", Vector) = (0, 0, 0, 0)
        _Mix ("How much of each", Vector) = (1, 0, 0, 0)
        _Rest ("First row of the pose the specks sit in; 1: a hand, that has no colours of its own; mirrored", Vector) = (0, 0, 0, 0)
        _Look ("Light, edge, radius of what stays, how much of it shines from within", Vector) = (1, 1, 0.098, 1)
        _Heart ("The heart, metres from the ground; size of a cell", Vector) = (0, 1.22, 0.06, 0.0078)
        _From ("Where light comes from; 1: stands in water, a quarter: goes dark toward the ground", Vector) = (0.35, 0.45, 1, 1)
        _Here ("How much is there, seed, height of the water, breath", Vector) = (1, 0, 0.93, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WhyPerson.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Rows, _Mix, _Rest, _Look, _Heart, _From, _Here;
        CBUFFER_END

        TEXTURE2D_FLOAT(_PnShape); // every pose of every net: place in metres from the ground, and the way the skin faces

        struct Attributes
        {
            float3 pos : POSITION; // number of the point, height value (feet 0, head 1; on a hand how far along the arm), part (on a hand how deep in a fold)
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 at : TEXCOORD0;
            float3 rest : TEXCOORD1;
            float3 normal : TEXCOORD2;
            float2 tier : TEXCOORD3;
            float3 eye : TEXCOORD4;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        void Fetch(int i, float row, float much, inout float3 at, inout float3 n)
        {
            if (much < 0.001) return;
            float4 t = LOAD_TEXTURE2D_LOD(_PnShape, int2(i & 1023, (int)(row + 0.5) + (i >> 10)), 0);
            float c = t.w, x = floor(c / 65536), y = floor((c - x * 65536) / 256), z = c - x * 65536 - y * 256;
            at += t.xyz * much;
            n += (float3(x, y, z) - 128) * much;
        }

        Varyings Body(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            int i = (int)(v.pos.x + 0.5);
            float3 at = 0, n = 0, rest = 0, none = 0;
            Fetch(i, _Rows.x, _Mix.x, at, n);
            Fetch(i, _Rows.y, _Mix.y, at, n);
            Fetch(i, _Rows.z, _Mix.z, at, n);
            Fetch(i, _Rows.w, _Mix.w, at, n);
            Fetch(i, _Rest.x, 1, rest, none);
            n = normalize(n);
            float d = distance(at, _Heart.xyz);
            at += n * _Here.w * exp(-d * d * 24);
            if (_Rest.z > 0.5) { at.x = -at.x; n.x = -n.x; }
            o.at = at;
            o.rest = rest;
            o.normal = n;
            o.tier = v.pos.yz;
            o.eye = TransformWorldToObject(_WorldSpaceCameraPos);
            o.positionCS = TransformObjectToHClip(at);
            return o;
        }

        float3 Hue(float t) { return _Rest.y > 0.5 ? t < 0.36 ? PN_LIFE : PN_MIND : t < 0.30 ? PN_MATTER : t < 0.81 ? PN_LIFE : PN_MIND; }

        // the same without a step from one to the next, for the skin between the specks
        float3 Skin(float t)
        {
            if (_Rest.y > 0.5) return lerp(PN_LIFE, PN_MIND, smoothstep(0.34, 0.38, t));
            return t < 0.55 ? lerp(PN_MATTER, PN_LIFE, smoothstep(0.285, 0.315, t)) : lerp(PN_LIFE, PN_MIND, smoothstep(0.79, 0.83, t));
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            Varyings Vert(Attributes v) { return Body(v); }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(i.at - i.eye);
                float s = _Heart.w, face = saturate(-dot(n, v));
                float3 key = normalize(_From.xyz);
                float lamp = saturate(dot(n, key)), up = saturate(n.y);
                float3 cell = floor(i.rest / s), chance = PnHash3(cell + _Here.y);
                float hand = _Rest.y, open_ = hand > 0.5 ? 1 - 0.72 * i.tier.y : 1;
                clip(_Here.x * 1.02 - 0.01 - chance.z);
                // one's own arm goes dark toward the elbow and is gone there, grain by grain
                float arm = hand > 0.5 ? smoothstep(0.06, 0.34, i.tier.x) : 1;
                if (hand > 0.5) clip(smoothstep(0.03, 0.17, i.tier.x) - PnHash(floor(i.positionCS.xy)) * 0.98 - 0.01);

                float3 hue = Hue(i.tier.x + (chance.x - 0.5) * 0.05);
                float seam = hand > 0.5 ? 1 : 0.12 + 0.88 * smoothstep(0.004, 0.055, abs(i.tier.x - 0.30));
                float deep = 1, wet = 0;
                if (_From.w > 0.5)
                {
                    float over = i.at.y - _Here.z, line_ = max(0.0022, fwidth(i.at.y) * 0.9);
                    deep = over < 0 ? 0.42 * exp(over * 3.2) : 1;
                    wet = exp(-(over * over) / (line_ * line_)) * 0.42;
                }
                else if (_From.w > 0.1) deep = lerp(0.24, 1, smoothstep(0.03, 0.42, i.at.y));

                float edge = pow(1 - face, 3.2), lit = pow(lamp, 1.2);
                float3 c = Skin(i.tier.x) * (0.012 + (0.034 + 0.16 * hand) * lit + (0.040 + 0.05 * hand) * up + edge * _Look.y * (0.30 + 0.84 * lit)) * seam * open_;

                float weight = (0.065 + 0.62 * pow(lamp, 1.3) + 0.20 * up + 0.66 * pow(1 - face, 2.5)) * (0.10 + 0.90 * seam) * open_ * (1 - 0.35 * hand);
                c += (hue * 0.92 + 0.05) * PnSpecks(i.rest, s) * weight;

                float far = distance(i.at, _Heart.xyz) / (0.115 + 1.15 * _Look.z);
                c += PN_MIND * (0.34 * _Look.w * exp(-far * far) * min(1.3, pow(max(_Look.z, 1e-4) / 0.098, 0.8)) * (0.55 + 0.45 * face));
                c = c * deep + (PN_LIFE * 0.45 + PN_MIND * 0.55) * wet;
                return half4(c * _Look.x * _PnShow.x * arm, 1);
            }
            ENDHLSL
        }
    }
}
