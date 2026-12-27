// The limbs of the roots, in the manner of the Tree's (ChWood): straight pieces with flat faces, every long face of one tier, the tiers side by side as
// strands that wind slowly; lit from one side, darker toward the tips, so that the figures stand out before them.
Shader "Why/LwRootLimb"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwRootLimb"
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

            float4 _LwLimb[32];     // of each limb: how lit it is, its light, how much of it is gone
            float4 _LwLimbTo[32];   // of a side limb: where its figure's middle stands now
            float4 _LwLimbAt[32];   // and where it is in the roots' own places, with how large the figure is
            float4 _LwGlint;        // where a light on its way is (in the roots' axes), how far it reaches
            float _LwWide;          // the limbs' breadth

            struct Attributes
            {
                float3 pos : POSITION;      // the middle of the limb
                float3 off : NORMAL;        // from there to the corner
                float4 info : TEXCOORD0;    // limb, tier, how far down the root (0 to 1), chance
                float4 bary : TEXCOORD1;
                float4 turns : TEXCOORD2;   // which sides are where the form turns; how much this corner goes where the figure goes
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float4 bary : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 face : TEXCOORD3;    // tier, chance, how lit, light
                float2 down : TEXCOORD4;                    // how far down, how much of it is there
                float3 own : TEXCOORD5;                     // its place in the roots' axes
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int l = (int)(v.info.x + 0.5);
                // a side limb ends in its figure wherever the shape of the screen or a near look has taken that
                float3 p = lerp(LwPlace(v.pos), _LwLimbTo[l].xyz + (v.pos - _LwLimbAt[l].xyz) * _LwLimbAt[l].w, v.turns.w) + v.off * _LwWide;
                o.at = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.at);
                o.bary = v.bary;
                o.turns = v.turns.xyz;
                o.face = float4(v.info.y, v.info.w, _LwLimb[l].x, _LwLimb[l].y);
                o.down = float2(v.info.z, LwShown(v.pos) * (1.0 - _LwLimb[l].z));
                o.own = p;
                if (o.down.y <= 0.004) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = LwNormal(i.at);
                float tone = 0.10 + LwTone(n, i.face.y, 0.3) * (0.55 + 0.9 * i.face.y);
                float edge = WhyFacetEdge(i.bary.xyz, i.turns, 0.85, i.bary.w);
                float shade = lerp(0.92, 0.30, saturate(i.down.x));
                float glint = exp(-dot(i.own - _LwGlint.xyz, i.own - _LwGlint.xyz) / max(_LwGlint.w * _LwGlint.w, 1e-6));
                float lit = i.face.z + 2.2 * glint;
                float3 tier = LW_HUE[(int)(i.face.x + 0.5)];
                float3 c = WhyFacetLight(tier, tone * 0.85, edge * 0.55, lit * 0.6) * shade * i.face.w * (1.0 + 0.9 * min(lit, 1.5));
                return half4(c, i.down.y);
            }
            ENDHLSL
        }
    }
}
