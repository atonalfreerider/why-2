#ifndef WHY_MOAT_INCLUDED
#define WHY_MOAT_INCLUDED

#include "WhyLeaf.hlsl"

// The colours of what keeps rivals out, the same for the rings of a moat and for what rivals carry off.

#define MO_STEEL float3(0.30, 0.42, 0.62)
#define MO_NAME float3(0.72, 0.75, 0.84)
#define MO_MONEY float3(0.90, 0.47, 0.10)
#define MO_BARE float3(0.36, 0.29, 0.24)

// the colour a kind of protection has on the screen in full light; +8: the one over it has the same, so it is a shade darker
float3 MoInk(int kind)
{
    int k = kind & 7;
    float3 c = k == 1 ? CH_LEAF_MIND : k == 2 ? CH_LEAF_MATTER : k == 3 ? CH_LEAF_LIFE : k == 4 ? MO_STEEL : k == 5 ? MO_NAME : k == 6 ? MO_MONEY : MO_BARE;
    return kind > 7 ? c * 0.62 : c;
}

#endif
