using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>One piece of the figures' mesh that moves as a whole: a plate (one law), a stone, a bar, a plank.</summary>
    public sealed class RootPart
    {
        /// <summary>Its number in the mesh; which figure it belongs to (-1: none, it stands at the Big Bang).</summary>
        public int Index, Figure = -1;

        /// <summary>Its middle and the way its face looks, at rest; half its size.</summary>
        public Vector3 Pivot, Normal = Vector3.back;

        public float Half = 0.1f;
        public string Law, Name = "";
        public RootsData.Plate Plate;

        /// <summary>Its light (multiplies its colour).</summary>
        public float Light = 1;
    }

    /// <summary>A mesh put together on a worker thread.</summary>
    public sealed class RootMesh
    {
        public readonly List<Vector3> Pos = new List<Vector3>(), Off = new List<Vector3>(), Home = new List<Vector3>();
        public readonly List<Vector4> Info = new List<Vector4>(), Bary = new List<Vector4>(), Turns = new List<Vector4>();
        public readonly List<int> Tris = new List<int>();

        /// <summary>One facet with corners of its own. turns: 1 for the side opposite a corner where the form turns.</summary>
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector4 info, Vector3 turns, float quiet, Vector3 home)
        {
            int n = Pos.Count;
            Pos.Add(a);
            Pos.Add(b);
            Pos.Add(c);
            Bary.Add(new Vector4(1, 0, 0, quiet));
            Bary.Add(new Vector4(0, 1, 0, quiet));
            Bary.Add(new Vector4(0, 0, 1, quiet));
            for (int i = 0; i < 3; i++)
            {
                Info.Add(info);
                Turns.Add(turns);
                Home.Add(home);
                Tris.Add(n + i);
            }
        }

        /// <summary>goes: for each corner how much of it goes where the limb's figure goes, 0 to 1.</summary>
        public void Limb(Vector3 a, Vector3 oa, Vector3 b, Vector3 ob, Vector3 c, Vector3 oc, Vector4 info, Vector3 turns, float quiet, Vector3 goes)
        {
            Face(a, b, c, info, turns, quiet, Vector3.zero);
            int n = Turns.Count - 3;
            for (int i = 0; i < 3; i++) Turns[n + i] = new Vector4(turns.x, turns.y, turns.z, goes[i]);
            Off.Add(oa);
            Off.Add(ob);
            Off.Add(oc);
        }

        public Mesh ToMesh(string name, bool limbs)
        {
            Mesh m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(Pos);
            if (limbs) m.SetNormals(Off);
            m.SetUVs(0, Info);
            m.SetUVs(1, Bary);
            m.SetUVs(2, Turns);
            if (!limbs) m.SetUVs(3, Home);
            m.SetTriangles(Tris, 0);
            // everything moves in the shader: never culled
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            return m;
        }
    }

    /// <summary>
    /// The roots as meshes (worker thread): the figures plate by plate, their stones and floors, the Big Bang, the cone of what can follow,
    /// the four other universes, and the limbs.
    /// </summary>
    public sealed class RootsBuild
    {
        public const int Steel = 3, Dark = 4, Pale = 5;

        /// <summary>The most parts the shader holds.</summary>
        public const int MostParts = 640;

        public readonly RootMesh Figures = new RootMesh(), Limbs = new RootMesh();
        public readonly List<RootPart> Parts = new List<RootPart>();

        /// <summary>For each figure its plates, in the order of the data, and its other pieces by name.</summary>
        public RootPart[][] Plates;

        public Dictionary<string, List<RootPart>>[] Pieces;

        /// <summary>The limb of each figure and of each question (index into the limbs' light).</summary>
        public int[] SideLimb, MainLimb;

        /// <summary>Each limb as a line of points, from the Big Bang's end to its tip, and its thickness at both ends.</summary>
        public Vector3[][] Lines;

        public float[][] Thick;

        /// <summary>For each point of a limb how much of it goes where its figure goes (0 at the fork, 1 at the figure), and whose limb it is
        /// (-1: a main limb).</summary>
        public float[][] Goes;

        public int[] LimbFigure;

        /// <summary>Half the height of the stone of the Big Bang; how far toward the eye it stands before the limbs.</summary>
        public const float Stone = 0.50f, StoneNear = 0.24f;

        public const float Widen = 1.55f;

        System.Random random = new System.Random(7);

        float Rnd(float a, float b) => a + (b - a) * (float)random.NextDouble();

        public RootsBuild(RootsData d, bool small)
        {
            Plates = new RootPart[d.forms.Length][];
            Pieces = new Dictionary<string, List<RootPart>>[d.forms.Length];
            for (int f = 0; f < d.forms.Length; f++) Figure(d, f);
            BigBang();
            Cone(d, small);
            Others(d, small);
            BuildLimbs(d, small);
            if (Parts.Count > MostParts) Debug.LogError($"[Why] the roots have {Parts.Count} pieces, the shader holds {MostParts}");
        }

        /// <summary>How far a figure leans toward the eye, in degrees, so that one looks into the bowl, onto the floors and down the funnel.</summary>
        public static float Tilt(string id) =>
            id == "balance" ? 46 : id == "spread" ? 48 : id == "pull" ? 26 : id == "disorder" ? 14 : id == "game" ? 38 : id == "selection" ? 10 : 0;

        /// <summary>A place of a figure as it stands, leaning about the figure's middle.</summary>
        public static Vector3 Leaning(RootsData.Form form, Vector3 at)
        {
            float a = Tilt(form.id) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector3 r = at - form.At;
            return form.At + new Vector3(r.x, c * r.y + s * r.z, c * r.z - s * r.y);
        }

        RootPart Part(int figure, Vector3 pivot, string name, float light = 1)
        {
            RootPart p = new RootPart { Index = Math.Min(Parts.Count, MostParts - 1), Figure = figure, Pivot = pivot, Name = name, Light = light };
            Parts.Add(p);
            return p;
        }

        void Figure(RootsData d, int f)
        {
            RootsData.Form form = d.forms[f];
            Vector3 at = form.At;
            float s = form.size;
            Plates[f] = new RootPart[form.plates.Length];
            Pieces[f] = new Dictionary<string, List<RootPart>>();
            for (int i = 0; i < form.plates.Length; i++)
            {
                RootsData.Plate q = form.plates[i];
                bool fell = q.grade == "fell";
                RootPart p = Part(f, at + q.At * s, "plate", fell ? 0.22f : q.grade == "conjecture" ? 0.75f : 1);
                p.Law = q.law;
                p.Plate = q;
                Plates[f][i] = p;
                int apex = q.V.Length - 2;
                p.Normal = (q.V[apex] - q.V[apex + 1]).normalized;
                float half = 0;
                for (int k = 0; k < apex; k++) half += (q.V[k] - q.At).magnitude;
                p.Half = s * half / Mathf.Max(apex, 1);
                foreach (int[] t in q.t)
                {
                    Figures.Face(at + q.V[t[0]] * s, at + q.V[t[1]] * s, at + q.V[t[2]] * s,
                        new Vector4(p.Index, q.tier, 0, Rnd(0, 1)), new Vector3(0, 0, 1), 0.30f, at);
                }
            }

            foreach (RootsData.Body b in form.bodies)
            {
                int hue = b.hue == "matter" ? 0 : b.hue == "life" ? 1 : b.hue == "mind" ? 2 : b.hue == "steel" ? Steel : Dark;
                switch (b.name)
                {
                    case "both":
                    case "posts":
                        // two stones in one mesh: each moves on its own
                        Split(f, b, at, s, hue, b.t.Length / 2);
                        break;
                    case "links":
                        // one bar is six corners and six facets
                        Split(f, b, at, s, hue, 6);
                        break;
                    case "one way down":
                        // the way is worked out anew for the balls that run down it
                        for (int k = 0; k < 3; k++) Ball(f, "runner", at, 0.075f * s, Steel, 1.3f);
                        break;
                    default:
                        // the ball one pushes is what the bowl is about: it is large enough to be seen over the near rim
                        Vector3[] mesh = b.V;
                        if (b.name == "ball") mesh = Grown(mesh, 1.6f);
                        Piece(f, b.name, mesh, b.t, 0, b.t.Length, at, s, hue, b.light, b.name == "star" ? 0.9f : 0);
                        break;
                }
            }

            if (form.id == "scaling") Ball(f, "glider", at, 0.07f * s, Steel, 1.8f);
        }

        void Split(int f, RootsData.Body b, Vector3 at, float s, int hue, int faces)
        {
            for (int i = 0; i + faces <= b.t.Length; i += faces) Piece(f, b.name, b.V, b.t, i, faces, at, s, hue, b.light, 0);
        }

        void Piece(int f, string name, Vector3[] v, int[][] t, int from, int count, Vector3 at, float s, int hue, float light, float rim)
        {
            Vector3 middle = Vector3.zero, lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f;
            for (int i = from; i < from + count; i++)
            {
                foreach (int k in t[i])
                {
                    lo = Vector3.Min(lo, v[k]);
                    hi = Vector3.Max(hi, v[k]);
                }
            }

            middle = (lo + hi) * 0.5f;
            RootPart p = Part(f, at + middle * s, name, light);
            p.Half = s * (hi - lo).magnitude * 0.4f;
            if (!Pieces[f].TryGetValue(name, out List<RootPart> list)) Pieces[f][name] = list = new List<RootPart>();
            list.Add(p);
            for (int i = from; i < from + count; i++)
            {
                // the along-the-bar place of each corner, for the light that runs down it
                Vector3 a = v[t[i][0]], b = v[t[i][1]], c = v[t[i][2]];
                float own = Rnd(0, 1);
                if (name == "links")
                {
                    // the bars of the net are stout: nothing here is a line drawing
                    Vector3 one = (v[t[from][0]] + v[t[from][1]] + v[t[from][2]]) / 3, two = (v[t[from + 3][0]] + v[t[from + 3][1]] + v[t[from + 3][2]]) / 3;
                    a = Stout(a, one, two);
                    b = Stout(b, one, two);
                    c = Stout(c, one, two);
                }

                Figures.Face(at + a * s, at + b * s, at + c * s, new Vector4(p.Index, hue, 0, own), new Vector3(0, 0, rim > 0 ? 1 : 0), rim > 0 ? 0.2f : 0.16f, at);
                if (name == "links")
                {
                    Vector3 end0 = (v[t[from][0]]), end1 = (v[t[from + 3][1]]);
                    Vector3 way = end1 - end0;
                    float len = Mathf.Max(way.sqrMagnitude, 1e-6f);
                    for (int k = 0; k < 3; k++)
                    {
                        int n = Figures.Info.Count - 3 + k;
                        Vector3 corner = v[t[i][k]];
                        Vector4 info = Figures.Info[n];
                        info.z = Mathf.Clamp01(Vector3.Dot(corner - end0, way) / len);
                        Figures.Info[n] = info;
                    }
                }
            }
        }

        static Vector3[] Grown(Vector3[] v, float by)
        {
            Vector3 lo = v[0], hi = v[0];
            foreach (Vector3 p in v)
            {
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
            }

            Vector3[] to = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) to[i] = (lo + hi) * 0.5f + (v[i] - (lo + hi) * 0.5f) * by;
            return to;
        }

        static Vector3 Stout(Vector3 p, Vector3 from, Vector3 to)
        {
            Vector3 way = (to - from).normalized, on = from + way * Vector3.Dot(p - from, way);
            return on + (p - on) * 2.4f;
        }

        static readonly Vector3[] Octa = { Vector3.right, Vector3.up, Vector3.left, Vector3.down, Vector3.back, Vector3.forward };

        static readonly int[][] OctaFaces =
        {
            new[] { 0, 1, 4 }, new[] { 1, 2, 4 }, new[] { 2, 3, 4 }, new[] { 3, 0, 4 }, new[] { 1, 0, 5 }, new[] { 2, 1, 5 }, new[] { 3, 2, 5 }, new[] { 0, 3, 5 }
        };

        /// <summary>A small cut stone at the figure's middle, moved where it is wanted each frame.</summary>
        void Ball(int f, string name, Vector3 at, float r, int hue, float light)
        {
            RootPart p = Part(f, at, name, light);
            p.Half = r;
            if (!Pieces[f].TryGetValue(name, out List<RootPart> list)) Pieces[f][name] = list = new List<RootPart>();
            list.Add(p);
            foreach (int[] t in OctaFaces)
            {
                Figures.Face(at + Octa[t[0]] * r, at + Octa[t[1]] * r, at + Octa[t[2]] * r, new Vector4(p.Index, hue, 0, Rnd(0, 1)), Vector3.zero, 0.35f, at);
            }
        }

        /// <summary>A plank or a shard with a raised middle: four rim corners, one apex to each side.</summary>
        void Shard(RootPart p, Vector3 along, Vector3 across, Vector3 n, float a, float b, float t, int hue)
        {
            Vector3 c = p.Pivot;
            Vector3[] rim = { c + along * a, c + across * b, c - along * a, c - across * b };
            Vector3 front = c + n * t, back = c - n * t;
            float own = Rnd(0, 1);
            for (int k = 0; k < 4; k++)
            {
                Figures.Face(rim[k], rim[(k + 1) % 4], front, new Vector4(p.Index, hue, 0, own), new Vector3(0, 0, 1), 0.3f, Vector3.zero);
                Figures.Face(rim[(k + 1) % 4], rim[k], back, new Vector4(p.Index, hue, 0, own), new Vector3(0, 0, 1), 0.3f, Vector3.zero);
            }
        }

        /// <summary>The stone everything grows from: large, pale and free, a little before the limbs that come out of its lower side.</summary>
        void BigBang()
        {
            Vector3 middle = new Vector3(0, 0, -StoneNear);
            RootPart p = Part(-1, middle, "bang", 2.0f);
            p.Half = Stone * 0.8f;
            // a cut stone of eight long facets, one edge toward the eye and a little to the side, so that the facets catch light differently
            Vector3[] ring = new Vector3[4];
            for (int i = 0; i < 4; i++) ring[i] = middle + new Vector3(Mathf.Cos(i * Mathf.PI / 2 - 1.25f), 0, Mathf.Sin(i * Mathf.PI / 2 - 1.25f)) * (Stone * 0.78f);
            for (int i = 0; i < 4; i++)
            {
                Figures.Face(ring[i], ring[(i + 1) % 4], middle + Vector3.up * Stone, new Vector4(p.Index, Pale, 0, Rnd(0, 1)), new Vector3(0, 0, 1), 0.5f, Vector3.zero);
                Figures.Face(ring[(i + 1) % 4], ring[i], middle + Vector3.down * Stone, new Vector4(p.Index, Pale, 0, Rnd(0, 1)), new Vector3(0, 0, 1), 0.5f, Vector3.zero);
            }
        }

        /// <summary>The cone upward from the Big Bang: rings of loose planks, the higher the further apart, smaller and more tilted.</summary>
        void Cone(RootsData d, bool small)
        {
            float[] heights = d.cone.heights;
            int[] counts = d.cone.counts;
            for (int k = 0; k < heights.Length; k++)
            {
                float h = heights[k], r = 0.14f + h * 0.6f;
                int n = small ? (counts[k] * 2 + 2) / 3 : counts[k];
                for (int i = 0; i < n; i++)
                {
                    float a = 2 * Mathf.PI * (i + 0.5f * k) / n, loose = k / 3f;
                    Vector3 out_ = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 at = out_ * r + Vector3.up * (h + Rnd(-0.05f, 0.05f) * loose);
                    RootPart p = Part(-1, at, "cone", 0.62f - 0.11f * k);
                    Vector3 up = (out_ * 0.62f + Vector3.up).normalized, side = Vector3.Cross(Vector3.up, out_).normalized;
                    Vector3 n_ = Vector3.Cross(up, side).normalized;
                    Quaternion tilt = Quaternion.Euler(Rnd(-1, 1) * 24 * loose, Rnd(-1, 1) * 24 * loose, Rnd(-1, 1) * 24 * loose);
                    p.Normal = tilt * n_;
                    p.Half = 0.1f;
                    Shard(p, tilt * up, tilt * side, tilt * n_, 0.17f - 0.02f * k, Mathf.PI * r / n * (0.78f - 0.12f * k), 0.03f, Steel);
                }
            }
        }

        /// <summary>The four other universes: dark dashes along the lines of the file.</summary>
        void Others(RootsData d, bool small)
        {
            for (int o = 0; o < d.others.Length; o++)
            {
                Vector3[] line = d.others[o].Points;
                float length = 0;
                for (int i = 1; i < line.Length; i++) length += (line[i] - line[i - 1]).magnitude;
                int n = Mathf.Clamp(Mathf.RoundToInt(length / (small ? 0.3f : 0.2f)), 3, 40);
                for (int k = 0; k < n; k++)
                {
                    float want = length * (k + 0.5f) / n, gone = 0;
                    int i = 1;
                    for (; i < line.Length - 1; i++)
                    {
                        float step = (line[i] - line[i - 1]).magnitude;
                        if (gone + step >= want) break;
                        gone += step;
                    }

                    Vector3 way = (line[i] - line[i - 1]);
                    float t = way.magnitude > 1e-6f ? Mathf.Clamp01((want - gone) / way.magnitude) : 0;
                    Vector3 at = line[i - 1] + way * t;
                    way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector3.right;
                    RootPart p = Part(-1, at, "other" + o, 0.62f);
                    Vector3 across = Vector3.Cross(Vector3.back, way).normalized;
                    Shard(p, way, across, Vector3.back, length / n * 0.34f, 0.045f, 0.022f, Steel);
                }
            }
        }

        // ------------------------------------------------------------------ the limbs

        void BuildLimbs(RootsData d, bool small)
        {
            SideLimb = new int[d.forms.Length];
            MainLimb = new int[d.questions.Length];
            Lines = new Vector3[d.roots.Length][];
            Thick = new float[d.roots.Length][];
            Goes = new float[d.roots.Length][];
            LimbFigure = new int[d.roots.Length];
            for (int l = 0; l < d.roots.Length; l++)
            {
                RootsData.Limb limb = d.roots[l];
                bool main = string.IsNullOrEmpty(limb.of);
                int f = main ? -1 : Array.FindIndex(d.forms, x => x.id == limb.id);
                LimbFigure[l] = f;
                if (main) MainLimb[Array.FindIndex(d.questions, q => q.id == limb.id)] = l;
                Vector3[] line = Smooth(limb.Points, 4);
                float from = limb.thick[0] * Widen, to_ = limb.thick[1] * Widen;
                if (main)
                {
                    // it comes out of the lower side of the stone, and runs on a little past its fork to a point: no end stands open
                    Vector3 way = line[line.Length / 2].normalized;
                    Vector3 root = new Vector3(way.x * Stone * 0.22f, -Stone * 0.55f, 0);
                    for (int i = 0; i < line.Length; i++) line[i] += root * Mathf.Pow(1 - i / (float)(line.Length - 1), 2);
                    Array.Resize(ref line, line.Length + 1);
                    line[line.Length - 1] = line[line.Length - 2] + (line[line.Length - 2] - line[line.Length - 3]).normalized * (to_ * 1.6f);
                }
                else
                {
                    SideLimb[f] = l;
                    from = Mathf.Max(from, 0.11f);
                    // it ends in a point just inside the rim of its figure
                    RootsData.Form form = d.forms[f];
                    Vector3 tip = line[line.Length - 1];
                    Vector3 rim = form.At + (tip - form.At).normalized * (form.size * 0.72f);
                    Array.Resize(ref line, line.Length + 1);
                    line[line.Length - 1] = rim;
                }

                Lines[l] = line;
                Thick[l] = new[] { from, to_ };
                float[] goes = new float[line.Length];
                float[] at = Along(line);
                if (!main)
                {
                    for (int i = 0; i < line.Length; i++) goes[i] = Mathf.SmoothStep(0, 1, at[i]);
                }

                Goes[l] = goes;
                Tube(l, line, from, to_, limb.share, main ? (small ? 7 : 10) : (small ? 6 : 8), main, goes);
                if (main) continue;
                // rootlets: short pointed twigs that leave the side roots, so that they read as roots and not as pipes
                for (int k = 0; k < 3; k++)
                {
                    float u = 0.22f + 0.22f * k + Rnd(-0.05f, 0.05f);
                    int i = Mathf.Clamp((int)(u * (line.Length - 1)), 1, line.Length - 2);
                    Vector3 way = (line[i + 1] - line[i - 1]).normalized;
                    Vector3 aside = Vector3.Cross(way, Vector3.back).normalized * (k % 2 == 0 ? 1 : -1);
                    Vector3 end = line[i] + (way * 0.55f + aside * 0.55f + Vector3.down * 0.25f) * Rnd(0.45f, 0.75f);
                    Vector3 bend = line[i] + (way * 0.35f + aside * 0.2f) * 0.5f;
                    Vector3[] twig = Smooth(new[] { line[i], bend, end }, 3);
                    Tube(l, twig, Mathf.Lerp(from, to_, u) * 0.62f, 0.004f, limb.share, 4, false, Same(twig.Length, goes[i]), u);
                }

                Grip(d.forms[f], l, line, limb, small);
            }
        }

        /// <summary>Fine roots that run on from near a side root's end into the pieces of its figure nearest to it: the root holds what grew
        /// from it.</summary>
        void Grip(RootsData.Form form, int l, Vector3[] line, RootsData.Limb limb, bool small)
        {
            int begin = Mathf.Max(1, line.Length - 4);
            Vector3 tip = line[line.Length - 1], start = line[begin];
            List<Vector3> pieces = new List<Vector3>();
            foreach (RootsData.Plate q in form.plates)
            {
                if (q.grade != "fell") pieces.Add(Leaning(form, form.At + q.At * form.size));
            }

            pieces.Sort((a, b) => (a - tip).sqrMagnitude.CompareTo((b - tip).sqrMagnitude));
            List<Vector3> held = new List<Vector3>();
            float apart = form.size * 0.42f;
            foreach (Vector3 q in pieces)
            {
                if (held.Count == (small ? 2 : 3)) break;
                if (held.Exists(h => (h - q).magnitude < apart)) continue;
                held.Add(q);
                // it ends behind the piece
                Vector3 end = q + new Vector3(0, 0, 0.04f);
                Vector3 bend = Vector3.Lerp(start, end, 0.5f) + (tip - start) * 0.35f;
                Vector3[] root = Smooth(new[] { start, bend, end }, 4);
                Tube(l, root, Thick[l][1] * 0.62f, 0.012f, limb.share, 4, false, Same(root.Length, 1), 0.9f);
            }
        }

        static float[] Same(int n, float v)
        {
            float[] a = new float[n];
            for (int i = 0; i < n; i++) a[i] = v;
            return a;
        }

        /// <summary>How far along a line each of its points lies, 0 to 1.</summary>
        static float[] Along(Vector3[] line)
        {
            float[] u = new float[line.Length];
            for (int i = 1; i < line.Length; i++) u[i] = u[i - 1] + (line[i] - line[i - 1]).magnitude;
            float all = Mathf.Max(u[u.Length - 1], 1e-4f);
            for (int i = 1; i < line.Length; i++) u[i] /= all;
            return u;
        }

        static Vector3[] Smooth(Vector3[] p, int cut)
        {
            List<Vector3> to = new List<Vector3>();
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector3 a = p[Math.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Math.Min(i + 2, p.Length - 1)];
                for (int k = 0; k < cut; k++)
                {
                    float t = k / (float)cut, t2 = t * t, t3 = t2 * t;
                    to.Add(0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3));
                }
            }

            to.Add(p[p.Length - 1]);
            return to.ToArray();
        }

        /// <summary>How many of n faces each tier has: by its share, one at least where it has any.</summary>
        static int[] Faces(int[] share, int n)
        {
            int[] c = new int[3];
            float all = Mathf.Max(share[0] + share[1] + share[2], 1);
            int used = 0;
            for (int t = 0; t < 3; t++)
            {
                c[t] = share[t] > 0 ? Mathf.Max(1, Mathf.RoundToInt(n * share[t] / all)) : 0;
                used += c[t];
            }

            while (used != n)
            {
                int most = 0;
                for (int t = 1; t < 3; t++) if (c[t] > c[most]) most = t;
                int step = used > n ? -1 : 1;
                c[most] += step;
                used += step;
            }

            return c;
        }

        /// <summary>A limb cut like crystal: straight pieces with flat faces, each face of one tier, the tiers side by side as strands.</summary>
        void Tube(int limb, Vector3[] line, float from, float to, int[] share, int n, bool main, float[] goes, float begins = -1)
        {
            int m = line.Length;
            int[] counts = Faces(share, n);
            Vector3[,] ring = new Vector3[m, n + 1];
            Vector3 side = Vector3.zero;
            float[] u = Along(line);
            for (int i = 0; i < m; i++)
            {
                Vector3 way = (line[Math.Min(i + 1, m - 1)] - line[Math.Max(i - 1, 0)]).normalized;
                Vector3 first = Vector3.Cross(way, Vector3.back);
                side = i == 0 ? first.normalized : (side - way * Vector3.Dot(side, way)).normalized;
                if (side.sqrMagnitude < 0.5f) side = first.normalized;
                Vector3 back = Vector3.Cross(side, way);
                float r = Mathf.Lerp(from, to, Mathf.Pow(u[i], 0.85f));
                // slim where it leaves the stone, so that the stone stands free, and broad below it; every joint a little broader or narrower
                if (main) r *= Mathf.Lerp(0.45f, 1.08f, Mathf.SmoothStep(0, 1, u[i] / 0.3f));
                if (i > 0 && i < m - 1) r *= Rnd(0.86f, 1.14f);
                // every end is a point
                if (i == m - 1 || i == 0 && main) r = 0.002f;
                float twist = (main ? 0.55f : 0.8f) * u[i];
                for (int k = 0; k <= n; k++)
                {
                    float a = 2 * Mathf.PI * ((k % n) / (float)n + twist);
                    ring[i, k] = (side * Mathf.Cos(a) + back * Mathf.Sin(a)) * r;
                }
            }

            for (int k = 0; k < n; k++)
            {
                int tier = k < counts[0] ? 0 : k < counts[0] + counts[1] ? 1 : 2;
                int left = (k + n - 1) % n, right = (k + 1) % n;
                int tl = left < counts[0] ? 0 : left < counts[0] + counts[1] ? 1 : 2;
                int tr = right < counts[0] ? 0 : right < counts[0] + counts[1] ? 1 : 2;
                for (int i = 0; i + 1 < m; i++)
                {
                    // how far down its root a place lies, 0 at the Big Bang and 1 at the tips
                    float s0 = begins >= 0 ? 0.45f + 0.55f * begins : (main ? 0.45f * u[i] : 0.45f + 0.55f * u[i]);
                    float s1 = begins >= 0 ? 0.45f + 0.55f * Mathf.Min(1, begins + u[i + 1] * 0.3f) : (main ? 0.45f * u[i + 1] : 0.45f + 0.55f * u[i + 1]);
                    float own = Rnd(0, 1);
                    Vector3 a = line[i], b = line[i + 1];
                    // the sides where two tiers meet are lit
                    float ea = tl != tier ? 1 : 0, eb = tr != tier ? 1 : 0;
                    // two facets of a face: (i,k) (i,k+1) (i+1,k+1) and (i,k) (i+1,k+1) (i+1,k)
                    float ga = goes[i], gb = goes[i + 1];
                    Limbs.Limb(a, ring[i, k], a, ring[i, k + 1], b, ring[i + 1, k + 1], new Vector4(limb, tier, s0, own), new Vector3(eb, 0, 0), 0.1f, new Vector3(ga, ga, gb));
                    Limbs.Limb(a, ring[i, k], b, ring[i + 1, k + 1], b, ring[i + 1, k], new Vector4(limb, tier, s1, own), new Vector3(0, ea, 0), 0.1f, new Vector3(ga, gb, gb));
                }
            }
        }
    }
}
