// "Narrow places" of one's own life (NarrowLayer.cs): what its shaders share. The places round the head, where each stands, how wide its throat
// is now and how much of its light it has; the wall of a slot as NarrowShape.cs has it.
#ifndef LF_NARROW_INCLUDED
#define LF_NARROW_INCLUDED

#define LF_PLACES 16
float4 _NwPlace[LF_PLACES];   // the middle of its slot (radians from the camera's side), half its throat (radians), how wide it stands open, 1 within reach
float4 _NwNow[LF_PLACES];     // its share of light, how narrow, how much the pointer lights it, how far its jet has run (turns)
float4 _NwRing;               // half a slot (radians), places, the outer radius, the inner
float _NwThere;               // how far the inlet has risen (1) or sunk away (0) as the picture comes and goes
float4 _NwFoot;               // where on the screen (0 the foot, 1 the top) the loose things are gone, and where they are whole

// nothing loose lies under the line of time
float LfAbove(float4 clip)
{
    float4 p = ComputeScreenPos(clip);
    return _NwFoot.y > _NwFoot.x ? smoothstep(_NwFoot.x, _NwFoot.y, p.y / p.w) : 1.0;
}

#define LF_GROUND -11.0
#define LF_MIND float3(0.044, 0.262, 1.0)
#define LF_STEEL float3(0.19, 0.29, 0.46)
#define LF_PALE float3(0.42, 0.70, 1.0)

float3 LfPolar(float radius, float angle, float y) { return float3(sin(angle) * radius, y, -cos(angle) * radius); }

float LfWall(float t, float throat)
{
    float e = lerp(t, t * t * (3.0 - 2.0 * t), 0.85);
    return min(lerp(_NwRing.x * 0.80, throat, e) + _NwRing.x * 0.16 * sin(t * 3.14159265), _NwRing.x * 0.91);
}

float LfChance(float n)
{
    return frac(sin(n * 91.3458 + 1.7) * 47453.5453);
}

#endif
