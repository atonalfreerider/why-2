// White as the eye should see it. The picture is mixed in light and drawn through a tone curve that greys what is white: this is the light that
// comes out as so much whiteness (0 black, 1 the white of the app's words).
#ifndef LW_WHITE
#define LW_WHITE

float3 LwWhite(float white)
{
    float seen = pow(saturate(white) * 0.93, 2.2);
    return (seen / (1.0 - 0.77 * pow(seen, 1.6))).xxx;
}
#endif
