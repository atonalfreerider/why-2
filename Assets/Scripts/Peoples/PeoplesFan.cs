using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Humans;

namespace Why
{
    /// <summary>
    /// Where every people stands in the prehistory view, as a distance out from our one line (graph data space). Before anyone
    /// leaves Africa all lanes lie on that line; then they open like a fan, from west to east, each as wide as its people are many:
    /// a line for every million. Folded, the fan is the narrow band the civilizations begin from.
    /// </summary>
    public sealed class PeoplesFan
    {
        /// <summary>The view's log offset: points spread evenly in ln(years + this) are even on screen.</summary>
        public const double Lens = 4e3;

        /// <summary>Where the picture ends: the civilizations take over.</summary>
        public const double End = 4.03e3;

        /// <summary>Between two lines of a people.</summary>
        public const float PerMillion = 0.018f;

        /// <summary>Between two peoples when the fan is open.</summary>
        const float Gap = 0.32f;

        /// <summary>The fan is this far open once the first peoples have settled; the rest opens slowly until the end.</summary>
        const float HalfOpen = 0.72f;
        const double Opens = 72e3, Settled = 44e3;

        /// <summary>A people drifts on toward its lane after it has settled: this share of its journey, and no more than this.</summary>
        const double DriftOn = 0.7, DriftMost = 0.09;

        /// <summary>People who first settled a region (millions): judged, tens of thousands.</summary>
        const float Settlers = 0.02f;

        readonly PeoplesData data;
        readonly HumanWorld world;
        readonly double now;
        readonly int[] parents;

        public PeoplesFan(PeoplesData data, HumanWorld world, double nowYear)
        {
            this.data = data;
            this.world = world;
            now = nowYear;
            parents = new int[data.peoples.Length];
            for (int i = 0; i < parents.Length; i++) parents[i] = Find(data.peoples[i].parent);
        }

        public int Find(string people) => Array.FindIndex(data.peoples, p => p.id == people);

        public static double X(double yearsAgo) => Math.Log(yearsAgo + Lens);
        public static double YearsAgo(double x) => Math.Max(Math.Exp(x) - Lens, 0);

        /// <summary>Millions of people: a few settlers growing into the first estimate, then the estimates, even in log.</summary>
        public float Millions(int people, double yearsAgo)
        {
            PeoplesData.People p = data.peoples[people];
            float[] years = data.popYears;
            double first = now - years[0];
            if (yearsAgo >= first) return Between(Settlers, p.millions[0], p.settled, first, yearsAgo);
            int last = years.Length - 1;
            for (int i = 0; i < last; i++)
                if (yearsAgo >= now - years[i + 1]) return Between(p.millions[i], p.millions[i + 1], now - years[i], now - years[i + 1], yearsAgo);
            return p.millions[last];
        }

        static float Between(float a, float b, double from, double to, double yearsAgo)
        {
            float t = from <= to ? 1 : Mathf.Clamp01((float)((X(from) - X(yearsAgo)) / (X(from) - X(to))));
            return Mathf.Exp(Mathf.Lerp(Mathf.Log(Mathf.Max(a, 1e-3f)), Mathf.Log(Mathf.Max(b, 1e-3f)), t));
        }

        static float Spread(double yearsAgo)
        {
            float x = (float)X(yearsAgo), opens = (float)X(Opens), settled = (float)X(Settled);
            return HalfOpen * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(opens, settled, x)) +
                   (1 - HalfOpen) * Mathf.Pow(Mathf.InverseLerp(settled, (float)X(End), x), 0.75f);
        }

        float Width(int people, double yearsAgo) => PerMillion * Mathf.Max(Millions(people, yearsAgo) - 1, 0);

        /// <summary>The middle of a people's lane: before it left, it is part of the people it came from.</summary>
        public float Middle(int people, double yearsAgo, bool folded = false)
        {
            float lane;
            if (folded) lane = world.Rho(data.peoples[people].units, now - yearsAgo);
            else
            {
                float apart = Gap * Spread(yearsAgo);
                lane = 0.5f * Width(people, yearsAgo);
                for (int i = 0; i < people; i++) lane += Width(i, yearsAgo) + apart;
            }

            int parent = parents[people];
            if (parent < 0) return lane;
            double left = X(data.peoples[people].leaves), arrived = X(data.peoples[people].settled);
            float t = (float)((left - X(yearsAgo)) / (left - arrived + Math.Min(DriftOn * (left - arrived), DriftMost)));
            return t >= 1 ? lane : Mathf.Lerp(Middle(parent, yearsAgo, folded), lane, Mathf.SmoothStep(0, 1, t));
        }

        /// <summary>How far one of a people's lines stands from its middle, counted in lines: they split off outward, one by one.</summary>
        /// <param name="line">0 is the first line, odd ones lie east of it, even ones west.</param>
        public float Offset(int people, int line, double yearsAgo)
        {
            if (line == 0) return 0;
            float grown = Mathf.SmoothStep(0, 1, Millions(people, yearsAgo) - line);
            return ((line + 1) / 2 - 1 + grown) * (line % 2 == 1 ? 1 : -1);
        }

        /// <summary>Lines a people has when the picture ends: one for each million, at least one.</summary>
        public int Lines(int people) => Mathf.Max(1, Mathf.RoundToInt(Millions(people, End)));

        /// <summary>When a people's line begins (years ago): the first when the people leaves, the others as its millions grow.</summary>
        public double Begins(int people, int line)
        {
            if (line == 0) return data.peoples[people].leaves;
            double from = data.peoples[people].settled, to = End;
            for (int i = 0; i < 40; i++)
            {
                double middle = 0.5 * (from + to);
                if (Millions(people, middle) >= line) to = middle;
                else from = middle;
            }

            return to;
        }
    }

    /// <summary>
    /// Lines whose points move between two places, for the fan that opens and folds: the places are rewritten while it moves, the
    /// looks stay. The vertex layout of <see cref="LineMeshBuilder"/> in two streams.
    /// </summary>
    public sealed class FoldingLines
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Place
        {
            public Vector3 Pos, Prev, Next;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Look
        {
            public Color32 Color;
            public Vector4 P;   // side, width px, width world, id
            public Vector2 Q;   // intensity, flow
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 3, 0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4, 1),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 2, 1)
        };

        readonly List<Vector3> open = new List<Vector3>(8192), folded = new List<Vector3>(8192);
        readonly List<Look> looks = new List<Look>(16384);
        readonly List<(int first, int count)> lines = new List<(int, int)>(128);
        Place[] places;
        Mesh mesh;
        float at = -1;

        public int VertexCount => looks.Count;

        /// <summary>Adds a line by its points' looks; <paramref name="foldedPlaces"/> are the same points with the fan closed.</summary>
        public void Add(IReadOnlyList<LinePoint> points, IReadOnlyList<Vector3> foldedPlaces, float id, float flow = 0)
        {
            int n = points.Count;
            if (n < 2) return;
            lines.Add((open.Count, n));
            for (int i = 0; i < n; i++)
            {
                LinePoint p = points[i];
                open.Add(p.Data);
                folded.Add(foldedPlaces[i]);
                var look = new Look { Color = p.Color, P = new Vector4(-1, p.WidthPx, p.WidthWorld, id), Q = new Vector2(p.Intensity, flow) };
                looks.Add(look);
                look.P.x = 1;
                looks.Add(look);
            }
        }

        public Mesh ToMesh(string name)
        {
            int n = looks.Count;
            places = new Place[n];
            var triangles = new List<int>(n * 3);
            foreach ((int first, int count) in lines)
                for (int i = 2 * first; i < 2 * (first + count - 1); i += 2)
                {
                    triangles.Add(i);
                    triangles.Add(i + 1);
                    triangles.Add(i + 2);
                    triangles.Add(i + 2);
                    triangles.Add(i + 1);
                    triangles.Add(i + 3);
                }

            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(n, Layout);
            mesh.SetVertexBufferData(looks, 0, 0, n, 1);
            Fold(1);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            looks.Clear();
            return mesh;
        }

        /// <summary>Moves the lines between open (0) and folded (1); nothing is written while they rest.</summary>
        public void Fold(float t)
        {
            if (Mathf.Approximately(t, at)) return;
            at = t;
            foreach ((int first, int count) in lines)
            {
                Vector3 before = Vector3.LerpUnclamped(open[first], folded[first], t), here = before;
                for (int i = 0; i < count; i++)
                {
                    int k = first + i;
                    Vector3 after = i < count - 1 ? Vector3.LerpUnclamped(open[k + 1], folded[k + 1], t) : here;
                    places[2 * k] = places[2 * k + 1] = new Place { Pos = here, Prev = before, Next = after };
                    before = here;
                    here = after;
                }
            }

            mesh.SetVertexBufferData(places, 0, 0, places.Length, 0,
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds | MeshUpdateFlags.DontNotifyMeshUsers);
        }
    }
}
