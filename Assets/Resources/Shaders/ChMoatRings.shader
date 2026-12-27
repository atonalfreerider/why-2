// The rings of a moat: flat panels laid round a middle, one ring for each year a rival would need. Each panel is one colour, what that ring
// is made of, with light on its edges. MoatRings.cs says where each ring lies.
Shader "Why/ChMoatRings"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+7" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatRings"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyMoat.hlsl"

            TEXTURE2D_FLOAT(_MoRings);  // for each ring a column, as MoatRings.Add writes it
            float _MoPanels;

            struct Attributes
            {
                float4 at : POSITION;   // which ring, which panel, which face, which corner (1: further along; 2: further out or up)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 on : TEXCOORD0;                      // along the panel, across it
                float3 place : TEXCOORD1;
                nointerpolation float3 normal : TEXCOORD2;
                nointerpolation float4 is_ : TEXCOORD3;     // its ink, its light, the light that counts it, its own chance
                nointerpolation float face : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 Of(int ring, int row) { return LOAD_TEXTURE2D_LOD(_MoRings, int2(ring, row), 0); }

            float Turned(float d) { return d - 6.2831853 * round(d / 6.2831853); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int ring = (int)(v.at.x + 0.5), face = (int)(v.at.z + 0.5), corner = (int)(v.at.w + 0.5);
                float p = v.at.y, m = _MoPanels;
                float4 a = Of(ring, 0), b = Of(ring, 1), c = Of(ring, 2), d = Of(ring, 3), e = Of(ring, 4);
                if (c.x <= 0) return o;
                float each = 6.2831853 / m, mid = (p + 0.5 + e.x) * each, own = ChHash(float2(p + 0.5, e.y * 31 + 1));
                bool laid = d.z >= 0;
                // half a year: every other panel
                if (c.y > 0.5 && frac(p * 0.5) > 0.25) return o;
                // what wears it has taken a part of the outermost ring
                float off = abs(Turned(mid - c.w)), gone = c.z * 3.14159265;
                if (c.z > 0 && off < gone && !(off > gone * 0.6 && own > 0.8)) return o;
                // a ring that is being laid comes round from the far side both ways
                if (laid && abs(Turned(mid - 1.5707963)) > 3.14159265 * d.z) return o;
                float broad = b.x * (laid ? 0.6 : 1), thick = b.y, r0 = a.w, r1 = r0 + broad;
                float u = corner & 1, w = corner >> 1;
                // the ends are a little apart
                float gap = 0.055 * each, turn = mid + (u - 0.5) * (each - 2 * gap), radius, high;
                float3 n = 0;
                float2 way, outward = float2(cos(mid), sin(mid));
                if (face == 0) { radius = lerp(r0, r1, w); high = 0.5; n = float3(0, 1, 0); }
                else if (face == 1 || face == 2) { radius = face == 1 ? r1 : r0; high = w - 0.5; n = float3(outward.x, 0, outward.y) * (face == 1 ? 1 : -1); }
                else
                {
                    turn = mid + (face == 3 ? -0.5 : 0.5) * (each - 2 * gap);
                    radius = lerp(r0, r1, u);
                    high = w - 0.5;
                    n = float3(-sin(turn), 0, cos(turn)) * (face == 3 ? -1 : 1);
                }
                way = float2(cos(turn), sin(turn));
                float3 at = a.xyz + float3(way.x * radius, way.y * radius * b.z + high * thick, way.y * radius);
                // next to where it is worn the panels hang loose
                if (c.z > 0 && d.w > 0.5 && off < gone + 1.6 * each)
                {
                    float sag = 1 - saturate((off - gone) / (1.6 * each));
                    at.y -= sag * (1.6 * thick + (radius - r0) * (0.6 + 0.8 * own));
                }
                // it comes: up from a little under its place, and whole only when there
                float come = c.x * c.x * (3 - 2 * c.x);
                float3 middle = a.xyz + float3(outward.x, outward.y * b.z, outward.y) * (r0 + 0.5 * broad);
                at = lerp(middle, at, come);
                if (laid) at.y += 2 * thick;
                n.y -= b.z * n.z;
                o.place = at;
                o.normal = normalize(n + float3(0, 0, face == 0 ? -b.z : 0));
                float px;
                o.positionCS = ChainClip(at, px);
                o.on = float2(u, w);
                o.face = face;
                o.is_ = float4(b.w, d.x * (laid ? 0.45 : 1) * ChHaze(o.positionCS.w), d.y, own);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                n *= dot(n, eye) < 0 ? -1 : 1;
                float3 ink = MoInk((int)(i.is_.x + 0.5));
                float light = i.is_.y, lit = i.is_.z, own = i.is_.w, key = saturate(dot(n, CH_LAMP));
                // one tone for a face: the top open to the sky, the walls darker
                float tone = i.face < 0.5 ? 0.34 + 0.34 * own + 0.30 * key : i.face < 2.5 ? 0.20 + 0.14 * own + 0.22 * key : 0.12;
                // light on its edges, a pixel broad; where a panel has no room for them they give way to its face
                float2 slope = max(fwidth(i.on), 1e-5), from = min(i.on, 1 - i.on) / slope;
                float room = smoothstep(2.5, 6.0, 1 / max(slope.x, slope.y)), edge = i.face < 2.5 ? (1 - smoothstep(0.4, 1.6, min(from.x, from.y))) * room : 0;
                float3 c = ink * tone * light * 0.36 * (1 + 1.4 * lit) + (ink * 0.8 + 0.06) * edge * light * 0.30 * (i.face < 0.5 ? 1 : 0.5) * (1 + lit);
                return half4(ChInk(c) + 0.0016 * light, 1);
            }
            ENDHLSL
        }
    }
}
