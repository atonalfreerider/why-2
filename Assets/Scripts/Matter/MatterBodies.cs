using System;
using UnityEngine;
using static Why.MoteMaterials;

namespace Why.Matter
{
    /// <summary>
    /// What matter became, as clouds of points with an outline, each in its own space with radius 1: the web of galaxies that
    /// streams together, the Milky Way, the cloud that fell in and became the Sun, the Sun with its planets, the Earth young
    /// and as it is, the Moon. Shapes are drawn by hand and by chance (seeded), not measured; what is measured is where each
    /// body stands on the graph (<see cref="MatterBodiesLayer"/>).
    /// </summary>
    public static class MatterBodies
    {
        // one hue, matter's, from embers to white heat; linear light
        static readonly Color Deep = new Color(0.34f, 0.012f, 0.010f), Red = new Color(1f, 0.050f, 0.028f), Hot = new Color(1f, 0.17f, 0.075f);

        static float Next(System.Random r) => (float)r.NextDouble();
        static float Next(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        static float Bell(System.Random r)
        {
            double u = 1 - r.NextDouble(), v = r.NextDouble();
            return (float)(Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v));
        }

        static int Some(int points) => Mathf.Max(8, Mathf.RoundToInt(points * MoteMeshBuilder.Share));

        /// <summary>Our galaxy: a disc of stars that circle, the inner ones faster, crowding into two arms that turn slower; a
        /// bulge at the centre; a rim. The material's density wave draws the arms (<see cref="GalaxyWave"/>).</summary>
        public static void Galaxy(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Shape(MoteKind.FlatDisc, Vector3.zero, 1.22f, Tint(0.012f, 0.004f, 0.006f, 0.97f), 1, id);
            b.Shape(MoteKind.FlatGlow, Vector3.zero, 1.05f, Tint(Red, 0.34f), 0.7f, id, 0, 0.6f);
            int n = Some(7000);
            const float h = 0.62f;
            float reach = 1 - Mathf.Exp(-1 / h);
            for (int i = 0; i < n; i++)
            {
                float r = -h * Mathf.Log(1 - Next(rnd) * reach);
                if (r < 0.03f) continue;
                float height = Bell(rnd) * 0.014f;
                float rate = 0.012f / (r + 0.16f);
                float x = Next(rnd);
                bool cloud = x > 0.985f;                                   // a few bright nurseries in the arms
                Color c = Color.Lerp(Hot, Red, Mathf.Clamp01(r * 2.6f));
                c = Color.Lerp(c, Deep, Mathf.Clamp01((r - 0.75f) * 1.1f));
                b.Orbit(r, height, Next(rnd), rate, cloud ? 1.9f : 1.05f, cloud ? 0.012f : 0.0055f, Tint(c, cloud ? 1f : Next(rnd, 0.5f, 1f)),
                    cloud ? 1.6f : Next(rnd, 0.85f, 1.3f), id);
            }

            b.Shape(MoteKind.Glow, Vector3.zero, 0.34f, Tint(Hot, 0.85f), 0.9f, id, 0, 0.5f);
            n = Some(900);
            for (int i = 0; i < n; i++)
            {
                float r = Mathf.Abs(Bell(rnd)) * 0.085f;
                b.Orbit(r, Bell(rnd) * 0.045f * Mathf.Exp(-r * 6), Next(rnd), 0.055f, 1.0f, 0.005f, Tint(Hot, Next(rnd, 0.5f, 1f)), 1.45f, id);
            }

            b.Shape(MoteKind.FlatRing, Vector3.zero, 1.06f, Tint(Red, 0.5f), 0.9f, id, 1.2f);
        }

        /// <summary>The galaxy's arms for its material: two, trailing at 15 degrees, one turn in about three minutes.</summary>
        public static readonly Vector4 GalaxyWave = new Vector4(2, -7.5f, 0.94f, 0.0056f);

        /// <summary>The cloud the Sun fell out of: gas and dust circling a first light, quicker the nearer, with lanes already
        /// swept clean where worlds gather.</summary>
        public static void Nebula(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Shape(MoteKind.FlatDisc, Vector3.zero, 1.24f, Tint(0.012f, 0.004f, 0.006f, 0.97f), 1, id);
            b.Shape(MoteKind.FlatGlow, Vector3.zero, 1f, Tint(Red, 0.4f), 0.7f, id, 0, 0.6f);
            float[] lanes = { 0.30f, 0.47f, 0.70f };
            int n = Some(4800);
            for (int i = 0; i < n; i++)
            {
                float r = Mathf.Pow(Next(rnd), 0.62f);
                if (r < 0.06f) continue;
                float gap = 1;
                foreach (float lane in lanes) gap = Mathf.Min(gap, Mathf.Clamp01(Mathf.Abs(r - lane) / (0.035f + 0.03f * lane)));
                if (Next(rnd) > gap * gap) continue;
                float rate = Mathf.Min(0.0042f * Mathf.Pow(r, -1.5f), 0.16f);
                Color c = Color.Lerp(Hot, Red, Mathf.Clamp01(r * 2.2f));
                c = Color.Lerp(c, Deep, Mathf.Clamp01((r - 0.62f) * 1.3f));
                b.Orbit(r, Bell(rnd) * 0.03f * r, Next(rnd), rate, 1.0f, 0.007f, Tint(c, Next(rnd, 0.45f, 1f)), Next(rnd, 0.8f, 1.2f), id);
            }

            // worlds gathering in their lanes
            foreach (float lane in lanes) b.Orbit(lane, 0, Next(rnd), 0.0042f * Mathf.Pow(lane, -1.5f), 2.4f, 0.022f, Tint(Hot, 1), 1.3f, id);
            b.Shape(MoteKind.Glow, Vector3.zero, 0.42f, Tint(Hot, 0.9f), 1.1f, id, 0, 0.6f);
            b.Shape(MoteKind.Glow, Vector3.zero, 0.11f, Tint(1f, 0.42f, 0.24f), 2.2f, id, 0, 0.4f);
            b.Shape(MoteKind.FlatRing, Vector3.zero, 1.09f, Tint(Red, 0.55f), 0.9f, id, 1.2f);
        }

        /// <summary>The Sun: a white-hot ball under a boiling skin, and the light that leaves it.</summary>
        public static void Sun(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Shape(MoteKind.Glow, Vector3.zero, 4.2f, Tint(Red, 0.55f), 0.8f, id, 0, 0.9f);
            b.Shape(MoteKind.Glow, Vector3.zero, 2.0f, Tint(Hot, 0.95f), 1.0f, id, 0, 0.7f);
            int rays = Some(620);
            for (int i = 0; i < rays; i++)
            {
                Vector3 d = Economy.Land.PointBodies.RandomDir(rnd);
                float far = 0.35f + 1.5f * Mathf.Pow(Next(rnd), 2f);
                b.Grain(d * 1.02f, d * far, 1.2f, 0.012f, Tint(Hot, 0.95f), Tint(Red, 0), 1.3f, Next(rnd), Next(rnd, 0.05f, 0.12f), id);
            }

            b.Shape(MoteKind.Disc, Vector3.zero, 0.99f, Tint(1f, 0.115f, 0.045f), 1.25f, id);
            b.Shape(MoteKind.Glow, Vector3.zero, 1.02f, Tint(1f, 0.36f, 0.18f, 0.9f), 1.5f, id, 0, 0.2f);
            int n = Some(2400);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = (Even(i, n) + Economy.Land.PointBodies.RandomDir(rnd) * 0.035f).normalized;
                float cell = Mathf.PerlinNoise(p.x * 4.2f + 9, p.y * 4.2f + p.z * 3.1f + 4);
                bool spot = cell < 0.22f && Mathf.Abs(p.y) < 0.5f;
                b.Skin(p, 0.8f, 0.042f, spot ? Tint(0.55f, 0.03f, 0.015f) : Tint(1f, Mathf.Lerp(0.10f, 0.45f, cell), Mathf.Lerp(0.04f, 0.24f, cell), 0.75f),
                    spot ? 0.8f : Next(rnd, 1.0f, 1.9f), id, Next(rnd), Next(rnd, 0.06f, 0.25f));
            }

            b.Shape(MoteKind.Ring, Vector3.zero, 1f, Tint(1f, 0.30f, 0.15f), 1.7f, id, 1.5f);
        }

        /// <summary>The planets' ways round the Sun and the worlds on them, evenly spaced so that each can be seen; radius 1 is
        /// the outermost, the Sun's own radius about 0.2.</summary>
        public static void Planets(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            float[] size = { 0.016f, 0.022f, 0.023f, 0.018f, 0.052f, 0.045f, 0.032f, 0.031f };
            for (int k = 0; k < size.Length; k++)
            {
                float r = Mathf.Lerp(0.34f, 1f, k / 7f);
                b.Shape(MoteKind.FlatRing, Vector3.zero, r, Tint(Red, 0.34f), 0.8f, id, 1.1f);
                float at = Next(rnd), rate = 0.021f * Mathf.Pow(0.34f / r, 1.5f);
                b.Orbit(r, 0, at, rate, 1.6f, size[k] * 2.6f, Tint(0.03f, 0.004f, 0.005f), 1, id);
                b.Orbit(r, 0, at, rate, 1.2f, size[k] * 2f, Tint(Color.Lerp(Red, Hot, k is 4 or 5 ? 0.8f : 0.3f), 1), 1.25f, id);
            }
        }

        /// <summary>
        /// A world: a skin of points that turn with it. The young Earth is plates of dark crust with light in the cracks between
        /// them; the Earth as it is shows its lands and its ice; the Moon its seas.
        /// </summary>
        public static void World(MoteMeshBuilder b, float id, WorldFace face, int seed)
        {
            System.Random rnd = new System.Random(seed);
            bool moon = face == WorldFace.Moon;
            if (!moon) b.Shape(MoteKind.Glow, Vector3.zero, 1.55f, Tint(Red, face == WorldFace.Young ? 0.55f : 0.42f), 0.7f, id, 0, 0.7f);
            b.Shape(MoteKind.Disc, Vector3.zero, 0.985f, face == WorldFace.Young ? Tint(0.050f, 0.006f, 0.006f) : Tint(0.030f, 0.006f, 0.008f), 1, id);
            float step = Mathf.Sqrt(4 * Mathf.PI / Some(moon ? 2400 : face == WorldFace.Young ? 13000 : 4600));
            float loose = face == WorldFace.Today ? 0.16f : 0.46f;   // the lands need their coasts, crust and dust do not
            int rows = Mathf.RoundToInt(Mathf.PI / step);
            Vector3[] plates = new Vector3[38];
            for (int i = 0; i < plates.Length; i++)
                plates[i] = (Even(i, plates.Length) + new Vector3(Next(rnd, -0.3f, 0.3f), Next(rnd, -0.3f, 0.3f), Next(rnd, -0.3f, 0.3f))).normalized;
            for (int j = 0; j < rows; j++)
            {
                float row = Mathf.PI * ((j + 0.5f) / rows - 0.5f);
                int n = Mathf.Max(3, Mathf.RoundToInt(2 * Mathf.PI * Mathf.Cos(row) / step));
                for (int i = 0; i < n; i++)
                {
                    float lat = row + Next(rnd, -loose, loose) * step, c = Mathf.Cos(lat);
                    float lon = 2 * Mathf.PI * (i + 0.5f * (j & 1) + Next(rnd, -loose, loose)) / n;
                    Vector3 p = new Vector3(c * Mathf.Cos(lon), Mathf.Sin(lat), c * Mathf.Sin(lon));
                    Color tone;
                    float light, big = 0.030f, rate = 0;
                    if (face == WorldFace.Today)
                    {
                        // seen from space with north up, east lies to the right: longitude runs against the turn
                        float east = Mathf.Repeat(-lon * Mathf.Rad2Deg + 180, 360) - 180, north = lat * Mathf.Rad2Deg;
                        bool ice = north > 78 || north < -72 || Within(Greenland, east, north);
                        bool land = Lands(east, north);
                        tone = ice ? Color.Lerp(Hot, Color.white, 0.25f) : land ? Color.Lerp(Red, Hot, 0.35f) : Deep;
                        light = ice ? 0.95f : land ? 1.25f : 0.85f;
                        big = land || ice ? 0.036f : 0.020f;
                    }
                    else if (moon)
                    {
                        float sea = Mathf.PerlinNoise(p.x * 1.9f + 3, p.y * 1.9f + p.z * 1.2f + 7);
                        tone = Color.Lerp(Color.Lerp(Deep, Red, 0.35f), Color.Lerp(Red, Hot, 0.9f), Mathf.Clamp01(sea * 2.6f - 0.75f));
                        light = 1.2f;
                        big = 0.042f;
                    }
                    else
                    {
                        // where two plates are equally near, the crust is open; the noise bends the seams
                        float bend = Mathf.PerlinNoise(p.x * 4.2f + 11, p.y * 4.8f + p.z * 3.7f + 5) - 0.5f, k = Mathf.PerlinNoise(p.z * 6.1f + 2, p.y * 7.3f + p.x * 5.4f + 8);
                        Vector3 q = (p + new Vector3(bend, -bend, bend) * 0.30f).normalized;
                        float near = -2, next = -2;
                        Vector3 own = Vector3.up, other = Vector3.down;
                        foreach (Vector3 plate in plates)
                        {
                            float d = Vector3.Dot(q, plate);
                            if (d > near)
                            {
                                next = near;
                                other = own;
                                near = d;
                                own = plate;
                            }
                            else if (d > next)
                            {
                                next = d;
                                other = plate;
                            }
                        }

                        // how far from the seam, whatever the two plates' distance
                        float seam = (near - next) / Mathf.Max((own - other).magnitude, 0.05f);
                        float crack = Mathf.Clamp01(1 - seam / 0.030f), glow = Mathf.Clamp01(1 - seam / 0.12f);
                        bool open = crack > 0.12f;
                        tone = open ? Color.Lerp(Red, new Color(1f, 0.22f, 0.07f), crack) : Color.Lerp(Deep, Red, 0.05f + 0.22f * k + 0.45f * glow * glow);
                        light = open ? 0.95f + 0.75f * crack : 0.55f + 0.5f * k;
                        big = open ? 0.026f : 0.018f;
                        rate = open ? Next(rnd, 0.08f, 0.2f) : 0;
                    }

                    b.Skin(p, 0.8f, big, Tint(tone, 1), light, id, Next(rnd), rate);
                }
            }

            b.Shape(MoteKind.Ring, Vector3.zero, 1f, Tint(Color.Lerp(Red, Hot, 0.5f), 0.95f), 1.05f, id, moon ? 1.1f : 1.5f);
        }

        /// <summary>What quiets the strands behind a name on the red ground.</summary>
        public static readonly Color32 NameShade = Tint(0.008f, 0.0006f, 0.0008f, 0.82f);

        /// <summary>A rock from between the planets, lumpy, cratered, glowing on the side it falls with (towards +z).</summary>
        public static void Rock(MoteMeshBuilder b, float id, int seed, int points)
        {
            System.Random rnd = new System.Random(seed);
            b.Shape(MoteKind.Glow, Vector3.zero, 3.4f, Tint(1f, 0.10f, 0.03f, 0.75f), 1.1f, id, 0, 0.8f);
            b.Shape(MoteKind.Disc, Vector3.zero, 0.95f, Tint(0.075f, 0.010f, 0.008f), 1, id);
            float a = Next(rnd) * 9, c = Next(rnd) * 9;
            int n = Some(points);
            float gap = Mathf.Sqrt(4 * Mathf.PI / n);
            for (int i = 0; i < n; i++)
            {
                Vector3 p = (Even(i, n) + new Vector3(Next(rnd, -0.45f, 0.45f), Next(rnd, -0.45f, 0.45f), Next(rnd, -0.45f, 0.45f)) * gap).normalized;
                float lump = 0.92f + 0.13f * Mathf.Sin(p.x * 3.1f + a) + 0.10f * Mathf.Sin(p.y * 4.3f + c) + 0.05f * Mathf.Sin(p.z * 7f + a), pit = Mathf.PerlinNoise(p.x * 3f + 9 + a, p.y * 3f + p.z * 2f + 9);
                float hot = Mathf.Clamp01(0.5f + 0.5f * p.z);
                b.Skin(p * lump, 0.6f, 1.25f * gap, Tint(Color.Lerp(Color.Lerp(Deep, Red, pit), Hot, 0.75f * hot * hot), 1), 0.65f + 0.7f * pit * hot, id, Next(rnd), Next(rnd, 0.2f, 0.5f));
            }

            // what burns off trails behind it
            for (int i = 0, m = Some(points / 9); i < m; i++)
            {
                Vector3 from = Quaternion.Euler(0, 0, 360 * Next(rnd)) * new Vector3(Next(rnd, 0.1f, 0.85f), 0, -0.3f);
                b.Grain(from, new Vector3(-0.4f * from.x, -0.4f * from.y, -Next(rnd, 2.5f, 8f)), 1.6f, 0.09f, Tint(1f, 0.24f, 0.06f, 0.95f), Tint(0.6f, 0.03f, 0.01f, 0f), 1.3f, Next(rnd), Next(rnd, 0.5f, 1.1f), id);
            }
        }

        /// <summary>The light of a strike: a ball of it and the ring that runs ahead.</summary>
        public static void Flash(MoteMeshBuilder b, float id)
        {
            b.Shape(MoteKind.Glow, Vector3.zero, 1f, Tint(1f, 0.06f, 0.016f), 1.1f, id, 0, 0.7f);
            b.Shape(MoteKind.Glow, Vector3.zero, 0.5f, Tint(1f, 0.24f, 0.08f), 1.4f, id, 0, 0.8f);
            b.Shape(MoteKind.Ring, Vector3.zero, 0.72f, Tint(1f, 0.10f, 0.03f, 0.30f), 1f, id, 1.5f);
        }

        /// <summary>
        /// The great clusters: galaxies stream down branching threads toward the place that pulls them all, like rivers to a
        /// sea, inside the border beyond which they flow elsewhere.
        /// </summary>
        public static void Web(MoteMeshBuilder b, float id, int seed)
        {
            System.Random rnd = new System.Random(seed);
            b.Shape(MoteKind.FlatDisc, Vector3.zero, 1.35f, Tint(0.012f, 0.004f, 0.006f, 0.90f), 1, id);
            b.Shape(MoteKind.FlatGlow, new Vector3(-0.12f, 0, 0.04f), 0.8f, Tint(Red, 0.42f), 0.7f, id, 0, 0.6f);
            Vector2 sink = new Vector2(-0.12f, 0.04f);
            float[] border = new float[64];
            int branches = 8;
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

                int count = Some(depth == 1 ? 170 : depth == 2 ? 52 : 24);
                float thick = depth == 1 ? 0.013f : depth == 2 ? 0.009f : 0.006f;
                for (int i = 0; i < count; i++)
                {
                    float s = Mathf.Pow(Next(rnd), 1.15f) * (path.Length - 1.001f);
                    int j = (int)s;
                    Vector2 q = Vector2.Lerp(path[j], path[j + 1], s - j), way = path[Mathf.Max(0, j - 1)] - q;
                    q += new Vector2(Bell(rnd), Bell(rnd)) * thick;
                    float near = 1 - s / path.Length;
                    Color c = Color.Lerp(Red, Hot, near * near);
                    float lit = Next(rnd, 0.5f, 1f);
                    b.Grain(new Vector3(q.x, Bell(rnd) * 0.02f, q.y), new Vector3(way.x, 0, way.y), 1.05f, 0.008f, Tint(Color.Lerp(c, Deep, 0.25f), 0),
                        Tint(c, lit), Next(rnd, 0.9f, 1.4f), Next(rnd), Next(rnd, 0.05f, 0.09f), id);
                }

                // a cluster where the thread begins
                Vector2 tip = path[path.Length - 1];
                b.Grain(new Vector3(tip.x, 0, tip.y), Vector3.zero, 1.8f, 0.012f, Tint(Hot, 0.9f), Tint(Hot, 0.9f), 1.2f, 0, 0, id);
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

            b.Shape(MoteKind.Glow, new Vector3(sink.x, 0, sink.y), 0.2f, Tint(Hot, 0.9f), 1.2f, id, 0, 0.5f);

            // the border, a little outside the farthest galaxies, smoothed
            const int ring = 260;
            for (int pass = 0; pass < 5; pass++)
            {
                float first = border[0], last = border[border.Length - 1];
                for (int i = 0; i < border.Length; i++)
                {
                    float before = i > 0 ? border[i - 1] : last, after = i < border.Length - 1 ? border[i + 1] : first;
                    border[i] = Mathf.Max(border[i], 0.5f * (before + after)) * 0.5f + 0.25f * (before + after);
                }
            }

            for (int i = 0; i < ring; i++)
            {
                float t = i / (float)ring, x = t * border.Length;
                int j = (int)x;
                float r = Mathf.Lerp(border[j], border[(j + 1) % border.Length], x - j) + 0.07f, a = 2 * Mathf.PI * (t + 0.5f / border.Length);
                b.Grain(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Vector3.zero, 1.6f, 0.002f, Tint(Red, 0.7f), Tint(Red, 0.7f), 1f, 0, 0, id);
            }
        }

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
