// What the streams of the graph of causes share (CauseGraph/CgStreams.cs): the way each of them runs, and how far it has grown.
#ifndef CG_STREAM_INCLUDED
#define CG_STREAM_INCLUDED

#include "CgTable.hlsl"

float _CgsHead;             // the number of the head of the swarm: every stream runs from it outward
#define CG_UNIT 0.8         // CgPlaces.Unit

// The way through a throat (along) and across it, both in the upright plane.
void CgsWay(float3 throat, out float3 along, out float3 across)
{
    float2 d = throat.xy - CgRow((int)(_CgsHead + 0.5), 0).xy;
    d = dot(d, d) > 1e-6 ? normalize(d) : float2(1, 0);
    along = float3(d, 0);
    across = float3(-d.y, d.x, 0);
}

// 0 while its group is shut, 1 when it stands: the body's radius now against its whole radius.
float CgsGrown(int body, float whole) { return saturate(CgRow(body, 2).w / max(whole, 1e-4)); }

// How far a body has lost its hold because what it stands on was taken away (0 stands, 1 fallen): its own fall or that of the swarm's head,
// from which every stream runs. (None of those asked about here is hollow, so the table's number is the fall.)
float CgsGone(int body) { return saturate(max(CgRow(body, 2).y, CgRow((int)(_CgsHead + 0.5), 2).y)); }

// How much of it shows while something else is looked at.
float CgsShown(int body) { return lerp(0.035, 1.0, pow(saturate((CgRow(body, 2).x - 0.16) / 0.84), 1.5)); }

#endif
