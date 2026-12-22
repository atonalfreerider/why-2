using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Ribbons and grains of money for Why/FrFlow, whose vertices carry places of tiles and heights in steps: the GPU puts them
    /// there in every year and at every zoom. Unlike <see cref="FrontierFlows"/> a ribbon may bend as it likes and change its
    /// width and colour on the way. Fill it on a worker thread, make the mesh on the main one.
    /// </summary>
    public sealed class FrontierMoneyMesh
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector4 From, Tint, To, Time, Path, Corner;   // the order Unity keeps within a stream
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4)
        };

        const float Dot = 0, Streak = 1, Band = 2, River = 3;

        readonly List<Vertex> vertices = new List<Vertex>(4096);
        readonly List<int> index = new List<int>(8192);

        public int VertexCount => vertices.Count;

        /// <summary>One place of a ribbon.</summary>
        public struct Place
        {
            /// <summary>u, v (2025 size) and steps.</summary>
            public Vector3 At;

            /// <summary>Half its width in world units.</summary>
            public float Half;

            /// <summary>Its colour; of a river what it carries: the shares of matter (r) and life (g), and the tier it shows while it is thin (b).</summary>
            public Color Tint;
            public float Light;

            /// <summary>How far aside of the way it runs as the eye sees it, in world units (a plain ribbon); how loose it hangs, 0 to 1 (a river).</summary>
            public float Aside;

            /// <summary>How far along its river it is, so that ribbons of one river keep step; 0 everywhere: as the ribbon runs.</summary>
            public float Gone;
        }

        /// <summary>
        /// A ribbon that turns its width to the eye. Light runs along it, <paramref name="pace"/> world units a second, a wave every
        /// <paramref name="wave"/> units (0: it shines evenly); <paramref name="start"/> shifts the waves (0..1).
        /// </summary>
        /// <param name="edgePx">Width in pixels on top of its own, so that a stream stays a line from afar.</param>
        /// <param name="river">Red, green and blue currents side by side (see <see cref="Place.Tint"/>), not one colour.</param>
        public void Ribbon(int tile, Place[] way, int count, float edgePx, float pace = 0, float wave = 1, float start = 0, bool river = false)
        {
            if (count < 2) return;
            // the shader counts three waves on a way from 0 to 1 (twelve on a river's), their light running back toward 0: a ribbon is cut into such ways
            float whole = (river ? 12 : 3) * wave, rate = pace > 0 ? -FlowClock.SeamlessRate(pace / wave) : 0, gone = start * wave;
            int before = -1;
            bool told = way[count - 1].Gone > 0;
            for (int i = 0; i < count; i++)
            {
                Place p = way[i];
                Vector3 along = Along(way, i, count);
                along *= Reach / Mathf.Max(1e-6f, new Vector3(along.x, along.y, along.z * FrontierLaw.StepHeight).magnitude);
                if (i > 0) gone += told ? p.Gone - way[i - 1].Gone : Vector3.Scale(p.At - way[i - 1].At, new Vector3(1, 1, FrontierLaw.StepHeight)).magnitude;
                bool turn = gone >= whole;
                if (turn) gone -= whole;
                if (before >= 0)
                {
                    // where a way ends the ribbon goes on with the next: the place is there twice, a whole way apart
                    int now = vertices.Count;
                    Pair(tile, p, along, (turn ? 0 : 1) - gone / whole, rate, edgePx, river);
                    Quad(before, before + 1, now, now + 1);
                }

                if (before < 0 || turn) Pair(tile, p, along, 1 - gone / whole, rate, edgePx, river);
                before = vertices.Count - 2;
            }
        }

        const float Reach = 0.1f;

        /// <summary>Which way a ribbon runs at one of its places, however unevenly they lie: a wide one shows it.</summary>
        static Vector3 Along(Place[] way, int i, int count)
        {
            Vector3 here = way[i].At, back = here - way[Mathf.Max(i - 1, 0)].At, on = way[Mathf.Min(i + 1, count - 1)].At - here;
            if (i == 0 || i == count - 1) return back + on;
            Vector3 scale = new Vector3(1, 1, FrontierLaw.StepHeight);
            float a = Vector3.Scale(back, scale).magnitude, b = Vector3.Scale(on, scale).magnitude;
            return a < 1e-7f || b < 1e-7f ? back + on : back * (b / a) + on * (a / b);
        }

        void Pair(int tile, in Place p, Vector3 along, float s, float rate, float edgePx, bool river)
        {
            Vector3 from = p.At - s * along, to = p.At + (1 - s) * along;
            for (int k = -1; k <= 1; k += 2)
                vertices.Add(new Vertex
                {
                    From = new Vector4(tile, from.x, from.y, from.z),
                    To = new Vector4(tile, to.x, to.y, to.z),
                    Time = new Vector4(s, 0, 2 * edgePx, 2 * p.Half),
                    Corner = new Vector4(k, p.Aside, river ? River : Band, rate),
                    Tint = new Vector4(p.Tint.r, p.Tint.g, p.Tint.b, p.Light)
                });
        }

        void Quad(int a, int b, int c, int d)
        {
            index.Add(a);
            index.Add(b);
            index.Add(c);
            index.Add(b);
            index.Add(d);
            index.Add(c);
        }

        /// <summary>A grain on its way between two places, over and over.</summary>
        /// <param name="middle">How far its way bends off the straight one half way: to the left in world units, up in steps.</param>
        /// <param name="phase">Where it is at time 0 (0..1).</param>
        /// <param name="px">Its radius in pixels, plus <paramref name="world"/> world units.</param>
        /// <param name="streak">Drawn out along its way, with a tail.</param>
        /// <param name="aside">How far aside of its way it goes as the eye sees it, in world units.</param>
        public void Grain(int tile, Vector3 from, Vector3 to, Vector2 middle, float phase, float seconds, float px, float world, Color tint, float light, bool streak = false, float aside = 0)
        {
            Vertex v = new Vertex
            {
                From = new Vector4(tile, from.x, from.y, from.z),
                To = new Vector4(tile, to.x, to.y, to.z),
                Time = new Vector4(phase, FlowClock.SeamlessRate(1f / Mathf.Max(0.1f, seconds)), px, world),
                Path = new Vector4((int)FlowRise.Straight, middle.y, middle.x, 0),
                Tint = new Vector4(tint.r, tint.g, tint.b, light)
            };
            int first = vertices.Count;
            float kind = streak ? Streak : Dot;
            v.Corner = new Vector4(-1, -1, kind, aside);
            vertices.Add(v);
            v.Corner = new Vector4(-1, 3, kind, aside);
            vertices.Add(v);
            v.Corner = new Vector4(3, -1, kind, aside);
            vertices.Add(v);
            index.Add(first);
            index.Add(first + 1);
            index.Add(first + 2);
        }

        /// <summary>Empties it to be filled again, or for good.</summary>
        public void Clear(bool free = false)
        {
            vertices.Clear();
            index.Clear();
            if (!free) return;
            vertices.TrimExcess();
            index.TrimExcess();
        }

        /// <summary>The mesh (main thread), with the bounds of what the GPU will place.</summary>
        public Mesh ToMesh(string name, Bounds bounds)
        {
            Mesh m = new Mesh { name = name };
            Fill(m, bounds);
            return m;
        }

        /// <summary>Puts all of it into a mesh in place of what is there (main thread).</summary>
        public void Fill(Mesh m, Bounds bounds)
        {
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            m.SetVertexBufferParams(vertices.Count, Layout);
            m.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, quiet);
            m.SetIndexBufferParams(index.Count, IndexFormat.UInt32);
            m.SetIndexBufferData(index, 0, 0, index.Count, quiet);
            m.subMeshCount = 1;
            m.SetSubMesh(0, new SubMeshDescriptor(0, index.Count), quiet);
            m.bounds = bounds;
        }
    }
}
