// The power lens: a state's wall round its land (points of light under a crisp rim), its soldiers on the wall and at sea and
// the people who pass its gates (FR_LIGHT), the ships that carry goods along the sea roads (FR_SHIP), and the stepping stones
// between two states (FR_STONE). Light is added; a body dims what lies behind it (premultiplied).
Shader "Why/FrWall"
{
    Properties
    {
        _Show ("Shown, then what each part needs", Vector) = (0, 0, 0, 0)
        _Picked ("The move that is picked", Vector) = (0, 0, 0, 0)
        _Ghost ("What the land hides, seen through it", Float) = 0
        _Road ("Roads on the water: a row each, x z half width light", 2D) = "black" {}
        _Shore ("Outlines: u v, height of the wall there 0..1, -", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Z test", Float) = 4
        _ZWrite ("Hides what comes after it", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WhyFrontier.hlsl"

            // the state and all that is its own: walls, soldiers, warheads, the stones of a move; and the same under the sea
            // a middle grey, never white: white is being seen
            #define STEEL (FR_STEEL * 0.58)
            #define SOLDIER (FR_STEEL * 0.62)
            #define DROWNED float3(0.105, 0.135, 0.185)
            #define DARK float3(0.010, 0.015, 0.024)
            #define TOWER 0.30
            #define WAYS 96
            // the pieces of a stone: its side, its top, the ripple when it is laid, the light that walks the path
            #define SIDE 0
            #define TOP 1
            #define RIPPLE 2
            #define WALKER 3
            #define THICK 0.36

            CBUFFER_START(UnityPerMaterial)
                float4 _Show;                 // shown 0..1. Walls: rim under other lenses, seen through the land, how far its gates are known. Lights: the same, seconds walked, seconds sailed. Ships: names, how far away, seconds sailed
                float4 _Picked;               // the move that is picked: its path, where along it, picked 0 or 1
                float4 _Road_TexelSize;
                float4 _Shore_TexelSize;
                float _Ghost;
                float _ZTest;
                float _ZWrite;
            CBUFFER_END

            TEXTURE2D_FLOAT(_Road);
            TEXTURE2D_FLOAT(_Shore);
            float4 _FrState[FR_TILES];    // a zone's wall: height in steps, brightness, the pulse of an alliance 0..1, -
            float4 _Force[FR_TILES];      // the share of the lights there is in the year shown: a tile's soldiers (x) and warheads (w), a zone's ships (z); a zone's light (y)
            float4 _Fleet[32];            // the middle of a fleet's round u, v, how brightly it is seen (FrontierFleets)
            float4 _Way[WAYS];            // a row of _Road. Ships: share of them shown, light, share that waits. Stones: light, how far the play has come 0..1, its seconds, fade
            float4 _Head[8];              // the light that walks a path of stones: where it is, its strength

            struct Attributes
            {
                float4 a : POSITION;
                float4 b : TEXCOORD0;
                float4 c : TEXCOORD1;
                float4 d : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 posCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float4 more : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Nothing(Varyings o)
            {
                o.posCS = float4(0, 0, -10, 1);
                return o;
            }

            // How far under a raised sea a height lies, 0..1.
            float Sunk(float y, float soft) { return saturate((FrHeight(_FrSea.x) - y) / max(soft, 1e-6)) * _FrSea.y; }

            // What everything here shares: gone at true height, in the haze and with the frontier.
            float Seen(float3 ws) { return (1 - _FrSea.z) * _FrShow.x * (1 - FrHaze(ws)); }

            // A mark of a size in pixels at a place, turned along a way on the ground.
            float4 Mark(float3 p, float2 way, float2 corner, float2 size, float nudge)
            {
                float4 cs = TransformWorldToHClip(TransformObjectToWorld(p));
                float2 scr = _ScreenParams.xy * 0.5, dir = float2(1, 0);
                if (dot(way, way) > 1e-12)
                {
                    float4 cn = TransformWorldToHClip(TransformObjectToWorld(p + float3(way.x, 0, way.y)));
                    dir = cn.xy / max(cn.w, 1e-5) * scr - cs.xy / max(cs.w, 1e-5) * scr;
                    dir /= max(length(dir), 1e-5);
                }
                cs.xy += (dir * corner.x * size.x + float2(-dir.y, dir.x) * corner.y * size.y) / scr * cs.w;
                #if UNITY_REVERSED_Z
                cs.z += nudge * cs.w;
                #else
                cs.z -= nudge * cs.w;
                #endif
                return cs;
            }

            // A road at a share of its length: x, z, half width, light; and which way it runs there.
            float4 Road(int row, float s, out float2 dir)
            {
                float n = _Road_TexelSize.z - 1, x = saturate(s) * n;
                int i = min((int)x, (int)n - 1);
                float4 a = LOAD_TEXTURE2D_LOD(_Road, int2(i, row), 0), b = LOAD_TEXTURE2D_LOD(_Road, int2(i + 1, row), 0);
                dir = b.xy - a.xy;
                dir /= max(length(dir), 1e-6);
                return lerp(a, b, x - i);
            }

            // One lattice of points on a surface, every second row half a cell on, the rows walking to and fro.
            float Lattice(float2 at, float2 cell, float2 px, float share)
            {
                float row = floor(at.y / cell.y), odd = row - 2 * floor(row * 0.5);
                float x = at.x / cell.x + 0.5 * odd + _FrShow.w * 0.045 * (odd * 2 - 1);
                float col = floor(x);
                uint h = FrBits((int)col, (int)row, 61u);
                float3 r = float3(h & 1023u, (h >> 10) & 1023u, (h >> 20) & 1023u) / 1023.0;
                float2 d = (float2(x - col, at.y / cell.y - row) - 0.5 - (r.xy - 0.5) * 0.55) * cell / px;
                float wake = 0.62 + 0.38 * sin(6.2832 * (r.x + _FrShow.w * (0.10 + 0.20 * r.y)));
                return step(r.z, share) * saturate(1.22 - 0.85 * dot(d, d)) * wake * (0.55 + 0.65 * r.z);
            }

            // Points a few pixels apart at every zoom and however the surface turns: two lattices each way, one twice as fine, crossing over.
            float Points(float2 at, float2 px, float share)
            {
                float2 l = log2(float2(2.2, 1.8) * px), up = ceil(l), part = up - l, fine = exp2(up);
                return part.x * part.y * Lattice(at, fine, px, share) + (1 - part.x) * part.y * Lattice(at, fine * float2(2, 1), px, share)
                    + part.x * (1 - part.y) * Lattice(at, fine * float2(1, 2), px, share) + (1 - part.x) * (1 - part.y) * Lattice(at, fine * 2, px, share);
            }

            float2 PixelsOf(float2 v) { return max(float2(length(float2(ddx(v.x), ddy(v.x))), length(float2(ddx(v.y), ddy(v.y)))), 1e-7); }

            // Someone seen from near: a head over shoulders, narrower to the feet, as the people of the lands. tall: half their height in pixels.
            float Person(float2 p, float tall)
            {
                float edge = 1.4 / max(tall, 1), along = saturate((p.y + 0.96) / 1.32), wide = lerp(0.115, 0.275, smoothstep(0, 0.80, along));
                float head = length((p - float2(0, 0.66)) * float2(1, 0.88)) - 0.165, body = length(float2(p.x, p.y - clamp(p.y, -0.96 + wide * 0.4, 0.36 - wide * 0.72))) - wide;
                return max(1 - smoothstep(-edge, edge, head), (1 - smoothstep(-edge, edge, body)) * lerp(0.42, 0.95, along));
            }

            #define BEAM 0.22

            // A ship seen from near, bow at +1: the line of her sides, rows of lights on a dark deck and the foam behind her. q: the square of her mark,
            // size: half her length in pixels. Her light, and how far she hides the water.
            float2 Ship(float2 q, float size, float2 rows, float full, float chance)
            {
                float2 p = float2((q.x - 0.52) / 0.46, q.y / 0.36);
                float bow = saturate((p.x - 0.2) / 0.8), wide = sqrt(saturate(1 - bow * bow));
                float deep = min(min(p.x + 1, 1 - p.x), (wide - abs(p.y)) * BEAM) * size;            // pixels inside her side
                float2 box = 2 * size * float2(1, BEAM) / rows, at = (p * 0.5 + 0.5) * rows;
                int2 cell = (int2)floor(at);
                int her = (int)(chance * 4001);
                float stands = saturate(0.30 * min(box.x, box.y) + 0.6 - length((at - cell - 0.5) * box)) * step(2, deep) * step(FrHash(cell.x + her, cell.y, 71u), full);
                float behind = saturate(0.08 - q.x), far = 0.16 + 0.55 * behind, off = (abs(q.y) - far) / 0.09;
                float foam = step(q.x, 0.08) * (1 - behind) * (0.35 * exp(-q.y * q.y / (far * far)) + 0.65 * exp(-off * off));
                float light = saturate(1.2 - abs(deep - 0.8)) + stands * (0.40 + 0.60 * FrHash(cell.x, cell.y + her, 72u)) + 0.9 * foam * Points(q * float2(2.2, 0.62) * size, 1, 0.75);
                return float2(light, 0.86 * saturate(deep + 0.3));
            }

            #if defined(FR_LIGHT)

            float4 Shore(uint k)
            {
                uint w = (uint)round(_Shore_TexelSize.z);
                return LOAD_TEXTURE2D_LOD(_Shore, int2(k % w, k / w), 0);
            }

            // a: kind (0 on the wall, 1 at sea, 2 warhead, 3 someone passing a gate), tile, zone, chance
            // b: on the wall: first point of its outline, points in it, where it stands, points a second
            //    at sea: which fleet, nothing, turn, phase; at a gate: its middle u, v, which way is out, half its width
            // c: at sea: half length and half width of the round, place in the group; at a gate: phase, passages a second, place across it, the tier they live from
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int kind = (int)round(v.a.x), tile = (int)round(v.a.y), zone = (int)round(kind == 1 ? v.a.z : _FrZone[(int)round(v.a.y)].x);
                float walked = _Show.z, sailed = _Show.w, chance = v.a.w;
                float4 q = _FrTile[tile], state = _FrState[zone];
                float2 uv, way = 0;
                float y = 0, there = 1, wake = 0.75 + 0.25 * sin(6.2832 * (chance * 7 + _FrShow.w * (0.10 + 0.16 * chance)));
                float3 col = SOLDIER;
                float hull = 0, near = 0, large = 0;
                if (kind == 1)
                {
                    // a group on its round: every ship keeps its place in it, bow to where the group is heading
                    float turn = sailed * (0.10 + 0.05 * v.b.w) + 6.2832 * v.b.w, sn, cs, s2, c2;
                    sincos(turn, sn, cs);
                    sincos(v.b.z, s2, c2);
                    float2 at = float2(v.c.x * cs, v.c.y * sn), go = float2(-v.c.x * sn, v.c.y * cs);
                    go = normalize(go + 1e-6);
                    at += go * v.c.z + float2(-go.y, go.x) * v.c.w + 0.0018 * float2(sin(sailed * 0.9 + 40 * chance), cos(sailed * 0.7 + 60 * chance));
                    float4 fleet = _Fleet[(uint)round(v.b.x)];
                    uv = fleet.xy + float2(at.x * c2 - at.y * s2, at.x * s2 + at.y * c2);
                    there = fleet.z;
                    way = float2(go.x * c2 - go.y * s2, go.x * s2 + go.y * c2) * 0.01;
                    y = FrHeight(_FrSea.x);
                }
                else if (kind == 3)
                {
                    // through the gate and on, or back in
                    float along = frac(v.c.x + walked * abs(v.c.y));
                    along = v.c.y < 0 ? 1 - along : along;
                    float2 outside = float2(cos(v.b.z), sin(v.b.z));
                    uv = v.b.xy + outside * lerp(-0.020, 0.15, along) + float2(-outside.y, outside.x) * v.b.w * v.c.z * lerp(0.75, 1.7, along * along);
                    there = smoothstep(0, 0.15, along) * smoothstep(1, 0.5, along);
                    y = 0.004;
                }
                else
                {
                    float n = v.b.y, x = v.b.z + walked * v.b.w;
                    x -= n * floor(x / n);
                    uint i = (uint)x, k0 = (uint)round(v.b.x) + i, k1 = i + 1.5 > n ? (uint)round(v.b.x) : k0 + 1;
                    float4 s = lerp(Shore(k0), Shore(k1), x - i);
                    uv = s.xy;
                    there = kind == 2 ? 1 : saturate(s.z * 3 - 1.5);
                    y = FrHeight(state.x + (kind == 2 ? 0.26 : 0));
                }
                float2 m = uv * q.w;
                float3 p = float3(q.x + m.x, y, q.y + m.y);
                float px = FrPixel(p), power;
                float2 size;
                if (kind == 2)
                {
                    float beat = 0.5 + 0.5 * sin(6.2832 * (_FrShow.w * 0.22 + chance));
                    size = 7.5;
                    power = 3.6 + 2.2 * beat;
                }
                else if (kind == 1)
                {
                    // from afar a point of light, from near a hull with its wake
                    float first = chance > 1 ? 1 : 0;
                    hull = 0.0078 * q.w / px;
                    large = smoothstep(12, 24, hull);
                    hull *= first > 0 ? 1.7 : 0.75 + 0.5 * frac(chance * 13.7);
                    near = smoothstep(1.5, 3.4, hull);
                    size = lerp(float2(2.05, 1.6) * (1 + 0.6 * first), float2(2.2 * hull, max(1.5, 0.62 * hull)), near);
                    power = (lerp(1.4, 1.5, near) + 0.7 * first) * (0.6 + 0.4 * wake);
                }
                else if (kind == 3)
                {
                    // seen once the gate itself is
                    there *= smoothstep(150, 320, 1 / px);
                    size = max(1.35, 0.0015 / px);
                    col = FrTierLight((int)round(v.c.w));
                    power = 2.6 * wake;
                }
                else
                {
                    p.y += 0.8 * px;
                    size = max(1.45, 0.0016 / px);
                    power = 1.8 * wake;
                }
                float2 corner = v.d.xy;
                if (kind == 0 || kind == 3)
                {
                    // from near a light is someone, who stands on their feet
                    near = saturate((size.y - 5) / 4);
                    corner.y = (corner.y + 0.94 * near) * _ProjectionParams.x;
                }
                // the first of a fleet stays longest
                if (kind < 3 && (chance < 1 ? frac(chance * 37.1) : 0.12) >= (kind == 0 ? _Force[tile].x : kind == 1 ? _Force[zone].z : _Force[tile].w)) return Nothing(o);
                float sunk = kind == 1 ? 0 : Sunk(y, 0.01);
                float vis = _Show.x * (kind == 3 ? state.y * _Show.y : _Force[zone].y) * there * Seen(TransformObjectToWorld(p)) * lerp(1, 0.16, sunk);
                if (vis <= 0.002) return Nothing(o);
                o.posCS = Mark(p, way, corner, size, 3e-4);
                o.color = float4(lerp(col, 2.4 * DROWNED, sunk * 0.7) * power * (1 + 0.6 * state.z), vis);
                o.uv = float4(v.d.xy, kind, near);
                o.more = float4(kind == 1 ? hull : size.y, frac(chance), large, 0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv.xy;
                float r2 = dot(q, q), a = saturate(1.35 - 1.35 * r2), kind = i.uv.z, near = i.uv.w, body = 0;
                float3 col = i.color.rgb;
                if (kind > 1.5 && kind < 2.5) a = exp(-r2 * 30) + 0.05 * saturate(1 - r2) * saturate(1 - r2);
                else if (kind > 0.5 && kind < 1.5)
                {
                    // a bright hull, and once she is large what stands on her deck
                    float2 hull = float2((q.x - 0.52) / 0.46, q.y / (0.62 - 0.3 * saturate(q.x)));
                    float behind = saturate((0.6 - q.x) / 1.55), wide = 0.18 + 0.5 * behind;
                    float2 ship = float2(saturate(1.4 - 1.4 * dot(hull, hull)) + 0.17 * (1 - behind) * (1 - behind) * step(q.x, 0.6) * exp(-q.y * q.y / (wide * wide)), 0);
                    if (i.more.z > 0) ship = lerp(ship, Ship(q, i.more.x, float2(6, 1), 0.75, i.more.y), i.more.z);
                    a = lerp(a, ship.x, near);
                    body = ship.y * near;
                }
                else if (near > 0)
                {
                    // the guard on the wall carries a lance
                    float lance = kind < 0.5 ? 0.7 * saturate(1.2 - abs(q.x - 0.37) * i.more.x) * step(-0.94, q.y) * step(q.y, 0.98) : 0;
                    a = lerp(a, max(Person(q, i.more.x), lance), near);
                    // the head of whoever passes a gate is blue, as every head
                    if (kind > 2.5) col = lerp(col, float3(0.10, 0.30, 1.0) * max(col.r, max(col.g, col.b)), near * step(0.45, q.y));
                }
                clip(a + body - 0.004);
                return float4(col * i.color.a * a, i.color.a * body);
            }

            #elif defined(FR_SHIP)

            // a: its road, where it was at the start 0..1, which way (1 or -1), place across the road 0..1
            // b: laps a second, chance, where it would wait 0..1 (-1: nowhere), length of the queue there
            // c: how far its sender looks ahead 0..1, the tier of what it carries, 1 for what needs no ship: software, advice
            // or, road -1, the mark at a strait. a: tile, u, v; b: where its name stands from near and from afar, pixels; c: ring 0, the line to the name 1
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p;
                if (v.a.x < -0.5)
                {
                    float4 q = _FrTile[(int)round(v.a.y)];
                    p = float3(q.x + v.a.z * q.w, FrHeight(_FrSea.x), q.y + v.a.w * q.w);
                    float shown = _Show.x * _Show.y * Seen(TransformObjectToWorld(p));
                    if (shown <= 0.002) return Nothing(o);
                    // the name stands beside the place at sea level 0, the ring floats
                    float4 name = TransformWorldToHClip(TransformObjectToWorld(float3(p.x, 0, p.z))), ring = TransformWorldToHClip(TransformObjectToWorld(p));
                    // a name that changes sides does it halfway
                    float afar = v.b.x * v.b.z < 0 ? step(0.5, _Show.z) : _Show.z;
                    float2 to = lerp(v.b.xy, v.b.zw, afar) * float2(1, _ProjectionParams.x), corner = v.d.xy * 9;
                    to += (name.xy / name.w - ring.xy / ring.w) * _ScreenParams.xy * 0.5;
                    if (v.c.x > 0.5)
                    {
                        float far = length(to);
                        float2 along = to / max(far, 1e-3);
                        // from the ring to where the name begins
                        corner = along * lerp(6.5, max(7, far - 4), v.d.x) + float2(-along.y, along.x) * v.d.y * 1.2;
                    }
                    o.posCS = Mark(p, 0, corner, 1, 0);
                    // like its name it stands before the land
                    #if UNITY_REVERSED_Z
                    o.posCS.z = 0.999 * o.posCS.w;
                    #else
                    o.posCS.z = -0.999 * o.posCS.w;
                    #endif
                    o.color = float4(STEEL * 1.25, shown);
                    o.uv = float4(v.d.xy, 1 + v.c.x, 0);
                    return o;
                }
                int row = (int)round(v.a.x);
                float4 way = _Way[row];
                float t = _Show.w, chance = v.b.y;
                if (way.y <= 0.002 || frac(chance * 61.7) >= way.x) return Nothing(o);
                float s = frac(v.a.y + t * v.b.x), wide = 1, sent = s;
                if (v.a.z < 0) s = 1 - s;
                if (v.b.z >= 0 && chance < way.z)
                {
                    // the strait is shut: most stay at home, some lie at anchor before it
                    if (frac(chance * 43.3) > 0.16) return Nothing(o);
                    s = v.b.z - v.a.z * v.b.w * frac(chance * 977) + 0.0006 * sin(t * 0.5 + 50 * chance);
                    wide = 1 + 2.6 * frac(chance * 311);
                }
                float2 dir;
                float4 r = Road(row, s, dir);
                dir *= v.a.z;
                // each side of the road has its direction; from afar no road is so thin that its colours would run into each other
                float2 at = r.xy + float2(dir.y, -dir.x) * max(r.z, 3.4 * FrDots() * FrPixel(float3(r.x, FrHeight(_FrSea.x), r.y))) * wide * v.a.w;
                p = float3(at.x, FrHeight(_FrSea.x), at.y);
                float px = FrPixel(p), hull = 0.0052 / px, near = smoothstep(4, 9, hull) * (1 - v.c.z);
                float2 size = lerp(float2(max(1.35, hull), max(0.85, hull * 0.24)), float2(2.2, 0.62) * hull, near);
                // what needs no ship is a spark that runs over the water
                if (v.c.z > 0.5) size = min(size, float2(9, 1.7));
                // brighter where the passage is narrow; a state that looks far lights its lanes to their end; from afar the first glance is the fleets'
                float power = (0.8 + 1.1 * frac(chance * 7.3)) * lerp(1.7, 1, saturate(r.z / 0.045 - 0.2)) * lerp(1, lerp(0.35, 1, v.c.x), smoothstep(0.25, 1, sent)) * lerp(0.4, 1, smoothstep(0.9, 3, hull));
                float vis = r.w * _Show.x * way.y * Seen(TransformObjectToWorld(p));
                if (vis <= 0.002) return Nothing(o);
                // a hair toward the eye and no more: what stands before a road hides it, or the ships sail over walls and coasts
                o.posCS = Mark(p, dir * 0.01, v.d.xy, size, 1e-4);
                o.color = float4(FrTierLight((int)round(v.c.y)) * power, vis);
                o.uv = float4(v.d.xy, 0, near);
                o.more = float4(hull, chance, 0, 0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv.xy), a = saturate(1.35 - 1.35 * r * r) * (0.65 + 0.35 * i.uv.x), body = 0;
                if (i.uv.z > 1.5) a = 0.42 * saturate(1.2 - abs(i.uv.y) * 1.2);
                else if (i.uv.z > 0.5) a = 0.95 * saturate(1.4 - abs(r * 9 - 5.2));
                else if (i.uv.w > 0)
                {
                    float2 ship = Ship(i.uv.xy, i.more.x, float2(9, 2), 0.92, i.more.y);
                    a = lerp(a, ship.x, i.uv.w);
                    body = ship.y * i.uv.w;
                }
                clip(a + body - 0.004);
                return float4(i.color.rgb * i.color.a * a, i.color.a * body);
            }

            #elif defined(FR_STONE)

            // How far out a stone reaches, 1 at most: no two are alike.
            float Edge(float way, float chance)
            {
                return 0.82 + 0.075 * sin(2 * way + 6.28 * chance) + 0.05 * sin(3 * way + 40 * chance) + 0.03 * sin(5 * way + 90 * chance);
            }

            // a: its path, where along it 0..1, side of the path -1 or 1, which piece
            // b: when it is laid 0..1 of the play, given 1 or withheld 0, chance, radius
            // d: corner; of its side: the angle, its foot 0 or its rim 1
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int row = (int)round(v.a.x);
                float4 way = _Way[row];
                float part = v.a.w, given = v.b.y, t = _FrShow.w;
                float age = (way.y - v.b.x) * way.z;                 // seconds since it was laid
                bool mine = _Picked.z > 0.5 && abs(v.a.x - _Picked.x) < 0.5 && abs(v.a.y - _Picked.y) < 1e-4;
                float light = way.x * way.w * _Show.x;
                bool walker = part > RIPPLE + 0.5, ripple = !walker && part > TOP + 0.5;
                if (light <= 0.002 || !walker && age < 0) return Nothing(o);
                float3 p;
                if (walker)
                {
                    p = _Head[row].xyz;
                    float seen = Seen(TransformObjectToWorld(p)) * light * _Head[row].w;
                    if (seen <= 0.002) return Nothing(o);
                    o.posCS = Mark(p, 0, v.d.xy, 11, 1e-3);
                    o.color = float4(SOLDIER, seen);
                    o.uv = float4(v.d.xy, part, 0);
                    return o;
                }
                if (ripple && mine) age = 2.4 * frac(t * 0.42);      // round the picked ones the water does not rest
                if (ripple && age > 4) return Nothing(o);
                float2 dir, corner = v.d.xy;
                float4 r = Road(row, v.a.y, dir);
                float big = v.b.w * (ripple ? 2.8 : 1), up = 1 - exp(-age * 5), high = 1;
                if (part < SIDE + 0.5)
                {
                    high = v.d.y;
                    corner = float2(cos(v.d.x), sin(v.d.x)) * Edge(v.d.x, v.b.z);
                }
                p.xz = r.xy + float2(dir.y, -dir.x) * r.z * v.a.z + corner * big;
                p.y = FrHeight(_FrSea.x) + (ripple || given < 0.25 ? 0.002 : max(0, 0.004 + high * THICK * v.b.w - (1 - up) * 0.06 + 0.0012 * sin(t * 1.1 + 40 * v.b.z)));
                float3 ws = TransformObjectToWorld(p);
                float vis = Seen(ws) * light;
                if (vis <= 0.002) return Nothing(o);
                float4 cs = TransformWorldToHClip(ws);
                #if UNITY_REVERSED_Z
                cs.z += 4e-4 * cs.w;
                #else
                cs.z -= 4e-4 * cs.w;
                #endif
                o.posCS = cs;
                o.color = float4(SOLDIER * (mine ? 1.5 : 1), vis);
                o.uv = float4(v.d.xy, part, v.b.z);
                // its side as the low sun of the land finds it
                o.more = float4(age, given, v.b.w, 0.5 + 0.5 * dot(normalize(corner + 1e-6), normalize(float2(-0.62, -0.38))));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.uv.xy;
                float part = i.uv.z, chance = i.uv.w, age = i.more.x, given = i.more.y;
                if (part < SIDE + 0.5)
                {
                    float2 at = q * float2(0.82, THICK) * i.more.z;
                    float light = Points(at, PixelsOf(at), 0.85) * (0.30 + 0.55 * i.more.w) * (1 + 1.8 * exp(-age * 1.3)) * lerp(0.45, 1, saturate(given * 2 - 1));
                    return float4((i.color.rgb * light + DARK) * i.color.a, 0.94 * i.color.a);
                }
                float r = length(q), w = max(length(float2(ddx(r), ddy(r))), 1e-5);
                float2 px = PixelsOf(q * i.more.z);
                if (part > RIPPLE + 0.5) return float4(i.color.rgb * i.color.a * (3.2 * exp(-r * r * 26) + 0.22 * saturate(1 - r) * saturate(1 - r)), 0);
                if (part > TOP + 0.5)
                {
                    float ring = saturate(1.3 - abs(r - 0.30 - age * 0.30) / w) * exp(-age * 1.7) * saturate(1.6 - 1.6 * r);
                    return float4(i.color.rgb * i.color.a * ring * lerp(0.7, 1.3, given), 0);
                }
                float way = atan2(q.y, q.x);
                float d = (r - Edge(way, chance)) / w;                                               // pixels outside its outline
                float rim = saturate(1.35 - abs(d + 0.6)), inside = saturate(0.5 - d);
                if (given < 0.25)
                {
                    // where a stone should lie: a broken ring round dark water, brighter where it is only a few pixels wide
                    float dash = smoothstep(0.42, 0.52, abs(frac(way * 1.1141 + chance) - 0.5) * 2);
                    return float4(i.color.rgb * i.color.a * rim * dash * (lerp(0.26, 0.62, saturate(16 * w - 0.3)) + 1.1 * exp(-age * 1.4)), inside * 0.74 * i.color.a);
                }
                float grain = Points(q * i.more.z, px, 0.88) * inside * (0.62 + 0.5 * (1 - r));
                float light = (1.05 * rim + 1.15 * grain + 0.06 * inside) * (1 + 1.8 * exp(-age * 1.3)) * lerp(0.45, 1, saturate(given * 2 - 1));
                return float4((i.color.rgb * light + DARK * inside) * i.color.a, inside * 0.94 * i.color.a);
            }

            #else

            // a: tile, u, v, top of the wall (1) or its foot (0)
            // b: length along the outline, zone, higher than the wall (1: a gate's tower, below 0: its doors), light of its own 0..1 (-1: the wall that stands there while nobody knows of a gate)
            // c: which way it faces (x, z), what it is (0 wall, 1 a tower's round, 2 its roof), how far in from the roof's rim
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                int tile = (int)round(v.a.x);
                float4 q = _FrTile[tile], state = _FrState[(int)round(_FrZone[tile].x)];
                float2 m = v.a.yz * q.w;
                float rim = FrHeight(state.x + v.b.z * TOWER);
                float3 p = float3(q.x + m.x, rim, q.y + m.y);
                float px = FrPixel(p);
                // where only the rim is seen nothing below it is drawn
                float foot = _Ghost > 0.5 || _Show.x <= 0.002 ? max(0, rim - 12 * px) : 0;
                p.y = v.c.z > 1.5 ? rim : v.a.w > 0.5 ? rim + 2.5 * px : foot;
                float3 ws = TransformObjectToWorld(p), eye = GetCameraPositionWS() - ws;
                float vis = Seen(ws) * (v.b.z < -0.01 ? _Show.w : v.b.w < -0.5 ? 1 - _Show.w : 1);
                o.posCS = vis <= 0.002 || max(_Show.x, _Show.y) <= 0.002 ? float4(0, 0, -10, 1) : TransformWorldToHClip(ws);
                // the low sun of the land stands over the walls too
                float sun = 0.5 + 0.5 * dot(v.c.xy, normalize(float2(-0.62, -0.38)));
                o.color = float4(state.y * lerp(0.42, 1.30, sun), state.z, max(0, v.b.w), vis);
                o.uv = float4(v.b.x * q.w, p.y - v.c.w * q.w, rim, 0);
                // a round body shows its near side only
                o.more = float4(v.c.z > 1.5 ? eye.y : v.c.z > 0.5 ? dot(TransformObjectToWorldDir(float3(v.c.x, 0, v.c.y)), eye) : 1, v.c.z > 1.5 ? 0 : 1, 0, 0);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.more.x);
                float2 px = PixelsOf(i.uv.xy);
                if (_FrShow.z > 0)
                {
                    // a year that has not happened: the wall comes apart into grains as the ground does
                    float l = log2(max(length(px), 1e-8) * 1.7);
                    int2 fine = (int2)floor(i.uv.xy * exp2(-floor(l))), wide = (int2)floor(i.uv.xy * exp2(-floor(l) - 1));
                    clip(lerp(FrHash(fine.x, fine.y, 43u), FrHash(wide.x, wide.y, 44u), frac(l)) - 0.70 * _FrShow.z);
                }
                float below = (i.uv.z - i.uv.y) / px.y, inside = step(0, below), high = saturate(i.uv.y / max(i.uv.z, 1e-6));
                float edge = saturate(1.25 - abs(below)) + 0.20 * exp(-max(below, 0) * 0.30) * inside;
                float sunk = Sunk(i.uv.y, 1.5 * px.y), gate = i.color.z;
                float light = edge * lerp(_Show.y, 0.80 + 1.2 * gate + 1.1 * i.color.y, _Show.x);
                float body = 0;
                if (_Ghost > 0.5) light *= 0.20 * _Show.z * (1 - saturate(2 * gate));
                else
                {
                    light += i.more.y * inside * Points(i.uv.xy, px, lerp(0.42, 0.97, high)) * (0.24 + 0.86 * high * high + 0.7 * gate + 0.8 * i.color.y) * _Show.x;
                    body = inside * lerp(0.90, 0.74, high) * _Show.x;
                }
                float3 col = lerp(STEEL * 1.12, 1.6 * DROWNED, 0.8 * sunk) * light * i.color.x * lerp(1, 0.32, sunk);
                col += lerp(DARK, STEEL * 0.084, high * high) * i.color.x * body;
                clip(light + body - 0.004);
                return float4(col * i.color.a, body * i.color.a * lerp(1, 0.45, sunk));
            }

            #endif
        ENDHLSL

        Pass
        {
            Name "FrWall"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ FR_LIGHT FR_SHIP FR_STONE
            ENDHLSL
        }

        // what the sea mirrors: the walls, none of the lights
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertNormals
            #pragma fragment fragNormals
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _WRITE_SMOOTHNESS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

            Varyings vertNormals(Attributes v)
            {
                if (_ZWrite > 0.5 && _Ghost < 0.5) return vert(v);
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                return Nothing(o);
            }

            half4 fragNormals(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(i.more.x);
                return half4(PackNormalWSToTexture(half3(0, 1, 0)), 0);
            }
            ENDHLSL
        }
    }
}
