#ifndef WHY_COMMON_INCLUDED
#define WHY_COMMON_INCLUDED

// Global warp parameters (set by GraphWarp.Push). See Docs/ARCHITECTURE.md.
//
// The base path is a circle of radius R0 from the Big Bang (6 o'clock) clockwise to 3 o'clock, where
// the human era leaves the circle on a straight tangent line with near-linear time up to the present.
// A lens (unroll) straightens the path around a focus and re-maps time to a window.
float4 _WhyWarpA;   // sigma at focus, R0, time remap (base -> lens, trails unroll), yScale
float4 _WhyWarpB;   // lens log offset C, ln(yaF + C), kLin, rhoScale
float4 _WhyWarpC;   // fade half length, fade softness, fade amount, s at the circle/line junction
float4 _WhyJ;       // junction frame: position.xz, tangent (toward the present).xz
float4 _WhyBaseA;   // handoff arc uH, sigma per unit u on the circle, sigma at the handoff, sigma per ln unit on the line
float4 _WhyBaseB;   // line log offset CH, ln(yaH + CH), bend radius R', arc where life/matter start to fade
float _WhyLnAge;    // ln(age of universe in years)

// Highlighter: up to 8 inclusive id ranges (min, max, glow, attention) and a dim factor applied to
// everything outside the attention ranges (persistent glows have attention = 0 and still dim).
float4 _WhyHi[8];
float _WhyHiCount;
float _WhyDim;
float _WhyTime;     // Unity's scaled Time.time (Highlighter): the surfaces' noise drifts on it

// The flow clock (FlowClock.cs): seconds that never stop while the app runs (a frozen year, a paused tour or replay and
// Time.timeScale do not hold it), counted from a capture's first frame while the Recorder runs, so recordings repeat. It comes
// modulo WHY_FLOW_WRAP (2^12 s), which a float holds to half a millisecond: take a periodic motion's phase from WhyFlowCycles,
// never from _WhyFlowTime * rate, which jumps when the clock wraps.
float _WhyFlowTime;

#define WHY_FLOW_WRAP 4096.0

// Genesis (GraphReveal): x = arc length of the growth front along the base path from the Big Bang, y = width of the
// front, z = glow at the front, w = 1 while the graph is growing (0: everything shown, no cost).
float4 _WhyReveal;
// x = delay per unit of radius (inner branches sprout first), y = delay spread between branches (by highlight id, so
// branches sprout one after another), z = length of the glowing trail behind each growing tip.
float4 _WhyReveal2;

// How far the clock steps back while the camera is down among the frontier's lands (FrontierRoot.Back; 0: not at all).
float _WhyBack;

// How much of its light the line of time and all that lives along it gives up at a stop among the sizes of space (SpaceStop).
float _WhyHush;

#define WHY_TWO_PI 6.28318530718

float WhyYearsAgo(float u)
{
    u = max(u, 1e-4);
    float a = -1.4 - 2.39 * u;
    float g = pow(u, a) * log(u);
    return exp(g + _WhyLnAge);
}

// Arc length along the base path from the Big Bang (circle, then the straight human branch).
float WhyBaseSigma(float u, float ya)
{
    if (u >= _WhyBaseA.x) return (1.0 - u) * _WhyBaseA.y;
    return _WhyBaseA.z + _WhyBaseA.w * (_WhyBaseB.y - log(ya + _WhyBaseB.x));
}

// Lens time coordinate (world units from the focus, positive toward the present).
float WhyUnrolledS(float u)
{
    return _WhyWarpB.z * (_WhyWarpB.y - log(WhyYearsAgo(u) + _WhyWarpB.x));
}

// data = (u, y, rho) -> world position. Mirrors GraphWarp.ToWorld.
float3 WhyToWorld(float3 data, out float sLin)
{
    float u = max(data.x, 1e-4);
    float ya = WhyYearsAgo(u);
    sLin = _WhyWarpB.z * (_WhyWarpB.y - log(ya + _WhyWarpB.x));
    float s = lerp(WhyBaseSigma(u, ya) - _WhyWarpA.x, sLin, saturate(_WhyWarpA.z));

    float sH = _WhyWarpC.w;
    float2 pj = _WhyJ.xy;
    float2 tj = _WhyJ.zw;
    float2 nj = float2(-tj.y, tj.x);
    float rhoW = data.z * _WhyWarpB.w;

    float2 p;
    if (s >= sH)
    {
        // straight human branch
        p = pj + tj * (s - sH) + nj * rhoW;
    }
    else
    {
        // circle (radius grows toward infinity as the lens unrolls)
        float R = _WhyBaseB.z;
        float phi = (s - sH) / R;
        float sh = sin(phi * 0.5);
        float2 c = pj + tj * (R * sin(phi)) - nj * (2.0 * R * sh * sh);
        float2 n = nj * cos(phi) + tj * sin(phi);
        p = c + n * rhoW;
    }

    return float3(p.x, data.y * _WhyWarpA.w, p.y);
}

float3 WhyToWorld(float3 data)
{
    float sLin;
    return WhyToWorld(data, sLin);
}

// Vertex placement for a material: data space through the warp, or (raw > 0.5) plain object space placed by the
// renderer's transform, for diagrams that stand beside the timeline (the economy scene). Raw geometry is never
// outside the lens window (sLin = 0).
float3 WhyPlace(float3 pos, float raw, out float sLin)
{
    if (raw > 0.5)
    {
        sLin = 0;
        return TransformObjectToWorld(pos);
    }

    return WhyToWorld(pos, sLin);
}

float3 WhyPlace(float3 pos, float raw)
{
    float sLin;
    return WhyPlace(pos, raw, sLin);
}

// 1 inside the lens window, fading outside it.
float WhyFocusFade(float sLin)
{
    float d = abs(sLin);
    float k = saturate((d - _WhyWarpC.x) / max(_WhyWarpC.y, 1e-4));
    k = k * k * (3.0 - 2.0 * k);
    return 1.0 - _WhyWarpC.z * k;
}

// Life and matter dissolve before the human branch (1 before the fade, 0 at the handoff).
float WhyHandoffFade(float u)
{
    float t = saturate((u - _WhyBaseA.x) / max(_WhyBaseB.w - _WhyBaseA.x, 1e-5));
    return t * t * (3.0 - 2.0 * t);
}

// Genesis: alpha for what the growth front has reached (1 behind it, fading to 0 just ahead of it) and a glow that
// trails each growing tip, so the graph sprouts from the Big Bang along time - our own lineage on the inner track first,
// the branches that split off outward one after another (delayed by radius and by a spread per branch id).
// Raw (object-space) geometry is never hidden. The rest also steps back at the frontier's lands (_WhyBack).
float WhyReveal(float u, float rho, float id, float raw, out float glow)
{
    glow = 1.0;
    if (raw > 0.5) return 1.0;
    if (_WhyReveal.w < 0.5) return (1.0 - _WhyBack) * (1.0 - _WhyHush);
    float uu = max(u, 1e-4);
    float branch = frac(fmod(max(id, 0.0), 1024.0) * 0.6180339887);  // golden-ratio spread, exact for integer ids
    float lag = _WhyReveal2.x * max(rho, 0.0) + _WhyReveal2.y * (id > 0.5 ? branch : 0.0);
    float d = _WhyReveal.x - lag - WhyBaseSigma(uu, WhyYearsAgo(uu));
    float w = max(_WhyReveal.y, 1e-4);
    float trail = max(_WhyReveal2.z, 1e-4);
    glow = 1.0 + _WhyReveal.z * (d >= 0.0 ? exp(-d / trail) : exp(-d * d / (w * w)));
    return saturate((d + w) / w);
}

// Cycles (0..1) of a motion that repeats `rate` times a second, now on the flow clock. The rate is taken to a whole number of
// cycles per wrap, rounded half up as FlowClock.SeamlessRate does in C# (at most 1/8192 Hz off), so the motion runs on unbroken
// when the clock wraps.
float WhyFlowCycles(float rate)
{
    return frac(_WhyFlowTime * (floor(rate * WHY_FLOW_WRAP + 0.5) / WHY_FLOW_WRAP));
}

// Returns glow multiplier (>= 1) for highlighted ids, and an alpha multiplier for the rest.
void WhyHighlight(float id, out float glow, out float alphaMul)
{
    glow = 1.0;
    // an id of -1000 is itself the picture of a view (one person up close, a mind, a game): a chosen line elsewhere never dims it
    if (id < -999.5) { alphaMul = 1.0; return; }
    bool hit = false;
    int count = (int)_WhyHiCount;
    [loop] for (int i = 0; i < 8; i++)
    {
        if (i >= count) break;
        float4 h = _WhyHi[i];
        if (id >= h.x - 0.5 && id <= h.y + 0.5)
        {
            glow = max(glow, h.z);
            hit = hit || h.w > 0.5;
        }
    }
    alphaMul = hit ? 1.0 : (1.0 - _WhyDim);
}

// Cheap value noise / fbm for the dissipating matter layer.
float WhyHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float WhyNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(WhyHash(i + float3(0, 0, 0)), WhyHash(i + float3(1, 0, 0)), f.x),
                     lerp(WhyHash(i + float3(0, 1, 0)), WhyHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(WhyHash(i + float3(0, 0, 1)), WhyHash(i + float3(1, 0, 1)), f.x),
                     lerp(WhyHash(i + float3(0, 1, 1)), WhyHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float WhyFbm(float3 p)
{
    float v = 0.0;
    float a = 0.5;
    [unroll] for (int i = 0; i < 4; i++)
    {
        v += a * WhyNoise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return v;
}

#endif
