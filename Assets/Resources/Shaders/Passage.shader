// The plates of a passage (Passage.cs): each flies from where it was in one picture to where it belongs in the next. Where it
// comes to rest it looks as NxPlate.shader draws a plate of the river, so that the one can take the other's place without a
// flicker. One mesh, one draw: the CPU says where every plate starts and ends once, and then only how far the passage is.
Shader "Why/Passage"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend Off
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyNext.hlsl"
            #include "WhyFacet.hlsl"

            float _PsT;     // seconds since the passage began
            float _PsLook;  // how far from the eye the place is that it looks at

            struct Attributes
            {
                float3 from : POSITION;     // the middle of the plate where it starts
                float3 up : NORMAL;         // how high up its plate (0 to 1), how bright its ends at the start and at the end
                float4 pale : COLOR;        // toned as a plate of the next year, at the start and at the end
                float4 a : TEXCOORD0;       // this corner from the middle at the start; seconds until it leaves
                float4 b : TEXCOORD1;       // the middle where it ends; seconds it flies
                float4 c : TEXCOORD2;       // this corner from the middle at the end; how far it rolls over on the way
                float4 d : TEXCOORD3;       // barycentric corner; phase of the light that runs
                float4 e : TEXCOORD4;       // lit sides; the facet's own chance
                float4 f : TEXCOORD5;       // bands at the start; how bright there
                float4 g : TEXCOORD6;       // bands at the end; how bright there
                float4 h : TEXCOORD7;       // how far it bows aside on the way; how bright its edges
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float4 more : TEXCOORD3;   // light that runs, how bright, how bright its edges, its own chance
                float2 up : TEXCOORD4;      // how high up its plate, how pale
                nointerpolation float3 bands : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float3 PALE = float3(0.80, 0.86, 1);

            float Runs(float phase)
            {
                float d = frac(_NxShow.w * 1229.0 / 4096.0 - phase);
                return smoothstep(0.0, 0.11, d) * exp(-d * 7.0);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float u = saturate((_PsT - v.a.w) / max(0.01, v.b.w));
                float e = u * u * u * (u * (u * 6.0 - 15.0) + 10.0), fly = sin(3.14159265 * e);
                float3 corner = lerp(v.a.xyz, v.c.xyz, e);
                // on the way it rolls over once: a plate come loose, not a picture that slides
                float roll = v.c.w * fly, co = cos(roll), si = sin(roll);
                corner.xy = float2(corner.x * co - corner.y * si, corner.x * si + corner.y * co);
                float3 mid = lerp(v.from, v.b.xyz, e) + v.h.xyz * fly;
                // one that would pass close by the eye is small while it does: it would fill the screen as a long sliver
                float near = smoothstep(0.14, 0.42, -TransformWorldToView(TransformObjectToWorld(mid)).z / max(0.0001, _PsLook));
                float3 p = mid + corner * lerp(1.0, near, saturate(3.0 * fly));
                float3 world = TransformObjectToWorld(p), view = TransformWorldToView(world);
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(view.x, view.y, -view.z);
                o.corner = v.d.xyz;
                float ends = lerp(v.up.y, v.up.z, e);
                o.turns = v.e.xyz * v.h.w * (abs(v.e.xyz - 0.5) < 0.1 ? ends : 1.0);
                float bright = lerp(v.f.w, v.g.w, e) * lerp(1.0, NxUnder(NxUp(p)), e);
                o.more = float4(0.6 * Runs(v.d.w), bright, v.h.w, v.e.w);
                o.up = float2(v.up.x, lerp(v.pale.x, v.pale.y, e));
                // the cuts between the three colours slide across the plate from where they were to where they belong: never a blend
                o.bands = lerp(v.f.xyz, v.g.xyz, smoothstep(0.35, 0.85, e));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float tone = WhyFacetTone(n, i.at, float3(0, 0, 0), i.more.w, 0.75) + 0.10;
                float edge = WhyFacetEdge(i.corner, i.turns, 1.1, 0.03) * saturate(2.0 * i.more.z);
                float3 band = NxBand(i.bands, i.up.x);
                band = lerp(band, 0.72 * band + 0.14 * PALE, i.up.y);
                float3 colour = WhyFacetLight(band, tone + 0.08 * i.up.y, edge, i.more.x);
                return half4(colour * i.more.y, 1);
            }
            ENDHLSL
        }
    }
}
