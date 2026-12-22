using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// A food chain as a body of living points, unit radius: a meadow, the plant eaters on it, the hunters on them, each step a tenth
    /// of the one below in number and in volume (Lindeman's rule of thumb). Light falls on the plants; of every ten grains of energy
    /// one climbs a step and nine leave as heat.
    /// </summary>
    static class FoodPyramid
    {
        public const int Steps = 3;

        /// <summary>The share of the energy that climbs a step, and what each step's size shrinks by so that its volume does.</summary>
        const float Passed = 0.1f, Shrink = 0.4642f;

        /// <summary>Plants in the lowest step; each step up has a tenth as many animals.</summary>
        const int Plants = 1500;

        /// <summary>A step's height for a radius of 1, and the gap the energy climbs across.</summary>
        const float Height = 0.40f, Gap = 0.24f;

        static readonly Color Green = new Color(0.03f, 0.50f, 0.07f), Bright = new Color(0.16f, 0.85f, 0.10f), Top = new Color(0.55f, 1f, 0.30f),
            Heat = new Color(0.95f, 0.10f, 0.02f), Light = new Color(1f, 0.42f, 0.17f);

        static readonly Color32 Ground = MoteMaterials.Tint(0.002f, 0.012f, 0.005f);

        public static float RadiusOf(int step) => Mathf.Pow(Shrink, step);

        /// <summary>Height of a step's floor over the pyramid's own.</summary>
        public static float FloorOf(int step)
        {
            float y = 0;
            for (int i = 0; i < step; i++) y += Height * RadiusOf(i) + Gap;
            return y;
        }

        public static float TopOf(int step) => FloorOf(step) + Height * RadiusOf(step);

        /// <summary>The body in its own space; its outline is drawn for an eye that looks along +z (the layer turns it so).</summary>
        public static void Build(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            float share = MoteMeshBuilder.Share;

            // rays in the Sun's own colour fall onto the plants, each a short stroke of light
            const int stroke = 12;
            Vector3 fall = new Vector3(0.95f, -1.35f, -0.2f);
            for (int i = 0, n = Mathf.RoundToInt(38 * share); i < n; i++)
            {
                Vector3 to = Spot(rnd, 0, TopOf(0));
                float at = Next(rnd);
                for (int k = 0; k < stroke; k++)
                {
                    float left = 1 - k / (float)stroke;
                    b.Grain(to - fall, fall, 1.4f, 0.005f, Tint(Light, 0), Tint(Light, left), 1.1f, at - 0.0075f * k, 0.36f, id);
                }
            }

            for (int step = 0; step < Steps; step++)
            {
                float r = RadiusOf(step), floor = FloorOf(step), top = TopOf(step);
                Color tone = step == 0 ? Green : step == 1 ? Bright : Top;

                // it hides what is behind it
                for (int k = 0; k < 4; k++) b.Shape(MoteKind.FlatDisc, new Vector3(0, Mathf.Lerp(floor, top, k / 3f), 0), r * 1.10f, Ground, 1, id);
                b.Shape(MoteKind.FlatGlow, new Vector3(0, floor, 0), r * 1.35f, Tint(tone, 0.20f), 0.6f, id, 0, 1f);
                int living = Mathf.Max(step == 2 ? 12 : 40, Mathf.RoundToInt(Plants * Mathf.Pow(Passed, step) * share));
                for (int i = 0; i < living; i++)
                {
                    float lit = Next(rnd, 0.45f, 1f);
                    if (step == 0)
                    {
                        // a blade that sways
                        Vector3 foot = Spot(rnd, 0, floor), lean = new Vector3(Next(rnd, -0.04f, 0.06f), Next(rnd, 0.5f, 1f) * Height, Next(rnd, -0.04f, 0.04f));
                        float phase = Next(rnd), rate = Next(rnd, 0.10f, 0.2f);
                        for (int k = 0; k < 3; k++)
                            b.Grain(foot + lean * (0.32f + 0.34f * k), new Vector3(0.012f * k, 0, 0), 1.15f, 0.009f, Tint(tone, lit), Tint(tone, lit), 0.55f + 0.38f * k, phase, rate, id);
                        continue;
                    }

                    // plant eaters wander, hunters roam
                    Vector3 at = Spot(rnd, step, Mathf.Lerp(floor, top, 0.25f + 0.65f * Next(rnd))), hop = Economy.Land.PointBodies.RandomDir(rnd) * (step == 1 ? 0.10f : 0.13f);
                    hop.y *= 0.1f;
                    b.Grain(at - hop * 0.5f, hop, 1.5f + 0.6f * step, 0.016f + 0.008f * step, Tint(tone, lit), Tint(tone, lit), Next(rnd, 0.8f, 1.3f), Next(rnd), 0.12f + 0.06f * step, id);
                }

                Outline(b, r, floor, top, tone, id);

                // what leaves the step: nine grains of ten as heat, one climbs
                int leaving = Mathf.RoundToInt((step == 0 ? 200 : step == 1 ? 60 : 16) * share);
                for (int i = 0; i < leaving; i++)
                {
                    Vector3 from = Spot(rnd, step, top);
                    if (i % 10 == 0 && step + 1 < Steps)
                    {
                        Vector3 to = Spot(rnd, step + 1, FloorOf(step + 1));
                        for (int k = 0; k < 4; k++)
                            b.Grain(from, to - from, 3.2f - 0.5f * k, 0.014f, Tint(Bright, 1f - 0.2f * k), Tint(Top, 1f - 0.2f * k), 1.8f - 0.3f * k, i * 0.037f - 0.045f * k, 0.3f, id);
                        continue;
                    }

                    Vector3 away = new Vector3(from.x, 0, from.z).normalized * Next(rnd, 0.15f, 0.5f) * (0.4f + 0.6f * r) + Vector3.up * Next(rnd, 0.25f, 0.7f);
                    b.Grain(from, away, 1.4f, 0.008f, Tint(Heat, 0.95f), Tint(Heat, 0), 1.2f, Next(rnd), Next(rnd, 0.14f, 0.24f), id);
                }
            }
        }

        /// <summary>A step's outline: its rim, its sides and the front of its foot, a chain of points close enough to read as a line.</summary>
        static void Outline(MoteMeshBuilder b, float r, float floor, float top, Color tone, float id)
        {
            const float gap = 0.012f;
            float wide = r * 1.03f;
            b.Shape(MoteKind.FlatRing, new Vector3(0, top, 0), wide, Tint(tone, 0.95f), 1f, id, 1.5f);
            Color32 line = Tint(tone, 0.8f);
            for (int i = 0, n = Mathf.CeilToInt(Mathf.PI * wide / gap); i <= n; i++)
            {
                float turn = Mathf.PI * (1 + i / (float)n);
                b.Grain(new Vector3(wide * Mathf.Cos(turn), floor, wide * Mathf.Sin(turn)), Vector3.zero, 1.3f, 0.004f, line, line, 0.9f, 0, 0, id);
            }

            for (int i = 1, n = Mathf.CeilToInt((top - floor) / gap); i < n; i++)
            {
                float y = Mathf.Lerp(floor, top, i / (float)n);
                b.Grain(new Vector3(-wide, y, 0), Vector3.zero, 1.3f, 0.004f, line, line, 0.9f, 0, 0, id);
                b.Grain(new Vector3(wide, y, 0), Vector3.zero, 1.3f, 0.004f, line, line, 0.9f, 0, 0, id);
            }
        }

        static Color32 Tint(Color c, float a) => MoteMaterials.Tint(c, a);

        static Vector3 Spot(System.Random rnd, int step, float y)
        {
            float r = RadiusOf(step) * Mathf.Sqrt(Next(rnd)) * 0.97f, turn = Next(rnd) * 2 * Mathf.PI;
            return new Vector3(r * Mathf.Cos(turn), y, r * Mathf.Sin(turn));
        }

        static float Next(System.Random rnd, float from = 0, float to = 1) => Mathf.Lerp(from, to, (float)rnd.NextDouble());
    }
}
