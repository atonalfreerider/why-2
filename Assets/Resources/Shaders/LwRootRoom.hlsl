// The key and the line of time have the foot of the screen for themselves, on an upright screen the title has its head: there the drawing of the rules
// goes dark.
#ifndef LW_ROOT_ROOM
#define LW_ROOT_ROOM

float4 _LwRootKey;      // in units of the app's words, from the lower left: top of the key, its right edge, top of the line of time, foot of the title
float4 _LwRootScreen;   // how broad and how high the screen is in them

// where on the screen: what the corners hand on, and the room there
float3 LwRootAt(float4 clip)
{
    return float3(clip.x, clip.y * _ProjectionParams.x, clip.w);
}

float LwRootRoom(float3 clip)
{
    float2 at = (clip.xy / clip.z * 0.5 + 0.5) * _LwRootScreen.xy;
    float key = smoothstep(_LwRootKey.y, _LwRootKey.y + 30.0, at.x);
    return smoothstep(_LwRootKey.z, _LwRootKey.z + 16.0, at.y) * max(key, smoothstep(_LwRootKey.x, _LwRootKey.x + 16.0, at.y))
        * (1.0 - smoothstep(_LwRootKey.w - 16.0, _LwRootKey.w, at.y));
}
#endif
