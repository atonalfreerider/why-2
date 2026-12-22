using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>What a point of a <see cref="MoteMeshBuilder"/> is (the kinds of Why/Motes).</summary>
    public enum MoteKind : byte
    {
        /// <summary>Drifts from its place by its hop over each cycle, taking on its end colour.</summary>
        Grain,

        /// <summary>Circles the up axis at its own pace.</summary>
        Orbit,

        /// <summary>A point on a round body's skin, hidden on the far side.</summary>
        Skin,

        /// <summary>A flat colour facing the eye: hides what is behind a round body.</summary>
        Disc,

        /// <summary>A line round a body, as seen from anywhere.</summary>
        Ring,

        /// <summary>Light round a body.</summary>
        Glow,

        /// <summary>The same three lying in the body's own plane.</summary>
        FlatDisc,
        FlatRing,
        FlatGlow,

        /// <summary>A soft long shade, in pixels, that quiets what runs behind a name.</summary>
        Shade
    }

    /// <summary>
    /// Gathers points of light into one mesh for the Why/Motes shader, which moves them: no point costs anything on the CPU
    /// once it is built. Points are in graph data space, or in a body's own space (unit radius) when the material is raw.
    /// Safe to fill on a worker thread; <see cref="ToMesh"/> runs on the main thread.
    /// </summary>
    public sealed class MoteMeshBuilder
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;
            public Color32 Color;
            public Vector3 Hop;
            public Vector4 P;
            public Vector2 Q;
            public Color32 End;
            public Color32 K;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord4, VertexAttributeFormat.UNorm8, 4),
        };

        /// <summary>The share of the points drawn here: about a third on a phone or a headset.</summary>
        public static float Share { get; private set; } = 1f;

        // asked for before the scene loads: workers fill the builders, and the device may only be asked on the main thread
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MeasureDevice() => Share = SystemInfo.deviceType == DeviceType.Handheld ? 0.35f : 1f;

        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
                                        MeshUpdateFlags.DontNotifyMeshUsers;

        readonly List<Vertex> vertices;

        public MoteMeshBuilder(int points = 256) => vertices = new List<Vertex>(points * 4);

        public int Count => vertices.Count / 4;

        /// <summary>Takes its points away, to be filled anew.</summary>
        public void Clear() => vertices.Clear();

        /// <summary>A grain that starts at <paramref name="at"/> and moves by <paramref name="hop"/> every cycle.</summary>
        public void Grain(Vector3 at, Vector3 hop, float px, float world, Color32 color, Color32 end, float intensity, float phase,
            float rate, float id) =>
            Add(MoteKind.Grain, at, hop, new Vector4(px, world, phase, id), new Vector2(intensity, rate), color, end, 0);

        /// <summary>A star at <paramref name="radius"/> and <paramref name="height"/>, <paramref name="rate"/> turns a second.</summary>
        public void Orbit(float radius, float height, float turn, float rate, float px, float world, Color32 color, float intensity, float id) =>
            Add(MoteKind.Orbit, new Vector3(radius, height, turn), Vector3.zero, new Vector4(px, world, 0, id), new Vector2(intensity, rate),
                color, color, 0);

        /// <summary>A point on a body's skin; with a <paramref name="rate"/> it shimmers.</summary>
        public void Skin(Vector3 at, float px, float world, Color32 color, float intensity, float id, float phase = 0, float rate = 0) =>
            Add(MoteKind.Skin, at, Vector3.zero, new Vector4(px, world, phase, id), new Vector2(intensity, rate), color, color, 0);

        /// <summary>A disc, a ring (<paramref name="linePx"/> wide) or a glow; <paramref name="added"/> is the share of its light that
        /// adds to what is behind instead of covering it.</summary>
        public void Shape(MoteKind kind, Vector3 centre, float radius, Color32 color, float intensity, float id, float linePx = 0, float added = 0) =>
            Add(kind, centre, Vector3.zero, new Vector4(linePx, radius, 0, id), new Vector2(intensity, 0), color, color, added);

        /// <summary>A shade <paramref name="shift"/> pixels beside a point, half as long and as high as <paramref name="half"/>.</summary>
        public void Shade(Vector3 at, Vector2 shift, Vector2 half, Color32 color) =>
            Add(MoteKind.Shade, at, new Vector3(shift.x, shift.y, half.x), new Vector4(half.y, 0, 0, 0), new Vector2(1, 0), color, color, 0);

        void Add(MoteKind kind, Vector3 pos, Vector3 hop, Vector4 p, Vector2 q, Color32 color, Color32 end, float added)
        {
            Vertex v = new Vertex { Pos = pos, Hop = hop, P = p, Q = q, Color = color, End = end };
            byte share = (byte)Mathf.Clamp(Mathf.RoundToInt(added * 255), 0, 255);
            for (int i = 0; i < 4; i++)
            {
                v.K = new Color32((byte)((i & 1) * 255), (byte)((i >> 1) * 255), (byte)kind, share);
                vertices.Add(v);
            }
        }

        /// <summary>The mesh; with no <paramref name="bounds"/> it is in data space and never culled (the shader warps it).</summary>
        public Mesh ToMesh(string name, Bounds? bounds = null)
        {
            Mesh mesh = new Mesh { name = name };
            Reserve(mesh, Count);
            Write(mesh, bounds);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Writes the points into a mesh that is written again and again: nothing is allocated unless they are more than it
        /// has held so far. In data space.</summary>
        public void Into(Mesh mesh)
        {
            if (mesh.vertexCount < vertices.Count) Reserve(mesh, (Count + 31) / 32 * 32);
            Write(mesh, null);
        }

        void Write(Mesh mesh, Bounds? bounds)
        {
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, Quietly);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * 6), Quietly);
            mesh.bounds = bounds ?? new Bounds(Vector3.zero, Vector3.one * 1e6f);
        }

        static void Reserve(Mesh mesh, int points)
        {
            int[] indices = new int[points * 6];
            for (int i = 0, k = 0; i < points; i++)
            {
                int v = i * 4;
                indices[k++] = v;
                indices[k++] = v + 1;
                indices[k++] = v + 2;
                indices[k++] = v + 2;
                indices[k++] = v + 1;
                indices[k++] = v + 3;
            }

            mesh.SetVertexBufferParams(points * 4, Layout);
            mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quietly);
            mesh.subMeshCount = 1;
        }
    }

    /// <summary>Materials of the points and of the strands that lead to them, and the arcs the strands end at.</summary>
    public static class MoteMaterials
    {
        static readonly int TipsId = Shader.PropertyToID("_WhyTips"), TipCountId = Shader.PropertyToID("_WhyTipCount");

        /// <summary>The background, as a colour that hides what is behind a body.</summary>
        public static readonly Color32 Dark = new Color32(3, 3, 5, 255);

        public static Material Motes(int queue)
        {
            Shader shader = Shader.Find("Why/Motes");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/Motes is missing: nothing made of points is drawn");
                return null;
            }

            return new Material(shader) { renderQueue = queue };
        }

        /// <summary>Lines laid over one another instead of added up, that let go past the body they lead to (Why/Strand).</summary>
        public static Material Strands(int queue)
        {
            Shader shader = Shader.Find("Why/Strand");
            if (shader == null)
            {
                Debug.LogError("[Why] shader Why/Strand is missing: the strands are not drawn");
                return null;
            }

            return new Material(shader) { renderQueue = queue };
        }

        /// <summary>Where each strand lets go: (highlight id, arc of its body, arc it takes, share of its light that runs on).</summary>
        public static void SetTips(Vector4[] tips, int count)
        {
            Shader.SetGlobalVectorArray(TipsId, tips);
            Shader.SetGlobalFloat(TipCountId, count);
        }

        /// <summary>A linear colour as vertex bytes.</summary>
        public static Color32 Tint(float r, float g, float b, float a = 1) =>
            new Color32(Byte(r), Byte(g), Byte(b), Byte(a));

        public static Color32 Tint(Color c, float a) => Tint(c.r, c.g, c.b, a);

        static byte Byte(float x) => (byte)Mathf.Clamp(Mathf.RoundToInt(x * 255), 0, 255);
    }
}
