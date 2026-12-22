using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// The shapes of living things (life_figures.json, drawn by Tools/splinters/life_figures.py): closed outlines, a few lines inside
    /// them, an eye, in unit size. <see cref="Build"/> makes one a cloud of points with an outline, rounded, lit from the upper left,
    /// that hides what is behind it.
    /// </summary>
    sealed class LifeFigures
    {
        public const string DataPath = "Data/life_figures";

        /// <summary>Points on a unit of area, the outline's step, the size and spacing of the dark blobs that hide what is behind.</summary>
        const float PerArea = 520f, Step = 0.022f, Blob = 0.17f, BlobGap = 0.075f;

        /// <summary>How round a body is: its thickness as a share of its width.</summary>
        const float Round = 0.75f;

        public sealed class Figure
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("shapes")] public List<float[]> Shapes = new List<float[]>();
            [JsonProperty("lines")] public List<float[]> Lines = new List<float[]>();
            [JsonProperty("eye")] public float[] Eye;

            /// <summary>How far it reaches left and down, right and up, in units.</summary>
            [JsonIgnore] public Vector2 Min, Max;
        }

        sealed class FileDto
        {
            [JsonProperty("figures")] public List<Figure> Figures = new List<Figure>();
        }

        readonly Dictionary<string, Figure> figures = new Dictionary<string, Figure>();

        public LifeFigures(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            foreach (Figure f in JsonConvert.DeserializeObject<FileDto>(json)?.Figures ?? new List<Figure>())
            {
                Reach(f, f.Shapes);
                Reach(f, f.Lines);
                figures[f.Id] = f;
            }
        }

        static void Reach(Figure f, List<float[]> paths)
        {
            foreach (float[] path in paths)
                for (int i = 0; i < path.Length / 2; i++)
                {
                    f.Min = Vector2.Min(f.Min, At(path, i));
                    f.Max = Vector2.Max(f.Max, At(path, i));
                }
        }

        public Figure Of(string id) => figures.TryGetValue(id, out Figure f) ? f : null;

        /// <summary>The figure as points. One of a branch that <paramref name="ended"/> lets go of points that rise as embers.</summary>
        public static MoteMeshBuilder Build(Figure figure, float id, bool ended, Color tone, Color32 ground, int seed)
        {
            System.Random rnd = new System.Random(seed);
            MoteMeshBuilder b = new MoteMeshBuilder(1600);
            Color32 edge = MoteMaterials.Tint(Color.Lerp(tone, new Color(0.45f, 1f, 0.36f), 0.35f), 1f);
            foreach (float[] shape in figure.Shapes)
            {
                Bounds box = BoundsOf(shape);
                for (float y = box.min.y; y <= box.max.y; y += BlobGap)
                    for (float x = box.min.x; x <= box.max.x; x += BlobGap)
                    {
                        Vector2 p = new Vector2(x, y);
                        if (!Inside(shape, p)) continue;
                        float d = Away(shape, p, out _);
                        b.Grain(p, Vector3.zero, 0, Mathf.Min(Blob, 2 * d + 0.03f), ground, ground, 1f, 0, 0, id);
                    }

                // rounded: the deeper inside, the farther it stands out, and its slope catches the light
                float deepest = 0;
                for (int i = 0; i < 300; i++)
                {
                    Vector2 p = Any(box, rnd);
                    if (Inside(shape, p)) deepest = Mathf.Max(deepest, Away(shape, p, out _));
                }

                float area = Area(shape);
                int points = Mathf.Max(24, Mathf.RoundToInt(area * PerArea * MoteMeshBuilder.Share));
                for (int i = 0, tries = 0; i < points && tries < points * 12; tries++)
                {
                    Vector2 p = Any(box, rnd);
                    if (!Inside(shape, p)) continue;
                    i++;
                    float d = Away(shape, p, out Vector2 out2), k = Mathf.Clamp01(d / Mathf.Max(deepest, 1e-3f));
                    float high = Mathf.Sqrt(Mathf.Max(0, k * (2 - k)));
                    Vector3 normal = new Vector3(out2.x * (1 - k), out2.y * (1 - k), -high).normalized;
                    float lit = Mathf.Clamp01(Vector3.Dot(normal, new Vector3(-0.42f, 0.66f, -0.62f)));
                    Color32 c = MoteMaterials.Tint(tone, Next(rnd, 0.55f, 1f));
                    b.Grain(new Vector3(p.x, p.y, -Round * deepest * high * Next(rnd, 0.75f, 1f)), Dir(rnd) * 0.022f, 1.15f, 0.010f, c, c,
                        (0.22f + 1.15f * lit) * Next(rnd, 0.75f, 1.25f), Next(rnd), Next(rnd, 0.10f, 0.25f), id);
                }

                Line(b, shape, true, 1.55f, edge, 1f, id);
            }

            foreach (float[] line in figure.Lines) Line(b, line, false, 1.0f, MoteMaterials.Tint(tone, 0.75f), 0.95f, id);
            if (figure.Eye != null && figure.Eye.Length > 1)
                b.Grain(new Vector3(figure.Eye[0], figure.Eye[1], -0.1f), Vector3.zero, 2.0f, 0.045f, edge, edge, 1.5f, 0, 0, id);

            if (!ended || figure.Shapes.Count == 0) return b;
            Color32 glow = MoteMaterials.Tint(1f, 0.26f, 0.05f, 0.95f), gone = MoteMaterials.Tint(0.45f, 0.02f, 0.008f, 0f);
            for (int i = 0, n = Mathf.RoundToInt(70 * MoteMeshBuilder.Share); i < n; i++)
            {
                float[] shape = figure.Shapes[rnd.Next(figure.Shapes.Count)];
                int k = 2 * rnd.Next(shape.Length / 2);
                Vector3 at = new Vector3(shape[k], shape[k + 1], -0.05f);
                b.Grain(at, new Vector3(Next(rnd, -0.10f, 0.35f), Next(rnd, 0.35f, 1.05f), 0), 1.6f, 0.012f, glow, gone, Next(rnd, 0.9f, 1.6f), Next(rnd), Next(rnd, 0.12f, 0.2f), id);
            }

            return b;
        }

        static void Line(MoteMeshBuilder b, float[] path, bool closed, float px, Color32 color, float intensity, float id)
        {
            int n = path.Length / 2;
            for (int i = 0; i < (closed ? n : n - 1); i++)
            {
                Vector2 p = At(path, i), q = At(path, (i + 1) % n);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p, q) / Step));
                for (int k = 0; k < steps; k++) b.Grain(Vector2.Lerp(p, q, k / (float)steps), Vector3.zero, px, 0.005f, color, color, intensity, 0, 0, id);
            }
        }

        static Vector2 At(float[] path, int i) => new Vector2(path[2 * i], path[2 * i + 1]);

        static Bounds BoundsOf(float[] path)
        {
            Bounds box = new Bounds(At(path, 0), Vector3.zero);
            for (int i = 1; i < path.Length / 2; i++) box.Encapsulate(At(path, i));
            return box;
        }

        static float Area(float[] path)
        {
            float twice = 0;
            for (int i = 0, n = path.Length / 2; i < n; i++)
            {
                Vector2 p = At(path, i), q = At(path, (i + 1) % n);
                twice += p.x * q.y - q.x * p.y;
            }

            return 0.5f * Mathf.Abs(twice);
        }

        static bool Inside(float[] path, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, n = path.Length / 2, j = n - 1; i < n; j = i++)
            {
                Vector2 a = At(path, i), b = At(path, j);
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }

            return inside;
        }

        /// <summary>Distance to the outline, and the direction out to its nearest point.</summary>
        static float Away(float[] path, Vector2 p, out Vector2 outward)
        {
            float best = float.MaxValue;
            Vector2 near = p;
            for (int i = 0, n = path.Length / 2; i < n; i++)
            {
                Vector2 a = At(path, i), d = At(path, (i + 1) % n) - a;
                Vector2 q = a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-9f));
                float s = (p - q).sqrMagnitude;
                if (s >= best) continue;
                best = s;
                near = q;
            }

            best = Mathf.Sqrt(best);
            outward = best > 1e-5f ? (near - p) / best : Vector2.up;
            return best;
        }

        static Vector2 Any(Bounds box, System.Random rnd) => new Vector2(Next(rnd, box.min.x, box.max.x), Next(rnd, box.min.y, box.max.y));

        static Vector3 Dir(System.Random rnd)
        {
            float z = Next(rnd, -1, 1), a = Next(rnd, 0, 2 * Mathf.PI), r = Mathf.Sqrt(1 - z * z);
            return new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), z);
        }

        static float Next(System.Random rnd, float from = 0, float to = 1) => Mathf.Lerp(from, to, (float)rnd.NextDouble());
    }
}
