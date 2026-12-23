// A cup seen from near: every scale is a small shell of its own, its root behind the tips of the row below, fibres along it, light on
// its lip. The top row ends in the rim. Where it is worn whole scales are missing; where it grows a new row is laid, scale by scale.
// MoatCup.cs hands over the shape.
Shader "Why/ChMoatScale"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+7" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChMoatScale"
            Tags { "LightMode" = "UniversalForward" }
            Blend One Zero
            ZWrite On
            ZTest LEqual
            Cull Off
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyMoat.hlsl"

            float4 _MoFoot;     // the middle of its lowest edge; how high a row is
            float4 _MoUp;       // which way it opens; how many rows
            float4 _MoSize;     // half its breadth at the rim and at the foot, what it is made of, how many rows are gone where it is worn
            float4 _MoMore;     // where that is, its own number, how bright the wood is, how bright the rim
            float4 _MoLook;     // whose it is (-1: nobody's), how grey, how much of a new row is laid, how loose its rim sits
            float4 _MoCount;    // the row a light runs over just now, seconds, how bright the lip of every row is (small cups: PersonMoat)

            struct Attributes
            {
                float4 at : POSITION;   // which row from the foot, which scale in it, across it (-1 to 1), up it (0 at its root, 1 at its tip)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 on : TEXCOORD0;                      // across, rows up from its root, how far round the cup, how much it stands out
                float3 normal : TEXCOORD1;
                float3 place : TEXCOORD2;
                float3 side : TEXCOORD3;                    // which way "across" goes
                nointerpolation float4 which : TEXCOORD4;   // the row, the scale, 1 if nothing lies over it, how new it is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            MoCup Cup()
            {
                MoCup c;
                c.foot = _MoFoot.xyz; c.row = _MoFoot.w; c.up = _MoUp.xyz; c.rows = _MoUp.w; c.wide = _MoSize.x; c.neck = _MoSize.y; c.kinds = _MoSize.z; c.worn = _MoSize.w;
                c.side = _MoMore.x; c.seed = _MoMore.y;
                return c;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                MoCup c = Cup();
                float j = v.at.x, all = max(1, ceil(c.rows - 1e-3)), m = MoRound(c);
                if (c.rows <= 0.02 || v.at.y >= m - 0.5 || j > all + (_MoLook.z > 0 ? 0.5 : -0.5)) return o;
                float turn = frac((v.at.y + 0.5 - MoShift(j, c.seed)) / m), a = 6.2831853 * turn, worn = c.worn > 0 ? MoWorn(c, a) : 0;
                float own = ChHash(float2(v.at.y + 0.5, j + c.seed * 7)), last = c.rows - all + 1, new_ = 0, tall = 1, low = 0, foot = j;
                if (j > all - 0.5)
                {
                    // the new row: from the far side round both ways to where one looks, but not where the rim is worn; each scale comes up from
                    // behind the tips of the last row
                    new_ = saturate((_MoLook.z * 1.25 - abs(2 * frac(turn + 0.25) - 1) - 0.04 * own) * 7);
                    if (new_ <= 0 || worn > 0.3) return o;
                    tall = new_ * new_ * (3 - 2 * new_);
                    low = -0.55;
                    foot = c.rows;
                }
                else if (j + 0.5 >= c.rows - worn && worn > 0) return o;
                else if (j > all - 1.5) tall = last;

                bool top = j > all - 1.5, bare = top || worn > 0 && j + 1.5 >= min(c.rows, all) - worn;
                float x = v.at.z, lift = lerp(low, top ? 1 : 1.5, v.at.w), up = low + (lift - low) * tall, e = 1 / m;
                a = 6.2831853 * (turn + 0.52 * x * e);
                // its root lies behind the tips below, its tip stands out over the roots above, and near the lip it bends out a little more
                float off = 0.03 + 0.20 * lift * (1 - 0.55 * x * x) + 0.10 * smoothstep(0.9, 1.5, lift);
                // a loose one trembles
                float loose = _MoLook.w * (bare ? 1 : 0) * step(own, 0.45);
                off += loose * lift * (0.22 + 0.16 * sin(_MoCount.y * (1.1 + own * 3) + own * 40));
                float3 n, p = MoPlace(c, foot + up, a, off * c.row, n);
                o.place = p;
                o.normal = n;
                o.side = normalize(cross(c.up, n));
                float px;
                o.positionCS = ChainClip(p, px);
                o.on = float4(x, lift, turn + 0.52 * x * e, new_);
                o.which = float4(j, v.at.y, bare ? 1 : 0, j > all - 0.5 ? 1 : 0);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                MoCup cup = Cup();
                float all = max(1, ceil(cup.rows - 1e-3)), m = MoRound(cup), x = i.on.x, up = i.on.y, j = i.which.x, id = i.which.y, round_ = abs(x);
                bool top = j > all - 1.5;
                float tip = top ? 1 - 0.42 * round_ : 1 + 0.50 * (1 - round_), edge = tip - up, a = saturate(edge / max(fwidth(edge), 1e-4) + 0.5);
                clip(a - 0.02);

                // how far over the tip of the row below: there it is in the shade
                float q = i.on.z * m + MoShift(j - 1, cup.seed), below = j < 0.5 ? -1 : 0.50 * (1 - abs(frac(q) * 2 - 1)), shade = max(0, up - below);
                float own = ChHash(float2(id + 0.5, j + cup.seed * 7)), fibre = floor((x + 1) * 5), grain = ChHash(float2(fibre + 11 * id, j + cup.seed));
                float runs = ChDrift(up * 3.1 + grain * 40, fibre + 17 * id + j * 5) - 0.5;
                // cut to a point, two flat faces to a scale
                float tone = (0.86 + 0.10 * runs) * (x < 0 ? 1.20 : 0.74) * (0.72 + 0.56 * own) * (0.34 + 0.66 * smoothstep(0.05, 1.05, up));
                if (j > 0.5) tone *= 1 - 0.72 * exp(-shade / 0.20);
                tone *= (1 + 0.35 * exp(-x * x / 0.017)) * (1 - 0.45 * pow(abs(x), 6));

                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place), n = normalize(i.normal);
                bool inside = dot(n, eye) < 0;
                float3 bent = normalize(n + normalize(i.side) * (x < 0 ? -0.34 : 0.34) + cup.up * (0.10 + 0.25 * saturate(up - 1)));
                float lit = max(0, dot(bent, CH_LAMP)), graze = 1 - abs(dot(n, eye));
                float day = 0.05 + 1.30 * pow(lit, 1.5) + 0.48 * graze * graze * graze;

                float3 c = MoInk(MoKind(cup.kinds, min(j, all - 1), all)), works = _MoLook.x < 0 ? 1.0 / 3 : ChainNode((int)(_MoLook.x + 0.5)).works;
                // some of its fibres are of what the thing itself works on
                if (_MoLook.x >= 0 && ChHash(float2(fibre + 13 * id, j * 3 + cup.seed)) < 0.13) c = ChLeafTier(ChWhich(works, own));
                float3 lip = c * 0.86 + 0.10;
                c *= day * tone * 0.36 * _MoMore.z;
                // the light that counts the rows
                float at = (j - _MoCount.x) / 0.8;
                c *= 1 + 1.5 * exp(-at * at) + 1.1 * i.which.w;
                if (inside)
                {
                    // the inside of the far wall is dark, but for what shines on it from the gold
                    float4 leaves = _MoLook.x < 0 ? float4(1, 0, 0, 0) : ChainLeaves((int)(_MoLook.x + 0.5));
                    c = c * 0.24 + float3(0.050, 0.022, 0.005) * saturate(leaves.y / max(leaves.x, 1e-3)) * smoothstep(0.45, 1, (j + up) / max(cup.rows, 1)) * (0.5 + tone);
                }

                // each lip is lit a little; those that nothing covers are the rim, the one bright line
                float line_ = exp(-max(0, edge) / 0.055), rim = i.which.z * line_;
                c *= 1 + 1.3 * line_;
                c = lerp(c, lip * _MoCount.z, exp(-max(0, edge) / 0.11) * saturate(_MoCount.z));
                c = lerp(c, lip * _MoMore.w * (inside ? 0.5 : 0.55 + 0.45 * saturate(dot(n, eye) + 0.3)), saturate(rim * 1.1) * 0.9);
                c = ChFaded(c, 1 - _MoLook.y);
                return half4(ChInk(c) + 0.0016, a);
            }
            ENDHLSL
        }
    }
}
