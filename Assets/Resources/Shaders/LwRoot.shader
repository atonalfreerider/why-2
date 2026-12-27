// The figures of the roots: plates with real thickness and bevelled edges, each one law, in the colour of its tier; the stones, floors and bars of the
// figures; the Big Bang, the cone of loose planks and the dashes of the other universes. Each piece moves as a whole: where it is, how it is turned and
// how bright it is stands in _LwParts, written every frame from what the figure's law says (RootsMotion).
Shader "Why/LwRoot"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-39" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwRoot"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "LwRoot.hlsl"

            Texture2D<float4> _LwParts;     // a column for each piece: offset and size; turn; middle and light; lit, shown, place of a running light;
                                            // how far its figure has gone to a near look's place, and how large it is there

            struct Attributes
            {
                float3 pos : POSITION;
                float4 info : TEXCOORD0;    // piece, hue, place along a bar, chance
                float4 bary : TEXCOORD1;    // barycentric, the light of the sides that only divide
                float4 turns : TEXCOORD2;   // which sides are where the form turns
                float3 home : TEXCOORD3;    // the middle of its figure
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float4 bary : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 face : TEXCOORD3;    // hue, chance, light, how much of it is there
                float3 runs : TEXCOORD4;                    // place along a bar, place of the light on it, how lit it is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Turn(float4 q, float3 v) { return v + 2.0 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int i = (int)(v.info.x + 0.5);
                float4 move = _LwParts.Load(int3(i, 0, 0)), turn = _LwParts.Load(int3(i, 1, 0)), middle = _LwParts.Load(int3(i, 2, 0)), more = _LwParts.Load(int3(i, 3, 0)), go = _LwParts.Load(int3(i, 4, 0));
                float3 q = Turn(turn, v.pos - middle.xyz) * move.w + middle.xyz + move.xyz;
                // the figure leans toward the eye
                float3 r = q - v.home;
                float c = cos(more.w), s = sin(more.w);
                float3 p = LwPlace(v.home) + go.xyz + float3(r.x, c * r.y + s * r.z, c * r.z - s * r.y) * go.w;
                o.at = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.at);
                o.bary = v.bary;
                o.turns = v.turns.xyz;
                o.face = float4(v.info.y, v.info.w, middle.w, more.y * LwShown(q));
                o.runs = float3(v.info.z, more.z, more.x);
                if (o.face.w <= 0.004) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int hue = (int)(i.face.x + 0.5);
                float3 n = LwNormal(i.at);
                float own = i.face.y, lit = i.runs.z, light = i.face.z;
                float tone = 0.14 + LwTone(n, own, 0.25) * 0.95 + 0.10 * own;
                float edge = WhyFacetEdge(i.bary.xyz, i.turns, 1.0, i.bary.w);
                // a light that runs down a bar
                if (i.runs.y >= 0) lit += exp(-pow((i.runs.x - i.runs.y) * 4.0, 2.0)) * 1.4;
                float3 tier = LW_HUE[hue];
                float3 c = WhyFacetLight(tier, tone, edge * (hue == 4 ? 0.25 : 1.0), lit * 0.75);
                if (hue == 5) c += 0.20 * tone;
                c *= light * _LwFade.w;
                return half4(c, i.face.w);
            }
            ENDHLSL
        }
    }
}
