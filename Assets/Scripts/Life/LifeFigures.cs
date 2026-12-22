using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// The shapes of living things (life_figures3d.json, sculpted by Tools/life/figures3d.py): small closed bodies of facets in
    /// unit size, three-quarter to the viewer, with the ridges that are lit, the corners that swing and the eyes.
    /// <see cref="Build"/> makes one a mesh; the ones whose branch ended let go of shards that rise as embers.
    /// </summary>
    sealed class LifeFigures
    {
        public const string DataPath = "Data/life_figures3d";

        /// <summary>The light of a facet: a body stands before strands of its own colour and has to be brighter than they are.</summary>
        const float Bright = 1.35f;

        public sealed class Figure
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("beats")] public float Beats;
            [JsonProperty("v")] public float[] Corners;
            [JsonProperty("f")] public int[] Triangles;
            [JsonProperty("g")] public int[] Groups;
            [JsonProperty("tone")] public int[] Tones;
            [JsonProperty("order")] public int[] Orders;
            [JsonProperty("ridge")] public int[] Ridges;
            [JsonProperty("bend")] public float[] Bends;
            [JsonProperty("eye")] public List<float[]> Eyes = new List<float[]>();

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
                for (int i = 0; i + 2 < f.Corners.Length; i += 3)
                {
                    Vector2 p = new Vector2(f.Corners[i], f.Corners[i + 1]);
                    f.Min = Vector2.Min(f.Min, p);
                    f.Max = Vector2.Max(f.Max, p);
                }

                figures[f.Id] = f;
            }
        }

        public IEnumerable<string> Ids => figures.Keys;

        public Figure Of(string id) => figures.TryGetValue(id, out Figure f) ? f : null;

        /// <summary>The figure as facets of one tier's colour. One of a branch that <paramref name="ended"/> lets go of shards that
        /// rise as embers.</summary>
        public static FacetMesh Build(Figure figure, float id, bool ended, Color tone, int seed)
        {
            var mesh = new FacetMesh { Id = id };
            int n = figure.Corners.Length / 3;
            var points = new Vector3[n];
            var swings = new Vector4[n];
            for (int i = 0; i < n; i++)
            {
                points[i] = new Vector3(figure.Corners[3 * i], figure.Corners[3 * i + 1], figure.Corners[3 * i + 2]);
                swings[i] = new Vector4(figure.Bends[4 * i], figure.Bends[4 * i + 1], figure.Bends[4 * i + 2], figure.Bends[4 * i + 3]);
            }

            var ridge = new Dictionary<(int, int), float>(figure.Ridges.Length / 3);
            for (int i = 0; i + 2 < figure.Ridges.Length; i += 3) ridge[Side(figure.Ridges[i], figure.Ridges[i + 1])] = figure.Ridges[i + 2] / 100f;
            float Ridge(int a, int b) => ridge.TryGetValue(Side(a, b), out float w) ? w : 0;

            int[] t = figure.Triangles;
            mesh.Solid(points, t, k =>
            {
                FacetMesh.Face face = FacetMesh.Face.Of(tone, FacetMesh.Chance(figure.Groups[k], seed), Bright * figure.Tones[k] / 100f);
                face.Order = figure.Orders[k] / 100f;
                face.Ridge = new Vector3(Ridge(t[3 * k + 1], t[3 * k + 2]), Ridge(t[3 * k + 2], t[3 * k]), Ridge(t[3 * k], t[3 * k + 1]));
                return face;
            }, i => swings[i]);

            // eyes: a small bright stone each
            Color pale = Color.Lerp(tone, new Color(0.55f, 1f, 0.45f), 0.7f);
            foreach (float[] eye in figure.Eyes)
                mesh.Stone(new Vector3(eye[0], eye[1], eye[2]), eye[3], FacetMesh.Face.Of(pale, 0.9f, 2.4f));

            if (!ended) return mesh;
            System.Random rnd = new System.Random(seed);
            Color glow = new Color(1f, 0.20f, 0.04f);
            for (int i = 0, m = Mathf.RoundToInt(16 * MoteMeshBuilder.Share) + 4; i < m; i++)
            {
                Vector3 from = points[rnd.Next(n)];
                mesh.Drift = new Vector4(Next(rnd, -0.10f, 0.35f), Next(rnd, 0.35f, 1.0f), 0, Next(rnd, 0.11f, 0.19f));
                mesh.Start = Next(rnd);
                float r = Next(rnd, 0.022f, 0.040f), turn = Next(rnd, 0, 6.28f);
                Vector3 a = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0) * r, b = new Vector3(Mathf.Cos(turn + 2.3f), Mathf.Sin(turn + 2.3f), 0) * r;
                mesh.Shard(from + a, from + b, from - (a + b) * 0.8f, FacetMesh.Face.Of(glow, Next(rnd), 1.5f));
            }

            mesh.Drift = default;
            mesh.Start = 0;
            return mesh;
        }

        static (int, int) Side(int a, int b) => a < b ? (a, b) : (b, a);

        static float Next(System.Random rnd, float from = 0, float to = 1) => Mathf.Lerp(from, to, (float)rnd.NextDouble());
    }
}
