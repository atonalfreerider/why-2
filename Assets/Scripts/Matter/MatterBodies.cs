using System;
using System.Collections.Generic;
using UnityEngine;
using static Why.MoteMaterials;

namespace Why.Matter
{
    /// <summary>
    /// What matter became, cut from facets, each in its own space with radius 1: all we can see, the web of galaxies that streams together, the
    /// Milky Way, the stars around us, the cloud that fell in and became the Sun, the Sun with its planets, the Sun, the Earth young and as it
    /// is, the Moon, a country and a village. One for every size of space, so that one can be shown as a small spot of the next larger.
    /// What is solid is a ball of facets; what is loose is shards that lie in its plane. Shapes are drawn by hand and by chance
    /// (seeded), not measured; what is measured is where each body stands on the graph (<see cref="MatterBodiesLayer"/>).
    /// </summary>
    public static class MatterBodies
    {
        // one hue, matter's, from embers to white heat; linear light
        static readonly Color Deep = new Color(0.34f, 0.012f, 0.010f), Red = new Color(1f, 0.050f, 0.028f), Hot = new Color(1f, 0.17f, 0.075f),
            White = new Color(1f, 0.34f, 0.13f), Black = new Color(0.0085f, 0.0019f, 0.0030f);

        static float Next(System.Random r) => (float)r.NextDouble();
        static float Next(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        static float Bell(System.Random r)
        {
            double u = 1 - r.NextDouble(), v = r.NextDouble();
            return (float)(Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v));
        }

        static int Some(int shards) => Mathf.Max(8, Mathf.RoundToInt(shards * MoteMeshBuilder.Share));

        static FacetMesh.Face Look(System.Random rnd, Color tone, float light, float alpha = 1) => FacetMesh.Face.Of(tone, Next(rnd), light, alpha);

        // ------------------------------------------------------------------ flat things

        /// <summary>A point of the plane, at a distance and a turn (radians), at a height.</summary>
        static Vector3 Flat(float r, float turn, float high) => new Vector3(r * Mathf.Cos(turn), high, r * Mathf.Sin(turn));

        /// <summary>A shard of the plane, given where it lies now; it circles the middle so many turns a second.</summary>
        static void Turning(FacetMesh b, Vector3 p, Vector3 q, Vector3 r, float rate, in FacetMesh.Face face, float rim = 0.12f)
        {
            if (rate == 0)
            {
                b.Shard(p, q, r, face, rim);
                return;
            }

            Vector3 middle = (p + q + r) / 3;
            float far = Mathf.Max(1e-3f, new Vector2(middle.x, middle.z).magnitude), at = Mathf.Atan2(middle.z, middle.x);
            float c = Mathf.Cos(-at), s = Mathf.Sin(-at);
            Vector3 Own(Vector3 v) => new Vector3(v.x * c - v.z * s - far, v.y - middle.y, v.x * s + v.z * c);
            b.Orbit = new Vector4(far, middle.y, at / (2 * Mathf.PI), rate);
            b.Shard(Own(p), Own(q), Own(r), face, rim);
            b.Orbit = default;
        }

        /// <summary>A three-cornered splinter that points along a way of the plane.</summary>
        static void Splinter(FacetMesh b, System.Random rnd, Vector3 at, Vector2 way, float length, float width, float rate, in FacetMesh.Face face)
        {
            Vector3 along = new Vector3(way.x, 0, way.y).normalized, side = new Vector3(-along.z, 0, along.x);
            Vector3 Lift(Vector3 v) => v + Vector3.up * Next(rnd, -0.22f, 0.22f) * width;
            Turning(b, Lift(at + along * length * 0.62f), Lift(at - along * length * 0.38f + side * width * 0.5f), Lift(at - along * length * 0.38f - side * width * 0.5f), rate, face);
        }

        /// <summary>The dark a flat body lies on: two rings of facets, the outer one half as solid, so that what is behind it goes out
        /// in two steps.</summary>
        static void Ground(FacetMesh b, System.Random rnd, float radius, float solid)
        {
            const int sides = 34;
            const float low = -0.05f;
            float inner = radius * 0.87f;
            for (int k = 0; k < sides; k++)
            {
                float a = k * 2 * Mathf.PI / sides, c = (k + 1) * 2 * Mathf.PI / sides, m = (a + c) / 2;
                FacetMesh.Face core = Look(rnd, Black, -1, solid), rim = Look(rnd, Black, -1, solid * 0.45f);
                b.Shard(Vector3.up * low, Flat(inner, a, low), Flat(inner, c, low), core, 0);
                b.Shard(Flat(inner, a, low), Flat(radius, m, low), Flat(inner, c, low), rim, 0);
                b.Shard(Flat(inner, c, low), Flat(radius, m, low), Flat(radius, m + 2 * Mathf.PI / sides, low), rim, 0);
            }
        }

        /// <summary>How tightly the arms of our galaxy wind, and the turns a second they make; we are on the first arm, this far out from the middle.</summary>
        const float Wind = 2.3f, ArmTurns = 0.0056f, HomeOut = 0.56f;

        /// <summary>Where we are in the galaxy at a time of the flow clock: on an arm, about half way out, turning with it.</summary>
        public static Vector3 GalaxyHome(double seconds)
        {
            // the shader takes a turning thing's phase so that it does not jump when the clock wraps (WhyFlowCycles)
            double wrapped = (seconds % FlowClock.WrapSeconds + FlowClock.WrapSeconds) % FlowClock.WrapSeconds;
            double turns = wrapped * (Math.Floor(ArmTurns * FlowClock.WrapSeconds + 0.5) / FlowClock.WrapSeconds);
            return Flat(HomeOut, -Wind * Mathf.Log(HomeOut) + (float)(turns - Math.Floor(turns)) * 2 * Mathf.PI, 0.02f);
        }

        /// <summary>Our galaxy: two arms of facets that turn as one, shards between them that circle, the inner ones faster, and a
        /// bulge of cut facets at the centre.</summary>
        public static void Galaxy(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.16f, 0.90f);

            // the arms: a row of facets along each of two spirals, broad within, thinning outward; one turn in three minutes
            const float wind = Wind, turns = ArmTurns;
            for (int arm = 0; arm < 2; arm++)
            {
                float r = 0.14f;
                for (int i = 0; r < 1.04f; i++)
                {
                    float step = 0.044f + 0.052f * r, out2 = (r - 0.14f) / 0.90f;
                    float wide = Mathf.Lerp(0.27f, 0.07f, out2 * out2);
                    float a0 = arm * Mathf.PI - wind * Mathf.Log(r), a1 = arm * Mathf.PI - wind * Mathf.Log(r + step);
                    Color tone = Color.Lerp(Color.Lerp(Hot, Red, Mathf.Clamp01(out2 * 1.7f)), Deep, Mathf.Clamp01((out2 - 0.66f) * 2.2f));
                    // three facets across: the middle one the brightest
                    for (int k = 0; k < 3; k++)
                    {
                        float inner = r + (k - 1.5f) / 3 * wide, outer = r + (k - 0.5f) / 3 * wide;
                        float shift = Next(rnd, -0.07f, 0.07f);
                        Vector3 p = Flat(inner, a0 + shift, Bell(rnd) * 0.008f), q = Flat(outer, a0 + shift, Bell(rnd) * 0.008f),
                            u = Flat(inner + step, a1 + shift, Bell(rnd) * 0.008f), v = Flat(outer + step, a1 + shift, Bell(rnd) * 0.008f);
                        FacetMesh.Face face = Look(rnd, tone, (k == 1 ? 1.9f : 1.15f) * Next(rnd, 0.65f, 1.25f));
                        face.Order = r;
                        Vector3 middle = (p + q + v + u) / 4;
                        Vector3 In(Vector3 x) => Vector3.Lerp(middle, x, 0.93f);
                        if (k != 1 && Next(rnd) < 0.16f) continue;       // ragged edges
                        Turning(b, In(p), In(q), In((i + k) % 2 == 0 ? u : v), turns, face);
                        face.Own = Next(rnd);
                        face.Light *= Next(rnd, 0.55f, 0.85f);
                        Turning(b, In((i + k) % 2 == 0 ? q : p), In(v), In(u), turns, face);
                    }

                    r += step;
                }
            }

            // between the arms loose shards, the inner ones faster, and a few bright nurseries
            const float h = 0.62f;
            float reach = 1 - Mathf.Exp(-1 / h);
            for (int i = 0, n = Some(360); i < n; i++)
            {
                float r = -h * Mathf.Log(1 - Next(rnd) * reach);
                if (r < 0.12f) continue;
                float turn = Next(rnd) * 2 * Mathf.PI;
                bool nursery = i % 37 == 0;
                Color tone = nursery ? White : Color.Lerp(Red, Deep, Mathf.Clamp01((r - 0.45f) * 1.8f));
                FacetMesh.Face face = Look(rnd, tone, nursery ? 1.8f : Next(rnd, 0.45f, 1.0f));
                face.Order = r;
                float size = nursery ? 0.045f : Next(rnd, 0.022f, 0.040f);
                Splinter(b, rnd, Flat(r, turn, Bell(rnd) * 0.014f), new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn)), size * 1.7f, size * 0.7f, 0.012f / (r + 0.16f), face);
            }

            // the bulge: a low dome of facets
            FacetMesh.Ball(2, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] = Vector3.Scale(points[i], new Vector3(0.17f, 0.085f, 0.17f)) * (1 + 0.14f * (FacetMesh.Chance(i, seed) - 0.5f));
            b.Solid(points, triangles, t =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(Color.Lerp(Red, Hot, FacetMesh.Chance(t, 3)), FacetMesh.Chance(t, seed), 1.45f);
                face.Order = 0.1f;
                return face;
            });
        }

        /// <summary>
        /// The cloud the Sun fell out of: a ragged heap of gas and dust, thicker in lumps, drawn round into a swirl, with a first light
        /// where it has fallen together. It has no rings and no round edge, so that no one takes it for the Sun with its planets.
        /// </summary>
        public static void Nebula(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            // where its lumps lie (turn, how far out, how broad)
            (float turn, float far, float broad)[] lumps = { (0, 0, 0.34f), (0.5f, 0.55f, 0.24f), (1.7f, 0.68f, 0.19f), (2.7f, 0.46f, 0.23f), (3.9f, 0.70f, 0.20f), (5.0f, 0.56f, 0.25f), (5.8f, 0.86f, 0.12f) };
            foreach ((float turn, float far, float broad) in lumps) // the dark of each, one lying over another
            {
                Vector3 centre = Flat(far, turn, -0.05f);
                const int sides = 11;
                float[] edge = new float[sides];
                for (int k = 0; k < sides; k++) edge[k] = broad * Next(rnd, 1.0f, 1.55f);
                for (int k = 0; k < sides; k++)
                    b.Shard(centre, centre + Flat(edge[k], k * 2 * Mathf.PI / sides, 0), centre + Flat(edge[(k + 1) % sides], (k + 1) * 2 * Mathf.PI / sides, 0), Look(rnd, Black, -1, 0.72f), 0);
            }

            foreach ((float turn, float far, float broad) in lumps)
            {
                Vector3 centre = Flat(far, turn, 0);
                int n = Some(Mathf.RoundToInt(900 * broad * broad) + 14);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = centre + new Vector3(Bell(rnd), Bell(rnd) * 0.25f, Bell(rnd)) * broad * 0.48f;
                    float r = new Vector2(p.x, p.z).magnitude, inward = Mathf.Clamp01(1 - r);
                    Color tone = Color.Lerp(Deep, Color.Lerp(Red, Hot, inward), Next(rnd, 0.35f, 1f));
                    FacetMesh.Face face = Look(rnd, tone, Next(rnd, 0.8f, 1.6f));
                    face.Order = r;
                    // drawn out round the middle, and a little toward it
                    Vector2 round = new Vector2(-p.z, p.x).normalized - new Vector2(p.x, p.z).normalized * 0.45f;
                    float length = Next(rnd, 0.06f, 0.14f);
                    Splinter(b, rnd, p, round, length, length * 0.42f, Mathf.Min(0.0035f * Mathf.Pow(Mathf.Max(r, 0.15f), -1.5f), 0.04f), face);
                }
            }

            // the first light in the middle
            FacetMesh.Ball(2, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] *= 0.115f;
            b.Solid(points, triangles, t =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(Color.Lerp(Red, Hot, FacetMesh.Chance(t, 9)), FacetMesh.Chance(t, seed), 1.7f);
                face.Order = 0.1f;
                return face;
            });
            Lift(b, rnd, Some(34), 0.12f, 0.20f, 0.05f, Hot, 1.3f);
        }

        /// <summary>A small cut ball on a way round the middle.</summary>
        static void World(FacetMesh b, float way, float at, float rate, float radius, Color tone, float light, int seed)
        {
            FacetMesh.Ball(1, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] *= radius;
            b.Orbit = new Vector4(way, 0, at, rate);
            b.Solid(points, triangles, t => FacetMesh.Face.Of(tone, FacetMesh.Chance(t, seed), light));
            b.Orbit = default;
        }

        /// <summary>Splinters that leave a ball and go out in the dark again.</summary>
        static void Lift(FacetMesh b, System.Random rnd, int n, float radius, float far, float size, Color tone, float light)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Economy.Land.PointBodies.RandomDir(rnd);
                Vector3 side = Vector3.Cross(d, Economy.Land.PointBodies.RandomDir(rnd)).normalized;
                float s = size * Next(rnd, 0.6f, 1.4f), go = far * Next(rnd, 0.3f, 1.3f);
                Vector3 at = d * radius;
                b.Drift = new Vector4(d.x * go, d.y * go, d.z * go, Next(rnd, 0.045f, 0.10f));
                b.Start = Next(rnd);
                b.Shard(at + d * s * 1.5f, at + side * s * 0.4f, at - side * s * 0.4f, Look(rnd, tone, light * Next(rnd, 0.7f, 1.3f)), 0.3f);
            }

            b.Drift = default;
            b.Start = 0;
        }

        // ------------------------------------------------------------------ balls

        /// <summary>The Sun: a ball of hot facets that change their tone slowly, darker spots, and shards that lift off it.</summary>
        public static void Sun(FacetMesh b, float id, int seed, int level)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            FacetMesh.Ball(level, out List<Vector3> points, out List<int> triangles);
            b.Solid(points, triangles, t =>
            {
                Vector3 p = Middle(points, triangles, t);
                float cell = Mathf.PerlinNoise(p.x * 3.4f + 9, p.y * 3.4f + p.z * 2.7f + 4);
                bool spot = cell < 0.24f && Mathf.Abs(p.y) < 0.5f;
                float heat = Mathf.Clamp01(cell * 2.2f - 0.55f + 0.7f * (FacetMesh.Chance(t, 5) - 0.5f));
                Color tone = spot ? Deep : Color.Lerp(Red, new Color(1f, 0.125f, 0.018f), heat);
                FacetMesh.Face face = FacetMesh.Face.Of(tone, FacetMesh.Chance(t, seed), spot ? 0.6f : 0.75f + 0.3f * heat);
                face.Order = 0.5f * (p.y + 1);
                return face;
            });
            // prominences close about it, and long splinters far out
            Lift(b, rnd, Some(60), 1.02f, 0.35f, 0.125f, Hot, 1.4f);
            Lift(b, rnd, Some(26), 1.10f, 1.10f, 0.100f, Red, 1.5f);
        }

        /// <summary>The planets' ways round the Sun and the worlds on them, evenly spaced so that each can be seen; radius 1 is
        /// the outermost, the Sun's own radius about 0.2.</summary>
        public static void Planets(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.14f, 0.95f);
            float[] size = { 0.034f, 0.046f, 0.048f, 0.040f, 0.095f, 0.084f, 0.064f, 0.062f };
            for (int k = 0; k < size.Length; k++)
            {
                float r = Mathf.Lerp(0.34f, 1f, k / 7f);
                // the way round is cut too: short thin facets with gaps between them
                int n = Mathf.RoundToInt(2 * Mathf.PI * r / 0.085f);
                float da = 2 * Mathf.PI / n, wide = 0.0085f;
                for (int i = 0; i < n; i++)
                {
                    float a = i * da;
                    FacetMesh.Face face = Look(rnd, Red, 1.15f);
                    b.Shard(Flat(r - wide, a, 0), Flat(r + wide, a + da * 0.36f, 0), Flat(r - wide, a + da * 0.72f, 0), face, 0.2f);
                }

                World(b, r, Next(rnd), 0.021f * Mathf.Pow(0.34f / r, 1.5f), size[k], Color.Lerp(Red, Hot, k is 4 or 5 ? 0.8f : 0.3f), 1.7f, seed + k);
            }

            // the Sun in the middle: without it these are only rings
            FacetMesh.Ball(1, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] *= 0.20f;
            b.Solid(points, triangles, t => FacetMesh.Face.Of(Color.Lerp(Red, Hot, FacetMesh.Chance(t, 5)), FacetMesh.Chance(t, seed), 1.7f));
        }

        static Vector3 Middle(List<Vector3> points, List<int> triangles, int t) =>
            ((points[triangles[3 * t]] + points[triangles[3 * t + 1]] + points[triangles[3 * t + 2]]) / 3).normalized;

        /// <summary>
        /// A world: a ball of facets that turns. The young Earth is plates of dark crust with light in the seams between them; the
        /// Earth as it is shows its lands and its ice, the coast following the facets; the Moon its seas.
        /// </summary>
        public static void World(FacetMesh b, float id, WorldFace face, int seed, int level)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            FacetMesh.Ball(level, out List<Vector3> points, out List<int> triangles);
            int n = triangles.Count / 3;

            Vector3[] plates = new Vector3[22];
            for (int i = 0; i < plates.Length; i++)
                plates[i] = (Even(i, plates.Length) + new Vector3(Next(rnd, -0.3f, 0.3f), Next(rnd, -0.3f, 0.3f), Next(rnd, -0.3f, 0.3f))).normalized;
            int[] plate = new int[n];
            var beside = new Dictionary<(int, int), (int first, int second)>();
            if (face == WorldFace.Young)
                for (int t = 0; t < n; t++)
                {
                    Vector3 p = Middle(points, triangles, t);
                    float bend = Mathf.PerlinNoise(p.x * 3.2f + 11, p.y * 3.8f + p.z * 2.7f + 5) - 0.5f;
                    Vector3 q = (p + new Vector3(bend, -bend, bend) * 0.34f).normalized;
                    float near = -2;
                    for (int k = 0; k < plates.Length; k++)
                    {
                        float d = Vector3.Dot(q, plates[k]);
                        if (d <= near) continue;
                        near = d;
                        plate[t] = k;
                    }

                    for (int side = 0; side < 3; side++)
                    {
                        (int, int) edge = Side(triangles[3 * t + (side + 1) % 3], triangles[3 * t + (side + 2) % 3]);
                        beside[edge] = beside.TryGetValue(edge, out (int first, int second) e) ? (e.first, t) : (t, -1);
                    }
                }

            b.Solid(points, triangles, t =>
            {
                Vector3 p = Middle(points, triangles, t);
                Color tone;
                float light;
                Vector3 seams = Vector3.zero;
                if (face == WorldFace.Today)
                {
                    // seen from space with north up, east lies to the right: longitude runs against the turn
                    float east = Mathf.Repeat(-Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg + 180, 360) - 180, north = Mathf.Asin(Mathf.Clamp(p.y, -1, 1)) * Mathf.Rad2Deg;
                    bool ice = north > 76 || north < -70 || Within(Greenland, east, north);
                    bool land = Lands(east, north);
                    tone = ice ? Color.Lerp(White, Color.white, 0.3f) : land ? Color.Lerp(Red, Hot, 0.55f) : Deep;
                    light = ice ? 1.2f : land ? 1.45f : 0.9f;
                }
                else if (face == WorldFace.Moon)
                {
                    float sea = Mathf.PerlinNoise(p.x * 1.9f + 3, p.y * 1.9f + p.z * 1.2f + 7);
                    tone = Color.Lerp(Color.Lerp(Deep, Red, 0.35f), Color.Lerp(Red, Hot, 0.9f), Mathf.Clamp01(sea * 2.6f - 0.75f));
                    light = 1.25f;
                }
                else
                {
                    tone = Color.Lerp(Deep, Red, 0.05f + 0.35f * FacetMesh.Chance(plate[t], seed + 2));
                    light = 0.75f + 0.35f * FacetMesh.Chance(plate[t], seed + 4);
                    for (int side = 0; side < 3; side++)
                    {
                        (int, int) edge = Side(triangles[3 * t + (side + 1) % 3], triangles[3 * t + (side + 2) % 3]);
                        (int first, int second) = beside[edge];
                        int other = first == t ? second : first;
                        if (other < 0 || plate[other] == plate[t]) continue;
                        // some seams stand wide open, some have healed
                        float open = FacetMesh.Chance(edge.Item1 * 977 + edge.Item2, seed);
                        seams[side] = open < 0.18f ? 0 : 0.35f + 0.65f * open;
                    }
                }

                FacetMesh.Face look = FacetMesh.Face.Of(tone, FacetMesh.Chance(t, seed), light);
                look.Seam = seams;
                look.Order = 0.5f * (p.y + 1);
                return look;
            });
        }

        static (int, int) Side(int a, int b) => a < b ? (a, b) : (b, a);

        /// <summary>What quiets the strands behind a name on the red ground.</summary>
        public static readonly Color32 NameShade = Tint(0.008f, 0.0006f, 0.0008f, 0.82f);

        /// <summary>A rock from between the planets: a lumpy stone of a few facets, glowing on the side it falls with (towards +z),
        /// splinters trailing behind it.</summary>
        public static void Rock(FacetMesh b, float id, int seed, int level)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            FacetMesh.Ball(level, out List<Vector3> points, out List<int> triangles);
            float a = Next(rnd) * 9, c = Next(rnd) * 9;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 p = points[i];
                float lump = 0.86f + 0.16f * Mathf.Sin(p.x * 3.1f + a) + 0.13f * Mathf.Sin(p.y * 4.3f + c) + 0.16f * FacetMesh.Chance(i, seed);
                points[i] = p * lump;
            }

            b.Solid(points, triangles, t =>
            {
                Vector3 p = Middle(points, triangles, t);
                float hot = Mathf.Clamp01(0.5f + 0.5f * p.z), pit = FacetMesh.Chance(t, seed + 1);
                return FacetMesh.Face.Of(Color.Lerp(Color.Lerp(Deep, Red, pit), White, 0.8f * hot * hot * hot), FacetMesh.Chance(t, seed), 0.8f + 0.9f * hot * hot);
            });

            // what burns off trails behind it
            for (int i = 0, m = Some(level > 1 ? 60 : 24); i < m; i++)
            {
                Vector3 from = Quaternion.Euler(0, 0, 360 * Next(rnd)) * new Vector3(Next(rnd, 0.2f, 0.95f), 0, -0.45f);
                Vector3 away = new Vector3(-0.4f * from.x, -0.4f * from.y, -Next(rnd, 2.5f, 7f));
                b.Drift = new Vector4(away.x, away.y, away.z, Next(rnd, 0.5f, 1.1f));
                b.Start = Next(rnd);
                float s = Next(rnd, 0.09f, 0.18f);
                Vector3 side = new Vector3(-from.y, from.x, 0).normalized * s * 0.5f;
                b.Shard(from + Vector3.forward * s, from + side - Vector3.forward * s * 1.8f, from - side, Look(rnd, Hot, 1.5f), 0.3f);
            }

            b.Drift = default;
            b.Start = 0;
        }

        /// <summary>The light of a strike: a ball of it and the ring that runs ahead.</summary>
        public static void Flash(MoteMeshBuilder b, float id)
        {
            b.Shape(MoteKind.Glow, Vector3.zero, 1f, Tint(1f, 0.06f, 0.016f), 1.1f, id, 0, 0.7f);
            b.Shape(MoteKind.Glow, Vector3.zero, 0.5f, Tint(1f, 0.24f, 0.08f), 1.4f, id, 0, 0.8f);
            b.Shape(MoteKind.Ring, Vector3.zero, 0.72f, Tint(1f, 0.10f, 0.03f, 0.30f), 1f, id, 1.5f);
        }

        /// <summary>
        /// The great clusters: galaxies, each a splinter, stream down branching threads toward the place that pulls them all, like
        /// rivers to a sea, inside the border beyond which they flow elsewhere.
        /// </summary>
        /// <returns>Where our galaxy is among them: on one of the threads, far from the middle.</returns>
        public static Vector3 Web(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.28f, 0.88f);
            Vector2 sink = new Vector2(-0.12f, 0.04f);
            float[] border = new float[64];
            int branches = 8;
            Vector3 ours = default;
            for (int k = 0; k < branches; k++)
            {
                float a = 2 * Mathf.PI * (k + 0.55f * Next(rnd)) / branches;
                Stream(sink, a, 1, null, Next(rnd, 0.80f, 1.02f));
            }

            void Stream(Vector2 from, float angle, int depth, Vector2[] below, float reach)
            {
                // outward from the sink in small steps, bending a little; the galaxies run back along it
                const int steps = 18;
                int at = below?.Length ?? 0;
                Vector2[] path = new Vector2[at + steps];
                below?.CopyTo(path, 0);
                Vector2 p = from;
                float bend = Next(rnd, -0.05f, 0.05f), length = (reach - (from - sink).magnitude) / steps;
                if (length < 0.006f) return;
                for (int i = 0; i < steps; i++)
                {
                    path[at + i] = p;
                    angle += bend + Next(rnd, -0.09f, 0.09f);
                    p += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * length;
                    int bin = (int)(Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (2 * Mathf.PI), 1) * border.Length) % border.Length;
                    border[bin] = Mathf.Max(border[bin], p.magnitude);
                }

                if (depth == 1 && ours == default) ours = new Vector3(path[at + steps * 3 / 4].x, 0.02f, path[at + steps * 3 / 4].y);

                int count = Some(depth == 1 ? 54 : depth == 2 ? 17 : 8);
                float thick = depth == 1 ? 0.014f : depth == 2 ? 0.009f : 0.006f, big = depth == 1 ? 0.048f : depth == 2 ? 0.036f : 0.028f;
                for (int i = 0; i < count; i++)
                {
                    float s = (i + Next(rnd)) / count * (path.Length - 1.001f);
                    int j = (int)s;
                    Vector2 q = Vector2.Lerp(path[j], path[j + 1], s - j), way = path[Mathf.Max(0, j - 1)] - path[j + 1];
                    q += new Vector2(Bell(rnd), Bell(rnd)) * thick;
                    float near = 1 - s / path.Length;
                    Color c = Color.Lerp(Color.Lerp(Deep, Red, 0.55f + 0.45f * near), Hot, near * near);
                    FacetMesh.Face face = Look(rnd, c, Next(rnd, 1.2f, 2.1f));
                    face.Order = 1 - (q - sink).magnitude;
                    Vector2 toward = way.normalized * 0.075f;
                    b.Drift = new Vector4(toward.x, 0, toward.y, Next(rnd, 0.06f, 0.11f));
                    b.Start = Next(rnd);
                    float size = big * Next(rnd, 0.7f, 1.3f);
                    Splinter(b, rnd, new Vector3(q.x, Bell(rnd) * 0.012f, q.y), way, size * 1.7f, size * 0.55f, 0, face);
                }

                b.Drift = default;
                b.Start = 0;

                // a cluster where the thread begins
                Vector2 tip = path[path.Length - 1];
                b.Stone(new Vector3(tip.x, 0, tip.y), 0.017f, Look(rnd, Hot, 1.5f), 0.6f);
                if (depth >= 3) return;
                int forks = depth == 1 ? 6 : 4;
                for (int f = 0; f < forks; f++)
                {
                    int j = at + Mathf.Clamp(Mathf.RoundToInt(Next(rnd, 0.18f, 0.85f) * steps), 1, steps - 1);
                    Vector2[] stem = new Vector2[j];
                    Array.Copy(path, stem, j);
                    float side = (f & 1) == 0 ? 1 : -1;
                    Stream(path[j], Mathf.Atan2(path[j].y - path[j - 1].y, path[j].x - path[j - 1].x) + side * Next(rnd, 0.45f, 0.95f), depth + 1, stem,
                        Next(rnd, 0.72f, 1.04f));
                }
            }

            // where they all go: a heap of facets
            FacetMesh.Ball(1, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] = Vector3.Scale(points[i], new Vector3(0.070f, 0.040f, 0.070f)) + new Vector3(sink.x, 0, sink.y);
            b.Solid(points, triangles, t => FacetMesh.Face.Of(Color.Lerp(Hot, White, FacetMesh.Chance(t, 3)), FacetMesh.Chance(t, seed), 1.9f));

            // the border, a little outside the farthest galaxies, smoothed: a dashed line of thin facets
            for (int pass = 0; pass < 5; pass++)
            {
                float first = border[0], last = border[border.Length - 1];
                for (int i = 0; i < border.Length; i++)
                {
                    float before = i > 0 ? border[i - 1] : last, after = i < border.Length - 1 ? border[i + 1] : first;
                    border[i] = Mathf.Max(border[i], 0.5f * (before + after)) * 0.5f + 0.25f * (before + after);
                }
            }

            const int dashes = 90;
            float Edge(float t)
            {
                float x = Mathf.Repeat(t, 1) * border.Length;
                int j = (int)x % border.Length;
                return Mathf.Lerp(border[j], border[(j + 1) % border.Length], x - (int)x) + 0.07f;
            }

            for (int i = 0; i < dashes; i++)
            {
                float t0 = i / (float)dashes, t1 = (i + 0.7f) / dashes, a0 = 2 * Mathf.PI * (t0 + 0.5f / border.Length), a1 = 2 * Mathf.PI * (t1 + 0.5f / border.Length);
                b.Shard(Flat(Edge(t0) - 0.007f, a0, 0), Flat(Edge((t0 + t1) / 2) + 0.009f, (a0 + a1) / 2, 0), Flat(Edge(t1) - 0.007f, a1, 0), Look(rnd, Red, 1.0f), 0.3f);
            }

            return ours;
        }

        /// <summary>
        /// Where the rocky planets are: the Sun small in the middle, the ways of the four of rock with their worlds, and outside them the
        /// belt of broken rock that ends it. The ways are evenly spaced so that each can be seen; radius 1 is the belt's outer edge.
        /// </summary>
        public static void Rocky(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.14f, 0.95f);
            float[] size = { 0.050f, 0.075f, 0.080f, 0.062f };
            for (int k = 0; k < size.Length; k++)
            {
                float r = 0.27f + 0.145f * k;
                Dashes(b, rnd, r, 0.008f, Mathf.RoundToInt(2 * Mathf.PI * r / 0.085f), 1.1f);
                World(b, r, Next(rnd), 0.021f * Mathf.Pow(0.27f / r, 1.5f), size[k], Color.Lerp(Red, Hot, k == 2 ? 0.9f : 0.45f), 1.5f, seed + k);
            }

            // the belt: broken rock, the inner of it a little faster
            for (int i = 0, n = Some(170); i < n; i++)
            {
                float r = 0.92f + 0.05f * Bell(rnd), turn = Next(rnd) * 2 * Mathf.PI, s = Next(rnd, 0.040f, 0.075f);
                FacetMesh.Face face = Look(rnd, Color.Lerp(Red, Hot, Next(rnd, 0.3f, 1f)), Next(rnd, 1.1f, 2.0f));
                face.Order = r;
                Splinter(b, rnd, Flat(Mathf.Clamp(r, 0.85f, 1.02f), turn, Bell(rnd) * 0.014f), new Vector2(Bell(rnd), Bell(rnd)), s * 1.2f, s * 0.8f, 0.004f / r, face);
            }

            // the Sun, too small here to show its own face
            FacetMesh.Ball(1, out List<Vector3> points, out List<int> triangles);
            for (int i = 0; i < points.Count; i++) points[i] *= 0.135f;
            b.Solid(points, triangles, t => FacetMesh.Face.Of(Color.Lerp(Hot, White, FacetMesh.Chance(t, 3)), FacetMesh.Chance(t, seed), 1.7f));
        }

        /// <summary>One of us, about as tall as the mark is wide: head, body, arms and legs cut from a few facets, before a round of dark
        /// so that it reads among the blades. Its front looks toward -z.</summary>
        public static void Person(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            const int sides = 28;
            Vector3 Round(float r, int k, float behind) =>
                new Vector3(r * Mathf.Cos(k * 2 * Mathf.PI / sides), r * Mathf.Sin(k * 2 * Mathf.PI / sides), behind);
            for (int k = 0; k < sides; k++)
            {
                b.Shard(new Vector3(0, 0, 0.30f), Round(0.95f, k + 1, 0.30f), Round(0.95f, k, 0.30f), Look(rnd, Black, -1, 0.95f), 0);
                b.Shard(Round(0.95f, k, 0.30f), Round(0.95f, k + 1, 0.30f), Round(1.06f, k, 0.30f), Look(rnd, Black, -1, 0.45f), 0);
                if (k % 4 != 3) b.Shard(Round(0.99f, k, 0.28f), Round(1.04f, k, 0.28f), Round(1.02f, k + 1, 0.28f), Look(rnd, Red, 1.1f), 0.3f);
            }

            // a limb or a trunk: a cut prism from one middle to another, as broad and as deep at each end as said
            void Part(Vector3 from, Vector2 wideFrom, Vector3 to, Vector2 wideTo, int round, Color tone, float light)
            {
                Vector3 along = (to - from).normalized, side = Vector3.Cross(along, Vector3.forward).normalized, deep = Vector3.Cross(side, along);
                List<Vector3> points = new List<Vector3>();
                List<int> triangles = new List<int>();
                for (int end = 0; end < 2; end++)
                {
                    Vector3 middle = end == 0 ? from : to;
                    Vector2 wide = end == 0 ? wideFrom : wideTo;
                    for (int k = 0; k < round; k++)
                    {
                        float a = (k + 0.5f) * 2 * Mathf.PI / round;
                        points.Add(middle + side * (wide.x * Mathf.Cos(a)) + deep * (wide.y * Mathf.Sin(a)));
                    }
                }

                points.Add(from);
                points.Add(to);
                Vector3 heart = (from + to) / 2;
                void Cut(int i, int j, int k)
                {
                    Vector3 p = points[i], q = points[j], r = points[k];
                    bool inward = Vector3.Dot(Vector3.Cross(q - p, r - p), (p + q + r) / 3 - heart) < 0;
                    triangles.Add(i);
                    triangles.Add(inward ? k : j);
                    triangles.Add(inward ? j : k);
                }

                for (int k = 0; k < round; k++)
                {
                    int l = (k + 1) % round;
                    Cut(k, l, round + l);
                    Cut(k, round + l, round + k);
                    Cut(2 * round, l, k);
                    Cut(2 * round + 1, round + k, round + l);
                }

                float own = Next(rnd);
                b.Solid(points, triangles, t => FacetMesh.Face.Of(tone, FacetMesh.Chance(t, seed + (int)(own * 97)), light));
            }

            Color skin = Color.Lerp(Red, Hot, 0.75f), coat = Color.Lerp(Red, Hot, 0.35f);
            FacetMesh.Ball(1, out List<Vector3> head, out List<int> faces);
            for (int i = 0; i < head.Count; i++) head[i] = Vector3.Scale(head[i], new Vector3(0.150f, 0.172f, 0.150f)) + new Vector3(0, 0.62f, 0);
            b.Solid(head, faces, t => FacetMesh.Face.Of(Color.Lerp(skin, White, 0.35f * FacetMesh.Chance(t, 3)), FacetMesh.Chance(t, seed), 1.6f));
            Part(new Vector3(0, 0.42f, 0), new Vector2(0.245f, 0.125f), new Vector3(0, -0.04f, 0), new Vector2(0.150f, 0.105f), 8, coat, 1.45f);
            Part(new Vector3(0, -0.03f, 0), new Vector2(0.155f, 0.110f), new Vector3(0, -0.17f, 0), new Vector2(0.175f, 0.105f), 8, coat, 1.15f);
            foreach (int s in new[] { -1, 1 })
            {
                Part(new Vector3(s * 0.095f, -0.14f, 0), new Vector2(0.088f, 0.085f), new Vector3(s * 0.130f, -0.80f, 0), new Vector2(0.048f, 0.050f), 6, coat, 1.3f);
                Part(new Vector3(s * 0.265f, 0.37f, 0), new Vector2(0.072f, 0.068f), new Vector3(s * 0.385f, -0.10f, 0), new Vector2(0.040f, 0.040f), 6, skin, 1.35f);
                Part(new Vector3(s * 0.130f, -0.80f, 0), new Vector2(0.050f, 0.050f), new Vector3(s * 0.185f, -0.83f, -0.05f), new Vector2(0.040f, 0.030f), 4, skin, 1.1f);
            }
        }

        // ------------------------------------------------------------------ the sizes that had no body

        /// <summary>A round band of thin facets with gaps between them.</summary>
        static void Dashes(FacetMesh b, System.Random rnd, float radius, float wide, int n, float light)
        {
            float da = 2 * Mathf.PI / n;
            for (int i = 0; i < n; i++)
            {
                float a = i * da;
                b.Shard(Flat(radius - wide, a, 0), Flat(radius + wide, a + da * 0.36f, 0), Flat(radius - wide, a + da * 0.72f, 0), Look(rnd, Red, light), 0.3f);
            }
        }

        /// <summary>
        /// All we can see: a round field of galaxies, each a splinter, gathered into knots and threads with empty rooms between them,
        /// inside the edge from beyond which no light has arrived.
        /// </summary>
        /// <returns>Where our supercluster lies in it: a knot of its threads, well away from the middle.</returns>
        public static Vector3 Sky(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.14f, 0.94f);

            // galaxies are gathered into knots, some rich, some poor, with wide empty rooms between them: splinters only, no line joins them
            const int knots = 46;
            Vector2 ours = default;
            for (int i = 0; i < knots; i++)
            {
                float r = 0.93f * Mathf.Sqrt((i + 0.5f) / knots), a = i * 2.39996323f;
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r + new Vector2(Next(rnd, -0.08f, 0.08f), Next(rnd, -0.08f, 0.08f));
                if (i == knots / 3) ours = at;
                float rich = Next(rnd);
                rich *= rich;
                int n = Some(5 + Mathf.RoundToInt(20 * rich));
                Vector2 drawn = new Vector2(Mathf.Cos(Next(rnd, 0, 6.28f)), Mathf.Sin(Next(rnd, 0, 6.28f)));
                for (int k = 0; k < n; k++)
                {
                    // a knot is drawn out one way
                    Vector2 q = at + drawn * Bell(rnd) * (0.022f + 0.04f * rich) + new Vector2(Bell(rnd), Bell(rnd)) * 0.017f;
                    FacetMesh.Face face = Look(rnd, Color.Lerp(Red, Hot, Next(rnd)), Next(rnd, 1.0f, 1.9f));
                    face.Order = q.magnitude;
                    Splinter(b, rnd, new Vector3(q.x, Bell(rnd) * 0.012f, q.y), new Vector2(Bell(rnd), Bell(rnd)), Next(rnd, 0.036f, 0.062f), 0.030f, 0, face);
                }

                if (rich > 0.3f) b.Stone(new Vector3(at.x, 0.012f, at.y), 0.020f + 0.020f * rich, Look(rnd, White, 1.6f), 0.6f);
            }

            // and a few on their own between them
            for (int i = Some(90); i > 0; i--)
            {
                float r = 0.98f * Mathf.Sqrt(Next(rnd)), a = Next(rnd, 0, 6.28f);
                Splinter(b, rnd, Flat(r, a, 0), new Vector2(Bell(rnd), Bell(rnd)), Next(rnd, 0.022f, 0.036f), 0.018f, 0, Look(rnd, Red, Next(rnd, 0.7f, 1.2f)));
            }

            Dashes(b, rnd, 1.07f, 0.018f, 64, 1.3f);
            return new Vector3(ours.x, 0.02f, ours.y);
        }

        /// <summary>The stars around us: a loose ball of cut stars of different sizes, the Sun a small one in the middle.</summary>
        public static void Stars(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.10f, 0.86f);
            Dashes(b, rnd, 1.04f, 0.010f, 48, 0.55f);
            const int stars = 42;
            for (int i = 0; i < stars; i++)
            {
                // evenly round, unevenly far out, and a few much larger than the rest, as stars are
                Vector3 d = Even(i, stars);
                float far = 0.26f + 0.70f * Mathf.Pow(Next(rnd), 0.55f), big = Next(rnd);
                float size = big > 0.90f ? Next(rnd, 0.11f, 0.14f) : big > 0.65f ? Next(rnd, 0.065f, 0.085f) : Next(rnd, 0.034f, 0.052f);
                Color tone = big > 0.90f ? Color.Lerp(Hot, White, Next(rnd)) : Color.Lerp(Red, Hot, Next(rnd));
                Vector3 at = Vector3.Scale(d, new Vector3(far, far * 0.8f, far));
                Star(b, rnd, at, size, tone, big > 0.90f ? 1.9f : 1.5f);
            }

            Star(b, rnd, Vector3.zero, 0.075f, White, 2.2f);
        }

        /// <summary>A star: a cut stone, and on each of its six points a short spike.</summary>
        static void Star(FacetMesh b, System.Random rnd, Vector3 at, float size, Color tone, float light)
        {
            FacetMesh.Face face = Look(rnd, tone, light);
            face.Order = at.magnitude;
            b.Stone(at, size * 0.72f, face);
            foreach (Vector3 way in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up, Vector3.down })
            {
                Vector3 side = Vector3.Cross(way, way.y == 0 ? Vector3.up : Vector3.right).normalized * size * 0.24f;
                b.Shard(at + way * size * 1.9f, at + side, at - side, face, 0.25f);
            }
        }

        /// <summary>The coast of a large country that is no country, drawn by hand (x, z, once round): a broad body of land with a long
        /// neck to the west, two gulfs and a foot to the south, so that it is taken for a land and not for a star.</summary>
        static readonly float[] Coast =
        {
            -1.02f, 0.10f, -0.86f, 0.26f, -0.60f, 0.22f, -0.56f, 0.50f, -0.34f, 0.70f, -0.02f, 0.66f, 0.14f, 0.78f, 0.46f, 0.76f, 0.72f, 0.62f, 0.62f, 0.40f, 0.82f, 0.30f, 0.94f, 0.04f,
            0.80f, -0.22f, 0.86f, -0.44f, 0.62f, -0.54f, 0.36f, -0.44f, 0.22f, -0.56f, 0.30f, -0.82f, 0.14f, -0.94f, -0.04f, -0.74f, -0.10f, -0.54f, -0.40f, -0.60f, -0.68f, -0.46f,
            -0.60f, -0.22f, -0.78f, -0.08f
        };

        /// <summary>Where the village of a country lies, and so where the country is left to open into a village.</summary>
        public static readonly Vector3 CountryHome = new Vector3(0.16f, 0.13f, -0.10f);

        /// <summary>A large country: a cut piece of land with its coast, hills and rivers, in a dark sea.</summary>
        public static void Country(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.14f, 0.95f);
            const float high = 0.085f;
            int n = Coast.Length / 2;
            Vector3 Shore(int k, float y) => new Vector3(Coast[2 * ((k + n) % n)], y, Coast[2 * ((k + n) % n) + 1]);
            Vector3 middle = new Vector3(0.06f, high + 0.035f, 0.06f);
            Vector3 Inner(int k)
            {
                Vector3 p = Vector3.Lerp(middle, (Shore(k, 0) + Shore(k + 1, 0)) / 2, 0.55f);
                p.y = high + 0.03f * FacetMesh.Chance((k + n) % n, seed);
                return p;
            }

            void Land(Vector3 p, Vector3 q, Vector3 r)
            {
                FacetMesh.Face face = Look(rnd, Color.Lerp(Deep, Hot, Next(rnd, 0.45f, 0.85f)), Next(rnd, 0.8f, 1.25f));
                face.Order = 0.5f * ((p + q + r) / 3).magnitude;
                b.Shard(p, q, r, face, 0.10f);
            }

            for (int k = 0; k < n; k++)
            {
                Land(Shore(k, high), Shore(k + 1, high), Inner(k));
                Land(Inner(k - 1), Shore(k, high), Inner(k));
                Land(Inner(k - 1), Inner(k), middle);
                // the cliff to the sea, and the coast that is the sign of a land
                FacetMesh.Face wall = Look(rnd, Deep, 0.9f);
                b.Shard(Shore(k, 0), Shore(k + 1, 0), Shore(k, high), wall, 0);
                b.Shard(Shore(k + 1, 0), Shore(k + 1, high), Shore(k, high), wall, 0);
                Line(b, rnd, Shore(k, high + 0.008f), Shore(k + 1, high + 0.008f), 0.020f, White, 1.3f);
            }

            // a river to each of two coasts, and a range of hills
            foreach (int mouth in new[] { 5, 18 })
            {
                Vector3 from = new Vector3(-0.08f, high + 0.05f, 0.02f), to = Shore(mouth, high + 0.012f);
                Vector3 before = from;
                for (int i = 1; i <= 6; i++)
                {
                    Vector3 p = Vector3.Lerp(from, to, i / 6f) + new Vector3(Next(rnd, -0.06f, 0.06f), 0, Next(rnd, -0.06f, 0.06f)) * (i < 6 ? 1 : 0);
                    p.y = high + 0.045f;
                    Line(b, rnd, before, p, 0.012f, Deep, 0.5f);
                    before = p;
                }
            }

            for (int i = 0; i < 9; i++)
            {
                Vector3 at = new Vector3(-0.42f + 0.085f * i + Next(rnd, -0.03f, 0.03f), high + 0.03f, 0.34f - 0.055f * i + Next(rnd, -0.05f, 0.05f));
                float s = Next(rnd, 0.055f, 0.085f);
                b.Stone(at, new Vector3(s, 0, 0), new Vector3(0, s * 1.3f, 0), new Vector3(0, 0, s), Look(rnd, Hot, 1.2f));
            }

            // two islands off its coasts
            foreach (Vector3 at in new[] { new Vector3(0.74f, 0, -0.74f), new Vector3(-0.90f, 0, 0.56f) })
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 2 * Mathf.PI / 5, c = (k + 1) * 2 * Mathf.PI / 5;
                    Land(at + Vector3.up * 0.07f, at + Flat(0.11f + 0.04f * FacetMesh.Chance(k, seed), a, 0.02f), at + Flat(0.11f + 0.04f * FacetMesh.Chance((k + 1) % 5, seed), c, 0.02f));
                }

            // towns: small bright stones
            for (int i = 0; i < 11; i++)
            {
                float r = Next(rnd, 0.1f, 0.55f), a = Next(rnd, 0, 6.28f);
                b.Stone(Flat(r, a, high + 0.05f), 0.016f, Look(rnd, White, 1.6f), 0.8f);
            }
        }

        /// <summary>A thin bar between two places of a plane.</summary>
        static void Line(FacetMesh b, System.Random rnd, Vector3 from, Vector3 to, float wide, Color tone, float light)
        {
            Vector3 side = Vector3.Cross(Vector3.up, to - from).normalized * wide * 0.5f;
            FacetMesh.Face face = Look(rnd, tone, light);
            b.Shard(from - side, to - side, to + side, face, 0.4f);
            b.Shard(from - side, to + side, from + side, face, 0.4f);
        }

        /// <summary>A village: ten houses with their roofs, a road between them, and fields round them.</summary>
        public static void Village(FacetMesh b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Id = id;
            Ground(b, rnd, 1.14f, 0.95f);

            // fields: flat facets of two tones, a ring round the houses
            const int sides = 18;
            for (int k = 0; k < sides; k++)
            {
                float a = k * 2 * Mathf.PI / sides, c = (k + 0.92f) * 2 * Mathf.PI / sides;
                FacetMesh.Face field = Look(rnd, Color.Lerp(Deep, Red, (k % 3) * 0.3f), 0.55f);
                b.Shard(Flat(0.74f, a, -0.01f), Flat(1.04f, a, -0.01f), Flat(1.04f, c, -0.01f), field, 0.2f);
                b.Shard(Flat(0.74f, a, -0.01f), Flat(1.04f, c, -0.01f), Flat(0.74f, c, -0.01f), field, 0.2f);
            }

            // the road, winding across
            Vector3 Road(float t) => new Vector3(-1.02f + 2.04f * t, 0.005f, 0.17f * Mathf.Sin(t * 6.6f + 0.6f));
            const int pieces = 14;
            for (int i = 0; i < pieces; i++) Line(b, rnd, Road(i / (float)pieces), Road((i + 1f) / pieces), 0.11f, Color.Lerp(Red, Hot, 0.7f), 0.95f);

            // ten houses along it, on either side
            for (int i = 0; i < 10; i++)
            {
                float t = 0.16f + 0.17f * (i / 2) + 0.035f * (i % 2);
                Vector3 on = Road(t), along = (Road(t + 0.02f) - Road(t - 0.02f)).normalized, across = Vector3.Cross(Vector3.up, along);
                Vector3 at = on + across * (i % 2 == 0 ? 1 : -1) * Next(rnd, 0.21f, 0.34f);
                if (i % 2 == 0 && i % 4 == 0) House(b, rnd, at, across, along, Next(rnd, 0.14f, 0.17f));
                else House(b, rnd, at, along, across, Next(rnd, 0.13f, 0.17f));
            }
        }

        /// <summary>A house: four walls and a roof with a ridge.</summary>
        static void House(FacetMesh b, System.Random rnd, Vector3 at, Vector3 along, Vector3 across, float size)
        {
            Vector3 l = along * size * 0.62f, w = across * size * 0.42f, wall = Vector3.up * size * 0.55f, roof = Vector3.up * size * 1.15f;
            var points = new List<Vector3>
            {
                at - l - w, at + l - w, at + l + w, at - l + w, at - l - w + wall, at + l - w + wall, at + l + w + wall, at - l + w + wall, at - l + roof, at + l + roof
            };
            var triangles = new List<int>
            {
                0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, // the walls
                4, 5, 9, 4, 9, 8, 6, 7, 8, 6, 8, 9, 5, 6, 9, 7, 4, 8 // the roof and the two gables
            };
            Vector3 heart = at + wall;
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 p = points[triangles[i]], q = points[triangles[i + 1]], r = points[triangles[i + 2]];
                if (Vector3.Dot(Vector3.Cross(q - p, r - p), (p + q + r) / 3 - heart) < 0) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            }

            float own = Next(rnd);
            b.Solid(points, triangles, t =>
            {
                bool top = t >= 8 && t < 12;
                FacetMesh.Face face = FacetMesh.Face.Of(top ? Color.Lerp(Hot, White, own * 0.6f) : Color.Lerp(Deep, Red, 0.8f), FacetMesh.Chance(t, seedOfHouse), top ? 1.7f : 1.0f);
                face.Order = 0.5f;
                return face;
            });
        }

        const int seedOfHouse = 11;

        /// <summary>Point i of n spread evenly over a sphere.</summary>
        static Vector3 Even(int i, int n)
        {
            float y = 1 - 2 * (i + 0.5f) / n, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996323f;
            return new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }

        // ------------------------------------------------------------------ the lands, drawn by hand and coarse (longitude, latitude)

        static readonly float[] Africa =
        {
            -17, 15, -16, 21, -10, 29, -6, 35, 10, 37, 20, 32, 32, 31, 35, 27, 43, 12, 51, 12, 41, -2, 40, -15, 35, -24, 28, -33, 18, -34, 12, -17, 13, -5, 9, 4, -8, 4
        };

        static readonly float[] Eurasia =
        {
            -9, 37, -9, 43, -2, 44, -4, 48, 3, 51, 8, 54, 10, 57, 5, 59, 12, 66, 25, 71, 40, 67, 60, 70, 80, 73, 105, 77, 140, 73, 180, 69, 178, 63, 162, 58, 157, 51, 155, 59,
            142, 59, 135, 54, 140, 48, 129, 42, 127, 35, 122, 39, 120, 33, 122, 29, 115, 22, 108, 21, 109, 12, 104, 9, 100, 13, 103, 1, 98, 9, 97, 17, 90, 22, 80, 13, 77, 8,
            72, 20, 66, 25, 57, 26, 50, 30, 56, 25, 59, 22, 52, 16, 43, 13, 35, 28, 36, 36, 27, 37, 23, 37, 19, 42, 13, 45, 18, 40, 15, 38, 9, 44, 3, 42, -1, 37, -6, 36
        };

        static readonly float[] NorthAmerica =
        {
            -168, 66, -156, 71, -125, 70, -95, 72, -82, 68, -94, 60, -82, 53, -78, 58, -70, 61, -56, 52, -66, 45, -70, 42, -76, 35, -81, 31, -80, 25, -84, 30, -97, 28, -97, 20,
            -88, 21, -87, 16, -83, 10, -78, 8, -85, 11, -95, 16, -106, 22, -112, 30, -117, 33, -124, 40, -124, 48, -135, 58, -150, 60, -162, 56, -165, 62
        };

        static readonly float[] SouthAmerica =
        {
            -78, 8, -72, 12, -60, 9, -50, 1, -35, -6, -39, -16, -48, -26, -57, -36, -65, -42, -68, -54, -74, -50, -73, -38, -70, -20, -78, -10, -81, -4
        };

        static readonly float[] Australia = { 114, -22, 122, -18, 130, -12, 137, -16, 142, -11, 146, -19, 153, -27, 150, -37, 141, -38, 131, -32, 115, -34 };
        static readonly float[] Greenland = { -55, 82, -25, 82, -20, 73, -40, 65, -45, 60, -53, 67, -60, 76 };
        static readonly float[] Borneo = { 109, 1, 117, 7, 118, 1, 115, -4, 110, -3 };
        static readonly float[] NewGuinea = { 131, -1, 141, -3, 150, -10, 141, -9, 133, -4 };
        static readonly float[] Madagascar = { 44, -25, 47, -25, 50, -16, 48, -13, 44, -18 };
        static readonly float[] Britain = { -6, 50, 1, 51, 0, 54, -3, 58, -6, 58, -5, 54 };
        static readonly float[] Japan = { 130, 31, 137, 34, 141, 36, 142, 43, 139, 40, 133, 35 };
        static readonly float[] Sumatra = { 95, 5, 100, 2, 106, -6, 101, -4 };

        static bool Lands(float east, float north) =>
            Within(Eurasia, east, north) || Within(Africa, east, north) || Within(NorthAmerica, east, north) || Within(SouthAmerica, east, north) ||
            Within(Australia, east, north) || Within(Borneo, east, north) || Within(NewGuinea, east, north) || Within(Madagascar, east, north) ||
            Within(Britain, east, north) || Within(Japan, east, north) || Within(Sumatra, east, north);

        static bool Within(float[] shape, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = shape.Length - 2; i < shape.Length; j = i, i += 2)
            {
                float yi = shape[i + 1], yj = shape[j + 1];
                if (yi > y != yj > y && x < (shape[j] - shape[i]) * (y - yi) / (yj - yi) + shape[i]) inside = !inside;
            }

            return inside;
        }
    }

    /// <summary>The faces a world can wear.</summary>
    public enum WorldFace
    {
        Young,
        Today,
        Moon
    }
}
