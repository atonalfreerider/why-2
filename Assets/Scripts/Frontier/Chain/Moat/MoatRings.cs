using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Why.Frontier
{
    /// <summary>
    /// The rings of a moat: what one has to cross. Level rings round a middle, one for each year a rival with enough money would need, each
    /// cut into flat panels in the colour of what the protection is made of; the nearest ring is the strongest reason. Half a year is half
    /// the panels of a ring, and where nothing keeps others out there is no ring. What wears a moat takes panels out of the outermost ring;
    /// what makes it deeper lays one. One of these draws the rings of as many things as it is given, anywhere that has a middle to lay them
    /// round (a crown, the neck of a person): say <see cref="Clear"/>, <see cref="Add"/> each, <see cref="Draw"/>. In the space of its parent,
    /// y up. Why/ChMoatRings draws them. Main thread.
    /// </summary>
    public sealed class MoatRings : IDisposable
    {
        /// <summary>The rings round one thing.</summary>
        public struct Shape
        {
            /// <summary>The middle of all of them.</summary>
            public Vector3 Middle;

            /// <summary>The inner edge of the first ring from the middle; from one ring to the next; a panel's breadth and its thickness.</summary>
            public float Inner, Step, Broad, Thick;

            /// <summary>So much higher they lie for each unit further back: 0 is level; more tips them toward who looks, as a crown is tipped.</summary>
            public float Rise;

            /// <summary>As many rings as years (<see cref="ChainMoatWords.Rows"/>), and what they are made of (<see cref="ChainMoatWords.Code"/>).</summary>
            public float Years;

            public int Kinds;

            /// <summary>Which part of the outermost ring is gone, at which turn (0 to the right, -pi/2 toward the viewer); 1 if more is coming loose there.</summary>
            public float Worn, Side, Loose;

            /// <summary>How much of a ring that is being laid outside the others is there, 0 to 1. It is not counted until it stands.</summary>
            public float Laid;

            /// <summary>How bright: about 1 on the whole tree when one asks, 2 near by. How much of them has come, from the middle outwards, 0 to 1.</summary>
            public float Light, Open;

            /// <summary>The ring a light runs over just now, counted from the middle; far off: none.</summary>
            public float Count;

            /// <summary>A number of its own, so that no two have their joints at the same turns.</summary>
            public float Seed;
        }

        const int Texels = 5, Faces = 5;

        static readonly int RingsId = Shader.PropertyToID("_MoRings"), PanelsId = Shader.PropertyToID("_MoPanels");

        readonly GameObject body;
        readonly MeshRenderer drawn;
        readonly Mesh mesh;
        readonly Material material;
        readonly Texture2D table;
        readonly Vector4[] texel;
        readonly int most, perRing;
        int rings, shown = -1;
        bool on = true;

        /// <param name="panels">How many panels a ring is cut into: some 16 on the whole tree, 22 near by.</param>
        /// <param name="most">The most rings it can ever draw at once, of all things together.</param>
        /// <param name="queue">When it is drawn: 2457 among the parts of the tree.</param>
        public MoatRings(Transform parent, string name, int panels, int most, int queue = 2457)
        {
            this.most = most;
            texel = new Vector4[most * Texels];
            table = new Texture2D(most, Texels, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            material = new Material(Shader.Find("Why/ChMoatRings")) { name = name, renderQueue = queue };
            material.SetTexture(RingsId, table);
            material.SetFloat(PanelsId, panels);
            mesh = Panels(name, panels, most);
            perRing = panels * Faces * 6;
            body = new GameObject(name);
            body.transform.SetParent(parent, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            drawn = body.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            // the table of its rings is set on the renderer as well: without a block of its own the pipeline batches renderers of one shader
            // together, and all of them get the rings of the first
            MaterialPropertyBlock own = new MaterialPropertyBlock();
            own.SetTexture(RingsId, table);
            own.SetFloat(PanelsId, panels);
            drawn.SetPropertyBlock(own);
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
            drawn.enabled = false;
        }

        public bool Shown
        {
            get => on;
            set
            {
                on = value;
                drawn.enabled = on && shown > 0;
            }
        }

        public void Clear() => rings = 0;

        /// <summary>So many rings has a moat of so many years, the half one at its outside included.</summary>
        public static int Rings(float years) => years <= 0 ? 0 : Mathf.CeilToInt(years - 1e-3f);

        /// <summary>Whether the outermost is only half there.</summary>
        static bool Halved(float years) => Rings(years) - years > 0.25f;

        /// <summary>Which of the kinds a ring is, counted from the middle, of so many: the strongest has half the rings or more.</summary>
        static int Which(int kinds, int ring, int all)
        {
            float x = (ring + 0.5f) / all;
            return (kinds >> 4 & 15) == 0 ? 0 : kinds >> 8 == 0 ? x < 0.6f ? 0 : 1 : x < 0.5f ? 0 : x < 0.8f ? 1 : 2;
        }

        /// <summary>Between which rings, counted from the middle, the first, second or third kind lies; (0, 0): nowhere.</summary>
        public static (int from, int to) Band(int kind, int kinds, float years)
        {
            int all = Rings(years), from = -1, to = 0;
            for (int j = 0; j < all; j++)
            {
                if (Which(kinds, j, all) != kind) continue;
                if (from < 0) from = j;
                to = j + 1;
            }

            return from < 0 ? (0, 0) : (from, to);
        }

        /// <summary>A place on the middle line of a ring (which may lie between two), at a turn round it, so far above it.</summary>
        public static Vector3 Place(in Shape s, float ring, float turn, float up = 0)
        {
            float r = s.Inner + ring * s.Step + 0.5f * s.Broad, z = r * Mathf.Sin(turn);
            return s.Middle + new Vector3(r * Mathf.Cos(turn), z * s.Rise + up, z);
        }

        /// <summary>How far from the middle the outermost ring reaches.</summary>
        public static float Outer(in Shape s) => s.Years <= 0 ? s.Inner : s.Inner + (Rings(s.Years) - 1) * s.Step + s.Broad;

        /// <summary>How many of its years are being worn away: the faster it wears the more, of a shallow one never more than two thirds.</summary>
        static float WornYears(ChainField.Moat m)
        {
            if (m == null || !m.Any || m.by == null || m.by == "nothing" || string.IsNullOrEmpty(m.wears)) return 0;
            return Mathf.Min(0.30f + 0.45f * m.wear, 0.62f * ChainMoatWords.Rows(m));
        }

        /// <summary>The part of the outermost ring that what wears it has taken: the faster it wears the more, never the half.</summary>
        public static float Bite(ChainField.Moat m) => WornYears(m) <= 0 ? 0 : Mathf.Clamp(0.09f + 0.10f * m.wear, 0.1f, 0.4f);

        public void Add(in Shape s)
        {
            int all = Rings(s.Years);
            if (all == 0 || s.Open <= 0 || s.Light <= 0) return;
            for (int j = 0; j <= all && rings < most; j++)
            {
                // one more than the years: the ring that is being laid
                bool laid = j == all;
                if (laid && (s.Laid <= 0 || s.Open < 1)) break;
                float there = laid ? 1 : Mathf.Clamp01(s.Open * (all + 1) - j);
                if (there <= 0) continue;
                int of = Mathf.Min(j, all - 1), kind = s.Kinds >> (4 * Which(s.Kinds, of, all)) & 15;
                float lit = Mathf.Max(0, 1 - Mathf.Abs(s.Count - j));
                Vector4 a = s.Middle;
                a.w = s.Inner + j * s.Step;
                texel[rings] = a;
                texel[most + rings] = new Vector4(s.Broad, s.Thick, s.Rise, kind);
                texel[2 * most + rings] = new Vector4(there, j == all - 1 && Halved(s.Years) ? 1 : 0, j == all - 1 ? s.Worn : 0, s.Side);
                texel[3 * most + rings] = new Vector4(s.Light, lit, laid ? s.Laid : -1, j == all - 1 ? s.Loose : 0);
                // joints of one ring lie between those of the next
                texel[4 * most + rings] = new Vector4(Mathf.Repeat(0.37f * s.Seed + 0.5f * j, 1), Mathf.Repeat(0.618f * j + s.Seed, 1), 0, 0);
                rings++;
            }
        }

        /// <summary>Hands over what has been added since <see cref="Clear"/>.</summary>
        public void Draw()
        {
            if (rings != shown)
            {
                shown = rings;
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, rings * perRing), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                drawn.enabled = on && rings > 0;
            }

            if (rings == 0) return;
            table.SetPixelData(texel, 0);
            table.Apply(false, false);
        }

        /// <summary>A flat slab for every panel there may be: which ring, which panel, which face (top, outside, inside, two ends), which corner.</summary>
        static Mesh Panels(string name, int panels, int rings)
        {
            List<Vector4> at = new List<Vector4>(rings * panels * Faces * 4);
            List<int> index = new List<int>(rings * panels * Faces * 6);
            for (int r = 0; r < rings; r++)
            {
                for (int p = 0; p < panels; p++)
                {
                    for (int f = 0; f < Faces; f++)
                    {
                        int first = at.Count;
                        for (int c = 0; c < 4; c++) at.Add(new Vector4(r, p, f, c));
                        index.Add(first);
                        index.Add(first + 2);
                        index.Add(first + 1);
                        index.Add(first + 1);
                        index.Add(first + 2);
                        index.Add(first + 3);
                    }
                }
            }

            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(at.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4));
            mesh.SetVertexBufferData(at, 0, 0, at.Count);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(400, 400, 400));
            mesh.UploadMeshData(false);
            return mesh;
        }

        public void Dispose()
        {
            if (body) Object.Destroy(body);
            if (material) Object.Destroy(material);
            if (mesh) Object.Destroy(mesh);
            if (table) Object.Destroy(table);
        }
    }
}
