// Somebody, cut from facets (Docs/handoff/forms.md): a closed body of flat faces, dark, each in the one colour of its tier (matter in legs and
// feet, life in the trunk, mind in head, arms and hands), with light on the edges where the form turns. The head is dark glass, so that the mind
// is seen in it. Light runs from facet to facet down the arms where something stays. Who only could be there stands with the facets apart.
// Toward what may come some facets stand off the closed body and breathe: what has happened is solid, what may come is loose.
// The places of all poses lie in one table; a corner knows the three points of its facet and those across its sides.
Shader "Why/PnBody"
{
    Properties
    {
        _Rows ("First row of four poses", Vector) = (0, 0, 0, 0)
        _Mix ("How much of each", Vector) = (1, 0, 0, 0)
        _Look ("Light, edge, radius of what stays, how much of it shines", Vector) = (1, 1, 0.098, 1)
        _Heart ("The heart, metres from the ground; 1: goes dark toward the ground, 2: a hand", Vector) = (0, 1.22, 0.06, 0)
        _Here ("How much is there, seed, how far the facets stand apart, breath", Vector) = (1, 0, 0, 0)
        _Src ("Blend", Float) = 1
        _Dst ("Blend", Float) = 0
        _Depth ("Writes depth", Float) = 1
        _Cull ("Cull", Float) = 2
        _Glass ("0 solid, 1 the near side of glass, 2 the far side", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_Depth]
            ZTest LEqual
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"
            #include "WhyFacet.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Rows, _Mix, _Look, _Heart, _Here;
                float _Src, _Dst, _Depth, _Cull, _Glass;
            CBUFFER_END

            TEXTURE2D_FLOAT(_PnShape); // every pose of every net: places in metres from the ground

            struct Attributes
            {
                float3 points : POSITION;  // the three points of the facet
                float4 about : TEXCOORD0;  // which of them this corner is; what the facet is; how far down from head to fingers (1: not); its number
                float3 across : TEXCOORD1; // the point across the side opposite each corner, -1: none
                float3 ridges : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 corner : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;
                nointerpolation float3 named : TEXCOORD4;
                nointerpolation float4 look : TEXCOORD3; // tier, chance, light that runs, how much of its light it keeps
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 Point(float i)
            {
                uint k = (uint)(i + 0.5);
                float3 p = 0;
                [unroll] for (int j = 0; j < 4; j++)
                {
                    if (_Mix[j] > 0.001) p += _Mix[j] * LOAD_TEXTURE2D_LOD(_PnShape, int2(k & 511, (int)(_Rows[j] + 0.5) + (k >> 9)), 0).xyz;
                }

                // breathing: the breast comes out a little
                float3 d = p - _Heart.xyz;
                p.xz += float2(d.x, d.z) / max(length(d.xz), 0.03) * _Here.w * exp(-dot(d, d) * 24);
                return p;
            }

            // whether the form turns at the side from a to b: it is the outline there, or a fold to the facet that goes on to the point across
            float Turns(float across, float3 a, float3 b, float3 n, float front, float3 eye)
            {
                if (across < -0.5) return 1;
                float3 m = normalize(cross(a - b, Point(across) - b) + 1e-9);
                return (front > 0) != (dot(m, eye - b) > 0) ? 1 : 0.34 * smoothstep(0.72, 0.30, dot(n, m));
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p[3] = { Point(v.points.x), Point(v.points.y), Point(v.points.z) };
                int k = (int)(v.about.x + 0.5), what = (int)(v.about.y + 0.5);
                float3 middle = (p[0] + p[1] + p[2]) / 3;
                float3 n = normalize(cross(p[1] - p[0], p[2] - p[0]) + 1e-9);
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float front = dot(n, eye - middle);

                // where the form turns: at the outline, at a fold, and on the ridges that are named
                float3 turns = max(v.ridges, float3(Turns(v.across.x, p[1], p[2], n, front, eye), Turns(v.across.y, p[2], p[0], n, front, eye), Turns(v.across.z, p[0], p[1], n, front, eye)));

                float chance = PnHash(float2(v.about.w, _Here.y * 7.31 + 0.5)), chance2 = PnHash(float2(_Here.y * 3.7 + 0.5, v.about.w));
                // who comes or goes: the facets one after another; who only could be there: all of them apart
                float there = saturate(_Here.x * 1.45 - chance * 0.45), apart = _Here.z, light = 1;
                bool hand = _Heart.w > 1.5;
                if (hand)
                {
                    // one's own arm comes apart toward the elbow: its facets drift off, ever smaller, and are gone
                    float gives = smoothstep(0.62, 0.22, v.about.z - 0.16 * chance);
                    apart = max(apart, 0.6 * gives);
                    there *= 1 - smoothstep(0.45, 1.0, gives);
                }

                if (!hand) light *= 1 - 1.4 * saturate(_Here.z);      // who only could be there is fainter than who is
                float gone = 1 - smoothstep(0, 1, there), loose = max(apart, gone);
                float3 c = (k == 0 ? p[0] : k == 1 ? p[1] : p[2]) - middle;
                c *= (1 - 0.42 * apart) * smoothstep(0, 0.7, there);
                if (loose > 0.001)
                {
                    // tilted, each its own way
                    float3 axis = normalize(float3(chance, chance2, frac(chance * 7 + chance2 * 3)) - 0.5);
                    float turn = (chance2 - 0.5) * (0.55 * apart + 1.5 * gone), cs = cos(turn), sn = sin(turn);
                    c = c * cs + cross(axis, c) * sn + axis * dot(axis, c) * (1 - cs);
                }

                // a plate that stands off the body by 1 to 4 cm, tilted a little, and breathes: in and out in some five seconds
                bool stands = (what & 8) != 0;
                float off = 0;
                if (stands)
                {
                    float3 axis = normalize(cross(n, float3(chance - 0.5, chance2 - 0.5, chance * chance2 - 0.25)) + 1e-5);
                    // the head's are small and near: they are the brow still
                    bool head = (what & 3) == 2 && v.about.z < 0.01;
                    float turn = (chance2 < 0.5 ? -1 : 1) * (0.45 + 0.35 * chance2) * (head ? 0.25 : 1) + 0.10 * sin(6.2831853 * (PnRun(0.13) + chance)), cs = cos(turn), sn = sin(turn);
                    c = c * cs + cross(axis, c) * sn + axis * dot(axis, c) * (1 - cs);
                    c *= head ? 0.66 : 0.82;
                    float near = hand ? 0.5 : 1;      // one's own arm is near the eye
                    off = head ? 0.010 + 0.003 * sin(6.2831853 * (PnRun(0.19) + chance2)) : 0.022 + 0.012 * chance + 0.006 * sin(6.2831853 * (PnRun(0.19) + chance2));
                    off *= near;
                    // on somebody who lies the plates lie flat: tilted they stood up from the chest like spikes
                    float lies = hand ? 0 : smoothstep(0.50, 0.30, middle.y);
                    if (lies > 0)
                    {
                        float3 flat_ = (k == 0 ? p[0] : k == 1 ? p[1] : p[2]) - middle;
                        c = lerp(c, flat_ * 0.90, lies);
                        off = lerp(off, 0.008, lies);
                    }
                    turns = max(turns * 0.3, 0.55);
                }

                float3 at = middle + c + n * (off + 0.020 * apart * (0.4 + chance) + 0.060 * gone);
                o.at = TransformObjectToWorld(at);
                o.positionCS = TransformWorldToHClip(o.at);
                o.corner = float3(k == 0, k == 1, k == 2);
                o.turns = max(turns, 0.22 * apart);

                // what stays: light runs down from the head into the fingers, one facet as the last goes out
                float lit = 0;
                if (v.about.z < 0.999 && !hand && _Look.z > 0.001 && (what & 4) == 0)
                {
                    float run = PnRun(0.30) * 1.5 - 0.2 - v.about.z;
                    lit = _Look.w * exp(-run * run * 110) * 1.3;
                }

                if (hand)
                {
                    // and in one's own hand it lights the facets that it reaches
                    float d = length(middle - float3(0, 0.004, 0)) / (0.030 + 0.55 * _Look.z);
                    lit = _Look.w * exp(-d * d) * 0.9;
                }

                if (abs(_Heart.w - 1) < 0.5) light *= lerp(0.20, 1, smoothstep(0.03, 0.75, middle.y));
                o.look = float4((what & 3) + (stands ? 8 : 0) + (what & 16), chance, lit, light);
                o.named = (what & 4) != 0 ? v.ridges : 0;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                int tier = (int)(i.look.x + 0.5);
                // a plate that stands off catches more light than the body it left, all round its edge
                float stands = (tier & 8) != 0, socket = (tier & 16) != 0;
                tier &= 7;
                float ground = tier == 3;
                float3 hue = tier == 0 ? PN_MATTER : tier == 1 ? PN_LIFE : tier == 2 ? PN_MIND : float3(0.30, 0.40, 0.62);
                float tone = WhyFacetTone(n, i.at, eye, i.look.y, 0.45);
                float show = _Look.x * _PnShow.x * i.look.w;
                if (_Glass > 1.5)
                {
                    float far = WhyFacetEdge(i.corner, i.turns, 1.1, 0.35);
                    return half4(hue * far * 0.16 * show, 0);
                }

                float edge = WhyFacetEdge(i.corner, i.turns, 1.35, 0.055) * _Look.y;
                if (_Glass > 0.5)
                {
                    // dark glass: about a third of what is behind shows
                    // and the lamp glances off the panes that face it, so that one sees glass before the stone
                    float glance = pow(saturate(dot(n, normalize(normalize(WHY_FACET_LAMP) + normalize(eye - i.at)))), 6);
                    float3 c = WhyFacetLight(hue, tone * 0.14, edge * 1.35, 0) + (hue + 0.25) * glance * 0.16;
                    // the brow, the nose and the jaw are drawn harder, or a face of glass has no front
                    c += (hue + 0.2) * WhyFacetEdge(i.corner, i.named, 2.1, 0) * 0.72 * _Look.y;
                    float there = saturate(_Here.x);
                    return half4(c * show, 0.66 * there);
                }

                // solid faces out of the dark, the turned-away side still there; light on the edges only where the form turns
                float3 c = WhyFacetLight(hue, ground > 0.5 ? 0.03 + tone * 0.14 : 0.11 + stands * 0.10 + tone * (0.62 + stands * 0.12), edge * (ground > 0.5 ? 0.6 : 0.72 + stands * 0.40), i.look.z * 1.6);
                // where a plate has come loose its place is in shadow
                if (socket) c *= 0.34;
                return half4(c * show, 1);
            }
            ENDHLSL
        }
    }
}
