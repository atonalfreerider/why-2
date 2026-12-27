// The people in the tree: one light for each million at work, on the leaves of what they work at, in its colours but whiter. From close by
// a light is somebody standing on a leaf. Asked who does the work, they come forward. They are drawn twice: the firm part of a body
// before the shade within the crowns, which covers it as much as it is there, the light round it and the feet after it.
Shader "Why/ChFolk"
{
    Properties
    {
        _ChFirm ("The firm part of a body", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-55" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChFolk"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ChFirm]
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyLeaf.hlsl"
            #include "WhyFate.hlsl"

            float4 _ChFolk;    // people behind one light, how far they have come forward
            float _ChFirm;

            struct Attributes
            {
                float3 at : POSITION;       // the leaf it stands on; of a thing without leaves: its place in the crowd
                float3 way : NORMAL;        // where that looks
                float4 of : TEXCOORD0;      // node and which corner; how many lights come before it; chance; how far out of the leaves it shines from afar (below 0: there are no leaves)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 at : TEXCOORD0;                      // in the light: across, up; how much it is a person; pixels of half its height
                nointerpolation half4 colour : TEXCOORD1;   // and how high it lifts an arm, to the one side or the other
                nointerpolation half firm : TEXCOORD2;      // how firm its body is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                int code = (int)(v.of.x + 0.5), i = code >> 2, corner = code & 3;
                ChNode n = ChainNode(i);
                float many = n.people / _ChFolk.x, part = saturate(many - v.of.y), own = v.of.z, forward = _ChFolk.y;
                if (part <= 0.001 || _ChShow.x <= 0) return o;
                bool crowd = v.of.w < 0;
                float leaf = ChainGrain(i).x, px, ui = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080);
                float3 luck = float3(ChHash(float2(own * 91.7, 1.7)), ChHash(float2(own * 57.1, 2.9)), ChHash(float2(own * 73.3, 4.3)));
                float3 room = ChCrowd(n, leaf, !crowd), c = n.at + v.at * room;
                ChainClip(c, px);
                // a figure stands three leaves high; from still nearer it does not grow with them, and right before the eye it is a light again
                float full = (2.7 + 0.7 * luck.z) * leaf * px, tall = min(full, 72 * ui), person = part < 0.5 ? 0 : smoothstep(9 * ui, 18 * ui, full) * (1 - smoothstep(120 * ui, 190 * ui, full));
                if (_ChFirm > 0.5 && person < 0.5) return o;
                // from afar some of them shine a little out of the crown; they go about, slowly, and sway with the leaves
                c += normalize(v.at * room + 1e-5) * (max(v.of.w, 0) * room.x * (1 - person));
                c += leaf * (float3(ChSway(luck.x, floor(2 + 3 * luck.y)), 0, ChSway(luck.z, floor(2 + 3 * luck.x))) * lerp(1.1, 0.35, person) + ChWind(c) * float3(0.3, 0, 0) * ChSway(luck.y, 6));
                float4 clip = ChainClip(c, px);
                float light = clamp(0.42 * leaf * px, lerp(1.15, 1.9, forward) * ui, 7 * ui), glow = 3.2;
                // asked for, they are many points over the plates: small enough that the plates are still seen between them
                float2 at = corner == 0 ? float2(0, 2) : corner == 1 ? float2(-1.7321, -1) : float2(1.7321, -1), size = lerp(light * glow * lerp(1, 0.72, forward), 0.62 * tall, person);
                float2 off = at * size;
                off.y += 0.5 * tall * person;
                clip.xy += off * 2 / _ScreenParams.xy * float2(1, _ProjectionParams.x < 0 ? -1 : 1) * clip.w;
                // before the leaves it is among
                float3 eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - c);
                float4 ahead = TransformObjectToHClip(c + eye * lerp(3, 1.6, person) * leaf);
                clip.z = ahead.z / ahead.w * clip.w;
                o.positionCS = clip;
                // one looks this way, another that way
                o.at = float4(at.x * lerp(1, 1.32 - 0.40 * luck.x, person), at.y, person, 0.62 * tall);
                // fewer than a million are a fainter light
                float there = (many < 1 ? 0.15 + 0.85 * many * many : part) * ChGrown(n.level) * ChStands(n.glow);
                // who has no work while the thing stands still is there, but hardly shines
                float works = saturate((n.made - (v.of.y + 0.5) / max(many, 1)) * 8 + 1), wake = 0.78 + 0.22 * ChSway(own, floor(5 + 7 * luck.y));
                // among the leaves they are only a part of the light, until one asks for them or comes near
                float before = max(forward, person), far = lerp((crowd ? 0.80 : 0.50) / (1 + many / 900), 1.15 / (1 + many / 2600), forward);
                float strength = there * lerp(0.10, 1, works) * wake * lerp(far, lerp(0.95, 1.2, forward), person);
                strength *= 1 - 0.88 * _ChAhead.x; // while one looks ahead the people step back
                // who stands on the far side of a crown stands in its shade
                strength *= lerp(1, lerp(0.42, 1, smoothstep(-0.8, 0.5, dot(eye, v.at))), person);
                // when the year turns they come and go with the leaves
                strength *= smoothstep(0.1, 0.9, LOAD_TEXTURE2D_LOD(_ChCount, int2(i, CH_FILL), 0).y);
                float3 tint = ChLeafTier(ChWhich(n.works, min(own, 0.9999)));
                o.colour = float4(lerp(tint * 0.75 + 0.25, tint * 0.64 + 0.36, crowd ? max(before, 0.5) : before) * strength * ChHaze(clip.w), luck.y < 0.55 ? 0.10 * (luck.z - 0.5) : (luck.z < 0.5 ? -1 : 1) * (0.5 + 1.9 * luck.x));
                o.firm = saturate(2 * there);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = dot(i.at.xy, i.at.xy) * 10.24, person = i.at.z;
                float far = exp(-1.6 * r) + 0.10 * _ChFolk.y * exp(-0.35 * r);
                float cover = 0, body = 0;
                if (person > 0)
                {
                    // a head over shoulders, two legs, arms at the sides or one of them at work; lit from above
                    float2 q = float2(i.at.x, i.at.y - 0.02) * 1.12, p = float2(abs(q.x), q.y);
                    float edge = 1.3 / max(i.at.w, 1), fine = smoothstep(26, 60, i.at.w), lift = i.colour.a;
                    float head = length((p - float2(0, 0.67)) * float2(1.06, 0.90)) - 0.150, top = saturate((p.y - 0.16) / 0.24);
                    float wide = (0.105 + 0.060 * smoothstep(-0.96, -0.25, p.y) + 0.050 * smoothstep(-0.10, 0.20, p.y)) * sqrt(1 - top * top);
                    float trunk = max(p.x - wide, max(-0.96 - p.y, p.y - 0.40));
                    trunk = max(trunk, fine * (0.045 * saturate((-0.30 - p.y) / 0.66) - 0.10 * saturate((p.y + 0.36) / 0.06)) - p.x - 0.10 * (1 - fine));
                    // an arm from each shoulder: the upper half, and the lower one from the elbow
                    float side = q.x * lift > 0 ? min(abs(lift), 2.4) : 0.12, s, k;
                    sincos(side, s, k);
                    float2 elbow = float2(0.185 + 0.21 * s, 0.29 - 0.21 * k), hand = elbow + float2(sin(1.35 * side), -cos(1.35 * side)) * 0.21;
                    float2 e = p - float2(0.185, 0.29), ab = elbow - float2(0.185, 0.29), h = p - elbow, ac = hand - elbow;
                    float arm = min(length(e - ab * saturate(dot(e, ab) / dot(ab, ab))) - 0.050, length(h - ac * saturate(dot(h, ac) / dot(ac, ac))) - 0.040);
                    trunk = min(trunk, arm);
                    // the legs are lost among the leaves; a narrow light goes round the rest
                    float among = smoothstep(-0.98, -0.42, p.y), away = max(0, min(head, trunk));
                    head = 1 - smoothstep(-edge, edge, head);
                    trunk = 1 - smoothstep(-edge, edge, trunk);
                    cover = max(head, trunk) * lerp(0.12, 1, among);
                    body = cover * lerp(0.30, 1.15, saturate((p.y + 0.96) / 1.55)) + 0.07 * exp(-11 * away) * among;
                }

                float3 c = i.colour.rgb * lerp(far, body, person);
                float shade = person * cover * 0.92 * i.firm;
                clip(max(c.r, max(c.g, c.b)) + shade - 0.003);
                clip(_ChFirm > 0.5 ? shade - 0.5 : 0.5 - shade);
                return half4(c, shade);
            }
            ENDHLSL
        }
    }
}
