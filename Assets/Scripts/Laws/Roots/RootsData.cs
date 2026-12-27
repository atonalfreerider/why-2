using System;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// Resources/Data/laws/shapes.json, written by Tools/laws/shapes.py: the fifteen figures, one plate for each law, the roots they hang
    /// from and the four universes that could have been. The file counts from the Big Bang: x right, y up, z toward the viewer. Here every
    /// place is turned at once into a mesh's own axes, z away from the viewer. Plain data: read on a worker thread.
    /// </summary>
    public sealed class RootsData
    {
        public const string Path = "Data/laws/shapes";

        public sealed class Question
        {
            public string id = "", text = "";
            public string[] forms = Array.Empty<string>();
        }

        public sealed class Plate
        {
            public string law = "", grade = "";
            public int tier;
            public float[] at;
            public float[][] v;
            public int[][] t;

            [JsonIgnore] public Vector3 At;
            [JsonIgnore] public Vector3[] V;
        }

        public sealed class Body
        {
            public string name = "", hue = "", moves = "";
            public float light = 1;
            public float[][] v;
            public int[][] t;

            [JsonIgnore] public Vector3[] V;
        }

        public sealed class Form
        {
            public string id = "", name = "", line = "", says = "";
            public int question;
            public float[] at;
            public float size = 1;
            public int[] share;
            public Plate[] plates = Array.Empty<Plate>();
            public Body[] bodies = Array.Empty<Body>();

            [JsonIgnore] public Vector3 At;
        }

        public sealed class Limb
        {
            public string id = "", of = "", text = "";
            public int[] share;
            public float[] thick;
            public float[][] points;

            [JsonIgnore] public Vector3[] Points;
        }

        public sealed class Other
        {
            public string name = "";
            public float[][] points;

            [JsonIgnore] public Vector3[] Points;
        }

        /// <summary>The loose planks of what can follow: rings at these heights over the Big Bang, so many in each.</summary>
        public sealed class Cone
        {
            public float[] heights = Array.Empty<float>();
            public int[] counts = Array.Empty<int>();
        }

        public Cone cone = new Cone();
        public Question[] questions = Array.Empty<Question>();
        public Form[] forms = Array.Empty<Form>();
        public Limb[] roots = Array.Empty<Limb>();
        public Other[] others = Array.Empty<Other>();

        /// <summary>A place of the file in a mesh's axes.</summary>
        static Vector3 P(float[] v) => new Vector3(v[0], v[1], -v[2]);

        static Vector3[] P(float[][] v)
        {
            Vector3[] p = new Vector3[v?.Length ?? 0];
            for (int i = 0; i < p.Length; i++) p[i] = P(v[i]);
            return p;
        }

        public static RootsData Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            RootsData d = JsonConvert.DeserializeObject<RootsData>(text);
            if (d?.forms == null || d.forms.Length == 0 || d.roots == null || d.questions == null) return null;
            foreach (Form f in d.forms)
            {
                f.At = P(f.at);
                foreach (Plate p in f.plates)
                {
                    p.At = P(p.at);
                    p.V = P(p.v);
                }

                foreach (Body b in f.bodies) b.V = P(b.v);
            }

            foreach (Limb l in d.roots) l.Points = P(l.points);
            foreach (Other o in d.others) o.Points = P(o.points);
            return d;
        }
    }
}
