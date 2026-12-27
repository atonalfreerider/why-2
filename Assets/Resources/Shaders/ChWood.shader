// The wood of the tree, cut like crystal (Docs/handoff/forms.md). A limb runs from what is needed up to what needs it, as thick as all the
// leaves it carries. It is a row of straight pieces with flat faces, each piece turned a little against the last: every long face is of one
// tier, as many faces to a tier as its true share of the work; where nobody can go round who delivers it is drawn together to a wrist.
// What is paid runs down in it, one face lighting as the one above goes out. Knots, twigs and roots are of the same crystal; a ring of
// steel stands where a state can close the way. Seen from far the faces fall together to three.
Shader "Why/ChWood"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ChWood"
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
            #pragma multi_compile_local _ CH_PARTS
            #pragma multi_compile_local _ CH_LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChSap.hlsl"

            float _ChLift;      // on the stage of one moat the crown stands so much higher, in its heights (ChLeaf)
            float4 _ChRing[8];  // the necks with a ring: link, place along it, how much of it is there

            // pixels half the thinnest limb is broad: what is finer is darker
            #define CH_LEAST 0.75
            // how bright a face of the tree is, beside the look of all forms
            #define CH_SEEN 0.88

            struct Attributes
            {
                float3 pos : POSITION;      // a limb: slot, piece along it (-1 and M: the pointed ends), face round it. A part: the middle of its lobe
                float4 part : TEXCOORD0;    // a limb: code of the corner, pieces, faces. A part: node, what (0 knot, 1 twig, 2 root, 3 ring), place along it, turn round it
                #if defined(CH_PARTS)
                float4 more : TEXCOORD1;    // which of them, how many there are, its part of the wood, chance
                float4 cut : TEXCOORD2;     // face, faces, code of the corner, piece
                float4 on : TEXCOORD3;      // of a limb under a crown: w -1: others grow out of it; 1: it grows out of one that ends toward xyz, in the room of the crown
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at : TEXCOORD0;                      // in the world
                float3 bary : TEXCOORD1;
                nointerpolation float3 turns : TEXCOORD2;   // which sides of the triangle show their light
                nointerpolation float4 face : TEXCOORD3;    // its tier, its own chance, how much money lights it, the tier of that money
                nointerpolation float4 light : TEXCOORD4;   // how much light falls on it, how dry it is, how much of the pixel it covers; 1: steel
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // a finger of a root
            struct Finger
            {
                float3 at, way;                         // where its root ends, and which way that goes there
                float3 off, d;                          // where in the wood of the root it begins, beside the middle; where it goes itself
                float index, thick, reach, far;         // which of them, half the breadth of the root, how broad its stone is, how far it goes
            };

            // A place on a finger: it begins inside the root and leaves it the way that goes, then it spreads over the stone and down into the
            // rock. fork: how far to the side a branch has gone at its end, from: where that leaves the finger
            float3 Along(Finger f, float u, float fork, float from)
            {
                float v = 1 - u, away = saturate((u - from) / max(1 - from, 1e-3));
                float3 q = f.at + (f.off - 1.3 * f.thick * f.way) * v * v * v + (1.2 * f.off + 0.5 * f.thick * f.way) * 3 * max(u, 0) * v * v;
                q += float3(f.d.x, 0, f.d.z) * f.reach * 1.05 * sin(u * 1.5707963) + f.d * f.far * pow(max(u, 0), 1.3);
                q += float3(sin(5 * u + f.index * 2.1) + 0.45 * sin(11 * u + f.index * 4.7), 0.8 * sin(4 * u + f.index), cos(6 * u + f.index)) * 0.10 * f.far * u - float3(0, 0.22 * f.far * u * u, 0);
                return q + float3(-f.d.y, f.d.x, 0.3) * fork * pow(away, 1.3);
            }

            // how much of the light of day comes down to a place in the ground
            float Deep(float y) { return 1 - 0.34 * smoothstep(0, 0.6, _ChLeaf.x - y); }

            float Pixel() { return max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080); }

            // How far round a limb the side e of its n faces stands, in turns; far: the faces have fallen together to three; key: its own chance.
            float Side(int e, int n, float far, float key)
            {
                float third = floor(e * 3.0 / n + 0.5) * n / 3.0, own = e + 0.40 * (ChHash(float2(e % n + 0.5, key * 17)) - 0.5);
                return lerp(own, third, far) / n;
            }

            // What a face shows of the tiers, and how its sides are lit. k: which face, turn: where its middle looks, n: faces, ahead: the way it
            // looks from the viewer (1 toward), side, back: the frame of the limb; far: faces fallen together.
            void Faces(inout Varyings o, int code, int k, int n, float far, float3 works, float turn, float3 side, float3 back, float3 eye, float near_, float far_)
            {
                int3 counts = ChCounts(works, n);
                int f = k, of = n;
                if (far > 0.5)
                {
                    of = 3;
                    f = (int)floor((k + 0.5) * 3.0 / n);
                    counts = ChCounts(works, 3);
                }

                int tier = ChFaceTier(f, of, counts);
                float mid = 6.2831853 * turn, step_ = 6.2831853 / of, mine = dot(side * cos(mid) + back * sin(mid), eye);
                float left = dot(side * cos(mid - step_) + back * sin(mid - step_), eye), right = dot(side * cos(mid + step_) + back * sin(mid + step_), eye);
                // the outline is lit, and where two tiers meet; a ridge between faces of one tier only softly
                float a = mine > 0 && left <= 0 ? 0.9 : ChFaceTier(f - 1, of, counts) != tier ? 0.85 : 0.24;
                float b = mine > 0 && right <= 0 ? 0.9 : ChFaceTier(f + 1, of, counts) != tier ? 0.85 : 0.24;
                o.turns = ChTurns(code, a, b, near_, far_);
                o.face.x = tier;
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                float px;
                float3 eyeAt = TransformWorldToObject(_WorldSpaceCameraPos);
            #if defined(CH_PARTS)
                int i = (int)(v.part.x + 0.5), what = (int)(v.part.y + 0.5);
                float t = v.part.z;
                int k = (int)(v.cut.x + 0.5), n = (int)(v.cut.y + 0.5), code = (int)(v.cut.z + 0.5);
                float a_, b_;
                float3 bary;
                ChCorner(code, a_, b_, bary);
                o.bary = bary;
                if (_ChShow.x <= 0) return o;
                if (what == 3)
                {
                    // a cuff of plain steel: straight pieces round it, a diamond in its cut
                    float4 ring = _ChRing[i];
                    int link = (int)(ring.x + 0.5);
                    ChSapOf p = ChainSap(link);
                    // it stands where its limb has grown already
                    ring.z *= smoothstep(0.85, 1, _ChShow.x) * saturate((ring.y - 1 + p.grown) / 0.1);
                    if (ring.z <= 0.01) return o;
                    float4 ends = ChainEnds(link);
                    float3 d;
                    float room;
                    float4 q = ChHold(p, link, ring.y, ends.xy, d, room);
                    float swell = ChSwell(ends.z), thick = ChainWood(link).thick, r = ChBreadth(p, link, thick, q.w, ChWrist(p, q.w), room);
                    ChainClip(q.xyz, px);
                    // the ring goes round the limb (the pieces along it), its cut is a diamond (the faces)
                    float scale = Pixel(), a = 6.2831853 * t, b = 6.2831853 * v.part.w;
                    float tall = max(0.020 * swell + 0.22 * r, 2.4 * scale / px), wall = max(0.007 * swell + 0.05 * r, 1.0 * scale / px), out_ = max(r * 1.09, 1.8 * scale / px) + wall * 0.6;
                    float3 side = normalize(cross(d, p.hold)), back = cross(side, d), nn = side * cos(a) + back * sin(a);
                    float3 at = q.xyz + (nn * (out_ + wall * cos(b)) + d * tall * sin(b)) * ring.z;
                    o.turns = ChTurns(code, 1, 1, 0.5, 0.5);
                    o.face = float4(3, ChHash(float2(k + 0.5, (int)(v.cut.w + 0.5) + 3)), 0, 0);
                    o.light = float4(ChainWood(link).light, 0, 1, 1);
                    o.at = TransformObjectToWorld(at);
                    o.positionCS = ChainClip(at, px);
                    o.light.x *= ChHaze(o.positionCS.w);
                    return o;
                }

                ChNode node = ChainNode(i);
                float4 foot = ChainFoot(i), leaves = ChainLeaves(i);
                float2 grain = ChainGrain(i);
                float light = lerp(1, lerp(0.2, 1, saturate((node.glow - 0.085) / 0.8)), _ChLeaf.y);
                float4 there = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 8), 0);
                float here = there.x;
                float4 runs = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 9), 0);
                // what a stop has cut out of the tree has no twigs and no joint, only its roots; and what earns nothing any more is as grey as a dry limb
                if (what != 2) here *= 1 - ChainCut(i);
                float dry = 1 - min(node.made, node.paid);
                if (what == 0) here *= lerp(1, 0.6, dry);
                if (node.reach <= 1e-4 && foot.w <= 1e-4 || here <= 0.02) return o;
                float3 q, w, hold = float3(0.2, 0, 0.98), works = float3(there.z, there.w, max(0, 1 - there.z - there.w));
                float meet = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 6), 0).x, r, turn = (k + a_) / n, end = 0, ahead = 0, tall = 1, cover = 1;
                float3 goes = normalize(runs.xyz + float3(0, -1e-5, 0));
                if (what == 0)
                {
                    // where its limbs meet: a cut stone as thick as the thickest of them is there, so that it only fills what they leave open. In
                    // the ground it lies hidden between the fingers of its root
                    r = here * max(meet * lerp(1.06, 0.72, there.y), there.y * 1.35 * foot.w / sqrt(clamp(round(3 + 42 * foot.w), 3, 8)));
                    if (r < 0.002) return o;
                    q = foot.xyz;
                    w = runs.xyz;
                    if (abs(w.z) > 0.75 * length(w)) hold = float3(0.98, 0, 0.2);
                    light *= runs.w;
                    ahead = t < 0.5 ? -1 : 1;
                    end = abs(2 * t - 1);
                    tall = lerp(1.35, 1, there.y);
                }
                else if (what == 1)
                {
                    // a limb under the plates: from where the wood of the thing meets, or from the end of another, to the shell
                    float3 lifted = node.at + float3(0, _ChLift * node.tall, 0);
                    float3 e = lifted + v.pos * float3(node.reach, node.tall, node.reach), from = foot.xyz;
                    // on the stage, seen from near: they end well under the plates, and each is slimmer, so that one sees how they part
                    float near = step(1e-3, _ChLift);
                    e.y -= 0.16 * near * node.tall;
                    bool second = v.on.w > 0.5;
                    // one that others grow out of ends on its way to the shell, where they begin
                    if (second) from = lerp(foot.xyz, lifted + v.on.xyz * float3(node.reach, node.tall, node.reach), 0.68);
                    else if (v.on.w < -0.5) e = lerp(foot.xyz, e, 0.68);
                    float3 m = from + (e - from) * float3(0.56, 0.40, 0.56);
                    // where the crown stands aside from its limb they run on together until they are under it
                    if (!second) m = lerp(m, node.at - float3(0, 1.1 * node.tall, 0) + 0.2 * (e - node.at), smoothstep(1.4, 2.2, length(node.at - foot.xyz) / max(node.tall, 1e-3)));
                    q = (1 - t) * (1 - t) * from + 2 * t * (1 - t) * m + t * t * e;
                    w = 2 * (1 - t) * (m - from) + 2 * t * (e - m);
                    float own = grain.y * sqrt(max(0, leaves.x)) * v.more.z, much = here * saturate(20 * leaves.x * v.more.z);
                    if (own * much <= 1e-5) return o;
                    // it ends in a point at the plates; where others grow out of it, as thick as they are together
                    r = t > 0.999 && v.on.w > -0.5 ? 0 : (own * (1.15 - (v.on.w < -0.5 ? 0.35 : 0.62) * t) + 0.0015) * much * (1 - 0.45 * near);
                    light *= runs.w;
                    works = node.works;
                }
                else
                {
                    // a root ends as a claw: its wood parts into fingers, thinner and thinner into the rock; some fork on the way
                    here *= there.y;
                    if (here <= 0.02) return o;
                    Finger e;
                    float chance = v.more.w, its = floor(chance + 0.001), big = max(foot.w, 1.06 * meet), far = min(0.30 + 2.6 * big, 0.06 + 14 * big) * lerp(0.75, 1.25, ChHash(float2(its, 2)));
                    e.index = v.more.x;
                    e.at = foot.xyz;
                    e.way = goes;
                    e.thick = 1.06 * meet;
                    e.reach = node.reach;
                    // they fan out round the way it goes, but never up again
                    float f = (v.more.x + 0.5) / v.more.y * 2 - 1, bent = f * 1.3 + 0.32 * (ChHash(float2(its, 1)) - 0.5);
                    float3 down = normalize(e.way + float3(0, -0.75, 0)), beside = normalize(cross(down, float3(0, 1e-3, 1)));
                    e.d = down * cos(bent) + beside * sin(bent);
                    e.d = normalize(float3(e.d.x, min(e.d.y, -0.14), e.d.z + lerp(-0.8, 0.8, ChHash(float2(its, 3)))));
                    e.off = (e.d - e.way * dot(e.d, e.way)) * 0.62 * e.thick;
                    e.far = far * (1 - 0.35 * abs(f));
                    float own = 1.22 * big / sqrt(v.more.y), u = t, fork = 0, from = 0;
                    if (v.more.z > 0)
                    {
                        from = 0.34 + 0.30 * ChHash(float2(chance, 5));
                        u = from + (1 - from) * 0.95 * t;
                        fork = (ChHash(float2(chance, 7)) < 0.5 ? -1 : 1) * (0.30 + 0.35 * ChHash(float2(chance, 8))) * far * (1 - from);
                    }

                    q = Along(e, u, fork, from);
                    w = Along(e, u + 0.03, fork, from) - Along(e, u - 0.03, fork, from);
                    // it begins thin inside the wood it comes from, so that no end of it stands open
                    r = (own * pow(max(0, 1 - from), 0.85) * (v.more.z > 0 ? 0.80 : 1) * smoothstep(-0.03, v.more.z > 0 ? 0.10 : 0.17, t) * pow(max(0, 1 - t), 0.85) + 0.0010) * here;
                    light *= runs.w * lerp(1, 0.55, u * u);
                }

                ChainClip(q, px);
                float least = CH_LEAST / px;
                cover = min(1, r / least);
                r = max(r, least);
                float3 d = normalize(w + 1e-6), side = normalize(cross(d, hold)), back = cross(side, d), eye = normalize(eyeAt - q);
                float farAway = n >= 5 ? 1 - smoothstep(2.0, 4.0, r * px / Pixel()) : 0;
                float key = frac(0.61803 * i + 0.317 * v.more.x + 0.1);
                float turned = Side(k + (int)a_, n, farAway, key), mid = (farAway > 0.5 ? (floor((k + 0.5) * 3.0 / n) + 0.5) / 3.0 : (k + 0.5) / n);
                float ang = 6.2831853 * turned, across = cos(1.5707963 * end), on = sin(1.5707963 * end);
                float3 nn = side * cos(ang) + back * sin(ang);
                float3 at = q + (nn * across + d * ahead * on * on * tall) * r;
                Faces(o, code, k, n, farAway, works, mid, side, back, eye, 0.30, 0.30);
                o.face.y = ChHash(float2(k + 0.5, (int)(v.cut.w + 0.5) * 7 + i));
                o.at = TransformObjectToWorld(at);
                o.positionCS = ChainClip(at, px);
                o.light = float4(light * ChHaze(o.positionCS.w) * Deep(q.y), dry, cover, 0);
                return o;
            #else
                int link = ChainSlot(v.pos.x);
                int code = (int)(v.part.x + 0.5), M = (int)(v.part.y + 0.5), n = (int)(v.part.z + 0.5);
                int j = (int)round(v.pos.y), k = (int)round(v.pos.z);
                float a_, b_;
                float3 bary;
                ChCorner(code, a_, b_, bary);
                o.bary = bary;
                if (link < 0 || _ChShow.x <= 0) return o;
                ChWood w = ChainWood(link);
                ChSapOf p = ChainSap(link);
                if (p.grown <= 0) return o;
                float4 ends = ChainEnds(link);
                bool cap = j < 0 || j >= M;
                int ring = clamp(j + (int)b_, 0, M);
                // it grows from who is paid up to who pays
                float swell = ChSwell(ends.z), tip = 1 - p.grown, open = 0, key = p.key;
                float2 span = ChSpan(p, link, ChainLink(link), w, ends, sin(6.2831853 * (k + a_) / n), open);
                float t = max(ChRings(link, ring / (float)M), tip);
                bool sawn = t <= span.x && span.x > 0 || t >= span.y && span.y < 1;
                t = clamp(t, span.x, span.y);
                float thin = p.grown < 1 ? smoothstep(0, 0.12, t - tip) : 1;
                float3 d;
                float room;
                float4 q = ChHold(p, link, t, ends.xy, d, room);
                float wrist = lerp(ChWrist(p, q.w), 1, open), r = ChBreadth(p, link, w.thick, q.w, wrist, room) * thin;
                ChainClip(q.xyz, px);
                float least = CH_LEAST / px, even = max(r, least), cover = min(1, r / least);
            #if !defined(CH_LITE)
                if (v.pos.x < CH_AIRY && r * px < CH_FINEST) least = r = 0;
            #endif
                // what ends in the ground parts into the fingers of its root
                int2 who = (int2)LOAD_TEXTURE2D_LOD(_ChLink, int2(link, 1), 0).zw;
                float4 under = LOAD_TEXTURE2D_LOD(_ChSap, int2(who.x, 8), 0);
                float claw = 1 - 0.40 * under.y * smoothstep(1.6, 0.1, q.w / w.thick);
                float R = max(r * claw, least);
                // a crystal is not turned on a lathe: every joint a little broader or narrower
                if (ring > 0 && ring < M) R *= 1 + 0.18 * (ChHash(float2(ring + 0.5, key * 31)) - 0.5);
                // as bright at both ends as the wood it runs into
                float2 bright = float2(LOAD_TEXTURE2D_LOD(_ChSap, int2(who.x, 9), 0).w, LOAD_TEXTURE2D_LOD(_ChSap, int2(who.y, 9), 0).w);
                if (min(bright.x, bright.y) > 0) p.tone = lerp(bright.x, bright.y, smoothstep(0, p.whole, q.w));
                float broad = even * px / Pixel(), farAway = 1 - smoothstep(2.0, 4.0, broad);
                // a slight twist from piece to piece
                float twist = smoothstep(3, 7, broad) * (0.26 / n) * (ChHash(float2(key * 7, 3.5)) < 0.5 ? -1 : 1);
                float turn = Side(k + (int)a_, n, farAway, key) + twist * ring, ang = 6.2831853 * turn;
                float3 side = normalize(cross(d, p.hold)), back = cross(side, d), nn = side * cos(ang) + back * sin(ang);
                float3 at = q.xyz + nn * R;
                // and the thick ones are cut aslant at their joints
                if (ring > 0 && ring < M && !sawn) at += d * 0.40 * R * cos(ang + key * 40 + ring * 2.4) * smoothstep(4, 9, broad);
                // both ends come to a point, unless a stop has cut through there
                if (cap && (int)b_ == (j < 0 ? 0 : 1)) at = q.xyz + d * (j < 0 ? -1 : 1) * (sawn ? 0 : 1.15 * R);

                // ---- what is the same all over the face: whose it is, what runs on it
                float middle = (clamp(j, 0, M - 1) + 0.5) / M, tc = clamp(max(ChRings(link, middle), tip), span.x, span.y);
                float3 dc;
                float rc;
                float4 c = ChHold(p, link, tc, ends.xy, dc, rc);
                float3 sc = normalize(cross(dc, p.hold)), bc = cross(sc, dc), eye = normalize(eyeAt - c.xyz);
                float mid = (farAway > 0.5 ? (floor((k + 0.5) * 3.0 / n) + 0.5) / 3.0 : (k + 0.5) / n) + twist * (j + 0.5);
                float joint = cap ? 0.40 : 0.18;
                Faces(o, code, k, n, farAway, w.works, mid, sc, bc, eye, joint, joint);
                // (a face has two halves of its own tone where the piece is twisted: the diagonal cut)
                o.face.y = ChHash(float2(k + 0.5 + 0.37 * (code / 3), j + 13 + key * 37));
                // seen from far, faces of their own tone would only be a restless pattern: they draw together
                o.face.y = lerp(0.55, o.face.y, lerp(0.3, 1, smoothstep(2.5, 9, broad)));
                float flow = ChFlow(p.flow, tc) * (p.grown < 1 ? smoothstep(0.10, 0.35, tc - tip) : 1), shine = ChShine(p, link);
                float3 nm = sc * cos(6.2831853 * mid) + bc * sin(6.2831853 * mid), flat_ = normalize(eye - dc * dot(eye, dc));
                if (p.band > 0 && shine * flow > 0.004 && !cap && dot(nm, eye) > -0.15)
                {
                    // the money falls toward who is paid: one face lights as the one above goes out. A broader stream lights more of them
                    float own = ChHash(float2(key + 0.5, 17.5)), lane = ChHash(float2(k + 0.5, key + 3));
                    float ph = (c.w / swell + p.fallen) * (3 + floor(own * 2)) / 3 + own * 5 + 0.22 * (lane - 0.5), id = floor(ph), f = ph - id;
                    float pulse = (0.45 + 0.8 * ChHash(float2(id + 0.5, key + 47))) * smoothstep(0, 0.34, f) * pow(max(0, 1 - f), 2.0) * 3.0;
                    float band = max(min(p.band, 1.02 * w.thick) * min(1, wrist), 1.2 / px), x = r * dot(nm, cross(dc, flat_)) / band;
                    float much = 3.2 * shine * flow / max(wrist, 0.32) * smoothstep(0.2, 1.4, min(c.w, p.whole - c.w) / max(w.thick, 1e-5));
                    o.face.z = (0.04 + pulse) * exp(-0.9 * x * x) * much;
                    ChSapOf s = (ChSapOf)0;
                    s.sap = p.sap;
                    o.face.w = ChSide(s, x);
                }

                o.at = TransformObjectToWorld(at);
                o.positionCS = ChainClip(at, px);
                o.light = float4(w.light * p.tone * ChHaze(o.positionCS.w) * Deep(q.y), lerp(p.dry.x, p.dry.y, tc), cover, 0);
                return o;
            #endif
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = _WorldSpaceCameraPos, n = WhyFacetNormal(i.at, eye);
                float tone = 0.07 + WhyFacetTone(n, i.at, eye, i.face.y, 0.3) * (0.45 + 1.1 * i.face.y) + 0.16 * i.face.y * i.face.y;
                float edge = WhyFacetEdge(i.bary, i.turns, 0.85, 0.06);
                float light = i.light.x;
                if (i.light.w > 0.5)
                {
                    // steel: grey, its faces bright where they look to the light
                    float3 c = CH_STEEL * (0.06 + 0.55 * tone + 0.6 * edge) * light;
                    return half4(c + pow(saturate(dot(reflect(normalize(i.at - eye), n), WHY_FACET_LAMP)), 12) * 0.5 * light, 1);
                }

                float lit = i.face.z, dry = i.light.y;
                // money that runs: the face keeps its own colour and grows brighter; its sides show the colour of the work that is paid
                float3 tier = ChTier((int)(i.face.x + 0.5));
                tier = ChFaded(tier, min(light, lerp(1, 0.1, dry)));
                float3 c = WhyFacetLight(tier, max(tone, 0.40 * min(lit, 1)), edge, min(lit, 2) * 0.75) * CH_SEEN * light * lerp(1, 0.40, dry);
                c += ChTier((int)(i.face.w + 0.5)) * edge * smoothstep(0.15, 0.9, lit) * 0.75 * CH_SEEN * light;
                return half4(c * i.light.z, 1);
            }
            ENDHLSL
        }
    }
}
