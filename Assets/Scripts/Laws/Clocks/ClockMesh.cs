using System.Collections.Generic;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// The facets of the old clocks: cut plates and planks on one flat picture, laid out in the units of the canvas (from the top left,
    /// 1080 to the height of a wide screen) and put on the stage a little in relief, so that the facets catch light each in a tone of its own.
    /// What moves says so in its vertices; the shader (LwClock.shader) does the moving, so that nothing is built again while it runs.
    /// </summary>
    sealed class ClockMesh
    {
        /// <summary>What the shader does with a facet.</summary>
        public enum Move
        {
            /// <summary>Stands.</summary>
            Still = 0,
            /// <summary>Grows out of <see cref="Style.From"/> from <see cref="Style.At"/> on.</summary>
            Grow = 1,
            /// <summary>Loose: it drifts by a hair; appears at At, darkens from Dark on.</summary>
            Loose = 2,
            /// <summary>Stands and glints: the curtain and the bars.</summary>
            Glint = 3,
            /// <summary>Falls into its place from From, from At on, for Lasts seconds.</summary>
            Fall = 4,
            /// <summary>Is not there before At; then stands.</summary>
            Appear = 5,
            /// <summary>Falls away to From from At on and goes dark.</summary>
            Drop = 6
        }

        public const int Matter = 0, Life = 1, Mind = 2, Steel = 3, White = 4;

        public struct Style
        {
            public Move Move;
            public int Tier, Id;
            public float Bright, At, Lasts, Dark, Near, Edge;

            /// <summary>Falls or grows, and is not there before its time.</summary>
            public bool Hidden;

            /// <summary>In canvas units: where it comes from, against where it ends.</summary>
            public Vector2 From;

            /// <summary>Stands on this line (from the top, canvas units): what is at it does not move, so that a bar rises out of it.</summary>
            public float Foot;

            /// <summary>How much farther than by a hair a loose piece drifts: 0 as usual, 1 twice as far.</summary>
            public float Sway;

            /// <summary>The chance of its facets, where they are to have none of their own (above 0): pieces that share it are equally light.</summary>
            public float Same;

            public static Style Of(int tier, float bright = 1) => new Style { Tier = tier, Bright = bright, Dark = 1e6f, Id = -1, Lasts = 0.5f };
        }

        /// <summary>The id of a piece that belongs to another and is gone while the pointer rests on a third.</summary>
        public static int OnlyWith(int id) => -2 - id;

        /// <summary>The id of a piece that is there only while the pointer rests on another.</summary>
        public static int ComesWith(int id) => -1000 - id;

        readonly List<Vector3> at = new List<Vector3>(4096);
        readonly List<Vector4> corner = new List<Vector4>(4096), turns = new List<Vector4>(4096), more = new List<Vector4>(4096), from = new List<Vector4>(4096), other = new List<Vector4>(4096);
        readonly List<int> tris = new List<int>(6144);

        float wide, high, unit, piece;
        int seed;

        /// <summary>A new picture for a canvas of this size, drawn so that its height is so many units of the stage.</summary>
        public void Begin(Vector2 canvas, float stageHigh)
        {
            wide = canvas.x;
            high = canvas.y;
            unit = stageHigh / Mathf.Max(1, canvas.y);
            seed = 7;
            at.Clear();
            corner.Clear();
            turns.Clear();
            more.Clear();
            from.Clear();
            other.Clear();
            tris.Clear();
        }

        /// <summary>A place of the picture on the stage: x from the left and y from the top in canvas units, near toward the eye.</summary>
        public Vector3 Place(float x, float y, float near = 0) => new Vector3((x - 0.5f * wide) * unit, (0.5f * high - y) * unit, -near * unit);

        float Chance()
        {
            seed = unchecked(seed * 1103515245 + 12345);
            return ((seed >> 16) & 0x7fff) / 32767f;
        }

        float Chance(in Style s)
        {
            float own = Chance();
            return s.Same > 0 ? s.Same : own;
        }

        void Vertex(Vector2 p, float near, Vector3 bary, Vector3 lit, float chance, in Style s)
        {
            at.Add(Place(p.x, p.y, near + s.Near));
            corner.Add(new Vector4(bary.x, bary.y, bary.z, (float)s.Move));
            turns.Add(new Vector4(lit.x, lit.y, lit.z, s.Tier));
            more.Add(new Vector4(chance, s.At, s.Dark, s.Bright));
            Vector2 comes = s.Foot > 0 && p.y > s.Foot - 8 ? Vector2.zero : s.From;
            from.Add(new Vector4(comes.x * unit, -comes.y * unit, s.Sway, s.Id));
            other.Add(new Vector4(s.Lasts, s.Edge, s.Hidden ? 1 : 0, piece));
        }

        /// <summary>One facet of three corners. lit: 1 for each side (lying opposite to corner a, b, c) where the form turns.</summary>
        public void Tri(Vector2 a, float za, Vector2 b, float zb, Vector2 c, float zc, Vector3 lit, in Style s)
        {
            float chance = Chance(s);
            int k = at.Count;
            Vertex(a, za, new Vector3(1, 0, 0), lit, chance, s);
            Vertex(b, zb, new Vector3(0, 1, 0), lit, chance, s);
            Vertex(c, zc, new Vector3(0, 0, 1), lit, chance, s);
            tris.Add(k);
            tris.Add(k + 1);
            tris.Add(k + 2);
        }

        /// <summary>A flat face of four corners in a ring; ab, bc, cd, da say which of its sides are lit edges.</summary>
        public void Quad(Vector2 a, float za, Vector2 b, float zb, Vector2 c, float zc, Vector2 d, float zd, bool ab, bool bc, bool cd, bool da, in Style s)
        {
            float chance = Chance(s);
            int k = at.Count;
            // the diagonal a c only divides the face
            Vector3 first = new Vector3(bc ? 1 : 0, 0, ab ? 1 : 0), second = new Vector3(cd ? 1 : 0, da ? 1 : 0, 0);
            Vertex(a, za, new Vector3(1, 0, 0), first, chance, s);
            Vertex(b, zb, new Vector3(0, 1, 0), first, chance, s);
            Vertex(c, zc, new Vector3(0, 0, 1), first, chance, s);
            Vertex(a, za, new Vector3(1, 0, 0), second, chance, s);
            Vertex(c, zc, new Vector3(0, 1, 0), second, chance, s);
            Vertex(d, zd, new Vector3(0, 0, 1), second, chance, s);
            for (int i = 0; i < 6; i++) tris.Add(k + i);
        }

        /// <summary>A cut stone seen from the front: a top face that takes the light and a front face that turns from it.</summary>
        public void Plate(Vector2 c, float w, float h, Style s)
        {
            float x = 0.5f * w, y = 0.5f * h, d = 0.42f * h;
            piece = Chance();
            // each face is flat: its two upper corners lie level, and its two lower ones
            Vector2 a = c + new Vector2(-x + 0.08f * w, -y), b = c + new Vector2(x - 0.03f * w, -y);
            Vector2 right = c + new Vector2(x, -0.04f * h), left = c + new Vector2(-x, -0.04f * h);
            Vector2 e = c + new Vector2(x - 0.13f * w, y), f = c + new Vector2(-x + 0.1f * w, y);
            Quad(a, 0, b, 0, right, d, left, d, true, true, false, true, s);
            Quad(left, d, right, d, e, 0, f, 0, false, true, true, true, s);
        }

        /// <summary>The frame of a plate with nothing in it: four narrow faces that drift as one.</summary>
        public void Frame(Vector2 c, float w, float h, float thick, Style s)
        {
            float x = 0.5f * w, y = 0.5f * h, t = thick;
            piece = Chance();
            Bar(-x, -y, x, -y + t);
            Bar(-x, y - t, x, y);
            Bar(-x, -y + t, -x + t, y - t);
            Bar(x - t, -y + t, x, y - t);
            void Bar(float l, float top, float r, float foot) =>
                Quad(c + new Vector2(l, top), 0, c + new Vector2(r, top), 0, c + new Vector2(r, foot), 0, c + new Vector2(l, foot), 0, false, false, false, false, s);
        }

        /// <summary>A cut plank from a to b: a ridge along it, a lit face above and a dark one below, both ends cut slantwise.</summary>
        public void Plank(Vector2 a, Vector2 b, float thick, Style s)
        {
            Vector2 along = b - a;
            float length = along.magnitude;
            if (length < 0.5f) return;
            piece = Chance();
            along /= length;
            // "up" is the side toward the top of the picture, or toward its left where the plank stands upright
            Vector2 up = new Vector2(along.y, -along.x);
            if (up.y > 0 || up.y == 0 && up.x > 0) up = -up;
            float h = 0.5f * thick, skew = Mathf.Min(0.55f * thick, 0.4f * length), d = 0.55f * thick;
            Vector2 topA = a + up * h + along * skew, topB = b + up * h, midA = a, midB = b - along * (0.25f * skew), lowA = a - up * h + along * (0.35f * skew), lowB = b - up * h - along * skew;
            Quad(topA, 0, topB, 0, midB, d, midA, d, true, true, false, true, s);
            Quad(midA, d, midB, d, lowB, 0, lowA, 0, false, true, true, true, s);
        }

        /// <summary>A splinter that lies along its way: a ridge from tail to nose, a lit side and a dark one.</summary>
        public void Shard(Vector2 c, Vector2 along, float length, float thick, in Style s)
        {
            piece = Chance();
            Vector2 up = new Vector2(along.y, -along.x);
            if (up.y > 0 || up.y == 0 && up.x > 0) up = -up;
            Vector2 tail = c - along * (0.5f * length), nose = c + along * (0.5f * length);
            Vector2 high = c + up * (0.5f * thick) - along * (0.14f * length), low = c - up * (0.5f * thick) + along * (0.10f * length);
            float d = 0.5f * thick;
            Tri(tail, 0, high, 0, nose, d, new Vector3(1, 0.4f, 1), s);
            Tri(tail, 0, nose, d, low, 0, new Vector3(1, 1, 0.4f), s);
        }

        /// <summary>A slab that stands upright, of the curtain or of a bar of a chart: two long faces and a ridge.</summary>
        public void Slab(Vector2 top, Vector2 bottom, float wide, Style s, float point = -1, float depth = -1)
        {
            piece = Chance();
            float x = 0.5f * wide, d = depth >= 0 ? depth : 0.5f * wide, cut = point >= 0 ? point : Mathf.Min(x, 0.3f * Vector2.Distance(top, bottom));
            Vector2 tl = top + new Vector2(-x, 0.5f * cut), tm = top, tr = top + new Vector2(x, cut);
            Vector2 bl = bottom + new Vector2(-x, -cut), bm = bottom, br = bottom + new Vector2(x, -0.5f * cut);
            Quad(tl, 0, tm, d, bm, d, bl, 0, true, false, true, true, s);
            Quad(tm, d, tr, 0, br, 0, bm, d, true, true, true, false, s);
        }

        public void Write(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, turns);
            mesh.SetUVs(2, more);
            mesh.SetUVs(3, from);
            mesh.SetUVs(4, other);
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100);
        }
    }
}
