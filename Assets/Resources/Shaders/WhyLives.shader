// The famous lives: a fine line from birth to death, the bright point where it begins, the shape of its role before its name, the
// ember where it ends, and one point of light that lives the life again and again on the flow clock. Every vertex knows its life
// (a row of _Lives, which holds the life in even steps of time) and its place along it, so all lives are one draw call and cost the
// CPU nothing. _State says how far each life stands out (0 one of many .. 1 named .. 2 followed) and where the shape of its role
// stands: FamousLives writes it when a name comes, goes or moves. The light of the followed life stands where _Moment says, and
// what lies ahead of it is dim until it gets there.
Shader "Why/Lives"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Px ("Pixels per pixel at 1080p", Float) = 1
        [HDR] _Quiet ("Color of a life among many", Color) = (0.42, 0.58, 1, 1)
        [HDR] _White ("Color of a named life", Color) = (0.86, 0.92, 1, 1)
        [HDR] _Ember ("Color of an ended life", Color) = (0.20, 0.42, 1.2, 1)
        _Moment ("The followed life: its row, where its light is, how bright what lies ahead of it", Vector) = (-1, 0, 1, 0)
        [NoScaleOffset] _Lives ("Lives: arc, years ago, height, rho", 2D) = "black" {}
        [NoScaleOffset] _State ("How far each life stands out, where its role's shape stands", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "WhyLives"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyMoments.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float _Px;
                float4 _Quiet;
                float4 _White;
                float4 _Ember;
                float4 _Moment;
                float4 _Lives_TexelSize;
            CBUFFER_END

            TEXTURE2D(_Lives);
            TEXTURE2D(_State);

            #define KIND_BIRTH 0
            #define KIND_ROLE 1
            #define KIND_EMBER 2
            #define KIND_TRAVELLER 3
            #define KIND_LINE 4

            struct Attributes
            {
                float3 pos : POSITION;    // life (row), place along it (0 birth .. 1 end), phase
                float4 p : TEXCOORD0;     // corner.xy (a line: side, its strength when named), highlight id, cycles a second
                float4 q : TEXCOORD1;     // offset px.xy, radius px, kind
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float3 corner : TEXCOORD0;    // place in the point, softness (a line: -1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float4 LifeAt(int row, float along)
            {
                int last = (int)_Lives_TexelSize.z - 1;
                float t = saturate(along) * last;
                int column = min((int)t, last - 1);
                t -= column;
                float4 a = LOAD_TEXTURE2D_LOD(_Lives, int2(column, row), 0), b = LOAD_TEXTURE2D_LOD(_Lives, int2(column + 1, row), 0);
                float4 at = WhyCurve(LOAD_TEXTURE2D_LOD(_Lives, int2(max(column - 1, 0), row), 0), a, b, LOAD_TEXTURE2D_LOD(_Lives, int2(min(column + 2, last), row), 0), t);
                at.y = lerp(a.y, b.y, t);
                return at;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                int row = (int)(IN.pos.x + 0.5), kind = (int)(IN.q.w + 0.5);
                float cycle = WhyFlowCycles(IN.p.w) + IN.pos.z;
                // how far it stands out; its role's shape: how many px from its first place at the birth, at which place along the life (< 0: nowhere)
                float4 state = LOAD_TEXTURE2D_LOD(_State, int2(row, 0), 0);
                bool followed = abs(row - _Moment.x) < 0.5;
                float along = kind == KIND_TRAVELLER ? (followed ? _Moment.y : frac(cycle)) : kind == KIND_ROLE ? max(state.w, 0.0) : IN.pos.y;
                float4 at = LifeAt(row, along);
                float out1 = min(state.x, 1.0), lead = saturate(state.x - 1.0);

                float a = _Alpha, size = 1.0, softness = 0.0;
                float2 offset = 0;
                float4 tint = lerp(_Quiet, _White, saturate(out1 * 1.5));
                if (kind == KIND_LINE)
                {
                    a *= lerp(lerp(0.30, 0.85 * IN.p.y, out1), 1.0, lead);
                    size = lerp(0.8, 1.35, out1) + 1.15 * lead;
                }
                else if (kind == KIND_BIRTH)
                {
                    a *= lerp(0.55, 1.0, out1);
                    size = lerp(0.72, 1.0, out1) + 0.6 * lead;
                }
                else if (kind == KIND_ROLE)
                {
                    float grown = saturate(out1 * 1.7); // whole beside the names of the lives linked to one that is followed, too
                    offset = IN.q.xy * grown + state.yz;
                    a *= state.w < 0.0 ? 0.0 : grown;
                    tint = _White;
                }
                else if (kind == KIND_EMBER)
                {
                    // an ember breathes slowly
                    float breath = 0.5 + 0.5 * sin(cycle * WHY_TWO_PI);
                    a *= (0.55 + 0.45 * breath) * lerp(0.45, 1.0, out1);
                    size = (0.9 + 0.2 * breath) * (lerp(0.6, 1.0, out1) + 0.5 * lead);
                    softness = 1.0;
                    tint = _Ember;
                }
                else
                {
                    // it brightens after birth and fades before the end
                    a *= lerp(saturate(along * 8.0) * saturate((1.0 - along) * 6.0) * lerp(0.35, 1.0, out1), 1.0, lead);
                    size = lerp(0.7, 1.0, out1) + 1.2 * lead;
                    softness = 0.4;
                    tint.rgb *= 1.0 + 0.8 * lead;
                }

                if (followed) a *= lerp(1.0, lerp(_Moment.z, 1.0, saturate((_Moment.y - along) * 60.0 + 1.0)), lead);

                float sLin, glow, alphaMul, revealGlow;
                float4 c = TransformWorldToHClip(WhyMomentToWorld(at.x, at.y, at.z, at.w, sLin));
                WhyHighlight(IN.p.z, glow, alphaMul);
                a *= WhyFocusFade(sLin) * alphaMul * WhyReveal(at.x, at.w, IN.p.z, 0, revealGlow);
                if (a < 0.004 || c.w < 1e-3)
                {
                    OUT.posCS = float4(0, 0, -2, 1);
                    OUT.color = 0;
                    OUT.corner = 0;
                    return OUT;
                }

                float2 px = 2.0 / _ScreenParams.xy * c.w;
                if (kind == KIND_LINE)
                {
                    float step = 0.35 / (_Lives_TexelSize.z - 1.0), unused;
                    float4 before = LifeAt(row, along - step), after = LifeAt(row, along + step);
                    float4 b = TransformWorldToHClip(WhyMomentToWorld(before.x, before.y, before.z, before.w, unused));
                    float4 d = TransformWorldToHClip(WhyMomentToWorld(after.x, after.y, after.z, after.w, unused));
                    float2 way = (d.xy / max(d.w, 1e-3) - b.xy / max(b.w, 1e-3)) * _ScreenParams.xy;
                    way /= max(length(way), 1e-4);
                    float width = IN.q.z * _Px * size, drawn = max(width, 1.0) + 1.0;
                    c.xy += float2(-way.y, way.x) * IN.p.x * 0.5 * drawn * px;
                    OUT.corner = float3(IN.p.x * drawn, max(width, 1.0), -1);
                    a *= saturate(width);
                }
                else
                {
                    float radius = IN.q.z * _Px * size * lerp(1.0, 1.25, saturate(glow - 1.0));
                    float drawn = max(radius, 0.9) + 0.7;
                    c.xy += (offset * _Px * float2(1, _ProjectionParams.x < 0 ? -1 : 1) + IN.p.xy * drawn) * px;
                    OUT.corner = float3(IN.p.xy, softness);
                    a *= saturate(radius / 0.9);
                }

                OUT.posCS = c;
                OUT.color = float4(tint.rgb * (1.0 + 0.35 * (glow - 1.0)) * revealGlow, tint.a * a);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // a line: one pixel of soft edge on each side
                if (IN.corner.z < -0.5) return half4(IN.color.rgb, IN.color.a * saturate(0.5 * (IN.corner.y + 1.0) - 0.5 * abs(IN.corner.x)));
                float r = saturate(1.0 - length(IN.corner.xy));
                float disc = smoothstep(0.0, 0.45, r), soft = r * r * (3.0 - 2.0 * r);
                return half4(IN.color.rgb, IN.color.a * lerp(disc, soft * (0.6 + 0.9 * r), IN.corner.z));
            }
            ENDHLSL
        }
    }
}
