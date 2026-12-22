using System.Collections.Generic;
using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// A food chain as three cut slabs, unit radius: the plants, the plant eaters on them, the hunters on top, each step a tenth of
    /// the one below in volume (Lindeman's rule of thumb) and on them a hundred blades, ten grazers and one hunter. Light falls on
    /// the plants; of every ten shards of energy one climbs a step and nine leave as heat.
    /// </summary>
    static class FoodPyramid
    {
        public const int Steps = 3;

        /// <summary>The share of the energy that climbs a step, and what each step's size shrinks by so that its volume does.</summary>
        const float Passed = 0.1f, Shrink = 0.4642f;

        /// <summary>A step's height for a radius of 1, and the gap the energy climbs across.</summary>
        const float Height = 0.30f, Gap = 0.34f;

        /// <summary>The sides of a slab.</summary>
        const int Sides = 9;

        static readonly Color Green = new Color(0.03f, 0.50f, 0.07f), Bright = new Color(0.16f, 0.85f, 0.10f), Top = new Color(0.55f, 1f, 0.30f),
            Heat = new Color(0.95f, 0.10f, 0.02f), Light = new Color(1f, 0.42f, 0.17f);

        public static float RadiusOf(int step) => Mathf.Pow(Shrink, step);

        /// <summary>Height of a step's floor over the pyramid's own.</summary>
        public static float FloorOf(int step)
        {
            float y = 0;
            for (int i = 0; i < step; i++) y += Height * RadiusOf(i) + Gap;
            return y;
        }

        public static float TopOf(int step) => FloorOf(step) + Height * RadiusOf(step);

        /// <summary>The body in its own space.</summary>
        public static void Build(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            float share = MoteMeshBuilder.Share, high = TopOf(Steps - 1);
            b.Id = id;

            for (int step = 0; step < Steps; step++)
            {
                b.Drift = default;
                b.Start = 0;
                Slab(b, step, step == 0 ? Green : step == 1 ? Bright : Top, high, seed);

                // what leaves the step: nine shards of ten as heat, one climbs
                float r = RadiusOf(step), top = TopOf(step);
                int leaving = Mathf.Max(6, Mathf.RoundToInt((step == 0 ? 40 : step == 1 ? 20 : 10) * share));
                for (int i = 0; i < leaving; i++)
                {
                    float turn = Next(rnd) * 2 * Mathf.PI, size = 0.030f + 0.014f * Next(rnd);
                    Vector3 rim = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    Vector3 from = rim * r * Next(rnd, 0.75f, 1.0f) + Vector3.up * (top + 0.02f);
                    b.Start = i * 0.618f % 1f;
                    if (i % 10 == 0 && step + 1 < Steps)
                    {
                        Vector3 to = rim * RadiusOf(step + 1) * 0.55f + Vector3.up * (FloorOf(step + 1) + 0.02f);
                        b.Drift = V4(to - from, 0.24f);
                        for (int k = 0; k < 3; k++)
                        {
                            b.Start = i * 0.618f % 1f - 0.07f * k + 1;
                            Sliver(b, from, (to - from).normalized, 0.11f - 0.02f * k, 0.040f - 0.008f * k, FacetMesh.Face.Of(Top, Next(rnd), 2.1f));
                        }

                        continue;
                    }

                    Vector3 away = rim * Next(rnd, 0.15f, 0.45f) * (0.4f + 0.6f * r) + Vector3.up * Next(rnd, 0.20f, 0.55f);
                    b.Drift = V4(away, Next(rnd, 0.11f, 0.19f));
                    Sliver(b, from, away.normalized, size * 2.2f, size * 0.7f, FacetMesh.Face.Of(Heat, Next(rnd), 1.3f));
                }
            }

            // the Sun's light falls onto the plants, in long slivers
            Vector3 fall = new Vector3(0.95f, -1.35f, -0.2f);
            for (int i = 0, n = Mathf.RoundToInt(16 * share) + 4; i < n; i++)
            {
                Vector3 to = Spot(rnd, 0.95f, TopOf(0));
                b.Drift = V4(fall, 0.30f);
                b.Start = i * 0.618f % 1f;
                Sliver(b, to - fall, fall.normalized, 0.24f, 0.022f, FacetMesh.Face.Of(Light, Next(rnd), 2.0f));
            }

            b.Drift = default;
            b.Start = 0;

            // a hundred blades of the plants,
            for (int i = 0, n = Mathf.RoundToInt(100 * share); i < n; i++)
            {
                Vector3 foot = Spot(rnd, 0.92f, TopOf(0));
                float tall = Next(rnd, 0.11f, 0.22f), turn = Next(rnd) * 2 * Mathf.PI, wide = 0.030f;
                Vector3 tip = foot + new Vector3(Next(rnd, -0.04f, 0.06f), tall, Next(rnd, -0.04f, 0.04f));
                Vector4 sway = new Vector4(0.022f, 0, 0.008f, Next(rnd) * 6.28f);
                FacetMesh.Face face = FacetMesh.Face.Of(Bright, Next(rnd), 1.35f);
                face.Order = 0.1f;
                face.Ridge = new Vector3(0, 0.6f, 0.6f);
                for (int k = 0; k < 3; k++)
                {
                    float a = turn + k * 2.0944f, c = turn + (k + 1) * 2.0944f;
                    Vector3 p = foot + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * wide, q = foot + new Vector3(Mathf.Cos(c), 0, Mathf.Sin(c)) * wide;
                    Vector3 normal = Vector3.Cross(tip - p, q - p).normalized;
                    if (Vector3.Dot(normal, (p + q) / 2 - foot) < 0) normal = -normal;
                    face.Own = Next(rnd);
                    Vector3 beyond = normal;
                    if (Vector3.Dot(Vector3.Cross(tip - p, q - p), normal) > 0) b.Triangle(p, tip, q, face, beyond, beyond, beyond, default, sway);
                    else b.Triangle(p, q, tip, face, beyond, beyond, beyond, default, default, sway);
                }
            }

            // ten grazers,
            for (int i = 0; i < 10; i++)
            {
                float turn = i * 2.399f, far = Mathf.Sqrt((i + 0.6f) / 10f) * RadiusOf(1) * 0.86f, size = 0.058f;
                Vector3 at = new Vector3(Mathf.Cos(turn) * far, TopOf(1) + size * 0.8f, Mathf.Sin(turn) * far);
                Vector3 way = new Vector3(Mathf.Cos(turn + 1.9f), 0, Mathf.Sin(turn + 1.9f)), side = Vector3.Cross(Vector3.up, way);
                Vector4 wander = V4(way * 0.035f, turn);
                FacetMesh.Face face = FacetMesh.Face.Of(Top, 0, 1.45f);
                face.Order = 0.55f;
                b.Stone(at, way * size * 1.35f, Vector3.up * size * 0.8f, side * size * 0.8f, face, wander);
                b.Stone(at + way * size * 1.55f + Vector3.up * size * 0.25f, way * size * 0.55f, Vector3.up * size * 0.45f, side * size * 0.45f, face, wander);
            }

            // and one hunter: a long sharp body with a head, on watch
            {
                const float k0 = 1.5f;
                Vector3 at = new Vector3(0, TopOf(2) + 0.085f * k0, 0), way = new Vector3(0.94f, 0.12f, -0.32f).normalized, side = Vector3.Cross(Vector3.up, way).normalized;
                Vector4 look = V4(way * 0.018f, 0);
                FacetMesh.Face face = FacetMesh.Face.Of(Color.Lerp(Top, Color.white, 0.12f), 0, 1.7f);
                face.Order = 0.95f;
                b.Stone(at, way * 0.12f * k0, Vector3.up * 0.055f * k0, side * 0.055f * k0, face, look);
                b.Stone(at + (way * 0.125f + Vector3.up * 0.052f) * k0, way * 0.062f * k0, Vector3.up * 0.037f * k0, side * 0.037f * k0, face, look);
                b.Shard(at - way * 0.09f * k0, at + (-way * 0.26f + Vector3.up * 0.07f) * k0, at + (-way * 0.09f + Vector3.up * 0.035f) * k0, face);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 out2 = side * k;
                    b.Shard(at + (way * 0.05f + out2 * 0.035f) * k0, at + (way * 0.07f + out2 * 0.055f - Vector3.up * 0.085f) * k0, at + (way * 0.01f + out2 * 0.035f) * k0, face);
                    b.Shard(at - (way * 0.06f - out2 * 0.035f) * k0, at - (way * 0.07f - out2 * 0.055f + Vector3.up * 0.085f) * k0, at - (way * 0.10f - out2 * 0.035f) * k0, face);
                }
            }
        }

        /// <summary>One step: a slab cut with a narrow edge around its top, its corners turned against each other so that every side is a
        /// row of facets.</summary>
        static void Slab(FacetMesh b, int step, Color tone, float high, int seed)
        {
            float r = RadiusOf(step), floor = FloorOf(step), top = TopOf(step), tall = top - floor;
            (float y, float wide, float turn)[] rings = { (floor, r * 0.93f, 0), (top - tall * 0.24f, r, 0.5f), (top, r * 0.92f, 0.5f) };
            var points = new List<Vector3>();
            foreach ((float y, float wide, float turn) in rings)
                for (int k = 0; k < Sides; k++)
                {
                    float a = (k + turn) * 2 * Mathf.PI / Sides;
                    points.Add(new Vector3(Mathf.Cos(a) * wide, y, Mathf.Sin(a) * wide));
                }

            int under = points.Count, over = under + 1;
            points.Add(new Vector3(0, floor, 0));
            points.Add(new Vector3(0, top + tall * 0.05f, 0));
            var triangles = new List<int>();
            var looks = new List<(Vector3 ridge, float light)>();
            void Add(int i, int j, int k, Vector3 ridge, float light)
            {
                triangles.Add(i);
                triangles.Add(j);
                triangles.Add(k);
                looks.Add((ridge, light));
            }

            for (int k = 0; k < Sides; k++)
            {
                int n = (k + 1) % Sides, top0 = 2 * Sides;
                Add(k, Sides + k, n, default, 0.72f);
                Add(n, Sides + k, Sides + n, default, 0.60f);
                Add(Sides + k, top0 + k, top0 + n, new Vector3(0.7f, 0, 0), 1.25f);
                Add(Sides + k, top0 + n, Sides + n, default, 1.10f);
                Add(over, top0 + n, top0 + k, new Vector3(0.8f, 0, 0), 0.62f);
                Add(under, k, n, default, 0.4f);
            }

            b.Solid(points, triangles, t =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(tone, FacetMesh.Chance(t, seed + 7 * step), looks[t].light);
                face.Ridge = looks[t].ridge;
                face.Order = (floor + 0.5f * tall) / high;
                return face;
            });
        }

        /// <summary>A long loose splinter that points along its way.</summary>
        static void Sliver(FacetMesh b, Vector3 at, Vector3 along, float length, float width, FacetMesh.Face face)
        {
            Vector3 side = Vector3.Cross(along, Vector3.forward).normalized * width * 0.5f;
            b.Shard(at + along * length * 0.6f, at - along * length * 0.4f + side, at - along * length * 0.15f - side, face);
        }

        static Vector4 V4(Vector3 v, float w) => new Vector4(v.x, v.y, v.z, w);

        static Vector3 Spot(System.Random rnd, float within, float y)
        {
            float r = within * Mathf.Sqrt(Next(rnd)), turn = Next(rnd) * 2 * Mathf.PI;
            return new Vector3(r * Mathf.Cos(turn), y, r * Mathf.Sin(turn));
        }

        static float Next(System.Random rnd, float from = 0, float to = 1) => Mathf.Lerp(from, to, (float)rnd.NextDouble());
    }
}
