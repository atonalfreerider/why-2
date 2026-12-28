// The jets of "Narrow places" (NarrowLayer.cs): through each throat a stream of light plates from outside to the mind, in a flat arc over the
// ground. The narrower the throat, the faster and brighter they run; the wider, the broader and duller, and through a throat that stands wide open
// no jet runs any more. Theirs (held by others) come through dim and bend away outside the head. How far each stream has run comes from the layer,
// which knows when a plate arrives.
Shader "Why/LfNarrowJet"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LfNarrowJet"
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
            #include "WhyCommon.hlsl"
            #include "WhyFacet.hlsl"
            #include "LfNarrow.hlsl"

            struct Attributes
            {
                float3 pos : POSITION;      // of a plate: x across, y up, z along
                float4 about : TEXCOORD0;   // place, which plate, plates of its stream, chance
                float3 bary : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 bary : TEXCOORD1;
                nointerpolation float4 face : TEXCOORD2;   // light of the whole, how narrow, 1 within reach, how far along
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // where the middle of a stream runs (NarrowShape.Jet)
            float3 Path(float s, float a, bool reach)
            {
                if (s < 0.42)
                {
                    float q = s / 0.42;
                    return LfPolar(lerp(40.0, _NwRing.w, q), a, reach ? lerp(-5.5, -7.4, q) : lerp(-6.5, -7.8, q));
                }

                float u = (s - 0.42) / 0.58;
                if (reach)
                {
                    float3 p0 = LfPolar(_NwRing.w, a, -7.4), p1 = LfPolar(9.5, a, -2.5);
                    return lerp(lerp(p0, p1, u), p1 * (1.0 - u), u);
                }

                float v = 1.0 - u, way = sin(a) < 0 ? -1.0 : 1.0;
                // theirs turns close inside the ring and goes out over it again, to somebody else
                float3 b0 = LfPolar(_NwRing.w, a, -7.8), b1 = LfPolar(10.5, a, -5.5), b2 = LfPolar(15.0, a - way * 0.8, 0.0), b3 = LfPolar(35.0, a - way * 1.1, 2.0);
                return v * v * v * b0 + 3.0 * v * v * u * b1 + 3.0 * v * u * u * b2 + u * u * u * b3;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int p = clamp((int)(v.about.x + 0.5), 0, LF_PLACES - 1);
                float4 place = _NwPlace[p], now = _NwNow[p];
                bool reach = place.w > 0.5;
                float narrow = now.y, open = place.z;
                // a stream that stands wide open is no jet
                float runs = smoothstep(0.04, 0.30, narrow) * smoothstep(0.55, 1.0, _NwThere);
                if (runs <= 0.0) return o;
                float s = frac(now.w + (v.about.y + 0.35 * v.about.w) / v.about.z);
                float3 at = Path(s, place.x, reach), ahead = Path(min(s + 0.012, 1.0), place.x, reach) - Path(max(s - 0.012, 0.0), place.x, reach);
                float3 along = normalize(ahead + 1e-5), across = normalize(cross(float3(0, 1, 0), along) + 1e-5), up = cross(along, across);

                // the same amount through a wider hole takes more room
                float radius = length(at.xz);
                float t = saturate((_NwRing.z - radius) / (_NwRing.z - _NwRing.w));
                float2 chance = float2(LfChance(v.about.y * 7.0 + v.about.x * 3.0 + v.about.w), LfChance(v.about.y * 13.0 + v.about.w * 5.0)) * 2.0 - 1.0;
                float outside = lerp(0.6 + 3.2 * open, max(sin(LfWall(t, place.y)) * radius * 0.45, 0.25), smoothstep(30.0, 23.0, radius));
                float spread = s < 0.42 ? outside : lerp(max(sin(place.y) * _NwRing.w * 0.35, 0.2), 0.25, saturate((s - 0.42) / 0.45));
                at += across * chance.x * spread + up * chance.y * min(spread, 2.2) * 0.45;

                // small and faint far out, full where it is squeezed through the throat
                float near = smoothstep(0.02, 0.45, s);
                float there = smoothstep(0.0, 0.12, s) * (1.0 - smoothstep(0.94, 1.0, s)) * lerp(0.55, 1.0, near);
                float length_ = (0.75 + 0.75 * narrow) * (reach ? 1.0 : 0.7), width = (0.85 + 0.9 * open) * (reach ? 1.0 : 0.72);
                float3 w = at + (across * v.pos.x * width + up * v.pos.y * width + along * v.pos.z * length_) * there * runs;
                o.at = TransformObjectToWorld(w);
                o.positionCS = TransformWorldToHClip(o.at);
                o.bary = v.bary;
                float above = LfAbove(TransformWorldToHClip(TransformObjectToWorld(at)));
                if (above <= 0.02) o.positionCS = float4(0, 0, -10, 1);
                o.face = float4(now.x * (1.0 + 0.6 * now.z) * lerp(0.45, 1.0, near) * above, narrow, reach ? 1 : 0, s);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = WhyFacetNormal(i.at, _WorldSpaceCameraPos);
                float tone = WhyFacetTone(n, i.at, _WorldSpaceCameraPos, 0.5, 0.0);
                float edge = WhyFacetEdge(i.bary, float3(1, 1, 1), 1.0, 0);
                float bright = lerp(0.30, 1.0, smoothstep(0.1, 0.85, i.face.y));
                float3 c = i.face.z > 0.5 ? LF_PALE * (0.34 + 0.75 * tone + 0.35 * edge) * bright * 1.25
                    // brighter once it has turned: what goes to somebody else is to be seen
                    : LF_STEEL * (0.34 + 0.65 * tone + 0.3 * edge) * bright * (1.0 + 1.3 * smoothstep(0.55, 0.72, i.face.w));
                return half4(c * i.face.x, 1);
            }
            ENDHLSL
        }
    }
}
