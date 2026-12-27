// The heads of "Who stays" (Laws/Stays/StaysMesh.cs): many heads in one mesh, each facet with its place in its head, the
// middle it turns and shrinks about, and the share of the chance at which it leaves. A head is as solid as its chance: a
// facet whose share is under what is gone has come off and hangs loose, the farther the longer ago, smaller and dimmer.
// Where the heads stand, how they are turned and how much of each is gone is told by uniforms; the rest is done here.
// Light as in WhyFacet.hlsl, edges as in WhyHead.shader.
Shader "Why/LwStays"
{
    Properties
    {
        [HideInInspector] _Part ("0 the shell and the mind, 1 the glass of the vault", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LwStays"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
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

            CBUFFER_START(UnityPerMaterial)
                float _Part, _ZWrite;
            CBUFFER_END

            #define ST_MOST 48
            #define ST_MIND float3(0.035, 0.24, 1.0)

            float4 _StPlace[ST_MOST];  // the foot of the neck (object space), units of the object for one height of a head
            float4 _StTurn[ST_MOST];   // turned about its neck (radians), the share that is gone, dim (behind), lit (pointed at)
            float4 _StTint[ST_MOST];   // the tier's colour, how much of it is there
            float4 _StMore[ST_MOST];   // the share in which a facet leaves, how much lighter the mind is, how much the near glass covers
            float4 _StLight;           // the slow light: the middle of its way, how wide it is, how strong, half its way

            struct Attributes
            {
                float3 pos : POSITION;      // heights of a head, from the foot of the neck; z where the face looks
                float3 normal : NORMAL;
                float4 middle : TEXCOORD0;  // the middle of the facet, the share at which it leaves
                float4 corner : TEXCOORD1;  // barycentric, what it is
                float4 hard : TEXCOORD2;    // hard sides (x opposite to corner x), a chance of the facet's own
                float4 own : TEXCOORD3;     // which head, three more chances
                float3 beyondA : TEXCOORD4; // the normal of the facet beyond each side
                float3 beyondB : TEXCOORD5;
                float3 beyondC : TEXCOORD6;
                float3 drift : TEXCOORD7;   // the way out of the head from here
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                      // as the eye sees it: x right, y up, z away
                float3 corner : TEXCOORD1;
                float3 rest : TEXCOORD2;                    // heights of a head
                nointerpolation float4 hard : TEXCOORD3;    // hard sides, chance
                nointerpolation float4 outline : TEXCOORD4; // per side whether it turns away; whether one sees its front
                nointerpolation float4 face : TEXCOORD5;    // kind, how loose, how far (0 to 1), alpha
                nointerpolation float4 tint : TEXCOORD6;    // the tier's colour, the light of this head
                nointerpolation float4 more : TEXCOORD7;    // the slow light here, pointed at, the mind's lightness, the near glass
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Away(float3 n, float3 eye) { return smoothstep(0.10, -0.03, dot(normalize(TransformObjectToWorldNormal(n)), eye)); }

            float3 Turned(float3 v, float s, float c) { return float3(c * v.x + s * v.z, v.y, c * v.z - s * v.x); }

            float3 About(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int h = (int)(v.own.x + 0.5);
                float4 place = _StPlace[h], turn = _StTurn[h], tint = _StTint[h];
                float r1 = v.own.y, r2 = v.own.z, r3 = v.own.w, kind = v.corner.w;

                // how long this facet has been off, as a share of the head; its place in the cloud
                float wide = max(_StMore[h].x, 0.01);
                // nothing is off of a whole head and everything of one that is all gone, however wide the share is
                float k = smoothstep(0.0, wide, turn.y * (1.0 + wide) - v.middle.w), age = saturate(turn.y - v.middle.w);
                float far = k * (0.070 + 0.26 * (1.0 - exp(-3.0 * age)) * (0.15 + 0.85 * r1) + 0.07 * r1 * r1);
                if (kind > 4.5) far *= 0.6;
                float slow = WHY_TWO_PI * (WhyFlowCycles(0.045) + r3), slower = WHY_TWO_PI * (WhyFlowCycles(0.029) + r2);
                float3 axis = normalize(float3(r1 - 0.5, r2 - 0.5, r3 - 0.5) + 0.001);
                float angle = k * (0.5 + 1.8 * r2 + 0.30 * sin(slower + r1 * 6.0));
                float shrink = 1.0 - k * (0.34 + 0.46 * saturate(far / 0.30));

                float3 way = v.drift * float3(1.0, 0.55, 1.0);
                float3 mid = v.middle.xyz + way * far;
                mid.y -= far * (0.20 + 0.55 * r2);
                mid += k * 0.018 * float3(sin(slow), sin(slower), cos(slow + r1 * 6.0));
                // nothing falls far below the neck: the name stands there
                float foot = -0.01 - 0.03 * r1;
                mid.y = lerp(mid.y, max(mid.y, foot), k);
                float3 pos = mid + About(v.pos - v.middle.xyz, axis, angle) * shrink;

                float s, c;
                sincos(turn.x, s, c);
                float3 obj = place.xyz + Turned(pos, s, c) * place.w;
                float3 w = TransformObjectToWorld(obj);
                float3 eye = normalize(_WorldSpaceCameraPos - w);
                float3 view = TransformWorldToView(w);
                o.at = float3(view.x, view.y, -view.z);
                o.positionCS = TransformWorldToHClip(w);
                o.corner = v.corner.xyz;
                o.rest = pos;
                o.hard = v.hard;
                float3 n = Turned(About(v.normal, axis, angle), s, c);
                o.outline = float4(Away(Turned(v.beyondA, s, c), eye), Away(Turned(v.beyondB, s, c), eye), Away(Turned(v.beyondC, s, c), eye),
                    dot(normalize(TransformObjectToWorldNormal(n)), eye) > 0 ? 1 : 0);
                float alpha = saturate(tint.a);
                o.face = float4(kind, k, saturate(far / 0.32), alpha);
                float light = lerp(1.0, 0.34, turn.z);
                o.tint = float4(tint.rgb, light);
                float x = (obj.x - _StLight.x - (WhyFlowCycles(0.06) * 2.0 - 1.0) * _StLight.w) / max(_StLight.y, 1e-3);
                o.more = float4(exp(-x * x) * _StLight.z * (1.0 - 0.6 * turn.z), turn.w, _StMore[h].yz);
                if (alpha <= 0.002) o.positionCS = float4(0, 0, -10, 1);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float kind = i.face.x, k = i.face.y, far = i.face.z, a = i.face.w, front = i.outline.w;
                float chance = i.hard.w;
                float3 n = WhyFacetNormal(i.at, float3(0, 0, 0));
                float side = WhyFacetTone(n, i.at, float3(0, 0, 0), chance, 0.65);

                // sides: the hard ones make the face, those where it turns away the outline; a loose one has a faint rim all round
                float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
                float3 away = i.corner / max(fwidth(i.corner), 1e-6) / one, near3 = exp(-away * away / 1.3);
                float3 outline = saturate(i.outline.xyz * front * 1.3), hard = i.hard.xyz * front;
                float3 turns = lerp(max(outline, hard * 0.75), 0.22, k);
                float edge = WhyFacetEdge(i.corner, turns, 1.15, 0.07);
                float3 kept = near3 * max(outline, hard * 0.50) * (1.0 - k);
                edge = max(edge, max(kept.x, max(kept.y, kept.z)));

                float3 tier = i.tint.rgb;
                // blue gives the eye less light than green
                float give = lerp(1.0, 1.7, saturate(tier.b - tier.g - 0.1));
                float breath = 1.0 + 0.06 * sin(WHY_TWO_PI * (WhyFlowCycles(0.09) + tier.r));
                // farther off, fainter
                // the light of the mind, lighter where the head round it is blue itself
                float3 glow = lerp(ST_MIND, float3(0.16, 0.36, 1.9), i.more.z);
                // what is off is faint
                // the one pointed at shows also what is off of it, else a head at 2 in 100 could not be found
                float bright = i.tint.w * lerp(1.0, lerp(lerp(0.44, 0.13, far), 0.75, i.more.y), k) * (1.0 + 0.35 * i.more.y);
                float lit = i.more.x * (1.0 - 0.7 * k);
                // a facet in place is firm and lit even where it looks away
                float3 solid = WhyFacetLight(tier * give, (0.20 + 1.25 * side) * bright, edge * 1.15 * bright, lit) * breath;

                if (kind > 4.5)
                {
                    // the mind: in the vault, dimmer than the shell; one shard after another lights
                    float quiet = pow(saturate(sin(WHY_TWO_PI * (WhyFlowCycles(0.07) + chance * 7.3 + tier.g))), 10);
                    float3 m = glow * (0.08 + 0.22 * i.more.z + 0.28 * side + 0.30 * quiet) * bright + float3(0.0, 0.008, 0.035) * bright;
                    return half4(m * a, a);
                }

                if (_Part > 0.5)
                {
                    // the glass of the vault: its near panes half clear, so that the mind shows; loose, a pane is as any facet
                    float there = front > 0.5 ? lerp(i.more.w, 1.0, k) : lerp(0.22, 1.0, k);
                    float3 pane = front > 0.5 ? solid : lerp(tier * 0.03 * bright, solid, k);
                    there *= a;
                    return half4(pane * there, there);
                }

                if (kind > 1.5 && kind < 2.5)
                {
                    // the eyes: the light of the mind, never white; one that leaves turns to the tier by degrees
                    float3 e = glow * (0.14 + 0.8 * side * side + 0.3 * chance) * bright + tier * 0.04;
                    return half4(lerp(e, solid, smoothstep(0.2, 0.8, k)) * a, a);
                }

                // seen from inside, through where facets have left: dark
                if (front < 0.5) return half4(lerp(tier * (0.010 + 0.045 * side) * bright, solid, smoothstep(0.2, 0.8, k)) * a, a);
                return half4(solid * a, a);
            }
            ENDHLSL
        }
    }
}
