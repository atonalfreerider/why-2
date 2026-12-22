// The moat of a person: a flat ring round the wrist with upright blades on it, open toward the hand, cut from facets (Docs/handoff/forms.md).
// Three to nine blades for its depth, each in the colour of one kind of protection; where something wears it, a blade or two stand broken. One
// blade lights as the last goes out. The mesh says only which blade and which point; the places are worked out here (PersonMoat.cs).
Shader "Why/PnCup"
{
    Properties
    {
        _At ("The middle of the ring, metres; blades", Vector) = (0, 0, 0, 3)
        _Up ("Which way the blades stand; how high, metres", Vector) = (0, 1, 0, 0.07)
        _Side ("Across the wrist; chance", Vector) = (1, 0, 0, 1)
        _Size ("Radius at the points, at the foot, how broad the blades", Vector) = (0.064, 0.052, 0, 0)
        _Look ("Light, blades broken, on which side, how much of it is there", Vector) = (1, 0, 0, 1)
        _Rows ("Up to which part of the blades the strongest protection reaches, the middle one", Vector) = (1, 1, 0, 0)
        _C0 ("Colour of the strongest protection", Vector) = (0.2, 0.42, 1, 0)
        _C1 ("Colour of the middle one", Vector) = (0.2, 0.42, 1, 0)
        _C2 ("Colour of the weakest", Vector) = (0.2, 0.42, 1, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+12" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            ZWrite On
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
                float4 _At, _Up, _Side, _Size, _Look, _Rows, _C0, _C1, _C2;
            CBUFFER_END

            #define FLATS 18

            struct Attributes
            {
                float3 pos : POSITION;     // blade or piece of the ring, which of its points, 0 blade, 1 ring
                float4 corner : TEXCOORD0;
                float4 turns : TEXCOORD1;  // the sides that are lit, opposite each corner
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 own : TEXCOORD3; // colour, light that runs
                nointerpolation float2 more : TEXCOORD4; // 1: the ring, chance
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 Y = normalize(_Up.xyz), X = normalize(_Side.xyz - Y * dot(Y, _Side.xyz)), Z = cross(X, Y);
                int i = (int)(v.pos.x + 0.5), k = (int)(v.pos.y + 0.5);
                bool ring = v.pos.z > 0.5;
                float many = ceil(_At.w - 0.02), R = _Size.y, H = _Up.w;
                // the first blade stands where it wears
                float turn = 6.2831853 * _Look.z;
                float3 p;
                if (ring)
                {
                    float a = turn + 6.2831853 * (i + (k & 1)) / FLATS;
                    float3 out_ = X * cos(a) + Z * sin(a);
                    // a narrow flat ring: it is the blades that are counted
                    p = _At.xyz + out_ * R * (k < 2 ? 0.90 : 1.16) * lerp(0.6, 1, _Look.w);
                    o.own = float4(_C0.rgb, 0);
                }
                else
                {
                    float a = turn + 6.2831853 * i / many;
                    float3 out_ = X * cos(a) + Z * sin(a), along = -X * sin(a) + Z * cos(a);
                    // a blade leans round the ring, like that of a turbine
                    float3 d = normalize(along * 0.80 + out_ * 0.60);
                    // one that is only just needed still grows
                    float grown = saturate(_At.w - i) * _Look.w;
                    bool broken = (i == 0 && _Look.y > 0.5) || (i == 2 && _Look.y > 1.5);
                    float high = H * grown * (broken ? 0.46 + 0.1 * (i & 1) : 1), flare = (_Size.x - R) * (broken ? 0.9 : 1);
                    float side = (k & 1) != 0 ? 1 : -1;
                    float up = k < 2 ? 0 : k < 4 ? 0.62 : 1, half_ = R * (k < 2 ? 0.25 : k < 4 ? 0.38 : 0) * (_Size.z > 0 ? _Size.z : 1);
                    // broken off aslant
                    if (broken && k == 4) half_ = -R * 0.12;
                    p = _At.xyz + out_ * (R + flare * up) + Y * high * up + d * side * half_ * step(0.001, grown);
                    float part = (i + 0.5) / many;
                    float3 c = part < _Rows.x ? _C0.rgb : part < _Rows.y ? _C1.rgb : _C2.rgb;
                    // light runs round: one blade lights as the last goes out
                    float run = frac(PnRun(0.22) + _Side.w * 0.29 - i / many);
                    float lit = smoothstep(0, 1.3 / many, run) * (1 - smoothstep(1.3 / many, 2.6 / many, run));
                    o.own = float4(c, lit * (broken ? 0 : 1));
                }

                o.at = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.at);
                o.corner = v.corner.xyz;
                o.turns = v.turns.xyz;
                o.more = float2(ring, PnHash(float2(i + 1, _Side.w + 2)));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                bool ring = i.more.x > 0.5;
                float tone = WhyFacetTone(n, i.at, eye, i.more.y, 0.4);
                float edge = WhyFacetEdge(i.corner, i.turns, 1.25, 0.10);
                float3 c = WhyFacetLight(i.own.rgb, ring ? 0.42 + 0.50 * tone : 0.55 + 0.75 * tone, edge * (ring ? 0.8 : 1.0), i.own.w * 0.9);
                return half4(c * _Look.x * _PnShow.x, 1);
            }
            ENDHLSL
        }
    }
}
