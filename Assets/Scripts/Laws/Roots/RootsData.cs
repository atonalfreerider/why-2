using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// Resources/Data/laws/shapes.json, written by Tools/laws/shapes.py: E8 as its Coxeter plane shows it, and for every picture of the rules where
    /// each equation, twig, stem and name stands. Places count in canvas units from the Big Bang (round E8 in "Everything": from its middle),
    /// x right, y up. Plain data: read on a worker thread.
    /// </summary>
    public sealed class RootsData
    {
        public const string Path = "Data/laws/shapes";

        /// <summary>Points to a ring of E8.</summary>
        public const int Around = 30;

        public sealed class Star
        {
            /// <summary>From the innermost ring to the outermost: its radius, and how far its first point stands from the top (degrees, clockwise).</summary>
            public float[][] rings = Array.Empty<float[]>();

            /// <summary>One thirtieth of the edges: ring and place of one end, ring and place of the other. The rest are these, turned.</summary>
            public int[] lines = Array.Empty<int>();
        }

        public sealed class Question
        {
            public string id = "", text = "";
            public string[] kinds = Array.Empty<string>();
        }

        public sealed class Layout
        {
            public string name = "";

            /// <summary>Its breadth and height; its upper left corner; how much nearer than the whole the eye is; the middle and radius of E8.</summary>
            public float[] size, corner, star;
            public float zoom = 1;

            /// <summary>Lines of the root: how far from E8 they begin and end along it, their breadth and whiteness at both ends, then their points.</summary>
            public float[][] lines = Array.Empty<float[]>();

            /// <summary>The ways from E8 to the top of a stem.</summary>
            public float[][] ways = Array.Empty<float[]>();

            /// <summary>Equations by law, or by "form:" and kind: middle, size, whiteness, how far along the root, which way leads there.</summary>
            public Dictionary<string, float[]> eqs = new Dictionary<string, float[]>();

            /// <summary>The twig of every written law that is not on the stem itself: whiteness at both ends, how far along the root, which way, its points.</summary>
            public Dictionary<string, float[]> twigs = new Dictionary<string, float[]>();

            /// <summary>Names under the equations: place, size, side (-1 ends there, 0 middle, 1 begins there), words on the first of two lines.</summary>
            public Dictionary<string, float[]> names = new Dictionary<string, float[]>();

            /// <summary>By kind, where more of its laws are known than the picture has room for, the words that say so: the same, then how many, how far along the
            /// root, and which way leads there.</summary>
            public Dictionary<string, float[]> more = new Dictionary<string, float[]>();

            /// <summary>The questions and "bang": the same, and whiteness.</summary>
            public Dictionary<string, float[]> words = new Dictionary<string, float[]>();

            /// <summary>Round the small E8, not under the Big Bang: its places count from the middle of E8, whose own place counts from the lower
            /// left of the screen.</summary>
            [JsonIgnore] public bool Round => name.StartsWith("round", StringComparison.Ordinal);

            [JsonIgnore] public Vector2 Centre => Round ? Vector2.zero : new Vector2(star[0], star[1]);
        }

        public const string KindKey = "form:";

        public Star e8 = new Star();
        public Question[] questions = Array.Empty<Question>();
        public string[] kinds = Array.Empty<string>(), laws = Array.Empty<string>();
        public Layout[] layouts = Array.Empty<Layout>();

        /// <summary>The 240 points in a circle of radius one, and the two ends of each of the 6,720 edges.</summary>
        [JsonIgnore] public Vector2[] Points = Array.Empty<Vector2>();

        [JsonIgnore] public int[] Edges = Array.Empty<int>();

        /// <summary>For each point its 56 nearest, one after another.</summary>
        [JsonIgnore] public int[] Near = Array.Empty<int>();

        public const int Neighbours = 56;

        public static RootsData Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            RootsData d = JsonConvert.DeserializeObject<RootsData>(text);
            if (d?.e8 == null || d.e8.rings.Length == 0 || d.layouts.Length == 0 || d.questions.Length == 0) return null;
            d.Spread();
            return d;
        }

        /// <summary>E8 whole, out of the thirtieth the file holds.</summary>
        void Spread()
        {
            Points = new Vector2[e8.rings.Length * Around];
            for (int i = 0; i < Points.Length; i++)
            {
                float a = (e8.rings[i / Around][1] + 360f / Around * (i % Around)) * Mathf.Deg2Rad;
                Points[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * e8.rings[i / Around][0];
            }

            int n = e8.lines.Length / 4;
            Edges = new int[n * Around * 2];
            Near = new int[Points.Length * Neighbours];
            int[] count = new int[Points.Length];
            for (int i = 0; i < n * Around; i++)
            {
                int k = i / Around * 4, turn = i % Around;
                int a = e8.lines[k] * Around + (e8.lines[k + 1] + turn) % Around, b = e8.lines[k + 2] * Around + (e8.lines[k + 3] + turn) % Around;
                (Edges[2 * i], Edges[2 * i + 1]) = (a, b);
                if (count[a] < Neighbours) Near[a * Neighbours + count[a]++] = b;
                if (count[b] < Neighbours) Near[b * Neighbours + count[b]++] = a;
            }
        }

        public Layout Of(string name) => Array.Find(layouts, l => l.name == name);

        /// <summary>The number of the question a kind answers.</summary>
        public int QuestionOf(string kind) => Array.FindIndex(questions, q => Array.IndexOf(q.kinds, kind) >= 0);

        /// <summary>The point of the outermost ring nearest to a direction from the middle.</summary>
        public int Outer(Vector2 way)
        {
            int first = Points.Length - Around, best = first;
            for (int i = first; i < Points.Length; i++)
            {
                if (Vector2.Dot(Points[i], way) > Vector2.Dot(Points[best], way)) best = i;
            }

            return best;
        }

        /// <summary>The shortest way over the edges from a point to another, or to the innermost ring (to: -1); returns how many points it has.</summary>
        public int Through(int from, int to, int[] way)
        {
            // breadth first; 240 points, each asked once
            for (int i = 0; i < before.Length; i++) before[i] = -1;
            int head = 0, tail = 0;
            queue[tail++] = from;
            before[from] = from;
            while (head < tail)
            {
                int at = queue[head++];
                if (to >= 0 ? at == to : at < Around)
                {
                    int n = 0;
                    for (int p = at; n < way.Length; p = before[p])
                    {
                        way[n++] = p;
                        if (p == from) break;
                    }

                    Array.Reverse(way, 0, n);
                    return n;
                }

                for (int k = 0; k < Neighbours; k++)
                {
                    int next = Near[at * Neighbours + k];
                    if (before[next] >= 0) continue;
                    before[next] = at;
                    queue[tail++] = next;
                }
            }

            return 0;
        }

        readonly int[] before = new int[240], queue = new int[240];
    }
}
