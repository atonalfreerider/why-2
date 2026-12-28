// A land coming apart: its ground as it stood, in grains that go down together by the piece, one piece after another, into the sea
// (FrontierBreakLayer).
Shader "Why/FrBreak"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-195" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FrBreak"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            float4 _FrOld[4];             // centre x, centre z, growth against 2025, tile
            float _FrSince;               // seconds

            struct Attributes { float3 pos : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 posCS : SV_POSITION; float4 c : TEXCOORD0; float2 e : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int id = (int)round(v.pos.y), slot = (int)round(v.pos.z), tile = (int)round(_FrOld[slot].w);
                float4 q = _FrTile[tile];
                float2 r = float2(FrHash(id, slot, 501u), FrHash(id, slot, 502u));
                float2 t = FrTexel(tile, (int)(r.x * _FrLaw.y), (int)(r.y * _FrLaw.y));
                o.posCS = float4(2, 2, 2, 1);
                if (t.y <= 0) return o;

                // the piece of ground it belongs to: the nearest of the middles strewn round about
                float g = _FrOld[slot].z, wide = 0.13;
                float2 u = (r * 2 - 1) * q.z, m = u * g, at = m / wide, mid = 0;
                int2 c = (int2)floor(at), own = c;
                float best = 9;
                for (int k = 0; k < 9; k++)
                {
                    int2 n = c + int2(k % 3u, k / 3u) - 1;
                    float2 s = n + 0.5 + 0.8 * (float2(FrHash(n.x, n.y, 503u), FrHash(n.x, n.y, 504u)) - 0.5);
                    float d = dot(s - at, s - at);
                    if (d < best)
                    {
                        best = d;
                        own = n;
                        mid = s * wide;
                    }
                }

                // the coasts go first, the heart of the land last
                float age = max(0, _FrSince - 0.05 - 0.6 * FrHash(own.x, own.y, 505u + slot) - 1.4 * saturate(t.y * g));
                float turn = 6.2832 * FrHash(own.x, own.y, 506u), lean = 1.5 * age * (0.4 + FrHash(own.x, own.y, 507u));
                float2 axis = float2(cos(turn), sin(turn)), off = m - mid;
                float y = FrHeight(FrGroundSteps((int)round(_FrZone[tile].x), t.x)), along = dot(off, float2(-axis.y, axis.x));
                float3 p = float3(_FrOld[slot].x + m.x, y, _FrOld[slot].y + m.y);
                p.y += along * sin(lean) - 0.85 * age * age;
                p.xz += float2(-axis.y, axis.x) * along * (cos(lean) - 1) + axis * 0.10 * age * age;

                float sea = FrHeight(_FrSea.x), over = p.y - sea;
                float3 ws = TransformObjectToWorld(p);
                // so large that together they cover the ground; of a small land's, which cannot be smaller than they are, only as many as it takes
                float px = FrPixel(p), apart = 2 * q.z * g / (px * 205), least = 1.05 * FrDots(), size = clamp(0.5 * apart, least, 4 * FrDots()) * px;
                if (FrHash(id, slot, 509u) * 4 * least * least > apart * apart) return o;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float2 e = v.pos.x < 0.5 ? float2(-1.73, -1) : v.pos.x < 1.5 ? float2(1.73, -1) : float2(0, 2);
                ws += (right * e.x + up * e.y) * size;
                o.posCS = TransformWorldToHClip(ws);
                o.e = e;
                int zone = (int)round(_FrZone[tile].x);
                float3 light = FrLit(zone, FrGroundSteps(zone, t.x)) * (0.16 + 0.55 * FrHash(id, slot, 508u));
                // where it meets the water it shines for a moment
                light = lerp(light, float3(0.26, 0.38, 0.60), 0.8 * exp(-abs(over) * 34) * smoothstep(0, 0.12, age));
                o.c = float4(light, saturate(1 + over / 0.10) * (age > 0 ? 1 : 0) * _FrShow.x);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a = i.c.a * saturate(2 - 2 * dot(i.e, i.e));
                clip(a - 0.03);
                return float4(i.c.rgb, a);
            }
            ENDHLSL
        }
    }
}
