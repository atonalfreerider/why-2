// The wood of the tree. A limb runs from what is needed up to what needs it, as thick as all the leaves it carries; its bark is made of
// strands of fibres, each in the colour of what it is made of; where nobody can go round who delivers it is drawn together to a wrist.
// What is paid falls under the bark, seen through its folds. Knots, twigs and roots are of the same wood; a ring of steel stands where
// a state can close the way.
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

            float4 _ChRing[8];  // the necks with a ring: link, place along it, how much of it is there

            // pixels half the thinnest tube is broad; what is finer is darker
            #define CH_LEAST 0.75

            // how much brighter the wood round the brightest sap is lit by it
            #define CH_WITHIN 0.62

            struct Attributes
            {
                float3 pos : POSITION;      // a limb: slot, place along it (0 at who pays, 1 at who is paid; beyond both: its round end), turn round it. A part: the middle of its lobe
                #if defined(CH_PARTS)
                float4 part : TEXCOORD0;    // node, what (0 knot, 1 twig, 2 root, 3 ring), place along it, turn round it
                float4 more : TEXCOORD1;    // which of them, how many there are, its part of the wood, chance
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 normal : TEXCOORD0;                  // w: turn round it
                float4 side : TEXCOORD1;                    // toward greater turns; w: units along it
                float4 place : TEXCOORD2;                   // w: light, little when it has stepped back
                float4 here : TEXCOORD3;                    // half its breadth, units across from the middle of the side we see, whether it faces us, how far it is drawn together (a part: from which level on its strands have their own colour)
                float4 runs : TEXCOORD4;                    // how much sap runs, how dry it is, pixels of a unit, how much of its light reaches us
                nointerpolation float4 wood : TEXCOORD5;    // what it is made of: matter, life; pixels of a unit for the limb as a whole, where it is thinnest; half its breadth where nothing draws it together
                nointerpolation float4 sap : TEXCOORD6;     // what is paid for: matter, life; units from end to end; half the breadth of the money
                nointerpolation float4 fall : TEXCOORD7;    // how far its drops have fallen, its own chance, how much larger all is, how bright its sap is
                nointerpolation float4 joins : TEXCOORD8;   // what the wood is made of that it runs into: at its top, at its foot (matter, life)
                #if !defined(CH_LITE)
                float3 low : TEXCOORD9;                     // where it lies round the middle of the limb whose strands run on into it, in units of half the breadth of that; units along that limb (ChJoint)
                nointerpolation float4 under : TEXCOORD10;  // of that limb: its chance, half its breadth, what it is made of (matter, life)
                nointerpolation float4 joint : TEXCOORD11;  // units along that limb to where it ends, how much of all this is there, pixels as in wood, how many units its strands run on at most (less than 0: down from its foot)
                #endif
                float3 lit : TEXCOORD12;                    // how much brighter its sap makes the wood round it; the same of the sap in that limb, and half how broad this is
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // the surface of a tube round q along d at this turn; hold: from where the turns are counted; end: 0 on its side, to 1 on its round end, which
            // is as high as the tube is broad, times tall
            void Tube(inout Varyings o, float3 q, float3 d, float3 hold, float turn, float r, float s, float end, float ahead, float tall)
            {
                float3 side = normalize(cross(d, hold)), back = cross(side, d), eye = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - q);
                eye = normalize(eye - d * dot(eye, d));
                float a = 6.2831853 * turn, ca = cos(a), sa = sin(a), across = cos(1.5707963 * end), on = sin(1.5707963 * end);
                float3 n = side * ca + back * sa, up = n * across * tall + d * ahead * on * on;
                o.here.y = r * dot(n, cross(d, eye)) * across;
                o.here.z = dot(n, eye);
                o.normal = float4(normalize(up), turn);
                o.side = float4(back * ca - side * sa, s - ahead * r * tall * on);
                o.place.xyz = q + (n * across + d * ahead * on * tall) * r;
                o.positionCS = ChainClip(o.place.xyz, o.runs.z);
                o.here.x = r;
            }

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

            // how much brighter the wood of a limb is made by the sap in it, s units along it; strong: how bright that is, and how much of it runs
            float ChWithin(ChSapOf p, float s, float strong, float wrist, float swell)
            {
                return CH_WITHIN * CH_GAIN * strong / max(wrist, 0.32) * (0.18 + ChHalo(p, s, p.key, swell).x);
            }

            #if !defined(CH_LITE)
            // the strands of another limb run on into this wood. at: where it lies round the middle of that limb, units; along: how many units along it;
            // run: how many units they go on at most; its sap goes on under them, but is seen no more
            void Joins(inout Varyings o, ChJoint j, ChSapOf p, float2 at, float along, float run)
            {
                float thick = ChainWood(j.limb).thick, px, wrist = ChWrist(p, j.from);
                o.low = float3(at / thick, along);
                o.lit.yz = float2(ChWithin(p, along, ChShine(p, j.limb) * ChFlow(p.flow, j.from > 0 ? 0 : 1) * j.much, wrist, ChSwell(ChainEnds(j.limb).z)), min(p.band, 1.02 * thick) * wrist);
                o.under = float4(p.key, thick, p.wood.xy);
                ChainClip(LOAD_TEXTURE2D_LOD(_ChWay, int2((int)(0.5 * _ChSize.z), j.limb), 0).xyz, px);
                o.joint = float4(j.from, j.much, px * min(1, min(0.74 * p.tip, 1.10 * p.root)), run);
            }

            // where a place lies round the middle of the limb that ends there. q: seen from our own middle, units; side, back: from where our turns are counted; half_: half our breadth
            float2 Round(ChJoint j, float3 q, float3 side, float3 back, float half_)
            {
                float a = 6.2831853 * j.turn, ca = cos(a), sa = sin(a);
                float2 p = float2(dot(q, side), dot(q, back));
                return j.off * half_ + float2(ca * p.x + sa * p.y, ca * p.y - sa * p.x);
            }
            #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = float4(0, 0, -10, 1);
                o.runs.w = 1;
                float px;
            #if defined(CH_PARTS)
                int i = (int)(v.part.x + 0.5), what = (int)(v.part.y + 0.5);
                float t = v.part.z;
                if (_ChShow.x <= 0) return o;
                if (what == 3)
                {
                    // a cuff of plain steel, round in its cut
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
                    float scale = max(1, min(_ScreenParams.x, _ScreenParams.y) / 1080), a = 6.2831853 * t, b = 6.2831853 * v.part.w;
                    float tall = max(0.020 * swell + 0.22 * r, 2.4 * scale / px), wall = max(0.007 * swell + 0.05 * r, 1.0 * scale / px), out_ = max(r * 1.09, 1.8 * scale / px) + wall * 0.6;
                    float3 side = normalize(cross(d, p.hold)), back = cross(side, d), n = side * cos(a) + back * sin(a);
                    float2 cut = float2(cos(b), sin(b));
                    cut = sign(cut) * pow(abs(cut), 0.75);
                    o.normal = float4(normalize(n * cut.x / wall + d * cut.y / tall), 2);
                    o.place = float4(q.xyz + (n * (out_ + wall * cut.x) + d * tall * cut.y) * ring.z, ChainWood(link).light);
                    o.positionCS = ChainClip(o.place.xyz, o.runs.z);
                    o.place.w *= ChHaze(o.positionCS.w);
                    o.fall.y = -1;
                    return o;
                }

                ChNode n = ChainNode(i);
                float4 foot = ChainFoot(i), leaves = ChainLeaves(i);
                float2 grain = ChainGrain(i);
                float light = lerp(1, lerp(0.2, 1, saturate((n.glow - 0.085) / 0.8)), _ChLeaf.y);
                float4 there = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 8), 0);
                float here = there.x;
                float4 runs = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 9), 0);
                // what a stop has cut out of the tree has no twigs and no joint, only its roots; and what earns nothing any more is as grey as a dry limb
                if (what != 2) here *= 1 - ChainCut(i);
                o.runs.y = 1 - min(n.made, n.paid);
                if (what == 0) here *= lerp(1, 0.6, o.runs.y);
                if (n.reach <= 1e-4 && foot.w <= 1e-4 || here <= 0.02) return o;
                float3 q, w, hold = float3(0.2, 0, 0.98);
                o.joins = there.zwzw;
                o.sap.z = 1000;
                float meet = LOAD_TEXTURE2D_LOD(_ChSap, int2(i, 6), 0).x, r, turn = v.part.w, s = 0, end = 0, ahead = 0, tall = 1;
                // where it leaves the limb whose bark runs on into it: its middle there, which way it goes there, half its breadth, units along it
                float3 goes = normalize(runs.xyz + float3(0, -1e-5, 0)), begin = foot.xyz, first = goes;
                float broad = 0, past = 0;
                if (what == 0)
                {
                    // where its limbs meet: as thick as the thickest of them is there, so that it only fills what they leave open, and longer the way
                    // its wood runs; its bark goes on from the limb under it. In the ground it lies hidden between the fingers of its root
                    r = here * max(meet * lerp(1, 0.68, there.y), there.y * 1.35 * foot.w / sqrt(clamp(round(3 + 42 * foot.w), 3, 8)));
                    if (r < 0.002) return o;
                    q = foot.xyz;
                    w = runs.xyz;
                    if (abs(w.z) > 0.75 * length(w)) hold = float3(0.98, 0, 0.2);
                    light *= runs.w;
                    ahead = t < 0.5 ? -1 : 1;
                    end = abs(2 * t - 1);
                    tall = lerp(1.25, 1, there.y);
                    o.wood = float4(there.zw, 1 - there.z - there.w, r);
                    o.here.w = 2;
                }
                else if (what == 1)
                {
                    float3 e = n.at + v.pos * float3(n.reach, n.tall, n.reach), m = foot.xyz + (e - foot.xyz) * float3(0.55, 0.35, 0.55);
                    // where the crown stands aside from its limb they run on together until they are under it
                    m = lerp(m, n.at - float3(0, 1.1 * n.tall, 0) + 0.2 * (e - n.at), smoothstep(1.4, 2.2, length(n.at - foot.xyz) / max(n.tall, 1e-3)));
                    q = (1 - t) * (1 - t) * foot.xyz + 2 * t * (1 - t) * m + t * t * e;
                    w = 2 * (1 - t) * (m - foot.xyz) + 2 * t * (e - m);
                    float own = grain.y * sqrt(max(0, leaves.x)) * v.more.z, much = here * saturate(20 * leaves.x * v.more.z);
                    if (own * much <= 1e-5) return o;
                    // among its leaves it ends in a point
                    r = t > 0.999 ? 0 : (own * (1.15 - 0.80 * t) + 0.001) * much;
                    s = t * length(e - foot.xyz);
                    first = m - foot.xyz;
                    broad = own;
                    past = s;
                    light *= runs.w;
                    o.wood = float4(n.works, own + 0.001);
                }
                else
                {
                    // a root ends as a claw: its wood parts into fingers, thinner and thinner into the rock; some fork on the way
                    here *= there.y;
                    if (here <= 0.02) return o;
                    Finger e;
                    float chance = v.more.w, its = floor(chance + 0.001), k = max(foot.w, 1.06 * meet), far = min(0.30 + 2.6 * k, 0.06 + 14 * k) * lerp(0.75, 1.25, ChHash(float2(its, 2)));
                    e.index = v.more.x;
                    e.at = foot.xyz;
                    e.way = goes;
                    e.thick = 1.06 * meet;
                    e.reach = n.reach;
                    // they fan out round the way it goes, but never up again
                    float f = (v.more.x + 0.5) / v.more.y * 2 - 1, bent = f * 1.3 + 0.32 * (ChHash(float2(its, 1)) - 0.5);
                    float3 down = normalize(e.way + float3(0, -0.75, 0)), beside = normalize(cross(down, float3(0, 1e-3, 1)));
                    e.d = down * cos(bent) + beside * sin(bent);
                    e.d = normalize(float3(e.d.x, min(e.d.y, -0.14), e.d.z + lerp(-0.8, 0.8, ChHash(float2(its, 3)))));
                    e.off = (e.d - e.way * dot(e.d, e.way)) * 0.62 * e.thick;
                    e.far = far * (1 - 0.35 * abs(f));
                    float own = 1.22 * k / sqrt(v.more.y), u = t, fork = 0, from = 0;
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
                    s = u * (far + n.reach);
                    begin = Along(e, 0.18, 0, 0);
                    first = Along(e, 0.21, 0, 0) - Along(e, 0.15, 0, 0);
                    broad = 0.9 * own;
                    past = s - 0.18 * (far + n.reach);
                    light *= runs.w;
                    o.runs.w = lerp(1, 0.40, u * u);
                    o.wood = float4(there.zw, 1 - there.z - there.w, own + 0.0012);
                }

                ChainClip(foot.xyz, o.wood.z);
                o.wood.z *= what == 0 ? 1 : 0.6;
                ChainClip(q, px);
                float least = CH_LEAST / px;
                o.runs.w *= min(1, r / least);
                r = max(r, least);
                o.fall = float4(0, 31 * v.more.x + i + 0.37, 1, 0);
                Tube(o, q, normalize(w + 1e-6), hold, turn, r, s, end, ahead, tall);
                o.place.w = light;
                o.runs.w *= ChHaze(o.positionCS.w) * Deep(q.y);
            #if !defined(CH_LITE)
                // the bark of its limb goes on over the knot, and along each twig and each finger of the root from where that leaves the limb
                ChJoint j = ChainJoint(i, 12);
                if (j.much > 0.01 && (what == 0 || o.wood.w * o.wood.z > 1.5))
                {
                    ChSapOf p = ChainSap(j.limb);
                    float3 from = o.place.xyz - foot.xyz, side;
                    if (what == 0) past = dot(from, goes);
                    else
                    {
                        side = normalize(cross(first, hold));
                        from = begin - foot.xyz + broad * (side * cos(6.2831853 * turn) + normalize(cross(side, first)) * sin(6.2831853 * turn));
                    }

                    if (there.y > 0.5) hold = p.hold;
                    else hold = abs(goes.z) > 0.75 ? float3(0.98, 0, 0.2) : float3(0.2, 0, 0.98);
                    side = normalize(cross(goes, hold));
                    Joins(o, j, p, Round(j, from, side, cross(side, goes), meet), j.from + (what == 1 ? past : -past), what == 0 ? 1000 : what == 1 ? 5 * meet : -4 * meet);
                    // what falls there comes down through its twigs, through the knot, and at the very foot into the root
                    if (what > 0) o.lit.yz = float2(0.6 * o.lit.y * exp(-s / (4 * meet)), r);
                }
            #endif
                return o;
            #else
                int link = ChainSlot(v.pos.x);
                if (link < 0 || _ChShow.x <= 0) return o;
                ChWood w = ChainWood(link);
                ChSapOf p = ChainSap(link);
                if (p.grown <= 0) return o;
                float4 ends = ChainEnds(link);
                // it grows from who is paid up to who pays
                float swell = ChSwell(ends.z), tip = 1 - p.grown, t = max(ChRings(link, saturate(v.pos.y)), tip), thin = p.grown < 1 ? smoothstep(0, 0.12, t - tip) : 1, open = 0;
                float2 span = ChSpan(p, link, ChainLink(link), w, ends, sin(6.2831853 * v.pos.z), open);
                bool sawn = t <= span.x && span.x > 0 || t >= span.y && span.y < 1;
                t = clamp(t, span.x, span.y);
                float3 d;
                float room;
                float4 q = ChHold(p, link, t, ends.xy, d, room);
                float wrist = lerp(ChWrist(p, q.w), 1, open), r = ChBreadth(p, link, w.thick, q.w, wrist, room) * thin;
                ChainClip(q.xyz, px);
                float least = CH_LEAST / px, even = max(r, least);
                // even where it runs into another one
                r *= 1 + ChRelief(ChWind(v.pos.z, q.w, p.key), w.thick, p.key) * saturate(q.w / (2.5 * w.thick)) * saturate((p.whole - q.w) / (2.5 * w.thick));
                o.runs.w = min(1, r / least);
            #if !defined(CH_LITE)
                if (v.pos.x < CH_AIRY && r * px < CH_FINEST) least = r = 0;
            #endif
                int2 who = (int2)LOAD_TEXTURE2D_LOD(_ChLink, int2(link, 1), 0).zw;
                float4 under = LOAD_TEXTURE2D_LOD(_ChSap, int2(who.x, 8), 0), over = LOAD_TEXTURE2D_LOD(_ChSap, int2(who.y, 8), 0);
                o.joins = float4(over.zw, under.zw);
                // what ends in the ground parts into the fingers of its root
                float claw = 1 - 0.40 * under.y * smoothstep(1.6, 0.1, q.w / w.thick), tall = 1;
                r *= claw;
                even *= claw;
                // as bright at both ends as the wood it runs into
                float2 bright = float2(LOAD_TEXTURE2D_LOD(_ChSap, int2(who.x, 9), 0).w, LOAD_TEXTURE2D_LOD(_ChSap, int2(who.y, 9), 0).w);
                if (min(bright.x, bright.y) > 0) p.tone = lerp(bright.x, bright.y, smoothstep(0, p.whole, q.w));
                Tube(o, q.xyz, d, p.hold, v.pos.z, max(r, least), q.w, sawn ? 0 : v.pos.y < 0 ? -v.pos.y : max(0, v.pos.y - 1), v.pos.y < 0 ? -1 : 1, tall);
                o.place.w = w.light * p.tone;
                o.runs.w *= ChHaze(o.positionCS.w) * Deep(q.y);
                o.here.x = even;
                o.here.w = wrist;
                o.wood = float4(p.wood, w.thick);
                ChainClip(LOAD_TEXTURE2D_LOD(_ChWay, int2((int)(0.5 * _ChSize.z), link), 0).xyz, o.wood.z);
                o.wood.z *= min(1, min(0.74 * p.tip, 1.10 * p.root));
                o.sap = float4(p.sap.xy, p.whole, p.band);
                o.fall = float4(p.fallen, p.key, swell, ChShine(p, link));
                // the sap follows the wood as it grows
                o.runs.x = ChFlow(p.flow, t) * (p.grown < 1 ? smoothstep(0.10, 0.35, t - tip) : 1);
                o.runs.y = lerp(p.dry.x, p.dry.y, t);
                o.lit.x = ChWithin(p, q.w, o.fall.w * o.runs.x, wrist, swell);
            #if !defined(CH_LITE)
                ChJoint j = ChainJoint(link, 11);
                if (j.much > 0.01 && v.pos.y > 0.2 && o.wood.z * w.thick > 1.5)
                {
                    float a = 6.2831853 * (v.pos.z - j.turn);
                    Joins(o, j, ChainSap(j.limb), (j.off + float2(cos(a), sin(a))) * o.here.x, j.from + o.side.w, min(3.4 * w.thick, 0.35 * p.whole));
                }
            #endif
                return o;
            #endif
            }

            // the light of day on bark: softer than on leaves, it comes from all sides a little
            float ChBarkDay(float3 n, float3 v)
            {
                float up = max(0, dot(n, CH_LAMP)), rim = 1 - abs(dot(n, v));
                return 0.19 + 1.05 * up * up + 0.60 * rim * rim * rim;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v = normalize(TransformWorldToObject(_WorldSpaceCameraPos) - i.place.xyz), n = normalize(i.normal.xyz);
                float light = i.place.w, key = i.fall.y, pixels = i.runs.z;
            #if defined(CH_PARTS)
                if (key < 0)
                {
                    // steel: grey, with one long gleam
                    float up = saturate(dot(n, CH_LAMP)), gleam = pow(saturate(dot(n, normalize(CH_LAMP + v))), 18);
                    return half4(CH_STEEL * (0.05 + 0.34 * up + 0.75 * gleam) * light, 1);
                }
            #endif
                float s = i.side.w, thick = i.wood.w, u = ChWind(i.normal.w, s, key);
                float3 side = normalize(i.side.xyz), d = cross(n, side);
                // what a pixel covers round the limb and along it: reckoned, for differences between neighbours jump from triangle to triangle
                float wide = 1 / (6.2831853 * max(i.here.x * pixels, 0.5) * max(abs(i.here.z), 0.04)), far = 1 / (pixels * sqrt(max(0.003, 1 - dot(d, v) * dot(d, v) / max(dot(d, d), 1e-4))));
                ChDyeOf dye;
                dye.own = i.wood.xy;
                dye.over = i.joins.xy;
                dye.under = i.joins.zw;
                dye.ends = max(0, float2(i.sap.z - s, s)) / max(thick, 1e-5);
            #if defined(CH_PARTS)
                dye.first = (int)(i.here.w + 0.5);
            #else
                dye.first = 0;
            #endif
                float2 facing = float2(i.here.z, -i.here.y / max(i.here.x, 1e-5));
                ChBarkOf b = (ChBarkOf)0;
                float theirs = 0;
            #if !defined(CH_LITE)
                if (i.joint.y > 0)
                {
                    // the strands of another limb, that far, and its own between them
                    float beside = max(length(i.low.xy), 0.1), run = abs(i.joint.w), past = (i.low.z - i.joint.x) * (i.joint.w < 0 ? -1 : 1), slope;
                    float its = ChWind(atan2(i.low.y, i.low.x) / 6.2831853, i.low.z, i.under.x), about = 1 / (6.2831853 * max(beside * i.under.y * pixels, 0.5) * max(abs(i.here.z), 0.04));
                #if defined(CH_PARTS)
                    // each strand of the twig or of the finger begins at a place of its own
                    float tooth = lerp(ChTooth(u, thick, key, 3, slope), ChTooth(u, thick, key, 6, slope), smoothstep(30, 50, 6.2831853 * i.here.x * pixels)), edge = wide;
                #else
                    float tooth = ChTooth(its, i.under.y, i.under.x, 3, slope), edge = about;
                #endif
                    float ends = tooth * run * i.joint.y - past - 2 * i.under.y * (1 - i.joint.y);
                    theirs = run > 100 ? step(0.5, i.joint.y) : saturate(0.5 + ends / (far + 0.5 * slope * run * edge));
                    if (theirs > 0)
                    {
                        ChDyeOf goes = (ChDyeOf)0;
                        goes.own = i.under.zw;
                        goes.over = goes.under = i.joins.zw;
                        goes.ends = float2(0, 1000);
                        b = ChBark(its, i.low.z, i.under.y, goes, i.under.x, about, far, pixels * beside, i.joint.z, facing);
                    }
                }
            #endif
                if (theirs < 1)
                {
                    ChBarkOf a = ChBark(u, s, thick, dye, key, wide, far, pixels * i.here.x / max(thick, 1e-5), i.wood.z, facing);
                    b.tier = lerp(a.tier, b.tier, theirs);
                    b.tone = lerp(a.tone, b.tone, theirs);
                    b.lean = lerp(a.lean, b.lean, theirs);
                }

                float3 bent = normalize(n + side * b.lean * 0.55);
                float3 tier = b.tier;
                float4 falls = 0;
                float much = 0, within = 0;
            #if !defined(CH_LITE)
                // the light of the sap in the limb whose strands run on into it
                float lit = i.joint.y > 0 ? i.lit.y * exp(-0.35 * i.here.y * i.here.y / max(i.lit.z * i.lit.z, 1e-9)) * smoothstep(1.3, 2.6, i.here.x * pixels) : 0;
            #endif
            #if !defined(CH_PARTS)
                if (i.sap.w > 0 && i.fall.w * i.runs.x > 0.004 && i.here.z > 0)
                {
                    ChSapOf o = (ChSapOf)0;
                    o.fallen = i.fall.x;
                    o.band = i.sap.w;
                    o.sap = float3(i.sap.xy, 1 - i.sap.x - i.sap.y);
                    // it comes out from under the bark where limbs meet and goes under it again, each thread at a place of its own
                    float bare = smoothstep(0.3, 1.8, min(s, i.sap.z - s) / thick - 1.6 * ChDrift(24 * u, key + 5));
                    much = CH_GAIN * i.fall.w * i.runs.x / max(i.here.w, 0.32);
                    falls = ChStream(o, u, s, i.here.y, i.here.x, thick, i.here.w, key, i.fall.z, pixels);
                    float band = max(min(o.band, 1.02 * thick) * min(1, i.here.w), 1.2 / pixels);
                    within = i.lit.x * exp(-0.35 * i.here.y * i.here.y / (band * band)) * smoothstep(1.3, 2.6, i.here.x * pixels);
                    much *= bare;
                    // the wood under the band takes the colour of the light: no two are ever mixed
                    if (falls.w >= 0 && bare > 0.5) tier = ChTier((int)(falls.w + 0.5));
                }
                #if !defined(CH_LITE)
                if (i.joint.y > 0) within = lerp(within, lit, i.joint.y * smoothstep(1, 0, (i.low.z - i.joint.x) / i.joint.w));
                #endif
            #elif !defined(CH_LITE)
                within = lit;
            #endif
                float3 c = ChFaded(tier, min(light, lerp(1, 0.1, i.runs.y))) * ChBarkDay(bent, v) * b.tone * CH_BARK * light * lerp(1, 0.40, i.runs.y) + 0.0016 * light;
                // the wood round it is lit from within
                c *= 1 + within;
                // on wood of another colour the brighter of the two is seen, on its own both
                float3 sap = ChLight(falls.y, falls.x * much) * light, its_ = ChTier((int)(falls.y + 0.5));
                float strong = max(sap.x, max(sap.y, sap.z)) / max(max(c.x, max(c.y, c.z)), 1e-4), other = saturate(4 * length(tier - its_));
                c = lerp(c * (1 - saturate(1.5 * falls.x * much)) + sap, lerp(c, sap, smoothstep(0.6, 1.5, strong)), other);
                return half4(c * i.runs.w, 1);
            }
            ENDHLSL
        }
    }
}
