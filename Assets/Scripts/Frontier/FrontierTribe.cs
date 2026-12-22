using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// A mesh of light round one person, in patches of ground. Its shape, its style and its light lie in streams of their own, so
    /// a figure can move or a river light up without sending the rest again. Drawn in object space by Why/Line, Why/Packets or
    /// Why/Surface. Main thread.
    /// </summary>
    internal sealed class LightMesh
    {
        public enum Kind { Line, Packets, Sheet }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>Seconds a piece takes to light up once its moment has come.</summary>
        const float Rise = 0.7f;

        readonly Kind kind;
        readonly int corners, stride;   // vectors of shape and floats of style a vertex
        Vector3[] shape;
        float[] style;
        Color32[] tint, light;
        float[] birth;
        int[] index;
        float lastBirth, shone = -1;

        // the stroke being drawn
        readonly Vector3[] at = new Vector3[128];
        readonly float[] wide = new float[128], thick = new float[128], power = new float[128], born = new float[128];
        readonly Color32[] ink = new Color32[128];
        int n;

        /// <summary>World units a patch: the shaders take widths in world units.</summary>
        public float Side = 1;

        public int Vertices { get; private set; }
        public int Indices { get; private set; }
        public Mesh Mesh { get; }

        public LightMesh(string name, Kind kind, int room)
        {
            this.kind = kind;
            corners = kind == Kind.Sheet ? 1 : 3;
            stride = kind == Kind.Line ? 6 : kind == Kind.Packets ? 11 : 4;
            Mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            Mesh.MarkDynamic();
            Room(room);
        }

        void Room(int vertices)
        {
            Array.Resize(ref shape, vertices * corners);
            Array.Resize(ref style, vertices * stride);
            Array.Resize(ref tint, vertices);
            Array.Resize(ref light, vertices);
            Array.Resize(ref birth, vertices);
            Array.Resize(ref index, vertices * 3);
        }

        void Need(int vertices, int indices)
        {
            if (Vertices + vertices > tint.Length) Room(Mathf.Max(2 * tint.Length, Vertices + vertices));
            if (Indices + indices > index.Length) Array.Resize(ref index, Mathf.Max(2 * index.Length, Indices + indices));
        }

        public void Clear()
        {
            Vertices = Indices = n = 0;
            lastBirth = 0;
            shone = -1;
        }

        /// <summary>The next point of a stroke or lane: its width in patches plus pixels, its light, and when it lights up.</summary>
        public void Point(Vector3 p, float width, float px, Color32 color, float brightness, float when = 0)
        {
            at[n] = p;
            wide[n] = width * Side;
            thick[n] = px;
            ink[n] = color;
            power[n] = brightness;
            born[n++] = when;
        }

        void Pair(int i, int count)
        {
            Vector3 prev = at[i > 0 ? i - 1 : i], next = at[i < count - 1 ? i + 1 : i];
            int v = Vertices;
            for (int s = 0; s < 2; s++, v++)
            {
                shape[3 * v] = at[i];
                shape[3 * v + 1] = prev;
                shape[3 * v + 2] = next;
                tint[v] = light[v] = ink[i];
                birth[v] = born[i];
                int k = v * stride;
                style[k] = s == 0 ? -1 : 1;
                style[k + 1] = thick[i];
                style[k + 2] = wide[i];
                style[k + 3] = 0;
                style[k + 4] = power[i];
            }

            lastBirth = Mathf.Max(lastBirth, born[i]);
            Vertices = v;
        }

        void Ladder(int first, int count)
        {
            for (int i = 0; i < count - 1; i++)
            {
                int a = first + 2 * i;
                index[Indices++] = a;
                index[Indices++] = a + 1;
                index[Indices++] = a + 2;
                index[Indices++] = a + 2;
                index[Indices++] = a + 1;
                index[Indices++] = a + 3;
            }
        }

        /// <summary>Ends a stroke: its points become a ribbon that faces the screen.</summary>
        public void Stroke()
        {
            int count = n, first = Vertices;
            n = 0;
            if (count < 2) return;
            Need(2 * count, 6 * count);
            for (int i = 0; i < count; i++)
            {
                Pair(i, count);
                for (int s = 1; s <= 2; s++) style[(Vertices - s) * stride + 5] = 0;
            }

            Ladder(first, count);
        }

        /// <summary>Ends a lane: grains travel along its points, <paramref name="rate"/> a second at <paramref name="speed"/> patches a second.</summary>
        public void Lane(PacketKind what, float rate, float speed, float seed)
        {
            int count = n, first = Vertices;
            n = 0;
            rate = FlowClock.SeamlessRate(rate);
            if (count < 2 || !(rate > 0)) return;
            Need(2 * count, 6 * count);
            float total = 0, along = 0;
            for (int i = 1; i < count; i++) total += Vector3.Distance(at[i - 1], at[i]);
            for (int i = 0; i < count; i++)
            {
                if (i > 0) along += Vector3.Distance(at[i - 1], at[i]);
                Pair(i, count);
                for (int s = 1; s <= 2; s++)
                {
                    int k = (Vertices - s) * stride;
                    style[k + 5] = (float)what;
                    style[k + 6] = 0;
                    style[k + 7] = along * rate / speed;
                    style[k + 8] = (total - along) * rate / speed;
                    style[k + 9] = rate;
                    style[k + 10] = seed;
                }
            }

            Ladder(first, count);
        }

        /// <summary>A corner of a sheet; returns its number for <see cref="Face"/>.</summary>
        public int Corner(Vector3 p, Color32 color, float brightness, float when = 0)
        {
            Need(1, 0);
            int v = Vertices++;
            shape[v] = p;
            tint[v] = light[v] = color;
            birth[v] = when;
            lastBirth = Mathf.Max(lastBirth, when);
            int k = v * stride;
            style[k] = 0;
            style[k + 1] = brightness;
            style[k + 2] = 0.5f;
            style[k + 3] = 0;
            return v;
        }

        public void Face(int a, int b, int c)
        {
            Need(0, 3);
            index[Indices++] = a;
            index[Indices++] = b;
            index[Indices++] = c;
        }

        // ---------------------------------------------------------------- what changes after it is built

        /// <summary>The next point of a stroke that only moves.</summary>
        public void Step(float x, float y, float z) => at[n++] = new Vector3(x, y, z);

        /// <summary>The stroke's points again at their new places, over those from <paramref name="vertex"/> on: only the shape changes.</summary>
        public void Move(ref int vertex)
        {
            int count = n;
            n = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 prev = at[i > 0 ? i - 1 : i], next = at[i < count - 1 ? i + 1 : i];
                int k = 3 * vertex;
                shape[k] = shape[k + 3] = at[i];
                shape[k + 1] = shape[k + 4] = prev;
                shape[k + 2] = shape[k + 5] = next;
                vertex += 2;
            }
        }

        /// <summary>The layers of a figure lie on each other: <paramref name="more"/> of them take the shape of the first, which ends at <paramref name="vertex"/>.</summary>
        public void Again(int first, int more, ref int vertex)
        {
            int layer = vertex - first;
            for (int i = 0; i < more; i++, vertex += layer) Array.Copy(shape, 3 * first, shape, 3 * vertex, 3 * layer);
        }

        /// <summary>Carries a run of stroke vertices sideways, those higher up further: a figure sways on its feet.</summary>
        public void Carry(Vector3[] rest, int vertex, int count, Vector3 by, Vector3 sway, float feet)
        {
            // the two sides of a stroke have the same three points
            for (int k = 3 * vertex, end = 3 * (vertex + count); k < end; k += 6)
            {
                for (int j = k; j < k + 3; j++)
                {
                    Vector3 p = rest[j];
                    float up = p.y - feet;
                    p.x += by.x + sway.x * up;
                    p.y += by.y;
                    p.z += by.z + sway.z * up;
                    shape[j] = p;
                    shape[j + 3] = p;
                }
            }
        }

        /// <summary>Turns, grows and carries a run of vertices about a point: a flower opens and leans, a halo faces the eye.</summary>
        public void Turn(Vector3[] rest, int vertex, int count, Vector3 about, Quaternion turn, float grow, Vector3 by)
        {
            Vector3 x = turn * new Vector3(grow, 0, 0), y = turn * new Vector3(0, grow, 0), z = turn * new Vector3(0, 0, grow);
            by += about;
            bool strokes = corners == 3;
            for (int k = corners * vertex, end = corners * (vertex + count); k < end; k++)
            {
                Vector3 p = rest[k];
                float a = p.x - about.x, b = p.y - about.y, c = p.z - about.z;
                p.x = by.x + x.x * a + y.x * b + z.x * c;
                p.y = by.y + x.y * a + y.y * b + z.y * c;
                p.z = by.z + x.z * a + y.z * b + z.z * c;
                shape[k] = p;
                if (!strokes) continue;
                shape[k + 3] = p;
                if (k % 3 == 2) k += 3;
            }
        }

        public Vector3[] CopyShape()
        {
            Vector3[] copy = new Vector3[Vertices * corners];
            Array.Copy(shape, copy, copy.Length);
            return copy;
        }

        /// <summary>The light of a run of vertices: dimmed, turned toward white, faded in.</summary>
        public void Light(int vertex, int count, float glow, float white, float alpha)
        {
            Color32 was = default, lit = default;
            for (int v = vertex; v < vertex + count; v++)
            {
                Color32 c = tint[v];
                if (v == vertex || c.r != was.r || c.g != was.g || c.b != was.b)
                {
                    was = c;
                    lit = new Color32(Tone(c.r, glow, white), Tone(c.g, glow, white), Tone(c.b, glow, white), 0);
                }

                lit.a = (byte)(c.a * alpha);
                light[v] = lit;
            }
        }

        static byte Tone(byte c, float glow, float white) => (byte)Mathf.Min(255, (c + (255 - c) * white) * glow);

        /// <summary>Something in it has not come to life yet.</summary>
        public bool Growing => shone <= lastBirth + Rise;

        /// <summary>Lights up what has come to life by <paramref name="age"/> seconds after the pick.</summary>
        public void Shine(float age)
        {
            if (!Growing) return;
            shone = age;
            for (int v = 0; v < Vertices; v++)
            {
                float k = Mathf.Clamp01((age - birth[v]) / Rise);
                light[v] = tint[v];
                light[v].a = (byte)(tint[v].a * (k * k * (3 - 2 * k)));
            }

            SendLight();
        }

        /// <summary>Sends everything (after filling).</summary>
        public void Build()
        {
            VertexAttribute t0 = VertexAttribute.TexCoord0;
            VertexAttributeFormat f = VertexAttributeFormat.Float32;
            int size = Mathf.Max(Vertices, 3);
            if (kind == Kind.Sheet)
            {
                Mesh.SetVertexBufferParams(size, new VertexAttributeDescriptor(VertexAttribute.Position, f, 3, 0),
                    new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 2), new VertexAttributeDescriptor(t0, f, 4, 1));
            }
            else if (kind == Kind.Line)
            {
                Mesh.SetVertexBufferParams(size, new VertexAttributeDescriptor(VertexAttribute.Position, f, 3, 0),
                    new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 2), new VertexAttributeDescriptor(t0, f, 3, 0),
                    new VertexAttributeDescriptor(t0 + 1, f, 3, 0), new VertexAttributeDescriptor(t0 + 2, f, 4, 1), new VertexAttributeDescriptor(t0 + 3, f, 2, 1));
            }
            else
            {
                Mesh.SetVertexBufferParams(size, new VertexAttributeDescriptor(VertexAttribute.Position, f, 3, 0),
                    new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 2), new VertexAttributeDescriptor(t0, f, 3, 0),
                    new VertexAttributeDescriptor(t0 + 1, f, 3, 0), new VertexAttributeDescriptor(t0 + 2, f, 4, 1), new VertexAttributeDescriptor(t0 + 3, f, 3, 1),
                    new VertexAttributeDescriptor(t0 + 4, f, 4, 1));
            }

            SendShape();
            Mesh.SetVertexBufferData(style, 0, 0, Vertices * stride, 1, Quiet);
            SendLight();
            SendIndex(index);
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400);
        }

        public void SendShape() => SendShape(0, Vertices);

        public void SendShape(int vertex, int count)
        {
            if (count > 0) Mesh.SetVertexBufferData(shape, vertex * corners, vertex * corners, count * corners, 0, Quiet);
        }

        public void SendLight() => SendLight(0, Vertices);

        public void SendLight(int vertex, int count)
        {
            if (count > 0) Mesh.SetVertexBufferData(light, vertex, vertex, count, 2, Quiet);
        }

        void SendIndex(int[] order)
        {
            Mesh.SetIndexBufferParams(Indices, IndexFormat.UInt32);
            Mesh.SetIndexBufferData(order, 0, 0, Indices, Quiet);
            Mesh.subMeshCount = 1;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, Indices), Quiet);
        }

        int[] sorted;

        /// <summary>Draws runs of triangles in another order: what comes later covers what came before.</summary>
        public void Order(int[] runs, int count, Func<int, (int first, int length)> run)
        {
            if (sorted == null || sorted.Length < Indices) sorted = new int[index.Length];
            int to = 0;
            for (int i = 0; i < count; i++)
            {
                (int first, int length) = run(runs[i]);
                Array.Copy(index, first, sorted, to, length);
                to += length;
            }

            SendIndex(sorted);
        }
    }

    /// <summary>What a figure is: its height in patches, and how much of a woman, a child, an old one.</summary>
    internal struct Build
    {
        public float Height, Woman, Child, Old;
        public bool Dress, Long;

        /// <summary>The figure of one of the people, <paramref name="size"/> patches tall when grown; <paramref name="x"/> and <paramref name="y"/> decide what is left to chance.</summary>
        public static Build Of(FrontierPerson p, float size, int x, int y)
        {
            float chance = FrontierLand.Hash(x, y, 61u);
            float grown = p.Age >= 18 ? 1 : Mathf.Lerp(0.46f, 0.97f, Mathf.Sqrt(p.Age / 18f));
            Build b = new Build { Woman = p.Woman ? 1 : 0, Child = p.Age >= 16 ? 0 : 1 - p.Age / 22f, Old = Mathf.Clamp01((p.Age - 62) / 20f) };
            b.Dress = p.Woman && chance < 0.42f;
            b.Long = p.Woman && FrontierLand.Hash(x, y, 62u) < 0.72f;
            b.Height = size * grown * (p.Woman ? 0.955f : 1) * Mathf.Lerp(1, 0.95f, b.Old) * Mathf.Lerp(0.95f, 1.05f, FrontierLand.Hash(x, y, 63u));
            return b;
        }
    }

    /// <summary>How a figure stands: angles in radians, the rest in shares of its height.</summary>
    internal struct Pose
    {
        public float Lean, Sway, ArmL, ArmR, BendL, BendR, StepL, StepR, LiftL, LiftR, Look;

        /// <summary>Standing at ease, in one of many ways.</summary>
        public static Pose Rest(int x, int y)
        {
            float H(uint k) => FrontierLand.Hash(x, y, 70u + k);
            Pose p = new Pose
            {
                Sway = (H(0) - 0.5f) * 0.05f, ArmL = 0.14f + 0.2f * H(1), ArmR = 0.14f + 0.2f * H(2), BendL = 0.12f + 0.4f * H(3), BendR = 0.12f + 0.4f * H(4),
                StepL = -0.015f * H(5), StepR = 0.02f * H(6), Look = H(7) * 2 - 1
            };
            if (H(8) < 0.13f)
            {
                p.ArmL = 0.62f;    // a hand on the hip
                p.BendL = 1.75f;
            }

            return p;
        }
    }

    /// <summary>
    /// A human figure as strokes with a width profile (legs, trunk, arms, head): all drawn a little wider in light first, then
    /// again in the colour of the body, so only the outline of the whole stays; inside, narrower light that makes it round, and
    /// grains.
    /// </summary>
    internal static class Body
    {
        // the body last posed: points (across, up, radius) in shares of its height
        static readonly Vector3[] p = new Vector3[96];
        static readonly int[] end = new int[8];
        static int strokes, points;

        static void Put(float across, float up, float radius) => p[points++] = new Vector3(across, up, radius);
        static void Done() => end[strokes++] = points;

        /// <summary>Poses a body; <paramref name="fine"/> gives it all its points, else those that count at a small size.</summary>
        static void Take(in Build b, in Pose q, bool fine)
        {
            points = strokes = 0;
            float w = b.Woman, ch = b.Child;
            float head = Mathf.Lerp(0.0635f, 0.088f, ch);
            float shoulder = Mathf.Lerp(Mathf.Lerp(0.118f, 0.103f, w), 0.106f, ch);
            float waist = Mathf.Lerp(Mathf.Lerp(0.084f, 0.068f, w), 0.084f, ch), hip = Mathf.Lerp(Mathf.Lerp(0.086f, 0.094f, w), 0.088f, ch);
            float hipY = Mathf.Lerp(0.5f, 0.44f, ch), chin = 1 - 2 * head, shoulderY = chin - Mathf.Lerp(0.05f, 0.035f, ch);
            float lean = q.Lean + 0.07f * b.Old, sway = q.Sway;
            float Spine(float y)
            {
                float k = Mathf.Max(0, y - hipY) / (1 - hipY);
                return sway * (1 - 1.45f * k) + lean * k * k;
            }

            float hipX = Spine(hipY);
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = s * hip * 0.52f + hipX, x2 = s * 0.052f + (s < 0 ? q.StepL : q.StepR), lift = s < 0 ? q.LiftL : q.LiftR;
                float x1 = Mathf.Lerp(x0, x2, 0.48f) + s * 0.006f, y1 = hipY * 0.52f + lift * 0.3f, y2 = 0.022f + lift;
                float r = Mathf.Lerp(0.047f, 0.05f, ch) * (1 + 0.06f * w);
                Put(x0, hipY + 0.012f, r * 1.1f);
                if (fine) Put(Mathf.Lerp(x0, x1, 0.5f), Mathf.Lerp(hipY, y1, 0.5f), r * 0.98f);
                Put(x1, y1, r * 0.7f);
                if (fine) Put(Mathf.Lerp(x1, x2, 0.32f), Mathf.Lerp(y1, y2, 0.32f), r * 0.74f);
                Put(Mathf.Lerp(x1, x2, 0.8f), Mathf.Lerp(y1, y2, 0.8f), r * 0.46f);
                if (fine) Put(x2, y2 + 0.01f, r * 0.44f);
                Put(x2 + s * 0.016f, y2 - 0.012f, r * 0.42f);
                Put(x2 + s * 0.026f, y2 - 0.018f, r * 0.18f);
                Done();
            }

            if (b.Long)
            {
                // hair behind the head, down to the shoulders
                float x = Spine(1) + q.Look * 0.012f, y = 1 - head;
                Put(x, 1.006f, 0.012f);
                Put(x, y + head * 0.62f, head * 0.8f);
                if (fine) Put(x, y + head * 0.1f, head * 0.96f);
                Put(x, y - head * 0.6f, head * 0.98f);
                if (fine) Put(x, chin - 0.012f, head * 0.92f);
                Put(x, shoulderY + 0.012f, head * 0.7f);
                Put(x, shoulderY - 0.004f, head * 0.35f);
                Done();
            }

            void Trunk(float y, float r) => Put(Spine(y), y, r);
            Trunk(chin + 0.012f, 0.024f);
            if (fine) Trunk(shoulderY + 0.034f, 0.028f);
            Trunk(shoulderY + 0.016f, 0.05f);
            Trunk(shoulderY, shoulder * 0.74f);
            if (fine) Trunk(shoulderY - 0.018f, shoulder * 0.92f);
            Trunk(shoulderY - 0.055f, shoulder * 0.9f);
            if (fine) Trunk(Mathf.Lerp(shoulderY, hipY, 0.42f), Mathf.Lerp(shoulder * 0.84f, waist, 0.62f));
            Trunk(Mathf.Lerp(shoulderY, hipY, 0.64f), waist);
            if (fine) Trunk(Mathf.Lerp(shoulderY, hipY, 0.84f), Mathf.Lerp(waist, hip, 0.72f));
            Trunk(hipY, hip);
            if (b.Dress)
            {
                Trunk(hipY - 0.06f, hip * 1.12f);
                if (fine) Trunk(hipY - 0.15f, hip * 1.24f);
                Trunk(hipY - 0.235f, hip * 1.34f);
                Trunk(hipY - 0.245f, hip * 1.1f);
            }
            else
            {
                Trunk(hipY - 0.03f, hip * 0.92f);
                Trunk(hipY - 0.052f, hip * 0.55f);
            }

            Done();
            for (int s = -1; s <= 1; s += 2)
            {
                float a = s < 0 ? q.ArmL : q.ArmR, c = a - (s < 0 ? q.BendL : q.BendR);
                float r = Mathf.Lerp(0.029f, 0.031f, ch) * (1 - 0.1f * w), l = Mathf.Lerp(1, 0.84f, ch);
                float x0 = Spine(shoulderY) + s * (shoulder * 0.92f - r * 0.8f), y0 = shoulderY - 0.022f;
                float x1 = x0 + s * Mathf.Sin(a) * 0.172f * l, y1 = y0 - Mathf.Cos(a) * 0.172f * l;
                float dx = s * Mathf.Sin(c), dy = -Mathf.Cos(c);
                float x2 = x1 + dx * 0.15f * l, y2 = y1 + dy * 0.15f * l;
                if (fine) Put(x0 - s * 0.004f, y0 + 0.022f, r * 0.55f);
                Put(x0, y0 + 0.006f, r * 1.06f);
                if (fine) Put(Mathf.Lerp(x0, x1, 0.45f), Mathf.Lerp(y0, y1, 0.45f), r * 0.98f);
                Put(x1, y1, r * 0.76f);
                if (fine) Put(Mathf.Lerp(x1, x2, 0.35f), Mathf.Lerp(y1, y2, 0.35f), r * 0.78f);
                Put(x2, y2, r * 0.52f);
                if (fine) Put(x2 + dx * 0.028f, y2 + dy * 0.028f, r * 0.64f);
                Put(x2 + dx * 0.05f, y2 + dy * 0.05f, r * 0.26f);
                Done();
            }

            float hx = Spine(1) + q.Look * 0.012f, hy = 1 - head;
            for (int k = 0, m = fine ? 8 : 6; k < m; k++)
            {
                float t = -Mathf.Cos(Mathf.PI * k / (m - 1));
                Put(hx, hy + head * t, Mathf.Max(0.001f, head * 0.8f * Mathf.Sqrt(Mathf.Max(0, 1 - t * t)) * (t > 0 ? 1 : 1 + 0.14f * t)));
            }

            Done();
        }

        /// <summary>How a figure is lit: its outline and how wide that is in pixels, its body, the light along the middle of each limb in so many layers, its grains.</summary>
        internal struct Look
        {
            public Color32 Line, Fill, Core, Grain;
            public float Power, Dark, Heart, Px, GrainPx;
            public int Cores, Grains;
            public bool Fine;
        }

        // chances for the grains, the same for everybody from another start
        static readonly Vector4[] dice = new Vector4[512];

        static Body()
        {
            for (int i = 0; i < dice.Length; i++) dice[i] = new Vector4(FrontierLand.Hash(i, 3, 80u), FrontierLand.Hash(i, 3, 81u), FrontierLand.Hash(i, 3, 82u), FrontierLand.Hash(i, 3, 83u));
        }

        /// <summary>Draws a figure on its feet, its sides along <paramref name="right"/>.</summary>
        public static void Draw(LightMesh m, in Build b, in Pose q, in Look look, Vector3 feet, Vector3 right, uint seed)
        {
            Take(b, q, look.Fine);
            float h = b.Height, rx = right.x * h, rz = right.z * h;
            for (int pass = -1; pass <= look.Cores; pass++)
            {
                float px = pass < 0 ? 2 * look.Px : 0, wide = 2 * h * (pass < 1 ? 1 : 1 - pass / (look.Cores + 1f));
                Color32 ink = pass < 0 ? look.Line : pass == 0 ? look.Fill : look.Core;
                float light = pass < 0 ? look.Power : pass == 0 ? look.Dark : look.Heart;
                for (int s = 0, i = 0; s < strokes; s++)
                {
                    for (; i < end[s]; i++)
                    {
                        Vector3 at = p[i];
                        // brightest at the heart, faint toward the ground
                        m.Point(new Vector3(feet.x + rx * at.x, feet.y + h * at.y, feet.z + rz * at.x), wide * at.z, px, ink, pass < 0 ? light : light * (1.25f - 0.9f * Mathf.Abs(at.y - 0.72f)));
                    }

                    m.Stroke();
                }
            }

            for (int g = 0; g < look.Grains; g++)
            {
                Vector2 at = Speck(seed, g, out float bright);
                Color32 light = look.Grain;
                light.a = (byte)(light.a * bright);
                for (int k = 0; k < 2; k++, at.x += Dot) m.Point(new Vector3(feet.x + rx * at.x, feet.y + h * at.y, feet.z + rz * at.x), 0, look.GrainPx, light, look.Power * 0.8f);
                m.Stroke();
            }
        }

        const float Dot = 0.006f;

        /// <summary>Where one of the grains lies on the body as it is posed, more on the trunk than on a limb.</summary>
        static Vector2 Speck(uint seed, int g, out float bright)
        {
            Vector4 d = dice[(int)((seed * 37 + g) & 511)];
            int s = d.x < 0.42f ? strokes - 4 : Mathf.Min((int)((d.x - 0.42f) / 0.58f * strokes), strokes - 1);
            int from = s == 0 ? 0 : end[s - 1], length = end[s] - from;
            float along = d.y * (length - 1.001f);
            int i = from + (int)along;
            along -= (int)along;
            Vector3 a = p[i], b = p[i + 1];
            bright = 0.25f + 0.75f * d.w;
            return new Vector2(a.x + (b.x - a.x) * along + (d.z * 2 - 1) * (a.z + (b.z - a.z) * along) * 0.84f, a.y + (b.y - a.y) * along);
        }

        /// <summary>
        /// The same figure in another pose or place, over its own vertices from <paramref name="vertex"/> on, leaning
        /// <paramref name="back"/> for each patch of its height.
        /// </summary>
        public static void Move(LightMesh m, in Build b, in Pose q, in Look look, Vector3 feet, Vector3 right, Vector3 back, uint seed, ref int vertex)
        {
            Take(b, q, look.Fine);
            float h = b.Height, rx = right.x * h, rz = right.z * h, bx = back.x * h, bz = back.z * h;
            int first = vertex;
            for (int s = 0, i = 0; s < strokes; s++)
            {
                for (; i < end[s]; i++)
                {
                    Vector3 at = p[i];
                    m.Step(feet.x + rx * at.x + bx * at.y, feet.y + h * at.y, feet.z + rz * at.x + bz * at.y);
                }

                m.Move(ref vertex);
            }

            m.Again(first, look.Cores + 1, ref vertex);
            for (int g = 0; g < look.Grains; g++)
            {
                Vector2 at = Speck(seed, g, out _);
                for (int k = 0; k < 2; k++, at.x += Dot) m.Step(feet.x + rx * at.x + bx * at.y, feet.y + h * at.y, feet.z + rz * at.x + bz * at.y);
                m.Move(ref vertex);
            }
        }
    }

    /// <summary>
    /// What is taken on the screen of the composed view, in cells: nobody stands where they would hide a river, a flower or a word,
    /// or somebody closer. Points are pixels from the top left; the cells reach a little beyond the screen.
    /// </summary>
    internal sealed class Crowding
    {
        public const byte Scene = 1, People = 2;
        const int Across = 256, Down = 144;

        readonly byte[] cells = new byte[Across * Down];
        float size = 1, left, top;

        public void Clear()
        {
            Array.Clear(cells, 0, cells.Length);
            size = Screen.height / 120f;
            left = 0.5f * (Screen.width - Across * size);
            top = 0.5f * (Screen.height - Down * size);
        }

        int Column(float x) => Mathf.Clamp((int)((x - left) / size), 0, Across - 1);
        int Row(float y) => Mathf.Clamp((int)((y - top) / size), 0, Down - 1);

        public void Box(Vector2 from, Vector2 to, byte what)
        {
            for (int j = Row(from.y), last = Row(to.y); j <= last; j++)
            {
                for (int i = Column(from.x), end = Column(to.x); i <= end; i++) cells[j * Across + i] |= what;
            }
        }

        public void Disc(Vector2 at, float across, float down)
        {
            for (int j = Row(at.y - down), last = Row(at.y + down); j <= last; j++)
            {
                for (int i = Column(at.x - across), end = Column(at.x + across); i <= end; i++)
                {
                    float x = (left + (i + 0.5f) * size - at.x) / across, y = (top + (j + 0.5f) * size - at.y) / down;
                    if (x * x + y * y <= 1.2f) cells[j * Across + i] |= Scene;
                }
            }
        }

        public bool Free(Vector2 from, Vector2 to, int what)
        {
            for (int j = Row(from.y), last = Row(to.y); j <= last; j++)
            {
                for (int i = Column(from.x), end = Column(to.x); i <= end; i++)
                {
                    if ((cells[j * Across + i] & what) != 0) return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// The people round one person: rings of 5, 15, 50 and 150 (Dunbar), their real neighbours, nearest first and with more room
    /// the closer they are, all in the person's light. The five are kin and share one outline on the ground. Help goes over to the
    /// fifteen, one at a time, and comes back or does not (tit for tat, played as it runs). Now and then everybody looks up at the
    /// same star.
    /// </summary>
    internal sealed class FrontierTribe
    {
        const int Kin = 5, Friends = 15, Band = 50, All = 150;

        /// <summary>Points of a round light, and of help on its way.</summary>
        const int Round = 5, Comet = 8;

        /// <summary>
        /// The person has a mesh of their own, which changes on every other frame, that of the others on every fourth: a mesh that
        /// changes again while the last change is still on its way to the graphics card is copied whole first, and theirs takes two
        /// milliseconds. Each time the fifteen move, and one part in so many of the crowd.
        /// </summary>
        const int Turns = 4, Parts = 4;

        /// <summary>Seconds help is on its way, from one gift to the next, and from one look at the star to the next.</summary>
        const float Flight = 1.2f, Between = 1.3f, GazeEvery = 26, GazeFirst = 9f, GazeFor = 5.5f;

        /// <summary>Where the kin stand round the person's feet, in patches to the right and up on the screen: clear of the rivers and the words.</summary>
        static readonly Vector2[] Beside = { new Vector2(2.9f, 2.3f), new Vector2(-2.6f, 2.0f), new Vector2(-5.0f, 1.3f), new Vector2(-4.3f, -3.7f), new Vector2(4.1f, -3.4f) };

        struct Member
        {
            public FrontierPerson Who;
            public Vector3 Feet;
            public Build Build;
            public Pose Pose;
            public Body.Look Look;
            public uint Seed;
            public int Ring, Vertex, Vertices, Layer, Index, Indices;   // the vertices of all of it, and of one layer of it
            public float When, Deep, Phase, Glow, White, Lit;           // Lit is below zero till their light has been sent
        }

        enum Answer { Kin, Generous, Strict, Taking }

        /// <summary>One of the fifteen as a small automaton: what they do with help, and how the two of them stand.</summary>
        struct Partner
        {
            public Answer Kind;
            public int Stage;           // 0 nothing on its way, 1 help goes over, 2 it is there, 3 help comes back
            public float Clock, Trust, Shown, Give, Return, Struck;
            public bool Answered;
            public int Turn, Way, Light, Bead;
            public float WayLit, LightLit;
        }

        readonly FrontierLand land;
        readonly PersonGround ground;
        readonly PersonView view;
        readonly PersonFacts facts;
        readonly LightMesh floor, self, figures, bonds, sparks, glow;
        readonly Member[] members = new Member[All];
        readonly Partner[] partners = new Partner[Friends + 1];
        readonly int[] order = new int[All];
        readonly float[] around = new float[All];
        readonly Func<int, (int, int)> run;
        readonly IComparer<int> deeper;
        readonly List<(float far, int x, int y)> near = new List<(float, int, int)>(400);
        List<Rect> words;
        Vector3[] rest;
        int count, frame, next, sight, starAt;
        float faced = float.NaN, pause, fold;
        bool whole;
        FrontierPerson who, born;
        Vector2 right, forward;
        Vector3 across, star;

        public FrontierTribe(FrontierLand land, PersonFacts facts, PersonGround ground, PersonView view, LightMesh floor, LightMesh self, LightMesh figures, LightMesh bonds, LightMesh sparks, LightMesh glow)
        {
            this.land = land;
            this.facts = facts;
            this.ground = ground;
            this.view = view;
            this.floor = floor;
            this.self = self;
            this.figures = figures;
            this.bonds = bonds;
            this.sparks = sparks;
            this.glow = glow;
            run = i => (members[i].Index, members[i].Indices);
            deeper = Comparer<int>.Create((a, b) => members[b].Deep.CompareTo(members[a].Deep));
        }

        static readonly Color Half = new Color(0.5f, 0.5f, 0.5f, 1);

        /// <summary>A colour of the law for light that is mixed in linear space, turned toward white.</summary>
        internal static Color Lit(Color c, float white = 0) => Color.Lerp(c.linear, Color.white, white);

        /// <summary>A tier's colour the same way: about as bright as the other two, and no channel above one.</summary>
        internal static Color Wears(Tier t, float white = 0) => Color.Lerp(Held(FrontierTiers.Light(t)), Color.white, white);

        // what the shaders take as light, a little less of it
        static Color Held(Color light) => new Color(0.8f * light.r, 0.8f * light.g, 0.8f * light.b);

        /// <summary>What counts as a spike of wealth, in dollars.</summary>
        internal const double Million = 1e6;

        /// <summary>
        /// A person's own colour, the one their light has in the crowd (FrPeople.shader): gold from a million dollars on, below it that of
        /// the work they live from. The viewer is white: it is they who look.
        /// </summary>
        internal static Color Wears(FrontierPerson p) => !float.IsNaN(p.Keeps) ? Lit(FrontierLaw.Attention) : p.Wealth >= Million ? Held(FrontierLaw.Capital) : Wears(p.Tier);

        // the light of each ring in the colour of each of them, fading outward; drawn at half so that it can double
        static Body.Look LookOf(int ring, Color own)
        {
            Color32 Ink(float white, float alpha = 1)
            {
                Color c = Color.Lerp(own, Color.white, 0.55f * white) * Half;
                c.a = alpha;
                return c;
            }

            switch (ring)
            {
                case 0:
                    return new Body.Look { Line = Ink(0.85f), Fill = Ink(0.3f), Core = Ink(0.72f, 0.36f), Grain = Ink(0.9f, 0.7f), Power = 2.9f, Dark = 1.5f, Heart = 2.7f, Px = 1.4f, GrainPx = 1.3f, Cores = 3, Grains = 150, Fine = true };
                case 1:
                    return new Body.Look { Line = Ink(0.32f), Fill = Ink(0.06f), Core = Ink(0.3f, 0.32f), Grain = Ink(0.5f, 0.6f), Power = 2.2f, Dark = 0.8f, Heart = 1.5f, Px = 1.1f, GrainPx = 1.2f, Cores = 2, Grains = 44, Fine = true };
                case 2:
                    return new Body.Look { Line = Ink(0.2f), Fill = Ink(0.04f), Core = Ink(0.22f, 0.32f), Grain = Ink(0.4f, 0.55f), Power = 1.8f, Dark = 0.62f, Heart = 1.15f, Px = 0.95f, GrainPx = 1.1f, Cores = 2, Grains = 24, Fine = true };
                case 3:
                    return new Body.Look { Line = Ink(0.12f), Fill = Ink(0.02f), Core = Ink(0.14f, 0.4f), Grain = Ink(0.3f, 0.5f), Power = 1.35f, Dark = 0.42f, Heart = 0.75f, Px = 0.8f, GrainPx = 1, Cores = 1, Grains = 8 };
                default:
                    return new Body.Look { Line = Ink(0.08f), Fill = Ink(0.02f), Core = Ink(0.1f, 0.4f), Power = 0.85f, Dark = 0.26f, Heart = 0.42f, Px = 0.7f, Cores = 1 };
            }
        }

        // ---------------------------------------------------------------- building

        /// <summary>
        /// Gathers a person's people and draws them; they look as they did as <paramref name="born"/>, in another year.
        /// <paramref name="room"/> is what the rivers, the flowers and the words take on the screen, <paramref name="words"/> are those
        /// no line may run through, <paramref name="star"/> is what everybody looks up at. Nearer to the eye than <paramref name="fold"/>
        /// patches nobody can be: the shader folds up strokes that near.
        /// </summary>
        public void Build(FrontierPerson person, FrontierPerson born, Crowding room, List<Rect> words, Vector3 star, float fold, bool fresh, Func<bool> here)
        {
            who = person;
            this.born = born;
            this.words = words;
            this.fold = fold;
            right = view.Right;
            forward = view.Forward;
            across = view.Across;
            this.star = star;
            Gather();
            Settle(room);
            self.Clear();
            figures.Clear();
            for (int i = 0; i < count; i++)
            {
                ref Member m = ref members[i];
                LightMesh mesh = i == 0 ? self : figures;
                m.Vertex = mesh.Vertices;
                m.Index = mesh.Indices;
                Body.Draw(mesh, m.Build, m.Pose, m.Look, m.Feet, across, m.Seed);
                m.Vertices = mesh.Vertices - m.Vertex;
                m.Layer = (m.Vertices - 4 * m.Look.Grains) / (m.Look.Cores + 2);
                m.Indices = mesh.Indices - m.Index;
            }

            self.Build();
            figures.Build();
            rest = figures.CopyShape();
            faced = float.NaN;
            whole = true;
            Shadows();
            Outline();
            Bonds();
            Sparks();
            if (fresh) Begin();
            Offer(here);
        }

        /// <summary>The nearest of their neighbours, the person first.</summary>
        void Gather()
        {
            near.Clear();
            Vector2 me = FrontierPerson.Place(land, who.Tile, who.X, who.Y);
            for (int y = -9; y <= 9; y++)
            {
                for (int x = -9; x <= 9; x++)
                {
                    Vector2 m = FrontierPerson.Place(land, who.Tile, who.X + x, who.Y + y);
                    if (land.Rank(who.Tile, m, false).y < 0) continue;
                    near.Add((x == 0 && y == 0 ? -1 : (m - me).sqrMagnitude, who.X + x, who.Y + y));
                }
            }

            near.Sort();
            count = Mathf.Min(SystemInfo.deviceType == DeviceType.Handheld ? Band : All, near.Count);
            for (int i = 0; i < count; i++)
            {
                FrontierPerson p = i == 0 ? who : FrontierPerson.At(land, who.Tile, near[i].x, near[i].y), looks = i == 0 ? born : p;
                int ring = i == 0 ? 0 : i <= Kin ? 1 : i <= Friends ? 2 : i <= Band ? 3 : 4;
                Vector2 off = (FrontierPerson.Place(land, who.Tile, near[i].x, near[i].y) - me) / land.Side(who.Tile);
                members[i] = new Member
                {
                    Who = p, Ring = ring, Feet = new Vector3(off.x, 0, off.y), Pose = Pose.Rest(looks.X, looks.Y), Look = LookOf(ring, Wears(p)), Seed = (uint)(p.X * 31 + p.Y), Lit = -1,
                    Build = Frontier.Build.Of(p, ring == 0 ? FrontierPersonLayer.Tall : ring == 1 ? 2.35f : ring == 2 ? 1.9f : ring == 3 ? 1.45f : 1.12f, looks.X, looks.Y),
                    When = ring == 0 ? 0 : 1.1f + 0.5f * ring + 0.4f * FrontierLand.Hash(p.X, p.Y, 64u), Phase = 6.2832f * FrontierLand.Hash(p.X, p.Y, 65u)
                };
            }
        }

        /// <summary>Puts members from..to in order round the person; returns how many there are.</summary>
        int InOrder(int from, int to)
        {
            int n = Mathf.Min(to, count - 1) - from + 1;
            for (int i = 0; i < n; i++)
            {
                order[i] = from + i;
                around[i] = Mathf.Atan2(Vector2.Dot(new Vector2(members[from + i].Feet.x, members[from + i].Feet.z), forward),
                    Vector2.Dot(new Vector2(members[from + i].Feet.x, members[from + i].Feet.z), right));
            }

            if (n > 1) Array.Sort(around, order, 0, n);
            return n;
        }

        /// <summary>
        /// Finds everybody a place on the screen of the composed view, the closest first: the kin beside the person, the others in small
        /// groups in wider and wider rings, each group on the side where its members live.
        /// </summary>
        void Settle(Crowding room)
        {
            members[0].Feet = ground.On(Vector2.zero, 0.05f);
            float one = view.Pixels(members[0].Feet);
            Vector2 me = view.Me, wide = new Vector2(0.34f * members[0].Build.Height * one, 0);
            room.Box(me - wide - new Vector2(0, 0.98f * members[0].Build.Height * one), me + wide + new Vector2(0, 0.4f * one), Crowding.People);

            int n = InOrder(1, Kin), shift = 0;
            float best = float.PositiveInfinity;
            for (int k = 0; k < Beside.Length; k++)
            {
                float turn = 0;
                for (int i = 0; i < n; i++)
                {
                    Vector2 b = Beside[(i + k) % Beside.Length];
                    turn += Mathf.Abs(Mathf.DeltaAngle(around[i] * Mathf.Rad2Deg, Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg));
                }

                if (turn >= best) continue;
                best = turn;
                shift = k;
            }

            for (int i = 0; i < n; i++)
            {
                Vector2 b = Beside[(i + shift) % Beside.Length];
                Put(room, order[i], me + new Vector2(b.x, -b.y) * one, one, 9);
            }

            Flock(room, Kin + 1, Friends, 4, 7.6f, one, 14);
            Flock(room, Friends + 1, Band, 10, 11.6f, one, 20);
            Flock(room, Band + 1, All - 1, 26, 16.5f, one, 27);
        }

        /// <summary>People stand in small groups, each group on the side its members live on, <paramref name="far"/> patches out on the screen.</summary>
        void Flock(Crowding room, int from, int to, int groups, float far, float one, float most)
        {
            int n = InOrder(from, to);
            for (int g = 0; g < groups; g++)
            {
                int a = n * g / groups, b = n * (g + 1) / groups;
                if (a >= b) continue;
                float turn = 0, r = far * one * Mathf.Lerp(0.88f, 1.12f, FrontierLand.Hash(g + from, who.X, 67u));
                for (int i = a; i < b; i++) turn += around[i] / (b - a);
                Vector2 middle = view.Me + new Vector2(Mathf.Cos(turn) * r, -0.6f * Mathf.Sin(turn) * r);
                for (int i = a; i < b; i++) Put(room, order[i], middle, one, most);
            }
        }

        /// <summary>Stands somebody on the free ground nearest to a point of the screen, no further than <paramref name="most"/> patches from the person.</summary>
        void Put(Crowding room, int i, Vector2 near, float one, float most)
        {
            ref Member m = ref members[i];
            float tall = m.Build.Height, kept = m.Ring < 3 ? 1 : 0.62f;
            for (int k = 0; k < 240; k++)
            {
                float a = 2.4f * k + m.Phase, r = 0.34f * tall * one * Mathf.Sqrt(k + 0.3f);
                Vector2 at = near + new Vector2(Mathf.Cos(a), 0.62f * Mathf.Sin(a)) * r;
                if (!room.Free(at, at, Crowding.Scene | Crowding.People) || !view.Under(at, out Vector2 spot) || spot.sqrMagnitude > most * most) continue;
                Vector3 feet = ground.On(spot, 0.05f);
                if (view.Deep(feet) < FrontierPersonLayer.Clear * fold) continue;
                float px = view.Pixels(feet) * tall;
                Vector2 foot = view.OnScreen(feet), head = view.OnScreen(feet + Vector3.up * tall), half = new Vector2(0.16f * px, 0);
                if (!room.Free(head - half, foot + half, Crowding.Scene | Crowding.People)) continue;
                room.Box(Vector2.Lerp(foot, head, kept) - half, foot + half, Crowding.People);
                m.Feet = feet;
                return;
            }

            // no room anywhere: not shown
            m.Build.Height = 0.001f;
            m.Feet = ground.On(Vector2.zero, -1);
        }

        /// <summary>Whoever stands here can be picked where they stand.</summary>
        void Offer(Func<bool> here)
        {
            FrontierPicks.Clear(this);
            for (int i = 1; i < count; i++)
            {
                ref Member m = ref members[i];
                if (m.Build.Height < 0.1f) continue;
                Pick p = ground.Spot(m.Feet + Vector3.up * (0.5f * m.Build.Height), view.Eye);
                p.Kind = "person";
                p.Name = m.Who.Who;
                p.Zone = who.Zone;
                p.Data = m.Who;
                FrontierPicks.Add(this, p, m.Ring == 1 ? 36 : m.Ring == 2 ? 28 : 20, 0, 0.005f, here);
            }
        }

        /// <summary>The person is the light they all stand in: everybody throws a soft shadow away from them.</summary>
        void Shadows()
        {
            Color night = new Color(0, 0.0008f, 0.003f);
            for (int i = 1; i < count; i++)
            {
                if (members[i].Build.Height < 0.1f) continue;
                Vector2 at = new Vector2(members[i].Feet.x, members[i].Feet.z);
                float far = at.magnitude, tall = members[i].Build.Height, length = Mathf.Min(1.5f, tall * far / (6 - tall)), deep = 0.55f / (1 + far * far / 90);
                Vector2 d = at / far, side = new Vector2(-d.y, d.x);
                for (int k = 0; k < Fall.Length; k++)
                {
                    float half = tall * Mathf.Lerp(0.14f, 0.3f, Fall[k]);
                    for (int j = -1; j <= 1; j++)
                    {
                        night.a = j == 0 ? deep * Night[k] : 0;
                        floor.Corner(ground.On(at + d * (length * Fall[k]) + side * (half * j), 0.03f), night, 1, members[i].When);
                        if (k == 0 || j < 0) continue;
                        int v = floor.Vertices - 1, w = v - 3;
                        floor.Face(w - 1, v - 1, w);
                        floor.Face(w, v - 1, v);
                    }
                }
            }
        }

        // along a shadow: where, and how dark
        static readonly float[] Fall = { -0.1f, 0, 0.3f, 0.65f, 1 }, Night = { 0, 1, 0.75f, 0.35f, 0 };

        /// <summary>Shared genes: one soft outline on the ground round the person and the five, as they are seen.</summary>
        void Outline()
        {
            int kin = Mathf.Min(count, Kin + 1);
            float one = view.Pixels(members[0].Feet), soft = 1.2f * one;
            Vector2 middle = Vector2.zero;
            for (int i = 0; i < kin; i++) middle += (seen[i] = view.OnScreen(members[i].Feet)) / kin;
            const int n = 88;
            Color ink = Lit(FrontierLaw.People, 0.12f);
            for (int k = 0; k <= n; k++)
            {
                float a = 2 * Mathf.PI * k / n, sum = 0;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), out1 = new Vector2(d.x, 0.6f * d.y) * one;
                // a soft maximum: the hull of the six with its corners rounded away
                for (int i = 0; i < kin; i++) sum += Mathf.Exp(Vector2.Dot(seen[i] - middle, d) / soft);
                Vector2 line = middle + d * (soft * Mathf.Log(sum)) + out1 * 0.5f;
                float clear = Clear(line, one);
                for (int j = 0; j < Rim.Length; j++)
                {
                    bool found = view.Under(line + out1 * Rim[j], out Vector2 at);
                    // where the land drops out of sight the line breaks off
                    ink.a = !found || k > 0 && (at - along[j]).sqrMagnitude > 16 ? 0 : RimLight[j] * clear;
                    if (found) along[j] = at;
                    glow.Corner(ground.On(along[j], 0.11f), ink, 0.5f, 2f + 0.6f * k / n);
                    if (k == 0 || j == 0) continue;
                    int v = glow.Vertices - 1, w = v - Rim.Length;
                    glow.Face(w - 1, v - 1, w);
                    glow.Face(w, v - 1, v);
                }
            }
        }

        /// <summary>0 where a point of the screen lies in one of the words, 1 a patch away from them.</summary>
        float Clear(Vector2 px, float one)
        {
            float least = one;
            foreach (Rect w in words) least = Mathf.Min(least, Vector2.Max(Vector2.zero, Vector2.Max(w.min - px, px - w.max)).magnitude);
            return least / one;
        }

        readonly Vector2[] seen = new Vector2[Kin + 1], along = new Vector2[6];

        static readonly float[] Rim = { -1.1f, -0.4f, -0.05f, 0, 0.05f, 0.4f }, RimLight = { 0, 0.06f, 0.17f, 0.85f, 0.15f, 0 };

        /// <summary>The ground under each of the fifteen, lit as far as the two trust each other, and a fine line to it that shows as help goes over.</summary>
        void Bonds()
        {
            bonds.Clear();
            Color ink = Lit(FrontierLaw.People, 0.14f);
            for (int i = 1; i <= Mathf.Min(count - 1, Friends); i++)
            {
                Vector2 to = new Vector2(members[i].Feet.x, members[i].Feet.z), me = view.Me, there = view.OnScreen(members[i].Feet), d = (there - me).normalized, side = new Vector2(-d.y, d.x);
                float one = view.Pixels(members[0].Feet), other = view.Pixels(members[i].Feet), round = 0.5f * members[i].Build.Height;
                partners[i].Way = bonds.Vertices;
                partners[i].WayLit = partners[i].LightLit = -1;
                // straight and even as it is seen, whatever the ground does under it
                Vector2 from = me + new Vector2(d.x, 0.5f * d.y) * (0.9f * one), end = there - new Vector2(d.x, 0.5f * d.y) * (0.3f * round * other);
                for (int k = 0; k < Way.Length; k++)
                {
                    Vector2 line = Vector2.Lerp(from, end, Way[k]);
                    float gleam = Gleam[k] * Mathf.Lerp(0.25f, 1, Clear(line, 0.5f * one));
                    for (int j = -1; j <= 1; j++)
                    {
                        bool found = view.Under(line + side * (0.1f * j * Mathf.Lerp(one, other, Way[k])), out Vector2 at) && at.sqrMagnitude < 400;
                        ink.a = j == 0 && found ? gleam : 0;
                        bonds.Corner(found ? ground.On(at, 0.12f) : members[i].Feet, ink, 0.9f);
                        if (k > 0 && j >= 0) Join(bonds, 3);
                    }
                }

                partners[i].Light = bonds.Vertices;
                for (int k = 0; k <= Rings; k++)
                {
                    float t = k / (float)Rings;
                    ink.a = (1 - t * t) * (1 - t * t);
                    for (int j = 0; j <= Spokes; j++)
                    {
                        float a = 2 * Mathf.PI * j / Spokes;
                        bonds.Corner(ground.On(view.Beside(to, new Vector2(Mathf.Cos(a), 0.5f * Mathf.Sin(a)) * (round * t)), 0.13f), ink, 0.42f);
                        if (k > 0 && j > 0) Join(bonds, Spokes + 1);
                    }
                }
            }

            bonds.Build();
        }

        static void Join(LightMesh m, int row)
        {
            int v = m.Vertices - 1, w = v - row;
            m.Face(w - 1, v - 1, w);
            m.Face(w, v - 1, v);
        }

        const int Rings = 4, Spokes = 18, Pool = (Rings + 1) * (Spokes + 1);

        // along the line: where, how bright
        static readonly float[] Way = { 0, 0.12f, 0.24f, 0.36f, 0.48f, 0.6f, 0.72f, 0.86f, 1 }, Gleam = { 0, 0.7f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.7f, 0.2f };

        // ---------------------------------------------------------------- help, and the star

        /// <summary>A round light: a stroke as long as it is wide.</summary>
        void Light(Vector3 at, float r, float px, Color32 ink, float power)
        {
            for (int k = 0; k < Round; k++)
            {
                float x = k * 0.5f - 1, w = k == 0 || k == 4 ? 0.12f : k == 2 ? 1 : 0.86f;
                sparks.Point(at + across * (r * x), 2 * r * w, px * w, ink, power);
            }
        }

        /// <summary>Everything small that changes from frame to frame: help on its way, the look at the star.</summary>
        void Sparks()
        {
            sparks.Clear();
            Color sky = FrontierLaw.Attention;
            int last = Mathf.Min(count - 1, Friends);

            for (int i = 1; i <= last; i++)
            {
                int vertex = partners[i].Bead = sparks.Vertices;
                Bead(members[i].Feet, 0.5f, 1, false, ref vertex);
            }

            sight = sparks.Vertices;
            Vector3 from = members[0].Feet + Vector3.up * (1.02f * members[0].Build.Height);
            for (int k = 0; k <= 12; k++)
            {
                float t = k / 12f;
                sparks.Point(Vector3.Lerp(from, star, t), 0, 1.1f, new Color(sky.r, sky.g, sky.b, Mathf.Lerp(0.25f, 0.8f, t)), 1);
            }

            sparks.Stroke();
            starAt = sparks.Vertices;
            Light(star, 0.1f, 1.5f, sky, 3);
            sparks.Stroke();
            for (int k = 0; k < 2; k++)
            {
                Vector3 d = (k == 0 ? across : Vector3.up) * 1.3f;
                for (int j = -1; j <= 1; j++) sparks.Point(star + d * j, 0, 1.1f, new Color(sky.r, sky.g, sky.b, j == 0 ? 0.9f : 0), 1.4f);
                sparks.Stroke();
            }

            sparks.Build();
        }

        // the trail behind it: how far, how wide
        static readonly float[] Behind = { 0, 0.12f, 0.3f, 0.55f, 0.85f, 1.2f, 1.6f, 2.1f }, Thick = { 1f, 0.8f, 0.55f, 0.36f, 0.22f, 0.12f, 0.05f, 0f };

        /// <summary>Help on its way, <paramref name="at"/> of an arc from chest to chest: a small round light, a trail behind it.</summary>
        void Bead(Vector3 to, float at, int way, bool move, ref int vertex)
        {
            Vector3 a = members[0].Feet + Vector3.up * (0.62f * members[0].Build.Height), b = to + Vector3.up * 1.2f;
            float far = (b - a).magnitude + 1.5f;
            Vector3 Arc(float t) => Vector3.Lerp(a, b, t) + Vector3.up * (1.1f * 4 * t * (1 - t));
            Color ink = Lit(FrontierLaw.People, 0.35f);
            for (int k = 0; k < Comet; k++)
            {
                ink.a = 0.6f * Thick[k];
                sparks.Point(Arc(Mathf.Clamp01(at - way * Behind[k] / far)), 0.09f * Thick[k], 1f, ink, 1.1f);
            }

            End(ref vertex);
            Light(Arc(at), 0.10f, 0.5f, Lit(FrontierLaw.People, 0.7f), 3.4f);
            End(ref vertex);

            void End(ref int v)
            {
                if (move) sparks.Move(ref v);
                else sparks.Stroke();
            }
        }

        const int BeadVertices = 2 * (Comet + Round);

        /// <summary>Everybody starts out unknown but the kin; who they are is drawn in the shares measured among strangers.</summary>
        void Begin()
        {
            next = 0;
            pause = 0;
            for (int i = 1; i <= Friends; i++)
            {
                float q = FrontierLand.Hash(who.X * 7 + i, who.Y, 90u);
                partners[i].Kind = i <= Kin ? Answer.Kin : q < facts.answers.generous ? Answer.Generous : q < facts.answers.generous + facts.answers.strict ? Answer.Strict : Answer.Taking;
                partners[i].Trust = i <= Kin ? 1 : 0.45f;
                partners[i].Shown = 0;
                partners[i].Stage = partners[i].Turn = 0;
                partners[i].Answered = true;
                partners[i].Clock = partners[i].Give = partners[i].Return = partners[i].Struck = 0;
            }
        }

        float Chance(int i) => FrontierLand.Hash(who.X + 131 * i, who.Y + partners[i].Turn++, 91u);

        /// <summary>One gift at a time, round the fifteen: to whoever gave back last time, and now and then to one who did not.</summary>
        void Give(float dt, int fifteen)
        {
            pause -= dt;
            if (pause > 0) return;
            pause = 0.3f;
            for (int tries = 0; tries < fifteen; tries++)
            {
                int i = 1 + next++ % fifteen;
                ref Partner p = ref partners[i];
                if (p.Stage != 0 || p.Clock > 0) continue;
                if (!p.Answered && Chance(i) >= facts.answers.forgive)
                {
                    p.Clock = 9;
                    p.Trust = Mathf.Max(0, p.Trust - 0.15f);
                    continue;
                }

                p.Stage = 1;
                p.Clock = Flight;
                pause = Between;
                return;
            }
        }

        /// <summary>One of the fifteen, one frame: give back what you got, or keep it, and see what comes next.</summary>
        void Play(int i, float dt)
        {
            ref Partner p = ref partners[i];
            p.Clock -= dt;
            p.Struck = Mathf.MoveTowards(p.Struck, 0, 1.5f * dt);
            p.Give = Mathf.MoveTowards(p.Give, p.Stage == 1 && p.Clock > 0.5f * Flight ? 1 : 0, 2.4f * dt);
            p.Return = Mathf.MoveTowards(p.Return, p.Stage == 3 && p.Clock > 0.45f * Flight || p.Stage == 1 && p.Clock < 0.3f ? 1 : 0, 2.4f * dt);
            p.Shown = Mathf.MoveTowards(p.Shown, p.Trust, 0.5f * dt);
            if (p.Clock > 0 || p.Stage == 0) return;
            switch (p.Stage)
            {
                case 1:
                    p.Struck = 1;
                    p.Stage = 2;
                    p.Clock = 0.4f;
                    break;
                case 2:
                    float back = p.Kind == Answer.Taking ? facts.answers.generous : 1 - facts.answers.slip;
                    p.Answered = Chance(i) < back;
                    p.Stage = p.Answered ? 3 : 0;
                    p.Clock = p.Answered ? Flight : 7;
                    if (!p.Answered) p.Trust = Mathf.Max(0, p.Trust - (p.Kind == Answer.Kin ? 0.15f : 0.55f));
                    break;
                default:
                    p.Trust = Mathf.Min(1, p.Trust + 0.4f);
                    p.Stage = 0;
                    p.Clock = 2;
                    break;
            }
        }

        // ---------------------------------------------------------------- one frame

        /// <summary>
        /// <paramref name="weight"/> is how much of the tribe is to be seen: only then does the person hold out a hand to them.
        /// <paramref name="eye"/> and <paramref name="ahead"/> are the camera's, in patches: who comes too near it fades.
        /// </summary>
        public void Tick(float age, float yaw, Temper temper, float weight, Vector3 eye, Vector3 ahead)
        {
            if (count == 0) return;
            float dt = GraphTime.Delta, time = (float)(FlowClock.Seconds % 3600);
            Sort(yaw);
            int fifteen = Mathf.Min(count - 1, Friends);
            if (age > 3f) Give(dt, fifteen);
            for (int i = 1; i <= fifteen; i++) Play(i, dt);
            frame++;
            bool me = whole || frame % 2 == 1, others = whole || frame % Turns == 0;
            if (me || others) Move(me, others, age, time, yaw, ahead, fifteen, temper, weight);
            Shine(me, others, age, fifteen, eye, ahead);
        }

        /// <summary>0, and 1 while a ring looks up: the closest first, the others after them.</summary>
        static float Gaze(float age, int ring = 0)
        {
            age -= 0.22f * ring;
            if (age < GazeFirst) return 0;
            float t = (age - GazeFirst) % GazeEvery;
            return Mathf.SmoothStep(0, 1, t / 1.1f) * Mathf.SmoothStep(0, 1, (GazeFor - t) / 1.2f);
        }

        void Sort(float yaw)
        {
            if (!float.IsNaN(faced) && Mathf.Abs(Mathf.DeltaAngle(faced, yaw)) < 8) return;
            faced = yaw;
            float r = yaw * Mathf.Deg2Rad;
            Vector2 ahead = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            for (int i = 1; i < count; i++)
            {
                order[i - 1] = i;
                members[i].Deep = members[i].Feet.x * ahead.x + members[i].Feet.z * ahead.y;
            }

            Array.Sort(order, 0, count - 1, deeper);
            figures.Order(order, count - 1, run);
        }

        /// <summary>The person and the fifteen breathe, shift their weight and reach out as they give; the others sway. All lean toward the star they look at.</summary>
        void Move(bool me, bool others, float age, float time, float yaw, Vector3 ahead, int fifteen, Temper temper, float weight)
        {
            float r = yaw * Mathf.Deg2Rad;
            Vector3 side = new Vector3(Mathf.Cos(r), 0, -Mathf.Sin(r)), away = new Vector3(forward.x, 0, forward.y);
            // looked at from high above they lean back, or only their heads would be left of them
            Vector3 back = new Vector3(Mathf.Sin(r), 0, Mathf.Cos(r)) * Mathf.Max(0, (0.6f - Mathf.Sqrt(Mathf.Max(0, 1 - ahead.y * ahead.y))) / Mathf.Max(0.1f, -ahead.y));
            float left = 0, rightward = 0;
            int vertex = 0;
            if (me)
            {
                for (int i = 1; i <= fifteen; i++)
                {
                    if (Vector3.Dot(members[i].Feet, side) < 0) left = Mathf.Max(left, partners[i].Give);
                    else rightward = Mathf.Max(rightward, partners[i].Give);
                }

                Stand(self, 0);
                self.SendShape();
            }

            if (!others) return;
            vertex = 0;
            for (int i = 1; i <= fifteen; i++) Stand(figures, i);
            figures.SendShape(0, vertex);

            int crowd = fifteen + 1, part = (count - crowd + Parts - 1) / Parts, from = crowd + frame / Turns % Parts * part, to = Mathf.Min(count, from + part);
            if (from >= to) return;
            for (int i = from; i < to; i++)
            {
                ref Member m = ref members[i];
                float slow = time * 0.34f + m.Phase, toward = 0.10f * Gaze(age, m.Ring) * Toward(m.Feet, side);
                Vector3 by = side * (0.09f * Mathf.Sin(slow)) + away * (0.06f * Mathf.Cos(0.7f * slow)), sway = side * (0.035f * Mathf.Sin(1.7f * slow) + toward) + back;
                int end = m.Vertex + m.Layer;
                figures.Carry(rest, m.Vertex, m.Layer, by, sway, m.Feet.y);
                figures.Again(m.Vertex, m.Look.Cores + 1, ref end);
                figures.Carry(rest, end, 4 * m.Look.Grains, by, sway, m.Feet.y);
            }

            figures.SendShape(members[from].Vertex, members[to - 1].Vertex + members[to - 1].Vertices - members[from].Vertex);

            void Stand(LightMesh mesh, int i)
            {
                ref Member m = ref members[i];
                Pose q = m.Pose;
                float slow = time * (0.32f + 0.05f * (i % 4)) + m.Phase, breath = Mathf.Sin(time * 1.5f + m.Phase), gaze = Gaze(age, m.Ring), toward = Toward(m.Feet, side);
                q.Sway += 0.017f * Mathf.Sin(slow);
                q.Look = Mathf.Lerp(1.6f * Mathf.Sin(0.7f * slow + 1.3f * Mathf.Sin(0.31f * slow)), 2.2f * toward, gaze);
                q.ArmL += 0.014f * breath;
                q.ArmR += 0.014f * breath;
                q.Lean += 0.004f * breath + 0.05f * gaze * toward;
                if (i == 0)
                {
                    // to those who are to be seen
                    Hold(ref q.ArmL, ref q.BendL, left * weight);
                    Hold(ref q.ArmR, ref q.BendR, rightward * weight);
                }
                else if (Vector3.Dot(m.Feet, side) > 0)
                {
                    Hold(ref q.ArmL, ref q.BendL, partners[i].Return);   // the arm toward the person
                }
                else
                {
                    Hold(ref q.ArmR, ref q.BendR, partners[i].Return);
                }

                // the bold wander wider, everybody a little
                float wide = i == 0 ? Mathf.Lerp(0.05f, 0.36f, temper.Bold) : 0.07f;
                Vector3 feet = m.Feet + side * (wide * Mathf.Sin(0.41f * slow)) + away * (0.5f * wide * Mathf.Sin(0.29f * slow + 1));
                float step = 0.03f * Mathf.Clamp01(wide * 4) * Mathf.Sin(3.2f * slow) * Mathf.Abs(Mathf.Cos(0.41f * slow));
                q.LiftL = Mathf.Max(0, step);
                q.LiftR = Mathf.Max(0, -step);
                vertex = m.Vertex;
                Body.Move(mesh, m.Build, q, m.Look, feet, side, back, m.Seed, ref vertex);
            }
        }

        /// <summary>Which side the star is on for somebody: -1 left to 1 right.</summary>
        float Toward(Vector3 feet, Vector3 side) => Mathf.Clamp(Vector3.Dot(star - feet, side) / 6, -1, 1);

        /// <summary>An arm held out, the hand open.</summary>
        static void Hold(ref float arm, ref float bend, float k)
        {
            k = Mathf.SmoothStep(0, 1, k);
            arm = Mathf.Lerp(arm, 0.52f, k);
            bend = Mathf.Lerp(bend, -0.85f, k);
        }

        void Shine(bool me, bool others, float age, int fifteen, Vector3 eye, Vector3 ahead)
        {
            int first = -1, last = 0;
            for (int i = me ? 0 : 1; i < (others ? count : 1); i++)
            {
                // once they have all come up, half of the crowd at a time
                if (i > fifteen && !whole && age > 5 && (i + frame / Turns) % 2 == 0) continue;
                ref Member m = ref members[i];
                float k = Mathf.Clamp01((age - m.When) / 0.7f), lit = k * k * (3 - 2 * k), gaze = Gaze(age, m.Ring), white = 0.3f * gaze;
                lit *= Mathf.Clamp01((Vector3.Dot(m.Feet - eye, ahead) + Mathf.Min(0, m.Build.Height * ahead.y) - 1.04f * fold) / (0.15f * fold));
                float glow = 1;
                if (i > fifteen) glow = 1 + 0.8f * gaze;
                else if (i > 0) glow = Mathf.Lerp(1, Mathf.Lerp(0.24f, 1.15f, partners[i].Shown), Mathf.Clamp01(age - 3)) + 0.45f * partners[i].Struck;
                if (Mathf.Abs(glow - m.Glow) < 0.012f && Mathf.Abs(white - m.White) < 0.012f && lit == m.Lit) continue;
                m.Glow = glow;
                m.White = white;
                m.Lit = lit;
                (i == 0 ? self : figures).Light(m.Vertex, m.Vertices, glow, white, lit);
                if (i == 0)
                {
                    self.SendLight();
                    continue;
                }

                if (first < 0) first = m.Vertex;
                last = m.Vertex + m.Vertices;
            }

            if (first >= 0) figures.SendLight(first, last - first);
            float look = Gaze(age);
            float start = Mathf.Clamp01(age - 2.6f);
            int from = 0, to = 0;
            for (int i = 1; i <= fifteen; i++)
            {
                ref Partner p = ref partners[i];
                if (whole || i % 4 == frame % 4)
                {
                    float way = start * p.Shown * Mathf.Lerp(0.22f, 1, Mathf.Max(p.Struck, Mathf.Max(p.Give, p.Return))), light = start * p.Shown * (0.75f + 0.25f * p.Struck);
                    if (Mathf.Abs(way - p.WayLit) + Mathf.Abs(light - p.LightLit) > 0.004f)
                    {
                        p.WayLit = way;
                        p.LightLit = light;
                        bonds.Light(p.Way, 3 * Way.Length, 1, 0, way);
                        bonds.Light(p.Light, Pool, 1, 0, light);
                        if (to == 0) from = p.Way;
                        to = p.Light + Pool;
                    }
                }

                bool flying = p.Stage == 1 || p.Stage == 3;
                float t = 1 - p.Clock / Flight, ease = t * t * (3 - 2 * t);
                if (flying)
                {
                    int vertex = p.Bead;
                    Bead(members[i].Feet, p.Stage == 3 ? 1 - ease : ease, p.Stage == 3 ? -1 : 1, true, ref vertex);
                    sparks.SendShape(p.Bead, BeadVertices);
                }

                sparks.Light(p.Bead, BeadVertices, 1, 0, flying ? Mathf.Clamp01(8 * t) * Mathf.Clamp01(8 * (1 - t)) : 0);
            }

            whole = false;
            bonds.SendLight(from, to - from);
            sparks.Light(sight, starAt - sight, 1, 0, 0.8f * look);
            sparks.Light(starAt, sparks.Vertices - starAt, 1, 0, Mathf.Clamp01(age - 2) * (0.25f + 0.75f * look));
            sparks.SendLight();
        }
    }
}
