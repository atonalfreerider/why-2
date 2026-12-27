// A head seen from the side, for the many who are too small or too many to have a mesh (Heads/Head.cs): the outline of the man of
// Data/frontier/heads.json and where the mind lies in it. In heights of the head: the neck's cut at 0, the crown at 1, the face toward +x.
#ifndef WHY_HEAD_SIDE_INCLUDED
#define WHY_HEAD_SIDE_INCLUDED

// How far a point is from the outline, below zero inside.
float WhyHeadSide(float2 p)
{
    static const float2 v[15] =
    {
        float2(-0.04, 1.00), float2(0.235, 0.874), float2(0.303, 0.684), float2(0.276, 0.636), float2(0.366, 0.522),
        float2(0.316, 0.473), float2(0.306, 0.293), float2(0.272, 0.245), float2(0.078, 0.194), float2(0.092, 0.0),
        float2(-0.248, 0.0), float2(-0.265, 0.442), float2(-0.364, 0.694), float2(-0.327, 0.840), float2(-0.201, 0.959)
    };
    float d = dot(p - v[0], p - v[0]), side = 1.0;
    [unroll] for (int i = 0, j = 14; i < 15; j = i, i++)
    {
        float2 e = v[j] - v[i], w = p - v[i], b = w - e * saturate(dot(w, e) / dot(e, e));
        d = min(d, dot(b, b));
        bool3 c = bool3(p.y >= v[i].y, p.y < v[j].y, e.x * w.y > e.y * w.x);
        if (all(c) || all(!c)) side = -side;
    }
    return side * sqrt(d);
}

// The same for the mind in its vault.
float WhyHeadMind(float2 p)
{
    return (length((p - float2(-0.048, 0.765)) / float2(0.29, 0.18)) - 1.0) * 0.2;
}

#endif
