// The moat of a person: a cup of overlapping scales round the wrist, right under the hand, the same sign the things of the Tree have round
// their neck. One row for each year that somebody new would need, all rows as high; the strongest protection is the rim. Where something wears
// it, the rim crumbles on one side. The mesh is a grid (up, round); the shape and every scale are worked out here.
// PN_WHEEL: what somebody owns, a mill wheel that the river turns; its cup lies round it in the water.
Shader "Why/PnCup"
{
    Properties
    {
        _At ("The foot, metres; rows", Vector) = (0, 0, 0, 3)
        _Up ("Which way it stands; how high a row is, metres", Vector) = (0, 1, 0, 0.0075)
        _Side ("Across the wrist; how much thinner it is the other way", Vector) = (1, 0, 0, 1)
        _Size ("Radius of the rim, of the foot, scales round, chance", Vector) = (0.046, 0.016, 13, 1)
        _Look ("Light, how many rows are worn away, on which side, how much of it is there", Vector) = (1, 0, 0, 1)
        _Rows ("Up to which row the lowest protection reaches, the middle one", Vector) = (0, 0, 0, 0)
        _C0 ("Colour of the rim's protection", Vector) = (0.2, 0.42, 1, 0)
        _C1 ("Colour of the middle one", Vector) = (0.2, 0.42, 1, 0)
        _C2 ("Colour of the lowest", Vector) = (0.2, 0.42, 1, 0)
        _Lies ("Colour of what lies in it", Vector) = (0.2, 0.42, 1, 0)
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
            #pragma multi_compile_local _ PN_WHEEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyPerson.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _At, _Up, _Side, _Size, _Look, _Rows, _C0, _C1, _C2, _Lies;
            CBUFFER_END

            #if defined(PN_WHEEL)
            // here _At is the hub and how much of what runs past it is held; _Size radius, height of the hub, turns in a second; _Look light, -, -, how much of it is there
            struct Attributes
            {
                float3 pos : POSITION; // metres from the hub, x along the axle
                float3 normal : NORMAL;
                float3 more : TEXCOORD0; // what it belongs to (0 rim, 1 board, 2 hub, 3 spoke), chance
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 rest : TEXCOORD2;
                nointerpolation float2 more : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float a = 6.2831853 * PnRun(_Size.z), c = cos(a), s = sin(a);
                // below the axle it runs with the water
                float3 q = float3(v.pos.x, v.pos.y * c - v.pos.z * s, v.pos.y * s + v.pos.z * c), n = float3(v.normal.x, v.normal.y * c - v.normal.z * s, v.normal.y * s + v.normal.z * c);
                o.at = _At.xyz + q;
                o.normal = n;
                o.rest = v.pos;
                o.more = v.more.xy;
                o.positionCS = TransformObjectToHClip(o.at);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normal), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.at), q = i.at - _At.xyz;
                if (dot(n, eye) < 0) n = -n;
                clip(_Look.w * 1.02 - 0.01 - PnHash3(floor(i.rest / 0.008)).x);
                float lamp = saturate(dot(n, normalize(float3(-0.32, 0.80, -0.50)))), rim = pow(1 - saturate(dot(n, eye)), 2.6), out_ = length(i.rest.yz) / _Size.x;
                float over = _At.y + q.y, line_ = max(0.0025, fwidth(over)), deep = over < 0 ? 0.42 * exp(over * 6) : 1, wet = exp(-(over * over) / (line_ * line_)) * 0.42;
                // made of specks as a body is; a board shines at its edges
                bool board = i.more.x > 0.5 && i.more.x < 1.5;
                float edge = board ? max(smoothstep(0.90, 1.0, out_), smoothstep(0.063, 0.073, abs(i.rest.x))) : 0, lit = pow(lamp, 1.2);
                float3 c = PN_MATTER * (0.014 + 0.075 * lit + 0.85 * rim * (0.35 + 0.8 * lit) + 0.17 * edge * (0.4 + lit)) * (0.7 + 0.6 * i.more.y);
                c += (PN_MATTER * 0.92 + 0.05) * PnSpecks(i.rest, 0.0066) * (0.10 + 0.62 * pow(lamp, 1.3) + 0.55 * rim + 0.30 * edge);
                // the hub lights the boards, and so does what they catch
                c += PN_MIND * 0.20 * exp(-out_ * out_ * 6) + PN_KEPT * 0.75 * _At.w * exp(-pow(distance(i.at.yz, float2(0.01, _At.z + 0.15)) / 0.055, 2));
                if (i.more.x > 1.5 && i.more.x < 2.5) c = PN_MIND * (0.35 + 0.75 * saturate(dot(n, eye))) + 0.06;
                c = c * deep + (PN_LIFE * 0.45 + PN_MIND * 0.55) * wet;
                return half4(c * _Look.x * _PnShow.x, 1);
            }
            #else
            struct Attributes
            {
                float3 pos : POSITION; // up (0 the foot, 1 the rim), round (0 to 1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 side : TEXCOORD2;
                float4 on : TEXCOORD3; // rows up, round, radius there, pixels of a row
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // it hugs the arm at its foot, swells like a calyx and still opens a little at the rim
            float Radius(float g) { return _Size.y + (_Size.x - _Size.y) * (0.62 * (1 - pow(max(0, 1 - g), 2.0)) + 0.38 * g); }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 Y = normalize(_Up.xyz), X = normalize(_Side.xyz - Y * dot(Y, _Side.xyz)), Z = cross(X, Y) * _Side.w;
                float g = v.pos.x, a = v.pos.y * 6.2831853, D = _At.w * _Up.w, r = Radius(g), slope = (Radius(min(1, g + 0.02)) - Radius(max(0, g - 0.02))) / (min(1, g + 0.02) - max(0, g - 0.02));
                float3 out_ = X * cos(a) + Z * sin(a), at = _At.xyz + Y * g * D + out_ * r * (1 + 0.025 * sin(a * 2 + _Size.w) + 0.012 * sin(a * 5 + _Size.w * 3));
                o.at = at;
                o.normal = normalize(out_ * D - Y * slope);
                o.side = -X * sin(a) + Z * cos(a);
                o.positionCS = TransformObjectToHClip(at);
                // what runs up the arm inside is drawn nearer to the eye than it is: the near wall must hide it
                float faces = dot(o.normal, normalize(TransformWorldToObject(_WorldSpaceCameraPos) - at));
                o.positionCS.z = PnNearer(o.positionCS, at, 0.10 * smoothstep(0, 0.25, faces));
                o.on = float4(g * _At.w, v.pos.y, r, PnPixels(o.positionCS) * _Up.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // which scale lies on top here: each one reaches with its tip over the row above
                float v = i.on.x, m = _Size.z, row = floor(v), f = v - row, seed = _Size.w;
                float low = i.on.y * m + 0.5 * fmod(row + 1, 2) + 0.13 * PnHash(float2(row - 1, seed)), here = i.on.y * m + 0.5 * fmod(row, 2) + 0.13 * PnHash(float2(row, seed));
                float xb = frac(low) * 2 - 1, xh = frac(here) * 2 - 1, tip = 0.50 * (1 - pow(abs(xb), 2.1));
                bool over = row >= 1 && f < tip;
                float x = over ? xb : xh, num = floor(over ? low : here), up = over ? 1 + f : f, edge = over ? tip - f : 1, shade = over ? 0 : f - tip;
                row = over ? row - 1 : row;
                num = fmod(num, m);

                // the rim runs along the tips of the last row; on the worn side whole scales are gone
                clip(_At.w - 0.46 * pow(abs(xh), 2.1) - v);
                float turned = frac((num + 0.5) / m - _Look.z + 0.5) - 0.5, bay = saturate(1 - turned * turned / 0.0225), gone = _Look.y * pow(bay, 0.6) * (0.65 + 0.7 * PnHash(float2(num, seed + 5)));
                clip(_At.w - gone - row - 0.35);
                clip(_Look.w * 1.02 - 0.01 - PnHash(float2(num + row * 17, seed + 9)));

                float3 n = normalize(i.normal), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.at);
                // from close by one sees the single scales, from far away still how many rows there are
                float fine = saturate((i.on.w - 4) / 6), rows = saturate((i.on.w - 1.5) / 1.5);
                float3 own = row < _Rows.x ? _C2.rgb : row < _Rows.y ? _C1.rgb : _C0.rgb, c;
                float each = 0.72 + 0.56 * PnHash(float2(num, row + seed + 4));
                if (dot(n, eye) < 0)
                {
                    // the far wall from inside: dark, lit by what lies in the cup
                    float depth = saturate(1 - (v / _At.w));
                    c = own * 0.04 + _Lies.rgb * (0.06 + 0.40 * depth) * (0.62 + 0.26 * fine * PnNoise(float2(num * 5 + x * 4, v * 7)));
                    return half4(c * _Look.x * _PnShow.x, 1);
                }

                float3 bent = normalize(n + i.side * x * 0.55 * fine + normalize(_Up.xyz) * (0.10 + 0.25 * saturate(up - 1)));
                float lamp = saturate(dot(bent, normalize(float3(-0.32, 0.80, -0.50)))), rim = pow(1 - saturate(dot(n, eye)), 3);
                // fibres run up a scale, each its own light, and no two of them end at the same height
                float fibre = floor((x + 1) * 5), grain = 0.52 + 0.62 * pow(PnHash(float2(fibre + 0.37 * num, row * 13 + seed)), 1.4) + 0.15 * PnNoise(float2(up * 9 + 3.1 * fibre, seed + row));
                float dark = over ? 1 : 1 - 0.72 * exp(-max(0, shade) / 0.20), lip = over ? 1 + 1.5 * exp(-edge / 0.07) : 1;
                float root = 0.30 + 0.70 * smoothstep(0.10, 1.10, up), mid = 1 + 0.35 * exp(-(x * x) / 0.0169);
                float far = lerp(0.34, 0.10 + 0.62 * smoothstep(0.15, 1.0, f), rows), near = max(0.12, grain) * each * dark * lip * mid * root;
                c = own * (0.05 + 0.92 * pow(lamp, 1.5) + 0.48 * rim) * lerp(far, near * 0.86, fine);
                // the edge of the youngest row is the only bright line of a cup
                float last = exp(-max(0, _At.w - 0.46 * pow(abs(xh), 2.1) - v) / 0.09);
                c += (own * 0.8 + 0.12) * last * 0.50;
                return half4(c * _Look.x * _PnShow.x, 1);
            }
            #endif
            ENDHLSL
        }
    }
}
