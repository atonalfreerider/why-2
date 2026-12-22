#ifndef WHY_TIPS_INCLUDED
#define WHY_TIPS_INCLUDED

// Where the strands of matter end in what they became (MatterBodiesLayer sets these): per strand its highlight id, the arc its
// body stands at, the arc over which it lets go, and the share of its light that runs on past the body to the present.
float4 _WhyTips[12];
float _WhyTipCount;

// 1 up to the body a strand leads to, its remaining share after it; 1 for everything that leads to no body.
float WhyTip(float id, float u)
{
    int count = (int)_WhyTipCount;
    [loop] for (int i = 0; i < 12; i++)
    {
        if (i >= count) break;
        float4 t = _WhyTips[i];
        if (abs(t.x - id) > 0.5) continue;
        float k = saturate((t.y - u) / max(t.z, 1e-5));
        return lerp(1.0, t.w, k * k * (3.0 - 2.0 * k));
    }
    return 1.0;
}

#endif
