// The land a firm is at home in, under the Tree (ChainLandLayer.cs): the lands of "Where" as cut pieces of dark stone on a slab that leans toward the
// viewer, the one that is told of in steel. And the root that goes down to it (CH_LINK): a chain of narrow steel plates, like the hand a state lays
// round a neck (ChCut.shader), with one light that runs down it in steps.
Shader "Why/ChLand"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+19" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChLand"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ CH_LINK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFacet.hlsl"
            #include "WhyChain.hlsl"

            #define CH_TILES 32
            #define CH_ROOTS 12

            float4 _Tile[CH_TILES];                 // where a tile's middle lies on the map, how large it is against 2025, how much it is lit (0 to 1)
            float4 _Plate;                          // the slab under them all: its middle and half its size, map units
            float4 _O, _R, _N, _U;                  // the map in chain space: its middle; one map unit east, north, up out of the stone
            float4 _Stone;                          // how thick a land is and the slab (map units), how much is there (0 to 1); the last: how high the lit
                                                    // land stands, against the others (stone), how many plates (chain)
            float4 _Glow;                           // the light round the lit land: its middle and breadth on the map, strength (0 to 1)
            float _Broad;                           // how bright the lit land itself is: a broad one less

            float4 _P0[CH_ROOTS], _P1[CH_ROOTS], _P2[CH_ROOTS], _P3[CH_ROOTS];   // a root's way: from the crown to the land
            float4 _Look[CH_ROOTS];                 // how far it has grown (0 to 1), light, half the gap at the ground line (heights of the screen; 0: whole), the ground's height

            struct Attributes
            {
                float3 at : POSITION;       // stone: x, y in the tile (map units at 2025's size), 1 top 0 bottom. Chain: which plate
                float4 of : TEXCOORD0;      // stone: tile (-1: the slab), 0 top 1 wall, chance. Chain: which root, corner (-1, 1) along, across, through
                float3 corner : TEXCOORD1;  // stone: barycentric place
                float3 turns : TEXCOORD2;   // stone: which sides are outline
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 place : TEXCOORD0;
                float4 is : TEXCOORD1;      // stone: lit, chance, slab, wall. Chain: light
                float3 corner : TEXCOORD2;
                float3 turns : TEXCOORD3;
                float2 map : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // how high a place is seen, in heights of the screen from its middle
            float Seen(float3 p)
            {
                float3 v = TransformWorldToView(TransformObjectToWorld(p));
                return 0.5 * abs(UNITY_MATRIX_P._m11) * v.y / max(-v.z, 1e-4);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
            #if defined(CH_LINK)
                int r = (int)(v.of.x + 0.5);
                float4 look = _Look[r];
                float count = _Stone.w, s = (v.at.x + 0.5) / count;
                if (look.x <= 0 || s > look.x) return o;
                float3 a = _P0[r].xyz, b = _P1[r].xyz, c = _P2[r].xyz, d = _P3[r].xyz;
                float u = 1 - s;
                float3 p = u * u * u * a + 3 * u * u * s * b + 3 * u * s * s * c + s * s * s * d;
                float3 way = 3 * u * u * (b - a) + 6 * u * s * (c - b) + 3 * s * s * (d - c);
                float len = length(way);
                if (len < 1e-5) return o;
                float3 along = way / len;
                // where it breaks: at the ground line as one sees it, though the chain hangs behind it
                float over = look.z > 0 ? Seen(p) - Seen(float3(p.x, look.w, 0)) : 1;
                if (look.z > 0 && abs(over) < look.z) return o;
                float px;
                ChainClip(p, px);
                float one = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080) / max(px, 1e-3);
                float3 view = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - p);
                float3 side = cross(along, view);
                side = side / max(length(side), 1e-4);
                float3 face = cross(side, along);
                // each plate is turned a little against the one before, as the links of a chain are
                float turn = fmod(v.at.x, 2) < 1 ? 0.55 : -0.55, sn, cs;
                sincos(turn, sn, cs);
                float3 broad = side * cs + face * sn, deep = face * cs - side * sn;
                float halfLong = 0.38 * len / count, halfBroad = 3.6 * one, halfDeep = 1.5 * one;
                p += along * halfLong * v.of.y + broad * halfBroad * v.of.z + deep * halfDeep * v.of.w;
                o.place = p;
                o.positionCS = ChainClip(p, px);
                // one light that runs down from the crown to the land, a plate after the other
                float at = frac(_ChShow.w * 0.16), near = exp(-pow((s - at) * 14, 2));
                float light = look.y * (1 + 1.1 * near) * (over < 0 ? 0.34 : 1);
                o.is = float4(light * _Stone.z, 0, 0, 0);
            #else
                int t = (int)round(v.of.x);
                float2 map;
                float h, lit = 0, slab = t < 0 ? 1 : 0;
                if (t < 0)
                {
                    map = _Plate.xy + v.at.xy * _Plate.zw;
                    h = (v.at.z - 1) * _Stone.y;
                }
                else
                {
                    float4 tile = _Tile[t];
                    map = tile.xy + v.at.xy * tile.z;
                    lit = tile.w;
                    // the one that is told of stands high out of the stone
                    h = v.at.z * _Stone.x * (1 + (_Stone.w - 1) * lit);
                }

                float3 p = _O.xyz + _R.xyz * map.x + _N.xyz * map.y + _U.xyz * h;
                // it comes up from below, and sinks again
                p.y -= (1 - _Stone.z) * (1 - _Stone.z) * 0.9;
                o.place = p;
                float px2;
                o.positionCS = ChainClip(p, px2);
                o.is = float4(lit, v.of.z, slab, v.of.y);
                o.map = map;
                o.corner = v.corner;
                o.turns = v.turns;
            #endif
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 at = TransformObjectToWorld(i.place), eye = _WorldSpaceCameraPos, n = WhyFacetNormal(at, eye);
            #if defined(CH_LINK)
                float tone = WhyFacetTone(n, at, eye, 0.5, 0), gleam = pow(saturate(dot(reflect(normalize(at - eye), n), normalize(WHY_FACET_LAMP))), 12);
                float3 c = CH_STEEL * (0.30 + 0.70 * tone) + float3(0.85, 0.92, 1) * 0.5 * gleam;
                return half4(c * i.is.x * saturate(_ChShow.x * 4), 1);
            #else
                float tone = WhyFacetTone(n, at, eye, i.is.y, 0.55);
                float edge = WhyFacetEdge(i.corner, i.turns, 1.2, 0.0);
                float lit = i.is.x, slab = i.is.z, wall = i.is.w;
                float3 stone = float3(0.020, 0.025, 0.037) * (0.55 + 1.3 * tone) + edge * float3(0.085, 0.105, 0.145);
                if (slab > 0.5)
                {
                    float2 away = (i.map - _Glow.xy) / max(_Glow.z, 0.01);
                    stone = float3(0.007, 0.0095, 0.016) * (0.6 + 1.2 * tone) + edge * float3(0.05, 0.065, 0.095) + (1 - wall) * CH_STEEL * 0.20 * _Glow.w * exp(-dot(away, away));
                }
                float3 steel = CH_STEEL * (0.55 + 0.70 * tone) * (1 - 0.55 * wall) * _Broad + edge * float3(0.80, 0.87, 1.0) * 0.7;
                float3 c = lerp(stone, steel, lit);
                return half4(c * _Stone.z * saturate(_ChShow.x * 4), 1);
            #endif
            }
            ENDHLSL
        }
    }
}
