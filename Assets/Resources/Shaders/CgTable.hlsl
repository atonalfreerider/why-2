// The tables of the graph of causes, written by CauseGraph/CgDraw.cs.
#ifndef CG_TABLE_INCLUDED
#define CG_TABLE_INCLUDED

TEXTURE2D_FLOAT(_CgNode);   // a column a body: 0 where, radius; 1 colour, light on it; 2 how bright (0..1), how hollow, -, its radius whoever draws it
TEXTURE2D_FLOAT(_CgLink);   // CgLinkWide columns, two rows a link: 0 how much of it shows, light on it, breadth (px), dashes; 1 bend, -, -, -
float4 _CgDepth;            // how far the middle of the graph is from the eye, half its depth, the light of its far side
#define CG_LINK_WIDE 1024

float4 CgRow(int body, int row) { return LOAD_TEXTURE2D_LOD(_CgNode, int2(body, row), 0); }
float4 CgLinkRow(int k, int row) { return LOAD_TEXTURE2D_LOD(_CgLink, int2(k % CG_LINK_WIDE, 2 * (k / CG_LINK_WIDE) + row), 0); }

// The way of a link from what bears (a) to what rests on it (b): up out of the one, up into the other.
float3 CgCurve(float3 a, float3 b, float h, float t)
{
    float u = 1 - t;
    return u * u * u * a + 3 * u * u * t * (a + float3(0, h, 0)) + 3 * u * t * t * (b - float3(0, h, 0)) + t * t * t * b;
}

// What stands farther from the eye is darker: one sees which stone is in front.
float CgNear(float w)
{
    float t = saturate((w - _CgDepth.x + _CgDepth.y) / max(2.0 * _CgDepth.y, 1e-3));
    return lerp(1.0, _CgDepth.z, t);
}

#endif
