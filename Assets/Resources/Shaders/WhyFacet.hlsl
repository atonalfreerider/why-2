// One look for every form cut from facets (Docs/handoff/forms.md): flat faces out of the dark, each in one colour and one tone, with light on the
// edges where the form turns, never on all of them. Blades of space, limbs, leaves, bodies, animals and the roads ahead all take their light here.
#ifndef WHY_FACET_INCLUDED
#define WHY_FACET_INCLUDED

#define WHY_FACET_LAMP float3(-0.62, 0.55, -0.56)   // from the upper left, behind the viewer
#define WHY_FACET_BACK float3(0.70, 0.10, 0.70)     // a faint one from behind, on the right

// The one normal of a facet, toward the eye. at: the place in the world, straight from the vertex shader.
float3 WhyFacetNormal(float3 at, float3 eye)
{
    float3 n = normalize(cross(ddy(at), ddx(at)) + 1e-9);
    return dot(n, eye - at) < 0 ? -n : n;
}

// The tone of a facet, 0.05 (turned away) to about 1 (toward the light). own: a chance of the facet's own, 0 to 1; differs: how much facets differ by it.
float WhyFacetTone(float3 n, float3 at, float3 eye, float own, float differs)
{
    float key = saturate(dot(n, normalize(WHY_FACET_LAMP))), back = saturate(dot(n, normalize(WHY_FACET_BACK))), rim = 1.0 - saturate(dot(n, normalize(eye - at)));
    return (0.05 + 0.80 * key * key * key + 0.10 * back + 0.12 * rim * rim) * lerp(1.0, 0.4 + 1.2 * own, differs);
}

// Light on the edges of a facet. corner: its barycentric place; turns: 1 for each side (that lies opposite to corner x, y, z) where the form turns, 0 for a
// side that only divides a face; px: breadth of the line in pixels at 1080p; quiet: light of the sides that only divide.
float WhyFacetEdge(float3 corner, float3 turns, float px, float quiet)
{
    float one = max(1.0, min(_ScreenParams.x, _ScreenParams.y) / 1080.0);
    float3 slope = max(fwidth(corner), 1e-6), away = corner / slope / one, line3 = exp(-away * away / (px * px)) * lerp(quiet, 1.0, saturate(turns));
    // where a facet has no room for its edges they give way to its face
    float room = smoothstep(3.0, 12.0, 1.0 / max(max(slope.x, max(slope.y, slope.z)), 1e-6) / one);
    return max(line3.x, max(line3.y, line3.z)) * room;
}

// The colour of a pixel. tier: the pure colour of the one tier the facet belongs to; tone: from WhyFacetTone; edge: from WhyFacetEdge; lit: light that runs over the form.
float3 WhyFacetLight(float3 tier, float tone, float edge, float lit)
{
    return tier * (0.62 * tone * (1.0 + 1.6 * lit) + 0.75 * edge * (0.75 + 0.8 * lit)) + 0.10 * edge * (tone + lit) + 0.006;
}

#endif
